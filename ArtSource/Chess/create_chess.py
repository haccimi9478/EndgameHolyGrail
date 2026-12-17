"""Blender 5 | Porcelain chess. Run blender -b -P create_chess.py [-- proof].
Units are metres. Individual meshes share a ground-centred pivot. Ink is a render layer."""
import bpy, bmesh, sys
from pathlib import Path
from math import sin,cos,tau,pi,radians,exp
from mathutils import Vector as V
out=Path(__file__).resolve().parent
proof='proof' in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
sc=bpy.context.scene
def group(name):
    g=bpy.data.collections.new(name)
    sc.collection.children.link(g)
    return g
pieces=group('01   /   PORCELAIN     •     Six pieces')
stage=group('02   /   STUDIO     •     Presentation only')
board=group('03   /   BOARD     •     Presentation only')
def linear(h):
    return tuple((i/255)**2.2 for i in bytes.fromhex(h))
def mat(name,h,toon=False):
    m=bpy.data.materials.new(name)
    col=(*linear(h),1)
    m.diffuse_color=col
    m.roughness=.86
    n=m.node_tree.nodes
    p=n.get('Principled BSDF')
    p.inputs['Base Color'].default_value=col
    p.inputs['Roughness'].default_value=.86
    p.inputs['Specular IOR Level'].default_value=.14
    if toon:
        tree=m.node_tree
        t=n.new('ShaderNodeBsdfToon')
        t.inputs['Color'].default_value=col
        t.inputs['Size'].default_value=.49
        t.inputs['Smooth'].default_value=.038
        t.location=(-180,450)
        mix=n.new('ShaderNodeMixShader')
        mix.inputs[0].default_value=.49
        mix.location=(200,300)
        tree.links.new(p.outputs[0],mix.inputs[1])
        tree.links.new(t.outputs[0],mix.inputs[2])
        o=n.get('Material Output')
        o.location=(440,300)
        tree.links.new(mix.outputs[0],o.inputs['Surface'])
    return m
ivory=mat('Biscuit   /   warm white • matte','f6f4f0',True)
shadow=mat('Recess   /   pearl grey','aaaab0',True)
iron=mat('Carved detail   /   smoke','646273',True)
floor=mat('Studio   /   blue slate','555664')
dark=mat('Board   /   basalt','494957')
light=mat('Board   /   ash','94909a')
edge=mat('Board   /   seams','302e39')
def active(o):
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active=o
def fix(me):
    b=bmesh.new()
    b.from_mesh(me)
    bmesh.ops.recalc_face_normals(b,faces=list(b.faces))
    b.to_mesh(me)
    b.free()
    me.update()
def mesh(name,v,f,m=ivory,collection=pieces):
    me=bpy.data.meshes.new(name)
    me.from_pydata(v,[],f)
    fix(me)
    ob=bpy.data.objects.new(name,me)
    collection.objects.link(ob)
    me.materials.append(m)
    return ob
def mod(o,kind,**kw):
    active(o)
    md=o.modifiers.new(kind,kind)
    for k,v in kw.items():setattr(md,k,v)
    bpy.ops.object.modifier_apply(modifier=md.name)
def softened(o,w=.007,segs=3):
    if w:mod(o,'BEVEL',width=w,segments=segs,angle_limit=.48,harden_normals=True)
    return o
def cut(o,tool):
    mod(o,'BOOLEAN',operation='DIFFERENCE',object=tool,solver='EXACT')
    bpy.data.objects.remove(tool,do_unlink=True)
def box(name,pos,size,m=ivory,col=pieces):
    x,y,z=[s/2 for s in size]
    v=[(i*x,j*y,k*z) for k in [-1,1] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    o=mesh(name,v,[(0,1,2,3),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,4+i) for i in range(4)],m,col)
    o.location=pos
    return o
