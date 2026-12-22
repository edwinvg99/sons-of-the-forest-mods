import sys; P=sys.argv[sys.argv.index('--')+1]; sys.path.insert(0,P+'/py'); from base import *; import hueso
z=np.load(P+'/bajo.npz'); nm,pad,j=hueso.junta(z['v']); v=hueso.m(z['v']); sc,co=escena()
F=10. # el peso por calor va mejor en grande
me=bpy.data.meshes.new('m'); me.from_pydata((Z(v)*F).tolist(),[],z['t'].tolist()); o=bpy.data.objects.new('m',me); sc.collection.objects.link(o)
ad=bpy.data.armatures.new('a'); ao=bpy.data.objects.new('a',ad); sc.collection.objects.link(ao); bpy.context.view_layer.objects.active=ao; bpy.ops.object.mode_set(mode='EDIT')
hijo={'root':None,'jaw':(0,1.62,1.42),'fingers':(0,-.055,.10),'toes':(0,-.06,.10),'ear_02':(0,.11,0),'tail_08':(.02,0,-.07)}
pj=Z(j)*F; no=['root','spine_01','jaw']
for i,n in enumerate(nm):
    if n in('root','pelvis'): continue
    b=ad.edit_bones.new(n); b.head=pj[i]; k=[c for c in range(len(nm)) if pad[c]==i and not nm[c].startswith(('scapula','ear_01','thigh','jaw'))]
    base=n[:-2] if n[-2:] in('_L','_R') else n
    if k: b.tail=pj[k[0]]
    elif n=='jaw': b.tail=Z(hueso.m(np.array([hijo['jaw']],float)))[0]*F
    elif n=='head': b.tail=Z(hueso.m(np.array([(0,1.80,1.38)],float)))[0]*F
    elif base in hijo: b.tail=pj[i]+Z(np.array([hijo[base]],float)*hueso.E)[0]*F
    else: print('sin cola',n); b.tail=pj[i]+np.array([0,0,.1])*F
# huesos de cadera para que la pelvis tenga dueño
bpy.ops.object.mode_set(mode='OBJECT'); [x.select_set(False) for x in sc.objects]; o.select_set(True); ao.select_set(True); bpy.context.view_layer.objects.active=ao
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
W=np.zeros((len(v),len(nm))); g=[nm.index(x.name) for x in o.vertex_groups]
for x in me.vertices:
    for q in x.groups: W[x.index,g[q.group]]=q.weight
print('sin peso',(W.sum(1)<1e-3).sum()); np.savez(P+'/pesos.npz',W=W,nm=nm,pad=pad,j=j,v=v)
