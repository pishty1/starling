"""Tileable hoarfrost density and grain field for the windscreen material."""
import numpy as np
from pathlib import Path
rng=np.random.default_rng(241)
w,h=2048,512
field=np.zeros((h,w))
def noise(n):
    knots=rng.random((h//n+1,w//n+1))
    knots[:,-1]=knots[:,0]
    x=np.arange(w)/n;y=np.arange(h)[:,None]/n
    a=x.astype(int);b=y.astype(int)
    x-=a;y-=b
    return (knots[b,a]*(1-x)+knots[b,a+1]*x)*(1-y)+(knots[b+1,a]*(1-x)+knots[b+1,a+1]*x)*y
def sprig(x,y,angle,size,depth):
    n=int(size*1.3)+1
    t=np.linspace(0,size,n)
    curve=angle+rng.uniform(-.09,.09)*t/size
    X=x+t*np.sin(curve);Y=y+t*np.cos(curve)
    ok=(Y>=0)&(Y<h)
    np.maximum.at(field,(Y[ok].astype(int),X[ok].astype(int)%w),(.54+.15*depth)*(1-.42*t[ok]/size))
    if depth:
        for j in range(1,8):
            k=int(n*j/9)
            for side in [-1,1]:
                sprig(X[k],Y[k],angle+side*1.047,size*rng.uniform(.27,.64)*(1-j/10),depth-1)
for i in range(170):
    sprig(rng.uniform(0,w),rng.uniform(-30,35),rng.uniform(-.86,.86),rng.uniform(32,265),2)
grain=noise(1)
body=.42*noise(128)+.25*noise(64)+.14*noise(16)+.1*noise(4)+.09*grain
crystals=field*.72+.07*sum(np.roll(field,n,axis=a) for a in (0,1) for n in (-1,1))
frost=np.clip(.75*crystals+.8*body+.15*grain,0,1)
out=Path('Assets/Resources/Flight/Rime.bytes')
out.write_bytes((frost*255).astype(np.uint8).tobytes())
