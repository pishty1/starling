"""Build in Blender 3.4. Unity metres, seated eyes at +/- .50 m. See README for export."""
from pathlib import Path
from math import sin,cos,pi,tau,radians,sqrt
from random import Random
import zipfile
import bpy,bmesh
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
mat=bpy.data.materials.new("Enamel")
mat.use_nodes=True
tree=mat.node_tree
tree.links.new(tree.nodes.new("ShaderNodeVertexColor").outputs[0],tree.nodes['Principled BSDF'].inputs[0])
rand=Random(76)
ink,navy,teal,cream,copper,brass,leather=0x151624,0x263045,0x38727A,0xF3D8AF,0xB26840,0xE1AE69,0x924532
# Paint alpha encodes the finish. These layers are decoupled from baked occlusion.
paint,metal,wood,cloth,bulb,led=1,.82,.63,.43,.21,.02
def frame(p=(0,0,0),pitch=0,yaw=0,roll=0):
    global origin,rot
    origin=Vector(p)
    rot=Matrix.Rotation(radians(yaw),3,'Y')@Matrix.Rotation(radians(pitch),3,'X')@Matrix.Rotation(radians(roll),3,'Z')
def scene(name):
    global group
    group=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(group)
    frame()
def pt(p):
    x,y,z=origin+rot@Vector(p)
    return (-x,-z,y)
def mesh(name,pts,faces,col,finish=paint,b=0,rounding=False):
    m=bpy.data.meshes.new(name)
    m.from_pydata([pt(p) for p in pts],[],faces)
    bm=bmesh.new()
    bm.from_mesh(m)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    if b:
        bmesh.ops.bevel(bm,geom=list(bm.edges),offset=b,profile=.51,segments=5 if b>.02 else 3,affect='EDGES',clamp_overlap=True)
    bm.to_mesh(m)
    bm.free()
    m.update()
    o=bpy.data.objects.new(name,m)
    group.objects.link(o)
    m.materials.append(mat)
    if rounding or b>=.016:
        for f in m.polygons:f.use_smooth=True
    attr=m.color_attributes.new(name='Paint',type='BYTE_COLOR',domain='CORNER')
    rgba=tuple((col>>k&255)/255 for k in [16,8,0])+(finish,)
    for d in attr.data:d.color_srgb=rgba
    return o
def box(name,p,size,c,b=0,f=paint):
    pts=[(p[0]+x*size[0]/2,p[1]+y*size[1]/2,p[2]+z*size[2]/2) for z in [-1,1] for y in [-1,1] for x in [-1,1]]
    mesh(name,pts,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],c,f,b)
def bridge(n,rows):
    return [(i+j,i+(j+1)%n,i+n+(j+1)%n,i+n+j) for i in range(0,n*(rows-1),n) for j in range(n)]
def rod(a,b,r,c,f=paint,n=12):
    a,b=Vector(a),Vector(b)
    axis=(b-a).normalized()
    u=axis.orthogonal().normalized()*r
    v=axis.cross(u)
    pts=[p+u*cos(tau*i/n)+v*sin(tau*i/n) for p in (a,b) for i in range(n)]
    mesh("Tubing",pts,bridge(n,2)+[tuple(range(n)),tuple(range(n,2*n))],c,f)
def lathe(name,x,z,rows,c,f=paint,n=32,smooth=False):
    pts=[(x+r*cos(tau*i/n),y,z+r*sin(tau*i/n)) for y,r in rows for i in range(n)]
    mesh(name,pts,bridge(n,len(rows)),c,f,rounding=smooth)
def orb(p,r,c,f=paint,n=12):
    rows=[(p[1]+r*sin(i*pi/8),r*max(.005,cos(i*pi/8))) for i in range(-4,5)]
    lathe("Glass",p[0],p[2],rows,c,f,n,True)
def wire(points,r,c,f=paint):
    for a,b in zip(points,points[1:]):rod(a,b,r,c,f,7)

