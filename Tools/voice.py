"""Render offline computer cues using Piper and en_US-ljspeech-medium."""
from pathlib import Path
import sys, wave
from piper import PiperVoice
voice = PiperVoice.load(sys.argv[1])
folder = Path('Assets/Resources/Flight/Computer')
folder.mkdir(exist_ok=True)
for line in """pad|Welcome aboard Starling. Set launch azimuth and lift thrust in the green.
ready|Both channels locked. Flight, you're clear.
count|Ignition sequence started.
lift|Liftoff. Tower clear.
space|One hundred kilometers. Climbing to orbital altitude.
insert|At apogee. Set the burn angle and velocity change to raise our low point.
park|Circular orbit confirmed. Four hundred and twenty kilometers.
inject|Lunar window open. Set a forward burn to reach the Moon.
depart|Injection complete. We're outbound.
moon|Lunar flyby. Watch the starboard window.
transfer|On course for Saturn. Advancing mission time.
saturn|Saturn ahead. Approaching the Cassini division.
field|One control before entry. Slide the amber lever to the right to raise the ice shield.
cross|Field online. Watch the ice pass above us.
bus|Power bus overloaded. Drive limited. Press the amber breaker to isolate the bus.
pump|Coolant pump stalled. Press the amber button to start the spare.
restored|Reserve power stable. Resuming course for Enceladus.
ice|Approaching the south pole. Look for vapor rising from the fractures.
survey|Survey hold. Align the scanner and tune the spectrometer.
descent|Descending. Adjust trim and braking to clear the ridge.
ridge|Holding above the ridge. Check both rails.
final|Ridge clear. Line up with the landing site.
hover|Hover stable. Extend the landing gear.
gear|Landing gear locked.
land|Landing clearance received. Starting the flare.
surface|Touchdown. Select a deposit and match drill power. Wait for a quiet vent for a larger sample.
core|Core sealed. Select another deposit.
done|All three minerals secured. Well flown, crew.
map|Point at a world and pinch to inspect it. Hold and drag to turn the map, or move your hand closer to zoom in.
hold|Flight paused.
resume|Resuming flight.
reject|Check the green targets before committing.
drill|Drill engaged.""".splitlines():
    name, text = line.split('|')
    with wave.open(str(folder / (name + '.wav')), 'wb') as output:
        voice.synthesize_wav(text, output)
