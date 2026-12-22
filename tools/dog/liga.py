# malla ligera + UV limpias + horneado de color, relieve y posición
import sys,time; P=sys.argv[sys.argv.index('--')+1]; NT=int(sys.argv[sys.argv.index('--')+2]); sys.path.insert(0,P+'/py'); from base import *; t0=time.time()
z=np.load(P+'/crudo.npz'); sc,co=escena(); alto=malla(z['v'],z['t'],z['u'],P+'/tex.png','alto')
import bmesh
def suelda(o,d):
    b=bmesh.new(); b.from_mesh(o.data); n=len(b.verts); bmesh.ops.remove_doubles(b,verts=b.verts,dist=d); bmesh.ops.dissolve_degenerate(b,dist=1e-6,edges=b.edges); print('soldar',n,'->',len(b.verts),'bordes',sum(e.is_boundary for e in b.edges),'no-manifold',sum(not e.is_manifold for e in b.edges)); b.to_mesh(o.data); b.free()
suelda(alto,1e-5)
bajo=alto.copy(); bajo.data=alto.data.copy(); bajo.name='bajo'; sc.collection.objects.link(bajo)
vl=bpy.context.view_layer; vl.objects.active=bajo
# cabeza y patas conservan más detalle
vg=bajo.vertex_groups.new(name='d'); 
for v in bajo.data.vertices:
    zf=-v.co.y; y=v.co.z; w=1.0 if (zf>.92 and y>1.5) else .55 if y<.3 else .0
    vg.add([v.index],1-w,'REPLACE')
m=bajo.modifiers.new('dec','DECIMATE'); m.ratio=NT/len(bajo.data.polygons); m.vertex_group='d'; m.vertex_group_factor=2; m.use_symmetry=False
for o in sc.objects: o.select_set(False)
bajo.select_set(True); bpy.ops.object.modifier_apply(modifier='dec'); bajo.vertex_groups.clear(); suelda(bajo,1e-4)
b=bmesh.new(); b.from_mesh(bajo.data)
for _ in range(4):
    e=[x for x in b.edges if x.calc_length()>.085 and not (-x.verts[0].co.y>1.0 and x.verts[0].co.z>1.5)]
    if not e: break
    bmesh.ops.subdivide_edges(b,edges=e,cuts=1,smooth=0); bmesh.ops.triangulate(b,faces=b.faces)
b.to_mesh(bajo.data); b.free()
sw=bajo.modifiers.new('sw','SHRINKWRAP'); sw.target=alto; bpy.ops.object.modifier_apply(modifier='sw')
print('tri',len(bajo.data.polygons),'%.0fs'%(time.time()-t0))
while bajo.data.uv_layers: bajo.data.uv_layers.remove(bajo.data.uv_layers[0])
bajo.data.uv_layers.new(name='UV'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.25,island_margin=.004,area_weight=0,correct_aspect=True,scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT'); print('uv %.0fs'%(time.time()-t0))
sc.render.engine='CYCLES'; sc.cycles.samples=4; sc.cycles.use_denoising=False; sc.render.bake.use_selected_to_active=True; sc.render.bake.cage_extrusion=.012; sc.render.bake.max_ray_distance=.03; sc.render.bake.margin=12
mb=bpy.data.materials.new('b'); mb.use_nodes=True; bajo.data.materials.clear(); bajo.data.materials.append(mb); N=mb.node_tree.nodes; ti=N.new('ShaderNodeTexImage'); N.active=ti
T=alto.data.materials[0].node_tree; im=[n for n in T.nodes if n.type=='TEX_IMAGE'][0]; out=[n for n in T.nodes if n.type=='OUTPUT_MATERIAL'][0]; em=T.nodes.new('ShaderNodeEmission'); T.links.new(em.outputs[0],out.inputs[0]); T.links.new(im.outputs[0],em.inputs[0])
alto.select_set(True); bajo.select_set(True); vl.objects.active=bajo
def hornea(n,tipo,flo=False,cs='sRGB',res=2048):
    i=bpy.data.images.new(n,res,res,float_buffer=flo); i.colorspace_settings.name=cs; ti.image=i; bpy.ops.object.bake(type=tipo)
    if flo: a=np.empty(res*res*4,'f4'); i.pixels.foreach_get(a); np.save(P+f'/h_{n}.npy',a.reshape(res,res,4)[::-1])
    else: i.filepath_raw=P+f'/h_{n}.png'; i.file_format='PNG'; i.save()
    print(n,'%.0fs'%(time.time()-t0))
hornea('color','EMIT'); hornea('normal','NORMAL',cs='Non-Color')
ge=T.nodes.new('ShaderNodeNewGeometry'); T.links.new(ge.outputs['Position'],em.inputs[0]); hornea('pos','EMIT',True,'Non-Color',1024)
me=bajo.data; me.calc_loop_triangles(); n=len(me.loop_triangles); L=np.empty(n*3,'i4'); me.loop_triangles.foreach_get('loops',L); VI=np.empty(len(me.loops),'i4'); me.loops.foreach_get('vertex_index',VI); uv=np.empty(len(me.loops)*2,'f4'); me.uv_layers[0].data.foreach_get('uv',uv); uv=uv.reshape(-1,2)
co_=np.empty(len(me.vertices)*3,'f4'); me.vertices.foreach_get('co',co_); co_=co_.reshape(-1,3); no=np.empty(len(me.vertices)*3,'f4'); me.vertices.foreach_get('normal',no); no=no.reshape(-1,3)
me.calc_tangents(); tg=np.array([l.tangent for l in me.loops]); bs=np.array([l.bitangent_sign for l in me.loops]); U=lambda p: np.c_[p[:,0],p[:,2],-p[:,1]]
np.savez(P+'/bajo.npz',v=U(co_),n=U(no),t=VI[L].reshape(-1,3),luv=np.c_[uv[L][:,0],1-uv[L][:,1]],ltan=np.c_[U(tg[L]),bs[L]]); print('listo %.0fs'%(time.time()-t0), 'verts',len(co_))
