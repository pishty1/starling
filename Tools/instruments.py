"""Original helm print, compass rose icon and loopable cabin audio."""
from pathlib import Path
import math,wave,struct
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
root=Path(__file__).resolve().parents[1]/'Assets'
folder=root/'Resources/Flight'
ink='#100f20'
# A display atlas. Proportional capitals, tabular numerals, then a vector orrery.
image=Image.new("RGBA",(1024,512))
draw=ImageDraw.Draw(image)
font=ImageFont.truetype('/System/Library/Fonts/Supplemental/DIN Condensed Bold.ttf',74)
widths=[]
for i in range(96):
    ch=chr(32+i)
    x,y=(i%16)*64,(i//16)*64
    widths.append(round(font.getlength(ch))+4)
    draw.text((x+32,y+58),ch,font=font,anchor='ms',fill='white')
(folder/'Typeset.txt').write_text(','.join(map(str,widths)))
draw.rectangle((5,400,48,440),fill='white')
for i in range(6):
    x=128+i*152
    y=448
    c=['#71e9ff','#ff967e','#ffcb91','#ffcd86','#79fbdd','#ffa3bd'][i]
    def oval(w,h,col,width):
        draw.ellipse((x-w,y-h,x+w,y+h),outline=col,width=width)
    oval(57,57,'#58446c',2)
    oval(48,48,c,2)
    oval(39,39,c,3)
    for a in range(0,360,15):
        u,v=math.sin(math.radians(a)),math.cos(math.radians(a))
        draw.line([x+52*u,y+52*v,x+58*u,y+58*v],fill=c,width=2)
    for j in (-.7,-.32,.32,.7):oval(int(39*abs(j)),39,c,1)
    for j in (-27,-15,0,15,27):
        w=math.sqrt(39**2-j*j)
        draw.line((x-w,y+j,x+w,y+j),fill=c,width=1)
    if i==3:
        oval(68,17,c,4)
    draw.ellipse((x+39,y-42,x+49,y-32),fill='#fff0cd')
from glass import panes
atlas=Image.new("RGBA",(2048,2048))
atlas.paste(image,(0,1536))
panes(atlas)
atlas.save(folder/'Helm.png')
# Reprint only the cockpit without touching the launcher or audio.
import sys
if '--helm' in sys.argv:
    sys.exit(0)
# App icon
icon=Image.new("RGB",(512,512),ink)
d=ImageDraw.Draw(icon)
for j in range(82):
    x,y=(j*2903)%512,(j*j*79)%512
    d.ellipse((x-2,y-2,x+2,y+2),fill='#8bd6f2')
for j in range(112):
    d.ellipse((120+j,120+j,392-j,392-j),fill=(239-2*j,129-j,90))
d.arc((20,190,492,320),0,180,fill='#ffe1a5',width=18)
d.polygon([(350,52),(364,105),(412,117),(364,129),(350,178),(336,129),(290,117),(336,105)],fill='#ffdfab')
icon.rotate(25).save(root/'Starling.png')
# A very quiet recirculating fan, mains hum and an evolving bed of glass harmonics.
rate=24000
def save(name,a):
    with wave.open(str(folder/(name+'.wav')),'wb') as w:
        w.setparams((1,2,rate,0,'NONE','NONE'))
        w.writeframes((a.clip(-1,1)*32767).astype('<i2').tobytes())
t=np.arange(rate*32)/rate
def tone(hz):return np.sin(2*np.pi*round(hz*32)/32*t)
noise=np.random.default_rng(201).normal(0,1,len(t))
freq=np.fft.rfftfreq(len(t),1/rate)
fan=np.fft.irfft(np.fft.rfft(noise)/(1+(freq/440)**2))
audio=.33*fan+.078*tone(55)+.04*tone(110)+.017*tone(165)+.022*tone(110.25)
for j,hz in enumerate([220,329.63,415.3,493.88,659.26,830.6,987.77,1108.73]):
    a=(t-j*4)%32
    audio+=.037*np.exp(-a/5)*np.minimum(1,a/1.8)*np.minimum(1,(32-a)/.5)*(tone(hz)+.58*tone(hz+.219))
save('CabinAir',audio)
t=np.arange(rate//3)/rate
save('Touch',(.65*tone(740)+.32*tone(1108))*np.exp(-18*t)*np.minimum(1,t/.005))
