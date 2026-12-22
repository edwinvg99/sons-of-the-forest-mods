# mide el andar: velocidad del casco mientras está apoyado, y altura del asiento
import sys; sys.path.insert(0,sys.argv[2]); sys.stdout.reconfigure(encoding='utf-8'); from glb import *
g=G(sys.argv[1]); J=g.g['skins'][0]['joints']; nm=[g.N[x]['name'] for x in J]
orden=[]; 
def rec(n):
    orden.append(n); [rec(c) for c in g.N[n].get('children',[])]
raiz=[i for i in range(len(g.N)) if i not in g.par]; [rec(r) for r in raiz]
def pistas(ai,ts):
    a=g.g['animations'][ai]; T={}
    for c in a['channels']:
        s=a['samplers'][c['sampler']]; t=g.acc(s['input']); v=g.acc(s['output']).astype(float); k=np.interp(ts,t,np.arange(len(t))); i=np.floor(k).astype(int); f=(k-i)[:,None]; j=np.minimum(i+1,len(t)-1)
        b=v[j].copy(); 
        if c['target']['path']=='rotation': b*=np.sign((v[i]*b).sum(1,keepdims=True)+1e-9)
        r=v[i]*(1-f)+b*f
        if c['target']['path']=='rotation': r/=np.linalg.norm(r,axis=1,keepdims=True)
        T[(c['target']['node'],c['target']['path'])]=r
    W={}
    for n in orden:
        x=g.N[n]; M=np.zeros((len(ts),4,4)); 
        if 'matrix' in x: M[:]=mat(x)
        else:
            q=T.get((n,'rotation'),np.tile(x.get('rotation',[0,0,0,1]),(len(ts),1))); t=T.get((n,'translation'),np.tile(x.get('translation',[0,0,0]),(len(ts),1))); s=T.get((n,'scale'),np.tile(x.get('scale',[1,1,1]),(len(ts),1)))
            M[:,:3,:3]=qm(q)*np.asarray(s)[:,None,:]; M[:,:3,3]=t; M[:,3,3]=1
        W[n]=W[g.par[n]]@M if n in g.par else M
    return W
if __name__=='__main__':
    pies={'DI':'BN_L_Toe_042_043','DD':'BN_R_Toe_047_049','TI':'BN_L_Toe_2_055_058','TD':'BN_R_Toe_2_059_064'}
    for ai,a in enumerate(g.g['animations']):
        d=max(g.g['accessors'][s['input']]['max'][0] for s in a['samplers']); t0=min(g.g['accessors'][s['input']]['min'][0] for s in a['samplers']); ts=np.linspace(t0,d,61); W=pistas(ai,ts); dt=ts[1]-ts[0]; o=[]
        for k,b in pies.items():
            p=W[J[nm.index(b)]][:,:3,3]/10; v=np.gradient(p[:,2],dt); ap=p[:,1]<p[:,1].min()+.035; o.append(f'{k} ymin {p[:,1].min():.2f} v {np.median(v[ap]):.2f}')
        r=W[J[nm.index('BN_Root_01_01')]][:,:3,3]/10; s=W[J[nm.index('BN_Spine_01_03_03')]][:,:3,3]/10
        dif=max(abs(W[n][0]-W[n][-1])[:3,:3].max() for n in J)
        print(a['name'][9:],f't0 {t0:.2f}',f'{d:.2f}s',' | '.join(o),'| raiz z %.2f'%np.ptp(r[:,2]),'| lomo y %.2f±%.2f z %.2f'%(s[:,1].mean(),np.ptp(s[:,1])/2,s[:,2].mean()),'cierre %.2f'%dif)
    ts=np.array([0.]); W=pistas(0,ts); I=g.acc(g.g['skins'][0]['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1)
    M=np.array([W[J[k]][0]@I[k] for k in range(len(J))]); p=g.g['meshes'][2]['primitives'][0]['attributes']; v=g.acc(p['POSITION']); o=np.einsum('ni,nijk,nk->nj',g.acc(p['WEIGHTS_0']),M[g.acc(p['JOINTS_0'])],np.c_[v,np.ones(len(v))])[:,:3]/10
    for z in np.arange(-.3,.45,.05):
        q=o[(abs(o[:,0])<.04)&(abs(o[:,2]-z)<.03)]; print('silla z %.2f y %s'%(z,q[:,1].max().round(2) if len(q) else '-'))
