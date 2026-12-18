"""Mix the two continuous drive oscillators and the touch cues captured by TuneFilm."""
from pathlib import Path
from subprocess import run
import wave
import numpy as np

root=Path(__file__).resolve().parents[1]
src=max((root/'Builds/Preview').glob('Tuning-*'),key=lambda p:p.name)
rate=24000
def sound(name):
    with wave.open(str(root/'Assets/Resources/Flight'/(name+'.wav')),'rb') as wav:
        assert wav.getframerate()==rate
        return np.frombuffer(wav.readframes(wav.getnframes()),dtype='<i2')/32768

samples=np.loadtxt(src/'tones.txt')
assert len(samples)==432 and len(list(src.glob('*.jpg')))==432
quality,pitch=samples.T
assert quality[-1]==1 and np.count_nonzero(pitch)==9
def smooth(curve):
    out=curve.copy()
    for i in range(1,len(out)):out[i]=out[i-1]+(1-np.exp(-4/24))*(curve[i]-out[i-1])
    return np.interp(np.arange(len(out)*1000)/1000,np.arange(len(out)),out)
eff=smooth(quality)
mix=sound('CabinAir')[:len(eff)]*.4
for freq,amp in [(1+.042*(1-eff),.037),(1.5-.05*(1-eff),.028*eff)]:
    mix+=np.sin(np.cumsum(2*np.pi*110*freq/rate))*amp
chime=sound('Touch')
for frame in np.nonzero(pitch)[0]:
    tone=np.interp(np.arange(0,len(chime),pitch[frame]),np.arange(len(chime)),chime)
    start=frame*1000
    mix[start:start+len(tone)]+=tone*.19
with wave.open(str(src/'sound.wav'),'wb') as wav:
    wav.setparams((1,2,rate,0,'NONE','NONE'))
    wav.writeframes((np.clip(mix*1.62,-1,1)*32767).astype('<i2').tobytes())

vf=['scale=in_range=full:out_range=tv','format=yuv420p']
for start in (0,144,288):
    vf+=[f'fade=t=in:s={start}:n=6:c=0x030717:enable=between(n\\,{start}\\,{start+6})',
         f'fade=t=out:s={start+136}:n=7:c=0x030717:enable=between(n\\,{start+136}\\,{start+143})']
run(['ffmpeg','-loglevel','error','-y','-framerate','24','-i',src/'%04d.jpg','-i',src/'sound.wav',
     '-vf',','.join(vf),'-af','afade=in:d=0.35,afade=out:st=17.4:d=0.6','-t','18',
     '-c:v','libx264','-crf','16','-preset','fast','-c:a','aac','-b:a','128k','-movflags','+faststart',
     root/'Builds/Starling-calibration.mp4'],check=True)
