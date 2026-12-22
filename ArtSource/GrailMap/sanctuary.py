"""Rebuild the playable archipelago from the original layout with Blender 5.3.
blender -b --factory-startup --python-exit-code 1 -P sanctuary.py [-- proof]
Outputs are staged next to the editable source. Never writes to the Unity project.
"""
import bpy, bmesh, json, sys
from math import sin, cos, pi, tau, radians, ceil, hypot, atan2, sqrt
from mathutils import Vector, Matrix
from pathlib import Path
from random import Random

root=Path(__file__).resolve().parent
dest=root/'Sanctuary'
dest.mkdir(exist_ok=True)
grid=json.loads((root.parents[1]/'Assets/_HGW/Art/Locations/GrailMap/ExplorationGrid.json').read_text())
bpy.ops.wm.open_mainfile(filepath=str(root/'GrailMap.blend'))
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
C=bpy.data.collections
M=bpy.data.materials
O=bpy.data.objects
iv,wh,pl,sl,ink,gold,steel,blue='Alabaster Limestone Porcelain Moonstone Lapis Orichalcum SteelBlue MidnightSlate'.split()
jade='Celadon'
light='Starlight'
red='Garnet'
white='White Porcelain'
for name,h in [(jade,'558e99'),(light,'a9f2ec'),(red,'844255'),(white,'ffffff'),('Velvet','8195aa'),('Glacier','83cad1'),('MistGlass','b4e4e6'),('Vellum','edcf9a')]:
    mat=M.new(name)
    mat.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(h))+(1,)
    mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=mat.diffuse_color
for mat in M:
    if mat.name=='Sea' or not mat.node_tree: continue
    bs=mat.node_tree.nodes.get('Principled BSDF')
    if bs:
        bs.inputs['Roughness'].default_value=.84
        bs.inputs['Metallic'].default_value=0
        bs.inputs['Specular IOR Level'].default_value=.18
        if mat.name==light:
            bs.inputs['Emission Color'].default_value=mat.diffuse_color
            bs.inputs['Emission Strength'].default_value=.44

def rot(a): return Matrix.Rotation(a,4,'Z')
def pos(x=0,y=0,z=0): return Matrix.Translation((x,y,z))
def polar(r,a,z): return (r*cos(a),r*sin(a),z)
def circle(n,off=0): return [off+tau*i/n for i in range(n)]
def oval(n,w,d,z,x=0,y=0,a=0):return [(x+w*cos(t),y+d*sin(t),z) for t in circle(n,a)]
def rect(w,d,z,x,y,c):
    a=w/2; b=d/2; c=min(a*.85,b*.85,c)
    ring=[(-a+c,-b),(a-c,-b),(a,-b+c),(a,b-c),(a-c,b),(-a+c,b),(-a,b-c),(-a,-b+c)] if c else [(-a,-b),(a,-b),(a,b),(-a,b)]
    return [(x+i,y+j,z) for i,j in ring]

