# pelajes.py <carpeta de trabajo> <salida>: pinta los pelajes del caballo a partir de Cuerpo.png y la posición 3D de cada punto (sin costuras)
import sys,io,os,struct,numpy as np
from PIL import Image,ImageFilter
from scipy import ndimage as N
d,out=sys.argv[1:3]; os.makedirs(out,exist_ok=True); n=2048; lo=512
B=np.asarray(Image.open(d+'/Cuerpo.png').convert('RGB')).astype(np.float32)/255
z=np.load(d+'/prev.npz'); T=z['s0'].reshape(-1,3); u=z['u']*lo; pad=z['padre']
def qm(q):
    x,y,w_,w=q.T; return np.array([[1-2*(y*y+w_*w_),2*(x*y-w_*w),2*(x*w_+y*w)],[2*(x*y+w_*w),1-2*(x*x+w_*w_),2*(y*w_-x*w)],[2*(x*w_-y*w),2*(y*w_+x*w),1-2*(x*x+y*y)]]).transpose(2,0,1)
L0=np.tile(np.eye(4),(len(pad),1,1)); L0[:,:3,:3]=qm(z['Q_Quieto1'][:,0]); L0[:,:3,3]=z['P_Quieto1'][:,0]; W0=[]
for i in range(len(pad)): W0.append(L0[i] if pad[i]<0 else W0[pad[i]]@L0[i])
p=np.einsum('ni,nijk,nk->nj',z['w'],(np.array(W0)@z['bind'])[z['b']],np.c_[z['p'],np.ones(len(z['p']))])[:,:3]      # el caballo de pie, en metros
np.save(d+'/depie.npy',p)
# --- posición 3D por texel (a 512 basta) y relleno hacia afuera
pos=np.zeros((lo,lo,3),np.float32); hay=np.zeros((lo,lo),bool)
for t in T:
    a,b,c=u[t]; x0,y0=np.floor(np.minimum(np.minimum(a,b),c)).astype(int).clip(0,lo-1); x1,y1=np.ceil(np.maximum(np.maximum(a,b),c)).astype(int).clip(0,lo-1)
    X,Y=np.meshgrid(np.arange(x0,x1+1)+.5,np.arange(y0,y1+1)+.5); D=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
    if abs(D)<1e-9: continue
    w1=((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/D; w2=((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/D; w0=1-w1-w2; k=(w0>-.05)&(w1>-.05)&(w2>-.05)
    pos[y0:y1+1,x0:x1+1][k]=(w0[...,None]*p[t[0]]+w1[...,None]*p[t[1]]+w2[...,None]*p[t[2]])[k]; hay[y0:y1+1,x0:x1+1][k]=True
i=N.distance_transform_edt(~hay,return_distances=False,return_indices=True); pos=pos[i[0],i[1]]
sube=lambda a: np.asarray(Image.fromarray(a.astype(np.float32)).resize((n,n),Image.BILINEAR))
# --- partes del original
mx,mn=B.max(2),B.min(2); sat=(mx-mn)/(mx+1e-4); L=B@np.array([.3,.59,.11],np.float32)
rosa=(sat>.22)&(B[...,0]>.5)&(B[...,1]<.62); rosa=N.binary_dilation(N.binary_opening(rosa,iterations=8),iterations=16)      # lengua, encías
V,U=np.mgrid[0:n,0:n]/n; ojo=((U-.7925)**2+(V-.945)**2<.05**2); boca=((U>.85)&(V>.28)&(V<.40))|rosa
bl=(L>.36)&(sat<.2); bl=N.binary_opening(N.binary_closing(bl,iterations=5),iterations=5); borde=N.binary_dilation(bl,iterations=9)&~N.binary_erosion(bl,iterations=9)
def media(a,m,s): return N.gaussian_filter(a*m,s)/(N.gaussian_filter(m.astype(np.float32),s)+1e-5)
det=np.ones((n,n),np.float32); cb=bl&~borde; cm=~bl&~borde
for m in (cb,cm): q=L/(media(L,m,22)+1e-3); det=np.where(m,q,det)
det=np.where(borde,media(det,~borde,5),det).clip(.6,1.28)
xs,ys,zs=(sube(pos[...,k]) for k in range(3))
print('rango x %.2f %.2f y %.2f %.2f z %.2f %.2f'%(*np.percentile(pos[hay][:,0],[0,100]),*np.percentile(pos[hay][:,1],[0,100]),*np.percentile(pos[hay][:,2],[0,100])))
S=lambda a,b,x: (lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def ruido(esc,sem):     # ruido 3D suave (valor), igual a los dos lados de una costura
    r=np.random.default_rng(sem).random((64,64,64)).astype(np.float32); q=np.stack([(pos[...,k]*esc+7.3*k+20)%64 for k in range(3)]); return sube(N.map_coordinates(r,q,order=1,mode='wrap'))
def fbm(e,s): return (ruido(e,s)+.5*ruido(e*2,s+1)+.25*ruido(e*4,s+2))/1.75
def celdas(esc,sem,az=.5):   # distancia al punto más cercano: lunares y rodado
    r=np.random.default_rng(sem); q=pos.reshape(-1,3)*esc; b0=np.floor(q).astype(int); best=np.full(len(q),9.,np.float32); tab=r.random((32,32,32,4)).astype(np.float32); rad=np.zeros(len(q),np.float32)
    for dx in (-1,0,1):
        for dy in (-1,0,1):
            for dz in (-1,0,1):
                c=b0+[dx,dy,dz]; h=tab[c[:,0]%32,c[:,1]%32,c[:,2]%32]; e=np.linalg.norm(c+.5+(h[:,:3]-.5)*2*az-q,axis=1); k=e<best; best[k]=e[k]; rad[k]=h[k,3]
    return sube(best.reshape(lo,lo)),np.asarray(Image.fromarray(rad.reshape(lo,lo)).resize((n,n),Image.NEAREST))
v=fbm(3.,1)-.5; fino=fbm(14.,5)-.5
cab=S(.95,1.25,zs)*S(1.2,1.45,ys)                                   # cabeza
morro=S(1.30,1.48,zs+(1.5-ys)*.25)*S(1.0,1.2,ys)                    # hocico
pata=1-S(.42,.78,ys+v*.18); casco=1-S(.05,.09,ys)
oreja=S(1.86,1.98,ys); lomo=S(1.28,1.52,ys)*(1-cab)*(1-S(.0,.10,np.abs(xs)))
panza=1-S(.80,1.12,ys); puntas=np.clip(np.maximum(np.maximum(pata,morro*.9),oreja*.8),0,1)
C=lambda r,g,b: np.array([r,g,b],np.float32)/255
def mez(a,b,m): return a*(1-m[...,None])+b*m[...,None]
def cap(c): return np.broadcast_to(c,(n,n,3)).copy()
def fin(c,k=1.,suc=.12):
    c=c*(1+(det[...,None]-1)*k); c=c*(1+v[...,None]*suc+fino[...,None]*.07); m=N.gaussian_filter((boca|ojo).astype(np.float32),2)[...,None]; return (c*(1-m)+B*m).clip(0,1)
P={}
P['Pinto']=B
mar=np.where((~bl)[...,None],1,0).astype(np.float32); mar=N.gaussian_filter(N.binary_opening(N.binary_closing(~bl,iterations=9),iterations=9).astype(np.float32),1.2)*(1-N.gaussian_filter((boca|ojo).astype(np.float32),2))
boca_s=N.gaussian_filter((boca|ojo).astype(np.float32),2); P['PintoNegro']=mez(B,cap(C(24,22,22))*(1+(det[...,None]-1)*1.1),mar)
P['Negro']=mez(cap(C(27,24,23)),C(15,13,13),puntas*.6)
P['Castano']=mez(mez(cap(C(78,50,35)),C(58,34,22),lomo*.5),C(22,17,15),np.clip(puntas*1.05,0,1))
P['Alazan']=mez(mez(cap(C(108,68,47)),C(130,88,64),panza*.6),C(90,50,32),puntas*.35)
P['Palomino']=mez(mez(cap(C(160,128,88)),C(198,170,130),panza*.7),C(132,104,78),morro*.7)
P['Blanco']=mez(mez(cap(C(172,166,158)),C(150,143,135),panza*.3),C(112,102,99),np.clip(morro*.75+oreja*.25,0,1))
e,ra=celdas(11.,11,.36); rod=1-S(.12,.62,e+fino*.3); zona=S(.62,.95,ys)*(1-cab*.8)
g=mez(cap(C(108,107,109)),C(160,159,158),np.clip(rod*zona*.5+cab*.5+S(1.35,1.6,ys)*.15,0,1)); P['Tordo']=mez(g,C(52,50,52),np.clip(pata*.85+morro*.7,0,1))
e,ra=celdas(9.,23,.45); man=1-S(-.03,.03,e+fino*.18-(.16+.2*ra)); man*=S(.55,.75,ys)
anca=S(.15,-.35,zs+v*.7) if False else 1-S(-.35,.10,zs+v*.6)
base=mez(cap(C(90,60,43)),C(178,171,162),anca); P['Appaloosa']=mez(mez(base,C(64,36,24),man*anca),C(34,24,20),puntas*.75)
# lucero blanco en la cara y calcetines para dar carácter
fre=(zs-1.1)*.73+(ys-1.9)*.68; print('frente',np.percentile(fre[(cab>.9)],[1,25,50,75,99]).round(3)); luc=S(-.02,.02,fre)*(1-S(.022,.05,np.abs(xs)+v*.03))*S(1.05,1.2,zs)*S(1.3,1.45,ys)*(1-morro*.6); 
for k,cal in (('Castano',.0),('Alazan',.30),('Negro',.0),('Palomino',.24)):
    if k!='Palomino': P[k]=mez(P[k],C(182,176,170),luc*.95)
    if cal: P[k]=mez(P[k],C(178,171,164),1-S(cal-.03,cal+.03,ys+v*.12))
for k in P:
    if k not in('Pinto','PintoNegro'): P[k]=fin(mez(P[k],C(58,50,44),casco*.8),{'Blanco':.55,'Tordo':.7}.get(k,.95))
def dds(im):
    f=io.BytesIO(); im.save(f,'DDS',pixel_format='DXT1'); return f.getvalue()[128:]
hoja=Image.new('RGB',(3*600,3*600))
for j,(k,a) in enumerate(P.items()):
    im=Image.fromarray((a*255).round().astype('u1')); im.save(f'{d}/Pelaje_{k}.png'); hoja.paste(im.resize((600,600)),(j%3*600,j//3*600)); r=[]; x=im
    while True:
        y=x if x.size[0]>=4 else x.resize((4,4),Image.NEAREST); c=max(1,(x.size[0]+3)//4)**2*8; q=dds(y); r.append(q[len(q)-c:])
        if x.size[0]==1: break
        x=x.resize((x.size[0]//2,)*2,Image.BOX)
    if k!='Pinto': open(f'{out}/Cuerpo_{k}.tex','wb').write(struct.pack('<4i',n,n,10,len(r))+b''.join(r))
hoja.save(d+'/hoja_pelajes.jpg',quality=88); print(list(P))
