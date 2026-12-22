# GLB -> Caballo.bin (malla + huesos + animaciones) + texturas DXT con mipmaps, en ejes de Unity y metros
import sys,io,struct; sys.path.insert(0,sys.argv[2]); sys.stdout.reconfigure(encoding='utf-8')
import pasos; from pasos import g,J,nm,pistas,G; from glb import *; from PIL import Image; import os
out=sys.argv[3]; os.makedirs(out,exist_ok=True); E=.1
def mq(R):
    R=np.asarray(R); m=R.reshape(-1,3,3); q=np.zeros((len(m),4))
    t=np.stack([1+m[:,0,0]-m[:,1,1]-m[:,2,2],1-m[:,0,0]+m[:,1,1]-m[:,2,2],1-m[:,0,0]-m[:,1,1]+m[:,2,2],1+m[:,0,0]+m[:,1,1]+m[:,2,2]],1); k=t.argmax(1)
    a=[(m[:,2,1]-m[:,1,2]),(m[:,0,2]-m[:,2,0]),(m[:,1,0]-m[:,0,1])]; s=[m[:,0,1]+m[:,1,0],m[:,0,2]+m[:,2,0],m[:,1,2]+m[:,2,1]]
    C=[np.stack([t[:,0],s[0],s[1],a[0]],1),np.stack([s[0],t[:,1],s[2],a[1]],1),np.stack([s[1],s[2],t[:,2],a[2]],1),np.stack([a[0],a[1],a[2],t[:,3]],1)]
    for i in range(4): q[k==i]=C[i][k==i]
    return q/np.linalg.norm(q,axis=1,keepdims=True)
F=np.diag([-1.,1,1,1])              # espejo X: mano derecha -> mano izquierda (Unity)
hue=[k for k in range(len(J)) if not nm[k].split('_')[-2]=='end' and '_end' not in nm[k]]; idx={k:i for i,k in enumerate(hue)}
padre=[]
for k in hue:
    p=g.par.get(J[k]); padre.append(idx[J.index(p)] if p in J else -1)