class Carving:
    def __init__(self):
        self.v=[]; self.f=[]; self.colors=[]
        self.frame=Matrix.Identity(4)

    def loft(self,col,rings,loop=False):
        base=len(self.v); n=len(rings[0])
        for ring in rings:
            assert len(ring)==n
            self.v.extend(self.frame@Vector(p) for p in ring)
        for j in range(len(rings) if loop else len(rings)-1):
            p=base+j*n; q=base+((j+1)%len(rings))*n
            for i in range(n):
                k=(i+1)%n
                self.f.append((p+i,p+k,q+k,q+i))
                self.colors.append(col if isinstance(col,str) else col[j%len(col)])
        if not loop:
            self.f.extend([tuple(range(base+n-1,base-1,-1)),tuple(range(len(self.v)-n,len(self.v)))])
            self.colors.extend([col,col] if isinstance(col,str) else [col[0],col[-1]])

    def block(self,m,x,y,z,w,d,h,cut=.009,bevel=0,top=1):
        b=min(bevel,h*.35,min(w,d)*.22)
        r=[(0,1),(h,top)] if not b else [(0,1-b*2/min(w,d)),(b,1),(h-b,top),(h,top-b*2/min(w,d))]
        self.loft(m,[rect(w*s,d*s,z+t,x,y,cut) for t,s in r])

    def turn(self,m,zr,n=16,x=0,y=0,flat=1,a=0,loop=False):
        self.loft(m,[oval(n,r,r*flat,z,x,y,a) for z,r in zr],loop)

    def ring(self,m,z,r,h,width,n=24,x=0,y=0,a=0):
        self.turn(m,[(z,r),(z+h,r),(z+h,r-width),(z,r-width)],n,x,y,1,a,True)

    def panel(self,m,x,y,z,poly,d):
        self.loft(m,[[(x+u,Y,z+v) for u,v in poly] for Y in (y+d/2,y-d/2)])

    def rod(self,m,p,q,r,s=None,n=7):
        p=Vector(p);q=Vector(q);v=q-p
        u=v.orthogonal().normalized(); w=v.normalized().cross(u)
        self.loft(m,[[a+(u*cos(t)+w*sin(t))*b for t in circle(n)] for a,b in [(p,r),(q,s if s!=None else r)]])

    def hoop(self,m,x,y,z,rx,rz,r,n=32):
        self.loft(m,[[(x+(rx+r*cos(u))*cos(t),y+r*sin(u),z+(rz+r*cos(u))*sin(t)) for u in circle(6)] for t in circle(n)],True)

    def arch(self,m,x,y,z,w,h,d):
        points=[(-w*.5,0),(w*.5,0),(w*.5,h-w*.71),(.43*w,h-w*.45),(.29*w,h-w*.24),(0,h),(-.29*w,h-w*.24),(-.43*w,h-w*.45),(-.5*w,h-w*.71)]
        self.panel(m,x,y,z,points,d)

    def lancet(self,x,y,z,w,h):
        self.arch(sl,x,y,z,w*1.18,h*1.065,.035)
        self.arch(ink,x,y-.019,z+.008,w,h,.021)
        for sign in [-1,1]:
            self.arch(steel,x+sign*w*.21,y-.031,z+.02,w*.32,h*.69,.009)
        self.block(wh,x,y-.032,z+.006,.014,.018,h*.76,.002)
        self.block(wh,x,y-.024,z-.012,w*1.34,.075,.035,.004)
        self.hoop(gold,x,y-.036,z+.8*h,w*.102,w*.102,.007,10)

    def rose(self,x,y,z,r,petals=8):
        self.rod(ink,(x,y,z),(x,y-.037,z),r,n=32)
        self.hoop(wh,x,y-.03,z,r,r,.018)
        self.hoop(gold,x,y-.045,z,r*.84,r*.84,.009)
        for t in circle(petals):
            self.hoop(sl,x+r*.525*sin(t),y-.044,z+r*.525*cos(t),r*.19,r*.19,.008,10)
        self.rod(gold,(x,y-.04,z),(x,y-.058,z),r*.23,n=8)
        self.rod(wh,(x,y-.058,z),(x,y-.078,z),r*.155,.005,8)

    def spire(self,x,y,z,r,h):
        self.turn(sl,[(z,r),(z+.04*h,r*1.04),(z+.07*h,r*1.04),(z+.1*h,r*.91)],8,x,y,a=pi/8)
        self.turn(blue,[(z+.096*h,r),(z+.22*h,r*.7),(z+.77*h,r*.135),(z+.88*h,r*.084)],8,x,y,a=pi/8)
        if r>.1:
            for a in circle(8,pi/8):
                for l,u,R,T in [(.1,.22,1,.7),(.22,.78,.7,.135)]:
                    self.rod(steel,(x+R*r*cos(a),y+R*r*sin(a),z+l*h),(x+T*r*cos(a),y+T*r*sin(a),z+u*h),r*.034,r*.018,5)
        self.turn(gold,[(z+.79*h,r*.07),(z+.859*h,r*.135),(z+h,r*.009)],8,x,y)

    def mesh(self,name,order=()):
        me=bpy.data.meshes.new(name)
        me.from_pydata(self.v,[],self.f)
        colors=list(dict.fromkeys(list(order)+self.colors))
        for color in colors: me.materials.append(M[color])
        me.polygons.foreach_set('material_index',[colors.index(c) for c in self.colors])
        bm=bmesh.new();bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        assert all(e.is_manifold for e in bm.edges),name
        bm.to_mesh(me);bm.free()
        me.update()
        assert not me.validate(),name
        return me

