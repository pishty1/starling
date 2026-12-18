"""Extract type 2 ICRF coefficients from JPL DE440s. No network required by the player.
curl -fLO https://naif.jpl.nasa.gov/pub/naif/generic_kernels/spk/planets/de440s.bsp
python3 Tools/planet_data.py de440s.bsp
"""
import struct,sys
from pathlib import Path
src=Path(sys.argv[1]).read_bytes()
assert src.startswith(b'DAF/SPK ') and src[88:96]==b'LTL-IEEE'
root=Path(__file__).resolve().parents[1]
out=root/'Assets/Resources/Flight/Planets.bytes'
off=(struct.unpack_from('<i',src,76)[0]-1)*1024
segments={}
for j in range(int(struct.unpack_from('<d',src,off+16)[0])):
    _,_,body,parent,frame,kind,start,end=struct.unpack_from('<ddiiiiii',src,off+24+40*j)
    if body not in [1,2,3,4,5,6,7,8,10,301,399]: continue
    assert kind==2 and frame==1 and parent==(3 if body in (301,399) else 0)
    epoch,step,n,count=map(int,struct.unpack_from('<4d',src,(end-4)*8))
    a=(-4000*86400-epoch)//step
    b=(14000*86400-epoch)//step+1
    assert 0<=a<b<count
    segments[body]=struct.pack('<iddii',body,epoch+a*step,step,n,b-a)+src[(start-1+a*n)*8:(start-1+b*n)*8]
assert len(segments)==11
out.write_bytes(b''.join(segments.values()))
print(out,out.stat().st_size)
