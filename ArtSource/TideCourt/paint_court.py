"""The Chart of Tides. Run in Blender 5.3 background mode, factory startup.
World units are metres. The playable surface stays at z=0 on a 1m pitch.
No external painting tools. Blender's bundled OpenImageIO writes the sRGB maps.
"""
from pathlib import Path
from math import sin, cos, pi, sqrt
import bpy, random, numpy as np, OpenImageIO as io
from mathutils import Vector

out=Path(__file__).resolve().parent
dest=out.parents[1]/'Assets/_HGW/Resources/TideCourt'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
rng=random.Random(917)
rnd=rng.uniform
noise=np.random.default_rng(917)
tau=2*pi

def pigment(value):
    return np.array(list(bytes.fromhex(value)),np.float32)

def write(name,img):
    path=dest/(name+'.png')
    h,w,_=img.shape
    stream=io.ImageOutput.create(str(path))
    stream.open(str(path),io.ImageSpec(w,h,3,io.UINT8))
    stream.write_image(np.clip(img[::-1],0,255).astype(np.uint8))
    stream.close()
    tex=bpy.data.images.load(str(path))
    tex.pack()
    return tex

# Restrict the clay, limestone and basalt to a single neutral value ramp.
palette={
    'Milk':'f5f4f0','Ink':'353847','Slate':'596175','Shadow':'8c909f',
    'Biscuit':'efede8','Cloud':'c3c6d0','Glaze':'547985','Ochre':'c3ad89',
    'Cliff':'465366','Shale':'596579','Basalt':'3c495f','BlueStone':'737f8e',
    'Marble':'d5d7db','Ivory':'e5e4e1','Ash':'9195a0','Pearl':'ced0d6'}
atlas=np.empty((512,512,3),np.float32)
v,u=np.mgrid[:128,:128].astype('f')/127
for i,(key,color) in enumerate(palette.items()):
    row,col=divmod(i,4)
    luminance=1+.016*(v-u)
    if key in ('Marble','Ivory','Pearl','Ash'):
        # Veins confined to the outer architecture. No multicolour grain on the grid.
        z=u+.69*v+.054*np.sin(9*v+i)+.014*np.sin(25*v-11*u)+.004*np.cos(63*u+54*v)
        hue=np.sin(3.2*z+i*.54)
        luminance-=.10*np.exp(-(hue/.042)**2)+.032*np.exp(-(hue/.13)**2)
        luminance-=.046*np.exp(-((hue+.18*np.cos(v*15+u*8))/.031)**2)
    if key in ('Cliff','Basalt','Shale','BlueStone'):
        luminance+=noise.normal(0,.025,u.shape)+.024*np.cos(11*v+i)*np.sin(9*u)
    atlas[row*128:row*128+128,col*128:col*128+128]=pigment(color)*luminance[:,:,None]
trim=write("Pigments",atlas)

# Every file and rank has the same two values. Only a soft occlusion seam at the edge.
slabs=np.empty((1024,1024,3),np.float32)
distance=np.minimum.reduce([u,1-u,v,1-v])
# Very shallow recessed border, with a broad matte centre.
shade=1-.139*np.exp(-distance*25)+.028*(v-u)
shade-=.044*np.exp(-((distance-.067)/.007)**2)
for y in range(8):
    for x in range(8):
        tint=pigment('e4e2de' if (x+y)%2 else '52617b')
        slabs[y*128:(y+1)*128,x*128:(x+1)*128]=tint*shade[:,:,None]
enamel=write("InlaidStone",slabs)

# A tiling cloud field. Overlapping ellipsoids, soft occlusion and a light from
# the same side as the court. Bake the expensive part once, then advect it in game.
n=1024
y,x=np.mgrid[:n,:n].astype('f')/n
def periodic_field(cells,x,y):
    samples=noise.normal(size=(cells,cells)).astype('f')
    def axis(t):
        q=t*cells
        u=q-np.floor(q)
        i=np.floor(q).astype(int)%cells
        return i,(i+1)%cells,u*u*(3-2*u)
    a,b,u=axis(x)
    c,d,v=axis(y)
    return ((1-u)*samples[c,a]+u*samples[c,b])*(1-v)+((1-u)*samples[d,a]+u*samples[d,b])*v

def turbulence(x,y):
    return sum(periodic_field(8*2**i,x,y)*.53**i for i in range(6))
