"""Blender --background --factory-startup --python-exit-code 1 --python build.py -- [draft|final|sheets]"""
import bpy, bmesh, math, sys, json, random, csv
from math import sin, cos, pi, radians, sqrt, atan2, hypot
from mathutils import Vector, Matrix
from pathlib import Path

out = Path(__file__).resolve().parent
for sub in ['Unity','Views','Preview']:
    (out/sub).mkdir(exist_ok=True)
mode = sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
S=bpy.context.scene
S.name="HGW • Archipelago"
S.unit_settings.system='METRIC'
S.world=bpy.data.worlds.new('Skylight')

S.render.engine='CYCLES'
S.cycles.max_bounces=5
S.cycles.use_denoising=True
try:
    prefs=bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type='OPTIX'
    prefs.refresh_devices()
    for d in prefs.devices: d.use=(d.type=='OPTIX')
    if any(d.use for d in prefs.devices): S.cycles.device='GPU'
except Exception as e: print(e)
S.render.resolution_percentage=100
S.render.image_settings.file_format='PNG'
S.render.image_settings.color_mode='RGB'
S.view_settings.view_transform='AgX'
S.view_settings.look='AgX - Medium High Contrast'
S.view_settings.exposure=.45
random.seed(174)
tau=2*pi
def rgb(h):
    return tuple(((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4))+(1,)
def mat(n,h,r=.55,m=0):
    a=bpy.data.materials.new(n)

    a.diffuse_color=rgb(h)
    b=a.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=rgb(h)
    b.inputs['Roughness'].default_value=r
    b.inputs['Metallic'].default_value=m
    return a
ivory=mat('Alabaster','eeeef3')
snow=mat('Limestone','fffbf1')
pearl=mat('Porcelain','e3e6ee')
silver=mat('Moonstone','adbcd1')
basalt=mat('Basalt','354966')
shale=mat('Shale','465b79')
slate=mat('MidnightSlate','1f3250',.33,.18)
glass=mat('Lapis','102239',.22,.28)
gold=mat('Orichalcum','edb75f',.27,.66)
edge=mat('SteelBlue','72899f',.36,.36)
grass=mat('Moss','8e9d55')
wood=mat('Cedar','67422b')
pine=[mat(n,c) for n,c in zip(['Fir','Pine','Juniper','NewNeedles'],['243e32','395637','587439','819443'])]
sea=mat('Sea','154263',.29,.23)
nt=sea.node_tree
def node(k,x,y):
    a=nt.nodes.new('ShaderNode'+k);a.location=(x,y);return a
tc=node('TexCoord',-1150,0)
mapping=node('VectorMath',-950,0)
mapping.operation='MULTIPLY'
mapping.inputs[1].default_value=(.82,1.6,1)
nt.links.new(tc.outputs['Object'],mapping.inputs[0])
def noise(scale,detail,x,y):
    n=node('TexNoise',x,y)
    nt.links.new(mapping.outputs[0],n.inputs[0])
    n.inputs['Scale'].default_value=scale
    n.inputs['Detail'].default_value=detail
    n.inputs['Roughness'].default_value=.52
    n.inputs['Distortion'].default_value=.4
    return n
waves=noise(4.6,4,-680,-180)
deep=noise(.24,3,-680,210)
ramp=node('ValToRGB',-440,270)
ramp.color_ramp.elements[0].color=rgb('102542')
ramp.color_ramp.elements[1].color=rgb('224964')
nt.links.new(deep.outputs[0],ramp.inputs[0])
bs=nt.nodes.get('Principled BSDF')
nt.links.new(ramp.outputs[0],bs.inputs['Base Color'])
bump=node('Bump',-330,-160)
bump.inputs['Strength'].default_value=.4
bump.inputs['Distance'].default_value=.051
nt.links.new(waves.outputs[0],bump.inputs['Height'])
nt.links.new(bump.outputs[0],bs.inputs['Normal'])
bg=S.world.node_tree.nodes.get('Background')
bg.inputs[0].default_value=rgb('d2e1ff')
bg.inputs[1].default_value=.42

groups={}
def coll(name):
    c=bpy.data.collections.new(name);S.collection.children.link(c);return c
studio=coll('00  |  Studio')
def obj(name,data,group,loc=(0,0,0),rot=0,parent=None):
    o=bpy.data.objects.new(name,data)
    if group==studio: studio.objects.link(o)
    else:
        if group not in groups:
            c=coll(group)
            root=bpy.data.objects.new(group,None)
            root.empty_display_size=.18
            c.objects.link(root)
            groups[group]=(c,root)
        c,g=groups[group]
        c.objects.link(o)
        o.parent=parent or g
    o.location=loc
    o.rotation_euler.z=rot
    if data is None: o.empty_display_size=.13
    return o

# Build joined solids in local asset space, with shared mesh instances where possible.
class Form:
    def __init__(self):
        self.v=[];self.f=[];self.m=[];self.colors=[]
        self.frame=Matrix.Identity(4)
    def set(self,x=0,y=0,z=0,a=0):
        self.frame=Matrix.Translation((x,y,z)) @ Matrix.Rotation(a,4,'Z')
    def face(self,idx,m):
        self.f.append(idx)
        if m not in self.colors:self.colors.append(m)
        self.m.append(self.colors.index(m))
    def loft(self,rings,m,cap=None):
        i=len(self.v);n=len(rings[0])
        for ring in rings:self.v.extend(self.frame @ Vector(v) for v in ring)
        self.face(tuple(range(i+n-1,i-1,-1)),m)
        for k in range(len(rings)-1):
            for j in range(n):
                a=i+j;b=i+(j+1)%n
                self.face((a,b,b+n,a+n),m)
            i+=n
        self.face(tuple(range(i,i+n)),cap or m)
    def round(self,m,x,y,z,r,h,n=12,top=None,a=0):
        self.profile(m,x,y,[(z,r),(z+h,r if top is None else top)],n,a)
    def profile(self,m,x,y,zr,n=12,a=0,cap=None):
        self.loft([[(x+r*cos(a+tau*i/n),y+r*sin(a+tau*i/n),z) for i in range(n)] for z,r in zr],m,cap)
    def box(self,m,x,y,z,w,d,h,wt=None,dt=None):
        self.loft([[(x+i*W/2,y+j*D/2,Z) for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))] for Z,W,D in ((z,w,d),(z+h,wt or w,dt or d))],m)
    def relief(self,m,x,y,z,poly,depth):
        if sum(a*d-c*b for (a,b),(c,d) in zip(poly,poly[1:]+poly[:1]))<0:poly=poly[::-1]
        self.loft([[(x+u,Y,z+v) for u,v in poly] for Y in (y+depth/2,y-depth/2)],m)
    def arch(self,m,x,y,z,w,h,d):
        self.relief(m,x,y,z,[(-w/2,0),(w/2,0),(w/2,h-.8*w),(.44*w,h-.55*w),(.29*w,h-.29*w),(0,h),(-.29*w,h-.29*w),(-.44*w,h-.55*w),(-w/2,h-.8*w)],d)
    def disk(self,m,x,y,z,r,d,n=24):
        self.relief(m,x,y,z,[(r*cos(i*tau/n),r*sin(i*tau/n)) for i in range(n)],d)
    def mesh(self,name,bev=0):
        me=bpy.data.meshes.new(name)
        me.from_pydata(self.v,[],self.f);me.update()
        for m in self.colors:me.materials.append(m)
        me.polygons.foreach_set("material_index",self.m)
        if bev:
            bm=bmesh.new();bm.from_mesh(me)
            bmesh.ops.bevel(bm,geom=list(bm.edges),offset=bev,segments=2,affect='EDGES',clamp_overlap=True)
            bm.to_mesh(me);bm.free()
        me.update()
        uv=me.uv_layers.new(name="UVMap")
        for p in me.polygons:
            axis=max(range(3),key=lambda a:abs(p.normal[a]))
            for l in p.loop_indices:
                v=me.vertices[me.loops[l].vertex_index].co
                uv.data[l].uv=(v[(axis+1)%3]+.5,v[(axis+2)%3]+.5)
        return me

