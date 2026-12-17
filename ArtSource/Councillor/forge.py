# Blender 5 / authored in metres, front is -Y. Each joint is a rigid mesh with a local pivot.
import bpy,math
from pathlib import Path
from mathutils import Vector as V, Matrix, Quaternion
from math import sin,cos,pi,tau
out=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
bpy.context.preferences.filepaths.save_version=0
palette=dict(Obsidian='20202a',Velvet='292833',Azure='353442',Enamel='d6d6de',Alloy='a9acbe',Brass='af7241',Gold='dfb377',Sun='f0ca93',Wine='822338',Silk='b62b46',Jet='171624',Hair='252433',Glint='504956',Skin='ffceb0',Shade='d89a84',Lip='774238',Ivory='fffaf4',Flux='22d9e6',Ice='abfcff',Blaze='f5b656',Abyss='18324a',Iris='0064a6',Lagoon='00d5f2')
mats={}
for name,h in palette.items():
    m=bpy.data.materials.new(name)
    c=tuple((v/255)**2.2 for v in bytes.fromhex(h))+(1,)
    m.diffuse_color=c
    p=m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value=c
    p.inputs['Roughness'].default_value=.82
    p.inputs['Specular IOR Level'].default_value=.19
    if name in ['Flux','Blaze','Ice']:
        p.inputs['Emission Color'].default_value=c
        p.inputs['Emission Strength'].default_value=.32
    mats[name]=m
pieces={}; pivots={}
def group(name,point):
    global key
    key=name; pieces.setdefault(key,[]);pivots[key]=V(point)
def mesh(c,v,f,b=0,smooth=False):
    m=bpy.data.meshes.new(key)
    m.from_pydata(v,[],f)
    m.materials.append(mats[c])
    o=bpy.data.objects.new(key,m);sc.collection.objects.link(o)
    pieces[key].append(o)
    for p in m.polygons:p.use_smooth=smooth
    if b:
        mod=o.modifiers.new('Polished','BEVEL');mod.width=b;mod.segments=3;mod.harden_normals=True
        o.modifiers.new('Normals','WEIGHTED_NORMAL')
    return o
def skin(c,rings,b=0,s=False):
    n=len(rings[0]);l=(len(rings)-1)*n
    f=[tuple(reversed(range(n))),tuple(range(l,l+n))]
    for j in range(0,l,n):
        for i in range(n):
            k=(i+1)%n;f.append((j+i,j+k,j+k+n,j+i+n))
    return mesh(c,sum(rings,[]),f,b,s)
def loft(c,rows,n=24,b=0,s=True):
    return skin(c,[[(x+w*cos(tau*i/n),y+d*sin(tau*i/n),z) for i in range(n)] for x,y,z,w,d in rows],b,s)
def egg(c,p,w,d,h,n=18):
    x,y,z=p
    return loft(c,[(x,y,z+h*sin(a),w*cos(a),d*cos(a)) for a in [-1.56,-1.32,-1,-.7,-.4,0,.4,.7,1,1.32,1.56]],n)
def tube(c,path,r,n=10,b=0,flat=1):
    pts=list(map(V,path)); rings=[]
    for i,p in enumerate(pts):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized()
        if not i: u=t.orthogonal().normalized()
        else:u=(u-t*u.dot(t)).normalized()
        v=t.cross(u)
        size=r[i] if type(r) in (list,tuple) else r
        rings.append([p+size*(cos(tau*j/n)*u+sin(tau*j/n)*v*flat) for j in range(n)])
    return skin(c,rings,b,n>10 and not b)
def line(c,a,d,r,t=None,n=16,b=0):
    return tube(c,[a,d],[r,r if t==None else t],n,b)
def panel(c,verts,depth=.03,b=.008,axis=(0,1,0)):
    pts=list(map(V,verts));vec=V(axis)*depth
    if (pts[1]-pts[0]).cross(pts[2]-pts[0]).dot(vec)<0:pts.reverse()
    return skin(c,[pts,[p+vec for p in pts]],b)
def gem(x,y,z,r,glow='Flux',aspect=1.36):
    for i,(c,w) in enumerate([('Brass',1.16),('Sun',1),('Obsidian',.82),(glow,.67)]):
        a=y-r*.12*i
        pts=[(x+w*r*dx,a,z+w*r*aspect*dz) for dx,dz in [(1,0),(0,1),(-1,0),(0,-1)]]
        mesh(c,pts+[(x,a-r*(.47 if i==3 else .14),z)],[(j,(j+1)%4,4) for j in range(4)]+[(3,2,1,0)])
