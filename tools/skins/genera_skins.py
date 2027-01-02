# Genera los dibujos de las skins (repetibles, 512x512) y sus miniaturas. Uso: python genera_skins.py
import numpy as np, struct
from PIL import Image, ImageDraw, ImageFilter
import sys, os
N=int(sys.argv[1]) if len(sys.argv)>1 else 1024; B0=512; K=N//B0; SAL=sys.argv[2] if len(sys.argv)>2 else 'skins'; os.makedirs(SAL,exist_ok=True); rng=np.random.default_rng(7); rng2=np.random.default_rng(99)     # K: cuántas veces más fino que el original; los dibujos quedan iguales, con más detalle
def blanco():     # el mismo ruido de siempre en lo grueso, y detalle nuevo en lo fino
    w0=np.fft.fft2(rng.standard_normal((B0,B0)))
    if K==1: return w0
    w=np.fft.fft2(rng2.standard_normal((N,N))); h=B0//2; i=np.r_[0:h,N-h+1:N]; j=np.r_[0:h,B0-h+1:B0]; w[np.ix_(i,i)]=w0[np.ix_(j,j)]*K; return w
def ruido(f,ancho=.5,ex=1.,ey=1.):   # ruido que repite sin costuras (filtro en frecuencia)
    w=blanco(); k=np.fft.fftfreq(N)*N; kx,ky=np.meshgrid(k*ex,k*ey); r=np.hypot(kx,ky)+1e-6
    n=np.fft.ifft2(w*np.exp(-(np.log(r/f))**2/(2*ancho**2))).real; return (n-n.mean())/n.std()
def u(n): return (np.argsort(np.argsort(n.ravel())).reshape(n.shape)/(N*N-1)).astype(float)     # a 0..1 parejo
def mez(a,b,t): t=np.clip(t,0,1)[...,None]; return a*(1-t)+b*t
def c(h): return np.array([int(h[i:i+2],16) for i in (0,2,4)],float)/255
def lleno(h): return np.ones((N,N,3))*c(h)
def paso(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def rampa(t,cs): t=np.clip(t,0,.9999)*(len(cs)-1); i=t.astype(int); f=(t-i)[...,None]; C=np.array([c(x) for x in cs]); return C[i]*(1-f)+C[i+1]*f
Y,X=np.mgrid[0:N,0:N]/N
def camo(cs,f=7):
    im=lleno(cs[0]);
    for h,q in zip(cs[1:],(.52,.66,.80)): im=mez(im,lleno(h),paso(u(ruido(f,.35)+.35*ruido(f*4,.4)),q-.006,q+.006))
    return im*(1+.035*ruido(120,.5))[...,None]
def voronoi(n):
    p=rng.random((n,2)); d=np.full((N,N,2),9.); idx=np.zeros((N,N),int)
    for i,(a,b) in enumerate(p):
        dx=np.abs(X-a); dx=np.minimum(dx,1-dx); dy=np.abs(Y-b); dy=np.minimum(dy,1-dy); e=np.hypot(dx,dy); m=e<d[...,0]
        d[...,1]=np.where(m,d[...,0],np.minimum(d[...,1],e)); idx[m]=i; d[...,0]=np.where(m,e,d[...,0])
    return d[...,0],d[...,1]-d[...,0],idx
def sellos(dib,cant,tmin,tmax,sep):  # reparte figuras sin chocar, repitiendo en los bordes
    S=2; L=Image.new('L',(N*S*3,N*S*3)); ps=[]; t=0
    while len(ps)<cant and t<4000:
        t+=1; x,y=rng.random(2); r=rng.uniform(tmin,tmax)
        if all(np.hypot(min(abs(x-a),1-abs(x-a)),min(abs(y-b),1-abs(y-b)))>(r+q)*sep for a,b,q in ps): ps.append((x,y,r))
    for x,y,r in ps:
        g=rng.uniform(0,360); f=Image.new('L',(400,400)); dib(ImageDraw.Draw(f)); f=f.rotate(g,Image.BICUBIC); k=int(2*r*N*S); f=f.resize((k,k),Image.LANCZOS)
        for i in range(3):
            for j in range(3): L.paste(255,(int((x+i)*N*S-k/2),int((y+j)*N*S-k/2)),f)
    return np.asarray(L.crop((N*S,N*S,2*N*S,2*N*S)).resize((N,N),Image.LANCZOS))/255.
def huella(d):
    d.ellipse((120,190,280,340),255)
    for a,b,p,q in ((50,120,115,215),(115,50,185,150),(215,50,285,150),(285,120,350,215)): d.ellipse((a,b,p,q),255)
def flor(d):
    for k in range(5):
        a=np.radians(72*k-90); x,y=200+95*np.cos(a),200+95*np.sin(a); d.ellipse((x-72,y-72,x+72,y+72),255)
    d.ellipse((165,165,235,235),0)
S={}; E={}
S['bosque']=camo(['4a5230','2c3a1e','6d6844','1d1a12'])
S['invierno']=camo(['dfe4e6','aab6bd','f6f8f8','6f7d86'])
S['desierto']=camo(['b79b6c','93754a','d2bd92','5f4a30'])
r=u(ruido(2.2,.35,.35,1.6)+.18*ruido(9,.4,.25,1.6)); anillos=.5+.5*np.sin(2*np.pi*r*11); fibra=u(ruido(90,.5,.05,1.2)); S['madera']=rampa(np.clip(.12+.62*anillos**1.6+.26*(fibra-.5),0,1),['1d0e06','4a2410','7a4218','b0713a'])
o=u(ruido(6,.6)+.6*ruido(24,.6)+.35*ruido(90,.6)); S['oxido']=rampa(o,['2a2422','4a3027','7a3d1c','a8541f','c9772f'])*(1+.09*ruido(160,.6))[...,None]
g=16*K; ix=(X*N//(g)).astype(int); iy=(Y*N//(g)).astype(int); fx=(X*N%g)/g; fy=(Y*N%g)/g; h=((ix+iy)%4)<2; S['carbono']=(.035+.085*np.where(h,np.sin(np.pi*fx),np.sin(np.pi*fy)*.55))[...,None]*np.array([1,1.03,1.1])
warp=.05*ruido(2.5,.35)+.012*ruido(10,.4); st=np.sin(2*np.pi*(6*(Y+warp)))+.35*ruido(5,.4,1.4,.5); S['tigre']=mez(rampa(u(ruido(4)),['c85f10','e8841f','f3a545']),lleno('0d0806'),paso(st,.42,.6))*(1+.05*ruido(140,.5,.2,1))[...,None]
d1,b,_=voronoi(46); b=b+.004*ruido(20,.5); gri=np.exp(-(np.clip(b,0,1)/.010)**2); bordeM=b.copy(); S['magma']=mez(rampa(u(ruido(12)),['0d0b0b','1c1716','2b2220']),lleno('ff7a1a'),gri); E['magma']=rampa(np.clip(gri*1.1,0,1),['000000','8c1500','ff5a0a','ffc040'])*np.clip(gri*1.5,0,1)[...,None]
n1=u(ruido(3,.45)+.4*ruido(9,.5)); n2=u(ruido(3,.45)+.4*ruido(11,.5)); neb=(n1,n2); gal=rampa(n1,['05040f','120b33','3a1670','8a2d9c','e06aa8'])*.8+rampa(n2,['000000','000008','0a2a6a','1c8ab8'])*.6
es=np.zeros((N,N)); q=rng.integers(0,B0,(420,2))*K; es[q[:,0],q[:,1]]=rng.random(420)**3; F=np.fft.fft2(es); k=np.fft.fftfreq(N); G=np.exp(-2*(np.pi**2)*(k[:,None]**2+k[None]**2)*(1.1*K)**2); es=np.clip(np.fft.ifft2(F*G).real*K*K*9,0,1); S['galaxia']=np.clip(gal+es[...,None],0,1); E['galaxia']=np.clip(gal**1.6*.55+es[...,None],0,1)
d1,b,_=voronoi(26); gr=np.exp(-(np.clip(b+.003*ruido(30),0,1)/.004)**2); S['hielo']=mez(rampa(u(ruido(5)+.4*ruido(20)),['5fa8d0','93cfe8','c9ecf7','eefbff']),lleno('ffffff'),gr*.85)
fil=16; yy=Y*fil; f0=np.floor(yy).astype(int); mejor=np.zeros((N,N)); alto=np.full((N,N),-1.)
for k in (1,0,-1):
    f=f0+k; cx=(X*12+.5*(f%2)); dx=cx-np.floor(cx)-.5; dy=yy-f; rr=np.hypot(dx/.56,dy/1.35); m=(rr<1)&(dy>=0)&(alto<0); mejor=np.where(m,1-rr,mejor); alto=np.where(m,rr,alto)
S['dragon']=rampa(np.clip(1-alto,0,1)**.7*.85+.1*u(ruido(8)),['03140f','0a3d2c','14805a','6fe0a0'])
hu=sellos(huella,17,.055,.08,1.0); S['huellitas']=mez(rampa(u(ruido(4)),['f7a8c4','fbbdd2','fdd3e1']),lleno('ffffff'),hu)
fl=sellos(flor,24,.04,.085,.95); pe=sellos(lambda d:d.ellipse((140,60,260,340),255),40,.012,.02,1.1); S['cerezo']=mez(mez(rampa(u(ruido(5)),['0f1020','171a33','1f2447']),lleno('f08cb4'),pe),mez(lleno('ffb7d3'),lleno('ff7fae'),u(ruido(20))),fl)
orden=['bosque','invierno','desierto','madera','oxido','carbono','tigre','magma','galaxia','hielo','dragon','huellitas','cerezo']
def im(a): return Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8))
# ---- skins con luz: la capa (_capa.png) es el dibujo del arma, con huecos donde brilla; por los huecos corre el fondo (.jpg)
A={}; B={}
def capa(rgb,luz): return np.concatenate([np.clip(rgb,0,1),1-np.clip(luz,0,1)[...,None]],-1)
def corre(a,dx,dy): return np.roll(np.roll(a,int(dx*N),1),int(dy*N),0)
def remol(a,f,q):    # retuerce un dibujo sin perder la repetición
    q=q*K
    wx=(X*N+q*ruido(f,.35)).astype(int)%N; wy=(Y*N+q*ruido(f,.35)).astype(int)%N; return a[wy,wx]