# Axial rows, measured against the supplied image. Horizontal pitch 1 m.
pitch=sqrt(3)/2
def xy(q,r):return q+(r%2)*.5-1.5,r*pitch
water=-1.23
floor=-1.6
def sea_plane():
    me=bpy.data.meshes.new('Water_Surface')
    me.from_pydata([(-25,-24,0),(25,-24,0),(25,24,0),(-25,24,0)],[],[(0,1,2,3)])
    me.materials.append(sea)
    uv=me.uv_layers.new(name='UVMap')
    for i,v in enumerate([(0,0),(1,0),(1,1),(0,1)]):uv.data[i].uv=v
    return obj('Water_Surface',me,'09_Sea',(-1.5,0,water))
ocean=sea_plane()
# Region labels, ranges from left to right, Z plateau height.
cells={}
def strip(zone,r,lo,hi,z,kind=0):
    for q in range(lo,hi+1):
        assert (q,r) not in cells,(q,r)
        cells[q,r]=[zone,z,kind]
def region(zone,top,rows):
    for i,(lo,hi,h) in enumerate(rows):strip(zone,top-i,lo,hi,h)
region('01_Spire',9,[(-3,-2,.47),(-3,0,.32),(-4,1,.12),(-5,2,.12),(-5,3,.12),(-5,4,.12),(-4,4,.12),(-3,4,.12),(-2,3,.12),(0,2,-.12),(0,1,-.12)])
region('02_Abbey',11,[(-14,-10,.1),(-14,-8,.1),(-14,-7,.1),(-13,-7,.1),(-12,-7,.1),(-11,-7,.1),(-11,-8,.1)])
region('03_West',4,[(-11,-9,-.12),(-11,-8,-.12),(-11,-8,-.12),(-12,-8,-.12),(-11,-9,-.4),(-10,-9,-.4)])
region('04_South',0,[(-5,-3,-.05),(-6,-3,-.05),(-7,-2,-.05),(-7,-2,-.05),(-7,-2,-.05),(-7,-2,-.05),(-6,-4,-.31)])
region('05_Quay',-4,[(-12,-10,-.32),(-12,-9,-.32),(-11,-8,-.32),(-12,-9,-.32),(-11,-10,-.32)])
region('06_Inlet',-5,[(-1,0,-.43),(-3,1,-.43),(-3,1,-.43),(-2,0,-.43)])
region('07_East',2,[(7,8,-.13),(5,8,-.13),(4,8,-.13),(4,7,-.13),(4,8,-.13),(4,7,-.13),(5,6,-.13)])
region('08_Cape',-5,[(6,7,-.4),(6,10,-.4),(5,10,-.4),(6,10,-.4),(7,8,-.4)])
region('10_Far_East',11,[(6,9,.05),(6,11,.05),(6,12,.05),(6,12,.05),(7,11,.05),(8,11,.05),(8,10,-.25),(10,11,-.25)])
region('11_Far_North',15,[(-7,-1,.2),(-8,1,.2),(-7,4,.2),(-7,5,.2),(-6,4,.2),(-6,-6,-.2)])
region('12_Far_West',-10,[(-14,-10,-.54),(-14,-10,-.54),(-14,-9,-.54),(-14,-11,-.54)])
strip('05_Quay',-10,-8,-7,-.65)
strip('06_Inlet',-10,2,3,-.62)
strip('10_Far_East',2,12,13,-.52)
for (q,r),v in cells.items():
    zone=v[0]
    if zone=='01_Spire':
        if abs(q+r%2*.5-1.5)<=1.05 and 2<=r<=4:v[1]=.44
        elif q<=-3 and r>=4:v[1]=.39
        elif q>=1 and r>=6:v[1]=.4
    if zone=='02_Abbey' and (q<=-12 or r>=10):v[1]=random.choice([.1,.1,.35])
    if zone=='11_Far_North':
        v[1]=random.choice([-.45,-.08,.16,.39,.6]);v[2]=random.choice([0,1,1])
    if zone=='03_West' and (r==3 and q>-10 or (q,r)==(-8,2)):v[1]=.18
    if zone=='01_Spire' and r==2 and q==-3:v[1]=-.05
    if zone=='01_Spire' and r<3 and q==4:v[1]=-.16
    if zone=='01_Spire' and r==4 and q==0:v[1]=.44
    if zone=='01_Spire' and r==2 and q==0:v[1]=.44
    if zone=='04_South' and q<=-5 and -3<=r<=-1:v[1]=.17
    if zone=='08_Cape' and r==-9:v[1]=-.66
    if zone=='10_Far_East' and r==10:v[1]=.41
    if zone=='07_East' and q>=7 and r<0:v[1]=.09
    if zone=='04_South' and (r==-5 or q==-7):v[1]=-.23
    if zone=='10_Far_East' and q>=10 and r>6:v[1]=.28
    if zone=='08_Cape' and q==6:v[1]=-.2
    if zone=='12_Far_West' and q>=-10:v[2]=1