def chapel():
    c=Carving()
    # Projecting front stair, stepped foundations and polygonal choir.
    for i in range(4):
        c.block([sl,iv,pl,wh][i],0,-.075+.035*i,.035*i,1.055-.042*i,2.21-.12*i,.042,.082,.006)
    c.block(iv,0,.085,.14,.844,1.54,.661,.025)
    c.block(sl,0,.085,.745,.92,1.64,.076,.025,.012)
    c.block(wh,0,.085,.794,.968,1.688,.052,.016)
    for z,r,h,m in [(.085,.435,.103,sl),(.18,.398,.504,iv),(.67,.44,.053,wh)]:
        c.turn(m,[(z,r),(z+h,r)],8,0,.79,a=pi/8)
    c.turn(blue,[(.722,.46),(.783,.425),(1.19,.032)],8,0,.79,a=pi/8)
    for i in range(3):
        c.frame=pos(0,.79)@rot(pi/2+pi/4*(i+1))
        c.lancet(0,-.367,.247,.175,.36)
    c.frame=Matrix.Identity(4)
    c.panel(blue,0,.069,.843,[(-.511,0),(.511,0),(.035,.488),(-.035,.488)],1.725)
    c.block(gold,0,.069,1.328,.059,1.78,.027,.008)
    for s in [-1,1]:
        c.rod(sl,(s*.51,-.80,.85),(s*.51,.934,.85),.022)
        for i in range(6):
            y=-.738+i*.32
            c.rod(steel,(s*.503,y,.855),(s*.026,y,1.333),.011)
        c.frame=rot(s*pi/2)
        for i in range(3):
            u=s*(-.232+i*.412)
            c.block(iv,u,-.297,.935,.172,.192,.206,.006)
            c.panel(wh,u,-.299,1.137,[(-.091,0),(.091,0),(0,.10)],.198)
            c.panel(blue,u,-.305,1.124,[(-.116,0),(0,.14),(.116,0),(.083,0),(0,.1),(-.083,0)],.222)
            c.arch(ink,u,-.4,1.005,.097,.142,.016)
            c.block(gold,u,-.412,1.005,.01,.009,.124,.002)
            c.block(wh,u,-.409,.99,.18,.04,.024,.004)
        for i in range(4):
            c.lancet(s*(-.438+i*.334),-.425,.224,.198,.437)
        for i in range(5):
            u=s*(-.61+i*.334)
            c.block(sl,u,-.477,.104,.113,.167,.115,.011)
            c.block(wh,u,-.455,.217,.087,.172,.427,.009,top=.64)
            c.block(iv,u,-.446,.63,.099,.114,.071,.007,top=.52)
        c.frame=Matrix.Identity(4)
    # Portal tower with projecting archivolts, rose tracery and four corner finials.
    c.frame=pos(0,-.679)
    c.block(iv,0,0,.12,.64,.567,1.44,.04)
    for w,z,h,m in [(.69,1.103,.056,sl),(.72,1.157,.029,wh),(.677,1.53,.069,sl),(.732,1.595,.048,wh)]:
        c.block(m,0,0,z,w,w*.9,h,.033,.006)
    for x in [-.276,.276]:
        for y in [-.24,.24]:
            c.block(sl,x,y,.128,.143,.135,.149)
            c.block(wh,x,y,.276,.097,.101,1.3)
            c.spire(x,y,1.638,.068,.36)
    for i,(m,w,h) in enumerate([(sl,.414,.547),(wh,.36,.494),(ink,.307,.451),(blue,.247,.401)]):
        c.arch(m,0,-.299-i*.025,.138,w,h,.045)
    c.block(gold,0,-.405,.139,.012,.01,.354,.001)
    for s in [-1,1]:
        c.block(gold,s*.068,-.404,.31,.077,.012,.014,.002)
        c.rod(wh,(0,-.34,.736),(s*.259,-.34,.477),.023)
    c.rose(0,-.293,.889,.168)
    for i in range(4):
        c.frame=pos(0,-.679)@rot(i*pi/2)
        for x in [-.112,.112]: c.lancet(x,-(.283 if i%2==0 else .321),1.216,.133,.24)

    c.frame=Matrix.Identity(4)
    c.spire(0,-.679,1.635,.31,1.116)
    c.rod(gold,(-.101,-.679,2.795),(.101,-.679,2.795),.016)
    c.rod(gold,(0,-.679,2.688),(0,-.679,2.878),.016)
    return c

