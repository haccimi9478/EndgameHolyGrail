from pathlib import Path
import bpy, math
from math import sin,cos,pi
from mathutils import Vector
out=Path(__file__).resolve().parent
dest=out.parents[1]/'Assets/_HGW/Resources/IslandPieces'
dest.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mats={}
for name,rgb in dict(Ink='141729',Iron='3a4662',Fog='899cb4',Snow='f4efe0',Gold='f8ba49',Scarlet='c52338',Ruby='76223e',Blue='1355a0',Ice='56f5fc',Fire='ff6b29',Violet='6e318f',Sea='138984').items():
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(rgb))+(1,)
    mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=mat.diffuse_color
    mats[name]=mat
def tube(c,a,b,r,s=None,n=8,flat=1):
    p,q=Vector(a),Vector(b)
    d=(q-p).normalized()
    u=Vector((0,1,0)).cross(d)
    if u.length<.01:u=Vector((1,0,0))
    u.normalize()
    v=d.cross(u)*flat
    start=len(verts)
    for origin,radius in [(p,r),(q,r if s is None else s)]:
        for j in range(n):
            t=2*pi*(j+.5)/n
            verts.append(origin+(u*cos(t)+v*sin(t))*radius)
    def face(ids):
        faces.append([start+i for i in ids])
        colors.append(c)
    face(reversed(range(n)))
    face(range(n,n*2))
    for j in range(n):
        k=(j+1)%n
        face((j,k,k+n,j+n))
def band(c,z,h,r,s=None,x=0,y=0,flat=.82,n=10):
    tube(c,(x,y,z),(x,y,z+h),r,s,n,flat)
def gem(c,x,y,z,r,h):
    band(c,z-h,h,.001,r,x,y,1,5)
    band(c,z,h,r,.001,x,y,1,5)
def character(name):
    hero=name=='Pilgrim'
    king=name=='Crown'
    rebel=name=='Thorn'
    mage=name=='Oracle'
    cloth,armor,trim,glow={'Vanguard':('Blue','Snow','Gold','Ice'),'Pilgrim':('Blue','Snow','Gold','Ice'),'Warden':('Scarlet','Iron','Fog','Fire'),'Oracle':('Violet','Ink','Scarlet','Ice'),'Thorn':('Ruby','Snow','Scarlet','Fire'),'Crown':('Ruby','Iron','Gold','Fire')}[name]
    for k in [-1,1]:
        x=k*.095
        band('Ink',0,.09,.083,.07,x,-.035,1.42)
        tube(armor,(x,0,.07),(x*.72,0,.32),.071,.086)
        band(trim,.132,.023,.078,.076,x)
    band(cloth,.106,.49,.265,.143,0,.101,.57)
    band(trim,.096,.033,.27,.263,0,.101,.58)
    band(armor,.19,.25,.18,.117)
    band(trim,.193,.027,.186,.178)
    band(armor,.38,.23,.116,.194)
    band('Ink',.37,.043,.146,.14)
    band(trim,.396,.017,.147)
    for k in [-1,1]:
        tube('Ink',(k*.167,0,.526),(k*.272,-.061,.366),.074,.063)
        tube(armor,(k*.272,-.061,.366),(k*.251,-.153,.42),.074,.058)
        band('Ink',.361,.094,.061,.048,k*.25,-.152)
        band(trim,.481,.042,.115,.122,k*.19)
        band(armor,.523,.098,.126,.064,k*.19)
        tube(trim,(k*.129,-.103,.58),(0,-.144,.448),.019,.012,5)
        if rebel or name=='Warden':
            tube(trim,(k*.22,0,.56),(k*.352,.045,.74),.068,.002,5)
    gem(glow,0,-.163,.506,.043,.061)
    band(cloth,.578,.089,.204,.18)
    band(trim,.642,.022,.19,.19)
    band('Ink',.636,.213,.139,.169)
    band(armor,.648,.096,.134,.176)
    band(glow,.755,.026,.168,.168,0,-.01)
    band(cloth if hero or mage else armor,.785,.087,.204,.162)
    band(cloth if hero or mage else armor,.872,.091,.162,.069,0,.014)
    if hero or mage:
        tube(cloth,(0,.02,.915),(0,.208,1.015),.111,.008)
        band(trim,.782,.023,.207,.202)
        for k in [-1,1]:tube(cloth,(k*.151,-.065,.826),(k*.166,-.109,.64),.055,.038)
    else:
        tube(trim,(0,-.17,.699),(0,-.161,.868),.026,.037,4)
        band(trim,.846,.041,.192,.19)
        for k in [-1,1]:
            tube(trim,(k*.12,0,.84),(k*.249,.04,.97),.061,.037,6)
            tube(trim,(k*.249,.04,.97),(k*.253,.08,1.10 if rebel else 1.035),.039,.001,6)
    if king:
        for i in range(7):
            a=i*2*pi/7
            tube('Gold',(.15*sin(a),-.15*cos(a),.857),(.215*sin(a),-.215*cos(a),1.1-.05*(i%2)),.061,.003,5)
        gem('Scarlet',0,-.18,.872,.036,.06)
    if mage:
        for k in [-1,1]:
            gem('Ice',k*.32,-.145,.652,.069,.13)
            gem('Gold',k*.32,-.145,.84,.032,.047)
    if hero:
        tube('Gold',(-.24,-.16,.405),(-.31,-.19,.57),.021,.021)
        gem('Ice',-.31,-.19,.61,.061,.095)
def book():
    band('Gold',0,.046,.258,.239,flat=1)
    band('Sea',.046,.065,.239,.18,flat=1)
    for z,h,r,c in [(.115,.045,.297,'Sea'),(.16,.119,.279,'Snow'),(.279,.038,.297,'Sea'),(.317,.008,.219,'Gold')]:
        band(c,z,h,r,x=0,y=0,flat=.78,n=4)
    tube('Gold',(-.18,-.16,.219),(-.18,.16,.219),.083,.083)
    gem('Ice',0,0,.369,.083,.094)
for i,name in enumerate(['Pilgrim','Warden','Oracle','Thorn','Crown','Vanguard','Codex']):
    verts=[];faces=[];colors=[]
    if name=='Codex':book()
    else:character(name)
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    used=sorted(set(colors))
    for c in used:mesh.materials.append(mats[c])
    for face,c in zip(mesh.polygons,colors):face.material_index=used.index(c)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,use_triangles=True)
    obj.location.x=i*1.26
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'IslandPieces.blend'))
