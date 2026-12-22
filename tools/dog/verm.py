# renderiza poses: ver.py P salida clip:f:cam ...
import sys; a=sys.argv[sys.argv.index('--')+1:]; P=a[0]; sys.path.insert(0,P+'/py'); from base import *
z=np.load(P+'/mov.npz'); q=np.load(P+'/pesos.npz'); b=np.load(P+'/bajo.npz'); j,v=q['j'],q['v']; o4,w4=z['o4'],z['w4']
sc,co=escena(480,380); t=b['t']; me=bpy.data.meshes.new('c'); me.from_pydata(Z(v).tolist(),[],t.tolist()); me.polygons.foreach_set('use_smooth',[True]*len(t)); uv=me.uv_layers.new(name='UV'); l=b['luv']; uv.data.foreach_set('uv',np.c_[l[:,0],1-l[:,1]].ravel().astype('f4'))
m=bpy.data.materials.new('c'); m.use_nodes=True; T=m.node_tree; im=T.nodes.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(P+'/Cuerpo.png'); B=T.nodes['Principled BSDF']; B.inputs['Roughness'].default_value=.85; T.links.new(im.outputs[0],B.inputs['Base Color'])
i2=T.nodes.new('ShaderNodeTexImage'); i2.image=bpy.data.images.load(P+'/h_normal.png'); i2.image.colorspace_settings.name='Non-Color'; nn=T.nodes.new('ShaderNodeNormalMap'); T.links.new(i2.outputs[0],nn.inputs['Color']); T.links.new(nn.outputs[0],B.inputs['Normal'])
me.materials.append(m); o=bpy.data.objects.new('c',me); sc.collection.objects.link(o)
pm=bpy.data.meshes.new('s'); pm.from_pydata([(-5,-5,0),(5,-5,0),(5,5,0),(-5,5,0)],[],[(0,1,2,3)]); ms=bpy.data.materials.new('s'); ms.use_nodes=True; ms.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.12,.17,.08,1); pm.materials.append(ms); sc.collection.objects.link(bpy.data.objects.new('s',pm))
CAM={'l':(1.9,.55,.05),'f':(.9,.7,1.7),'t':(1.3,.9,-1.5),'c':(.45,.75,1.15)}
h=np.load(P+'/pelo.npz'); hv,ho,hw=h['v'],h['o'],h['w']; hme=bpy.data.meshes.new('p'); hme.from_pydata(Z(hv).tolist(),[],h['t'].tolist()); hme.polygons.foreach_set('use_smooth',[True]*len(h['t'])); uv=hme.uv_layers.new(name='UV'); l=h['u'][h['t'].ravel()]; uv.data.foreach_set('uv',np.c_[l[:,0],1-l[:,1]].ravel().astype('f4'))
mp=bpy.data.materials.new('p'); mp.use_nodes=True; T=mp.node_tree; im=T.nodes.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(P+'/Pelo.png'); B=T.nodes['Principled BSDF']; B.inputs['Roughness'].default_value=.85; T.links.new(im.outputs[0],B.inputs['Base Color']); r=T.nodes.new('ShaderNodeMath'); r.operation='GREATER_THAN'; r.inputs[1].default_value=.45; T.links.new(im.outputs[1],r.inputs[0]); T.links.new(r.outputs[0],B.inputs['Alpha'])
hme.materials.append(mp); ho_=bpy.data.objects.new('p',hme); ho_.visible_shadow=False; sc.collection.objects.link(ho_)
def pon(m,p,nr):
    m.vertices.foreach_set('co',Z(p).ravel().astype('f4')); m.update()
    if nr is not None: m.normals_split_custom_set_from_vertices(Z(nr).tolist())
def piel(v,o,w,G,X,f,n=None):
    M=G[:,f]; TT=X[:,f]-np.einsum('bij,bj->bi',M,j); p=((np.einsum('nkij,nj->nki',M[o],v)+TT[o])*w[:,:,None]).sum(1); q=None if n is None else (np.einsum('nkij,nj->nki',M[o],n)*w[:,:,None]).sum(1); return p,q
CAM['F']=(.55,.62,.98); CAM['q']=(1.5,.75,.9)
for s in a[1:]:
    i,c,f,k=s.split(':'); i=int(i)
    if c=='reposo': p,q,pn=v,hv,h['n']
    else:
        G=z['G_'+c]; X=z['X_'+c]; f=int(float(f)*G.shape[1])%G.shape[1]; p,_=piel(v,o4,w4,G,X,f); q,pn=piel(hv,ho,hw,G,X,f,h['n'])
    pon(me,p,None); pon(hme,q,pn); foto(sc,co,CAM[k],(0,.36,.03) if k not in 'cF' else (0,.62,.35),f'{P}/r/v{i:02d}.png')
