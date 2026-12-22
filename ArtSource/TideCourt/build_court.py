"""Tide Court • Blender 5.3, metres. Local +Y is the far side."""
from pathlib import Path
from math import sin,cos,pi
import bpy,random
from mathutils import Vector
out=Path(__file__).resolve().parent
dest=out.parents[1]/'Assets/_HGW/Resources/TideCourt'
dest.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
palette=dict(Porcelain='f6efda',Marble='dee8ed',Slate='546888',Ink='203453',Reef='324660',Bronze='a6692e',Gold='f5bf64',Ice='47f5ff',Sapphire='19769a',Pine='11636a',Leaf='3a9288',Banner='18608a',Silk='a23148',Sea='226183')
mats={}
for key,h in palette.items():
    m=bpy.data.materials.new('Court_'+key)
    m.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(h))+(1,)
    bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=m.diffuse_color
    if key in ('Gold','Bronze'):bs.inputs['Metallic'].default_value=.35
    if key=='Ice':
        bs.inputs['Emission Color'].default_value=m.diffuse_color
        bs.inputs['Emission Strength'].default_value=.7
    mats[key]=m
verts=[];faces=[];colors=[]
def face(c,*v):
    k=len(verts)
    verts.extend(v)
    faces.append(tuple(range(k,k+len(v))))
    colors.append(c)
def loft(c,rows):
    face(c,*reversed(rows[0]))
    face(c,*rows[-1])
    for a,b in zip(rows,rows[1:]):
        for i in range(len(a)):face(c,a[i-1],a[i],b[i],b[i-1])
def cyl(c,x,y,z,r,h,t=None,n=8):
    loft(c,[[(x+s*cos(2*pi*(i+.5)/n),y+s*sin(2*pi*(i+.5)/n),u) for i in range(n)] for u,s in [(z,r),(z+h,t if t!=None else r)]])
def box(c,x,y,z,w,d,h,b=0,a=0):
    rows=[]
    for l,k in ([(0,b),(b,0),(h-b,0),(h,b)] if b else [(0,0),(h,0)]):
        u=w/2-k;v=d/2-k;q=b*.6
        rows.append([(x+i*cos(a)-j*sin(a),y+i*sin(a)+j*cos(a),z+l) for i,j in ([(-u+q,-v),(u-q,-v),(u,-v+q),(u,v-q),(u-q,v),(-u+q,v),(-u,v-q),(-u,-v+q)] if b else [(-u,-v),(u,-v),(u,v),(-u,v)])])
    loft(c,rows)
def arc(c,x,y,z,r,w,start=0,end=2*pi,n=128):
    for i in range(n):
        a=start+(end-start)*i/n;b=a+(end-start)/n
        face(c,*[(x+cos(t)*s,y+sin(t)*s,z) for t,s in [(a,r),(a,r+w),(b,r+w),(b,r)]])
def finish(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    keys=list(dict.fromkeys(colors))
    for k in keys:mesh.materials.append(mats[k])
    for p,c in zip(mesh.polygons,colors):p.material_index=keys.index(c)
    # Weld common vertices, retaining crisp facets.
    import bmesh
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001)
    bm.to_mesh(mesh);bm.free();mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    verts.clear();faces.clear();colors.clear()
    return obj
