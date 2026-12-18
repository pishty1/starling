"""Mix the time-lapsed engine and sampling cues against the actual flight log."""
from pathlib import Path
from subprocess import run
import wave
import numpy as np

root=Path(__file__).resolve().parents[1]
source=max((root/'Builds/Preview').glob('Ice-*'))
rate=24000
def read(name):
    with wave.open(str(root/'Assets/Resources/Flight'/(name+'.wav')),'rb') as w:
        samples=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2')/32768
        if w.getframerate()==rate:return samples
        return np.interp(np.arange(0,len(samples),w.getframerate()/rate),np.arange(len(samples)),samples)
log=np.loadtxt(source/'mission.txt')
assert len(log)==3072 and len(list(source.glob('*.jpg')))==len(log) and log[-1,2]==3
t=np.arange(len(log)*1000)/rate-48
def interp(row):
    return np.interp((t+48)*24,np.arange(len(log)),log[:,row])
alt,bit=interp(0),interp(1)
mix=np.resize(read('CabinAir'),len(t))*.45
def tone(rate):
    return np.sin(np.cumsum(np.broadcast_to(rate,t.shape))*2*np.pi/24000)
def ease(a,b):
    v=np.clip((t-a)/(b-a),0,1)
    return (3-2*v)*v*v
hum=.04+.14*(ease(-38,-35)-ease(-29,-24))+.08*(ease(-18,-15)-ease(-13,-10))+.045*(ease(-3,-1)-ease(-1,1))+.04*ease(42,45)+.04*ease(57,60)-.095*ease(63,64)
mix+=hum*(.6*tone(58+alt*.02)+.3*tone(87+alt*.03)+.23*tone(114+alt*.04))
mix+=np.clip(np.minimum(bit,5-bit)*2,0,1)*(.05*tone(134+bit*7)+.018*tone(281+bit*5))*(.76+.24*np.sin(t*75))
noise=np.random.default_rng(321).standard_normal(len(t))
for j in range(6):
    delta=t+41-j
    mix+=.065*tone(740 if j<5 else 1110)*np.exp(-16*np.maximum(0,delta))*(delta>=0)
mix+=.018*noise*(ease(-38,-35)-ease(-31,-24))
mix+=np.exp(-10*abs(t-63))*(.24*tone(73)+.06*noise)
mix+=(ease(55.4,55.55)-ease(56.3,56.4))*(.019*tone(223)+.014*tone(117))
mix+=np.exp(-16*abs(t-56.4))*(.12*tone(72)+.026*noise)
chime=read('Touch')
for when in [-45,-44,-42.5,-23.5,-22.5,-21.5,-18.5,-17.5,-16.5,5.8,7.4,24.9,39,41.5,53,55.5,63.2,66.5,70,73]+list(np.where(np.diff(log[:,2])>0)[0]/24-48):
    start=int(rate*(when+48))
    mix[start:start+len(chime)]+=chime*.23
# A selection of full lines that fit the accelerated editorial timeline.
for when,name in [(-47.5,"pad"),(-41,"count"),(-35,"lift"),(-28.6,"space"),(-24,"insert"),
                  (-18.5,"inject"),(-14.8,"depart"),(-5.4,"moon"),(0,"saturn"),(4,"field"),(9,"cross"),
                  (21,(source/"fault.txt").read_text()),(26,"restored"),(32,"ice"),
                  (38.7,"survey"),(43.1,"descent"),(49,"final"),(53,"hover"),(57,"land"),
                  (63,"surface"),(70,"drill"),(76,"done")]:
    start=int(rate*(when+48))
    cue=read("Computer/"+name)
    mix[start:start+len(cue)]+=cue*.41
with wave.open(str(source/'sound.wav'),'wb') as w:
    w.setparams((1,2,rate,0,'NONE','NONE'))
    w.writeframes((np.clip(mix*1.65,-1,1)*32767).astype('<i2').tobytes())
run(['ffmpeg','-v','error','-y','-framerate','24','-i',source/'%04d.jpg','-i',source/'sound.wav',
     '-vf','scale=in_range=full:out_range=tv,format=yuv420p,fade=in:d=0.5,fade=out:st=127:d=1',
     '-af','afade=in:d=0.5,afade=out:st=127:d=1','-t','128','-c:v','libx264','-preset','fast','-crf','16',
     '-c:a','aac','-b:a','128k','-movflags','+faststart',root/'Builds/Enceladus.mp4'],check=True)
