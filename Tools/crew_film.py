"""Encode the latest editor crew demonstration with the cabin sound mix."""
from pathlib import Path
import subprocess
root=Path(__file__).resolve().parents[1]
frames=max((root/'Builds/Preview').glob('Crew-*'))
assert len(list(frames.glob('*.jpg')))==360
audio=root/'Assets/Resources/Flight'
filters=['scale=in_range=full:out_range=tv','format=yuv420p']
for a,b in [(0,168),(168,264),(264,360)]:
    filters.extend([f'fade=t=in:s={a}:n=5:c=0x030717:enable=between(n\\,{a}\\,{a+5})',
                    f'fade=t=out:s={b-7}:n=6:c=0x030717:enable=between(n\\,{b-7}\\,{b-1})'])
sound=('[1:a]volume=0.7[air];[2:a]asetrate=34080,aresample=24000,volume=0.19,adelay=5220[locked];'
       '[air][locked]amix=inputs=2:duration=first:normalize=0,afade=in:d=0.45,afade=out:st=14.3:d=0.7[a]')
subprocess.run(['ffmpeg','-loglevel','error','-y','-framerate','24','-i',frames/'%04d.jpg',
    '-i',audio/'CabinAir.wav','-i',audio/'Touch.wav','-vf',','.join(filters),'-filter_complex',sound,
    '-map','0:v','-map','[a]','-t','15','-c:v','libx264','-preset','fast','-crf','16','-c:a','aac',
    '-b:a','128k','-movflags','+faststart',root/'Builds/Starling-crew.mp4'],check=True)
