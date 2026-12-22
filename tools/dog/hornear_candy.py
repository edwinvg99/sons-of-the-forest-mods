# Candy -> Candy.bin (malla + huesos + animaciones) + texturas DXT, en ejes de Unity
import sys,io,struct,os; P=sys.argv[1]; out=sys.argv[2]; os.makedirs(out,exist_ok=True); sys.argv=[sys.argv[0],P]
from traspasa import *; from PIL import Image; import re
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','horse','hornear.py'),encoding='utf-8').read(); exec(src[src.index('def mq(R)'):src.index('F=np.diag')])
b=np.load(P+'/bajo.npz'); h=np.load(P+'/pelo.npz'); mv=np.load(P+'/mov.npz'); F=np.diag([-1.,1,1]); nh=len(nm_)
# vértices del cuerpo: se separan donde cambia la UV o la tangente
c=b['t'].ravel(); clave=np.c_[c,np.round(b['luv']*8192),b['ltan'][:,3]>0].astype('i8'); u_,pri,inv=np.unique(clave,axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); nv=len(u_)
tg=np.zeros((nv,3)); np.add.at(tg,inv,b['ltan'][:,:3]); tg/=np.linalg.norm(tg,axis=1,keepdims=True)+1e-9
vi=c[pri]; Vp=np.r_[v[vi],h['v']]@F; Nn=np.r_[b['n'][vi],h['n']]@F; T4=np.r_[np.c_[tg@F,-b['ltan'][pri,3]],np.c_[h['tan'][:,:3]@F,-h['tan'][:,3]]]; Uu=np.r_[b['luv'][pri],h['u']]; O=np.r_[mv['o4'][vi],h['o']]; Ww=np.r_[mv['w4'][vi],h['w']]
S=[inv.reshape(-1,3)[:,::-1].ravel(),(h['t'][:,::-1]+nv).ravel()]; print('verts',len(Vp),'tri',[len(s)//3 for s in S]); assert len(Vp)<65535
J_=j@F; bind=np.tile(np.eye(4),(nh,1,1)); bind[:,:3,3]=-J_
def ciclo(nombre,n,cuadros,partes,desf=0):   # un paso del ciclo
    a=[x for x in d['animations'] if x['name']==nombre][0]; D=dur(a)/partes; return a,D,(desf+np.arange(cuadros)/cuadros)%1*D
clips=[]; FR=lambda n: [x for x in d['animations'] if x['name']==n][0]
pies=['fingers_L','fingers_R','toes_L','toes_R']; info=[]
for nom,ori,partes,cu in [('Quieto','01_Idle',1,0),('Paso','02_Walk',4,26),('Trote','03_Trot',6,22),('Galope','04_Gallop',8,20),('Olfatear','05_Sniff',1,0),('Sentado','06_Sit',1,0),('Echado','07_Lie',1,0),('Aullar','08_Howl',1,0),('Grunir','09_Snarl',1,0),('Morder','10_Bite',1,0)]:
    a=FR(ori); D=dur(a)/partes; n=cu or int(round(D*(15 if D>4 else 30))); lz=nom!='Morder'
    def calc(des): return pasa(a,(des+np.arange(n)/(n if lz else n-1)*D)%(D*partes))
    G,X,e=calc(0)
    if partes>1:      # todos los andares empiezan cuando la mano izquierda toca el suelo
        q=X[ix['fingers_L']][:,1]; ap=q<q.min()+.012; k0=[f for f in range(n) if ap[f] and not ap[f-1]][0]; G,X,e=calc(k0/n*D)
        fa=[]
        for s in pies:
            q=X[ix[s]][:,1]; ap=q<q.min()+.012; tt=[f for f in range(n) if ap[f] and not ap[f-1]]; zc=X[ix[s]][:,2]; vv=np.gradient(np.r_[zc,zc[:1]])[:-1]/(D/n); fa.append((s,round(tt[0]/n,2) if tt else None)); info.append(-np.median(vv[ap]))
        print(nom,'dur %.3f'%D,'apoyos',fa,'vel suelo',np.round(info[-4:],2))
    if nom=='Morder': pass
    # suelo: el cuerpo no se hunde
    ym=np.array([piel(G,X,f)[:,1].min() for f in range(0,n,max(1,n//12))]); sube=max(0,-ym.min()-.012); X[ix['pelvis']:]+=[0,sube,0] if nom in('Sentado','Echado','Aullar') else [0,0,0]
    Gu=F@G@F; Xu=X@F; W4=np.tile(np.eye(4),(nh,n,1,1)); W4[:,:,:3,:3]=Gu; W4[:,:,:3,3]=Xu
    L=np.array([W4[i] if pad[i]<0 else np.linalg.inv(W4[pad[i]])@W4[i] for i in range(nh)]); q=np.array([mq(x[:,:3,:3]) for x in L])
    for f in range(1,n): q[:,f]*=np.where((q[:,f]*q[:,f-1]).sum(1,keepdims=True)<0,-1,1)
    clips.append((nom,int(lz),D,L[:,:,:3,3],q)); print(nom,n,'cuadros %.2fs sube %.1f cm'%(D,sube*100),'cierre %.3f'%abs(L[:,0]-L[:,-1]).max())
mov=[i for i in range(nh) if any(np.ptp(c_[3][i],axis=0).max()>.002 or abs(c_[3][i][0]-clips[0][3][i][0]).max()>.002 for c_ in clips)]; print('huesos',nh,'con posicion',[nm_[i] for i in mov])
bb=io.BytesIO(); w=bb.write; I4=lambda *x:w(struct.pack('<%di'%len(x),*x)); f4=lambda x:w(np.asarray(x,'<f4').tobytes())
def st(s): e=s.encode(); I4(len(e)); w(e)
w(b'CAN1'); I4(nh,len(Vp),len(S),len(mov),len(clips))
for i in range(nh): st(nm_[i]); I4(int(pad[i])); f4(clips[0][3][i][0]); f4(clips[0][4][i][0]); f4(bind[i].T.ravel())
f4(Vp); f4(Nn); f4(T4); f4(Uu); w(O.astype('u1').tobytes()); f4(Ww)
for s in S: I4(len(s)); w(s.astype('<u2').tobytes())
w(np.asarray(mov,'<i4').tobytes())
for nom,lz,D,p,q in clips: st(nom); I4(lz,q.shape[1]); f4([D]); w((q.transpose(1,0,2)*32767).round().astype('<i2').tobytes()); f4(p[mov].transpose(1,0,2))
open(out+'/Candy.bin','wb').write(bb.getvalue())
g0=src.index('def dds('); g1=src.index("T2=lambda"); sys.argv=[None,None,P+'/tmp']; os.makedirs(P+'/tmp',exist_ok=True); exec(src[g0:g1])
guarda('Cuerpo',Image.open(P+'/Cuerpo.png').convert('RGB'),'DXT1',10); guarda('Cuerpo_n',Image.open(P+'/h_normal.png').convert('RGB').resize((1024,1024),Image.LANCZOS),'BC5',26)
pe=Image.open(P+'/Pelo.png'); a_=np.asarray(pe)[...,3]
q=pe.resize((512,512),Image.LANCZOS)
guarda('Pelo',q,'DXT5',12,(np.asarray(q)[...,3]>=128).mean()); print('total KB',sum(os.path.getsize(out+'/'+f) for f in os.listdir(out) if os.path.isfile(out+'/'+f))//1024)
