# mide las animaciones del lobo: apoyo, velocidad, cierre
import sys; from glb import *; P=sys.argv[1]
g=G(P+'/glb/lobo.glb'); d=g.g; J=d['skins'][0]['joints']; nm={d['nodes'][n]['name'].rsplit('_',1)[0]:n for n in J}
orden=[]
def rec(n): orden.append(n); [rec(c) for c in d['nodes'][n].get('children',[])]
[rec(r) for r in d['scenes'][0]['nodes']]
def pistas(a,ts):
    T={}
    for c in a['channels']:
        s=a['samplers'][c['sampler']]; t=g.acc(s['input']); v=g.acc(s['output']).astype(float); k=np.interp(ts,t,np.arange(len(t))); i=np.floor(k).astype(int); f=(k-i)[:,None]; j=np.minimum(i+1,len(t)-1); b=v[j].copy(); r=c['target']['path']=='rotation'
        if r: b*=np.where((v[i]*b).sum(1,keepdims=True)<0,-1,1)
        x=v[i]*(1-f)+b*f
        if r: x/=np.linalg.norm(x,axis=1,keepdims=True)
        T[c['target']['node'],c['target']['path']]=x
    W={}; n_=len(ts)
    for n in orden:
        x=d['nodes'][n]; M=np.zeros((n_,4,4))
        if 'matrix' in x and (n,'rotation') not in T: M[:]=mat(x)
        else:
            q=T.get((n,'rotation')); t=T.get((n,'translation')); s=T.get((n,'scale'))
            if q is None: q=np.tile(x.get('rotation',[0,0,0,1]),(n_,1))
            if t is None: t=np.tile(x.get('translation',[0,0,0]),(n_,1))
            if s is None: s=np.tile(x.get('scale',[1,1,1]),(n_,1))
            M[:,:3,:3]=qm(q)*np.asarray(s)[:,None,:]; M[:,:3,3]=t; M[:,3,3]=1
        W[n]=W[g.par[n]]@M if n in g.par else M
    return W
def dur(a): return max(d['accessors'][s['input']]['max'][0] for s in a['samplers'])
if __name__=='__main__':
    for a in d['animations']:
        D=dur(a); nf=int(round(D*30)); ts=np.arange(nf+1)/30; W=pistas(a,ts); o=[]
        for n in ['fingers_L','fingers_R','toes_L','toes_R']:
            p=W[nm[n]][:,:3,3]; v=np.gradient(p[:,2],1/30); ap=p[:,1]<p[:,1].min()+.02
            # periodo por autocorrelación
            y=p[:,2]-p[:,2].mean(); ac=[(y[:-k]*y[k:]).mean()/(y.var()+1e-9) for k in range(5,nf//2+20)]; o.append('%s y%.2f z%.2f±%.2f v%.2f per %.2f(%.2f)'%(n[:3]+n[-1],p[:,1].min(),p[:,2].mean(),np.ptp(p[:,2])/2,np.median(v[ap]),(5+int(np.argmax(ac)))/30,max(ac)))
        r=W[nm['pelvis']][:,:3,3]; rr=W[nm['root']][:,:3,3]; c=max(abs(W[n][0]-W[n][-1])[:3].max() for n in nm.values())
        print(a['name'],'%.2fs cierre %.2f'%(D,c),'| pelvis y',r[::max(1,nf//8),1].round(2).tolist(),'z %.2f'%np.ptp(r[:,2]),'root z %.2f'%np.ptp(rr[:,2]),'\n   ','; '.join(o))
