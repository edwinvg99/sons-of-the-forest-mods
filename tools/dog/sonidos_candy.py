import sys,wave,os,numpy as np; from oye import lee
P,out=sys.argv[1:3]; os.makedirs(out,exist_ok=True); R=44100
def corta(f,a,b): x,r=lee(f'{P}/ID{f}.wav'); y=x[int(a*r):int(b*r)]; return np.interp(np.arange(0,len(y),r/R),np.arange(len(y)),y)
def tono(y,k): return np.interp(np.arange(0,len(y)-1,k),np.arange(len(y)),y)          # k>1: más agudo y corto
def pasaalto(y,f): S=np.fft.rfft(y); q=np.fft.rfftfreq(len(y),1/R); return np.fft.irfft(S*np.clip((q-f*.6)/(f*.4),0,1),len(y))
def pasabajo(y,f): S=np.fft.rfft(y); q=np.fft.rfftfreq(len(y),1/R); return np.fft.irfft(S*np.clip((f*1.4-q)/(f*.4),0,1),len(y))
def bordes(y,a,b): y=y.copy(); n,m=int(a*R),int(b*R); y[:n]*=np.linspace(0,1,n); y[-m:]*=np.linspace(1,0,m)**1.5; return y
def estira(y,k,L=2048):    # más largo sin cambiar el tono
    H=L//2; w=np.hanning(L); o=np.zeros(int(len(y)*k)+2*L); p=0; ant=None; i=0
    while i+L<len(o) and int(i/k)+L+600<len(y):
        s=int(i/k)
        if ant is not None:
            c=[(y[s+d:s+d+H]*ant).sum() for d in range(0,600,4)]; s+=4*int(np.argmax(c))
        o[i:i+L]+=y[s:s+L]*w; ant=y[s+H:s+H+H]; i+=H
    return o[:i+H]
def guarda(n,y,pico):
    y=y/abs(y).max()*pico; w=wave.open(f'{out}/{n}.wav','wb'); w.setparams((1,2,R,0,'NONE','')); w.writeframes((y*32767).astype('<i2').tobytes()); w.close(); print(n,'%.2fs'%(len(y)/R),'rms %.2f'%np.sqrt((y**2).mean()))
for i,(a,b) in enumerate([(.03,.42),(.84,1.22),(4.64,5.05),(6.58,7.05),(7.48,7.95),(8.74,9.2)]): guarda(f'Ladrido{i+1}',bordes(pasaalto(tono(corta('0112',a,b),1.06),110),.004,.08),.9)
for i,(a,b) in enumerate([(2.95,5.35),(5.12,7.3),(9.9,12.0)]): guarda(f'Jadeo{i+1}',bordes(pasaalto(corta('1547',a,b),150),.12,.25),.55)
g=corta('0682',.08,.70); g=pasabajo(pasaalto(g,90),5200); env=np.sqrt(np.convolve(g**2,np.ones(2205)/2205,'same'))+1e-5; g=g/env
for i,k in enumerate((.56,.50)):
    y=tono(g,k); n=int(.18*R); z=np.zeros(2*len(y)-n); f=np.ones(len(y)); f[:n]=np.linspace(0,1,n); f[-n:]=np.linspace(1,0,n); z[:len(y)]+=y*f; z[len(y)-n:]+=y*f*.9; t=np.arange(len(z))/R; guarda(f'Grunido{i+1}',bordes(z*(.75+.25*np.sin(2*np.pi*.7*t)),.15,.35),.6)
u=corta('2955',.30,1.36); guarda('Aullido',bordes(pasabajo(pasaalto(tono(estira(u,2.9),1.35),180),5000),.25,.7),.6)
guarda('Quejido1',bordes(pasabajo(tono(corta('2955',.75,1.33),2.1),7000),.05,.12),.4); guarda('Quejido2',bordes(pasabajo(tono(corta('2955',.35,.95),1.8),7000),.05,.12),.4)
