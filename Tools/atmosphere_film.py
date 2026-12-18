"""Encode the continuous, 24 Hz Quest flight review with a reconstructed cabin mix."""
from pathlib import Path
import subprocess, wave
import numpy as np
base=Path(__file__).resolve().parents[1]
src=max((base/'Builds/Preview').glob('Atmosphere-*'))
assert len(list(src.glob('*.jpg')))==1008
rate=24000
t=np.arange(rate*42)/rate
with wave.open(str(base/'Assets/Resources/Flight/CabinAir.wav')) as w:
    assert w.getframerate()==rate and w.getnchannels()==1
    air=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2')/32768
climb=np.clip(np.minimum(t-5,40.1667-t)*.06,0,1)
phase=2*np.pi*np.cumsum(.66+.5*climb)/rate
engine=.21*np.sin(58*phase)+.08*np.sin(87*phase)
noise=np.random.default_rng(7).uniform(-1,1,len(t))
for i in range(1,len(t)):noise[i]=.91*noise[i-1]+.09*noise[i]
thrust=np.clip((t-3)*.52,0,1)*np.clip((40.25-t)*2,0,1)*(1-.84*np.clip((climb-.76)/.24,0,1))
mix=.64*np.resize(air,len(t))+(.04+.42*thrust)*(noise+engine)
for i in range(6):
    age=np.maximum(t-i,0)
    mix+=.11*np.sin(2*np.pi*(740 if i<5 else 1110)*age)*np.exp(-age*16)
mix*=np.clip((42-t)*2,0,1)
with wave.open(str(src/'return.wav'),'wb') as w:
    w.setparams((1,2,rate,0,'NONE','NONE'))
    w.writeframes((np.clip(mix,-1,1)*32767).astype('<i2').tobytes())
subprocess.run(['ffmpeg','-v','error','-y','-framerate','24','-i',src/'%04d.jpg','-i',src/'return.wav',
    '-vf','scale=in_range=full:out_range=tv,format=yuv420p','-c:v','libx264','-preset','fast','-crf','17',
    '-c:a','aac','-b:a','128k','-movflags','+faststart',base/'Builds/Atmosphere.mp4'],check=True)
