# tarjetas de pelo + texturas finales
import sys; P=sys.argv[1]; import numpy as np, hueso; from PIL import Image,ImageDraw,ImageFilter; from numpy.random import default_rng
rg=default_rng(7); b=np.load(P+'/bajo.npz'); z=np.load(P+'/mov.npz'); v,n,t=b['v'],b['n'],b['t']; luv=b['luv'].reshape(-1,3,2); o4,w4=z['o4'],z['w4']; E=hueso.E
# --- color: blanco limpio
c=np.asarray(Image.open(P+'/h_color.png').convert('RGB')).astype(float); H=c.shape[0]; pos=np.load(P+'/h_pos.npy'); pos=np.asarray(np.kron(pos,np.ones((2,2,1)))) ; Y=pos[...,2]; Zf=-pos[...,1]; X=pos[...,0]
lum=c.mean(2); sat=(c.max(2)-c.min(2))/np.maximum(c.max(2),1)
cara=(Zf>.88)&(Y>1.5); pie=Y<.30; collar=(sat>.28)&(lum<150)|(lum<95); hay=pos[...,3]>.5
print('en cuerpo oscuro',((~cara)&(~pie)&collar&hay).mean())
cuerpo=(~cara)&(~pie)
zcol=(Zf>.6)&(Zf<1.12)&(Y>1.2)&(Y<1.72)      # donde va el collar
m=cuerpo&~(collar&zcol); m=np.asarray(Image.fromarray((m*255).astype('u1')).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(3))).astype(float)/255
g=np.clip(lum,120,255); g=235+(g-235)*.45; lim=np.stack([g,g*.988,g*.965],-1)
c2=c*(1-m[...,None])+lim*m[...,None]
f=np.clip((sat*4),0,1)*(lum<230); suav=lum[...,None]*np.array([1.0,.985,.96]); cc=(cara&(lum>150)&(sat<.12)); mc=np.asarray(Image.fromarray((cc*255).astype('u1')).filter(ImageFilter.GaussianBlur(2))).astype(float)/255; c2=c2*(1-mc[...,None])+suav*mc[...,None]
c2*=.90; Image.fromarray(c2.clip(0,255).astype('u1')).save(P+'/Cuerpo.png')
# --- tarjetas
tri=v[t]; ar=np.linalg.norm(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]),axis=1)/2; ce=tri.mean(1); y,zz,x=ce[:,1],ce[:,2],ce[:,0]
sm=lambda q: (lambda a:a*a*(3-2*a))(np.clip(q,0,1)); lc=luv.mean(1); pix=c[(lc[:,1]*H).astype(int).clip(0,H-1),(lc[:,0]*H).astype(int).clip(0,H-1)]; claro=pix.mean(1)>165
cola=z['o4'][t[:,0],0]>=[str(q) for q in np.load(P+'/pesos.npz')['nm']].index('tail_01')
# largo del pelo (unidades crudas) por zona
L=np.full(len(t),.075)
cuello=sm((zz-.45)/.2)*sm((y-1.05)/.15); L=L+(.13-.075)*cuello
pecho=sm((zz-.75)/.15)*sm((1.45-y)/.15)*sm((y-.8)/.1); L=np.maximum(L,.075+.085*pecho)
vientre=sm((1.0-y)/.12)*(y>.68)*(abs(x)<.24)*(zz>-.3)*(zz<.6); L=np.maximum(L,.075+.06*vientre)
muslo=sm((-.60-zz)/.12)*(y>.62)*(~cola); L=np.maximum(L,.075+.085*muslo); L=np.where(cola,.16,L)
patab=sm((.72-y)/.12)*(~cola); L=L*(1-patab)+.035*patab
cab=(zz>.90)&(y>1.45); hoc=(zz>1.13)|((y>1.93)&(zz>.9)); L=np.where(cab,.06+.05*sm((1.08-zz)/.15),L)
D=np.where(cola,1.7,1.15)*(1+.5*cuello+.4*pecho+.5*muslo); D=np.where(patab>.8,0,D); D=np.where(cab,1.3,D); D=np.where(hoc|~claro|(y<.60)&~cola,0,D)
esp=(L*.62)**2; N_=ar*D/esp; print('tarjetas esperadas',N_.sum()); NC=int(sys.argv[2]); pr=N_/N_.sum(); sel=rg.choice(len(t),NC,p=pr)
r1,r2=rg.random(NC),rg.random(NC); q=np.sqrt(r1); ba=np.stack([1-q,q*(1-r2),q*r2],1); p=(tri[sel]*ba[:,:,None]).sum(1); nn=(n[t[sel]]*ba[:,:,None]).sum(1); nn/=np.linalg.norm(nn,axis=1,keepdims=True)
# sentido del pelo
Tj=np.array([(1.36,-.68),(1.22,-.82),(1.05,-.905),(.88,-.97),(.74,-1.06),(.645,-1.17),(.60,-1.29),(.60,-1.41),(.6,-1.5)]); 
fl=np.tile([0,-.35,-1.],(NC,1)); yy,zs=p[:,1],p[:,2]
kk=yy<.95; fl[kk]=[0,-1,-.35]; pe=(zs>.7)&(yy<1.5); fl[pe]=[0,-1,-.25]; cu=(zs>.55)&(yy>=1.5); fl[cu]=[0,-.75,-.65]; mu=(zs<-.45)&(yy<1.2); fl[mu]=[0,-.85,-.5]
ic=np.where(cola[sel])[0]; dd=((p[ic,None,1:]-Tj[None])**2).sum(2).argmin(1); td=np.gradient(Tj,axis=0)[dd]; fl[ic]=np.c_[td[:,0]*0+.0,td]
fl[ic]/=np.linalg.norm(fl[ic],axis=1,keepdims=True); fl=fl/np.linalg.norm(fl,axis=1,keepdims=True)+rg.normal(0,.22,(NC,3)); fl-=nn*(fl*nn).sum(1,keepdims=True); fl/=np.linalg.norm(fl,axis=1,keepdims=True)
la=np.cross(nn,fl); gi=rg.normal(0,.35,NC); la=la*np.cos(gi)[:,None]+nn*np.sin(gi)[:,None]
l=L[sel]*rg.uniform(.8,1.25,NC); an=l*rg.uniform(.42,.6,NC); espon=np.clip((L[sel]-.075)/.07,0,1); alza=np.radians(rg.uniform(4,11,NC)*(1-espon)+rg.uniform(9,30,NC)*espon); l=l*(1+.35*(1-espon)); col=rg.integers(0,8,NC); vi=rg.random(NC)<.5
V=[];NN=[];U=[];Tt=[];TG=[]; 
S=[(0,-.004,1.0),(.5,None,1.0),(1.,None,.8)]
for k,(s,h,an_) in enumerate(S):
    alt=-.006 if k==0 else (np.sin(alza)*l*s*(1 if k==1 else .78)); ad=s*np.cos(alza)*l
    c0=p+fl*ad[:,None]*(1 if k else 0)+nn*(np.asarray(alt)*np.ones(NC))[:,None]
    for sg in (-1,1):
        V.append(c0+la*(sg*an*.5*an_)[:,None]); m_=nn*.8+fl*.0+la*(sg*.25); NN.append(m_/np.linalg.norm(m_,axis=1,keepdims=True)); u0=np.where(vi,sg,-sg)*.5+.5; U.append(np.c_[(col+.03+u0*.94)/8,np.full(NC,.985-s*.97)]); TG.append(np.c_[la*np.where(vi,1,-1)[:,None],np.where(vi,1.,-1.)])