def plate(c,x,y,z,w,d,h,k=.2,b=.012):
    pts=[(x+w*a,y-d,z+h*f) for a,f in [(-1+k,-1),(1-k,-1),(1,-1+k),(1,1-k),(1-k,1),(-1+k,1),(-1,1-k),(-1,-1+k)]]
    panel(c,pts,2*d,b)
def ribbon(c,rows,trim=None):
    rings=[]
    for x,y,z,w,slant in rows:
        rings.append([(x+w*t,y-.03*(1-t*t)+.022*sin(6*t),z+slant*t) for t in [-1,-.65,-.33,0,.33,.65,1]])
    f=[(i+j,i+j+1,i+j+8,i+j+7) for i in range(0,7*(len(rows)-1),7) for j in range(6)]
    o=mesh(c,sum(rings,[]),f,0,True)
    o.modifiers.new('Cloth','SOLIDIFY').thickness=.014
    if trim:
        for i in [0,-1]:tube(trim,[row[i] for row in rings],.009,8)

# Tailored waistcoat, gorget, two-tone mantle, split coat and satin sash
group('Chest',(0,0,1.55))
loft('Velvet',[(0,0,z,w,d) for z,w,d in [(1.31,.34,.234),(1.54,.302,.203),(1.73,.32,.219),(1.96,.39,.262),(2.18,.484,.304),(2.34,.501,.247),(2.44,.315,.192),(2.46,.14,.136)]],32)
loft('Skin',[(0,0,2.34,.15,.16),(0,.02,2.69,.143,.147)])
loft('Obsidian',[(0,0,2.35,.263,.19),(0,0,2.54,.196,.188)],24,.012,False)
line('Gold',(0,0,2.48),(0,0,2.505),.209,.203,28,.006)
for s in [-1,1]:
    def side(c,p,b=.01):panel(c,[(s*x,y,z) for x,y,z in p],.048,b)
    side('Ivory',[(.0,-.292,2.147),(.209,-.225,2.367),(.014,-.267,2.431)])
    side('Obsidian',[(.121,-.269,2.138),(.229,-.218,2.539),(.342,-.127,2.571),(.234,-.207,2.19)])
    tube('Gold',[(s*.145,-.296,1.615),(s*.169,-.285,1.976),(s*.346,-.218,2.198),(s*.295,-.24,2.336),(s*.245,-.195,2.571)],.014,12)
    tube('Alloy',[(0,-.279,1.939),(s*.15,-.268,1.831)],.022,8)
    side('Gold',[(.18,-.263,2.367),(.431,-.222,2.43),(.551,-.15,2.38),(.341,-.313,2.018)])
    side('Alloy',[(.203,-.286,2.37),(.425,-.247,2.412),(.517,-.19,2.373),(.34,-.336,2.069)])
    side('Enamel',[(.32,-.333,2.24),(.364,-.329,2.31),(.395,-.33,2.226),(.35,-.347,2.158)])
    # Flaring coat
    rows=[]
    for z,w,d,ang in [(1.574,.344,.265,.38),(1.298,.45,.337,.51),(.911,.592,.415,.629),(.503,.761,.497,.731)]:
        rows.append([(s*w*sin(a),-d*cos(a)+.027,z+.032*sin(2*a)) for a in [ang+(pi-ang)*j/23 for j in range(24)]])
    f=[(i+j,i+j+1,i+j+25,i+j+24) for i in [0,24,48] for j in range(23)]
    o=mesh('Velvet',sum(rows,[]),f,0,True);o.modifiers.new('Hem','SOLIDIFY').thickness=.03
    tube('Gold',[row[0] for row in rows],.021,12)
    tube('Gold',rows[-1],.024,12)
egg('Obsidian',(0,-.294,2.32),.078,.056,.066)
for i in [-1,0,1]:
    tube('Velvet',[(0,-.304,2.322),(i*.037,-.349,2.178),(i*.052,-.348,2.068+.023*abs(i))],[.028,.049,.041],12)