def loft(name,rings,m=ivory,smooth=True):
    N=len(rings[0])
    f=[]
    for k in range(len(rings)-1):
        a=k*N
        for j in range(N):
            i=a+j
            l=a+(j+1)%N
            f.append((i,l,l+N,i+N))
    end=(len(rings)-1)*N
    f.extend([tuple(reversed(range(N))),tuple(range(end,end+N))])
    o=mesh(name,sum(rings,[]),f,m)
    if smooth:
        for p in list(o.data.polygons)[:-2]:p.use_smooth=True
    return o
def lathe(name,profile,m=ivory,N=64):
    o=loft(name,[[(r*cos(i*tau/N),r*sin(i*tau/N),z) for i in range(N)] for r,z in profile],m)
    # Break normals at shoulders, leave the long tapered body smooth.
    b=bmesh.new()
    b.from_mesh(o.data)
    for e in b.edges:
        if e.calc_face_angle(0)>.49:e.smooth=False
    b.to_mesh(o.data)
    b.free()
    return o
def orb(name,x,y,z,r,m=ivory,s=(1,1,1),N=32):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=N,ring_count=N//2,radius=r,location=(x,y,z))
    o=bpy.context.object
    for g in list(o.users_collection):g.objects.unlink(o)
    pieces.objects.link(o)
    o.name=name
    o.scale=s
    o.data.materials.append(m)
    for p in o.data.polygons:p.use_smooth=True
    return o
def profile(name,points,half,bevel,m=ivory):
    return softened(loft(name,[[(x,y,z) for x,z in points] for y in (-half,half)],m,False),bevel)
def foot(r):
    # Two-step plinth with a recessed foot, a turned bead and a swept upper lip.
    return [(a*r,b*r) for a,b in [(.90,0),(.96,.012),(.986,.038),(1,.079),(1,.165),(.993,.182),(.966,.201),(.90,.204),(.89,.218),(.89,.244),(.921,.261),(.925,.284),(.914,.315),(.881,.368),(.824,.421),(.757,.464),(.679,.498),(.666,.514),(.665,.553),(.699,.567),(.706,.59),(.69,.609),(.598,.625)]]
def body(r,z,neck,collar):
    p=foot(r)
    h=z-.625*r
    for i in range(1,17):
        t=i/16
        p.append((neck+(.598*r-neck)*(1-t)**2.9+.009*t**6,.625*r+h*t))
    p.extend([(a*collar,z+b) for a,b in [(.72,.014),(.77,.023),(.78,.046),(.75,.055),(.70,.061),(.70,.076),(.91,.085),(.986,.101),(1,.115),(.991,.128),(.942,.14),(.635,.146)]])
    return p
def seal(name):
    objects=[o for o in pieces.objects if o not in cast]
    active(objects[0])
    for ob in objects:ob.select_set(True)
    if len(objects)>1:bpy.ops.object.join()
    o=bpy.context.object
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    o.name=name
    o.data.name='Chess_'+name
    o['finish']='Matte porcelain / Freestyle contour'
    o['ground_pivot']=True
    # Ink only a few turned grooves, so the highlights stay uncluttered.
    levels=[{'King':.374,'Queen':.352,'Rook':.344,'Knight':.332,'Bishop':.328,'Pawn':.286}[name]*k for k in (.201,.514)]
    levels+={'King':[1.042,1.287],'Queen':[.990,1.173],'Rook':[.28,.746,.85,.925],'Knight':[.405],'Bishop':[.823],'Pawn':[.598]}[name]
    for v in o.data.vertices:v.select=False
    for f in o.data.polygons:f.select=False
    for e in o.data.edges:
        e.select=False
        a,c=(o.data.vertices[i].co for i in e.vertices)
        if abs(a.z-c.z)<.00001 and min(abs(a.z-z) for z in levels)<.0001 and abs(a.x*c.y-a.y*c.x)>.0005:
            e.select=True
    bpy.context.tool_settings.mesh_select_mode=(False,True,False)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.mark_freestyle_edge(clear=False)
    bpy.ops.mesh.select_all(action='DESELECT')
    bpy.ops.object.mode_set(mode='OBJECT')
    cast.append(o)
    return o