assert all(p<i for i,p in enumerate(padre)); print('huesos',len(hue))
I=g.acc(g.g['skins'][0]['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1).astype(float)
def rig(ai,ts):
    W=pistas(ai,ts); R=[]
    for k in hue:
        M=F@W[J[k]]@F; s=np.cbrt(abs(np.linalg.det(M[:,:3,:3])))[:,None,None]; Z=np.tile(np.eye(4),(len(ts),1,1)); Z[:,:3,:3]=M[:,:3,:3]/s; Z[:,:3,3]=M[:,:3,3]*E; R.append(Z)
    return np.array(R),s
Wb,_=rig(0,np.array([0.])); W0=pistas(0,np.array([0.]))
P=np.eye(4); n=g.par[J[0]]
while n is not None: P=mat(g.N[n])@P; n=g.par.get(n)
V=np.diag([E,E,E,1])@F@P           # vertices de la malla -> metros en ejes de Unity
bind=[]
for k in hue:
    M=W0[J[k]][0]; s=np.cbrt(abs(np.linalg.det(M[:3,:3]))); S=np.diag([s*E,s*E,s*E,1]); bind.append(S@F@I[k]@np.linalg.inv(V))
bind=np.array(bind)
# --- malla
tex={i:Image.open(io.BytesIO(g.img(i))).convert('RGB') for i in range(8)}
sb=np.asarray(tex[0].resize((512,512),Image.BOX)).astype(float); sn=np.asarray(tex[1].resize((512,512),Image.BOX)).astype(float)
plano=abs(sn-[128,128,255]).max(2)<8; gris=np.where(plano&(np.ptp(sb,axis=2)<14),sb.mean(2),0)
def uvde(m): y,x=np.unravel_index(m.argmax(),m.shape); print('uv',x,y,sb[y,x]); return ((x+.5)/512,(y+.5)/512)
uvm=uvde(np.where((gris>70)&(gris<130),gris,0)); uvn=uvde(np.where(plano,255-sb.mean(2),0))
A={x:[] for x in 'pntubw'}; sub={0:[],1:[],2:[]}; base=0; nV=np.linalg.inv(V[:3,:3]).T
for m in g.g['meshes']:
    q=m['primitives'][0]; a=q['attributes']; v=g.acc(a['POSITION']); c=len(v); N=g.acc(a['NORMAL'])@nV.T; N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9
    if 'TANGENT' in a: t=g.acc(a['TANGENT']).astype(float); T=t[:,:3]@V[:3,:3].T; T/=np.linalg.norm(T,axis=1,keepdims=True)+1e-9; T=np.c_[T,-t[:,3]]
    else: T=np.tile([1.,0,0,1],(c,1))
    u=g.acc(a['TEXCOORD_0']).astype(float); r=m['name']; s=(0 if 'Horse' in r else 1) if r.startswith('Stallion') else 2
    if r.startswith('Horseshoe'): s=2; u[:]=uvm
    if 'Cornea' in r: s=2; u[:]=uvn
    if r.startswith(('Bridle','Saddle')): s=2
    j=g.acc(a['JOINTS_0']); w=g.acc(a['WEIGHTS_0']).astype(float); jj=np.zeros_like(j,dtype='u1')
    for y in np.unique(j[w>0]): jj[(j==y)]=idx[y]
    jj[w<=0]=0; w/=w.sum(1,keepdims=True); o=np.argsort(-w,axis=1); jj=np.take_along_axis(jj,o,1); w=np.take_along_axis(w,o,1)
    i=g.acc(q['indices']).reshape(-1,3).astype(int)[:,::-1]+base; sub[s].append(i); base+=c; print(r[:14],'sub',s,'uv',u.min().round(2),u.max().round(2))
    for x,y in zip('pntubw',[(np.c_[v,np.ones(c)]@V.T)[:,:3],N,T,u,jj,w]): A[x].append(y)
A={k:np.concatenate(v) for k,v in A.items()}; S=[np.concatenate(sub[i]).ravel() for i in range(3)]; print('verts',base,'tri',[len(s)//3 for s in S]); assert base<65535
# --- animaciones
FPS=30; PIES=[nm.index(x) for x in ['BN_L_Toe_042_043','BN_R_Toe_047_049','BN_L_Toe_2_055_058','BN_R_Toe_2_059_064']]; iS=idx[nm.index('BN_Spine_00_02_02')]
lista=[('Quieto1','1 Ilde',1),('Quieto2','2 Ilde',1),('Quieto3','3 Ilde',1),('Comer','6 Eat',1),('Dormir','Sleep',1),('Paso','Walk',1),('PasoI','Walk_L',1),('PasoD','Walk_R',1),('Galope','Gallop',1),('GalopeI','Gallop_L',1),('GalopeD','Gallop_R',1),('Nadar','Swim',1),('Salto','Jump_Run',0),('Encabritar','Buck_3',0),('Frenar','Run_Stop',0)]
an={a['name'][9:]:i for i,a in enumerate(g.g['animations'])}; clips=[]
for nom,ori,lz in lista:
    a=g.g['animations'][an[ori]]; d=max(g.g['accessors'][s['input']]['max'][0] for s in a['samplers']); nf=max(2,round(d*FPS)); ts=np.arange(nf+(0 if lz else 1))*d/nf
    W,_=rig(an[ori],ts)
    if nom=='Salto':
        pie=np.min([W[idx[k]][:,1,3] for k in PIES],0); aire=np.where(pie>.12)[0]; print('salto aire',aire.min(),aire.max(),len(ts),'alto max',pie.max().round(2))
        W[1:,:,1,3]-=np.maximum(0,pie-.07); a0,a1=max(0,aire.min()-2),min(len(ts)-1,aire.max()+2); W=W[:,a0:a1+1]; ts=ts[a0:a1+1]
    L=[]
    for i in range(len(hue)): L.append(W[i] if padre[i]<0 else np.linalg.inv(W[padre[i]])@W[i])
    L=np.array(L); q=np.array([mq(x[:,:3,:3]) for x in L]); 
    for f in range(1,q.shape[1]): q[:,f]*=np.where((q[:,f]*q[:,f-1]).sum(1,keepdims=True)<0,-1,1)
    clips.append((nom,lz,len(ts)/d*(d/len(ts)) if 0 else len(ts)/FPS if not lz else d,L[:,:,:3,3],q))
mov=[i for i in range(len(hue)) if any(np.ptp(c[3][i],axis=0).max()>.002 or abs(c[3][i][0]-clips[0][3][i][0]).max()>.002 for c in clips)]; print('huesos con posicion',len(mov))
b=io.BytesIO(); w=b.write; I4=lambda *x:w(struct.pack('<%di'%len(x),*x)); f4=lambda x:w(np.asarray(x,'<f4').tobytes())
def st(s): e=s.encode(); I4(len(e)); w(e)
w(b'CAB1'); I4(len(hue),base,len(S),len(mov),len(clips))
for i,k in enumerate(hue): st(nm[k]); I4(padre[i]); f4(clips[0][3][i][0]); f4(clips[0][4][i][0]); f4(bind[i].T.ravel())
f4(A['p']); f4(A['n']); f4(A['t']); f4(A['u']); w(A['b'].astype('u1').tobytes()); f4(A['w'])
for s in S: I4(len(s)); w(s.astype('<u2').tobytes())
w(np.asarray(mov,'<i4').tobytes())
for nom,lz,d,p,q in clips:
    st(nom); I4(lz,q.shape[1]); f4([d]); w((q.transpose(1,0,2)*32767).round().astype('<i2').tobytes()); f4(p[mov].transpose(1,0,2))
    print(nom,q.shape[1],'cuadros %.2fs'%d)
open(out+'/Caballo.bin','wb').write(b.getvalue()); np.savez(sys.argv[2]+'/prev.npz',p=A['p'],u=A['u'],b=A['b'],w=A['w'],s0=S[0],s1=S[1],s2=S[2],bind=bind,padre=padre,**{'P_'+c[0]:c[3] for c in clips},**{'Q_'+c[0]:c[4] for c in clips})
# --- texturas
def dds(im,fmt):
    f=io.BytesIO(); im.save(f,'DDS',pixel_format=fmt); return f.getvalue()[128 if fmt!='BC5' else 128:]
def guarda(nombre,im,fmt,cod,cober=None):
    r=[]; x=im; 
    while True:
        y=x
        if cober is not None:
            al=np.asarray(x)[...,3].astype(float); lo,hi=.2,8.
            for _ in range(18):
                k=(lo+hi)/2
                if (al*k>=128).mean()<cober: lo=k
                else: hi=k
            e=np.asarray(x).copy(); e[...,3]=np.clip(al*(hi if x.size[0]<im.size[0] else 1),0,255); y=Image.fromarray(e)
        n=x.size[0]; bl=8 if fmt=='DXT1' else 16; c=max(1,(n+3)//4)**2*bl
        z=y if n>=4 else y.resize((4,4),Image.NEAREST); r1=dds(z,fmt); r1=r1[len(r1)-c:]; assert len(r1)==c,(n,len(r1),c); r.append(r1)
        if n==1: break
        x=x.resize((n//2,n//2),Image.BOX)
    d=b''.join(r); open(f'{out}/{nombre}.tex','wb').write(struct.pack('<4i',im.size[0],im.size[1],cod,len(r))+d); print(nombre,im.size,fmt,len(d)//1024,'KB'); im.convert('RGBA' if fmt=='DXT5' else 'RGB').save(sys.argv[2]+f'/{nombre}.png')
T2=lambda i,n:tex[i].resize((n,n),Image.LANCZOS)
guarda('Cuerpo',T2(6,2048),'DXT1',10); guarda('Cuerpo_n',T2(7,2048),'BC5',26)
guarda('Silla',T2(0,1024),'DXT1',10); guarda('Silla_n',T2(1,1024),'BC5',26)
h=np.asarray(T2(4,1024)).astype(float)[...,0]; al=np.clip((h-9)*7.5,0,255); med=h[al>200].mean(); col=np.where(al>90,np.maximum(h,med*.86),med)
pe=np.stack([col*.93,col*.88,col*.80,al],-1).clip(0,255).astype('u1'); guarda('Pelo',Image.fromarray(pe),'DXT5',12,(al>=128).mean())
guarda('Pelo_n',T2(5,1024),'BC5',26); print('total KB',sum(os.path.getsize(out+'/'+f) for f in os.listdir(out))//1024)
