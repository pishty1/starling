"""Build the offline ICRF table. Download sequentially with caching for Horizons."""
from pathlib import Path
import datetime,sys,struct,subprocess,math
root=Path(__file__).resolve().parents[1]
cache=Path(sys.argv[1]);cache.mkdir(exist_ok=True)
epoch=datetime.datetime(2005,7,13)
def query(name,target,center,a,b,step):
    def fmt(t):return (epoch+datetime.timedelta(days=t)).strftime('%Y-%m-%d%%20%H%%3A%M')
    url=(f"https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND=%27{target}%27&CENTER=%27500%40{center}%27"
         f"&MAKE_EPHEM=YES&EPHEM_TYPE=VECTORS&REF_PLANE=FRAME&START_TIME=%27{fmt(a)}%27&STOP_TIME=%27{fmt(b)}%27"
         f"&STEP_SIZE=%27{step}%27&VEC_TABLE=1&CSV_FORMAT=YES&OBJ_DATA=NO")
    f=cache/name
    if not f.exists():
        subprocess.run(['curl','-sSfL','--retry','3',url,'-o',str(f)+'.tmp'],check=True)
        if '$$EOE' not in Path(str(f)+'.tmp').read_text():raise ValueError(Path(str(f)+'.tmp').read_text()[:600])
        Path(str(f)+'.tmp').rename(f)
    text=f.read_text()
    assert 'ICRF' in text and 'KM-S' in text and f'({target})' in text and f'({center})' in text
    data=[]
    for line in text.split('$$SOE')[1].split('$$EOE')[0].strip().splitlines():
        c=line.split(',')
        data.append([float(c[0])-2453564.5]+list(map(float,c[2:5])))
    print(name,len(data),flush=True)
    return data
def grid(rows,rate):
    assert len(rows)==10980*rate+1
    assert all(abs(r[0]+10-i/rate)<1e-8 for i,r in enumerate(rows))
    return b''.join(struct.pack('<3d',*r[1:]) for r in rows)
earth=grid(query('earth',399,10,-10,10970,'1d'),1)
saturn=grid(query('saturn6',699,10,-10,10970,'6h'),4)
moon=[]
for i in range(3):
    moon+=query('moon'+str(i),602,699,i*3660-10,(i+1)*3660-10,'2h')[int(i>0):]
raw=grid(moon,12)+earth+saturn
checks=[]
for target,center in [(602,699),(399,10),(699,10),(699,399)]:
    for row in query('verify%d-%d'%(target,center),target,center,.375,10957,'73d'):
        checks.append(','.join(map(str,[target,center]+row)))
(root/'Tests/Solar-check.csv').write_text('\n'.join(checks)+'\n')
(root/'Assets/Resources/Flight/Solar.bytes').write_bytes(raw)

# Independent comparison dates for the DE440s reader, including the
# historical Earth departure before the start of the Saturn table.
checks=[]
for target,center in [(199,10),(299,10),(4,10),(5,10),(6,10),(7,10),(8,10),(301,399),(399,10)]:
    for row in query('planet%d-%d'%(target,center),target,center,-2400.625,10957,'359d'):
        checks.append(','.join(map(str,[target,center]+row)))
(root/'Tests/Planets-check.csv').write_text('\n'.join(checks)+'\n')
