# pelajes_candy.py <carpeta con Cuerpo.png y Pelo.png> <Candy.bin> <salida>
# Pinta los pelajes de Candy según la posición 3D de cada punto. Por pelaje salen Cuerpo_X.tex (piel) y Pelo_X.bin (4 tonos + de qué tono es cada mechón).
import sys,io,os,struct,numpy as np
from PIL import Image
from scipy import ndimage as N
from candybin import leer
d,binf,out=sys.argv[1:4]; os.makedirs(out,exist_ok=True); lo=768
im=Image.open(d+'/Cuerpo.png').convert('RGB'); n=im.size[0]; B=np.asarray(im).astype(np.float32)/255; z=leer(binf); v,u,co=z['v'],z['u'],z['corte']; T=z['cuerpo']; nom=z['nom']
P1=lambda f: np.where(np.isin(z['b'],[i for i,q in enumerate(nom) if f(q)]),z['w'],0).sum(1)
cab_=P1(lambda q:q=='head' or q=='jaw' or q[:3]=='ear'); ore_=P1(lambda q:q[:3]=='ear'); col_=sum(k/8*P1(lambda q,k=k:q=='tail_0%d'%k) for k in range(1,9)); colt=P1(lambda q:q[:4]=='tail')
ca=d+'/texeles.npz'      # lo lento (medir la malla) se guarda; bórralo si cambia el modelo
if os.path.exists(ca): m=np.load(ca)['m']
else:
    # --- dientes y boca por dentro: desde ahí casi todo rayo choca con la propia cabeza
    q=T[v[T].mean(1)[:,2]>.5]; A=v[q]; ce=A.mean(1); nn=z['n'][q].mean(1); nn/=np.linalg.norm(nn,axis=1,keepdims=True); rg=np.random.default_rng(3); golpe=np.zeros(len(q)); e1,e2=A[:,1]-A[:,0],A[:,2]-A[:,0]; NR=14
    for k in range(NR):
        dr=nn+rg.normal(0,.55,nn.shape); dr/=np.linalg.norm(dr,axis=1,keepdims=True); o=ce+nn*.0008
        for i in range(0,len(q),250):
            D,O=dr[i:i+250,None],o[i:i+250,None]; h=np.cross(D,e2[None]); a=(e1[None]*h).sum(-1); a=np.where(abs(a)<1e-12,1e-12,a); s=O-A[None,:,0]; uu=(s*h).sum(-1)/a; w=np.cross(s,e1[None]); vv=(D*w).sum(-1)/a; t=(e2[None]*w).sum(-1)/a
            golpe[i:i+250]+=((uu>=0)&(vv>=0)&(uu+vv<=1)&(t>1e-5)&(t<.14)).any(1)
    den=np.zeros(len(v)); cn=np.zeros(len(v)); [(np.add.at(den,q[:,k],golpe/NR),np.add.at(cn,q[:,k],1)) for k in range(3)]; den=den/np.maximum(cn,1)
    # --- atributos por texel
    at=np.c_[v,cab_,ore_,col_,colt,den].astype(np.float32); m=np.zeros((lo,lo,8),np.float32); hay=np.zeros((lo,lo),bool); U=u*lo
    for t in T:
        a,b,c=U[t]; x0,y0=np.floor(np.minimum(np.minimum(a,b),c)).astype(int).clip(0,lo-1); x1,y1=np.ceil(np.maximum(np.maximum(a,b),c)).astype(int).clip(0,lo-1); D=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(D)<1e-9: continue
        X,Y=np.meshgrid(np.arange(x0,x1+1)+.5,np.arange(y0,y1+1)+.5); w1=((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/D; w2=((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/D; w0=1-w1-w2; k=(w0>-.05)&(w1>-.05)&(w2>-.05)
        m[y0:y1+1,x0:x1+1][k]=(w0[...,None]*at[t[0]]+w1[...,None]*at[t[1]]+w2[...,None]*at[t[2]])[k]; hay[y0:y1+1,x0:x1+1][k]=True
    i=N.distance_transform_edt(~hay,return_distances=False,return_indices=True); m=m[i[0],i[1]]
    np.savez(ca,m=m)
S=lambda a,b,x: (lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
C=lambda r,g,b: np.array([r,g,b],np.float32)/235
R3=[np.random.default_rng(s).random((64,64,64)).astype(np.float32) for s in range(4)]
def ruido(p,e,s): q=[(p[:,k]*e+7.3*k+20)%64 for k in range(3)]; return N.map_coordinates(R3[s],q,order=1,mode='wrap')
def mez(a,b,k): return a*(1-k[:,None])+b*k[:,None]
def pinta(q):       # q: x y z cabeza oreja cola(1..8)/8 esCola dentro -> tono de cada pelaje, relativo al blanco
    x,y,zz=np.abs(q[:,0]),q[:,1],q[:,2]; cb,ore,co_,ec=q[:,3],q[:,4],q[:,5],q[:,6]; p=q[:,:3]; r=ruido(p,14,0)+.5*ruido(p,28,1)+.25*ruido(p,60,2); r=r/1.75-.5; cap=lambda c: np.broadcast_to(c,(len(q),3)).astype(np.float32).copy()
    cu=1-cb; pata=(1-S(.30,.42,y+r*.10))*(1-ec); pie=(1-S(.07,.11,y+r*.05))*(1-ec); medio=(1-S(.18,.27,y+r*.08))*(1-ec)
    hoc=cb*S(.575,.62,zz)*(1-S(.80,.84,y)); lomo=S(.50,.60,y+r*.12+(zz-.1)*.0)*cu*(1-ec); panza=(1-S(.47,.55,y+r*.10))*cu*(1-ec)
    pecho=S(.34,.42,zz+r*.08)*(1-S(.66,.74,y+r*.06))*cu*(1-S(.055,.095,x+r*.05)); cuello=S(.26,.32,zz+r*.06)*(1-S(.50,.56,zz+r*.06))*cu*S(.40,.46,y)
    linea=(1-S(.010,.024,x+r*.014))*cb*S(.44,.50,zz)*(1-ore); ceja=np.exp(-((x-.030)**2+(y-.842)**2*1.0+(zz-.575)**2*.6)/.010**2)*cb; mejilla=cb*S(.028,.045,x)*(1-S(.735,.775,y+r*.03))*(1-ore); punta=S(.74,.86,co_+r*.12); ba=cb*(1-S(.70,.735,y+r*.02))
    cara=cb*(1-ore)*np.clip(1-S(.815,.845,y+r*.02+x*.35)+hoc,0,1)      # antifaz claro del husky
    bl=C(226,222,214); ng=C(33,30,30); v_=lambda c,k=.16: c*(1+r[:,None]*k)
    P={}
    P['Negra']=v_(mez(cap(C(34,31,31)),C(52,46,44),np.clip(pecho*.5+medio*.4,0,1)))
    g=mez(mez(cap(C(180,150,112)),C(150,118,82),lomo*.55+ore*.6),C(202,180,146),np.clip(pecho+panza*.8+ec*(1-punta)*.3+punta*.7+medio*.5,0,1)); P['Dorada']=v_(mez(g,C(196,170,134),hoc*.5))
    P['Chocolate']=v_(mez(mez(cap(C(80,58,45)),C(60,42,33),lomo*.4+ore*.6),C(108,82,64),np.clip(pecho*.6+medio*.6+hoc*.45,0,1)))
    ta=C(150,118,84); g=mez(cap(ta),C(180,154,120),np.clip(pecho*.8+panza*.7+medio*.4,0,1)); mont=np.clip(S(.49,.55,y+r*.14)*cu*(1-ec)*(1-S(.36,.44,zz+r*.1+(.62-y)*.5)*.75),0,1); g=mez(g,ng,np.clip(mont+ec*S(.02,.06,.09-np.abs(q[:,0])*0)*.0+ec*(.55+.45*punta)*S(-.25,.1,r+.05),0,1)); P['Pastor']=v_(mez(g,C(38,33,31),np.clip(hoc*.95+ore*.55+cb*S(.845,.87,y)*(1-ore)*.45+linea*.5,0,1)))
    gr=mez(cap(C(66,67,72)),C(44,44,48),lomo*S(.60,.66,y)); lado=S(.455,.50,y+r*.10); g=mez(cap(bl),gr,np.clip(lado*cu*(1-ec)*(1-pecho),0,1)); g=mez(g,gr,ec*np.clip(1-punta*.0-(1-S(.25,.7,co_))*.0,0,1)*.9); g=mez(g,C(120,121,125),np.clip(ec*(1-S(-.1,.2,r))*.6,0,1)); g=mez(g,gr,cb*(1-cara)); P['Husky']=v_(mez(g,bl,np.clip(ceja*1.0+medio+cara,0,1)),.1)
    ru=C(112,78,55); g=cap(C(32,29,29)); g=mez(g,ru,np.clip(medio*1.0+mejilla*.9+ceja*1.3+panza*.0,0,1)); P['Berna']=v_(mez(g,bl,np.clip(pecho+pie+linea+ba*(1-S(.02,.034,x))+hoc*(1-S(.018,.032,x+r*.01))+punta,0,1)),.1)
    g=cap(C(32,30,31)); P['Collie']=v_(mez(g,bl,np.clip(np.maximum(cuello,pecho*1.0)+medio*S(.0,.2,zz)+pie+linea*1.0+hoc*.95+punta+ba,0,1)),.1)
    return {k:np.clip(a,.03,1.02) for k,a in P.items()}
sube=lambda a: np.asarray(Image.fromarray(a.astype(np.float32)).resize((n,n),Image.BILINEAR))
mx,mn=B.max(2),B.min(2); sat=(mx-mn)/(mx+1e-4); L=B@np.array([.3,.59,.11],np.float32); dentro=sube(m[...,7]); den_m=S(.72,.9,dentro)*(sube(m[...,3])>.5)*(1-(sube(m[...,4])>.4))
tin=(1-S(.14,.24,sat))*S(.16,.36,L)*(1-N.gaussian_filter(den_m,1.5)); tin=N.gaussian_filter(tin,.8)[...,None]; det=(L/.87).clip(0,1.12)[...,None]
Pt=pinta(m.reshape(-1,8)); nc=(len(v)-co)//6
r0=co+np.arange(nc)*6; rz=(v[r0]+v[r0+1])/2; med=v[co:].reshape(nc,6,3).mean(1); aq=np.c_[med,cab_[r0],ore_[r0],col_[r0],colt[r0],np.zeros(nc)].astype(np.float32); Pc=pinta(aq)      # tono del mechón: el de su mitad, no el de la raíz
pe=np.asarray(Image.open(d+'/Pelo.png').convert('RGBA')).astype(np.float32); hoja=Image.new('RGB',(4*480,2*480)); hoja.paste(im.resize((480,480)),(0,0))
def dds(x): f=io.BytesIO(); x.save(f,'DDS',pixel_format='DXT1'); return f.getvalue()[128:]
rn=np.random.default_rng(5); colu=np.floor(u[r0,0]*8).astype(int)
for j,k in enumerate(Pt):
    a=Pt[k].reshape(lo,lo,3); a=np.stack([sube(a[...,c]) for c in range(3)],-1); a=B*(1-tin)+a*det*np.array([.91,.90,.875],np.float32)*tin; x=Image.fromarray((a.clip(0,1)*255).round().astype('u1')); x.save(f'{d}/Piel_{k}.png'); hoja.paste(x.resize((480,480)),((j+1)%4*480,(j+1)//4*480)); r=[]
    while True:
        y=x if x.size[0]>=4 else x.resize((4,4),Image.NEAREST); c=max(1,(x.size[0]+3)//4)**2*8; q=dds(y); r.append(q[len(q)-c:])
        if x.size[0]==1: break
        x=x.resize((x.size[0]//2,)*2,Image.BOX)
    open(f'{out}/Cuerpo_{k}.tex','wb').write(struct.pack('<4i',n,n,10,len(r))+b''.join(r))
    # cuatro tonos (k-medias) y a cuál va cada mechón
    g=Pc[k]; l=g.sum(1); c4=g[np.argsort(l)[(np.array([.04,.35,.65,.96])*(nc-1)).astype(int)]].copy()
    for _ in range(25):
        q=((g[:,None]-c4[None])**2).sum(2).argmin(1)
        for i in range(4):
            if (q==i).any(): c4[i]=g[q==i].mean(0)
    q=((g[:,None]-c4[None])**2).sum(2).argmin(1); nueva=(q*2+(colu&1)).astype('u1'); open(f'{out}/Pelo_{k}.bin','wb').write(c4.clip(0,1).astype('<f4').tobytes()+nueva.tobytes())
    t=pe.copy(); w=t.shape[1]//8
    for i in range(8): t[:,i*w:(i+1)*w,:3]*=c4[i//2].clip(0,1)
    Image.fromarray(t.clip(0,255).astype('u1')).save(f'{d}/Mechon_{k}.png'); print(k,(c4*235).round().astype(int).tolist(),np.bincount(q,minlength=4))
hoja.save(d+'/hoja_pelajes.jpg',quality=88)
np.savez(d+'/ver.npz',v=v,u=u,t=np.r_[T,z['pelo']],nt=len(T),co=co)
