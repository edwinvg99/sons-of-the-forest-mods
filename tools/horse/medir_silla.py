import struct,numpy as np
b=open('Caballo.bin','rb').read();o=4
def leer(f):
    global o
    v=struct.unpack_from(f,b,o);o+=struct.calcsize(f);return v
def arr(t,n):
    global o
    a=np.frombuffer(b,t,n,o);o+=a.nbytes;return a
nh,nv,ns,nm,nc=leer('<5i');H=[]
for i in range(nh):
    n=leer('<i')[0];t=b[o:o+n].decode();o+=n
    H.append((t,leer('<i')[0],np.array(leer('<3f')),leer('<4f'),np.array(leer('<16f')).reshape(4,4).T))
def TR(p,q):
    x,y,z,w=q;m=np.eye(4)
    m[:3,:3]=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]];m[:3,3]=p;return m
V=arr('<f4',nv*3).reshape(-1,3);o+=nv*(12+16+8);bi=arr('u1',nv*4).reshape(-1,4);bw=arr('<f4',nv*4).reshape(-1,4)
tri=[arr('<u2',leer('<i')[0]) for _ in range(ns)]
mov=arr('<i4',nm);C=[]
for i in range(nc):
    n=leer('<i')[0];t=b[o:o+n].decode();o+=n;lz,N,d=leer('<iif');Q=arr('<i2',N*nh*4).reshape(N,nh,4)/32767.;P=arr('<f4',N*nm*3).reshape(N,nm,3);C.append((t,Q,P))
def pose(Q,P):
    W=[]
    for i,h in enumerate(H):
        k=np.where(mov==i)[0];p=P[k[0]] if len(k) else h[2]
        m=TR(p,Q[i]/np.linalg.norm(Q[i]));W.append(m if h[1]<0 else W[h[1]]@m)
    M=np.array([W[i]@H[i][4] for i in range(nh)]);v=np.c_[V,np.ones(nv)]
    return np.einsum('vk,vkij,vj->vi',bw,M[bi],v)[:,:3],W
s=np.unique(tri[2])
for t,Q,P in C:
    if t not in('Quieto1','Paso','Galope'): continue
    v,W=pose(Q[0],P[0]);v=v[s];print(t,v.min(0).round(2),v.max(0).round(2))
    for z in np.arange(-0.6,0.75,0.05):
        w=v[(v[:,2]>=z)&(v[:,2]<z+0.05)];c=w[np.abs(w[:,0])<0.05]
        if len(w): print(f'  z {z:+.2f} centro {c[:,1].max() if len(c) else 0:.3f} todo {w[:,1].max():.3f} ancho {np.abs(w[:,0]).max():.2f}')
    if t!='Quieto1': continue