def cumulus():
    a=x+.012*turbulence(x,y)
    b=y+.012*turbulence(x,y)
    heights=np.zeros_like(a)
    for size,count in [(.142,18),(.085,48),(.044,84)]:
        for px,py in noise.random((count,2)):
            rx,ry=size*noise.uniform(.68,1.25,2)
            amp=(size*.55+.06)*noise.uniform(.58,1.12)
            dx,dy=abs(a-px),abs(b-py)
            q=np.minimum(dx,1-dx)**2/(rx*rx)+np.minimum(dy,1-dy)**2/(ry*ry)
            dome=amp*np.sqrt(np.maximum(0,1-q))
            # Smooth the boundaries of overlapping puffs.
            heights=np.maximum(heights,dome)+np.maximum(0,.027-abs(heights-dome))**2/.108
    h=heights+.006*turbulence(a,b)+.045*periodic_field(4,a,b)
    def slope(step,ax):
        return (np.roll(h,-step,ax)-np.roll(h,step,ax))*n/(2*step)
    dx,dy=[.63*slope(11,i)+.27*slope(5,i)+.10*slope(2,i) for i in (1,0)]
    sunlight=(.63*dx+.49*dy+.60)/np.sqrt(1+dx*dx+dy*dy)
    occlusion=sum(np.clip((np.roll(h,(k,k),(0,1))-h)*n/k-.58,0,1) for k in (13,27,56,102))/4
    value=np.clip(.25+.46*np.tanh(10*(h-.046))+.29*sunlight-.17*occlusion,0,1)
    value=sum(np.roll(value,i,axis=1) for i in range(-3,4))/7
    value=sum(np.roll(value,i,axis=0) for i in range(-3,4))/7
    return pigment('7085a0')+value[:,:,None]*pigment('8a7960')

sky=cumulus()
clouds=write("CloudBank",sky)
def material(name,tex):
    mat=bpy.data.materials.new(name)
    tree=mat.node_tree
    node=tree.nodes.new('ShaderNodeTexImage')
    node.image=tex
    node.location=(-420,200)
    bs=tree.nodes.get('Principled BSDF')
    bs.inputs['Metallic'].default_value=0
    bs.inputs['Roughness'].default_value=.86
    bs.inputs['Specular IOR Level'].default_value=.14
    tree.nodes.active=node
    tree.links.new(node.outputs['Color'],bs.inputs['Base Color'])
    return mat

paint=material('Chalk and basalt',trim)
stone_paint=material('Fired porcelain',enamel)
verts=[];polys=[];uvs=[]
def face(key,*points):
    first=len(verts)
    verts.extend(points)
    polys.append(tuple(range(first,first+len(points))))
    if key in ('Cloudbank','Tile'):
        span=24 if key=='Cloudbank' else 8
        uvs.extend([(x/span+.5,y/span+.5) for x,y,z in points])
    else:
        row,col=divmod(list(palette).index(key),4)
        axis=(Vector(points[1])-Vector(points[0])).normalized()
        normal=axis.cross(Vector(points[-1])-Vector(points[0])).normalized()
        side=normal.cross(axis)
        x=[axis.dot(Vector(p)) for p in points]
        y=[side.dot(Vector(p)) for p in points]
        def map_uv(values):
            lo=min(values); span=max(values)-lo
            return [.055+.89*(v-lo)/max(.0001,span) for v in values]
        uvs.extend([((col+u)/4,(row+v)/4) for u,v in zip(map_uv(x),map_uv(y))])

def loft(key,rings):
    face(key,*reversed(rings[0]))
    face(key,*rings[-1])
    for a,b in zip(rings,rings[1:]):
        for i in range(len(a)): face(key,a[i-1],a[i],b[i],b[i-1])

def complete(name,mat=paint):
    mesh=bpy.data.meshes.new(name)
    # Weld each geometric corner, leaving UV seams on the polygon loops.
    by_point={}
    indices=[by_point.setdefault(tuple(v),len(by_point)) for v in verts]
    mesh.from_pydata(list(by_point),[],[tuple(indices[n] for n in f) for f in polys])
    mesh.materials.append(mat)
    layer=mesh.uv_layers.new(name='Paint')
    layer.data.foreach_set('uv',np.asarray(uvs,dtype='f').reshape(-1))
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    verts.clear();polys.clear();uvs.clear()
    return obj

