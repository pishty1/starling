"""Read only Starling's current process. A lack of samples is never a pass."""
from pathlib import Path
import os, re, subprocess, sys

adb = os.environ.get("ADB", "/Applications/Unity/Hub/Editor/6000.3.28f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb")
def read(*args):
    return subprocess.check_output([adb, *args], text=True)

def report(data):
    offsets = re.findall(r'Eye offset from seat \(m\) \(([^)]+)\)', data)
    if offsets:
        print("Latest eye offset in metres", offsets[-1])
    else:
        print("No settled seat measurement")
    samples = {}
    for phase,fps,slow,total in re.findall(r'Starling \| ([A-Z ]+) \| ([0-9.,]+) fps, (\d+)/(\d+) frames',data):
        samples.setdefault(phase, []).append((float(fps.replace(',','.')), int(slow), int(total)))
    for phase, rows in samples.items():
        fps, slow, total = zip(*rows)
        print(f"{phase} | {len(rows)} windows | lowest 5 s average {min(fps):.1f} fps | {sum(slow)}/{sum(total)} frames over 21 ms")
    if not samples:
        print("No five-second performance window")
    return bool(offsets and samples)

if __name__ == "__main__":
    if len(sys.argv)>1:
        data=Path(sys.argv[1]).read_text()
    else:
        pid=read("shell","pidof","com.skyborne.starling").strip()
        if not pid.isdecimal():
            sys.exit("Expected one running Starling process")
        data=read("logcat","-d","--pid="+pid,"-s","Unity:I")
    sys.exit(0 if report(data) else 1)
