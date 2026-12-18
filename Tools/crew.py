"""Starling crew heads and two canopy displays. Run with Blender 3.4."""
from pathlib import Path
common=Path(__file__).with_name('cabin.py').read_text()
exec(common.split('# The station kit')[0])
aqua=0x7EE6EC
# Head coordinates in millimetres, centred between the eyes. Cross sections
# follow the chin, cheekbone, brow and crown. Both use a neutral smile.
def model(name,pts,faces,c):
    return mesh(name,[(x*.001,y*.001,z*.001) for x,y,z in pts],faces,c,.94,rounding=True)
def oval(name,p,r,c,angles=(0,0,0),n=18):
    q=Matrix.Rotation(radians(angles[1]),3,'Y')@Matrix.Rotation(radians(angles[2]),3,'Z')@Matrix.Rotation(radians(angles[0]),3,'X')
    pts=[]
    for j in range(13):
        h=(j/12-.5)*pi
        for i in range(n):
            a=tau*i/n
            pts.append(Vector(p)+q@Vector((r[0]*cos(h)*sin(a),r[1]*sin(h),r[2]*cos(h)*cos(a))))
    return model(name,pts,bridge(n,13),c)
def stroke(name,controls,c,n=10):
    pts=[]
    for i in range(21):
        t=i/20
        a,b,d,e=[Vector(v) for v in controls]
        p=a*(1-t)**3+b*(3*t*(1-t)**2)+d*(3*t*t*(1-t))+e*t**3
        tangent=((b-a)*(1-t)**2+(d-b)*(2*t*(1-t))+(e-d)*t**2).xyz.normalized()
        normal=tangent.cross(Vector((0,0,1))).normalized()
        second=tangent.cross(normal)
        pts.extend(p.xyz+p[3]*(cos(tau*j/n)*normal+sin(tau*j/n)*second) for j in range(n))
    model(name,pts,bridge(n,21),c)
