import sys; sys.path.insert(0,sys.argv[2]); sys.stdout.reconfigure(encoding='utf-8'); from pasos import *
import pasos
g=pasos.g; pies={'DI':'BN_L_Toe_042_043','DD':'BN_R_Toe_047_049','TI':'BN_L_Toe_2_055_058','TD':'BN_R_Toe_2_059_064'}
for ai,a in enumerate(g.g['animations']):
    d=max(g.g['accessors'][s['input']]['max'][0] for s in a['samplers']); t0=min(g.g['accessors'][s['input']]['min'][0] for s in a['samplers']); N=120; ts=np.linspace(t0,d,N+1)[:N]; W=pasos.pistas(ai,ts); o=[]
    for k,b in pies.items():
        y=W[J[nm.index(b)]][:,1,3]/10; ap=y<y.min()+.03; ini=[i/N for i in range(N) if ap[i] and not ap[i-1]]; o.append(k+' '+','.join('%.2f'%x for x in ini)+' (alto %.2f)'%np.ptp(y))
    print(ai,a['name'],'%.2fs'%(d-t0),' | '.join(o))
