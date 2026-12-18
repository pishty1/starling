"""Encode the cabin review and pan its exported mono mechanical sounds."""
import wave, subprocess
from pathlib import Path
import numpy as np
base=Path(__file__).resolve().parents[1]
src=max((base/'Builds/Preview').glob('Comfort-*'))
assert len(list(src.glob('*.jpg')))==720
rate=24000
t=np.arange(rate*30)/rate
with wave.open(str(base/'Assets/Resources/Flight/CabinAir.wav')) as w:
    assert w.getframerate()==rate and w.getnchannels()==1
    air=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2')/32768
room=.65*np.resize(air,t.size)+.014*np.sin(t*110*np.pi*2)
mix=np.column_stack([room,room])
def play(n,when,level,pan=0):
    data=np.fromfile(src/f'{n}.pcm',dtype='<f4')
    start=round(when*rate)
    if n==2:
        data=np.resize(data,t.size-start)*np.clip((t[start:]-when)/1.8,0,1)
    mix[start:start+len(data)]+=np.outer(data*level,np.sqrt([1-pan,1+pan]))
for start,pan in [(3,.16),(18,.23),(24,.31)]:play(0,start,.19,pan)
play(1,3,.28)
play(2,18,.14)
for n,at,pan in [(3,8.3,-.64),(5,9.7,.53),(4,10.6,-.42),(3,12.4,.55),(5,12.8,-.56)]:
    play(n,at,.31,pan)
with wave.open(str(src/'cabin.wav'),'wb') as w:
    w.setparams((2,2,rate,0,'NONE','NONE'))
    w.writeframes((np.clip(mix,-1,1)*32767).astype('<i2').tobytes())
subprocess.run(['ffmpeg','-v','error','-y','-framerate','24','-i',src/'%04d.jpg','-i',src/'cabin.wav',
    '-vf','scale=in_range=full:out_range=tv,format=yuv420p,fade=in:d=0.4,fade=out:st=29:d=1',
    '-af','afade=in:d=0.4,afade=out:st=29:d=1','-c:v','libx264','-preset','fast','-crf','16',
    '-c:a','aac','-b:a','192k','-movflags','+faststart',base/'Builds/Cockpit.mp4'],check=True)