def export(name,*objs):
    # Only the ward is shared with the current cliff board.
    folder=dest if name=='Ward' else out/'ModelExports'
    folder.mkdir(exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=str(folder/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,add_leaf_bones=False)
box('Marble',0,0,-.15,.983,.983,.15,.029)
tile=finish('Ashlar')
export('Ashlar',tile)
for x in range(8):
    for y in range(8):
        o=tile if x==y==0 else tile.copy()
        if o!=tile:scene.collection.objects.link(o)
        o.location=(x-3.5,y-3.5,0)
        if (x+y)%2:o.material_slots[0].link='OBJECT';o.material_slots[0].material=mats['Porcelain']
# Ward stone
for c,z,w,h in [('Ink',0,.78,.11),('Gold',.11,.69,.055),('Slate',.165,.6,.37),('Gold',.535,.66,.045),('Marble',.58,.72,.1)]:
    box(c,0,0,z,w,w,h,min(.018,h*.3))
cyl('Gold',0,0,.68,.27,.06,.21,6)
cyl('Sapphire',0,0,.74,.2,.12,.12,6)
cyl('Ice',0,0,.86,.12,.09,.005,6)
ward=finish('Ward')
export('Ward',ward)
ward.location=(-.5,-2.5,0)
ward.hide_render=True
ward.hide_set(True)
# Stepped stylobate, coordinate bands
for c,z,w,h in [('Reef',-1.56,9.89,.76),('Gold',-.8,9.85,.064),('Slate',-.736,9.69,.35),('Marble',-.386,9.81,.16),('Ink',-.226,9.59,.213)]:
    box(c,0,0,z,w,w,h,min(h*.3,.075))
for i in range(4):
    a=i*pi/2
    for r,w,c,h in [(4.055,.095,'Gold',.057),(4.256,.315,'Ink',.047),(4.442,.05,'Gold',.064),(4.588,.24,'Marble',.105),(4.735,.055,'Bronze',.12)]:
        box(c,r*cos(a),r*sin(a),-.022,w,8.99,h,.009,a)
    for j in range(-4,5):
        x=4.575*cos(a)-j*sin(a);y=4.575*sin(a)+j*cos(a)
        box('Gold',x,y,.084,.117,.117,.022,0,pi/4)
        box('Sapphire',x,y,.106,.074,.074,.012,0,pi/4)
    for j in range(-3,5):
        x=4.78*cos(a)-(j-.5)*sin(a);y=4.78*sin(a)+(j-.5)*cos(a)
        box('Slate',x,y,-.76,.35,.93,.5,.04,a)
        box('Gold',x,y,-.59,.39,.115,.19,.015,a)
base=finish('Terrace')
# Brass celestial dial inset into the court
for r,w in [(.48,.025),(.585,.016),(2.73,.02),(2.85,.037),(2.96,.014),(3.89,.018)]:
    arc('Bronze',0,0,.003,r,w,n=240)
for i in range(96):
    a=i*pi/48
    r=2.81
    box('Bronze',r*cos(a),r*sin(a),.002,.13 if i%4==0 else .064,.021,.003,0,a)
for i in range(8):
    a=(i+.5)*pi/4
    def pt(r,w):return (r*cos(a)-w*sin(a),r*sin(a)+w*cos(a),.006)
    face('Bronze',pt(.22,0),pt(.59,-.17),pt(1.91,0))
    face('Gold',pt(.22,0),pt(1.91,0),pt(.59,.17))
    face('Bronze',pt(2.96,0),pt(3.22,-.093),pt(3.68,0),pt(3.22,.093))
    face('Gold',pt(3.04,0),pt(3.22,-.058),pt(3.58,0))
dial=finish('Astrolabe')
def lamp(x,y,k):
    for c,z,r,h,t in [('Ink',-.53,.53,.69,.53),('Gold',.16,.54,.07,.54),('Marble',.23,.48,.16,.41),('Slate',.39,.36,.52,.27),('Gold',.91,.33,.09,.36),('Ink',1,.4,.11,.38),('Gold',1.11,.35,.12,.24),('Sapphire',1.23,.03,.24,.22),('Ice',1.47,.22,.43,.003)]:
        cyl(c,x,y,z*k,r,h*k,t,6)
    for j in range(6):
        a=j*pi/3
        cyl('Gold',x+.277*cos(a),y+.277*sin(a),1.12*k,.05,.45*k,.004,5)
for s in [-1,1]:
    for t in [-1,1]:lamp(s*4.54,t*4.54,1 if t==1 else .55)
    for t in [-1,1]:lamp(s*5.04,t*1.97,.71)
    for j in range(6):box('Marble',s*(5.04+j*.34),0,-.22-j*.146,.38,2.49,.23,.036)
    for j in [-1,1]:
        for k in range(4):
            cyl('Slate',s*(5.15+.6*k),1.38*j,-1.55,.31,1.62-.22*k,n=6)
            cyl('Gold',s*(5.15+.6*k),1.38*j,.07-.22*k,.31,.053,n=6)
lanterns=finish('Beacons')
# Cloister voussoirs
for x in range(-8,9,2):
    y=5.63
    for c,z,r,h,t in [('Slate',-1.5,.62,1.34,.62),('Marble',-.16,.52,.22,.43),('Gold',.06,.42,.095,.42),('Marble',.155,.346,1.33,.294),('Gold',1.485,.34,.104,.39),('Marble',1.589,.48,.18,.43),('Ink',1.769,.378,.62,.02)]:
        cyl(c,x,y,z,r,h,t)
    if x>=8:continue
    for i in range(11):
        a=i*pi/11;b=(i+1)*pi/11-.018
        for c,r,R,w in [('Marble',.82,1.125,.19),('Gold',.76,.817,.2)]:
            loft(c,[[(x+1+v*cos(t),y+u,1.59+v*sin(t)) for u,t in [(-w,a),(w,a),(w,b),(-w,b)]] for v in (r,R)])
for s in [-1,1]:
    for y in [-3.4,3.4]:
        x=s*5.61
        cyl('Slate',x,y,-1.6,.58,1.78,.52,6)
        cyl('Gold',x,y,.18,.56,.076,n=6)
        cyl('Marble',x,y,.256,.53,.13,n=6)
        cyl('Gold',x,y,.38,.048,2.15)
        cyl('Gold',x,y,2.53,.107,.27,.001)
        for j in range(7):
            def flag(u,v):return (x+s*u,y+.1*sin(6*u),2.37-.86*v-.17*u+.062*sin(6*u))
            a=j/7;b=(j+1)/7
            pts=[flag(a,0),flag(a,1),flag(b,1),flag(b,0)]
            face('Banner' if s<0 else 'Silk',*(pts if s>0 else reversed(pts)))
            for v in [0,.92]:
                pts=[flag(a,v),flag(a,v+.08),flag(b,v+.08),flag(b,v)]
                face('Gold',*[(p[0],p[1]-.011,p[2]) for p in (pts if s>0 else reversed(pts))])
cloister=finish('Cloister')
rng=random.Random(17)
for i in range(-15,16):
    for j in range(-9,10):
        x=i*1.15+(j%2)*.575;y=j*.996
        if abs(x)<7 and -6.4<y<7:continue
        if rng.random()<.42:continue
        z=rng.uniform(-1.31,-.47)+max(0,abs(x)-7)*.22
        cyl(rng.choice(['Reef','Slate','Reef','Marble']),x,y,-2.1,.649,z+2.1,n=6)
        if rng.random()<.39:
            for k in range(3):
                u=x+.28*cos(k*2.1);v=y+.28*sin(k*2.1)
                h=rng.uniform(.49,1.52)
                for l in range(3):cyl(['Pine','Pine','Leaf'][l],u,v,z+l*.19*h,.24-l*.038,.62*h,.001,7)
shore=finish('Outcrops')
export('Court',base,dial,lanterns,cloister,shore)
bpy.ops.mesh.primitive_plane_add(size=80,location=(0,0,-1.42))
sea=bpy.context.object
sea.name='Sea'
sea.data.materials.append(mats['Sea'])
export('Sea',sea)
scene.world=bpy.data.worlds.new('Azure')
scene.world.color=(.37,.45,.61)
for loc,p,size in [((-5,-6,10),1440,5),((7,4,8),1150,6)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    l=bpy.context.object;l.data.energy=p;l.data.size=size
    l.rotation_euler=(-Vector(loc)).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(4,-15,21))
scene.camera=bpy.context.object
scene.camera.rotation_euler=(-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera.data.type='ORTHO'
scene.camera.data.ortho_scale=16.9
scene.render.engine='CYCLES'
scene.cycles.samples=5
scene.cycles.use_denoising=True
scene.render.resolution_x=1280;scene.render.resolution_y=900
scene.render.filepath='//Court.png'
bpy.ops.wm.save_as_mainfile(filepath=str(out/'TideCourt.blend'))
bpy.ops.render.render(write_still=True)
