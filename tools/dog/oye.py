import sys,wave,glob,numpy as np
def lee(f):
    w=wave.open(f); n,c,b,r=w.getnframes(),w.getnchannels(),w.getsampwidth(),w.getframerate(); d=np.frombuffer(w.readframes(n),'u1').reshape(-1,c,b); return (d[:,0,b-1].astype('i1').astype(float)*256+d[:,0,b-2])/32768,r
if __name__=='__main__':
    for f in sorted(glob.glob(sys.argv[1]+'/ID*.wav')):
        x,r=lee(f); k=r//20; m=len(x)//k; e=np.sqrt((x[:m*k].reshape(-1,k)**2).mean(1)); print(f[-10:],r,'%.1fs'%(len(x)/r),'pico %.2f'%abs(x).max())
        S=abs(np.fft.rfft(x[:m*k].reshape(-1,k)*np.hanning(k),axis=1)); fr=np.fft.rfftfreq(k,1/r); ce=(S*fr).sum(1)/S.sum(1)
        for s in range(0,m,20): print('  %4.1f '%(s/20),' '.join('%02d'%min(99,int(200*q)) for q in e[s:s+20]),' | ',int(ce[s:s+20].mean()))