for pilot in (0,1):
    scene(('FlightHead','SystemsHead')[pilot])
    skin,blush,lips,hair,lock,highlight,iris=[
        (0xAA6148,0x964534,0x672D2D,0x201922,0x30212B,0x493139,0x61A49D),
        (0xF1A277,0xD56C53,0xAD4841,0x402233,0x5A2B36,0x843D40,0x40968F)][pilot]
    j=pilot
    rows=[(-98,5,-17,-24),(-96,21,-8,-49),(-89,34,-4,-73),(-78,48-j*5,-2,-91),
          (-60,61-j*4,-1,-116),(-41,69-j*2,-1,-139),(-21,75,-2,-158),(0,76,-5,-169),
          (19,76,-1,-172),(43,75,-4,-167),(65,67,-17,-156),(85,48,-39,-139),(98,24,-64,-112),(101,3,-82,-90)]
    # Smooth intermediate profiles with Catmull-Rom interpolation.
    sections=[]
    for i in range(len(rows)-1):
        a,b,c,d=[Vector(rows[max(0,min(len(rows)-1,k))]) for k in (i-1,i,i+1,i+2)]
        for t in (0,.25,.5,.75):
            sections.append(.5*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3))
    def facept(y,r,z,back,angle):
        x=r*sin(angle)
        co=cos(angle)
        depth=(z-back)/2
        zz=z-depth+co*depth
        if co>0:
            zz=z-depth*(1-co)**1.39
            cheek=max(0,1-((abs(x)-41)/39)**2-((y+24)/26)**2)
            zz+=3*cheek
        return (x,y,zz)
    n=64
    pts=[facept(*row,i*tau/n) for row in sections for i in range(n)]
    face=model('Face',pts,bridge(n,len(sections))+[tuple(range(n)),tuple(range(len(pts)-n,len(pts)))],skin)
    # Painted blush fades over the cheeks, nose and eyelids.
    for loop in face.data.loops:
        x,y,z=pts[loop.vertex_index]
        if z<-41:continue
        amount=max(0,1-((abs(x)-43)/25)**2-((y+22)/19)**2)*.55
        amount+=max(0,1-((abs(x)-31)/24)**2-((y-5)/19)**2)*.42
        color=tuple(((skin>>k&255)*(1-amount)+(blush>>k&255)*amount)/255 for k in [16,8,0])
        face.data.color_attributes['Paint'].data[loop.index].color_srgb=(*color,.94)
    # Soft bridge and tip of nose.
    oval('Bridge',(0,-14,-4),(8,25,10),skin,(-13,0,0))
    oval('Nose',(0,-28,4),(11-j,8,10),skin)
    for s in [-1,1]:
        oval('Ear',(75*s,-19,-76),(14,25,13),skin,(0,18*s,-s*12))
        oval('Ear fold',(82*s,-17,-68),(7,16,7),blush,(0,18*s,-s*12))
        oval('Tragus',(78*s,-23,-63),(6,10,5),skin)
        if j:oval('Stud',(82*s,-36,-66),(4,4,4),aqua)
        oval('Nostril',(s*6,-32,10),(2.7,1.4,1.1),lips)
        # Distinct sclera, limbal rim, iris, pupil, reflected cabin lights.
        oval('Eye',(s*31,0,-10),(19,12+j,10),0xFFEFDB,(0,s*14,s*4),28)
        oval('Iris rim',(s*31,0,-.48),(10,11.2,3.05),0x2A1B28,(0,s*8,0),24)
        oval('Iris',(s*31,-.9,.4),(8.5,9.4,2.84),iris,(0,s*8,0),24)
        oval('Pupil',(s*31,.75,1.9),(6.8,7.9,2.55),0x191525,(0,s*8,0))
        oval('Gleam',(s*31-3.1,4.45,4.4),(2.8,2.8,1.2),0xFFF6D8)
        oval('Gleam',(s*31+3.9,-4.2,3.9),(1.25,1.25,.8),0xC7FFFF)
        stroke('Upper lid',[(s*14,-1,-4,.28),(s*16,14,1,2.6),(s*39,17,-3,3.3),(s*52,2,-14,.06)],hair)
        stroke('Brow',[(s*14,20,-.3,1.4),(s*21,24+j*4,-.7,6.2-j),(s*35,28+j*3,-3,5.6-j),(s*53,20,-16,.3)],hair)
        for x,y,z in [(34,-22,-3),(43,-19,-8),(49,-24,-12),(39,-27,-5),(28,-20,-1.2)]:
            oval('Freckle',(s*x,y,z),(1.45,1.18,1.33),lips if pilot else blush,n=8)
    stroke('Lower lip',[(-19,-52,-2,.1),(-12,-63,1,4.8),(13,-62,1,4.4),(21,-50,-2,.1)],blush)
    stroke('Smile',[(-23,-49,-3,.6),(-11,-59,3,3.2),(13,-59,3,3.1),(24,-48,-3,.35)],0x54232B)
    # Sculpted hair, wrapped behind the ears. Swept fringe or tight curls.
    oval('Hair',(0,16,-111),(84,96,78),hair,n=36)
    oval('Crown',(0,75,-80),(83,44,88),hair,n=32)
    for s in [-1,1]:
        oval('Temple',(70*s,33,-60),(14,49,32),hair,(12,0,0))
        oval('Sideburn',(72*s,7,-49),(6,28,11),lock,(7,0,0))
    if j:
        oval('Chignon',(-13,99,-143),(49,48,45),hair,n=26)
        oval('Loop',(-24,112,-146),(39,33,40),lock,(0,0,19))
        for i in range(6):
            oval('Wave',(-31+i*6,58+i*7,-31-i*8),(56,21,37),lock if i%3==0 else hair,(0,-22,22-i),28)
        for i in range(4):
            oval('Sweep',(55-i*2,55+i*10,-43-i*7),(36,24,33),lock if i==0 else hair,(0,26,-41),24)
        for k in range(3):
            stroke('Strand',[(-75,40+k*4,-40,1),(-53,39+k*5,3,2.1),(0,60+k*6,23,2.3),(22,89+k*4,-16,0)],highlight)
    else:
        for r in range(3):
            for i in range(13):
                a=(i-6)*.23+.1*r
                p=((66-6*r)*sin(a),57+22*r-16*abs(a)+rand.random()*9,-69+(56-7*r)*cos(a))
                oval('Curl',p,(20,23,21),rand.choice([hair,hair,lock]),n=14)
        for i in range(9):
            oval('Curl',((i%3-1)*32,104-i//3*7,-69-27*(i//3)),(31,24,30),rand.choice([hair,lock]),n=14)
        for s in [-1,1]:
            stroke('Whisker',[(s*3,-44,1,1),(s*9,-42,2,5.7),(s*20,-43,0,5),(s*26,-50,-5,.4)],hair)
        oval('Goatee',(0,-80,-4),(21,13,3),hair)

scene('Brow')
for s in [-1,1]:
    frame((s*.94,.363,.321),-31,s*54)
    box('Cabinet',(0,0,.043),(.642,.288,.085),navy,.036)
    box('Walnut surrounds',(0,0,.024),(.637,.287,.052),0xA66443,.021,wood)
    box('Metal inlay',(0,0,.007),(.622,.272,.024),brass,.011,metal)
    box('Recess',(0,0,.004),(.612,.262,.024),ink,.011)
    for k in [-1,1]:
        box('Ceiling bracket',(.189*k,.175,.075),(.076,.214,.113),navy,.018)
        box('Bushing',(.189*k,.175,.017),(.048,.18,.009),brass,.004,metal)
        for j in [-1,1]:
            rod((k*.3,j*.109,-.007),(k*.3,j*.109,-.01),.004,brass,metal)
        box('Tell tale',(k*.30,0,-.009),(.004,.083,.002),aqua if s>0 else 0xFFB066,.001,bulb)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/Crew.blend'))
exec(common[common.index('for group in bpy.context.scene.collection.children:'):])