for i in range(3):
    loft(['Wine','Silk','Wine'][i],[(0,0,z,.336,.244) for z in [1.432+i*.062,1.52+i*.062]],28,.01,False)
gem(0,-.279,1.554,.111)
group('Scarf',(-.31,0,1.57))
ribbon('Silk',[(-.305,-.18,1.565,.061,0),(-.492,-.122,1.419,.125,.042),(-.668,.011,1.279,.098,.086),(-.862,.155,1.257,.066,.072),(-1.038,.244,1.074,.01,.027)],'Wine')
ribbon('Wine',[(-.317,-.174,1.56,.035,0),(-.459,-.154,1.303,.091,-.008),(-.527,-.003,1.111,.066,.036),(-.824,.178,.924,.01,.01)])
# The eyes follow the same curved surface as the cheeks. No intersecting eyeballs.
group('Head',(0,0,2.46))
from math import exp,sqrt
def shape(z):
    h=(z-2.963)/.478
    f=max(.00001,1-h*h)**.44
    return .437*f*(1-.12*max(0,-h)),.411*f,.016+.07*min(h,0)
def relief(x,z):
    return (.04*exp(-(x/.037)**2-((z-2.678)/.039)**2)
            +.016*exp(-(x/.041)**2-((z-2.721)/.098)**2)
            +.014*exp(-(x/.17)**2-((z-2.615)/.074)**2)
            -.013*exp(-((abs(x)-.164)/.115)**2-((z-2.802)/.061)**2))
def front(x,z):
    w,d,y=shape(z)
    return y-d*sqrt(max(.001,1-(x/w)**2))-relief(x,z)
rings=[]
for j in range(63):
    z=2.963+.47799*sin(pi*(j/62-.5));w,d,y=shape(z)
    rings.append([(w*sin(a),y-d*cos(a)-(relief(w*sin(a),z) if cos(a)>0 else 0),z) for a in [tau*i/104 for i in range(104)]])
skin('Skin',rings,0,True)
def strip(c,points,side,off):
    rows=[]
    for x,b,t in points:
        rows.append([(side*x,front(x,z)-off,z) for z in [b,(t+b)/2,t]])
    f=[]
    for i in range(len(rows)-1):
        for j in range(2):
            p=3*i+j
            quad=(p,p+3,p+4,p+1)
            f.append(quad if side>0 else quad[::-1])
    mesh(c,sum(rows,[]),f,0,True)
def lid(x):
    t=(x-.072)/.219
    a=max(0,4*t*(1-t))**.69
    return 2.779+.043*t-.059*a,2.779+.043*t+.019*a
for s in [-1,1]:
    egg('Skin',(s*.398,-.048,2.763),.105,.069,.126,24)
    egg('Shade',(s*.429,-.104,2.766),.05,.015,.069)
    egg('Skin',(s*.412,-.119,2.737),.038,.012,.042)
    xs=[.072+.219*i/36 for i in range(37)]
    strip('Ivory',[(x,*lid(x)) for x in xs],s,.004)
    for c,r,z0,k in [('Jet',.063,2.79,.007),('Iris',.053,2.787,.009),('Lagoon',.046,2.773,.011),('Jet',.029,2.792,.013)]:
        pts=[]
        for j in range(33):
            t=sin(pi*(j/32-.5));x=.171+t*r
            b,u=lid(x);h=r*sqrt(max(0,1-t*t))*1.1
            pts.append((x,max(b,z0-h),min(u,z0+h)))
        strip(c,pts,s,k)
    for x,z,r in [(.171+s*.021,2.791,.013),(.17-s*.029,2.755,.006)]:
        egg('Ivory',(s*x,front(x,z)-.015,z),r,.004,r,12)
    strip('Jet',[(x,lid(x)[1]-.004,lid(x)[1]+.004+.018*(1-((x-.245)/.19)**2)) for x in xs],s,.016)
    strip('Jet',[(x,lid(x)[0]-.002-(.009 if x>.239 else .002),lid(x)[0]+.002) for x in xs],s,.008)
    strip('Jet',[(.043,2.816,2.832),(.064,2.811,2.84),(.122,2.839,2.876),(.19,2.873,2.908),(.249,2.899,2.93),(.318,2.903,2.906)],s,.012)
    strip('Shade',[(x,lid(x)[1]+.026,lid(x)[1]+.03) for x in xs[9:-5]],s,.003)