def rect(x,y,z,w,d,cut=0,a=0):
    l=w/2;s=d/2;b=cut
    q=[(-l+b,-s),(l-b,-s),(l,-s+b),(l,s-b),(l-b,s),(-l+b,s),(-l,s-b),(-l,-s+b)] if b else [(-l,-s),(l,-s),(l,s),(-l,s)]
    return [(x+p*cos(a)-r*sin(a),y+r*cos(a)+p*sin(a),z) for p,r in q]

def box(key,x,y,z,w,d,h,b=.015,cut=0,a=0):
    loft(key,[rect(x,y,z+k,w-2*v,d-2*v,cut,a) for k,v in [(0,0),(h-b,0),(h,b)]] if b else
        [rect(x,y,z,w,d,cut,a),rect(x,y,z+h,w,d,cut,a)])

def disc(key,x,y,z,r,h,n=24,top=None):
    loft(key,[[(x+q*cos(i*tau/n),y+q*sin(i*tau/n),p) for i in range(n)]
              for q,p in [(r,z),(r if top is None else top,z+h)]])

for y in range(8):
    for x in range(8):
        box('Tile',x-3.5,y-3.5,-.155,.992,.992,.155,.023,.029)
complete('Squares',stone_paint)

# Turned porcelain apron. Keep the lip, the foot and one ink line, like a pawn base.
for key,z,w,h,c in [('Slate',-1.52,9.42,1.04,.56),('Biscuit',-.53,9.73,.14,.39),
                    ('Shadow',-.4,9.81,.072,.36),('Cloud',-.335,9.73,.18,.34),
                    ('Biscuit',-.157,9.62,.055,.32),('Ink',-.103,9.60,.071,.32)]:
    box(key,0,0,z,w,w,h,.018,c)
complete('Coved plinth')
for k in range(4):
    a=k*pi/2
    def point(r,u,z):return (r*cos(a)-u*sin(a),r*sin(a)+u*cos(a),z)
    for r,w,h,key,length in [(4.032,.052,.061,'Shadow',8.15),(4.248,.365,.068,'Biscuit',8.2),
                              (4.456,.039,.059,'Slate',8.08),(4.594,.233,.096,'Milk',8.1),
                              (4.738,.066,.069,'Cloud',8.12)]:
        box(key,*point(r,0,-.047),w,length,h,.016,0,a)
    # Slim recessed celadon stripe interrupted by a single compass mark at each side.
    for sign in (-1,1):
        box('Glaze',*point(4.594,sign*2.101,.049),.052,3.775,.008,.003,0,a)
        for tick in range(3):
            box('Slate',*point(4.593,sign*(3.82-.123*tick),.057),.115,.026,.011,.004,0,a+sign*.4)
        box('Ochre',*point(4.594,sign*.235,.057),.084,.084,.008,0,0,a+pi/4)
    box('Slate',*point(4.596,0,.05),.166,.166,.016,.006,0,a+pi/4)
    box('Milk',*point(4.596,0,.066),.082,.082,.006,0,0,a+pi/4)
    for j in range(-3,4):
        box('Shadow',*point(4.237,j,.021),.092,.018,.007,0,0,a)
    if k<2:
        for j in range(8):
            box('Shadow',*point(4.233,j-3.5,.021),.086,.086,.007,0,0,a+pi/4)
complete('Biscuit rails')

# Each corner is a miniature rook parapet turned on the same circular foot as the pieces.
for x in (-4.395,4.395):
    for y in (-4.395,4.395):
        for key,r,z,h,top in [('Cloud',.56,-.497,.322,.56),('Biscuit',.558,-.176,.104,.52),
                               ('Ink',.511,-.072,.03,.511),('Milk',.508,-.042,.116,.478),
                               ('Biscuit',.468,.074,.092,.407),('Shadow',.399,.166,.019,.395),
                               ('Biscuit',.398,.185,.068,.431),('Milk',.432,.252,.066,.422),
                               ('Glaze',.298,.318,.008,.298)]:
            disc(key,x,y,z,r,h,48,top)
        # Matte porcelain four-point star above a recessed celadon well.
        for i in range(4):
            a=tau*i/4
            def star(r,s,h):return (x+r*cos(a)-s*sin(a),y+r*sin(a)+s*cos(a),h)
            face('Biscuit',star(0,0,.361),star(.074,-.074,.328),star(.237,0,.328))
            face('Cloud',star(0,0,.361),star(.237,0,.328),star(.074,.074,.328))
        for i in range(6):
            def merlon(z,pad):
                angles=[(i+.135+.73*j/5)*tau/6 for j in range(6)]
                return [(x+r*cos(t),y+r*sin(t),z) for r,arc in
                        [(.422-pad,angles),(.295+pad,reversed(angles))] for t in arc]
            loft('Milk',[merlon(.317,0),merlon(.448,0),merlon(.465,.012)])
