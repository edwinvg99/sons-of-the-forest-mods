import json,struct,numpy as np
class G:
    def __init__(s,f):
        b=open(f,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; s.g=json.loads(b[20:20+n]); s.b=b[20+n+8:]
        g=s.g; s.N=g['nodes']; s.par={c:i for i,x in enumerate(s.N) for c in x.get('children',[])}
    def acc(s,i):
        a=s.g['accessors'][i]; v=s.g['bufferViews'][a['bufferView']]
        t={5120:'i1',5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]; k={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
        d=np.dtype(t); o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride') or d.itemsize*k; c=a['count']
        r=np.lib.stride_tricks.as_strided(np.frombuffer(s.b,d,offset=o,count=1+((c-1)*st+(k-1)*d.itemsize)//d.itemsize) if o%d.itemsize==0 else None,(c,k),(st,d.itemsize)).copy()
        return r[:,0] if k==1 else r
    def img(s,i):
        v=s.g['bufferViews'][s.g['images'][i]['bufferView']]; o=v.get('byteOffset',0); return s.b[o:o+v['byteLength']]
def qm(q):
    x,y,z,w=np.moveaxis(np.asarray(q,float),-1,0)
    return np.stack([np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],-1),np.stack([2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],-1),np.stack([2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],-1)],-2)
def mat(n):
    if 'matrix' in n: return np.array(n['matrix'],float).reshape(4,4).T
    m=np.eye(4); m[:3,:3]=qm(n.get('rotation',[0,0,0,1]))*np.array(n.get('scale',[1,1,1])); m[:3,3]=n.get('translation',[0,0,0]); return m