mouth=[]
for j in range(31):
    t=j/15-1;x=.092*t;z=2.614+.012*t*t+.006*t**5
    mouth.append((x,front(x,z)-.002,z))
tube('Lip',mouth,[.003+.002*sin(pi*i/30) for i in range(31)],12)
# Soft sculpted clumps swept back from the part, continuous transported cross-sections
egg('Jet',(0,.1,3.084),.492,.438,.454,40)
egg('Jet',(0,.232,2.896),.424,.314,.344,32)
def tuft(path,r,color='Hair',thin=.7):
    a,b,c,d=map(V,path)
    pts=[];width=[]
    for j in range(17):
        t=j/16;q=1-t
        pts.append(q**3*a+3*q*q*t*b+3*q*t*t*c+t**3*d)
        width.append(r*(.34*q+sin(pi*t)**.81*(1-.43*t))+.001)
    tube(color,pts,width,14,0,thin)
for s in [-1,1]:
    def hair(path,r,c='Hair'):tuft([(s*x,y,z) for x,y,z in path],r,c)
    for j in range(5):
        y=-.235+j*.128
        hair([(.21,y,3.31),(.423,y-.108,3.188),(.484,y-.056,2.985),(.462-j*.017,y+.142,2.662-.019*j)],.105,'Jet')
    hair([(.183,-.258,3.202),(.401,-.322,3.169),(.405,-.228,2.927),(.34,-.236,2.725)],.092)
    for j in range(3):
        z=3.353-j*.134
        hair([(.119,-.21,z),(.422,-.271,z+.107),(.445,-.192,z-.264),(.616-j*.009,-.082,z-.121)],.128,'Hair' if j!=1 else 'Jet')
        hair([(.072,.132,z+.1),(.361,.175,z+.185),(.461,.218,z-.148),(.554,.284,z-.102)],.133)
    for j in range(3):
        hair([(.061,.137,3.463),(.18,.478,3.406-j*.091),(.39-j*.143,.586,2.978),(.34-j*.142,.369,2.517+j*.065)],.135)
tuft([(.053,-.39,3.038),(-.033,-.36,3.468),(-.269,-.201,3.457),(-.444,-.188,3.517)],.161)
tuft([(.056,-.366,3.065),(.054,-.295,3.471),(-.041,-.063,3.549),(-.193,-.063,3.614)],.122,'Jet')
tuft([(.049,-.392,3.054),(.119,-.428,3.364),(.246,-.354,3.403),(.392,-.226,3.353)],.112)
tuft([(.052,-.417,3.073),(-.152,-.424,3.446),(-.401,-.381,3.022),(-.563,-.26,3.184)],.129,'Jet')
tuft([(.05,-.414,3.057),(-.088,-.498,3.34),(-.246,-.417,3.054),(-.342,-.303,2.854)],.082)
tuft([(-.054,-.445,3.182),(-.204,-.483,3.106),(-.173,-.427,2.945),(-.119,-.428,2.88)],.043,'Jet')
tuft([(.058,-.407,3.071),(.256,-.439,3.32),(.27,-.307,3.082),(.438,-.29,2.948)],.102)
tuft([(.064,-.439,3.064),(.174,-.491,3.22),(.243,-.448,3.013),(.146,-.432,2.919)],.045,'Jet')
# Hinged legs, greaves and separate ankle plates
for s,L in [(-1,'R'),(1,'L')]:
    a=(s*.176,0,1.412);d=(s*.281,-.048-s*.124,.782);e=(s*.355,.005-s*.114,.218)
    group('Leg'+L,a)
    line('Obsidian',a,d,.187,.154,24)
    egg('Velvet',d,.157,.158,.16)
    line('Velvet',(s*.234,-.014-s*.084,1.168),(s*.258,-.029-s*.097,1.064),.186,.173,20,.012)
    line('Gold',(s*.252,-.029-s*.096,1.093),(s*.253,-.031-s*.098,1.071),.176,.177,24,.003)
    group('Boot'+L,d)
    line('Obsidian',e,d,.101,.107,24,.01)
    x,y,z=e
    line('Alloy',(x,y,.249),d,.146,.175,18,.017)
    line('Alloy',(s*.316,d[1],.61),(d[0],d[1],.821),.16,.172,18,.02)
    loft('Obsidian',[(x,y-.071,.035,.154,.265),(x,y-.085,.143,.16,.276),(x,y-.049,.224,.134,.214),(x,y,.292,.124,.147)],20,.011,False)
    loft('Brass',[(x,y-.079,.016,.158,.28),(x,y-.079,.054,.165,.279)],20,.006,False)
    egg('Obsidian',(x,y-.207,.126),.152,.166,.101)
    line('Gold',(x,y,.246),(x,y,.289),.157,.157,20,.006)

