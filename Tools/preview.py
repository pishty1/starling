"""Encode the most recent five-second flyby of each planet from CabinReview."""
from pathlib import Path
from subprocess import run

root=Path(__file__).resolve().parents[1]
take=max((root/'Builds/Preview').glob('Take-*'),key=lambda p:p.name)
assert len(list(take.glob('*.jpg')))==720
# Fade through the same dark blue used when switching stops.
video=['scale=in_range=full:out_range=tv','format=yuv420p']
for frame in range(0,720,120):
    video += [f'fade=t=in:s={frame}:n=8:c=0x030717:enable=between(n\\,{frame}\\,{frame+8})',f'fade=t=out:s={frame+111}:n=8:c=0x030717:enable=between(n\\,{frame+111}\\,{frame+119})']
run(['ffmpeg','-hide_banner','-loglevel','error','-y','-framerate','24','-i',take/'%04d.jpg',
     '-i',root/'Assets/Resources/Flight/CabinAir.wav','-vf',','.join(video),
     '-af','volume=0.85,afade=in:d=0.6,afade=out:st=28.8:d=1.2','-t','30',
     '-c:v','libx264','-crf','16','-preset','fast','-c:a','aac','-b:a','128k','-movflags','+faststart',
     root/'Builds/Starling.mp4'],check=True)

# Optional ten-second editor demonstration. The chime pitch matches Helm.Press.
hands=sorted((root/'Builds/Preview').glob('Touch-*'))
if hands:
    src=hands[-1]
    assert len(list(src.glob('*.jpg')))==240
    vf=['scale=in_range=full:out_range=tv','format=yuv420p']
    for start in (0,120):
        vf += [f'fade=t=in:s={start}:n=7:c=0x030717:enable=between(n\\,{start}\\,{start+7})',
               f'fade=t=out:s={start+112}:n=7:c=0x030717:enable=between(n\\,{start+112}\\,{start+119})']
    audio=['[1:a]volume=0.85[air]']
    for j,(frame,key) in enumerate([(31,3),(84,5),(151,7),(204,7)]):
        audio += [f'[2:a]asetrate={round(24000*(.91+.047*key))},aresample=24000,volume=0.21,adelay={round(frame/24*1000)}[t{j}]']
    audio += ['[air][t0][t1][t2][t3]amix=inputs=5:duration=first:normalize=0,afade=in:d=0.5,afade=out:st=9.3:d=0.7[mix]']
    run(['ffmpeg','-hide_banner','-loglevel','error','-y','-framerate','24','-i',src/'%04d.jpg',
         '-i',root/'Assets/Resources/Flight/CabinAir.wav','-i',root/'Assets/Resources/Flight/Touch.wav',
         '-filter_complex',';'.join(audio),'-map','0:v','-map','[mix]','-vf',','.join(vf),'-t','10',
         '-c:v','libx264','-crf','16','-preset','fast','-c:a','aac','-b:a','128k','-movflags','+faststart',
         root/'Builds/Starling-hands.mp4'],check=True)