# The station kit uses one indexed palette texture. Split at each swatch,
# then give the chair chassis, deck plates and instrument housings new finishes.
station=zipfile.ZipFile(root/'ArtSource/kenney_space-station-kit.zip')
def fitting(name,p,scale,palette):
    vertices=[]; slots=[]; groups={}
    for line in station.read('Models/OBJ format/'+name+'.obj').decode().splitlines():
        b=line.split()
        if not b:continue
        if b[0]=='v':vertices.append(tuple(p[k]+float(b[k+1])*scale[k] for k in range(3)))
        if b[0]=='vt':slots.append(int(float(b[1])*16))
        if b[0]=='f':
            slot=slots[int(b[1].split('/')[1])-1]
            groups.setdefault(slot,[]).append(tuple(int(i.split('/')[0])-1 for i in b[1:]))
    for slot,faces in groups.items():
        ids=sorted(set(i for face in faces for i in face))
        lookup={v:i for i,v in enumerate(ids)}
        mesh(name,[vertices[i] for i in ids],[tuple(lookup[i] for i in face) for face in faces],*palette[slot])
hide=.325
scene("Cabin")
# Thermal hull, panoramic observation port and its layered pressure seal.
box("Deck",(0,-1.17,-.67),(2.78,.14,3.95),navy)
box("Headliner",(0,.843,-.69),(2.78,.16,3.98),0x713933,.06,cloth)
# The forward pressure vessel uses a single elliptic wrap from one aft
# pillar to the other. No mullion crosses either pilot's forward view.
def sweep(name,stations,profile,project,c,f=paint,smooth=False):
    n=len(profile)
    pts=[project(station,a,b) for station in stations for a,b in profile]
    faces=bridge(n,len(stations))+[tuple(range(n)),tuple(range(len(pts)-n,len(pts)))]
    mesh(name,pts,faces,c,f,rounding=smooth)
def rect(a,b,w,h):
    return [(a,b),(a+w,b),(a+w,b+h),(a,b+h)]
def visor(angle,d,h):
    a=max(-pi/2,min(pi/2,angle))
    return ((1.32+d)*sin(a),.565-.164*sin(a)**2+h,.45+(.73+d)*cos(a)-max(0,abs(angle)-pi/2))
angles=[-pi/2-1.53]+[pi*(j/64-.5) for j in range(65)]+[pi/2+1.53]
def rail(name,profile,c,f=paint):
    sweep(name,angles,profile,visor,c,f)
rail("Canopy seal",[(-.084,.028),(-.058,0),(.041,0),(.06,.064),(.06,.165),(-.084,.165)],ink)
rail("Vault",[(-.225,.14),(-.155,.045),(-.056,.021),(.072,.117),(.072,.52),(-.245,.52)],navy)
rail("Champagne sill",rect(-.151,.038,.08,.022),brass,metal)
rail("Cabin arch",[(-.239,.145),(-.222,.103),(-.166,.064),(-.112,.041),(-.102,.147),(-.15,.21),(-.21,.21)],0x995536,wood)
rail("Cove",rect(-.229,.101,.022,.022),0xFFBE70,bulb)
rail("Headliner welt",rect(-.254,.161,.043,.074),0xA77752,metal)
rail("Roof seal",rect(-.266,.21,.064,.19),teal)
# Inset warm reading lamps in short machined overhead sections.
for j in range(-7,8):
    a=j*.193
    def lamp(name,d,h,w,t,length,c,f):
        span=[a+length*(i/8-.5) for i in range(9)]
        sweep(name,span,rect(d,h,w,t),visor,c,f)
    lamp("Light socket",-.126,.012,.077,.037,.184,0x55505D,metal)
    lamp("Rubber gasket",-.132,.006,.071,.038,.15,ink,paint)
    lamp("Diffuser",-.136,.002,.043,.028,.105,0xFFDC8F,bulb)
    for k in [-1,1]:
        start=visor(a+k*.081,-.128,.024)
        stop=visor(a+k*.081,-.134,.024)
        rod(start,stop,.005,brass,metal,8)
