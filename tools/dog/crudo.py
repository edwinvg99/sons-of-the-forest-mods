import sys,io; P=sys.argv[1]; from glb import *; from PIL import Image
def piel(f,quien=None):
    g=G(f); d=g.g; J=d['skins'][0]['joints']; I=g.acc(d['skins'][0]['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1).astype(float); W={}
    def rec(n,M):
        M=M@mat(d['nodes'][n]); W[n]=M; [rec(c,M) for c in d['nodes'][n].get('children',[])]
    [rec(r,np.eye(4)) for r in d['scenes'][0]['nodes']]
    B=np.array([W[J[k]]@I[k] for k in range(len(J))]); o=[]
    for k,m in enumerate(d['meshes']):
        if quien and k not in quien: continue
        q=m['primitives'][0]; a=q['attributes']; v=g.acc(a['POSITION']); w=g.acc(a['WEIGHTS_0']).astype(float); w/=w.sum(1,keepdims=True); j=g.acc(a['JOINTS_0'])
        M=np.einsum('ni,nijk->njk',w,B[j]); o.append((np.einsum('njk,nk->nj',M,np.c_[v,np.ones(len(v))])[:,:3],np.einsum('njk,nk->nj',M[:,:3,:3],g.acc(a['NORMAL'])),g.acc(a['TEXCOORD_0']),g.acc(q['indices']).reshape(-1,3).astype(int),j,w))
    return g,W,o
if __name__=='__main__':
    g,W,o=piel(P+'/glb/perro.glb'); b=0; A=[[],[],[],[]]
    for v,n,u,t,j,w in o: A[0].append(v);A[1].append(n);A[2].append(u);A[3].append(t+b); b+=len(v)
    v,n,u,t=map(np.concatenate,A); print('min',v.min(0),'max',v.max(0),len(v),len(t)); np.savez(P+'/crudo.npz',v=v,n=n,u=u,t=t)
    im=Image.open(io.BytesIO(g.img(0))); print(im.size,im.mode); im.convert('RGB').save(P+'/tex.png')
