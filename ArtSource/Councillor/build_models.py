import bpy, math
from mathutils import Vector
from math import sin,cos,pi
from pathlib import Path
out=Path(__file__).resolve().parent
assets=out.parents[1]/'Assets/_HGW'
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
mats={}
for name,h in dict(ink='151329',hair='302439',shine='634555',blue='193777',sky='3863b6',steel='8daadd',gold='ffb533',light='ffdb78',edge='9d4d1e',leather='823924',tan='ca6830',red='c41745',skin='ffae7c',white='fff6e4',gem='00dffc',iris='007bc4').items():
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(h))+(1,)
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=m.diffuse_color
    if name in ['gold','light','steel']:p.inputs['Metallic'].default_value=.38
    if name=='gem':
        p.inputs['Emission Color'].default_value=m.diffuse_color
        p.inputs['Emission Strength'].default_value=.8
    mats[name]=m
def group(name):
    c=bpy.data.collections.new(name)
    sc.collection.children.link(c)
    return c
def finish(o,c,b=0):
    o.name=part+'_'+c
    o.data.materials.append(mats[c])
    if col not in o.users_collection:
        col.objects.link(o)
        sc.collection.objects.unlink(o)
    if b:
        mod=o.modifiers.new('Trim','BEVEL')
        mod.width=b
        mod.segments=3
        mod.harden_normals=True
        o.modifiers.new('Normals','WEIGHTED_NORMAL')
    return o
def box(c,x,y,z,w,d,h,b=0,a=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    o=bpy.context.object
    o.data.transform(__import__('mathutils').Matrix.Diagonal((w,d,h,1)))
    o.rotation_euler.y=a
    return finish(o,c,b)
def oval(c,x,y,z,w,d,h,a=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12,location=(x,y,z))
    o=bpy.context.object
    o.scale=(w,d,h)
    o.rotation_euler.y=a
    for f in o.data.polygons:f.use_smooth=True
    return finish(o,c)
def mesh(c,v,f,b=0):
    m=bpy.data.meshes.new(part)
    m.from_pydata(v,[],f)
    o=bpy.data.objects.new(part,m)
    col.objects.link(o)
    return finish(o,c,b)
def loft(c,rows,n=12,b=0):
    v=[(x+w*cos(2*pi*(i+.5)/n),y+d*sin(2*pi*(i+.5)/n),z) for x,y,z,w,d in rows for i in range(n)]
    f=[list(reversed(range(n))),list(range(len(v)-n,len(v)))]
    for j in range(0,len(v)-n,n):
        for i in range(n):
            k=(i+1)%n
            f.append((j+i,j+k,j+k+n,j+i+n))
    return mesh(c,v,f,b)
def line(c,A,B,r,t=None,n=10):
    a,b=Vector(A),Vector(B)
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if t is None else t,depth=(b-a).length,location=(a+b)/2)
    o=bpy.context.object
    o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
    return finish(o,c)
def stripe(c,pts,r):
    for a,b in zip(pts,pts[1:]):line(c,a,b,r)
    for p in pts[1:-1]:oval(c,*p,r,r,r)
def jewel(x,y,z,r):
    for c,s,k in [('edge',1,0),('light',.93,.05),('ink',.72,.1),('gem',.62,.15)]:
        v=[(x+s*r*dx,y-r*k,z+s*r*dz) for dx,dz in [(1,0),(0,1.25),(-1,0),(0,-1.25)]]+[(x,y-r*(k+(.46 if c=='gem' else .09)),z)]
        mesh(c,v,[(i,(i+1)%4,4) for i in range(4)]+[(3,2,1,0)])
    line('white',(x-r*.43,y-r*.31,z),(x,y-r*.31,z+r*.55),.037*r)
col=pack=group('Wayfarer')
part='Satchel'
box('ink',0,0,.75,1.38,.73,1.5,.21)
box('blue',0,-.06,.76,1.36,.73,1.44,.19)
box('leather',0,0,.14,1.39,.76,.27,.105)
box('gold',0,0,.215,1.4,.77,.048,.018)
for s in [-1,1]:box('edge',s*.217,.02,1.58,.113,.15,.31,.038)
box('tan',0,.02,1.69,.49,.16,.09,.035)
part='Bellows'
for s in [-1,1]:
    x=s*.71
    box('blue',x,0,.54,.38,.61,.67,.1)
    box('gold',x,0,.72,.41,.64,.12,.05)
    box('sky',x,0,.81,.41,.64,.18,.065)
    box('tan',x,-.319,.62,.11,.046,.34,.02)
    oval('light',x,-.35,.525,.042,.02,.042)
    stripe('leather',[(s*.4,.25,1.36),(s*.46,.55,1.18),(s*.52,.58,.43),(s*.38,.29,.24)],.082)