cast=[]
# King: broad bell, cushion cap and a Greek cross with subtly flared terminals.
lathe('Royal stem',body(.374,.914,.119,.239)+[
(.137,1.085),(.149,1.119),(.191,1.180),(.229,1.228),(.242,1.255),(.241,1.276),(.227,1.287),(.209,1.292),(.209,1.313),(.225,1.326),(.225,1.35),(.215,1.360),(.181,1.368),(.153,1.397),(.109,1.418),(.065,1.426)])
half=[(.061,1.406),(.048,1.546),(.154,1.535),(.154,1.642),(.048,1.631),(.057,1.735)]
profile('Cross',half+[(-x,z) for x,z in reversed(half)],.046,.009)
K=seal('King')
# Queen: continuous hollow scalloped coronet with eight individual pearl tips.
lathe('Royal stem',body(.352,.862,.105,.222)+[
(.129,1.027),(.153,1.088),(.176,1.131),(.185,1.143),(.19,1.16),(.182,1.173),(.157,1.18)])
N=96
rings=[]
for r,z,dr,dz in [(.158,1.157,0,0),(.189,1.181,0,0),(.202,1.216,0,0),(.227,1.279,.031,.101),(.224,1.287,.031,.102),(.203,1.289,.031,.102),(.198,1.282,.031,.102),(.165,1.206,0,0),(.142,1.197,0,0)]:
    ring=[]
    for i in range(N):
        a=tau*i/N+pi/16
        t=(.5+.5*cos(tau*8*i/N))**2.3
        ring.append(((r+dr*t)*cos(a),(r+dr*t)*sin(a),z+dz*t))
    rings.append(ring)
loft('Coronet',rings)
for j in range(8):
    a=tau*j/8+pi/16
    orb('Pearl',.249*cos(a),.249*sin(a),1.398,.032,N=20)
orb('Cushion',0,0,1.235,.168,s=(1,1,1.12))
orb('Finial',0,0,1.45,.064)
Q=seal('Queen')
# Castle: a single rim with real through-cut crenellations.
rook=lathe('Tower',foot(.344)+[(.209,.232),(.218,.255),(.218,.28),(.20,.292),(.189,.306),(.173,.41),(.157,.58),(.154,.68),(.167,.70),(.183,.707),(.186,.737),(.183,.746),(.195,.761),(.242,.799),(.264,.81),(.273,.828),(.273,.85),(.262,.862),(.262,.893),(.276,.901),(.276,1.045),(.208,1.045),(.208,.937),(.192,.925)],N=72)
for j in range(3):
    tool=box('Crenel',(0,0,1.045),(.078,.8,.165))
    tool.rotation_euler.z=pi/12+j*pi/3
    cut(rook,tool)
softened(rook,.005,2)
R=seal('Rook')
# Knight: sculpted in changing elliptical sections. The head tilts forward,
# the arched crest runs into the breast, paired ears split the silhouette.
lathe('Pedestal',foot(.332)+[(.193,.229),(.174,.294),(.171,.332),(.199,.343),(.234,.355),(.246,.373),(.246,.405),(.232,.42),(.201,.426)])
def sections(name,rows,sub=2,res=16):
    rings=[]
    for z,x,rx,ry,*rest in rows:
        y=rest[0] if rest else 0
        rings.append([(x+rx*cos(a*tau/res),y+ry*sin(a*tau/res),z) for a in range(res)])
    o=loft(name,rings)
    if sub:mod(o,'SUBSURF',levels=sub,render_levels=sub)
    return o
sections('Arched neck',[
(.409,0,.202,.17),(.435,0,.211,.174),(.476,.004,.222,.172),(.516,.015,.22,.16),(.602,.041,.178,.141),(.745,.088,.133,.121),(.834,.078,.129,.11),(.924,.022,.162,.116),(1.034,-.013,.15,.11),(1.131,-.052,.121,.092),(1.15,-.061,.073,.065)])
# Jaw to poll. Each transverse oval is oriented across the bridge of the nose.
snout=[]
for x,z,h,w in [(-.352,.784,.043,.047),(-.344,.789,.068,.074),(-.312,.81,.082,.087),(-.271,.836,.082,.087),(-.252,.861,.069,.075),(-.212,.899,.084,.079),(-.157,.945,.123,.108),(-.107,.979,.154,.133),(-.067,1.01,.158,.135),(-.018,1.043,.134,.122),(.049,1.044,.102,.09),(.094,1.028,.053,.05)]:
    snout.append([(x-.61*h*cos(tau*i/16),w*sin(tau*i/16),z+.793*h*cos(tau*i/16)) for i in range(16)])
