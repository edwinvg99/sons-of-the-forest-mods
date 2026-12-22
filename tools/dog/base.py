import bpy,numpy as np
from mathutils import Vector
def escena(rx=1200,ry=1000,fondo=(.3,.36,.42,1),luz=2.2):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=rx; sc.render.resolution_y=ry
    try: sc.eevee.taa_render_samples=16
    except: pass
    sc.view_settings.view_transform='Standard'
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=fondo
    l=bpy.data.lights.new('s','SUN'); l.energy=luz; lo=bpy.data.objects.new('s',l); lo.rotation_euler=(.7,.5,.4); sc.collection.objects.link(lo)
    c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co; return sc,co
Z=lambda p: np.c_[-p[:,0],p[:,2],p[:,1]] if 0 else np.c_[p[:,0],-p[:,2],p[:,1]]   # glTF (Y arriba, Z frente) -> Blender
def malla(v,t,u,tex,nombre='m',alfa=False):
    me=bpy.data.meshes.new(nombre); me.from_pydata(Z(v).tolist(),[],t.tolist()); me.polygons.foreach_set('use_smooth',[True]*len(t)); uv=me.uv_layers.new(); q=u[t.ravel()]; uv.data.foreach_set('uv',np.c_[q[:,0],1-q[:,1]].ravel().astype('f4'))
    m=bpy.data.materials.new(nombre); m.use_nodes=True; T=m.node_tree; im=T.nodes.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(tex); b=T.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=.85; T.links.new(im.outputs[0],b.inputs['Base Color'])
    if alfa:
        r=T.nodes.new('ShaderNodeMath'); r.operation='GREATER_THAN'; r.inputs[1].default_value=.45; T.links.new(im.outputs[1],r.inputs[0]); T.links.new(r.outputs[0],b.inputs['Alpha'])
    me.materials.append(m); me.update(); o=bpy.data.objects.new(nombre,me); bpy.context.scene.collection.objects.link(o); return o
def foto(sc,co,p,t,f,orto=None):
    if orto: co.data.type='ORTHO'; co.data.ortho_scale=orto
    p=Z(np.array([p],float))[0]; t=Z(np.array([t],float))[0]; co.location=p; co.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=f; bpy.ops.render.render(write_still=True)