# Arms in a guarded pose, weapon gripped in right hand
for s,L in [(-1,'R'),(1,'L')]:
    a=(s*.501,0,2.276);d=(s*.668,.026,1.82);e=(s*.714,-.402,1.581)
    group('Arm'+L,a)
    egg('Velvet',a,.172,.176,.162)
    line('Obsidian',a,d,.179,.134,20,.013)
    line('Azure',(s*.585,.014,2.068),(s*.639,.014,1.921),.172,.155,16,.012)
    line('Gold',(s*.621,.014,1.978),(s*.631,.014,1.953),.168,.166,18,.005)
    group('Gauntlet'+L,d)
    egg('Obsidian',d,.139,.141,.136)
    v=V(e)-V(d)
    for c,j,k,r,t in [('Velvet',0,1,.128,.099),('Gold',.064,.154,.166,.187),('Alloy',.15,.568,.184,.151),('Enamel',.548,.761,.157,.131),('Brass',.746,.84,.129,.142),('Sun',.835,.888,.142,.146)]:
        line(c,V(d)+v*j,V(d)+v*k,r,t,12,.009)

    x,y,z=e
    egg('Obsidian',e,.132,.141,.141)
    for i in range(4):
        egg('Velvet',(x+.055*s,y-.091,z+.084-i*.054),.078,.076,.033,12)
        egg('Obsidian',(x+.108*s,y-.123,z+.084-i*.054),.037,.042,.023,12)
    tube('Jet',[(x-.086*s,y+.04,z+.062),(x-.115*s,y-.061,z+.069),(x-.084*s,y-.128,z+.014)],[.06,.059,.042],12)

def mantle(cannon):
    glow='Flux' if cannon else 'Blaze'
    for s,L in [(-1,'R'),(1,'L')]:
        group('Mantle'+L,(s*.5,0,2.276))
        for c,off,k in [('Gold',-.032,1),('Azure' if cannon else 'Alloy',0,1)]:
            loft(c,[(s*x,0,z+off,w*k,d*k) for x,z,w,d in [(.542,2.155,.259,.271),(.531,2.322,.241,.253),(.497,2.423,.179,.202),(.457,2.466,.074,.106)]],26,.012,True)
        group('Wing'+L,(s*.287,.19,2.34))
        for i in range(2):
            x=s*(.309+.091*i);y=.218+i*.107
            tip=V((x+s*(.47 if cannon else .026),y+(.51 if cannon else .159),2.62+(.226 if cannon else -.09)-.173*i))
            p=V((x,y,2.211))
            for c,r,j,k in [('Brass',.106,0,.81),('Azure',.102,.04,.95),('Gold',.061,.88,1)]:
                line(c,p.lerp(tip,j),p.lerp(tip,k),r,r*.59,6,.009)
            line(glow,p+V((0,-.087,.042)),tip+V((0,-.04,.012)),.038,.006,8)
    group('Reactor',(0,.251,2.236))
    for i,(c,r) in enumerate([('Brass',.233),('Alloy',.204),('Jet',.167),(glow,.131),('Ice',.073)]):
        line(c,(0,.246+i*.044,2.19),(0,.31+i*.044,2.19),r,r*.96,8,.008)

