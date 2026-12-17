from pathlib import Path
import bpy,math
from math import cos,sin,pi
from mathutils import Vector
out=Path(__file__).resolve().parent
dest=out.parents[1]/'Assets/_HGW/Resources/IslandPieces'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
materials={}
for name,h in dict(Snow='f3efe1',Lapis='203758',Bronze='bf7223',Gold='ffcf63',Glass='18bfe8',Light='60ffff',Steel='6c87a2').items():
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(h))+(1,)
    shader=m.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=m.diffuse_color
    if name=='Light':
        shader.inputs['Emission Color'].default_value=m.diffuse_color
        shader.inputs['Emission Strength'].default_value=2
    materials[name]=m
def spindle(mat,z,h,r,t=None,n=6,x=0,y=0):
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if t==None else t,depth=h,location=(x,y,z+h/2))
    obj=bpy.context.object
    obj.data.materials.append(materials[mat])
    return obj
for k,(mat,r,t,h) in enumerate([('Lapis',.5,.5,.05),('Gold',.5,.46,.025),('Snow',.46,.41,.075),('Lapis',.4,.4,.024),('Gold',.33,.33,.016),('Steel',.315,.27,.06),('Snow',.27,.29,.09),('Gold',.32,.32,.02),('Lapis',.32,.26,.04),('Light',.234,.234,.01)]):
    if k==0:z=0
    spindle(mat,z,h,r,t)
    z+=h
for i in range(6):
    a=i*pi/3
    x=.366*sin(a);y=.366*cos(a)
    h=.29 if y<0 else .5
    for mat,u,hh,r,t in [('Bronze',.12,.09,.093,.072),('Snow',.21,h,.067,.042),('Gold',.21+h,.04,.066,.055),('Lapis',.25+h,.145,.053,.003)]:
        spindle(mat,u,hh,r,t,6,x,y)
    spindle('Light',.25,h*.74,.016,.014,5,x*1.13,y*1.13)
for a in [0,pi*.5]:
    bpy.ops.mesh.primitive_torus_add(major_radius=.29,minor_radius=.013,major_segments=32,minor_segments=6,location=(0,0,.81),rotation=(1.15,0,a))
    bpy.context.object.data.materials.append(materials['Gold'])
spindle('Glass',.5,.3,.003,.188)
spindle('Light',.8,.36,.188,.001)
for j in range(3):
    a=j*2*pi/3
    spindle('Light',.655,.19,.007,.013,4,.206*cos(a),.206*sin(a))
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.join()
altar=bpy.context.object
altar.name='SummoningAltar'
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.export_scene.fbx(filepath=str(dest/'Altar.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS')
scene=bpy.context.scene
scene.world=bpy.data.worlds.new('Coast')
scene.world.color=(.15,.21,.32)
for pos,power in [((-2,-2,3),185),((2,1,2),105)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    light=bpy.context.object;light.data.energy=power;light.data.size=2
    light.rotation_euler=(-Vector(pos)).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(1.3,-3,2.4))
scene.camera=bpy.context.object
scene.camera.rotation_euler=(Vector((0,0,.55))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.type='ORTHO';scene.camera.data.ortho_scale=1.58
scene.render.engine='CYCLES';scene.cycles.samples=8;scene.cycles.use_denoising=True
scene.render.resolution_x=800;scene.render.resolution_y=800
scene.render.filepath='//SummoningAltar.png'
bpy.ops.wm.save_as_mainfile(filepath=str(out/'SummoningAltar.blend'))
bpy.ops.render.render(write_still=True)