# Bridgeheads sit inside their cells. Walkway elevations interpolate between banks.
pairs=[((-10,5),(-10,3)),((-8,1),(-6,-1)),((-4,0),(-3,2)),((4,4),(6,8)),((1,-1),(4,-2)),((1,-6),(4,-3)),((-10,-8),(-8,-10)),((-9,-5),(-7,-5))]
# Clear a navigable channel at the west edge of the abbey.
for q in [-11,-10,-9]:del cells[q,4]

def dist_line(x,y,a,b):
    dx,dy=b[0]-a[0],b[1]-a[1]
    t=min(1,max(0,((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy)))
    return hypot(x-a[0]-t*dx,y-a[1]-t*dy)
for r in range(-13,15):
    for q in range(-14,14):
        if (q,r) in cells:continue
        x,y=xy(q,r)
        nb=[cells[p] for p in [(q-1,r),(q+1,r),(q+r%2-1,r+1),(q+r%2,r+1),(q+r%2-1,r-1),(q+r%2,r-1)] if p in cells and cells[p][2]!=2]
        if not nb or random.random()>.42:continue
        if min(dist_line(x,y,xy(*a),xy(*b)) for a,b in pairs)<.76:continue
        cells[q,r]=[nb[0][0],random.choice([-.92,-.79,-.66,-.5,-.29]),2]
def pos(p):return (*xy(*p),cells[p][1])
tiles={}
def prism(z,stone):
    key=(z,stone)
    if key not in tiles:
        f=Form()
        f.round(stone,0,0,0,.5665,z-floor,6,a=pi/6)
        tiles[key]=f.mesh('Hex_'+stone.name+'_'+str(round((z-floor)*100)),.0175)
    return tiles[key]
for (q,r),(zone,z,k) in cells.items():
    col=random.choice([basalt,basalt,shale] if k else [ivory,ivory,ivory,snow,pearl])
    ob=obj(f'Hex_{q:+03}_{r:+03}',prism(z,col),zone,(*xy(q,r),floor))
    ob['row']=r;ob['column']=q;ob['top_m']=z

# Monument on the summit. All details are modelled on every facade.
def clock(f,y,z,r):
    for i,(color,s) in enumerate([(silver,1.14),(gold,1.02),(slate,.91)]):
        f.disk(color,0,y-i*.006,z,s*r,.014,32)
    for i in range(12):
        a=i*pi/6
        f.disk(gold,.73*r*sin(a),y-.021,z+.73*r*cos(a),r*(.067 if i%3==0 else .093),.008,6)
    for a,l in [(-pi/3,.51),(pi/6,.72)]:
        u,v=r*sin(a),r*cos(a)
        f.relief(gold,0,y-.024,z,[(-.068*v,.068*u),(0,-.08*r),(.068*v,-.068*u),(l*u,l*v)],.008)
    f.disk(gold,0,y-.032,z,.09*r,.009,12)
def window(f,x,y,z,w,h,lit=False):
    f.arch(silver,x,y,z,w,h,.026)
    f.arch(glass,x,y-.012,z+.02,w*.78,h-.047,.02)
    f.box(snow,x,y-.019,z-.01,w+.033,.058,.029)
    if lit:
        f.box(gold,x,y-.025,z+.021,.009,.008,h*.8)
        f.box(gold,x,y-.025,z+h*.56,w*.73,.009,.009)
def tower():
    f=Form()
    for z,r,h,m in [(0,.807,.068,silver),(.068,.77,.092,ivory),(.16,.715,.05,snow),(.21,.62,.13,slate),(.34,.637,.021,gold),(.361,.63,.056,snow),(.417,.538,.065,silver)]:
        f.round(m,0,0,z,r,h,12,a=pi/12)
    f.profile(slate,0,0,[(.46,.4),(.67,.41),(1.84,.356),(2.32,.333),(3.17,.333),(3.35,.26)],8,pi/8)
    for i in range(8):
        a=tau*i/8
        f.set(a=a)
        f.arch(glass,0,-.363,.53,.185,1.42,.098)
        f.arch(edge,0,-.414,.55,.023,1.19,.012)
        f.arch(glass,0,-.311,2.28,.166,.77,.019)
        f.box(edge,0,-.321,2.32,.011,.009,.49)
        f.relief(ivory,0,-.312,3.14,[(-.14,0),(0,.135),(.14,0),(.14,.084),(0,.218),(-.14,.084)],.055)
        f.set(a=a+pi/8)
        gh=2.0 if i%2 else 1.7
        f.box(ivory,0,-.408,.45,.131,.258,gh-.45,.096,.13)
        f.box(snow,0,-.353,gh-.02,.097,.228,2.38-gh,.075,.128)
        f.box(ivory,0,-.34,2.35,.078,.162,.83,.069,.121)
        f.box(snow,0,-.34,3.18,.069,.121,.22,.007,.013)
        f.box(gold,0,-.346,3.39,.009,.013,.105)
        if not i%2:
            f.box(snow,0,-.484,.48,.11,.14,1.37,.08,.09)
            f.box(snow,0,-.484,1.85,.08,.09,.31,.007,.012)
            f.box(gold,0,-.487,2.16,.008,.009,.117)
    f.set()
    f.round(gold,0,0,2.079,.349,.028,8,a=pi/8)
    f.round(ivory,0,0,3.27,.266,.44,8,a=pi/8)
    for i in range(4):
        f.set(a=i*pi/2);clock(f,-.246,3.531,.141)
    f.set()
    f.profile(slate,0,0,[(3.69,.297),(3.82,.254),(4.15,.119),(4.59,.026)],8,pi/8)
    for i in range(8):
        f.set(a=i*pi/4+pi/8)
        f.loft([[(-w,-r-.012,z),(w,-r-.012,z),(w,-r+.014,z),(-w,-r+.014,z)] for z,r,w in [(3.69,.297,.014),(3.82,.254,.013),(4.15,.119,.011),(4.59,.026,.006)]],snow)
    f.set()
    f.round(gold,0,0,4.56,.038,.22,8,.006)
    f.round(gold,0,0,4.707,.027,.038,8,.014)
    return f.mesh('ClockSpire')
def church():
    f=Form()
    f.box(silver,0,-.046,0,.95,2.06,.089)
    f.box(snow,0,0,.089,.912,1.92,.04)
    f.box(ivory,0,0,.129,.82,1.88,.571)
    f.box(snow,0,0,.672,.891,1.955,.061)
    f.box(slate,0,0,.72,.971,2.01,.484,.026,2.01)
    f.box(edge,0,0,1.197,.041,2.03,.029)
    for s in [-1,1]:
        f.relief(ivory,0,s*.951,.71,[(-.407,0),(.407,0),(0,.467)],.05)
        f.set(a=s*pi/2)
        for i in range(5):
            x=-.722+.361*i
            window(f,x,-.411,.217,.174,.4,True)
        for i in range(6):
            x=-.902+.361*i
            f.box(snow,x,-.421,.12,.059,.091,.526,.055,.071)
            f.box(snow,x,-.428,.14,.08,.111,.093)
            f.box(snow,x,-.427,.632,.064,.09,.045,.055,.047)
        f.set()
        for i in range(6):
            y=-.986+.3944*i
            x=s*.483
            f.relief(edge,0,y,.72,[(x,0),(x+s*.013,.012),(s*.013, .493),(s*.013,.481)],.014)
    f.set(a=pi)
    f.disk(silver,0,-.976,.819,.134,.03)
    f.disk(glass,0,-.998,.819,.108,.018)
    for x in [-.25,0,.25]:window(f,x,-.94,.214,.158,.395,True)
    f.set(0,-.869)
    f.box(silver,0,0,0,.521,.498,.114)
    f.box(snow,0,0,.114,.432,.427,1.267)
    for z,w,h,m in [(.77,.465,.042,ivory),(.85,.449,.025,silver),(1.31,.478,.049,silver),(1.36,.502,.038,snow)]:
        f.box(m,0,0,z,w,w,h)
    f.arch(silver,0,-.219,.08,.288,.537,.044)
    f.arch(glass,0,-.241,.087,.221,.46,.033)
    f.box(gold,0,-.26,.089,.008,.008,.394)
    f.disk(gold,0,-.223,.665,.069,.025)
    f.disk(slate,0,-.241,.665,.048,.016)
    for x in [-.184,.184]:
        for y in [-.181,.181]:f.box(ivory,x,y,.115,.09,.09,1.22)
    for i in range(4):
        f.set(0,-.869,a=i*pi/2)
        for x in [-.081,.081]:window(f,x,-.214,.945,.111,.296)
    f.set(0,-.869)
    f.box(slate,0,0,1.394,.508,.508,.106,.395,.395)
    f.round(slate,0,0,1.48,.26,.882,8,.009,pi/8)
    for x in [-.211,.211]:
        for y in [-.211,.211]:
            f.box(snow,x,y,1.396,.052,.052,.172,.008,.008)
            f.round(gold,x,y,1.565,.009,.062,6)
    f.round(gold,0,0,2.338,.013,.202,8)
    f.box(gold,0,0,2.463,.125,.013,.015)
    for k in range(3):f.box(ivory,0,-.38+k*.051,0,.459,.068,.034*(k+1))
    return f.mesh('AshAbbey')
spire=obj('ClockSpire',tower(),'20_Landmarks',pos((1,3)),radians(-9))
abbey=obj('AshAbbey',church(),'20_Landmarks',pos((-9,7)),radians(-51))
# Groves
def tree(i):
    rng=random.Random(114+i)
    f=Form()
    f.round(wood,0,0,0,.027,.33,7,.018)
    h=[.49,.63,.76][i];w=[.136,.149,.139][i]
    for j in range(4):
        r=w*(1-j*.145)
        z=h*(.135+j*.162)
        n=9
        a=j*.51
        rings=[]
        for k,(R,H) in enumerate([(.62,-.031),(1,0),(.64,.091),(.018,.274 if j<3 else .379)]):
            ring=[]
            for l in range(n):
                t=tau*l/n+a
                rad=r*R*rng.uniform(.84,1.1)
                ring.append((cos(t)*rad,sin(t)*rad,z+h*(H+rng.uniform(-.032,.032) if k<3 else H)))
            rings.append(ring)
        f.loft(rings,pine[0])
        for p in range(-2*n-1,-1):
            f.m[p]=min(3,max(0,rng.choice([-1,0,0,0,1])+(1 if j<2 else 2)))
    f.colors=pine+[wood]
    for p in range(9):f.m[p]=4
    return f.mesh(['Juniper','Fir','Cypress'][i])
trees=[tree(i) for i in range(3)]
f=Form()
f.profile(ivory,0,0,[(0,.422),(.047,.461),(.064,.461),(.081,.421)],6,pi/6)
f.round(grass,0,0,.081,.406,.019,6,.384,pi/6)
bed=f.mesh('Garden')
groves=[(-11,8),(-8,6),(-11,6),(-7,8),(-12,10),(-8,2),(-11,1),(-5,5),(-3,4),(0,5),(3,4),(3,3),(3,5),(0,2),(3,2),(0,-1),(-3,-1),(-5,-5),(-2,-4),(-10,-7),(-11,-7),(-1,-5),(1,-7),(6,-2),(8,0),(5,-3),(6,-6),(7,-6),(8,6),(10,5),(12,9),(-3,8)]
for i,p in enumerate(groves):
    x,y,z=pos(p)
    assert cells[p][2]!=2,p
    base=obj('Garden_%02d'%i,bed,'21_Gardens',(x,y,z),((i*7+i//4)%6)*pi/3)
    for j,(u,v,kind) in enumerate([(-.15,.117,2),(.119,.173,1),(.217,-.057,0),(-.02,-.189,0),(-.226,-.105,0)][:random.choice([3,4,4,5])]):
        t=obj('Tree_%02d_%d'%(i,j),trees[kind],'21_Gardens',(u,v,.1),random.random()*tau,base)
        t.scale=(random.uniform(.71,.99),)*3

# Sloped decks with independent piers, stone rails and brass caps.
for i,(a,b) in enumerate(pairs):
    x,y,z=pos(a);X,Y,Z=pos(b)
    length=hypot(X-x,Y-y)
    angle=atan2(Y-y,X-x)
    pad=.415
    L=length-2*pad
    root=obj(f'Bridge_{i+1:02}',None,'22_Bridges',((x+X)/2,(y+Y)/2,(z+Z)/2),angle)
    slope=(Z-z)/L
    f=Form()
    f.box(silver,0,0,-.113,L,.323,.104)
    f.box(pearl,0,0,-.009,L,.355,.029)
    for s in [-1,1]:
        f.box(snow,0,s*.167,.02,L,.032,.065)
        f.box(edge,0,s*.167,.085,L,.037,.012)
        f.box(snow,0,s*.166,-.08,L,.023,.07)
        for j in range(1,math.ceil(L/.52)):
            u=L*(j/math.ceil(L/.52)-.5)
            f.box(ivory,u,s*.167,.02,.045,.048,.095)
            f.box(gold,u,s*.167,.115,.046,.049,.009)
    for v in f.v:v.z+=slope*v.x
    obj('Span_%02d'%(i+1),f.mesh('Deck_%02d'%(i+1)),'22_Bridges',parent=root)
    for s in [-1,1]:
        f=Form()
        f.box(snow,0,0,-.017,.126,.38,.04)
        for side in [-1,1]:
            f.box(ivory,0,side*.166,.023,.077,.075,.113)
            f.box(gold,0,side*.166,.136,.081,.078,.017)
        obj('Abutment_%02d_%s'%(i+1,'A' if s==-1 else 'B'),f.mesh('Landing'),'22_Bridges',(s*L/2,0,s*(Z-z)/2),parent=root)
    count=1 if L<1.64 else 2
    for k in range(count):
        u=L*((k+1)/(count+1)-.5)
        h=(z+Z)/2+u*slope-floor-.105
        f=Form()
        f.box(silver,0,0,0,.224,.312,.42)
        f.box(ivory,0,0,.42,.181,.269,.062)
        f.box(pearl,0,0,.482,.118,.187,h-.601)
        f.box(snow,0,0,h-.119,.12,.189,.141,.235,.299)
        obj('Pier_%02d_%d'%(i+1,k),f.mesh('Pier'),'22_Bridges',(u,0,floor-(z+Z)/2),parent=root)

# Map anchors at tile surface; create labels and hit targets in the client.
events=[
('Combat_1',(-10,2)),('Combat_2',(-6,-3)),('Combat_3',(-4,6)),('Combat_4',(-2,7)),('Combat_5',(-9,-6)),
('Intel_1',(-5,0)),('Intel_2',(-3,3)),('Intel_3',(-3,-4)),
('Church',(-11,7)),('Special',(-3,-7)),('Mordred',(-1,1)),('Boss',(-1,2))]
for name,p in events:
    assert p not in groves and cells[p][2]==0
    obj('Socket_'+name,None,'30_Events',pos(p))
for i,p in enumerate([(-8,8),(-4,-2),(-2,4)]):
    obj('Summon_'+str(i+1),None,'31_Setup',pos(p))
def camera(name,loc,elev,width):
    data=bpy.data.cameras.new(name);data.type='ORTHO';data.ortho_scale=width
    ob=obj(name,data,studio,loc)
    ob.rotation_euler=(radians(90-elev),0,0)
    data.clip_end=200
    return ob
cam=camera('ChallengeCamera',(-1.5,-11.5,9),38,25.6)
planner=camera('PlannerCamera',(1.7,-11.5,9),38,8.5*32/9)
S.camera=cam
def light(name,typ,power,loc,tint,size):
    l=bpy.data.lights.new(name,typ);l.energy=power;l.color=rgb(tint)[:3]
    ob=obj(name,l,studio,loc)
    ob.rotation_euler=Vector(loc).to_track_quat('Z','Y').to_euler()
    if typ=='SUN': l.angle=radians(size)
    else:l.shape='DISK';l.size=size
    return ob
sun=light('Afternoon','SUN',3.56,(-7,-2,12),'ffedd7',11)
fill=light('Softbox','AREA',860,(5,2,17),'deecff',16)
def render(name,w,h,samples):
    S.render.resolution_x=w;S.render.resolution_y=h
    S.cycles.samples=samples
    S.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True)
if mode in ['final','planner']:
    S.camera=planner
    render('Preview/Planner',1600,900,24)
    S.camera=cam
if mode=='draft':render('Preview/Draft',1536,864,12)

bpy.context.view_layer.update()
parts=[o for o in S.objects if o.type=='MESH']
def fbx(path,selected):
    bpy.ops.object.select_all(action='DESELECT')
    for ob in selected:ob.select_set(True)
    status=bpy.ops.export_scene.fbx(filepath=str(out/'Unity'/path),use_selection=True,
        object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',bake_anim=False,
        use_custom_props=True,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        bake_space_transform=('Static' in path),use_triangles=True,mesh_smooth_type='OFF')
    assert 'FINISHED' in status
def stats(obs):
    meshes=[o.data for o in obs if o.type=='MESH']
    return dict(meshObjects=len(meshes),uniqueMeshes=len(set(meshes)),
                triangles=sum(len(m.loop_triangles) for m in meshes),
                materials=len({m for me in meshes for m in me.materials}))
def project(v):
    u=cam.matrix_world.inverted()@Vector(v)
    return [round(800+62.5*u.x,2),round(450-62.5*u.y,2)]
def manifest():
    data=stats(parts)
    data['counts']=dict(white=sum(1 for v in cells.values() if v[2]==0),
        blue=sum(1 for v in cells.values() if v[2]),groves=len(groves),
        trees=sum(o.name.startswith('Tree_') for o in parts),bridges=len(pairs),
        piers=sum(o.name.startswith('Pier_') for o in parts),landmarks=2)
    data['sockets']=[]
    for o in S.objects:
        if o.name.startswith(('Socket_','Summon_')):
            x,y,z=o.matrix_world.translation
            xy2=project((x,y,z))
            assert 24<xy2[0]<772 and 90<xy2[1]<809,(o.name,xy2)
            data['sockets'].append(dict(name=o.name,blenderXYZ=[x,y,z],screen1600x900=xy2))
    data['bridges']=[dict(name='Bridge_%02d'%(i+1),start=pos(a),end=pos(b)) for i,(a,b) in enumerate(pairs)]
    data['swatches']={m.name:('#'+''.join('%02x'%round(255*(1.055*c**(1/2.4)-.055)) for c in m.diffuse_color[:3])) for o in parts for m in o.data.materials}
    with (out/'Instances.csv').open('w',encoding='utf-8-sig',newline='') as stream:
        wr=csv.writer(stream)
        wr.writerow(['instance','mesh','group','parent','blenderX','blenderY','blenderZ','yawDeg','scale','views'])
        for o in parts:
            p=o.matrix_world.translation
            wr.writerow([o.name,o.data.name,o.users_collection[0].name,o.parent.name,
                         *[round(v,5) for v in p],round(o.matrix_world.to_euler().z*180/pi,4),
                         round(o.matrix_world.to_scale().x,4),viewkey(o)])
    return data
def viewkey(ob):
    if ob.name.startswith('Abutment'):return 'Landing'
    if ob==ocean:return 'Water_Surface'
    return ob.data.name
def joined(group,objects):
    vs=[];fs=[];mats=[];indices=[];uvs=[]
    for ob in objects:
        mesh=ob.data
        start=len(vs)
        vs.extend(ob.matrix_world@v.co for v in mesh.vertices)
        remap=[]
        for m in mesh.materials:
            if m not in mats:mats.append(m)
            remap.append(mats.index(m))
        for p in mesh.polygons:
            fs.append([i+start for i in p.vertices])
            indices.append(remap[p.material_index])
        uvs.extend(tuple(uv.uv) for uv in mesh.uv_layers.active.data)
    me=bpy.data.meshes.new('Batch_'+group);me.from_pydata(vs,[],fs)
    for m in mats:me.materials.append(m)
    me.polygons.foreach_set("material_index",indices)
    uv=me.uv_layers.new(name='UVMap')
    uv.data.foreach_set('uv',[x for v in uvs for x in v])
    me.update()
    return obj('Batch_'+group,me,studio)
if mode in ['final','export','planner']:
    data=manifest()
    S.render.resolution_x=2560;S.render.resolution_y=1440;S.cycles.samples=48
    S.render.filepath='//Preview/MainMap.png'
    for screen in bpy.data.screens:
        for a in screen.areas:
            if a.type=='VIEW_3D':
                sp=a.spaces.active
                sp.region_3d.view_perspective='CAMERA'
                sp.region_3d.view_camera_zoom=11
                sp.overlay.show_overlays=False
                sp.shading.color_type='MATERIAL'
                sp.shading.show_cavity=True
                sp.shading.cavity_type='BOTH'
                sp.shading.light='STUDIO'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'GrailMap.blend'),compress=True)
    if mode=='planner':sys.exit(0)
    fbx('GrailMap_Editable.fbx',[o for o in S.objects if o.type in {'MESH','EMPTY'}])
    batches=[]
    for name,(c,g) in groups.items():
        if name[:2] in ['09','20','30','31']:continue
        batches.append(joined(name,[o for o in c.objects if o.type=='MESH']))
    combined=batches+[o for o in S.objects if o.users_collection[0].name[:2] in ['09','20','30','31']]
    data['batched']=stats(combined)
    assert data['batched']['triangles']==data['triangles']
    fbx('GrailMap_Static.fbx',combined)
    for ob in batches:bpy.data.objects.remove(ob,do_unlink=True)
    (out/'Map.json').write_text(json.dumps(data,indent=2,ensure_ascii=False),encoding='utf-8')
    print(data['counts'],data['batched'])
    if mode=='export':sys.exit(0)
    render('Preview/MainMap',2560,1440,48)
    render('Preview/Board',1600,900,28)
    cam.location=(-1.5,-24,18.77)
    cam.data.ortho_scale=32.5
    render('Preview/Overview',2000,1250,28)

if mode in ('sheets','test','ground'):
    # World rays keep sky lighting. Camera rays alone see the flat matte.
    for ob in parts:ob.hide_render=True
    S.render.use_persistent_data=True
    S.view_settings.view_transform='Standard'
    S.view_settings.look='None'
    S.view_settings.exposure=0
    S.render.dither_intensity=0
    S.render.film_transparent=True
    g=bpy.data.node_groups.new('Matte','CompositorNodeTree')
    S.compositing_node_group=g
    g.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor')
    rl=g.nodes.new('CompositorNodeRLayers')
    over=g.nodes.new('CompositorNodeAlphaOver')
    dest=g.nodes.new('NodeGroupOutput')
    over.inputs['Background'].default_value=rgb('20152F')
    g.links.new(rl.outputs['Image'],over.inputs['Foreground'])
    g.links.new(over.outputs[0],dest.inputs[0])
    S.render.use_compositing=True
    if S.cycles.device=='GPU':
        S.cycles.denoiser='OPTIX'
        S.cycles.denoising_use_gpu=True
    sun.data.energy=2.06
    bg.inputs[1].default_value=.41
    fill.data.energy=590
    S.cycles.max_bounces=3
    S.cycles.use_denoising=mode!='ground'
    def frame(objs,az,el,ratio=1,scale=None):
        cam.rotation_euler=(radians(90-el),0,radians(az))
        mat=cam.rotation_euler.to_matrix()
        bpy.context.view_layer.update()
        verts=[mat.transposed() @ (o.matrix_world @ v.co) for o in objs for v in o.data.vertices]
        lo=Vector([min(v[j] for v in verts) for j in range(3)])
        hi=Vector([max(v[j] for v in verts) for j in range(3)])
        cam.location=mat@((lo+hi)*.5+Vector((0,0,56)))
        cam.data.ortho_scale=scale or max(hi.x-lo.x,(hi.y-lo.y)*ratio)*1.14
        return cam.data.ortho_scale
    if mode=='ground':
        ocean.hide_render=False
        frame([ocean],0,90,1,50)
        S.cycles.use_denoising=True
        render('Views/Water_Surface',2000,1920,16)
        ocean.hide_render=True
        for i,zone in enumerate(['10_Far_East','11_Far_North','12_Far_West']):
            obs=[o for o in parts if o.users_collection[0].name==zone]
            for n,p in enumerate(groves):
                if cells[p][0]==zone:
                    o=S.objects['Garden_%02d'%n];obs+= [o]+list(o.children)
            for o in obs:o.hide_render=False
            frame(obs,0,38,2)
            render('Views/'+zone,1600,800,16)
            for o in obs:o.hide_render=True
        S.cycles.use_denoising=False
        for ob in parts:ob.hide_render=not ob.name.startswith('Hex_')
        for m in [snow,ivory,pearl,basalt,shale]:
            n=m.node_tree
            emit=n.nodes.new('ShaderNodeEmission')
            emit.inputs[0].default_value=m.diffuse_color
            n.links.new(emit.outputs[0],n.nodes.get('Material Output').inputs[0])
        cam.location=(-1.5,.8660254,20);cam.rotation_euler=(0,0,0)
        cam.data.ortho_scale=32
        S.cycles.max_bounces=0
        render('Views/Ground_Top',3072,3072,4)
        S.render.film_transparent=True
        S.render.use_compositing=False
        S.compositing_node_group=None
        S.render.image_settings.color_mode='RGBA'
        render('Unity/Ground_Alpha',3072,3072,4)
    else:
        keys={}
        for o in parts:
            if o!=ocean:keys.setdefault(viewkey(o),o)
        for i in range(len(pairs)):keys['Bridge_%02d'%(i+1)]=S.objects['Bridge_%02d'%(i+1)]
        for i in range(len(groves)):keys['Grove_%02d'%i]=S.objects['Garden_%02d'%i]
        for key,orig in sorted(keys.items(),key=lambda kv:kv[0].startswith('Hex_')):
            if mode=='test' and key not in ['ClockSpire','AshAbbey','Grove_03','Bridge_06','Fir']:continue
            subdir=out/'Views'/key
            subdir.mkdir(exist_ok=True)
            source=([orig] if orig.type=='MESH' else [])+(list(orig.children) if key.startswith(('Bridge_','Grove_')) else [])
            objs=[]
            for o in source:
                tmp=obj('Temp',o.data,studio)
                tmp.matrix_world=orig.matrix_world.inverted() @ o.matrix_world
                objs.append(tmp)
            n=1024 if key in ['ClockSpire','AshAbbey'] else 512
            angles=[('Reference',math.degrees(orig.matrix_world.to_euler().z)*-1,38),('Front',0,0),('Side',90,0),('Top',0,90)]
            span=max(frame(objs,a,e) for _,a,e in angles[1:])
            for label,a,e in angles:
                frame(objs,a,e,scale=span if label!='Reference' else None)
                render(('Preview/Proof/' if mode=='test' else 'Views/')+key+'/'+label,n,n,32 if n>512 else 10)
            for o in objs:bpy.data.objects.remove(o,do_unlink=True)

