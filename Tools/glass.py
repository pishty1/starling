"""Draw the two Starling stations. Design coordinates are 600 by 360 per pane.
The lower row leaves the bottom 126 pixels clear for live touch keys."""
from math import sin,cos,pi,tau,radians
from random import Random
from PIL import Image, ImageDraw, ImageFont
from functools import lru_cache
from pathlib import Path

ink='#06050d'
navy='#19152a'
grid='#39304f'
trace='#8d77b7'
white='#fff2d8'
blue='#9ebaff'
mint='#80e7bc'
aqua='#8269b9'
rose='#ff826c'
honey='#ffbd60'
peach='#ff9f6a'
iris='#c4a2fa'
pink='#e898b9'
fontdir=Path('/System/Library/Fonts')
@lru_cache(None)
def typeface(h,fixed):
    return ImageFont.truetype(str(fontdir/('Menlo.ttc' if fixed else 'Supplemental/DIN Condensed Bold.ttf')),round(2*h if fixed else 2.38*h))
def text(x,y,s,h,c=white,align='l',mono=False):
    pen.text((x*2,y*2),s,fill=c,font=typeface(h,mono),anchor=align+'m')
def box(x,y,w,h,c,r=0):
    pen.rounded_rectangle((2*x,2*y,2*(x+w),2*(y+h)),radius=2*r,fill=c)
def path(v,c,w=2):
    pen.line([(2*x,2*y) for x,y in v],fill=c,width=round(w*2),joint='curve')
def line(x,y,x1,y1,c,w=2):
    path([(x,y),(x1,y1)],c,w)
def ellipse(x,y,w,h,c,t=0):
    pen.ellipse((2*(x-w),2*(y-h),2*(x+w),2*(y+h)),fill=None if t else c,outline=c,width=2*t)
def circle(x,y,r,c,t=0):ellipse(x,y,r,r,c,t)
def arc(x,y,r,a,b,c,w=3):
    pen.arc([2*(x-r),2*(y-r),2*(x+r),2*(y+r)],a,b,fill=c,width=round(2*w))
def polar(x,y,r,a):return x+r*cos(radians(a)),y+r*sin(radians(a))
def hashmarks(x,y,r,a,b,num,major,color):
    for i in range(num+1):
        t=a+(b-a)*i/num
        path([polar(x,y,r,t),polar(x,y,r-(13 if i%major==0 else 6),t)],color,4 if i%major==0 else 2)
def graph(x,y,w,h):
    for i in range(11):line(x+w*i/10,y,x+w*i/10,y+h,grid,1)
    for i in range(5):line(x,y+h*i/4,x+w,y+h*i/4,grid,1)
def title(j,label,c):
    # Swept headers meet the vertical index strips across all twelve panes.
    box(5,5,583,100,c,49)
    box(5,55,115,98,c)
    box(34,57,568,127,ink,32)
    box(112,57,490,128,ink)
    box(348,4,252,54,ink)
    box(353,5,46,46,peach)
    box(405,5,13,46,iris)
    box(98,5,6,52,ink)
    box(5,135,29,7,ink)
    box(5,142,29,57,iris)
    box(5,205,29,33,peach)
    if j%6<3:
        box(5,244,29,46,blue)
        box(5,296,158,58,c,27)
        box(5,296,96,27,c)
        box(34,280,200,55,ink,18)
        box(90,276,175,59,ink)
        box(116,335,234,19,c)
        box(357,335,56,19,iris)
        box(420,335,80,19,peach)
        box(507,335,83,19,blue,9)
    else:
        box(5,205,29,18,peach)
        box(5,224,29,18,ink)
    text(58,32,('F' if j<6 else 'S')+' 0'+str(j%6+1),30,ink,'m')
    text(118,32,label,35,ink)
def ticks(x,y,c,n=21,step=10):
    for i in range(n):box(x+i*step,y,step-3,12,c if i<n*.73 else grid,1)
def stat(x,y,l,v,c):
    text(x,y,l,20,iris,mono=True)
    text(x,y+38,v,41,c)
