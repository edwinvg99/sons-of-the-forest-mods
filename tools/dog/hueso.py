# esqueleto de Candy: articulaciones en el modelo crudo -> metros
import numpy as np
E=.446; SUELO=.042; ZC=-.05
def junta(v):
    def cx(y,z,r,lado=None):   # centro x de la malla cerca de (y,z)
        k=(np.hypot(v[:,1]-y,v[:,2]-z)<.1)&((v[:,0]*lado>0) if lado else True); return (v[k,0].min()+v[k,0].max())/2
    B=[('root',None,(0,SUELO,ZC)),('pelvis','root',(0,1.32,-.42)),('spine_01','pelvis',(0,1.32,-.42)),('spine_02','spine_01',(0,1.36,-.22)),('spine_03','spine_02',(0,1.37,0)),('spine_04','spine_03',(0,1.36,.2)),('spine_05','spine_04',(0,1.34,.41)),
       ('neck_01','spine_05',(0,1.36,.62)),('neck_02','neck_01',(0,1.47,.75)),('neck_03','neck_02',(0,1.60,.86)),('head','neck_03',(0,1.75,.95)),('jaw','head',(0,1.71,1.08))]
    for s,l in ((1,'L'),(-1,'R')):
        B+=[('ear_01_'+l,'head',(.15*s,1.99,.99)),('ear_02_'+l,'ear_01_'+l,(.17*s,2.09,1.0))]
        B+=[('scapula_'+l,'spine_05',(.10*s,1.42,.50)),('upperarm_'+l,'scapula_'+l,(.18*s,1.06,.80)),('forearm_'+l,'upperarm_'+l,(cx(.78,.62,.05,s),.80,.585)),('hand_'+l,'forearm_'+l,(cx(.28,.66,.05,s),.27,.645)),('fingers_'+l,'hand_'+l,(cx(.12,.73,.04,s),.12,.735))]
        B+=[('thigh_'+l,'pelvis',(.13*s,1.22,-.54)),('shin_'+l,'thigh_'+l,(.19*s,.79,-.37)),('foot_'+l,'shin_'+l,(cx(.42,-.79,.05,s),.42,-.79)),('toes_'+l,'foot_'+l,(cx(.13,-.72,.04,s),.13,-.73))]
    T=[(1.36,-.68),(1.22,-.82),(1.05,-.905),(.88,-.97),(.74,-1.06),(.645,-1.17),(.60,-1.29),(.60,-1.41)]
    for i,(y,z) in enumerate(T): B.append(('tail_%02d'%(i+1),'pelvis' if i==0 else 'tail_%02d'%i,(cx(y,z,.05),y,z)))
    nm=[b[0] for b in B]; pad=[-1 if b[1] is None else nm.index(b[1]) for b in B]; return nm,pad,m(np.array([b[2] for b in B],float))
def m(p): return (p-[0,SUELO,ZC])*E