# Aft-facing struts terminate the glass behind the seats, leaving the
# forward arc completely clear through the side windows.
for s in [-1,1]:
    frame((1.31*s,.02,-.79),-13)
    for x,w,c,fin in [(0,.177,navy,paint),(-.056,.122,0xA6674D,wood),(-.099,.056,brass,metal)]:
        box("Aft stanchion",(x*s,0,0),(w,1.29,.129),c,.025,fin)
    box("Aft light",(-.133*s,0,0),(.016,.582,.032),0xFFD786,.008,bulb)
    frame((s*1.32,.04,0),0,90*s)
    box("Side return",(s*.31,-.50,0),(1.67,.233,.19),navy,.041)
    box("Window seal",(s*.31,-.416,-.021),(1.68,.036,.073),brass,.017,metal)
    box("Shelf",(s*.542,-.50,-.10),(1.264,.095,.34),0xB57248,.025,wood)
    box("Keel",(0,-.88,0),(2.45,.73,.2),navy,.04)
    box("Duct",(s*.485,.645,0),(1.49,.32,.25),cream,.065)
    for j in range(17):
        box("Heat sink",(s*(-.12+j*.061),.615,-.13),(.026,.13,.024),navy,.01)
    rod((s*(-.20),.54,-.26),(s*1.1,.54,-.26),.025,copper,metal,20)
    box("Reading strip",(s*.48,.48,-.1),(1.1,.024,.045),0xFFBF70,.01,bulb)
    for j in range(5):
        box("Locker",(-.89+j*.44,-.83,-.115),(.43,.48,.092),teal,.024)
        box("Catch",(-.89+j*.44,-.68,-.175),(.13,.034,.034),brass,.009,metal)
    frame()
    box("Aft wall",(1.32*s,-.16,-1.78),(.22,2.08,1.6),navy,.046)
    for i in range(5):
        box("Ceiling pad",(s*.35,.757,.8-.64*i),(.69,.12,.615),0x925144,.056,cloth)
    rod((s*.72,.69,.89),(s*.72,.69,-2.4),.025,brass,metal)
    for j in range(3):
        box("Carpet",(.46*s,-1.086,-.62-j*.27),(.8,.017,.24),0x924232,.008,cloth)
    for z in [-.24,.56]:
        fitting('floor-panel',(.50*s,-1.158,z),(.8,.25,.795),{3:(navy,metal),5:(brass,metal)})
    # Each chair has a metal carriage, a sprung back, head cushion and leather welts.
    x=.50*s
    accent=0xCE6741 if s<0 else 0x458389
    piping=0xF8C883 if s<0 else 0x9BE3D0
    frame((x,-1.076,-.05))
    for a in [-1,1]:
        box("Track",(a*.16,.022,0),(.077,.045,.72),ink,.017)
        box("Track inlay",(a*.16,.045,0),(.032,.007,.68),brass,.003,metal)
    lathe("Swivel",0,0,[(.036,.26),(.091,.26),(.12,.224),(.122,.156),(.18,.155)],navy,metal)
    lathe("Bearing",0,0,[(.08,.261),(.092,.261)],brass,metal)
    fitting('chair-armrest-headrest',(0,.103,-.09),(1.55,1.13,1.64),{3:(0xD4BA94,metal),5:(navy,paint)})
    box("Sitting bolster",(0,.44,.062),(.47,.119,.50),accent,.059,hide)
    for k in range(-2,3):
        box("Quilting",(.082*k,.497,.077),(.081,.042,.405),accent,.020,cloth)
    for a in [-1,1]:
        box("Padded arm",(a*.317,.57,.052),(.141,.091,.512),accent,.045,hide)
        box("Arm welt",(a*.317,.543,.052),(.122,.012,.47),piping,.006)
        box("End cap",(a*.317,.473,.204),(.107,.052,.014),brass,.006,metal)
    frame((x,-.353,-.198),-11)
    box("Seat shell",(0,0,-.037),(.542,.575,.165),navy,.065)
    box("Shell edging",(0,-.002,-.107),(.51,.552,.095),brass,.046,metal)
    box("Outer case",(0,-.014,-.122),(.468,.494,.099),navy,.049)
    for j in range(5):
        box("Seat vent",(0,.095+j*.02,-.171),(.26,.009,.009),0x8A714D,.004,metal)
    box("Magazine pocket",(0,-.098,-.178),(.412,.237,.092),accent,.044,hide)
    box("Pocket seam",(0,.001,-.217),(.39,.012,.025),piping,.006)
    for a in [-1,1]:
        box("Side pillow",(a*.214,.008,.059),(.123,.491,.142),accent,.059,hide)
        box("Seat piping",(a*.163,.011,.102),(.011,.448,.021),piping,.005)
    for k in range(6):
        box("Channel cushion",(0,-.169+.074*k,.048),(.344,.074,.125),accent,.035,cloth)
    box("Lumbar roll",(0,-.186,.092),(.416,.13,.106),accent,.06,hide)
    frame((x,-.199,-.325),-7)
    box("Neck support",(0,0,-.017),(.418,.244,.17),accent,.072)
    box("Headrest back",(0,.005,-.089),(.337,.16,.062),navy,.031)
    for a in [-1,1]:
        rod((0,-.026,-.123),(a*.064,.023,-.123),.006,piping)
    orb((0,.004,-.124),.012,brass,metal)
    box("Headrest trim",(0,0,.016),(.428,.236,.092),piping,.045)
    box("Headrest",(0,0,.05),(.426,.234,.143),accent,.071,hide)
    box("Headrest cover",(0,.022,.085),(.266,.171,.086),0xFFE5B8,.041,cloth)
    for side in [-1,1]:
        box("Headrest seam",(side*.094,.026,.128),(.004,.095,.004),piping,.002)
        box("Tilt",(side*.096,-.127,0),(.022,.12,.031),brass,.011,metal)
    box("Airline ribbon",(0,.013,.13),(.22,.009,.004),accent,.002)
    for a in [-1,1]:
        rod((0,-.012,.132),(a*.065,.04,.132),.007,accent)
    orb((0,.016,.134),.012,brass,metal)