def orbit():
    x,y=168,199
    for i in range(38):
        u=rng.uniform(45,288);v=rng.uniform(71,319)
        circle(u,v,rng.choice([1,1.5,2.5]),trace)
    circle(x,y,91,navy)
    for n in range(1,5):ellipse(x,y,n*22,89,blue,2)
    for n in [-64,-36,0,36,64]:ellipse(x,y+n,(89**2-n**2)**.5,8,blue,2)
    hashmarks(x,y,118,0,360,48,6,iris)
    arc(x,y,106,237,352,honey,5)
    arc(x,y,106,58,189,aqua,5)
    path([(40,244),(99,239),(205,214),(297,175),(276,171)],honey,4)
    circle(258,193,8,white)
    text(313,98,'LOCAL BODY',22,blue,mono=True)
    text(313,212,'ALTITUDE / KM',22,blue,mono=True)
    ticks(313,304,blue,26)
def horizon():
    x,y=303,200
    circle(x,y,113,navy)
    pen.pieslice([2*(x-101),2*(y-101),2*(x+101),2*(y+101)],start=0,end=180,fill='#644046')
    circle(x,y,105,peach,3)
    hashmarks(x,y,131,194,346,24,4,honey)
    for i in range(-4,5):
        if i==0:continue
        w=18 if i%2 else 38
        for k in [-1,1]:line(x+8*k,y+i*18,x+w*k,y+i*18,white,2)
    path([(147,y),(260,y),(281,y+15),(303,y-5),(325,y+15),(346,y),(456,y)],honey,6)
    path([(293,86),(303,97),(313,86)],rose,5)
    for s in [-1,1]:
        for i in range(-4,5):
            line(x+192*s,y+i*18,x+(223 if i%3==0 else 207)*s,y+i*18,trace,3)
        box(x+s*213-55,y-23,110,46,blue if s<0 else honey,11)
        if s<0:text(x+s*213,y,'000',32,ink,'m')
        text(x+s*213,96,'YAW' if s<0 else 'ROLL',22,white,'m',True)
        text(x+s*213,306,'DEG',20,white,'m',True)
def radar():
    x,y=180,202
    for r in (32,60,89,117):circle(x,y,r,aqua,2)
    for i in range(8):path([(x,y),polar(x,y,118,i*45)],aqua,2)
    hashmarks(x,y,127,0,360,48,4,blue)
    for a in range(0,62,2):
        path([(x,y),polar(x,y,115,a-103)],(21,38+a*2,58+a*2),2)
    for a,r,c in [(226,70,honey),(295,96,mint),(112,31,iris),(16,78,rose),(148,98,white)]:
        u,v=polar(x,y,r,a);circle(u,v,10,c,2);circle(u,v,4,c)
    circle(x,y,6,white)
    for j,(c,label,n) in enumerate([(honey,'ESCORT','01'),(rose,'RELAY','01'),(iris,'ROCKS','24')]):
        y=105+77*j
        box(339,y-14,9,36,c,4)
        text(361,y+5,label,27,c)
        if j<2:text(570,y+5,n,34,white,'r',True)
        line(335,y+38,570,y+38,grid,2)
def route():
    path([(54,157),(96,157),(136,103),(270,103),(300,138),(380,138),(435,92),(560,92)],iris,5)
    for i,(x,y) in enumerate([(68,157),(144,103),(252,103),(335,138),(449,92),(542,92)]):
        circle(x,y,16,ink)
        circle(x,y,11,[blue,rose,honey,peach,mint,pink][i])
        if i==3:ellipse(x,y,23,6,honey,2)
def drive():
    for n in range(26):
        x=47+n*12
        h=19+65*n/26
        box(x,164-h,9,h,grid,3)
    line(47,176,362,176,trace,2)
    for i,c in enumerate([blue,iris,rose]):box(385+i*64,150,58,13,c,6)
    text(46,203,'OUTPUT',21,iris,mono=True)
def ambience():
    x,y=115,145
    for r in range(4):
        arc(x,y,38+r*11,-53,53,blue,6)
    path([(51,y-15),(70,y-15),(102,y-44),(102,y+44),(70,y+15),(51,y+15),(51,y-15)],blue,5)
    for i in range(25):
        h=6+30*(sin(i*.5)**2+cos(i*.91)**2)
        box(212+15*i,y-h,10,2*h,iris if i%5 else peach,5)