def relic(cannon):
    group('Relic',(-.714,-.402,1.581))
    # A fantastical crystal focus with two distinct silhouettes.
    if not cannon:
        x=-.714;y=-.402
        for c,j,k,r in [('Obsidian',.545,2.588,.061),('Brass',.472,.701,.078),('Gold',.638,.688,.095),('Alloy',.798,1.317,.062),('Gold',1.364,1.424,.081),('Gold',1.737,1.809,.081),('Azure',1.801,2.268,.076),('Brass',2.098,2.326,.123),('Sun',2.161,2.218,.141)]:
            line(c,(x,y,j),(x,y,k),r,r,12,.006)
        for j in range(7):
            line('Velvet',(x,y,.79+.078*j),(x,y,.848+.078*j),.066,.067,12,.006)
        egg('Blaze',(x,y,.495),.069,.072,.096)
        for c,w,d,h in [('Alloy',.294,.338,.288),('Azure',.303,.318,.266),('Obsidian',.318,.265,.209)]:
            plate(c,x,y,2.528,w,d,h,.25,.017)
        for s in [-1,1]:
            for c,off,w,d,h in [('Gold',.276,.046,.364,.296),('Alloy',.368,.062,.376,.307),('Enamel',.451,.049,.393,.319),('Brass',.523,.03,.35,.279),('Blaze',.559,.014,.309,.237)]:
                plate(c,x+s*off,y,2.526,w,d,h,.23,.011)
            for z in [2.338,2.703]:
                line('Sun',(x+s*.371,y-.386,z),(x+s*.371,y-.408,z),.032,n=8)
            tube('Blaze',[(x+s*.036,y-.333,2.768),(x+s*.221,y-.339,2.724),(x+s*.223,y-.337,2.592)],.019)
        gem(x,y-.361,2.521,.16,'Gold',1.03)
        for c,r,z in [('Brass',.225,2.814),('Jet',.186,2.84),('Blaze',.131,2.86)]:
            line(c,(x,y,z),(x,y,z+.032),r,n=8,b=.006)
    else:
        x=-.714;z=1.733
        for c,a,t,r,w in [('Alloy',.034,-.127,.162,.23),('Azure',-.118,-.719,.232,.303),('Gold',-.72,-.801,.307,.297),('Jet',-.802,-1.199,.286,.236),('Alloy',-1.144,-1.372,.247,.287),('Gold',-1.368,-1.43,.287,.267),('Abyss',-1.429,-1.451,.224,.224),('Flux',-1.45,-1.468,.155,.153),('Ice',-1.468,-1.477,.079,.078)]:
            line(c,(x,a,z),(x,t,z),r,w,12,.007)
        for j in range(5):
            line('Flux',(x,-.842-.063*j,z),(x,-.863-.063*j,z),.29-.008*j,n=16)
        for i in range(4):
            a=tau*(i+.5)/4
            def at(y,r):return (x+r*cos(a),y,z+r*sin(a))
            for c,r,t,k in [('Brass',.26,.334,.117),('Enamel',.29,.352,.101),('Azure',.345,.4,.074),('Flux',.402,.431,.033)]:
                tube(c,[at(-.247,r*.63),at(-.613,r),at(-1.226,t),at(-1.594,t*.72)],[k*.51,k,k*.75,k*.045],6,.006)
        gem(x,-.653,1.981,.108)
        for s in [-1,1]:
            line('Gold',(x+s*.23,-.539,z),(x+s*.306,-.539,z),.129,n=8)
            line('Flux',(x+s*.307,-.539,z),(x+s*.321,-.539,z),.095,n=8)

# Collapse the decorative shells to one render mesh at each articulation.
def join():
    bpy.ops.object.select_all(action='DESELECT')
    result={}
    for key,objs in pieces.items():
        for o in objs:o.select_set(True)
        bpy.context.view_layer.objects.active=objs[0]
        bpy.ops.object.convert(target='MESH')
        bpy.ops.object.join()
        o=bpy.context.object
        o.data.transform(Matrix.Translation(-pivots[key]))
        o.location=pivots[key]
        o.name=key;o.data.name=key
        o.select_set(False)
        result[key]=o
    pieces.clear()
    return result
base=join()
dest=out.parents[1]/'Assets/_HGW/Resources/IslandPieces'
allsets=[]
for cannon in (False,True):
    name='CouncilCannon' if cannon else 'CouncilHammer'
    mantle(cannon);relic(cannon)
    model=join()
    for k,o in base.items():
        obj=o.copy();sc.collection.objects.link(obj);model[k]=obj
    # Export independent meshes with clean origins. Runtime rigs are built in Unity.
    # Bake the enamel palette per corner. Alpha stores the finish, not opacity.
    export=[]
    for k,o in model.items():
        o.name=name+'_'+k
        tmp=o.copy();tmp.data=o.data.copy();sc.collection.objects.link(tmp)
        o.name='Studio_'+name+'_'+k;tmp.name=name+'_'+k
        m=tmp.data
        colors=m.color_attributes.new(name='Finish',type='BYTE_COLOR',domain='CORNER')
        for p in m.polygons:
            tag=m.materials[p.material_index].name
            a=1 if tag in ('Blaze','Ice','Flux') else .68 if tag in ('Gold','Brass','Sun','Enamel','Alloy','Azure') else .08
            rgba=tuple(mats[tag].diffuse_color[:3])+(a,)
            for idx in p.loop_indices: colors.data[idx].color=rgba
        m.materials.clear();m.materials.append(mats['Enamel'])
        tmp.select_set(True);export.append(tmp)
    bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,colors_type="SRGB")
    bpy.ops.object.select_all(action='DESELECT')
    for tmp in export:bpy.data.objects.remove(tmp,do_unlink=True)
    allsets.append(model)