frame()
box("Bunk base",(0,-.912,-2.06),(2.5,.41,1.08),teal,.04)
box("Bunk",(0,-.64,-2.06),(2.49,.19,.98),cream,.08,cloth)
box("Pillow",(.857,-.48,-2.034),(.54,.21,.83),cream,.097,cloth)
box("Quilt",(-.31,-.51,-2.023),(1.80,.21,1.022),0xC1623B,.102,cloth)
for i in range(7):
    box("Quilted seam",(-1.098+i*.231,-.50,-2.017),(.22,.217,1.034),0xB15037 if i%2 else 0xD17843,.096,cloth)
box("Folded throw",(.397,-.49,-2.02),(.22,.24,1.06),0x548889,.086,cloth)
# Real opening in the rear pressure wall, with nested rounded seals.
for y,h in [(-.76,.94),(.77,.38)]:
    box("Aft beam",(0,y,-2.58),(2.8,h,.18),0x99654D,.018,wood)
for side in [-1,1]:
    box("Aft post",(1.23*side,.145,-2.58),(.36,.92,.18),0x99654D,.017,wood)
    box("Bunk light",(1.14*side,.13,-2.46),(.021,.51,.036),0xFFC481,.01,bulb)
# Matched cross-sections connect a square outside edge to a radiused aperture.
def aft_ring(name,outer,inner,z,depth,col,finish):
    def rim(d,r,q):
        return [(sx*(1.06-d-r)+r*cos(a),.145+sy*(.445-d-r)+r*sin(a),q)
            for k,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)])
            for j in range(11) for a in [(k+j/10)*pi/2]]
    pts=rim(*outer,z)+rim(*inner,z)+rim(*inner,z-depth)+rim(*outer,z-depth)
    mesh(name,pts,bridge(44,4)+[(132+i,132+(i+1)%44,(i+1)%44,i) for i in range(44)],col,finish,.003)
