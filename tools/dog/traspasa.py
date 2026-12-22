# pasa los movimientos del lobo al esqueleto de Candy
import sys; P=sys.argv[1]; import andar,hueso; from andar import *; z=np.load(P+'/pesos.npz'); nm_=[str(x) for x in z['nm']]; pad=z['pad']; j=z['j']; W0=z['W'].copy(); v=z['v']; t=np.load(P+'/bajo.npz')['t']; ix={n:i for i,n in enumerate(nm_)}
# --- pesos: mandíbula aparte, suavizado y 4 por vértice
r=v/hueso.E+[0,hueso.SUELO,hueso.ZC]; y,zz=r[:,1],r[:,2]
W=W0/np.maximum(W0.sum(1,keepdims=True),1e-9)
from collections import defaultdict
E=np.unique(np.sort(np.concatenate([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]),1),axis=0); n=len(v); gr=np.bincount(E.ravel(),minlength=n)
def suave(W,k,a=.5):
    for _ in range(k):
        S=np.zeros_like(W); np.add.at(S,E[:,0],W[E[:,1]]); np.add.at(S,E[:,1],W[E[:,0]]); W=W*(1-a)+a*S/gr[:,None]
    return W
sin=W.sum(1)<.5
for _ in range(60):
    if not sin.any(): break
    S=np.zeros_like(W); np.add.at(S,E[:,0],W[E[:,1]]); np.add.at(S,E[:,1],W[E[:,0]]); q=S.sum(1); k=sin&(q>.01); W[k]=S[k]/q[k,None]; sin&=~k
sm=lambda x: (lambda q:q*q*(3-2*q))(np.clip(x,0,1))
for l_ in 'LR':
    q=ix['thigh_'+l_]; a_=sm((-.22-zz)/.26)*sm((1.42-y)/.30); ex=W[:,q]*(1-a_); W[:,q]-=ex; f_=sm((-.20-zz)/.25); W[:,ix['pelvis']]+=ex*0; W[:,ix['spine_02']]+=ex*f_; W[:,ix['spine_03']]+=ex*(1-f_)
jaw=ix['jaw']; hd=ix['head']; W[:,hd]+=W[:,jaw]; W[:,jaw]=0
cabz=np.clip((zz-.95)/.12,0,1)*(y>1.5); S8=suave(W,12); S3=suave(W,3); pata=np.clip((.75-y)/.15,0,1); W=S8*(1-pata[:,None])+S3*pata[:,None]
# cabeza rígida (hocico, ojos) menos las orejas
ore=W[:,[ix[q] for q in nm_ if q.startswith('ear')]].sum(1); rg=np.clip((zz-1.0)/.10,0,1)*(y>1.55)*(ore<.05); W*=(1-rg[:,None]); W[:,hd]+=rg
linea=1.675-(zz-1.2)*.17; ab=np.clip((zz-1.09)/.11,0,1); bl=.035*np.clip((1.22-zz)/.05,0.03,1); mj=ab*(y>1.45)*np.clip((linea-y)/bl+.5,0,1); W*=(1-mj[:,None]); W[:,jaw]+=mj
o4=np.argsort(-W,1)[:,:4]; w4=np.take_along_axis(W,o4,1); w4/=w4.sum(1,keepdims=True)
# --- reposo del lobo y de Candy (Candy: huesos sin giro en reposo)
R0={}; 
def rec(n_,M): 
    M=M@mat(d['nodes'][n_]); R0[n_]=M; [rec(c,M) for c in d['nodes'][n_].get('children',[])]
[rec(x,np.eye(4)) for x in d['scenes'][0]['nodes']]
rot=lambda M: M[...,:3,:3]/np.linalg.norm(M[...,:3,:3],axis=-2,keepdims=True)
lob={n_:R0[nm[n_]] for n_ in nm_}; pl=lambda n_: lob[n_][:3,3]
pierna=lambda c,f: sum(np.linalg.norm(f(a)-f(b)) for a,b in zip(c[:-1],c[1:])); pc=lambda n_: j[ix[n_]]
PAT=[(['upperarm_L','forearm_L','hand_L','fingers_L']),(['upperarm_R','forearm_R','hand_R','fingers_R']),(['thigh_L','shin_L','foot_L','toes_L']),(['thigh_R','shin_R','foot_R','toes_R'])]
K=[pierna(c,pc)/pierna(c,pl) for c in PAT]; k=np.mean(K); kp=j[ix['pelvis']][1]/pl('pelvis')[1]; print('escala patas',np.round(K,3),'altura pelvis',round(kp,3)); 
def aa(w):
    th=np.linalg.norm(w,axis=-1,keepdims=True)+1e-12; u=w/th; x,y_,z_=np.moveaxis(u,-1,0); c,s=np.cos(th[...,0]),np.sin(th[...,0]); C=1-c
    return np.stack([np.stack([c+x*x*C,x*y_*C-z_*s,x*z_*C+y_*s],-1),np.stack([y_*x*C+z_*s,c+y_*y_*C,y_*z_*C-x*s],-1),np.stack([z_*x*C-y_*s,z_*y_*C+x*s,c+z_*z_*C],-1)],-2)
