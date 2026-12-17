"""Blender 5.3. Two swords on the island combat sigil. Negative Y is the face."""
import bpy, bmesh
from math import cos, sin, tau, radians
from mathutils import Vector, Matrix
from pathlib import Path

out=Path(__file__).resolve().parent
dest=out.parents[1]/'Assets/_HGW/Resources/IslandPieces'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
sc=bpy.context.scene
white=bpy.data.materials.new('White Porcelain')
white.diffuse_color=(1,1,1,1)
shader=white.node_tree.nodes['Principled BSDF']
shader.inputs['Base Color'].default_value=white.diffuse_color
shader.inputs['Roughness'].default_value=.86
shader.inputs['Specular IOR Level'].default_value=.14
toon=white.node_tree.nodes.new('ShaderNodeBsdfToon')
toon.inputs['Size'].default_value=.49
toon.inputs['Smooth'].default_value=.05
toon.location=(-200,450)
mix=white.node_tree.nodes.new('ShaderNodeMixShader')
mix.inputs[0].default_value=.55
mix.location=(200,300)
white.node_tree.links.new(shader.outputs[0],mix.inputs[1])
white.node_tree.links.new(toon.outputs[0],mix.inputs[2])
output=white.node_tree.nodes['Material Output']
output.location=(440,300)
white.node_tree.links.new(mix.outputs[0],output.inputs['Surface'])

parts=[]
def solid(name,vertices,faces,bevel):
    me=bpy.data.meshes.new(name)
    me.from_pydata(vertices,[],faces)
    me.materials.append(white)
    bm=bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    bm.to_mesh(me)
    bm.free()
    ob=bpy.data.objects.new(name,me)
    sc.collection.objects.link(ob)
    if bevel:
        bpy.ops.object.select_all(action='DESELECT')
        ob.select_set(True)
        bpy.context.view_layer.objects.active=ob
        md=ob.modifiers.new('Soft rim','BEVEL')
        md.width=bevel
        md.segments=2
        md.harden_normals=False
        bpy.ops.object.modifier_apply(modifier=md.name)
    parts.append(ob)

def loft(name,rings,bevel=0):
    n=len(rings[0])
    k=(len(rings)-1)*n
    faces=[]
    for base in range(0,k,n):
        for i in range(n):
            a,b=base+i,base+(i+1)%n
            faces.append((a,b,b+n,a+n))
    faces.extend([tuple(range(n)),tuple(range(k,k+n))])
    solid(name,sum(rings,[]),faces,bevel)

def turn(name,profile,n=24,w=.003):
    loft(name,[[(r*cos(tau*i/n),r*sin(tau*i/n),z)
        for i in range(n)] for r,z in profile],w)

def crest(name,pts,d,w=.004):
    loft(name,[[(x,y,z) for x,z in pts] for y in [-d,d]],w)

def join(name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    if len(parts)>1:bpy.ops.object.join()
    o=parts[0]
    o.name=name
    o.data.name=name
    parts.clear()
    return o

# The entire second blade is reflected from the finished first mesh, including its bevels.
# Both ridges meet at the same depth. No front/back offset or painted inlay.
section=[(-1,0),(-.71,-.6),(0,-1),(.71,-.6),(1,0),(.71,.6),(0,1),(-.71,.6)]
loft('Blade',[[(x*w,y*d,z) for x,y in section] for z,w,d in [
    (-.3,.07,.035),(-.235,.091,.041),(.402,.073,.033),
    (.49,.058,.028),(.672,.001,.0005)]],0)
turn('Grip',[(.042,-.552),(.048,-.516),(.045,-.45),(.048,-.37),(.06,-.332)])
turn('Ferrule',[(.048,-.41),(.055,-.405),(.055,-.385),(.048,-.377)])
turn('Pommel',[(.02,-.652),(.064,-.621),(.074,-.593),(.074,-.568),(.057,-.542),
                (.057,-.526),(.063,-.517),(.063,-.506),(.047,-.498)])
half=[(0,-.24),(.087,-.27),(.149,-.254),(.182,-.228),
      (.204,-.268),(.175,-.326),(.082,-.347),(0,-.343)]
crest('Quillons',half+[(-x,z) for x,z in reversed(half[1:-1])],.042,.01)
crest('Guard',[(0,-.198),(.091,-.3),(0,-.4),(-.091,-.3)],.06,.012)
left=join('Dawn')
left.data.transform(Matrix.Rotation(radians(42),4,'Y'))
for poly in left.data.polygons:poly.use_smooth=False
left.data.update()
right=left.copy()
right.data=left.data.copy()
right.name=right.data.name='Dusk'
sc.collection.objects.link(right)
right.data.transform(Matrix.Diagonal((-1.,1.,1.,1.)))
right.data.flip_normals()
right.data.update()
assert all((Vector((-a.co.x,a.co.y,a.co.z))-b.co).length<1e-6
           for a,b in zip(left.data.vertices,right.data.vertices))
turn('Plinth',[(.272,0),(.303,.012),(.314,.026),(.314,.055),(.3,.067),
               (.275,.067),(.275,.079),(.289,.089),(.282,.105),(.256,.121),(.209,.132)],48,.002)
base=join('Seal')
# Local origin at the crossing for pitch compensation in the map camera.
for o in (left,right):o.location.z=.644
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(dest/'CrossedSwords.fbx'),use_selection=True,axis_forward='-Z',
    axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,use_triangles=True)
for o in (left,right,base):
    print(o.name,len(o.data.loop_triangles),[m.name for m in o.data.materials])
sc.world=bpy.data.worlds.new('Islands')
sc.world.color=(.35,.35,.36)
for pos,power,size in [((0,-3,4),245,2),((-2,1,2),95,2),((2,1,2),95,2)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    light=bpy.context.object
    light.data.energy=power
    light.data.size=size
    light.rotation_euler=(Vector((0,0,.5))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.mesh.primitive_plane_add(size=40,location=(0,0,-.002))
floor=bpy.data.materials.new('Studio')
floor.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.09,.087,.105,1)
bpy.context.object.data.materials.append(floor)
sc.render.use_freestyle=True
fs=bpy.context.view_layer.freestyle_settings
while len(fs.linesets):fs.linesets.remove(fs.linesets[0])
ls=fs.linesets.new('Contour')
ls.select_crease=False
ls.linestyle.color=(.05,.048,.06)
ls.linestyle.thickness=1.35
ls.linestyle.alpha=.88
bpy.ops.object.camera_add(location=(0,-4,1.42))
sc.camera=bpy.context.object
sc.camera.rotation_euler=(Vector((0,0,.59))-sc.camera.location).to_track_quat('-Z','Y').to_euler()
sc.camera.data.type='ORTHO'
sc.camera.data.ortho_scale=1.54
sc.render.engine='CYCLES'
sc.cycles.samples=12
sc.cycles.use_denoising=True
sc.render.resolution_x=sc.render.resolution_y=850
sc.render.filepath='//CrossedSwords.png'
for screen in bpy.data.screens:
    for a in screen.areas:
        if a.type=='VIEW_3D':
            a.spaces.active.shading.color_type='MATERIAL'
            a.spaces.active.region_3d.view_perspective='CAMERA'
            a.spaces.active.overlay.show_overlays=False
bpy.ops.wm.save_as_mainfile(filepath=str(out/'CrossedSwords.blend'))
bpy.ops.render.render(write_still=True)