aft_ring("Pressure frame",(-.03,.02),(.063,.154),-2.449,.206,navy,paint)
aft_ring("Champagne trim",(.002,.183),(.024,.17),-2.439,.025,brass,metal)
aft_ring("Seal",(.056,.154),(.088,.137),-2.454,.159,ink,paint)
aft_ring("Edge light",(.071,.148),(.077,.142),-2.446,.02,0x9ADDDE,led)
for side in [-1,1]:
    for j in range(11):
        x=(j-5)*.168
        rod((x,.145+side*.403,-2.451),(x,.145+side*.403,-2.444),.009,brass,metal,12)
box("Aft ledge",(0,-.293,-2.392),(2.32,.052,.239),copper,.022,wood)
# Relocate the books to the port wall, leaving the bunk and view clear.
frame((-1.19,.07,-1.76),0,90)
for j in range(2):
    box("Library",(0,-.29+.342*j,.13),(1.07,.042,.26),copper,.01,wood)
    x=-.5
    while x<.43:
        w=rand.uniform(.044,.081); h=rand.uniform(.19,.29)
        box("Spine",(x+w/2,-.27+.342*j+h/2,.13),(w-.003,h,.198),rand.choice([teal,navy,leather,cream,copper,0x849B72]),.007,cloth)
        box("Foil",(x+w/2,-.23+.342*j,.231),(w*.82,.01,.004),brass,0,metal)
        x+=w
    rod((-.52,-.16+.342*j,.26),(.52,-.16+.342*j,.26),.009,brass,metal)
frame()
# Projector inset in the coaming between pilot and engineer.
for y,r,c,f in [(-.14,.123,navy,metal),(-.125,.112,brass,metal),(-.119,.099,ink,paint),(-.114,.081,0x68DCEC,led),(-.111,.072,navy,paint)]:
    rod((0,y-.018,.821),(0,y,.821),r,c,f,64)
# Shared walnut console with two independent banks of six recessed panes.
frame()
deskY=-.036
frame((0,deskY,0))
box("Centre pedestal",(0,-.73,.664),(.182,.782,.423),navy,.061)
# A continuous coaming, with a sloped face that turns back into each door.
# The top, footwell, sill and outer edges share cross-sections at the seams.
stations=[-1.34,-1.31,-1.26,-1.19,-1.12,-1.05,-.99,-.95,-.90,-.72,-.5,-.24,0]
stations+= [-x for x in stations[-2::-1]]
def curl(x):return max(0,abs(x)-.95)*.95
def span(x,y,z):return (x,y,z-curl(x))
def hood(x,y,z):
    rear=.45+.73*sqrt(max(0,1-(x/1.32)**2))
    front=.624-curl(x)
    return (x,y,front+(rear-front+.06)*z)
sweep("Dashboard shell",stations,[(-.486,.418),(-.481,.39),(-.467,.375),(-.445,.429),
    (-.128,.627),(-.108,.637),(-.108,.64),(-.147,.684),(-.49,.69)],span,0x273044)
sweep("Canopy base",stations,[(-.11,0),(-.108,.04),(-.13,.19),(-.181,.54),(-.203,1),
    (-1.134,1),(-1.134,.53),(-.552,.45),(-.469,0)],hood,0x293745)
sweep("Pressure gasket",stations,rect(-.229,.82,.033,.182),hood,ink)
sweep("Lower liner",stations,[(-.464,.37),(-.483,.374),(-.501,.409),(-.52,.479),
    (-.503,.515),(-.479,.488),(-.455,.396)],span,0x955438,wood)
sweep("Rail inlay",stations,rect(-.492,.384,.01,.025),span,brass,metal)
sweep("Underside illumination",stations,rect(-.517,.439,.018,.05),span,0xFFA34D,bulb)
sweep("Coaming pad",stations,[(-.12,.627),(-.118,.596),(-.111,.586),(-.105,.588),
    (-.096,.596),(-.096,.64),(-.112,.664),(-.14,.65)],span,0x393749,hide,True)