GAN={'neck_01':.75,'neck_02':.75,'neck_03':.8}
def pasa(a,ts,sinpies=False):
    Wl=pistas(a,ts); N=len(ts); D={n_:rot(Wl[nm[n_]])@rot(lob[n_]).T for n_ in nm_}
    G=np.zeros((len(nm_),N,3,3)); X=np.zeros((len(nm_),N,3))
    def fk(desde=0):
        for i,n_ in enumerate(nm_):
            if i<desde: continue
            if pad[i]<0: X[i]=0
            elif n_=='pelvis': X[i]=j[i]+(Wl[nm['pelvis']][:,:3,3]-pl('pelvis'))*[k,kp,k]
            else: X[i]=X[pad[i]]+np.einsum('nij,j->ni',G[pad[i]],j[i]-j[pad[i]])
    for i,n_ in enumerate(nm_): G[i]=D[n_]
    rel=np.einsum('nji,njk->nik',D['head'],D['jaw']); an_=np.arctan2(rel[:,2,1],rel[:,1,1]); G[jaw]=G[hd]@aa(np.stack([np.clip(an_*.45,0,.3),an_*0,an_*0],1)); sal_j=an_
    def fk1(f):
        for h in range(1,8): i=ix['tail_%02d'%(h+1)]; X[i,f]=X[pad[i],f]+G[pad[i],f]@(j[i]-j[pad[i]])
    G[0]=np.eye(3); fk(); err=[]
    for c,kk in zip(PAT,K):
        q=[ix[x] for x in c]; meta=j[q[3]]+(Wl[nm[c[3]]][:,:3,3]-pl(c[3]))*kk; meta[:,1]=j[q[3]][1]+(Wl[nm[c[3]]][:,1,3]-pl(c[3])[1])*kk
        for it in range(40):
            for s in (0,1,2):
                p=X[q[0]].copy(); P_=[p]
                for h in range(3): P_.append(P_[-1]+np.einsum('nij,j->ni',G[q[h]],j[q[h+1]]-j[q[h]]))
                a_=P_[3]-P_[s]; b_=meta-P_[s]; na=np.linalg.norm(a_,axis=1); nb=np.linalg.norm(b_,axis=1); eje=np.cross(a_,b_); ang=np.arctan2(np.linalg.norm(eje,axis=1),(a_*b_).sum(1)); w=eje/(np.linalg.norm(eje,axis=1,keepdims=True)+1e-12)*np.clip(ang*(.5,.5,.35)[s],-.06,.06)[:,None]; R=aa(w)
                for h in range(s,3): G[q[h]]=R@G[q[h]]
        fk(); err.append(np.linalg.norm(X[q[3]]-meta,axis=1).max())
    # la cola descansa en el piso
    co=[ix['tail_%02d'%q] for q in range(1,9)]; rad=[.05,.055,.06,.065,.07,.07,.065,.055,.05]; punta=np.array([.01,0,-.055])
    for s in range(8):
        for f in range(N):
            hj=(j[co[s+1]]-j[co[s]]) if s<7 else punta; dv=G[co[s],f]@hj; L=np.linalg.norm(dv); py=X[co[s],f,1]; lim=rad[s+1]
            if py+dv[1]<lim:
                ny=np.clip((lim-py)/L,-.95,.95); h_=np.array([dv[0],0,dv[2]]); h_/=np.linalg.norm(h_)+1e-9; nv=h_*np.sqrt(1-ny*ny)+np.array([0,ny,0]); u=dv/L; ej=np.cross(u,nv); q_=np.linalg.norm(ej); R=aa((ej/(q_+1e-12)*np.arctan2(q_,u@nv))[None])[0]
                for h in range(s,8): G[co[h],f]=R@G[co[h],f]
                fk1(f)
    return G,X,err
def piel(G,X,f):
    M=G[:,f]; T=X[:,f]-np.einsum('bij,bj->bi',M,j); vb=np.einsum('nkij,nj->nki',M[o4],v)+T[o4]; return (vb*w4[:,:,None]).sum(1)
if __name__=='__main__':
    sal={}
    for a in d['animations']:
        D=dur(a); nf=int(round(D*30)); ts=np.arange(nf)/30; G,X,e=pasa(a,ts); ym=[piel(G,X,f)[:,1].min() for f in range(0,nf,5)]; print(a['name'],'boca',np.round(np.degrees([0]),0),'error pies cm',np.round(np.array(e)*100,1),'suelo min/max cm',round(min(ym)*100,1),round(max(ym)*100,1)); sal['G_'+a['name']]=G; sal['X_'+a['name']]=X
    np.savez(P+'/mov.npz',o4=o4,w4=w4,**sal)