def tower():
    c=Carving()
    c.turn([sl,iv,wh,blue,gold,iv,sl,wh],[(0,.802),(.087,.802),(.118,.759),(.167,.746),(.196,.743),(.208,.742),(.271,.68),(.327,.65),(.347,.628)],16,a=pi/16)
    c.turn(blue,[(.343,.504),(.625,.471),(2.615,.342),(2.788,.391)],8,a=pi/8)
    for i,a in enumerate(circle(8)):
        c.frame=rot(a)
        c.panel(iv,0,-.405,.377,[(-.129,0),(.129,0),(.104,1.33),(0,1.79),(-.104,1.33)],.119)
        c.lancet(0,-.47,.57,.158,1.335)
        c.rod(wh,(.201,-.442,.388),(.142,-.342,2.765),.079,.041,6)
        c.rod(gold,(0,-.441,2.02),(0,-.35,2.635),.012)
        if i%2: continue
        c.block(sl,0,-.535,.311,.232,.287,.224,.035)
        c.block(wh,0,-.554,.515,.188,.248,.78,.024,top=.68)
        c.block(sl,0,-.553,1.28,.16,.165,.07,.02)
        c.spire(0,-.558,1.344,.093,.476)
        c.rod(iv,(0,-.578,1.153),(0,-.359,2.143),.084,.04)
    c.frame=Matrix.Identity(4)
    c.turn([sl,wh,blue,gold,iv,wh],[(2.56,.351),(2.706,.49),(2.758,.493),(2.791,.467),(2.815,.466),(3.383,.463),(3.423,.53)],8,a=pi/8)
    for i,a in enumerate(circle(8)):
        c.frame=rot(a)
        c.block(wh,.166,-.423,2.768,.048,.06,.616,.008)
        if i%2==0:
            c.rod(blue,(0,-.412,3.104),(0,-.473,3.104),.233,n=32)
            for r,m,d in [(.244,wh,.022),(.215,gold,.014),(.16,steel,.009)]:
                c.hoop(m,0,-.48,3.104,r,r,d,32)
            for u in circle(12):
                c.rod(wh,(.175*cos(u),-.484,3.104+.175*sin(u)),(.201*cos(u),-.484,3.104+.201*sin(u)),.009)
            for dx,dz in [(-.123,.074),(.106,.117)]:
                c.rod(gold,(0,-.496,3.104),(dx,-.496,3.104+dz),.018,.009)
            c.rod(wh,(0,-.489,3.104),(0,-.514,3.104),.031)
        else:
            c.lancet(0,-.431,2.901,.162,.377)
            c.spire(0,-.427,3.395,.086,.522)
    c.frame=Matrix.Identity(4)
    c.turn([blue,sl,wh],[(3.413,.526),(3.492,.471),(3.532,.43),(3.602,.335)],8,a=pi/8)
    c.spire(0,0,3.58,.275,1.37)
    for a in circle(2):
        c.frame=rot(a/2)
        c.hoop(gold,0,0,4.02,.426,.426,.016,48)
    return c

def grove(k):
    c=Carving()
    if k=='Garden':
        c.turn([sl,iv,wh,'Moss'],[(0,.407),(.025,.463),(.073,.463),(.094,.415),(.107,.391)],6,a=pi/6)
        rng=Random(31)
        for a in circle(8):
            x,y,z=polar(.314,a,.1)
            c.turn('Moonstone' if a>4 else 'Pine',[(z,.062),(z+.045,.071),(z+rng.uniform(.062,.127),.031)],6,x,y,.82,a)
    else:
        h,r,rows={'Juniper':(.5,.144,3),'Fir':(.662,.155,4),'Cypress':(.798,.133,5)}[k]
        rng=Random(rows)
        c.turn('Cedar',[(0,.035),(h*.55,.022)],7)
        for j in range(rows):
            t=j/(rows-1)
            z=h*(.162+.513*t)
            w=r*(1-.447*t)
            rings=[[],[],[],[]]
            for i,a in enumerate(circle(12,j*1.33)):
                R=w*(1 if i%2 else .747)*rng.uniform(.91,1.08)
                dz=h*(rng.uniform(-.045,.008) if i%2 else .026)
                for ring,(s,l) in zip(rings,[(.46,-.023),(1,0),(.63,.112),(.031,.325)]):
                    ring.append(polar(R*s,a,z+h*l+(dz if s>.2 else 0)))
            c.loft(['Fir','Pine' if j<rows-1 else 'Juniper','Juniper' if j<rows-1 else 'NewNeedles'],rings)
    return c

def make_span(a,b):
    c=Carving()
    x,y,z=a; X,Y,Z=b
    length=hypot(X-x,Y-y)-.83
    s=(Z-z)/length
    c.block(sl,0,0,-.127,length,.414,.127,.01)
    n=ceil(length/.22)
    for i in range(n):
        c.block(pl,((i+.5)/n-.5)*length,0,-.008,length/n-.006,.414,.032,.004,.004)
    for sign in [-1,1]:
        y=sign*.213
        c.block(steel,0,y,-.109,length,.035,.034)
        c.block(wh,0,y,.009,length,.061,.046)
        c.block(iv,0,y,.123,length,.047,.03,.005)
        count=ceil(length/.34)
        for j in range(count+1):
            x=length*(j/count-.5); end=j in [0,count]
            c.block(iv,x,y,-.061,.091,.084,.244 if end else .203,.009)
            if end:
                c.block(sl,x,y,.172,.117,.115,.053,.014)
                c.turn(gold,[(.224,.061),(.275,.009)],4,x,y,a=pi/4)
    n=max(1,ceil(length/1.23))
    for j in range(n):
        w=length/n
        cx=-length*.5+w*(j+.5)
        for k in range(10):
            a,b=[pi*(k+t)/10 for t in [.012,.988]]
            arc=[(cos(t)*w*.5,-.118-w*.427*(1-sin(t))) for t in (a,b)]
            c.panel(wh if k in [4,5] else sl,cx,0,0,arc+[(x*.83,z-.115) for x,z in reversed(arc)],.375)
    for v in c.v: v.z+=s*v.x
    for j in range(n+1):
        u=length*(j/n-.5)
        h=s*u-.118-.427*(length/n)
        floor=-1.62-.5*(z+Z)
        c.block(sl,u,0,floor,.224,.383,h-floor,.015)
        c.block(iv,u,0,h-.136,.267,.44,.14,.016)
        c.block(steel,u,0,h-.158,.271,.442,.038)
    return c