head=loft('Muzzle',snout)
mod(head,'SUBSURF',levels=2,render_levels=2)
for s in (-1,1):
    sections('Ear',[(1.074,-.052,.06,.039,.065*s),(1.138,-.052,.067,.042,.067*s),(1.18,-.06,.058,.037,.076*s),(1.264,-.088,.017,.014,.098*s),(1.274,-.092,.004,.004,.1*s)],2,10)
    orb('Eye',-.165,s*.111,1.022,.024,iron,(1.04,.52,.74),20).rotation_euler.y=.29
    orb('Nostril',-.324,s*.076,.836,.015,shadow,(.85,.53,1.3),16).rotation_euler.y=.43
    orb('Cheek',-.049,s*.088,.934,.087,ivory,(1,.56,1.09),28)
mane=[(.0,1.11),(-.033,1.176),(.065,1.177),(.137,1.143),(.222,1.072),(.173,1.068),(.254,.97),(.281,.897),(.236,.921),(.30,.783),(.316,.70),(.269,.745),(.31,.582),(.285,.492),(.19,.431),(.125,.492),(.11,.822),(.073,.987)]
profile('Swept crest',mane,.069,.017)
Npiece=seal('Knight')
# Bishop: the mitre is cut all the way through.
lathe('Lectern',body(.328,.695,.098,.208)+[(.127,.856),(.149,.877),(.157,.898),(.147,.917),(.113,.927)])
mitre=lathe('Mitre',[(.085,.899),(.14,.934),(.17,.968),(.183,1.001),(.187,1.05),(.18,1.091),(.158,1.142),(.122,1.194),(.068,1.258),(.03,1.30)])
tool=box('Slash',(.11,0,1.177),(.047,.6,.419))
tool.rotation_euler.y=.68
cut(mitre,tool)
softened(mitre,.005,2)
orb('Finial',0,0,1.32,.059)
B=seal('Bishop')
lathe('Foot soldier',body(.286,.47,.09,.178)+[(.106,.624),(.084,.671)])
orb('Head',0,0,.778,.183,N=48)
P=seal('Pawn')
# Geometry checks, clean individual exports without studio props.
for o in cast:
    b=bmesh.new()
    b.from_mesh(o.data)
    bad=sum(not e.is_manifold for e in b.edges)
    b.free()
    print('CHECK',o.name,'triangles',len(o.data.loop_triangles),'open edges',bad,'base',min(v.co.z for v in o.data.vertices))
    assert bad==0 and abs(min(v.co.z for v in o.data.vertices))<.0001
    if not proof:
        (out/'FBX').mkdir(exist_ok=True)
        active(o)
        bpy.ops.export_scene.fbx(filepath=str(out/'FBX'/(o.name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS',use_triangles=True)
# Freestyle operates on silhouettes and selected visible creases. The floor is excluded.
sc.render.engine='CYCLES'
sc.cycles.samples=8 if proof else 22
sc.cycles.use_denoising=True
sc.cycles.max_bounces=4
sc.cycles.diffuse_bounces=2
sc.render.use_freestyle=True
fs=bpy.context.view_layer.freestyle_settings
fs.crease_angle=radians(112)
def line(name,types,density,tint):
    l=fs.linesets.new(name)
    l.select_by_collection=True
    l.collection=pieces
    for t in ['silhouette','border','crease','ridge_valley','suggestive_contour','material_boundary','contour','external_contour','edge_mark']:
        setattr(l,'select_'+t,t in types)
    ls=l.linestyle
    ls.name=name
    ls.color=linear('393643')
    ls.alpha=tint
    ls.thickness=density
    return ls
while len(fs.linesets):fs.linesets.remove(fs.linesets[0])
outer=line('01  /  Ink outline',('silhouette','border','contour','external_contour'),1.5,.9)
inner=line('02  /  Fine folds',('crease','edge_mark'),.92,.75)
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.world=bpy.data.worlds.new('Winter light')
sc.world.color=(.38,.40,.49)
def light_at(name,pos,energy,size,color):
    d=bpy.data.lights.new(name,'AREA')
    o=bpy.data.objects.new(name,d)
    stage.objects.link(o)
    d.energy=energy
    d.shape='DISK'
    d.size=size
    d.color=color
    o.location=pos
    o.rotation_euler=(V((0,0,.6))-o.location).to_track_quat('-Z','Y').to_euler()
light_at('Key • warm',(-3.5,-4.5,6.8),700,.78,(1,.89,.79))
light_at('Fill • cool',(4,-3.5,4.4),205,4.5,(.75,.84,1))
light_at('Rim • apricot',(1,3.5,4.8),660,2.1,(1,.78,.65))
deck=box('Slate sweep',(0,0,-.061),(80,80,.12),floor,stage)
def cam(name,elev,az,center,width):
    c=bpy.data.cameras.new(name)
    c.type='ORTHO'
    c.ortho_scale=width
    o=bpy.data.objects.new(name,c)
    stage.objects.link(o)
    el=radians(elev)
    a=radians(az)
    offset=V((sin(a)*cos(el),-cos(a)*cos(el),sin(el)))*12
    o.location=V(center)+offset
    o.rotation_euler=(-offset).to_track_quat('-Z','Y').to_euler()
    sc.camera=o
    return o
def shot(name,width,height,scale=1):
    s=.60 if proof else 1.
    outer.thickness=2.15*s*scale
    inner.thickness=1.40*s*scale
    sc.render.resolution_percentage=100
    sc.render.resolution_x=int(width*s)
    sc.render.resolution_y=int(height*s)
    sc.render.filepath=str(out/(('Proof_' if proof else '')+name+'.png'))
    sc.render.image_settings.file_format='PNG'
    sc.render.image_settings.color_mode='RGB'
def arrange():
    for o,x,a in zip(cast,[-2.56,-1.47,-.43,.63,1.68,2.64],[-14,-6,0,23,-18,0]):
        o.location=(x,0,0)
        o.rotation_euler.z=radians(a)
arrange()
def view():
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                space=area.spaces.active
                space.overlay.show_overlays=False
                space.shading.color_type='MATERIAL'
                space.region_3d.view_perspective='CAMERA'
                space.region_3d.view_camera_zoom=15
    bpy.ops.object.select_all(action='DESELECT')
cam('I   /   The six',15,0,(0,0,.76),6.58)
shot('Six',2520,1010)
view()
if not proof:
    sc.render.filepath='//Six.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'ChessSet.blend'))
if 'board' not in sys.argv:bpy.ops.render.render(write_still=True)
if 'front' in sys.argv:sys.exit(0)
deck.location.z=-.18
box('Seams',(0,0,-.065),(18,18,.12),edge,board)
unit=1.33
for j in range(-5,5):
    for i in range(-5,5):
        o=box('Tile',((i+.5)*unit,(j+.5)*unit,-.051),(unit-.008,unit-.008,.102),light if (i+j)%2 else dark,board)
        softened(o,.009,2)
for o,(i,j),a in zip(cast,[(-2,0),(-1,0),(0,0),(-2,-1),(-1,-1),(0,-1)],[6,4,11,38,11,0]):
    o.location=((i+.5)*unit,(j+.5)*unit,0)
    o.rotation_euler.z=radians(a)
bpy.data.lights['Key • warm'].size=.6
bpy.data.lights['Rim • apricot'].energy=400
sc.world.color=(.32,.36,.46)
cam('II   /   Tactics',53,26,(-.665,0,.59),5.28)
shot('Board',2048,1560,1.06)
view()
if not proof:
    sc.render.filepath='//Board.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'ChessBoard.blend'))
bpy.ops.render.render(write_still=True)