V=np.stack(V,1); NN=np.stack(NN,1); U=np.stack(U,1); TG=np.stack(TG,1); i=np.arange(NC)[:,None]*6
T=np.concatenate([i+[0,2,1],i+[1,2,3],i+[2,4,3],i+[3,4,5]]) 
nb=int(o4.max())+1; WF=np.zeros((len(v),44)); np.put_along_axis(WF,o4,w4,1); wp=(WF[t[sel]]*ba[:,:,None]).sum(1); O=np.argsort(-wp,1)[:,:4]; WW=np.take_along_axis(wp,O,1); WW/=WW.sum(1,keepdims=True)
np.savez(P+'/pelo.npz',v=hueso.m(V.reshape(-1,3)),n=NN.reshape(-1,3),u=U.reshape(-1,2),tan=TG.reshape(-1,4),t=T,o=np.repeat(O,6,0),w=np.repeat(WW,6,0)); print('tarjetas',NC,'tri',len(T))
# --- textura de mechones
W,Hh=1024,512; SS=2; al=np.zeros((Hh*SS,W*SS),'f4'); co=np.zeros((Hh*SS,W*SS),'f4'); im=Image.new('L',(W*SS,Hh*SS),0); ic_=Image.new('L',(W*SS,Hh*SS),205); da,dc=ImageDraw.Draw(im),ImageDraw.Draw(ic_); cw=W*SS/8
for k in range(8):
    for h in range(105):
        a=rg.random(); x0=(k+.10+.80*a)*cw; lg=min(1,.12+(1-abs(a-.5)*rg.uniform(.3,.9))*rg.beta(2.2,2.0)*1.05); x1=x0+rg.normal(0,.09)*cw+(.5-a)*cw*.25; cu_=rg.normal(0,.05)*cw; y0=Hh*SS*.995; y1=y0-lg*Hh*SS*.97; gr=int(np.clip(rg.normal(228,9),200,250)); pts=[]
        for s in np.linspace(0,1,14): pts.append((np.clip(x0+(x1-x0)*s+cu_*np.sin(s*3.1),k*cw+4,(k+1)*cw-4),y0+(y1-y0)*s))
        for j in range(13):
            s=j/13; w=max(1,round((1-s)**.6*5.5*SS/2)); da.line([pts[j],pts[j+1]],fill=255,width=w); dc.line([pts[j],pts[j+1]],fill=int(gr*(.90+.10*min(1,s*1.8))),width=w)
im=im.resize((W,Hh),Image.BOX); ic_=ic_.resize((W,Hh),Image.BOX); A=np.asarray(im).astype(float); C=np.asarray(ic_).astype(float)*.985; Image.fromarray(np.stack([C,C*.985,C*.96,A],-1).clip(0,255).astype('u1')).save(P+'/Pelo.png'); print('cobertura',(A>115).mean())