# magma: placas de roca flotando en lava
lav=u(remol(ruido(4,.4)+.55*ruido(11,.4),3,34)); A['magma']=rampa(lav**1.5,['3a0300','8c1200','d82c00','ff4a04','ff7a10','ffc050'])
bb=remol(np.clip(bordeM,0,1),6,13); pl=paso(ruido(5,.4),.75,1.4); an=bb-.020*(1+.55*ruido(7,.4))+.0
gm=np.maximum(1-paso(an,-.004,.016),pl*(1-paso(an,.02,.075))); hal=np.exp(-np.clip(an,0,1)/.022)*.33
roca=rampa(u(ruido(14)+.6*ruido(45)),['070505','141010','2a211e','40322c']); B['magma']=capa(roca+hal[...,None]*np.array([.5,.10,0]),np.maximum(gm,hal))
# galaxia: nubes encendidas y estrellas
A['galaxia']=np.clip(rampa(u(remol(ruido(3,.4),2.5,40)),['1a0a50','3a1ad0','8a2cff','ff4fd8','ff9ae8','40b0ff','1a0a50']),0,1)
nub=u(remol(ruido(3,.4)+.5*ruido(8,.45)+.25*ruido(20,.5),3,30)); 
def estrellas(c0,s0,g0,ex):
    e=np.zeros((N,N)); q=rng.integers(0,B0,(c0,2))*K; s0=s0*K; e[q[:,0],q[:,1]]=rng.random(c0)**ex; G=np.exp(-2*(np.pi**2)*(k[:,None]**2+k[None]**2)*s0**2); return np.clip(np.fft.ifft2(np.fft.fft2(e)*G).real*g0*K*K,0,1)