def artifact():
    c=Carving()
    c.turn([sl,wh,iv,blue,gold,wh,sl,blue],[(0,.397),(.033,.472),(.073,.474),(.112,.408),(.162,.397),(.181,.402),(.241,.371),(.262,.355),(.269,.354)],8,a=pi/8)
    c.ring(gold,.268,.315,.019,.018,32)
    for i,a in enumerate(circle(8,pi/8)):
        c.frame=rot(a)
        c.block(wh,0,-.338,.126,.076,.098,.202,.012,top=.79)
        c.spire(0,-.334,.316,.059,.219 if i%2==0 else .134)
    c.frame=Matrix.Identity(4)
    c.turn([iv,gold,sl,wh,gold],[(.261,.18),(.293,.143),(.315,.11),(.375,.091),(.429,.184),(.454,.188)],16)
    c.hoop(gold,0,.026,.749,.338,.338,.02,48)
    c.hoop(wh,0,.042,.749,.37,.37,.014,48)
    for a in circle(12):
        x=.35*cos(a);z=.749+.35*sin(a)
        c.rod(blue,(x,.054,z),(x,-.001,z),.029,.018,6)
    # Faceted lantern with alternating frost and celadon kites.
    c.turn([jade,light,jade],[(.454,.012),(.704,.155),(.768,.159),(1.028,.007)],8,a=pi/8)
    for j in range(8):
        c.colors[-10+j]=[jade,light,'Glacier','MistGlass'][j%4]
        c.colors[-26+j]=['Glacier',jade,'MistGlass',jade][j%4]
    for a in circle(4,pi/4):
        c.frame=rot(a)
        c.rod(wh,(0,-.106,.407),(0,-.159,.561),.024,.004)
    c.frame=Matrix.Identity(4)
    for s in [-1,1]:
        c.rod(gold,(s*.167,0,.431),(s*.204,0,.722),.029,.012)
        c.rod(wh,(s*.204,0,.722),(s*.182,0,.827),.014,.004)
    c.turn(gold,[(1.047,.007),(1.103,.044),(1.203,.002)],6)
    return c

def tome():
    c=Carving()
    c.turn([sl,wh,blue,gold],[(0,.306),(.046,.369),(.096,.351),(.127,.309),(.141,.314)],8,a=pi/8)
    c.turn([iv,sl,wh],[(.138,.245),(.193,.152),(.343,.125),(.395,.19)],8,a=pi/8)
    c.frame=pos(0,0,.477)@Matrix.Rotation(radians(23),4,'X')
    for s in [-1,1]:
        c.frame=pos(0,0,.477)@Matrix.Rotation(radians(23),4,'X')@Matrix.Rotation(-s*.227,4,'Y')
        c.block(blue,.17*s,0,-.047,.347,.457,.049,.025)
        c.block(gold,.167*s,0,-.001,.334,.444,.014,.01)
        c.block(wh,.166*s,0,.013,.312,.427,.042,.014)
        for j in range(5):
            c.block(steel,s*.17,.09-.054*j,.055,.175 if j in [0,4] else .225,.012,.006,.003)
        c.block(gold,.166*s,.152,.055,.151,.018,.007)
    c.frame=pos(0,0,.477)@Matrix.Rotation(radians(23),4,'X')
    c.block(red,.071,-.073,.082,.042,.377,.007,.005)
    c.rod(gold,(.071,-.253,.083),(.071,-.253,.026),.028,.002,4)
    return c

