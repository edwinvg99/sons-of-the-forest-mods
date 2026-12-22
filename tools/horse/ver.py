import bpy,sys,os,numpy as np
from mathutils import Vector,Quaternion
d,out=sys.argv[sys.argv.index('--')+1:]; z=np.load(d+'/prev.npz'); pad=z['padre']; B=z['bind']
def qm(q):
    x,y,z_,w=q.T; return np.array([[1-2*(y*y+z_*z_),2*(x*y-z_*w),2*(x*z_+y*w)],[2*(x*y+z_*w),1-2*(x*x+z_*z_),2*(y*z_-x*w)],[2*(x*z_-y*w),2*(y*z_+x*w),1-2*(x*x+y*y)]]).transpose(2,0,1)
def pose(c,f):
    P=z['P_'+c]; Q=z['Q_'+c]; k=int(f*(P.shape[1]-1)); L=np.tile(np.eye(4),(len(pad),1,1)); L[:,:3,:3]=qm(Q[:,k]); L[:,:3,3]=P[:,k]; W=[]
    for i in range(len(pad)): W.append(L[i] if pad[i]<0 else W[pad[i]]@L[i])
    M=np.array(W)@B; v=np.c_[z['p'],np.ones(len(z['p']))]; return np.einsum('ni,nijk,nk->nj',z['w'],M[z['b']],v)[:,:3]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=480; sc.render.resolution_y=400
try: sc.eevee.taa_render_samples=16
except: pass
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.55,.6,.65,1)
l=bpy.data.lights.new('s','SUN'); l.energy=3; lo=bpy.data.objects.new('s',l); lo.rotation_euler=(.8,.3,.6); sc.collection.objects.link(lo)
mats=[]
for n in ['Cuerpo','Pelo','Silla']:
    m=bpy.data.materials.new(n); m.use_nodes=True; t=m.node_tree; im=t.nodes.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(f'{d}/{n}.png'); b=t.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=.75; t.links.new(im.outputs[0],b.inputs['Base Color'])
    if n=='Pelo':
        r=t.nodes.new('ShaderNodeMath'); r.operation='GREATER_THAN'; r.inputs[1].default_value=.5; t.links.new(im.outputs[1],r.inputs[0]); t.links.new(r.outputs[0],b.inputs['Alpha'])
    mats.append(m)
F=[z['s0'].reshape(-1,3),z['s1'].reshape(-1,3),z['s2'].reshape(-1,3)]; T=np.concatenate(F).astype(int)
me=bpy.data.meshes.new('c'); P0=pose('Quieto1',0); U=lambda p: np.c_[p[:,0],p[:,2],p[:,1]]   # Unity -> Blender (cambia de mano)
me.from_pydata(U(P0).tolist(),[],T.tolist()); [me.materials.append(m) for m in mats]; me.polygons.foreach_set('material_index',np.repeat([0,1,2],[len(f) for f in F])); me.polygons.foreach_set('use_smooth',[True]*len(T))
uv=me.uv_layers.new(); q=z['u'][T.ravel()]; uv.data.foreach_set('uv',np.c_[q[:,0],1-q[:,1]].ravel().astype('f4')); o=bpy.data.objects.new('c',me); sc.collection.objects.link(o)
c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co; c.lens=45
k=0; print('frente +Z: cabeza z',P0[:,2].max(),'normal hacia fuera',me.polygons[0].normal)
for n,f,cam in [('Quieto1',0,(4,2.2,1.9)),('Quieto1',0,(-3.2,3.6,1.8)),('Paso',.1,(4.4,.6,1.6)),('Paso',.6,(4.4,.6,1.6)),('Galope',.0,(4.8,.6,1.6)),('Galope',.3,(4.8,.6,1.6)),('Galope',.6,(4.8,.6,1.6)),('Salto',.45,(4.8,.6,1.6)),('Comer',.5,(4.6,1.4,1.6)),('Encabritar',.35,(4.8,.6,1.6)),('GalopeI',.3,(1,5,1.9)),('Quieto2',.5,(-2.5,-4,2.2))]:
    P=pose(n,f); me.vertices.foreach_set('co',U(P).ravel().astype('f4')); me.update(); co.location=cam; co.rotation_euler=(Vector((0,.1,1.05))-Vector(cam)).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=f'{out}/v{k:02d}.png'; bpy.ops.render.render(write_still=True); k+=1
