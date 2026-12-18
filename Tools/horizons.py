"""Regenerate the offline, geometric, Saturn-centred ICRF state table."""
from pathlib import Path
import struct, sys, urllib.request
root=Path(__file__).resolve().parents[1]
def states(body,step,file):
    url=("https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND=%27"+body+
         "%27&CENTER=%27500%40699%27&MAKE_EPHEM=YES&EPHEM_TYPE=VECTORS&REF_PLANE=FRAME"
         "&START_TIME=%272005-07-13%27&STOP_TIME=%272005-07-17%27&STEP_SIZE=%27"+step+
         "%27&VEC_TABLE=2&CSV_FORMAT=YES&OBJ_DATA=NO")
    text=Path(file).read_text() if file else urllib.request.urlopen(url).read().decode()
    assert 'ICRF' in text and 'KM-S' in text and 'Saturn (699)' in text
    assert ('Enceladus (602)' if body=='602' else 'Sun (10)') in text
    lines=text.split('$$SOE')[1].split('$$EOE')[0].strip().splitlines()
    result=[]
    seconds=600 if step=='10m' else 3600
    for i,row in enumerate(lines):
        cols=row.split(',')
        assert abs(float(cols[0])-2453564.5-i*seconds/86400)<1e-8
        result.append(struct.pack('<6d',*map(float,cols[2:8])))
    assert len(result)==345600//seconds+1
    return b''.join(result)
files=sys.argv[1:] or [None,None]
(root/'Assets/Resources/Flight/Horizons.bytes').write_bytes(states('602','10m',files[0])+states('10','1h',files[1]))
