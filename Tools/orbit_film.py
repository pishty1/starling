"""Encode the fixed-camera Unity recording of one sidereal period."""
from pathlib import Path
import sys
title="Hologram" if "--map" in sys.argv else "Solar" if "--solar" in sys.argv else "Orbit"
from subprocess import run

root=Path(__file__).resolve().parents[1]
source=max((root/'Builds/Preview').glob(title+'-*'))
assert len(list(source.glob('*.jpg')))==600
run(['ffmpeg','-v','error','-y','-framerate','24','-i',source/'%04d.jpg',
     '-stream_loop','-1','-i',root/'Assets/Resources/Flight/CabinAir.wav',
     '-vf','scale=in_range=full:out_range=tv,format=yuv420p',
     '-af','volume=0.4,afade=in:d=0.4,afade=out:st=24:d=1','-t','25',
     '-c:v','libx264','-preset','fast','-crf','16','-c:a','aac','-b:a','128k',
     '-movflags','+faststart',root/'Builds'/(title+'.mp4')],check=True)