k=np.fft.fftfreq(N); est=np.maximum(estrellas(520,1.0,8,2),estrellas(38,2.1,42,.6)); B['galaxia']=capa(rampa(nub,['030208','0a0620','1c0d4a','3a1670'])+est[...,None]*.6,np.maximum(paso(nub,.50,1.)**1.3*.85,est))
# hielo: grietas por las que pasa un destello
_,b1,_=voronoi(24); _,b2,_=voronoi(70); b1=remol(np.clip(b1,0,1),6,9); b2=remol(np.clip(b2,0,1),9,5); vet=np.maximum(np.exp(-(b1/.016)**2),np.exp(-(b2/.006)**2)*.55); hon=np.exp(-b1/.05)*.42
f=(X+Y+.07*ruido(2,.3))%1; ol=.30+1.*np.exp(-((f-.5)/.13)**2)+.5*np.exp(-((f-.85)/.05)**2); A['hielo']=mez(lleno('0c8cf0'),lleno('d8fbff'),paso(ol,.45,1.2))*np.clip(ol,0,1)[...,None]
B['hielo']=capa(rampa(np.clip(.65*u(ruido(3,.4)+.35*ruido(16))+.35*(1-np.exp(-b1/.12)),0,1),['0f4a78','2f86b8','6cbfe2','b4e4f6','eefbff']),np.maximum(vet,hon))
# dragón: energía verde entre las escamas
v=u(ruido(3,.35)); ond=.5+.5*np.sin(2*np.pi*(2*Y+.9*v)); A['dragon']=rampa(np.clip(.08+.92*ond**2,0,1),['032a18','078a48','18e07a','8affb0','f0ffb0'])
al=np.clip(alto,0,1); B['dragon']=capa(rampa((1-al)**.8*.8+.2*u(ruido(9)),['010806','06241c','0f5a42','2f9a74']),np.maximum(paso(al,.80,.98),paso(al,.45,.9)*.28))
# circuito
from PIL import ImageDraw as ID
k=4*K; G=B0*k; im0=Image.new('L',(G*2,G*2)); d=ID.Draw(im0); cel=32*k; ocup=set()
def linea(ps,w):
    for i in range(-1,2):
        for j in range(-1,2):
            q=[(x*cel+i*G+G/2,y*cel+j*G+G/2) for x,y in ps]; d.line(q,fill=255,width=w,joint='curve')
            for x,y in (q[0],q[-1]): d.ellipse((x-9*k/2,y-9*k/2,x+9*k/2,y+9*k/2),fill=255); d.ellipse((x-4*k/2,y-4*k/2,x+4*k/2,y+4*k/2),fill=0)
for _ in range(400):
    x,y=rng.integers(0,16,2); a=rng.integers(0,8); ps=[(x,y)]; ce=[(x%16,y%16)]
    for t in range(rng.integers(2,6)):
        dx,dy=[(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1),(0,-1),(1,-1)][a]; x+=dx; y+=dy; ps.append((x,y)); ce.append((x%16,y%16))
        if rng.random()<.45: a=(a+rng.choice([-1,1]))%8
    if len(set(ce))<len(ce) or any(q in ocup for q in ce): continue
    ocup|=set(ce); linea(ps,4*k)
