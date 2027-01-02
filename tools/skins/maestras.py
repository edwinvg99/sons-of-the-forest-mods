# Guardián y Eclipse: dibujos continuos pensados para moverse (sin figuras sueltas). Lo corre genera_skins.py, o solo: python maestras.py <salida>
import sys, os
if __name__=='__main__':
    L=open('genera_skins.py',encoding='utf-8').read().split('\n'); SA=sys.argv[1]; sys.argv=['x','1024',SA]; exec('\n'.join(L[:18]+['Y,X=np.mgrid[0:N,0:N]/N']+L[65:66]+L[67:69]+L[70:73])); A={}; B={}
from scipy.ndimage import map_coordinates as _mc, gaussian_filter as _gf
Y_,X_=np.mgrid[0:N,0:N]/N; _s=lambda a,b,t:(lambda q:q*q*(3-2*q))(np.clip((t-a)/(b-a),0,1))
# --- Guardián: placas de acero en estrella; por las uniones corre la energía
_n=3; _x,_y=X_*_n,Y_*_n; _p=lambda s:np.abs((s+.5)%1-.5)
_a=.29; _b=.41; _d=np.stack([np.abs(_p(_x)-_a),np.abs(_p(_y)-_a),np.abs(_p(_x+_y)-_b)/2**.5,np.abs(_p(_x-_y)-_b)/2**.5]); _ds=np.sort(_d,0); _m=_ds[0]
_id=((_p(_x)>_a)*1+(_p(_y)>_a)*2+(_p(_x+_y)>_b)*4+(_p(_x-_y)>_b)*8); _t=np.random.default_rng(4).random(16)[_id]
_gr=np.hypot(*np.gradient(_gf(_m,1.2,mode='wrap')))*N/_n; _gy,_gx=np.gradient(_gf(_m,2.5,mode='wrap')); _luz=(-_gx*.5-_gy*.85); _luz=_luz/(np.abs(_luz).max()+1e-9)
_bis=1-_s(.022,.050,_m); _oro=_s(.010,.014,_m)*(1-_s(.026,.031,_m)); _cep=.5+.5*np.clip(ruido(40,.4,.25,3)*.5,-1,1)
_acero=rampa(np.clip(.18+.45*_t+.16*_cep,0,1),['0a0f1a','16233a','2a4163','54759c'])*(1+.9*_luz*_bis)[...,None]*(.72+.28*_s(.0,.09,_m))[...,None]
_dor=rampa(np.clip(.55+.5*_luz+.12*_cep,0,1),['3a2208','9a6a20','e8c060','fff0b8']); _rgb=_acero*(1-_oro[...,None])+_dor*_oro[...,None]
_fino=np.exp(-(np.abs(_m-.072)/.0045)**2)*(_t>.45)*.55; _en=np.maximum(np.maximum(1-_s(.005,.011,_m),.34*np.exp(-_m/.016)),_fino)
_f=u(remol(ruido(2.4,.35),3,30)); A['guardian']=rampa(_f,['001a50','0a50c0','28b0ff','c8f8ff','ffffff','58d0ff','0a60d0','002060']); B['guardian']=capa(_rgb,_en)
# --- Eclipse: obsidiana; cada borde tapa un sol y deja escapar su corona en una sola dirección
_g=_gf(remol(ruido(1.7,.28),2,34),2.2,mode='wrap'); _q=_g*1.15; _w=_q%1; _hy,_hx=np.gradient(_gf(_g,3,mode='wrap')); _h=np.hypot(_hx,_hy)+1e-5; _e=_w/1.15/_h      # a cuántos puntos del borde
_ry,_rx=Y_*N-_hy/_h*np.minimum(_e,90),X_*N-_hx/_h*np.minimum(_e,90); _nr=_gf(ruido(46,.35),1.5,mode='wrap'); _nr/=_nr.std(); _ra=_mc(_nr,[_ry,_rx],order=1,mode='wrap'); _rb=_mc(ruido(13,.35),[_ry,_rx],order=1,mode='wrap')
_la=np.clip(13+9*_rb+8*_ra,3.5,60); _on=_s(.18,.62,u(_mc(ruido(2.6,.3),[_ry,_rx],order=1,mode='wrap'))); _co=np.exp(-_e/_la)*(.45+.55*_on)+np.exp(-(_e/2.6)**2)*(.35+.65*_on)+.16*np.exp(-_e/46)*_on
_co*=_s(0,.06,1-_w); _ob=rampa(u(ruido(3)+.35*ruido(11)),['020205','07070d','12121d','1c1a2a']); _vi=np.exp(-(1-_w)/1.15/_h/9); _ob=_ob*(1-.8*_vi)[...,None]
A['eclipse']=rampa(u(remol(ruido(2.8,.4)+.25*ruido(9),3,30)),['5a0800','d83200','ff8a18','ffc860','ffe8b0','ffa830','f05008','6a0c00']); B['eclipse']=capa(_ob,np.clip(_co,0,1))
# --- Garras (Metal vivo): metal líquido que fluye; en los surcos late una luz roja
_rs=lambda a,f,q:(lambda d:_mc(a,[Y_*N+q*K*d,X_*N+q*K*d],order=1,mode='wrap'))(ruido(f,.35))
_g=_gf(_rs(ruido(1.9,.25),2,26),3,mode='wrap'); _q=_g*.95+.08*ruido(5,.3); _on2=.5-.5*np.cos(2*np.pi*_q); _al=_on2**.55; _hy,_hx=np.gradient(_gf(_al,2,mode='wrap')); _sc=9*N/100; _nz=1/np.sqrt(1+(_hx*_sc)**2+(_hy*_sc)**2); _nx,_ny=_hx*_sc*_nz,_hy*_sc*_nz
_re=_ny*.62+_nx*.28; _cie=np.clip(.5-.5*_re,0,1); _me=rampa(np.clip(_cie+.10*np.sin(_cie*14),0,1),['050608','14161c','3c424e','0c0d12','6a7484','c8d4e4','f4f8ff'])*(.35+.65*_s(.05,.5,_al))[...,None]
A['garras']=rampa(u(remol(ruido(2.6,.4),3,30)),['2a0004','a00010','ff1a20','ff7050','ffe0c0','ff3028','c00818','3a0008']); B['garras']=capa(_me,np.clip(np.exp(-(_al/.20)**2)*.95+.34*np.exp(-_al/.22),0,1))
# --- Espectro (Niebla espectral): hebras de niebla encendidas bajo un vidrio verde casi negro
_f1=_rs(ruido(1.7,.25),2,60); _f2=_rs(ruido(3.2,.28),3,40); _gm=lambda f:np.hypot(*np.gradient(_gf(f,2,mode='wrap')))*N/9+.35; _ne=.95*np.exp(-(np.abs(_f1)/_gm(_f1)/.045)**1.2)+.34*np.exp(-np.abs(_f1)/_gm(_f1)/.16)+.55*np.exp(-(np.abs(_f2)/_gm(_f2)/.035)**1.2)+.22*np.exp(-np.abs(_f2)/_gm(_f2)/.13); _ma=.45+.55*_s(.2,.7,u(ruido(1.8,.35)))
A['espectro']=rampa(u(remol(ruido(2.4,.4),3,36)),['002a24','00806a','10e0a8','a0ffe0','f0fffa','30f0c0','008a90','003038']); B['espectro']=capa(rampa(u(ruido(3)+.4*ruido(13)),['010606','04110f','0a221e','12352f']),np.clip(_ne*_ma,0,1))
# --- Ascensión: cristal tallado; la luz corre por dentro y enciende las caras una por una
from scipy.spatial import Delaunay as _D
_r=np.random.default_rng(12); _k=9; _pt=np.stack(np.meshgrid(np.arange(_k),np.arange(_k)),-1).reshape(-1,2)+.5+(_r.random((_k*_k,2))-.5)*.86; _pt[:,0]+=.25*(np.arange(_k*_k)//_k%2); _pt/=_k; _pt=np.concatenate([_pt+[i,j] for i in(-1,0,1) for j in(-1,0,1)])
_T=_D(_pt); _xy=np.stack([X_.ravel()+.5/N,Y_.ravel()+.5/N],1); _si=_T.find_simplex(_xy); _tr=_T.transform[_si]; _b2=np.einsum('ijk,ik->ij',_tr[:,:2],_xy-_tr[:,2]); _ba=np.c_[_b2,1-_b2.sum(1)]
_v=_pt[_T.simplices]; _ar=np.abs(np.cross(_v[:,1]-_v[:,0],_v[:,2]-_v[:,0])); _lad=np.stack([np.linalg.norm(_v[:,(i+1)%3]-_v[:,(i+2)%3],axis=1) for i in range(3)],1); _db=((_ba*(_ar[:,None]/_lad)[_si]).min(1)*N).reshape(N,N)      # puntos hasta la arista
_ce=np.round((_v.mean(1)%1)*997).astype(int); _h1=((np.sin(_ce[:,0]*12.9898+_ce[:,1]*78.233)*43758.5453)%1)[_si].reshape(N,N); _h2=((np.sin(_ce[:,0]*39.3+_ce[:,1]*11.1)*24634.63)%1)[_si].reshape(N,N)
_gd=_ba[:,0].reshape(N,N); _to=np.clip(.10+.62*_h1**1.6+.22*(_gd-.33),0,1); _cr=rampa(_to,['0b0a24','241f58','4a4a9c','8a90d0','c8d0f0'])*(.80+.20*_s(0,7,_db))[...,None]; _cr=_cr+(np.exp(-(np.abs(_db-5)/2.2)**2)*.16*_h2)[...,None]
_es=np.exp(-(_db/1.7)**2); _tl=(.05+.50*_h2**2.2)*(.55+.45*_gd)*_s(0,5,_db); _br=.20*np.exp(-_db/9)
A['ascension']=rampa(u(remol(ruido(2.0,.35),3,40)),['1a0a50','3a50ff','40e0ff','e8ffff','fff0b0','ff90d0','a040ff','1a0a50','2060ff','b0f8ff','ffffff','ffc8f0','6030e0']); B['ascension']=capa(_cr,np.clip(np.maximum(_es*.92,_tl+_br),0,1))
if __name__=='__main__':
    os.makedirs(SA,exist_ok=True); h=Image.new('RGB',(5000,1000)); ORD=('garras','guardian','leyenda','espectro','eclipse','tempestad','fenix','abismo','ascension')
    for i,k in enumerate(('garras','guardian','espectro','eclipse','ascension')):
        g=lambda a,n,q,s=None:(lambda m:(m if s is None else m.resize((s,s),Image.LANCZOS)).save(f'{SA}/{n}.jpg',quality=q,subsampling=2,optimize=True))(Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)))
        g(A[k],k,90,512); g(B[k][...,:3],k+'_capa',86); g(B[k][...,3],k+'_luz',88); z=im(np.clip(junta(k),0,1)) if 'junta' in globals() else im(A[k]*(1-B[k][...,3:])+B[k][...,:3]*B[k][...,3:]); h.paste(z.resize((1000,1000),Image.LANCZOS),(i*1000,0)); mi=z.crop((0,0,N*3//4,N*3//4)).resize((96,96),Image.LANCZOS)
        f=f'{SA}/miniaturas.bin'
        if os.path.exists(f):      # cambia solo su miniatura; el orden es el de genera_skins.py
            b=bytearray(open(f,'rb').read()); n=(len(b)-8)//(96*96*3); j=n-9+ORD.index(k); b[8+j*96*96*3:8+(j+1)*96*96*3]=np.asarray(mi).tobytes(); open(f,'wb').write(b)
