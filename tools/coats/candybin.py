# lee Candy.bin: malla y peso de huesos
import struct,numpy as np
def leer(f):
    b=open(f,'rb').read(); o=4; nh,nv,ns,nm,nc=struct.unpack_from('<5i',b,o); o+=20; nom=[]
    for i in range(nh):
        n,=struct.unpack_from('<i',b,o); o+=4; nom.append(b[o:o+n].decode()); o+=n+4+12+16+64
    def a(n,c,t='<f4'):
        nonlocal o; q=np.frombuffer(b,t,n*c,o).reshape(n,c); o+=q.nbytes; return q
    v,n,t,u=a(nv,3),a(nv,3),a(nv,4),a(nv,2); bi=a(nv,4,'u1'); bw=a(nv,4); s=[]
    for i in range(ns): k,=struct.unpack_from('<i',b,o); o+=4; s.append(a(k//3,3,'<u2').astype(int))
    return dict(nom=nom,v=v,n=n,u=u,b=bi,w=bw,cuerpo=s[0],pelo=s[1],corte=int(s[1].min()))