def effigy(kind):
    c=Carving()
    king=kind=='Crown'
    hero=kind=='Pilgrim'
    cloth='Velvet' if hero else red
    armor=wh if not king else sl
    enamel=light if hero else gold
    # Fluted cloak, splayed hem and plated boots
    for s in (-1,1):
        c.block(ink,.112*s,-.036,.001,.161,.251,.097,.054,.015)
        c.turn(armor,[(.069,.077),(.109,.099),(.234,.071),(.3,.095)],10,.113*s,0,1.07)
        c.turn(steel,[(.115,.098),(.143,.098)],10,.113*s)
    def cloak(z,r,depth):
        return [(sin(a)*r,cos(a)*depth+.066,z+.021*cos(6*a)) for a in [(-.54+i*.06)*pi for i in range(19)]]+[(sin(a)*r*.78,cos(a)*depth*.855+.066,z+.021*cos(6*a)) for a in [(.54-i*.06)*pi for i in range(19)]]
    c.loft([gold,cloth,cloth],[cloak(.084,.33,.275),cloak(.112,.328,.272),cloak(.252,.267,.244),cloak(.674,.2,.145)])
    c.turn([steel,armor,ink,gold,armor,wh],[(.216,.207),(.25,.213),(.398,.154),(.435,.157),(.454,.164),(.598,.229),(.693,.135)],12,flat=.86)
    for s in [-1,1]:
        c.rod(ink,(s*.18,0,.596),(s*.253,-.021,.367),.095,.064)
        c.rod(armor,(s*.251,-.022,.362),(s*.24,-.188,.453),.082,.063)
        c.rod(ink,(s*.24,-.164,.448),(s*.239,-.246,.49),.071,.063)
        c.turn([steel,gold,armor,armor],[(.532,.094),(.553,.128),(.579,.127),(.66,.09),(.68,.036)],10,s*.219,0)
        c.rod(gold,(0,-.184,.475),(s*.16,-.129,.604),.012)
    c.turn([cloth,cloth,gold],[(.62,.185),(.646,.241),(.701,.227),(.716,.217)],16,flat=.94)
    c.panel(gold,0,-.218,.622,[(-.059,0),(0,-.082),(.059,0),(0,.063)],.029)
    c.panel(jade,0,-.241,.622,[(-.039,0),(0,-.053),(.039,0),(0,.042)],.021)
    c.turn(ink,[(.693,.138),(.748,.196),(.85,.211),(.88,.142)],16,flat=.934)
    for s in [-1,1]:
        c.rod(enamel,(s*.073,-.192,.771),(s*.073,-.195,.835),.017,.021)
    if hero:
        # Sweep normal to the bend so the folded hood has no inverted faces.
        rings=[]
        for z,r,y,bend in [(.852,.239,0,0),(.877,.248,0,0),(.947,.223,.008,0),
                          (1.018,.153,.035,11),(1.074,.094,.115,36),(1.091,.057,.19,72),(1.057,.01,.273,113)]:
            frame=pos(0,y,z)@Matrix.Rotation(radians(-bend),4,'X')
            rings.append([frame@Vector(p) for p in oval(16,r,r*.974,0)])
        c.loft([gold,cloth,cloth,cloth,cloth,cloth],rings)
        c.rod(gold,(0,.273,1.06),(0,.273,1.026),.009)
        c.turn(gold,[(1.002,.002),(1.035,.029),(1.054,.013)],8,0,.273)
        for s in [-1,1]:
            c.rod(cloth,(s*.189,-.102,.868),(s*.189,-.121,.691),.072,.036)
            c.rod(steel,(0,-.249,.858),(s*.153,-.196,.876),.012)
        c.panel(gold,0,-.252,.912,[(0,.056),(-.034,0),(0,-.049),(.034,0)],.019)
        c.rod(gold,(.26,-.244,.029),(.26,-.244,.778),.022)
        c.hoop(gold,.26,-.244,.859,.08,.081,.014,20)
        c.turn(light,[(.779,.008),(.858,.041),(.939,.008)],6,.26,-.244)
    else:
        c.turn([steel,armor,steel,armor],[(.692,.132),(.761,.205),(.861,.205),(.929,.231),(1.04,.117)],12)
        c.arch(ink,0,-.193,.738,.26,.163,.031)
        for s in [-1,1]:
            c.rod(red,(s*.034,-.216,.792),(s*.12,-.212,.82),.014,.017)
            c.rod(armor,(s*.147,-.147,.853),(s*.119,-.179,.701),.048,.021)
        c.rod(gold,(0,-.224,.737),(0,-.224,.932),.015,.031)
        if king:
            c.turn([gold,red,gold],[(.86,.245),(.894,.243),(.952,.236),(.967,.243)],12)
            for j,a in enumerate(circle(10)):
                p=polar(.209,a,.948); q=polar(.273,a,1.221 if j%2 else 1.123)
                c.rod(gold,p,q,.073,.006,5)
                c.rod(wh,q,Vector(q)+Vector((0,0,.021)),.024,.008,6)
            c.rod(gold,(.246,-.248,.003),(.246,-.248,1.02),.021)
            c.turn([gold,red,gold],[(.904,.039),(.966,.098),(1.082,.089),(1.156,.012)],8,.246,-.248)
        else:
            for s in [-1,1]:
                c.rod(red,(s*.183,0,.916),(s*.298,.016,1.059),.084,.06)
                c.rod(steel,(s*.298,.016,1.059),(s*.311,.122,1.236),.061,.002)
                c.rod(steel,(s*.239,0,.601),(s*.371,.069,.769),.069,.003)
            c.rod(ink,(.233,-.236,.384),(.29,-.217,.667),.031)
            c.rod(gold,(.157,-.223,.671),(.412,-.223,.62),.027)
            c.rod(steel,(.29,-.217,.656),(.406,-.224,1.076),.08,.009,4)
    return c