def reactor():
    x,y=178,201
    for r,size,c in [(115,256,peach),(95,189,iris),(75,284,mint)]:
        arc(x,y,r,-90,270,grid,14)
        if r!=115:arc(x,y,r,-90,-90+size,c,14)
    hashmarks(x,y,130,0,360,60,5,white)
    # Core output is supplied by the simulation.
    text(x,y+26,'CORE',18,peach,'m',True)
    for j,(c,l,v) in enumerate([(peach,'MAIN','71'),(iris,'AUX','52'),(mint,'CELL','79')]):
        y=89+j*80
        text(345,y,l,24,c,mono=True)
        if j:text(564,y,v+'%',30,white,'r')
        for i in range(17):box(344+i*13,y+24,10,20,c if j and i<round(int(v)*.17) else grid,2)
def oxygen():
    stat(55,100,'OXYGEN','',mint)
    stat(252,100,'COMFORT','',honey)
    stat(441,100,'RH','45 %',blue)
    graph(52,183,512,125)
    for j,c in enumerate([blue,mint,honey]):
        path([(52+i*2,201+41*j+10*sin(i/12+j*4)+6*sin(i/6+1.5*j)+rng.random()*5) for i in range(257)],c,3)
def shield():
    x,y=172,198
    for r,c in [(70,aqua),(94,iris),(118,mint)]:
        for j in range(8):
            arc(x,y,r,j*45+3,j*45+41,c,5)
    for i in range(11):
        a=30*i+17
        path([polar(x,y,107,a),polar(x,y,129,a)],trace,2)
    path([(x,y-49),(x+44,y-30),(x+36,y+22),(x,y+51),(x-36,y+22),(x-44,y-30),(x,y-49)],blue,6)
    line(x-26,y,x+26,y,iris,4)
    line(x,y-26,x,y+26,iris,4)
    text(327,100,'FIELD COVER',24,blue,mono=True)
    text(327,220,'DUST PHASE',24,iris,mono=True)
    line(327,193,567,193,trace,2)

def hull():
    x,y=204,146
    for j in [1,-1]:
        def poly(points,c,w):path([(x+a,y+j*b) for a,b in points],c,w)
        poly([(-90,0),(-98,37),(-132,57),(-66,73),(-51,73),(32,36),(69,30),(124,5),(124,0)],mint,4)
        poly([(-111,15),(-87,15),(-32,22),(26,15),(47,0)],blue,3)
        poly([(-118,22),(-69,22),(-69,40),(-118,40),(-118,22)],peach,4)
        poly([(-54,31),(-67,57),(-24,31),(-54,31)],iris,3)
        poly([(-136,30),(-123,30)],honey,5)
        poly([(-34,0),(-20,9),(13,9),(25,0)],honey,3)
    line(69,y,337,y,trace,2)
    path([(242,136),(312,85),(363,85)],white)
    text(372,88,'PRESSURE',22,iris,mono=True)


def tanks():
    for j,(c,name) in enumerate([(blue,'H2'),(peach,'HE'),(iris,'NET')]):
        y=j*51+96
        text(48,y,name,26,c,mono=True)
        for i in range(21):box(103+i*18,y-16,14,32,grid,4)
def heat():
    for k,c in enumerate([rose,iris,blue]):
        x,y=k*177+128,150
        arc(x,y,76,147,393,grid,14)
        if k:arc(x,y,76,147,331-41*k,c,14)
        hashmarks(x,y,59,147,393,12,3,white)
        if k:text(x,y+3,str([62,45,31][k])+' C',32,c,'m')
        text(x,y+51,['DRIVE','PORT','STBD'][k],22,white,'m',True)
def panes(atlas):
    global pen,rng
    rng=Random(47)
    jobs=[('SCAN FOCUS',peach,orbit),('ATTITUDE',honey,horizon),('RADAR PHASE',honey,radar),
          ('NAV CLOCK',rose,route),('IMPULSE',blue,drive),('COMMS',peach,ambience),
          ('REACTOR',peach,reactor),('OXYGEN',blue,oxygen),('SHIELDS',iris,shield),
          ('PRESSURE',honey,hull),('FUEL MIX',peach,tanks),('COOLANT',iris,heat)]
    for j,(label,c,art) in enumerate(jobs):
        panel=Image.new('RGB',(1200,720),ink)
        pen=ImageDraw.Draw(panel)
        title(j,label,c)
        art()
        tile=panel.resize((600,360),Image.Resampling.LANCZOS)
        atlas.paste(tile,(j%3*672+12,j//3*384+12))