for o in base.values():bpy.data.objects.remove(o,do_unlink=True)
for i,model in enumerate(allsets):
    root=bpy.data.objects.new(['Hammer','Cannon'][i],None);sc.collection.objects.link(root)
    for k,o in model.items():o.parent=root
    for k in ['WingR','WingL','Scarf','Head','Reactor','MantleR','MantleL','ArmR','ArmL','GauntletR','GauntletL','Relic']:
        o=model[k];p=model['GauntletR' if k=='Relic' else 'Arm'+k[-1] if k.startswith('Gauntlet') else 'Chest']
        o.parent=p;o.location=pivots[k]-pivots[next(key for key,v in model.items() if v==p)]
    root.location.x=-1.44 if i==0 else 1.49
    root.rotation_euler.z=.37 if not i else -.59
    model['Head'].rotation_euler.z=-.24 if not i else .43
    if not i:model['Relic'].rotation_euler.y=-.57
    else:model['ArmR'].rotation_euler.x=-.26
sc.world=bpy.data.worlds.new('Ink');sc.world.color=(.52,.55,.62);sc.world.use_nodes=True;sc.world.node_tree.nodes["Background"].inputs["Color"].default_value=(.43,.46,.55,1)
def light(p,energy,size,color):
    bpy.ops.object.light_add(type='AREA',location=p)
    o=bpy.context.object;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.data.color=color
    o.rotation_euler=(V((0,0,1.7))-o.location).to_track_quat('-Z','Y').to_euler()
for p,e,s,c in [((-3,-4,6),560,4,(1,.84,.72)),((4,-3,4),455,4,(.64,.8,1)),((0,2,5),960,3,(.52,.82,1))]:light(p,e,s,c)
bpy.ops.mesh.primitive_plane_add(size=200);bpy.context.object.data.materials.append(mats['Alloy'])
for x in [-1.44,1.49]:
    bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=1.29,depth=.076,location=(x,0,-.025))
    bpy.context.object.data.materials.append(mats['Obsidian'])
    for r in (1.15,1.21):
        bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=.008,major_segments=96,minor_segments=5,location=(x,0,.014))
        bpy.context.object.data.materials.append(mats['Gold' if x<0 else 'Flux'])
bpy.ops.object.camera_add(location=(-.37,-14,4.3))
sc.camera=bpy.context.object
sc.camera.rotation_euler=(V((-.29,0,1.69))-sc.camera.location).to_track_quat('-Z','Y').to_euler()
sc.camera.data.type='ORTHO';sc.camera.data.ortho_scale=6.74
sc.render.engine='CYCLES';sc.cycles.samples=7;sc.cycles.use_denoising=True
sc.render.resolution_x=1536;sc.render.resolution_y=990
sc.render.filepath='//TwinForms.png'
bpy.ops.wm.save_as_mainfile(filepath=str(out/'TwinForms.blend'))
import sys
if 'portrait' not in sys.argv:bpy.ops.render.render(write_still=True)
for i,model in enumerate(allsets):
    root=model['Chest'].parent
    root.location.x=-.655+i*1.31;root.rotation_euler.z=0 if not i else -.86
    model['Head'].rotation_euler.z=0
    model['Relic'].hide_render=True
sc.camera.location=(0,-8,3.031)
sc.camera.rotation_euler=(pi/2,0,0)
sc.camera.data.ortho_scale=2.64
sc.render.resolution_x=1250;sc.render.resolution_y=638
sc.render.filepath='//Faces.png'
bpy.ops.render.render(write_still=True)