ci=np.asarray(im0.crop((G//2,G//2,G//2+G,G//2+G)).filter(ImageFilter.MaxFilter(8*K+1)).resize((N,N),Image.LANCZOS))/255.
pu=(2*Y+.10*np.sin(2*np.pi*X)+.35*u(ruido(2,.3)))%1; pul=np.exp(-((pu-.5)/.10)**2)
A['neon']=mez(rampa((Y+.12*np.sin(2*np.pi*X))%1,['00c8ff','2a5cff','c020ff','ff2f9a','c020ff','2a5cff','00c8ff'])*.42,lleno('e8fbff'),pul*.95)
cig=np.asarray(Image.fromarray((ci*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5*K)))/255.
B['neon']=capa(rampa(u(ruido(6)),['060a16','0c1428','142040']),np.maximum(ci,np.clip(cig*.55,0,1)))
# lluvia digital: columnas que caen
cols=32; fase=rng.random(cols); it=(X*cols).astype(int); lar=rng.uniform(.55,1.,cols)
cae=(Y+fase[it])%1; br=np.clip((cae-(1-lar[it]))/lar[it],0,1)**2.2; A['digital']=mez(lleno('02200c'),lleno('14e85c'),br); A['digital']=mez(A['digital'],lleno('d8ffe4'),paso(cae,.955,.975))
gl=np.zeros((N,N)); c0=N//cols
for i in range(cols):
    for j in range(cols):
        m=rng.random((6,3))<.55; m=np.concatenate([m,m[:,1::-1]],1) if rng.random()<.6 else rng.random((6,5))<.5; q=np.kron(m,np.ones((2*K,2*K)))[:12*K,:10*K]; y0,x0=j*c0+2*K,i*c0+3*K; gl[y0:y0+q.shape[0],x0:x0+q.shape[1]]=q
glg=np.asarray(Image.fromarray((gl*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4*K)))/255.; B['digital']=capa(lleno('030a06'),np.maximum(gl,glg*.35))
# rayos: dos redes que se cruzan
def humo(f): n=np.abs(ruido(f,.35)+.5*ruido(f*2.1,.35)+.25*ruido(f*4.3,.35)); return 1-u(n)
def filo(f,an):       # descargas: por donde el ruido cruza cero
    n=remol(ruido(f,.35)+.22*ruido(f*3,.4)+.14*ruido(f*8,.4),14,5); return np.exp(-(np.abs(n)/an)**1.1)
ma=u(remol(ruido(3.5,.4),3,30)); A['rayos']=rampa(paso(ma,.30,.98),['12053a','4a18d8','6a6cff','6fe8ff','ffffff'])
ray=np.maximum(filo(2.,.10),filo(3.2,.07)*.85); B['rayos']=capa(rampa(u(ruido(4,.4)+.5*ruido(12)),['040210','0d0628','1c0f48','2e1a6a']),np.maximum(ray,filo(2.,.45)*.34))
def arco(): return np.stack([.5+.5*np.cos(2*np.pi*(X+Y-q)) for q in (0,1/3,2/3)],-1)
to=(X+Y+.16*ruido(1.6,.3))%1; A['arcoiris']=rampa(to,['3a10d0','a020e8','ff3a9c','ffb060','40e8c0','1890ff','3a10d0']); B['arcoiris']=capa(lleno('201040'),.16+.60*paso(ruido(2.2,.35,.5,1.4),-.2,1.5))
def junta(k): b=B[k]; return A[k]*(1-b[...,3:])+b[...,:3]*b[...,3:]
for k in A: S[k]=junta(k)
S['arcoiris']=np.stack([.55+.45*np.cos(2*np.pi*(X*1.33+Y*.3-q)) for q in (0,1/3,2/3)],-1)
# ======== tanda 2: más skins ========
k=np.fft.fftfreq(N)
def sombra(m,s): return np.asarray(Image.fromarray((np.clip(np.tile(m,(3,3)),0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(s*K)))[N:2*N,N:2*N]/255.
def sellos2(dibs,cant,tmin,tmax,sep,giro=(0,360)):   # como sellos, con varias tintas por figura
    Q=2; Ls=[Image.new('L',(N*Q*3,N*Q*3)) for _ in dibs]; ps=[]; t=0
    while len(ps)<cant and t<4000:
        t+=1; x,y=rng.random(2); r=rng.uniform(tmin,tmax)
        if all(np.hypot(min(abs(x-a),1-abs(x-a)),min(abs(y-b),1-abs(y-b)))>(r+q)*sep for a,b,q in ps): ps.append((x,y,r))
    for x,y,r in ps:
        g=rng.uniform(*giro); k=int(2*r*N*Q)
        for d,L in zip(dibs,Ls):
            f=Image.new('L',(400,400)); d(ImageDraw.Draw(f)); f=f.rotate(g,Image.BICUBIC).resize((k,k),Image.LANCZOS)
            for i in range(3):
                for j in range(3): L.paste(255,(int((x+i)*N*Q-k/2),int((y+j)*N*Q-k/2)),f)
    return [np.asarray(L.crop((N*Q,N*Q,2*N*Q,2*N*Q)).resize((N,N),Image.LANCZOS))/255. for L in Ls]
def trazo(d,ps,w): d.line(ps,fill=255,width=w,joint='curve'); [d.ellipse((x-w/2,y-w/2,x+w/2,y+w/2),fill=255) for x,y in ps]
def corazon(n=60): return [(200+9.2*16*np.sin(t)**3,190-9.2*(13*np.cos(t)-5*np.cos(2*t)-2*np.cos(3*t)-np.cos(4*t))) for t in np.linspace(0,2*np.pi,n)]
# ---- sin brillo
w=6*(Y+.055*ruido(2.2,.35)+.02*ruido(6,.4))+.3*ruido(3,.4); on=.5+.5*np.sin(2*np.pi*w*3); S['damasco']=rampa(np.clip(on**1.3*.8+.2*u(ruido(70,.4)),0,1),['23262b','4a5058','8d959e','cfd6dc'])
ve=np.minimum(np.abs(remol(ruido(2.2,.35),4,16)),np.abs(remol(ruido(4.,.35),4,12))*1.9+.02); S['marmol']=mez(rampa(u(ruido(4)+.4*ruido(16)),['08080a','121216','20202a']),rampa(u(ruido(9)),['b07a22','f0c050','fff0b0']),np.exp(-(ve/.05)**1.3))
_,_,ii=voronoi(150); d1,b,_=voronoi(120); an=d1*(1+.18*ruido(16,.4)); rin=np.exp(-((an-.036)/.0105)**2)*paso(ruido(20,.35),-1.1,-.4); S['leopardo']=mez(mez(rampa(u(ruido(5)),['c98a3c','dfa655','efc27c']),lleno('8c4f1c'),paso(.030-an,0,.006)*.75),lleno('140b06'),np.clip(rin*1.6,0,1))
zz=np.sin(2*np.pi*(5*(X+.09*ruido(2.2,.35)+.015*ruido(8,.4))))+.25*ruido(4,.4); S['cebra']=mez(rampa(u(ruido(6)),['e6e2da','f6f4ef']),lleno('0d0c0d'),paso(zz,-.06,.06))
a1=(X+Y)*14; b1=(X-Y)*14; esc=np.minimum(np.abs(a1-np.round(a1)),np.abs(b1-np.round(b1))); ca=np.floor(a1).astype(int)%7; cb=np.floor(b1).astype(int)%7; di=np.maximum(np.abs(ca-3),np.abs(cb-3)); ve_=rng.random((14,14))[np.floor(a1).astype(int)%14,np.floor(b1).astype(int)%14]
S['serpiente']=np.where((di<=1)[...,None],c('3a2a16'),np.where((di==2)[...,None],c('d8c27a'),c('7d7440')))*(.8+.25*ve_)[...,None]*(.30+.70*paso(esc,.02,.24))[...,None]
def pixel(cs,g=16*K):
    im0=lleno(cs[0]); n=N//g; f=ruido(4.5,.4)+.7*ruido(11,.45)
    for h_,q in zip(cs[1:],(.42,.64,.84)): m=f[g//2::g,g//2::g]; m=(u(np.kron(m,np.ones((g,g))))>q); im0=np.where(m[...,None],c(h_),im0); f=np.roll(f,(61*K,97*K),(0,1))
    return im0*(1+.025*ruido(130))[...,None]
S['urbano']=pixel(['8b9096','5b6067','c4c8cc','24272b']); S['selva']=pixel(['5f6b3c','36441f','93945c','191d10'])
cu=remol(ruido(34,.35),20,4); S['cuero']=rampa(np.clip(.5+.13*cu+.16*ruido(3),0,1),['241006','4a2411','71391b','965428'])*(1-.30*paso(cu,.9,2.))[...,None]
gr0=rampa(u(ruido(3)),['15151c','22222e'])
for q_,h_ in enumerate(['ff2d78','18d3ff','ffd21e','7dff3a','ff6a13','a03cff']):
    n_=ruido(5,.4)+.18*ruido(26,.4); m=paso(n_,1.02,1.08); go=sellos(lambda d:d.ellipse((40,40,360,360),255),26,.004,.02,1.2); gr0=mez(gr0,lleno(h_),np.maximum(m,go))
S['grafiti']=gr0*(1+.03*ruido(60))[...,None]
ol=np.full((N,N),-1.); yy=Y*16
for k_ in (0,-1):
    f=np.floor(yy)+k_+1; cx=X*8+.5*(f%2); dx=(cx-np.floor(cx)-.5)*2; dy=(f-yy)*1.; rr=np.hypot(dx,dy*1.); m=(rr<1)&(ol<0); ol=np.where(m,rr,ol)
an_=np.where(ol<0,0,ol); S['olas']=mez(lleno('12386b'),lleno('eef3f2'),paso(np.abs((an_*3)%1-.5),.24,.32))
def cal(d): d.ellipse((85,50,315,270),255); d.rounded_rectangle((135,225,265,335),24,fill=255)
def calh(d): d.ellipse((118,140,186,215),255); d.ellipse((214,140,282,215),255); d.polygon([(200,212),(183,248),(217,248)],255); [d.rectangle((x_,280,x_+7,335),255) for x_ in (160,184,208,232)]
k1,k2=sellos2([cal,calh],17,.065,.10,.95,(-35,35)); S['calaveras']=mez(mez(rampa(u(ruido(4)+.4*ruido(18)),['0c0c0f','17171d','24242d']),rampa(u(ruido(12)),['b8ad95','ddd4bd','efe9d8']),k1),lleno('0c0c0f'),k2)
def mar(d): d.ellipse((60,70,205,215),255); d.ellipse((195,70,340,215),255); d.ellipse((95,195,205,320),255); d.ellipse((195,195,305,320),255)
def marb(d): d.rounded_rectangle((191,95,209,310),9,fill=255); trazo(d,[(200,100),(170,45)],7); trazo(d,[(200,100),(230,45)],7); d.ellipse((95,105,150,160),255); d.ellipse((250,105,305,160),255)
m1,m2=sellos2([mar,marb],19,.05,.095,1.); S['mariposas']=mez(mez(rampa(u(ruido(4)),['c9b6f2','dccdf9','efe6ff']),rampa(u(ruido(5)),['7a4fe0','ff7ac0','ffb070']),m1),lleno('2d1b55'),m2)
quietas=['damasco','marmol','leopardo','cebra','serpiente','urbano','selva','cuero','grafiti','olas','calaveras','mariposas']
# ---- con brillo, quietas
def halo(m,s,f): return np.maximum(m,np.clip(sombra(m,s)*f,0,1))
piedra=rampa(u(ruido(6)+.6*ruido(30)),['14161a','23272d','383e46'])
def runa(d):
    pt=[(130,60),(270,60),(130,200),(270,200),(130,340),(270,340),(200,60),(200,340),(200,130),(200,270)]
    trazo(d,[(rng.choice([130,200,270]),50),(rng.choice([130,200,270]),350)],38)
    for _ in range(rng.integers(2,4)): p=rng.integers(0,len(pt),2); trazo(d,[pt[p[0]],pt[p[1]]],38)
Lr=Image.new('L',(N*2,N*2))
for i in range(6):
    for j in range(6):
        f=Image.new('L',(400,400)); runa(ImageDraw.Draw(f)); t=int(N*2/6); f=f.resize((t-44*K,t-44*K),Image.LANCZOS); Lr.paste(f,(i*t+22*K,j*t+22*K))
ru=np.asarray(Lr.resize((N,N),Image.LANCZOS))/255.
A['runas']=rampa(u(ruido(3)),['0890ff','20e0ff','b0fff4']); B['runas']=capa(piedra,halo(ru,6,.75))
def hexa(nx,ny):
    x_=X*nx; y_=Y*ny; d_=np.full((N,N),9.); e_=np.full((N,N),9.); idc=np.zeros((N,N))
    for ox,oy in ((0,0),(.5,.5)):
        for i in (-1,0,1):
            for j in (-1,0,1):
                cx=np.floor(x_)+i+ox; cy=np.floor(y_)+j+oy; dd=np.hypot((x_-cx)*1.0,(y_-cy)*1.732*(nx/ny)*(ny/nx)); m=dd<d_; e_=np.where(m,d_,np.minimum(e_,dd)); idc=np.where(m,(cx%nx)*31+(cy%ny)*17+ox*7,idc); d_=np.where(m,dd,d_)
    return e_-d_,d_,idc
hb,hd,hid=hexa(7,4); az=(np.sin(hid*12.9898)*43758.5453)%1; lle=paso(az,.62,.66)*paso(hb,.10,.16); A['panal']=rampa(np.clip(.35+.65*u(ruido(4)),0,1),['ff6a00','ffa114','ffd860']); B['panal']=capa(rampa(u(ruido(8)),['1a1006','2a1a0a','3a2510'])*(0.5+.5*paso(hb,.05,.3))[...,None],np.maximum(1-paso(hb,.05,.10),lle*(.35+.55*(1-paso(hd,0,.5)))))
st1=np.maximum(estrellas(700,.9,8,2),estrellas(60,1.9,36,.7)); Lc=Image.new('L',(N*6,N*6)); dc=ImageDraw.Draw(Lc); pun=[(rng.random(),rng.random()) for _ in range(30)]
for i,(x_,y_) in enumerate(pun):
    cer=sorted(range(30),key=lambda j:np.hypot((pun[j][0]-x_+.5)%1-.5,(pun[j][1]-y_+.5)%1-.5))[1:2+i%2]
    for j in cer:
        dx=(pun[j][0]-x_+.5)%1-.5; dy=(pun[j][1]-y_+.5)%1-.5
        for ox in (0,1,2):
            for oy in (0,1,2): dc.line([((x_+ox)*N*2,(y_+oy)*N*2),((x_+dx+ox)*N*2,(y_+dy+oy)*N*2)],fill=150,width=3*K); dc.ellipse(((x_+ox)*N*2-9*K,(y_+oy)*N*2-9*K,(x_+ox)*N*2+9*K,(y_+oy)*N*2+9*K),fill=255)
co_=np.asarray(Lc.crop((N*2,N*2,N*4,N*4)).resize((N,N),Image.LANCZOS))/255.
A['estrellas']=rampa(u(ruido(3)),['7ab4ff','dfeaff','fff2c8']); B['estrellas']=capa(rampa(u(ruido(3)+.3*ruido(9)),['02040f','071233','102358']),np.maximum(st1,halo(co_,4,.5)))
def rad(d): [d.pieslice((40,40,360,360),a_,a_+60,fill=255) for a_ in (-30+0,90,210)]; d.ellipse((135,135,265,265),0); d.ellipse((165,165,235,235),255)
sy=sellos(rad,11,.075,.125,1.0); man_=ruido(7,.4)+.2*ruido(24); sal=paso(man_,1.75,1.83)*(1-paso(sombra(sy,16),.02,.10)); A['radiactivo']=rampa(u(ruido(4)),['3cff00','b4ff1e','f0ff5a']); B['radiactivo']=capa(rampa(u(ruido(5)+.5*ruido(30)),['0c0f0a','181d13','272e1e']),np.maximum(halo(sy,6,.6),halo(sal,4,.6)))
def cora(d): p=corazon(); d.line(p,fill=255,width=30,joint='curve'); 
hc=sellos(cora,17,.05,.095,1.02,); A['corazones']=rampa(u(ruido(2.5)),['ff1e6e','ff5ab4','c44bff']); B['corazones']=capa(rampa(u(ruido(5)),['12030c','210716','340b24']),halo(hc,6,.8))
d1,b,idv=voronoi(34); fac=(np.sin(idv*7.13)*999)%1; A['cristal']=rampa(u(ruido(3)),['7a28ff','c06bff','f0c8ff']); B['cristal']=capa(rampa(np.clip(.25*fac+.75*paso(b,0,.16)*fac+.1*u(ruido(4)),0,1),['0f0528','32107a','7a3ad8','d8b0ff']),np.maximum(np.exp(-(b/.007)**2),np.exp(-b/.03)*.45))
gx=np.minimum((X*8)%1,1-(X*8)%1); gy=np.minimum((Y*8)%1,1-(Y*8)%1); lin=np.maximum(np.exp(-(gx/.045)**2),np.exp(-(gy/.045)**2)); nudo=np.exp(-((np.hypot(gx,gy))/.13)**2)
A['rejilla']=rampa(.5+.5*np.sin(2*np.pi*(X+Y)),['ff1fb4','9a3cff','18e0ff']); B['rejilla']=capa(lleno('07030f'),np.clip(np.maximum(halo(lin,5,.6),nudo),0,1))
def hoja_(d): d.polygon([(200,30),(262,130),(270,230),(200,370),(130,230),(138,130)],255); d.line((200,60,200,360),fill=0,width=8)
ho=sellos(hoja_,42,.06,.11,.62); luc=estrellas(46,3.2,95,.5); luh=estrellas(46,1.6,0,1); A['luciernagas']=mez(rampa(u(ruido(3)),['c8ff3c','fff07a','ffd040']),lleno('1c9a44'),ho*(1-np.clip(sombra(np.maximum(np.maximum(luc,np.roll(luc,(170*K,230*K),(0,1))),np.roll(luc[::-1],(90*K,60*K),(0,1))),7)*3,0,1))); B['luciernagas']=capa(mez(rampa(u(ruido(4)),['020805','06160c']),rampa(u(ruido(7)),['0c2a16','17482a','23663c']),ho),np.clip(np.maximum(halo(np.maximum(np.maximum(luc,np.roll(luc,(170*K,230*K),(0,1))),np.roll(luc[::-1],(90*K,60*K),(0,1))),7,2.2),ho*.16),0,1))
hh=sellos(huella,17,.05,.085,1.02); A['huellasluz']=rampa(u(ruido(2.5)),['14ffd0','40c0ff','b0fff0']); B['huellasluz']=capa(rampa(u(ruido(5)),['04121a','08202c','0d3040']),halo(hh,6,.6))
_,bc,_=voronoi(60); bc=remol(np.clip(bc,0,1),7,10); A['brasas']=rampa(u(ruido(4)+.4*ruido(14)),['8c0a00','ff2a00','ff8a1a','ffd070']); B['brasas']=capa(rampa(u(ruido(10)+.7*ruido(50)),['050505','121111','24211f','3a3532']),np.maximum(np.exp(-(bc/.010)**2),np.exp(-bc/.03)*.40*paso(ruido(3),-.4,.8)))
# ---- con brillo y movimiento
cor=u(remol(ruido(5,.35,1,.18),2.5,46)); A['aurora']=rampa(u(remol(ruido(2.4,.35),2.5,40)),['04122a','08d08a','4affb0','20a0ff','8a3cff','ff4ab0','04122a']); B['aurora']=capa(rampa(Y*0+u(ruido(3)),['01030c','040a1e']),np.maximum(paso(cor,.35,1.)**1.2*.95,estrellas(420,.9,8,2)*.9))
def causti(f): n=remol(ruido(f,.3),f,11); return np.exp(-(np.abs(n)/.13)**1.0)
A['oceano']=rampa(u(remol(ruido(4,.4),3,24)),['001a3a','0060a0','10c0e0','a0fff4','ffffff']); B['oceano']=capa(rampa(u(ruido(3)),['01101f','032a48','07486e']),np.clip(np.maximum(causti(4),causti(6)*.7)+.16,0,1))
def bur(d): d.ellipse((60,60,340,340),outline=255,width=26); d.ellipse((120,115,175,165),255)
bu=np.maximum(sellos(bur,16,.05,.10,.95),sellos(bur,34,.014,.035,1.1)); A['veneno']=rampa(u(remol(ruido(4,.4),3,26)),['140030','5a00b0','30ff40','c8ff50','30ff40','5a00b0']); B['veneno']=capa(rampa(u(ruido(4)+.4*ruido(14)),['06020c','14061f','260b38']),np.maximum(halo(bu,6,.5),paso(u(remol(ruido(4,.4),3,20)),.62,1.)*.6))
lla=u(remol(ruido(6,.4,1.5,.42),3,30)+.35*ruido(14,.4,1.3,.5)); A['fuegoazul']=rampa(u(remol(ruido(4,.4,1.4,.6),3,22)+.3*ruido(12,.4)),['00061e','0028c8','1a86ff','7ae0ff','ffffff']); B['fuegoazul']=capa(rampa(u(ruido(12)),['030408','080b14']),paso(lla,.38,.92)**1.1)
rio=np.minimum(np.abs(remol(ruido(2.6,.35),4,20)),np.abs(remol(ruido(4.4,.35),4,14))*1.5); A['oroliquido']=rampa(u(remol(ruido(4,.4)+.5*ruido(10),3,30)),['3a1c00','a05c08','f0a820','ffe27a','fffbe0']); B['oroliquido']=capa(rampa(u(ruido(5)+.5*ruido(30)),['050506','0e0e11','1c1c22']),np.maximum(1-paso(rio,.10,.24),np.exp(-rio/.22)*.25))
va=np.minimum(np.minimum(np.abs(remol(ruido(2.4,.35),7,12)),np.abs(remol(ruido(4.2,.35),7,9))*1.3),np.abs(remol(ruido(8,.35),9,6))*1.9); A['venas']=rampa(u(remol(ruido(3,.35),3,24)),['200000','780008','e00c18','ff5040','ffb0a0']); B['venas']=capa(rampa(u(ruido(5)+.5*ruido(22)),['0c0304','1d0709','330d10']),np.maximum(np.exp(-(va/.10)**2),np.exp(-va/.35)*.32))
cols=24; fas=rng.random(cols); it2=(X*cols).astype(int); fx2=np.abs((X*cols)%1-.5); ca2=(Y+fas[it2])%1; col2=paso(ca2,.45,.985)**2.4*(1-paso(ca2,.985,1.)); A['meteoros']=1.25*mez(rampa(X*0+fas[it2],['2a50ff','20d0ff','c060ff']),lleno('ffffff'),paso(ca2,.93,.975))*col2[...,None]
B['meteoros']=capa(rampa(u(ruido(3)+.3*ruido(10)),['02030c','070c24','0f1a44']),np.maximum(np.exp(-(fx2/.19)**2),estrellas(300,.8,7,2)*0))
sc=.5+.5*np.sin(2*np.pi*Y*64); A['holograma']=rampa((X+Y+.10*ruido(2,.3))%1,['00121e','10e8ff','d0ffff','ff5ae0','6a5cff','00121e']); B['holograma']=capa(lleno('04141c'),.12+.62*paso(sc,.35,.8)*(.55+.45*paso(ruido(3),-.8,.8)))
def pet(d): d.ellipse((130,60,270,340),255); d.polygon([(175,40),(200,95),(225,40)],0)
p1=sellos(pet,64,.026,.055,.9); A['petalos']=mez(rampa(u(ruido(2.5)),['0a0414','2a0f3c','4a1746']),rampa(u(ruido(6)),['ff5a9a','ff9ac4','ffd8e8']),p1); B['petalos']=capa(rampa(u(ruido(4)),['0c0816','1a1230','2a1c48']),.80*np.ones((N,N)))
def koi(d): d.ellipse((60,150,290,250),255); d.polygon([(270,200),(375,130),(345,200),(375,270)],255); d.polygon([(150,160),(190,95),(210,165)],255); d.polygon([(150,240),(190,305),(210,235)],255)
def koim(d): d.ellipse((85,160,150,215),255); d.ellipse((180,175,250,240),255); d.ellipse((300,170,350,205),255)
z1,z2=sellos2([koi,koim],11,.075,.12,.95,(20,70)); A['koi']=np.clip(mez(lleno('fff0e0'),lleno('ff4a10'),z2)*z1[...,None]+rampa(causti(5)*1.,['001420','0a4258','2fb4c4'])*(1-z1[...,None])*.75,0,1); B['koi']=capa(rampa(u(ruido(3)),['02141c','053040']),.86*np.ones((N,N)))
quietasluz=['runas','panal','estrellas','radiactivo','corazones','cristal','rejilla','luciernagas','huellasluz','brasas']
moviles=['aurora','oceano','veneno','fuegoazul','oroliquido','venas','meteoros','holograma','petalos','koi']
for k_ in quietasluz+moviles: S[k_]=np.clip(junta(k_),0,1)
# ======== tanda 3: las de maestría (se ganan con bajas) ========
def garra(d):   # cuatro zarpazos
    for i,(x_,l_) in enumerate(((95,120),(165,165),(235,165),(305,115))):
        p=[(x_+38*np.sin(t*1.4-.7)+10*i-15,200-l_+2*l_*t) for t in np.linspace(0,1,150)]
        for (a_,b_),t in zip(p,np.linspace(0,1,150)): r_=1+17*np.sin(np.pi*t**.75)**1.1; d.ellipse((a_-r_,b_-r_,a_+r_,b_+r_),255)
# garras: en maestras.py
def meda(d):    # medallón labrado
    for r_,w_ in ((188,10),(150,5),(96,8)): d.ellipse((200-r_,200-r_,200+r_,200+r_),outline=255,width=w_)
    for i in range(12):
        a_=np.pi*i/6; f=lambda r_,g_:(200+r_*np.cos(a_+g_),200+r_*np.sin(a_+g_)); d.line([f(100,-.24),f(146,0),f(100,.24)],fill=255,width=8,joint='curve'); q=f(169,np.pi/12); d.ellipse((q[0]-8,q[1]-8,q[0]+8,q[1]+8),255)
    for i in range(8):
        a_=np.pi*i/4; f=lambda r_,g_:(200+r_*np.cos(a_+g_),200+r_*np.sin(a_+g_)); d.polygon([f(88,0),f(34,.36),f(20,0),f(34,-.36)],255)
    d.ellipse((184,184,216,216),255)
# guardian y eclipse: en maestras.py
gir=remol(ruido(2.2,.35),5,40); g1=u(gir+.25*ruido(7)); g2=u(remol(ruido(3.6,.4),5,34)); A['leyenda']=np.clip(rampa(g2,['1a0040','5a10e0','c030ff','ff50d0','40d0ff','2030c0','1a0040'])*1.05,0,1); ve3=np.exp(-(np.abs(gir)/.16)**1.1); B['leyenda']=capa(rampa(u(ruido(4)),['010103','05030c','0c0718']),np.clip(np.maximum(np.maximum(ve3,paso(g1,.62,1.)**1.6*.85),estrellas(520,.9,9,1.5)),0,1))
hum=u(remol(ruido(4.5,.4,1.8,.5),5,40)); hi=np.exp(-(np.abs(remol(ruido(5,.35,1.8,.45),5,30))/.13)**1.1)
def alma(d): d.ellipse((130,60,270,205),255); d.polygon([(131,140),(269,140),(245,265),(222,330),(205,275),(190,372),(172,285),(150,310)],255); d.ellipse((152,112,186,156),0); d.ellipse((214,112,248,156),0); d.ellipse((186,166,214,192),0)
# espectro: en maestras.py
Lh=np.full((N,N),0.); Ln=np.full((N,N),0.); pe=[]; t=0
while len(pe)<8 and t<9000:
    t+=1; x_,y_=rng.random(2); r_=rng.uniform(.06,.125)
    if all(np.hypot(min(abs(x_-a),1-abs(x_-a)),min(abs(y_-b),1-abs(y_-b)))>(r_+q)*1.35 for a,b,q in pe): pe.append((x_,y_,r_))
for x_,y_,r_ in pe:
    dx=(X-x_+.5)%1-.5; dy=(Y-y_+.5)%1-.5; rr=np.hypot(dx,dy)/r_; an_=np.arctan2(dy,dx); ray_=.5+.28*np.sin(an_*7+x_*40)+.22*np.sin(an_*13+y_*50); cor=np.where(rr>=1,np.exp(-(rr-1)/(.10+.26*ray_)),0); an2=np.exp(-((rr-1.0)/.045)**2); dia=np.exp(-(np.hypot(dx-r_*.72,dy+r_*.70)/(r_*.17))**2); Lh=np.maximum(Lh,np.maximum(cor*.85,np.maximum(an2,dia))); Ln=np.maximum(Ln,(rr<.965)*1.)
exec(compile(open('maestras.py',encoding='utf-8').read().replace("__name__=='__main__'",'False'),'maestras','exec'))
maestria=['garras','guardian','leyenda','espectro','eclipse']
for k_ in maestria: S[k_]=np.clip(junta(k_),0,1)
# ======== tanda 4: las maestrías más altas ========
A['tempestad']=rampa(u(remol(ruido(3,.4),3,28)),['0a2cff','60b0ff','ffffff','a8e0ff','2a50ff']); B['tempestad']=capa(rampa(u(remol(ruido(3.5,.5),3,24)+.5*ruido(14)),['05070d','0e1524','1e2b44','4a6288']),np.clip(np.maximum(np.maximum(filo(2.4,.06),filo(5,.04)*.85),filo(2.4,.40)*.40),0,1))
mj=np.full((N,N),-1.); dxx=np.zeros((N,N)); dyy=np.zeros((N,N)); fl_=10; y_=Y*fl_; f0=np.floor(y_).astype(int)
for q in (1,0,-1,-2):
    f=f0+q; cx=X*7+.5*(f%2); dx=cx-np.floor(cx)-.5; dy=y_-f; rr=np.hypot(dx/.55,dy/2.1); m=(rr<1)&(dy>=0)&(mj<0); mj=np.where(m,rr,mj); dxx=np.where(m,dx,dxx); dyy=np.where(m,dy,dyy)
mj=np.clip(mj,0,1); barb=.5+.5*np.sin((dyy*1.0-np.abs(dxx)*2.2)*34); raq=np.exp(-(dxx/.028)**2)*(dyy<1.8)
A['fenix']=rampa(u(remol(ruido(3.2,.4),3,26)+.3*ruido(12)),['c01000','ff4a00','ffa010','fff0a0','ffb020','f03000']); B['fenix']=capa(rampa(np.clip((1-mj)*.75+.25*barb*(1-mj),0,1),['1c0200','5a0a02','b03006','f08a1c'])*(.72+.28*barb)[...,None],np.clip(np.maximum(np.maximum(paso(mj,.84,.98),raq*.8),paso(mj,.5,.95)*.3*barb),0,1))
ga=remol(ruido(1.8,.3),4,60); lin=np.abs((ga*4.)%1-.5); dens=paso(u(ruido(2.2,.35)),.15,.95)
A['abismo']=rampa(u(remol(ruido(2.6,.4),4,40)),['2a08a0','8a1cf0','ff3a8c','ff8a3c','ffe0a0','ff4a6a','5a10d0']); B['abismo']=capa(rampa(u(ruido(5)),['000001','020106','07030f']),np.clip(np.maximum(np.exp(-(lin/.10)**2)*dens,np.maximum(np.exp(-lin/.22)*.35*dens,estrellas(420,.9,9,1.6))),0,1))
nuevas4=['tempestad','fenix','abismo','ascension']
for k_ in nuevas4: S[k_]=np.clip(junta(k_),0,1)
k=np.fft.fftfreq(N)
def u8(a): return Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8))
def guarda(i,n,q=86,s=2): i.save(f'{SAL}/{n}.jpg',quality=q,subsampling=s,optimize=True,progressive=False)
for v in A:       # el fondo es suave: con la mitad le sobra. La capa va en dos: el color y, aparte, por dónde brilla
    guarda(u8(A[v]).resize((B0,B0),Image.LANCZOS),v,90); guarda(u8(B[v][...,:3]),v+'_capa'); guarda(u8(B[v][...,3]),v+'_luz',88)
orden+=['neon','digital','rayos','arcoiris']+quietas+quietasluz+moviles+maestria+nuevas4
mini=b''
for k in orden:
    a=im(S[k])
    if k not in A and k!='arcoiris': guarda(a,k)
    mini+=np.asarray(a.crop((0,0,N*3//4,N*3//4)).resize((96,96),Image.LANCZOS)).tobytes()
open(f'{SAL}/miniaturas.bin','wb').write(struct.pack('<ii',len(orden),96)+mini)
