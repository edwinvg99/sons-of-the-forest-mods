import struct,numpy as np
def cargar(f):
    b=open(f,'rb').read(); nh,nv,ns,nm,nc=struct.unpack_from('<5i',b,4); o=24; H=[]
    for i in range(nh):
        l,=struct.unpack_from('<i',b,o); n=b[o+4:o+4+l].decode(); o+=4+l; pa,=struct.unpack_from('<i',b,o); o+=4
        p=np.frombuffer(b,'<f4',3,o); o+=12; q=np.frombuffer(b,'<f4',4,o); o+=16; m=np.frombuffer(b,'<f4',16,o).reshape(4,4).T.astype(float); o+=64; H.append((n,pa,p,q,m))
    v=np.frombuffer(b,'<f4',nv*3,o).reshape(-1,3).astype(float); o+=nv*(12+12+16+8)
    bi=np.frombuffer(b,'u1',nv*4,o).reshape(-1,4); o+=nv*4; bw=np.frombuffer(b,'<f4',nv*4,o).reshape(-1,4); o+=nv*16
    T=[]
    for s in range(ns): n,=struct.unpack_from('<i',b,o); T.append(np.frombuffer(b,'<u2',n,o+4).reshape(-1,3).astype(int)); o+=4+2*n
    return H,v,bi,bw,T
def mundo(H):
    W=[]
    for n,pa,p,q,m in H:
        x,y,z,w=q; R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]); M=np.eye(4); M[:3,:3]=R; M[:3,3]=p; W.append(W[pa]@M if pa>=0 else M)
    return W