sweep("Visor piping",stations,rect(-.108,.584,.004,.006),span,0xDCA76A,metal)
sweep("Panel rail",stations,rect(-.124,.594,.009,.009),span,0xC58657,metal)
for s in [-1,1]:
    # The outer arm of the fascia meets the side locker at the same height.
    box("Side bridge",(1.248*s,-.431,.066),(.224,.229,.27),navy,.08)
    box("Window return",(1.264*s,-.241,.222),(.14,.273,.50),navy,.064)
    box("Return trim",(1.244*s,-.228,.181),(.111,.21,.406),0x9D633D,.054,wood)
    box("Indirect light",(1.182*s,-.197,.178),(.011,.011,.291),0xFFBD77,.005,bulb)
    box("Support",(.86*s,-.72,.633),(.15,.762,.381),navy,.057)
    for j in range(3):
        box("Knee louver",(.86*s,-.61-.071*j,.443),(.108,.037,.018),teal,.009)
frame((0,-.296+deskY,.516),32)
box("Bridge",(0,0,.042),(1.938,.416,.091),navy,.037)
box("Fascia",(0,0,.02),(1.93,.399,.064),0x4C3D42,.031,metal)
box("Brightwork",(0,.196,.001),(1.854,.012,.037),brass,.006,metal)
box("Under light",(0,-.219,.064),(1.871,.012,.017),0xFFAA5F,.006,bulb)
for s in [-1,1]:
    accent=0xFA8351 if s<0 else 0x6AE1CD
    box("Brushed alloy",(.5*s,0,.001),(.893,.375,.032),brass,.014,metal)
    box("Flight deck",(.5*s,0,-.007),(.886,.368,.02),0x353340,.009)
    box("Padded wrist rail",(.5*s,-.206,-.007),(.882,.045,.073),0xA9583C if s<0 else 0x42757F,.022,hide)
    box("Stitch",(.5*s,-.219,-.04),(.825,.003,.004),cream,.0015)
    for col in [-1,0,1]:
        x=.50*s+col*.28
        for row in [-1,1]:
            y=row*.091
            box("Brass socket",(x,y,-.015),(.276,.171,.016),0xA6825E,.008,metal)
            box("Instrument housing",(x,y,-.019),(.273,.168,.016),0x0B0D1B,.008)
            for h in [-1,1]:
                rod((x+h*.133,y+.076,-.026),(x+h*.133,y+.076,-.028),.0015,brass,metal,8)
        for j in range(10):
            box("Channel",(x-.11+j*.012,0,-.018),(.006,.006,.004),ink,.001)
        for j in range(5):
            box("Tell tale",(x+.054+j*.014,0,-.018),(.01,.004,.004),accent if j<4 else cream,.001,led)
    for a in [-1,1]:
        x=.5*s+.427*a
        for j in range(13):
            box("Flute",(x,(j-6)*.012,-.019),(.009,.006,.005),ink,.002)
        for b in [-1,1]:
            box("Strip light",(x,b*.119,-.018),(.005,.053,.004),accent,.002,led)
            rod((x,b*.163,-.017),(x,b*.163,-.022),.005,brass,metal,8)
            rod((x-.003,b*.163,-.022),(x+.003,b*.163,-.022),.0009,ink)