box('edge',0,-.423,.48,1.09,.28,.58,.085)
box('gold',0,-.45,.48,1.04,.25,.54,.08)
box('blue',0,-.472,.48,.995,.245,.49,.07)
box('sky',0,-.59,.58,.93,.06,.22,.028)
part='Mantle'
box('gold',0,-.105,1.145,1.455,.84,.665,.15)
box('sky',0,-.112,1.19,1.46,.86,.625,.15)
for s in [-1,1]:
    x=s*.445
    box('leather',x,-.12,1.125,.162,.9,.8,.07)
    box('tan',x,-.565,1.08,.13,.038,.66,.018)
    box('light',x,-.596,.91,.21,.059,.22,.027)
    box('leather',x,-.63,.91,.133,.02,.136,.008)
    box('gold',x,-.65,.938,.03,.024,.125,.01)
    for z in [1.12,1.24,1.36]:oval('edge',x,-.586,z,.019,.01,.019)
    stripe('light',[(s*.34,-.553,1.14),(0,-.563,.91),(s*.34,-.553,.98)],.021)
    for i in range(5):box('gold',s*(.08+.069*i),-.601,.33,.038,.014,.012)
jewel(0,-.59,1.016,.265)
col=hero=group('Councillor')
part='Coat'
loft('blue',[(0,.21,.32,.68,.37),(0,.1,.94,.44,.27),(0,0,1.46,.29,.2)],16)
for s in [-1,1]:
    x=s*.235
    loft('ink',[(x,-.04,.32,.11,.13),(x,0,.85,.148,.15),(s*.15,0,1.44,.175,.16)])
    box('ink',x,-.137,.124,.264,.51,.248,.092)
    box('gold',x,-.138,.041,.268,.513,.056,.024)
    loft('hair',[(x,-.06,.14,.126,.15),(x,-.04,.57,.158,.167)])
    line('gold',(x,-.04,.53),(x,-.04,.605),.172,.179)
    jewel(x,-.213,.53,.073)
    stripe('gold',[(s*.28,-.082,1.44),(s*.41,-.04,.93),(s*.62,.057,.32),(s*.45,-.06,.32)],.023)
loft('blue',[(0,0,1.37,.29,.21),(0,0,1.57,.315,.21),(0,0,1.94,.47,.259),(0,0,2.078,.33,.195)])
line('red',(0,0,1.37),(0,0,1.49),.32,.33,16).scale.y=.76
line('gold',(0,0,1.392),(0,0,1.427),.333,n=16).scale.y=.78
jewel(0,-.263,1.44,.145)
line('skin',(0,0,2),(0,0,2.3),.17)
for s in [-1,1]:
    stripe('gold',[(s*.29,-.19,2.09),(s*.158,-.249,1.83),(0,-.23,1.57)],.018)
    line('steel',(s*.272,-.16,2.08),(0,-.249,1.908),.081,.04)
    part='Gauntlet'
    a=(s*.46,0,1.94)
    b=(s*.631,-.02,1.58)
    d=(s*.7,-.203,1.27)
    line('ink',a,b,.167,.128)
    oval('ink',*b,.135,.135,.135)
    line('steel',b,d,.164,.108)
    line('gold',d,b,.126,.158).scale.z=.16
    oval('ink',*d,.13,.142,.157)
    for i in range(3):oval('hair',s*.73,-.322,1.21+i*.066,.079,.041,.043)
    oval('hair',s*.62,-.298,1.285,.053,.062,.085)
    part='Pauldron'
    loft('gold',[(s*.51,0,1.784,.245,.266),(s*.49,0,1.88,.249,.27),(s*.405,0,2.142,.148,.16)],10,.018)
    loft('sky',[(s*.5,-.01,1.84,.253,.277),(s*.49,-.01,1.9,.25,.27),(s*.405,-.01,2.117,.148,.166)],10,.014)
    jewel(s*.49,-.266,1.956,.083)