def sword():
    c=Carving()
    # Origin on the common crossing; one finished relief is mirrored for the twin.
    c.loft(white,[[(w*x,d*y,z) for x,y in [(1,0),(.72,.68),(0,1),(-.72,.68),(-1,0),(-.72,-.68),(0,-1),(.72,-.68)]]
                 for z,w,d in [(-.287,.097,.044),(-.183,.118,.051),(-.141,.09,.045),(.393,.077,.039),(.51,.049,.026),(.69,.001,.001)]])
    c.turn(white,[(-.644,.017),(-.58,.074),(-.541,.049),(-.493,.041),(-.33,.043)],10)
    for i in range(5): c.turn(white,[(-.521+i*.042,.048),(-.51+i*.042,.047)],12)
    half=[(0,-.237),(.08,-.26),(.175,-.237),(.21,-.179),(.219,-.287),(.16,-.331),(.065,-.336),(0,-.357)]
    c.panel(white,0,0,0,half+[(-x,z) for x,z in half[-2:0:-1]],.074)
    for y in [-1,1]:
        c.rod(white,(0,y*.033,-.3),(0,y*.071,-.3),.119,.081,4)
        c.rod(white,(0,y*.07,-.3),(0,y*.105,-.3),.06,.006,4)
    return c

def pedestal():
    c=Carving()
    c.turn(white,[(0,.284),(.02,.329),(.061,.329),(.077,.308),(.079,.279),(.096,.279),(.112,.292),(.139,.251),(.148,.161)],24)
    c.ring(white,.142,.207,.023,.037)
    return c

def mesh_obj(name,data,coll):
    o=O.new(name,data)
    coll.objects.link(o)
    return o

def export(name,items):
    bpy.ops.object.select_all(action='DESELECT')
    for ob in items:ob.select_set(True)
    bpy.context.view_layer.objects.active=items[0]
    ok=bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},
        axis_forward='-Z',axis_up='Y',use_custom_props=True,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=False,bake_space_transform=True,use_triangles=True,mesh_smooth_type='OFF')
    assert 'FINISHED' in ok
    print(name,sum(len(o.data.loop_triangles) for o in items if o.type=='MESH'),'triangles')

def collection(name):
    coll=C.new(name);scene.collection.children.link(coll);return coll

def swap(ob,carving):
    old=ob.data
    name=old.name
    old.name='Original_'+name
    ob.data=carving.mesh(name,[m.name for m in old.materials])
    return ob.data

swap(O['AshAbbey'],chapel())
swap(O['ClockSpire'],tower())
trees={}
for ob in C['21_Gardens'].objects:
    if ob.type!='MESH':continue
    if ob.data not in trees:
        old=ob.data
        trees[old]=swap(ob,grove(old.name))
    else:ob.data=trees[ob.data]

# Same flat playable area and bottom pivot as the grid. Mill a narrow
# stepped lip on the pale stone and offset the submerged basalt facets.
tiles={}
for o in tuple(scene.objects):
    if not o.name.startswith('Hex_'): continue
    old=o.data
    if old in tiles:
        o.data=tiles[old];continue
    h=o['top_m']-o.location.z
    m=old.materials[0].name
    c=Carving()
    if m in ('Basalt','Shale'):
        rng=Random(old.name)
        loops=[]
        for z,r in [(0,.54),(h*.42,.559),(h*.77,.54),(h-.048,.564),(h,.516)]:
            loops.append([polar(r-rng.uniform(0,.021),a,z-(rng.uniform(0,.018) if z==h-.048 else 0)) for a in circle(6,pi/6)])
        c.loft(m,loops)
    else:
        c.turn(m,[(0,.547),(h-.116,.551),(h-.095,.5665),(h-.058,.5665),(h-.051,.56),(h-.043,.5665),(h-.017,.5665),(h-.004,.553),(h,.543)],6,a=pi/6)
    tiles[old]=swap(o,c)