complete('Porcelain turrets')
# Basalt organ pipes, with long fractured facets and occasional collapsed ledges.
# The shape of the rim is readable in an overhead view; all feet vanish below fog.
def crag(x,y,r,top,key):
    corners=[rnd(.905,1.05) for _ in range(6)]
    slope=rnd(-.16,.16)
    def ring(scale,z,skew,wear):
        return [(x+skew+scale*r*q*cos((i+.5)*tau/6),y+scale*r*q*sin((i+.5)*tau/6),
                 z+wear*(slope*cos((i+.5)*tau/6)+irregular[i])) for i,q in enumerate(corners)]
    irregular=[rnd(-.07,.07) for _ in corners]
    ledge=rnd(.52,1.6)
    lean=rnd(-.105,.105)*r
    rings=[ring(1.13,-11,lean*1.5,0),ring(1.035,top-ledge,lean,2),
           ring(1,top-.075,0,1),ring(.92,top,0,1)]
    for j,(a,b) in enumerate(zip(rings,rings[1:])):
        for i in range(6):
            tint='BlueStone' if j==2 else key
            face(tint,a[i-1],a[i],b[i],b[i-1])
    face(key,*rings[-1])

reef=['Cliff','Basalt','Shale']
chalk=['Ivory','Pearl','Marble']
loft('Basalt',[rect(0,0,-11,8.6,8.6,1.5),rect(0,0,-1.1,9.2,9.2,.55)])
for k in range(4):
    a=k*pi/2
    for j in range(-5,6):
        x,y=4.35+rnd(-.14,.19),j*.793
        crag(x*cos(a)-y*sin(a),y*cos(a)+x*sin(a),rnd(.49,.83),rnd(-1.84,-.62),rng.choice(reef))
        if j in (-4,-3,2,3,4):
            x+=.68
            crag(x*cos(a)-y*sin(a),y*cos(a)+x*sin(a),rnd(.39,.70),rnd(-4.6,-2.3),rng.choice(reef))
complete('Citadel crag')

# Break the cliffs into four headlands. Negative space on all sides of the
# board keeps the clouds visible when the player turns the camera.
def headland(x,y,a,rows):
    pitch=1.47
    for j,row in enumerate(rows):
        for i,kind in enumerate(row):
            if kind=='.':continue
            u=(i-(len(row)-1)*.5+.5*(j%2))*pitch
            v=j*1.27
            px=x+u*cos(a)-v*sin(a)
            py=y+v*cos(a)+u*sin(a)
            if kind in '123':
                z=int(kind)*.38-.81
                crag(px,py,.89,z-.41,rng.choice(reef))
                def rim(h,r):
                    return [(px+r*cos((i+.5)*tau/6+a),py+r*sin((i+.5)*tau/6+a),h) for i in range(6)]
                loft(rng.choice(chalk),[rim(z-.78,.831),rim(z-.028,.831),rim(z,.81)])
            else:
                top={'a':-4.4,'b':-2.68,'c':-1.22,'d':-.23}[kind]+rnd(-.48,.42)
                crag(px,py,rnd(.78,1.02),top,rng.choice(reef))
                if kind in 'ab':
                    crag(px+.53,py-.41,.46,top-rnd(.39,1.2),rng.choice(reef))
