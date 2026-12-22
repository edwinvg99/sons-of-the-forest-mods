# Pelo.png -> Pelo.tex: crin clara y neutra (el color se lo pone cada pelaje), DXT5 con mips; color y transparencia se reducen por separado o los bordes salen negros
import sys,io,struct,numpy as np; from PIL import Image
P,out=sys.argv[1:3]; a=np.asarray(Image.open(P+'/Pelo.png').convert('RGBA')).astype(float); s=a[...,3]>120; L=a[...,:3]@np.array([.3,.59,.11]); m=L[s].mean(); L=np.where(s,200+(L-m)*1.7,200).clip(90,250); a[...,:3]=L[...,None]*np.array([1,.985,.955])
cob=(a[...,3]>=128).mean(); r=[]; n0=a.shape[1],a.shape[0]
while True:
    h,w=a.shape[:2]; e=a.copy()
    if w<n0[0]:
        lo,hi=.2,8.
        for _ in range(18):
            k=(lo+hi)/2
            if (a[...,3]*k>=128).mean()<cob: lo=k
            else: hi=k
        e[...,3]*=min(hi,2.2)
    im=Image.fromarray(np.clip(e,0,255).astype('u1')); im=im.resize((max(4,w),max(4,h)),Image.NEAREST); f=io.BytesIO(); im.save(f,'DDS',pixel_format='DXT5'); d=f.getvalue(); c=max(1,(w+3)//4)*max(1,(h+3)//4)*16; r.append(d[128:128+c] if w>=4 and h>=4 else d[-c:])
    if w==1 and h==1: break
    sh,sw=(2 if h>1 else 1),(2 if w>1 else 1); a=a.reshape(h//sh,sh,w//sw,sw,4).mean((1,3))
d=b''.join(r); open(out+'/Pelo.tex','wb').write(struct.pack('<4i',n0[0],n0[1],12,len(r))+d); print(n0,len(r),'mips',len(d)//1024,'KB','cobertura %.2f'%cob)
