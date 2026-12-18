"""Run from Starling with the path to hygdata_v40.csv.gz. See Credits.txt."""
import csv, gzip, math, struct, sys

with gzip.open(sys.argv[1], 'rt') as src, open('Assets/Resources/Flight/BrightStars.bytes','wb') as out:
    for star in csv.DictReader(src):
        mag = float(star['mag'])
        if star['id']=='0' or mag>6.5:
            continue
        a,d = float(star['rarad']),float(star['decrad'])
        out.write(struct.pack('<5f',math.sin(a)*math.cos(d),-math.sin(d),math.cos(a)*math.cos(d),mag,float(star['ci'] or .6)))
    print(out.tell()//20, 'stars')