headland(-7.7,1.85,1.41,['.a.....ba..','bcc...acdba','1dca..bd2dc','123cbcd2321','b121dd111dc'])
headland(7.8,-1.55,-1.77,['..a....a...','bdb...abc..','d2ca..cd1cb','232dbcd1231','12dcbcd232c'])
headland(-1.6,-8.92,3.03,['.ba....ac.','bdc....bdc','d21c..ac21','232cbcd121'])
headland(2.1,8.75,.16,['.bca....a.','cdda...bcb','c22cb.ac2d','d123ddc121'])
complete('Cloudbreak cliffs')
# Ashlar piers and individual voussoirs, with a shadowed opening under the deck.
# Rotate both causeways about the court so neither end projects onto playable cells.
def viaduct(x,y,angle,bays):
    def local(u,v,z):
        return (x+u*cos(angle)-v*sin(angle),y+u*sin(angle)+v*cos(angle),z)
    def block(key,u,v,z,w,d,h,b=.023):
        box(key,*local(u,v,z),w,d,h,b,.022,angle)
    span=2.61
    for j in range(bays+1):
        u=span*(j-bays/2)
        block('Basalt',u,0,-11,1.44,1.7,8.3)
        block('Cliff',u,0,-2.7,1.59,1.8,.20)
        block('Shale',u,0,-2.5,1.33,1.55,1.06)
        for z,w,d,h,key in [(-1.44,1.35,1.62,.62,'Cliff'),(-.82,1.23,1.48,.17,'Ash'),
                             (-.65,1.02,1.3,.42,'Pearl'),(-.23,1.16,1.45,.135,'Ivory'),
                             (-.095,.96,1.24,.38,'Marble'),(.285,.96,1.24,.34,'Pearl')]:
            block(key,u,0,z,w,d,h)
    for j in range(bays):
        u=span*(j+.5-bays/2)
        for i in range(11):
            a=i*pi/11+.006;b=(i+1)*pi/11-.006
            def wedge(t,v,h):
                return local(u+.829*cos(t),v,(-.165+.56*sin(t)) if not h else .628)
            # Sweep from right to left so the section faces outwards.
            lower=[wedge(a,-.615,False),wedge(a,.615,False),wedge(b,.615,False),wedge(b,-.615,False)]
            upper=[wedge(a,-.615,True),wedge(a,.615,True),wedge(b,.615,True),wedge(b,-.615,True)]
            loft('Ivory' if i==5 else rng.choice(chalk),[lower,upper])
    length=span*bays+1.12
    for i in range(2*bays+1):
        w=length/(2*bays+1)
        u=(i-bays)*w
        block('Ash',u,0,.63,w-.008,1.44,.1,.012)
        block(rng.choice(chalk),u,0,.73,w-.016,1.54,.21,.026)
        for d in [-1,1]:
            block('Pearl',u,.683*d,.94,w-.023,.171,.14,.017)
    for j in range(bays+1):
        u=span*(j-bays/2)
        for d in [-1,1]:
            block('Marble',u,.659*d,1.056,.32,.3,.24)
            block('Glaze',u,.659*d,1.296,.34,.32,.051,.012)
            block('Ivory',u,.659*d,1.347,.275,.258,.064,.018)
    # A short flight of ashlar treads seats each end on a basalt landfall.
    for side in [-1,1]:
        end=span*bays*.5+.56
        for k in range(5):
            t=side*(end+(k+.5)*.281)
            block('Pearl' if k%2 else 'Marble',t,0,-.45,.282,1.47,1.27-.125*k,.013)
        px,py,_=local(side*(end+.69),0,0)
        crag(px,py,1.26,-.09,'Cliff')
        px,py,_=local(side*(end+1.87),.11,0)
        crag(px,py,1.04,-.12,'Shale')
        block('Ivory',side*(end+1.91),0,-.29,.998,1.52,.475,.025)