# Steam gauges on the centre spine. Outer wings carry a row of status lamps.
box("Chronometer panel",(0,0,-.009),(.105,.39,.04),0x6A4034,.02,wood)
for side in [-1,1]:
    frame((0,-.296+deskY,.516),32)
    y=side*.103
    # The repeater faces lie on the same raked plane as the screens.
    frame(origin+rot@Vector((0,y,-.016)),32)
    for x in [0]:
        for j,(r,c) in enumerate([(.051,ink),(.049,brass),(.046,navy),(.043,ink)]):
            rod((x,0,-.019-.004*j),(x,0,-.024-.004*j),r,c,metal if j==1 else paint,48)
        for i in range(29):
            a=(i-14)*.164
            r=.029 if i%4==0 else .034
            rod((x+sin(a)*r,cos(a)*r,-.036),(x+sin(a)*.039,cos(a)*.039,-.036),.0014 if i%4==0 else .00074,0xF99856 if i>21 else 0xFFDD98,led,5)
        a=rand.uniform(-1.9,1.5)
        rod((x-.008*sin(a),-.008*cos(a),-.037),(x+.038*sin(a),.038*cos(a),-.037),.0017,0xFF6C40,led)
        rod((x,0,-.036),(x,0,-.04),.006,brass,metal)
        for j in range(4):box("Bar",(x-.018+j*.011,-.021,-.036),(.008,.004,.002),0x89FCE6 if j<3 else teal,0,led)
    frame((1.08*side,-.296+deskY,.366),24,side*43)
    box("Instrument return",(0,0,.039),(.363,.388,.079),0x2B3040,.036)
    box("Intercom rim",(0,0,-.002),(.301,.326,.019),0x99775D,.009,metal)
    box("Wing face",(0,0,-.012),(.29,.31,.022),0x131B2F,.01)
    for j in [-1,1]:
        box("Monitor",(0,j*.103,-.021),(.234,.069,.016),navy,.008)
        for a in range(12):
            x=-.097+a*.0175
            box("Status",(x,j*.11,-.03),(.013,.01,.006),[0xFC946E,0xFFC685,0x7FDCDD,0xAE9FE4][a//3] if j<0 or a<7 else teal,.003,led)
            box("Vent",(x,j*.09,-.03),(.012,.02,.005),ink,.002)
    frame(origin+rot@Vector((0,0,-.025)),24,side*43)
    box("Wing instrument",(0,0,.022),(.217,.134,.052),navy,.023)
    box("Wing inlay",(0,0,-.003),(.202,.121,.011),brass,.005,metal)
    box("Wing grille",(0,0,-.008),(.193,.115,.009),ink,.004)
    for j in range(9):
        box("Intercom",(-.046,-.04+j*.01,-.013),(.073,.004,.004),0x8B776C,.002,metal)
    for k in range(4):
        fitting("wall-switch",(.016+k*.021,-.036,-.014),(.176,.36,-.24),{3:([0xF69758,0xFFD775,0x71D4E4,0xFC7C64][k],led),5:(navy,metal)})
frame((0,-.296+deskY,.516),32)
for j in [-1,0,1]:
    x=j*.028
    rod((x,0,-.028),(x,0,-.039),.011,brass,metal,24)
    rod((x,0,-.039),(x,0,-.041),.007,[0xFF9360,0xFFDA88,0x7FF5E2][j+1],led,24)
# Flight logs and tea stay in the reading nook, away from the instruments.
frame((.728,-.065,-2.17),0,180)
box("Bedside shelf",(0,-.021,.064),(.58,.043,.423),copper,.015,wood)
for i,c in enumerate([navy,0xC55A3B]):
    box("Book",(0,.017+i*.033,0),(.235,.032,.188),c,.006,cloth)
    box("Pages",(.004,.017+i*.033,-.002),(.229,.021,.191),cream,.003)
    box("Binding",(-.108,.017+i*.033,-.001),(.022,.032,.191),c,.006)
rod((0,.066,0),(0,.075,0),.078,copper,wood,32)
lathe("Tea",0,0,[(.074,.041),(.08,.054),(.09,.061),(.12,.068),(.208,.066),(.214,.064),(.212,.058),(.19,.059)],0xFFE3BB,paint,48,True)
lathe("Enamel",0,0,[(.110,.067),(.12,.069),(.154,.0685)],0xBA4831)
lathe("Lip",0,0,[(.204,.067),(.211,.067),(.216,.063),(.216,.059),(.21,.058)],teal)
rod((0,.188,0),(0,.195,0),.059,0x381B16,metal,32)
wire([(.061+.045*cos(a*.125*pi),.15+.041*sin(a*.125*pi),0) for a in range(-4,5)],.009,cream)
frame()
# Models from the CC0 pack. Convert face materials to a single paint stream.
pack=zipfile.ZipFile(root/'ArtSource/spacekit_2.0.zip')
def kit(name,palette):
    pts=[]; faces={}
    for line in pack.read('Models/OBJ format/'+name+'.obj').decode().splitlines():
        bits=line.split()
        if not bits:continue
        if bits[0]=='v':pts.append(tuple(map(float,bits[1:4])))
        if bits[0]=='usemtl':color=palette.get(bits[1],cream)
        if bits[0]=='f':faces.setdefault(color,[]).append(tuple(int(k.split('/')[0])-1 for k in bits[1:]))
    for c,polys in faces.items():mesh(name,pts,polys,c)
palette={'metal':0xF4EADC,'metalDark':0xA6B3BF,'metalRed':0xF17836,'dark':navy}
scene("Shuttle")
kit("craft_speederD",palette)
for s in [-1,1]:
    x=s*.4
    for i,(r,c,f) in enumerate([(.129,ink,metal),(.109,brass,metal),(.093,0x50C8FF,led),(.062,0xDEFFFF,led)]):
        rod((x,.4,-1.11-.012*i),(x,.4,-1.126-.012*i),r,c,f,24)
    box("Nav lamp",(1.392*s,.19,-.464),(.036,.052,.109),0xFF6442 if s<0 else 0x65FDF1,.015,led)
    for i in range(5):box("Vent",(.61*s,.33,-.42+.071*i),(.032,.112,.037),navy,.005)
    mesh("Fin",[(x+.047*k,y,z) for k in [-1,1] for y,z in [(.51,-.95),(.93,-1.06),(.93,-.80),(.51,-.31)]],bridge(4,2)+[(0,1,2,3),(4,5,6,7)],0xE0E6E7,metal,.021)
    box("Stripe",(x,.824,-.866),(.099,.054,.262),0xEC6921,.006)
    box("Window",(.2*s,.685,.309),(.024,.14,.226),0x183149,.011,metal)
scene("Relay")
kit("satelliteDish_detailed",palette)
box("Avionics",(0,-.176,0),(.632,.392,.657),brass,.045,metal)
rod((-1.7,-.16,0),(1.7,-.16,0),.057,cream,metal)
for s in [-1,1]:
    for j in range(3):
        x=(j*.589+.859)*s
        box("Array",(x,-.159,0),(.574,1.04,.044),cream,.014)
        for k in [-1,1]:
            for l in range(5):
                box("Cells",(x+k*.138,-.554+l*.198,0),(.26,.186,.053),0x314F89,.006,metal)
scene("Stone")
kit("meteor_detailed",{'rockTrack':0xB1A6A4})
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/Starling.blend'),compress=True)
def shade(m):
    # Bake short-range occlusion at the corners, leaving metallic highlights dynamic.
    tree=BVHTree.FromPolygons([v.co for v in m.vertices],[f.vertices[:] for f in m.polygons])
    m.calc_normals_split()
    attr=m.color_attributes['Paint']
    cache={}
    directions=[Vector((cos(i*2.4)*sqrt(1-h*h),sin(i*2.4)*sqrt(1-h*h),h)) for i in range(32) for h in [(i+.5)/16-1]]
    for l in m.loops:
        color=attr.data[l.index].color_srgb
        if color[3]<.28:continue
        key=(l.vertex_index,*[round(v,2) for v in l.normal])
        if key not in cache:
            n=l.normal
            p=m.vertices[l.vertex_index].co+n*.0012
            occlusion=0
            for d in directions:
                if n.dot(d)<.03:continue
                hit=tree.ray_cast(p,d,.16)[3]
                if hit!=None:occlusion+=1-hit/.16
            cache[key]=max(.46,1-occlusion*.043)
        attr.data[l.index].color_srgb=tuple(v*cache[key] for v in color[:3])+(color[3],)
for group in bpy.context.scene.collection.children:
    bpy.ops.object.select_all(action='DESELECT')
    for obj in group.objects:obj.select_set(True)
    bpy.context.view_layer.objects.active=group.objects[0]
    bpy.ops.object.join()
    o=bpy.context.object
    o.name=group.name
    o.data.name=group.name
    if group.name=='Cabin':shade(o.data)
    bpy.ops.export_scene.fbx(filepath=str(root/('Assets/Resources/Flight/'+group.name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,colors_type='SRGB')
