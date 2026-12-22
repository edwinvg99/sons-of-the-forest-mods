# aros.py : mide el cuello y las patas de cada animal y saca un aro que les queda a la medida (Aros.bin en su carpeta).
# Cada aro va pegado a un hueso; el archivo guarda sus puntos ya en el espacio de ese hueso.
import sys,os,struct,numpy as np
from modelo import cargar,mundo
AQ=os.path.dirname(os.path.abspath(__file__))+'/../'; N=48
def corte(v,T,c,d,rmax):
    """puntos donde el plano (c,d) corta la malla"""
    s=(v-c)@d; P=[]
    for a,b in ((0,1),(1,2),(2,0)):
        i,j=T[:,a],T[:,b]; k=(s[i]*s[j])<0; i,j=i[k],j[k]; u=(s[i]/(s[i]-s[j]))[:,None]; P.append(v[i]+(v[j]-v[i])*u)
    P=np.concatenate(P); return P[np.linalg.norm(P-c,axis=1)<rmax]
def casco(p):
    p=sorted(map(tuple,p)); 
    def medio(q):
        h=[]
        for x in q:
            while len(h)>1 and (h[-1][0]-h[-2][0])*(x[1]-h[-2][1])-(h[-1][1]-h[-2][1])*(x[0]-h[-2][0])<=0: h.pop()
            h.append(x)
        return h
    a,b=medio(p),medio(p[::-1]); return np.array(a[:-1]+b[:-1])
def radios(h):
    """distancia del centro al casco en N direcciones"""
    R=[]
    for k in range(N):
        a=2*np.pi*k/N; e=np.array([np.cos(a),np.sin(a)]); m=0
        for p,q in zip(h,np.roll(h,-1,0)):
            M=np.array([e,p-q]).T; det=np.linalg.det(M)
            if abs(det)<1e-12: continue
            t,u=np.linalg.solve(M,p)
            if t>0 and -1e-6<=u<=1+1e-6: m=max(m,t)
        R.append(m)
    return np.array(R)
def aro(H,W,v,T,hueso,c,d,ancho,alto,holgura,rmax):
    d=d/np.linalg.norm(d); x=np.cross(d,[0,0,1] if abs(d[2])<.8 else [0,1,0]); x/=np.linalg.norm(x); y=np.cross(d,x)
    P=corte(v,T,c,d,rmax); c=c+((P-c)@x).mean()*x+((P-c)@y).mean()*y                     # centrado en la carne, no en el hueso
    perfil=[(-.5,-.25),(-.5,.55),(-.34,1.),(.34,1.),(.5,.55),(.5,-.25)]; ts=np.array([-.5,0,.5]); Rs=[]
    for t in ts:
        P=corte(v,T,c+d*t*ancho,d,rmax); r=radios(casco(np.c_[(P-c)@x,(P-c)@y])); r=sum(np.roll(r,k)*w for k,w in ((-2,.1),(-1,.2),(0,.4),(1,.2),(2,.1))); Rs.append(r)
    V=[]; 
    for t,h in perfil:
        r=np.array([np.interp(t,ts,[Rs[0][k],Rs[1][k],Rs[2][k]]) for k in range(N)])+holgura+alto*h
        for k in range(N): a=2*np.pi*k/N; V.append(c+d*t*ancho+(x*np.cos(a)+y*np.sin(a))*r[k])
    V=np.array(V); m=len(perfil); F=[]
    for i in range(m-1):
        for k in range(N): a,b=i*N+k,i*N+(k+1)%N; F+=[(a,b,a+N),(b,b+N,a+N)]
    F=np.array(F); n=np.zeros_like(V); g=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]])
    if (g*(V[F].mean(1)-c)).sum()<0: F=F[:,::-1]; g=-g
    for k in range(3): np.add.at(n,F[:,k],g)
    n/=np.linalg.norm(n,axis=1)[:,None]; print(H[hueso][0],'radio',np.round([Rs[1].min(),Rs[1].max()],3),'centro',np.round(c,2))
    I=np.linalg.inv(W[hueso]); return hueso,V,n,F,(V@I[:3,:3].T+I[:3,3]),(n@I[:3,:3].T)
def pose(H,v,bi,bw):
    W=mundo(H); M=np.array([W[i]@H[i][4] for i in range(len(H))]); h=np.c_[v,np.ones(len(v))]; r=np.zeros((len(v),4))
    for k in range(4): r+=bw[:,k:k+1]*np.einsum('nij,nj->ni',M[bi[:,k]],h)
    return W,r[:,:3]
def guardar(f,A):
    with open(f,'wb') as o:
        o.write(b'ARO1'+struct.pack('<i',len(A)))
        for h,_,_,F,V,n in A: o.write(struct.pack('<3i',h,len(V),F.size)+V.astype('<f4').tobytes()+n.astype('<f4').tobytes()+F.astype('<u2').tobytes())
def caballo():
    H,v,bi,bw,T=cargar(AQ+'MiMod_Alce/Caballo/Caballo.bin'); W,p=pose(H,v,bi,bw); o=lambda i:W[i][:3,3]; A=[aro(H,W,p,T[0],11,o(11)*.75+o(12)*.25,o(12)-o(11),.05,.014,.008,.42)]
    for ar,ab in ((42,43),(48,49),(57,58),(63,64)): A.append(aro(H,W,p,T[0],ar,o(ab)+(o(ar)-o(ab))*.22,o(ar)-o(ab),.045,.010,.006,.13))
    return H,p,T,A
def candy():
    H,v,bi,bw,T=cargar(AQ+'MiMod_Mascota/Candy/Candy.bin'); W,p=pose(H,v,bi,bw); o=lambda i:W[i][:3,3]; c=o(8)*.7+o(9)*.3; d=o(9)-o(7)
    P=p[np.unique(T[1])]; d1=d/np.linalg.norm(d); s=(P-c)@d1; q=P[(abs(s)<.012)]; r=np.linalg.norm((q-c)-((q-c)@d1)[:,None]*d1,axis=1); r=r[r<.3]; print('pelo a',np.percentile(r,[10,50,80,95,100]).round(3))
    return H,p,T,[aro(H,W,p,T[0],8,c,d,.022,.009,HOL,.2)]
HOL=.022
if __name__=='__main__':
    H,p,T,A=caballo(); guardar(AQ+'MiMod_Alce/Caballo/Aros.bin',A); H,p,T,B=candy(); guardar(AQ+'MiMod_Mascota/Candy/Aros.bin',B)