jewel(0,-.266,1.93,.092)
part='Portrait'
loft('skin',[(0,-.11,2.113,.15,.17),(0,-.041,2.215,.313,.296),(0,0,2.467,.399,.377),(0,0,2.7,.37,.34),(0,0,2.87,.241,.259)],20,.033)
for s in [-1,1]:
    oval('skin',s*.375,0,2.427,.083,.08,.117)
    oval('ink',s*.152,-.338,2.429,.112,.037,.092,-s*.19)
    oval('white',s*.152,-.346,2.424,.105,.038,.08,-s*.19)
    oval('iris',s*.129,-.38,2.43,.05,.018,.072)
    oval('ink',s*.128,-.391,2.442,.036,.015,.057)
    oval('white',s*.113,-.409,2.462,.014,.009,.018)
    line('ink',(s*.033,-.405,2.511),(s*.276,-.328,2.595),.03,.022)
    line('hair',(s*.366,-.155,2.646),(s*.336,-.177,2.39),.102,.006)
oval('skin',0,-.354,2.345,.04,.045,.046)
stripe('edge',[(-.09,-.333,2.262),(.024,-.345,2.254),(.095,-.335,2.276)],.009)
part='Quiff'
oval('hair',0,.096,2.621,.445,.404,.431)
for i in range(5):
    x=.15-.065*i
    z=2.73+.061*i
    loft('ink' if i%2 else 'hair',[(-.47-.029*i,-.236+.05*i,z-.23,.008,.012),(-.32-.023*i,-.29+.05*i,z-.07,.139,.104),(-.157,-.288+.035*i,z+.075,.259,.134),(x,-.25+.039*i,z+.081,.179,.139),(x+.06,-.132,z+.032+.112,.03,.057)],10,.013)
loft('hair',[(.37,-.26,2.47,.004,.006),(.349,-.249,2.756,.109,.117),(.24,-.18,2.934,.157,.151),(.178,-.09,3.071,.026,.076)])
line('hair',(.019,-.39,2.8),(-.228,-.409,2.538),.092,.002)
part='Relic'
line('edge',(.69,-.222,1.5),(.975,-.39,.426),.062)
line('gold',(.68,-.22,1.518),(.7,-.231,1.425),.088)
box('edge',1,-.393,.344,.887,.454,.488,.062)
box('gold',1,-.4,.344,.823,.479,.441,.052)
for x in [.62,1.38]:
    box('light',x,-.393,.344,.169,.555,.576,.046)
    box('edge',x,-.675,.344,.094,.012,.396)
box('blue',1,-.395,.344,.262,.51,.614,.044)
jewel(1,-.669,.344,.167)
for c,name,dest in [(hero,'Councillor','Art/Characters'),(pack,'Backpack','Resources/IslandPieces')]:
    folder=assets/dest
    folder.mkdir(parents=True,exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in c.objects:o.select_set(True)
    bpy.context.view_layer.objects.active=list(c.objects)[0]
    bpy.ops.export_scene.fbx(filepath=str(folder/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,bake_anim=False)
for o in pack.objects:o.location.x+=2.78
sc.world=bpy.data.worlds.new('Dawn')
sc.world.color=(.31,.395,.55)
def look(o):
    o.rotation_euler=(Vector((1.14,0,1.48))-o.location).to_track_quat('-Z','Y').to_euler()
for pos,power,size,color in [((-3,-4,6),630,4,(1,.86,.71)),((4,-2,4),310,3,(.68,.84,1)),((1,3,5),850,3,(.72,.84,1))]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    l=bpy.context.object
    l.data.energy=power
    l.data.size=size
    l.data.color=color
    look(l)
bpy.ops.object.camera_add(location=(4,-13,5))
sc.camera=bpy.context.object
look(sc.camera)
sc.camera.data.type='ORTHO'
sc.camera.data.ortho_scale=5.27
sc.render.engine='CYCLES'
sc.cycles.samples=6
sc.cycles.use_denoising=True
sc.render.resolution_x=1100
sc.render.resolution_y=800
sc.render.filepath='//Models.png'
sc.view_settings.view_transform='Khronos PBR Neutral'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Councillor.blend'))
bpy.ops.render.render(write_still=True)