def combine(name,objects,coll,order=()):
    form=Carving()
    for ob in objects:
        if ob.type!='MESH':continue
        i=len(form.v)
        form.v.extend(ob.matrix_world@v.co for v in ob.data.vertices)
        for f in ob.data.polygons:
            form.f.append(tuple(i+j for j in f.vertices))
            form.colors.append(ob.data.materials[f.material_index].name)
    return mesh_obj(name,form.mesh(name,order),coll)

# Preserve the old inactive shortcut batch for GameBoard prefab overrides.
bpy.context.view_layer.update()
temp=collection('Export batches')
static=[]
for group in list(C):
    if not group.name[:2].isdigit() or group.name.startswith('00'):continue
    if group.name[:2] in ('09','20','30','31'):static.extend(group.objects)
    else:
        # Keep original slot order, including the terrain material overrides in GameBoard.
        slots=list(dict.fromkeys(m.name for o in group.objects if o.type=='MESH' for m in o.data.materials))
        static.append(combine('Batch_'+group.name,group.objects,temp,slots))
export('GrailMap_Static',static)
for o in tuple(temp.objects):O.remove(o,do_unlink=True)

bridges=collection('Causeways')
def xyz(i):
    cell=grid['cells'][i]
    return cell['x'],cell['z'],cell['y']
for i,(j,k) in enumerate(grid['spans']):
    p,q=Vector(xyz(j)),Vector(xyz(k))
    ob=mesh_obj('Viaduct_%02d'%(i+1),make_span(p,q).mesh('Viaduct'),bridges)
    ob.location=(p+q)*.5;ob.rotation_euler.z=atan2(q.y-p.y,q.x-p.x)
bpy.context.view_layer.update()
batch=combine('Batch_Coast',bridges.objects,temp,[sl,pl,wh,steel,iv,gold])
export('CoastBridges',[batch])
O.remove(batch,do_unlink=True)
C.remove(temp)
C['22_Bridges'].hide_render=True
C['22_Bridges'].hide_viewport=True
C['09_Sea'].hide_render=True
C['09_Sea'].hide_viewport=True
actors=collection('Field pieces')
for name,form,location in [('Altar',artifact(),(-12,4.33013,0)),('Codex',tome(),O['Socket_Intel_1'].location),
        ('Pilgrim',effigy('Pilgrim'),xyz(grid['spawn'])),('Thorn',effigy('Thorn'),O['Socket_Mordred'].location),
        ('Crown',effigy('Crown'),O['Socket_Boss'].location)]:
    form.colors=['Vellum' if m==gold else m for m in form.colors]
    ob=mesh_obj(name,form.mesh(name),actors)
    export(name,[ob])
    ob.location=location
    if name=='Altar':ob.location=xyz(min(range(len(grid['cells'])),key=lambda j:(Vector(xyz(j))-Vector(location)).length))
    ob.rotation_euler.z=radians(13 if name!='Pilgrim' else -15)
a=mesh_obj('Dawn',sword().mesh('Dawn'),actors)
a.data.transform(Matrix.Rotation(radians(42),4,'Y'))
b=mesh_obj('Dusk',a.data.copy(),actors)
b.data.name='Dusk'
b.data.transform(Matrix.Diagonal((-1.,1.,1.,1.)))
b.data.flip_normals()
a.location.z=b.location.z=.644
base=mesh_obj('Seal',pedestal().mesh('Seal'),actors)
export('CrossedSwords',[a,b,base])
for obj in [a,b,base]:obj.location+=Vector(xyz(134))
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.update()
preview=O['ChallengeCamera'].copy()
preview.data=preview.data.copy()
preview.name='Abbey court'
C['00  |  Studio'].objects.link(preview)
preview.data.ortho_scale=6.85
preview.rotation_euler=(radians(59),0,radians(-3))
preview.location=Vector((-10.96,5.53,.88))+preview.rotation_euler.to_matrix()@Vector((0,0,14))
scene.camera=preview
scene.render.filepath='//AbbeyCourt.png'
scene.cycles.samples=16
bpy.ops.wm.save_as_mainfile(filepath=str(dest/'Sanctuary.blend'),compress=True)

if 'proof' in sys.argv:
    scene.render.resolution_x=1560
    scene.render.resolution_y=960
    scene.cycles.samples=12
    scene.cycles.device='CPU'
    bpy.ops.mesh.primitive_plane_add(size=120,location=(0,0,-1.72))
    bpy.context.object.data.materials.append(M[steel])
    bpy.ops.render.render(write_still=True)