viaduct(-9.34,1.4,1.41,2)
viaduct(9.52,-1.68,-1.77,2)
viaduct(-1.75,-10.37,-.11,2)
viaduct(2.91,10.48,.16,2)
complete('Vaulted causeways')
# The cloud deck lies below the chasm, reaching past all playable camera angles.
face('Cloudbank',*rect(0,0,-9,128,128))
mist=material('Sunlit cloud tops',clouds)
complete('Cloudbank',mist)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(dest/'OilCourt.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,add_leaf_bones=False,path_mode='STRIP')

# Project the cloud texture onto each sightline, including the cliff walls.
# This keeps the atmospheric perspective continuous when orbiting in Blender.
def haze_nodes(mat,deck=False):
    tree=mat.node_tree
    def node(kind,col,row):
        obj=tree.nodes.new('ShaderNode'+kind)
        obj.location=(col*215,row*245)
        return obj
    def feed(obj,*values):
        for i,val in enumerate(values):
            if isinstance(val,bpy.types.NodeSocket): tree.links.new(val,obj.inputs[i])
            elif val is not None: obj.inputs[i].default_value=val
        return obj.outputs[0]
    geom=node('NewGeometry',-11,1)
    pos=geom.outputs['Position']
    towards=geom.outputs['Incoming']
    height=feed(node('SeparateXYZ',-10,1),pos)
    z=height.node.outputs['Z']
    nz=feed(node('SeparateXYZ',-10,0),towards).node.outputs['Z']
    def math(op,x,y,c,r):
        n=node('Math',c,r)
        n.operation=op
        return feed(n,x,y)
    def sample(d,span,offset,row):
        delta=math('ADD',z,d,-9,row)
        amount=math('DIVIDE',delta,nz,-8,row)
        n=node('VectorMath',-7,row)
        n.operation='SCALE'
        ray=feed(n,towards,None,None,amount)
        n=node('VectorMath',-6,row)
        n.operation='SUBTRACT'
        p=feed(n,pos,ray)
        n=node('VectorMath',-5,row)
        n.operation='MULTIPLY_ADD'
        uv=feed(n,p,(1/span,1/span,0),(offset,offset,0))
        tex=node('TexImage',-4,row)
        tex.image=clouds
        return feed(tex,uv)
    def fade(value,lo,hi,c,r):
        ramp=node('MapRange',c,r)
        ramp.interpolation_type='SMOOTHSTEP'
        return feed(ramp,value,lo,hi,0,1)
    bank=sample(8.5,24,.5,4)
    cloud=sample(4.4,18,.18,2)
    wisps=sample(1.85,14,0,0)
    sky=feed(node('Emission',-2,4),bank)
    base=tree.nodes.get('Principled BSDF')
    if not deck:
        density=fade(z,-1.1,-8.1,-2,6)
        sky=feed(node('MixShader',-1,5),density,base.outputs[0],sky)
    def veil(shader,tex,lo,hi,depths,opacity,color,c,row):
        red=feed(node('SeparateColor',-2,row),tex)
        factor=fade(red,lo,hi,-1,row)
        if not deck:
            strength=fade(z,*depths,0,row)
            factor=math('MULTIPLY',factor,strength,1,row)
        alpha=math('MULTIPLY',factor,opacity,2,row)
        light=feed(node('Emission',3,row),color)
        return feed(node('MixShader',c,4),alpha,shader,light)
    sky=veil(sky,cloud,.23,.85,(-1.35,-5.3),.74,cloud,4,2)
    sky=veil(sky,wisps,.37,.95,(-.48,-3.1),.38,(.85,.91,1,1),5,0)
    output=tree.nodes.get('Material Output')
    output.location=(1350,980)
    tree.links.new(sky,output.inputs['Surface'])
    tree.nodes.active=tree.nodes.get('Image Texture')
haze_nodes(mist,True)
haze_nodes(paint)
def aim(obj,position):
    obj.location=position
    obj.rotation_euler=(-Vector(position)).to_track_quat('-Z','Y').to_euler()
scene.world=bpy.data.worlds.new('High mountain air')
scene.world.color=(.31,.35,.44)
for loc,energy,size,color in [((-5,-4,12),1570,6,(1,.936,.863)),((6,5,9),712,9,(.79,.87,1))]:
    bpy.ops.object.light_add(type='AREA')
    light=bpy.context.object
    aim(light,loc)
    light.data.energy=energy
    light.data.color=color
    light.data.shape='DISK'
    light.data.size=size
bpy.ops.object.camera_add()
cam=bpy.context.object
scene.camera=cam
aim(cam,(4.8,-14,16.9))
cam.data.type='ORTHO'
cam.data.ortho_scale=22.6
scene.render.resolution_x=1728
scene.render.resolution_y=1056
scene.render.resolution_percentage=100
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.cycles.use_denoising=True
scene.view_settings.view_transform='Standard'
scene.render.filepath='//OilCourt.png'
scene.render.use_freestyle=True
fs=bpy.context.view_layer.freestyle_settings
ink=fs.linesets[0] if len(fs.linesets)>0 else fs.linesets.new("Porcelain outlines")
for kind in ('silhouette','border','crease','ridge_valley','suggestive_contour','material_boundary','contour','external_contour','edge_mark'):
    setattr(ink,'select_'+kind,kind in ('silhouette','contour','external_contour'))
if not ink.linestyle:ink.linestyle=bpy.data.linestyles.new('Stone ink')
ink.linestyle.thickness=1.02
ink.linestyle.color=(.034,.037,.058)
ink.linestyle.alpha=.47
# Open directly on the camera with the painted surfaces visible, even in Solid view.
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            view=area.spaces.active
            view.shading.color_type='TEXTURE'
            view.overlay.show_overlays=False
            view.region_3d.view_perspective='CAMERA'
            view.region_3d.view_camera_zoom=13
bpy.ops.wm.save_as_mainfile(filepath=str(out/'OilCourt.blend'))
bpy.ops.render.render(write_still=True)
