# Starling 0.20.0

A hands-only Quest shuttle with a two-seat cockpit. Start seated and face forward while the cabin settles around you. The display is angled up, about half a metre from your eyes. Look down for the controls or turn to watch a planet pass along the curved canopy.

![View from the Starling cockpit](Docs/Views/bridge.jpg)

[Download Starling.apk for Quest](https://github.com/pishty1/starling/releases/latest/download/Starling.apk) · [Installation instructions and checksum](https://github.com/pishty1/starling/releases/latest) · [Build and run on Quest](#run) · [Chairs](Docs/Views/crew.jpg)

## Flying the expedition

[Helm and clocks](Docs/Views/helm-clocks.jpg) · [Stratosphere](Docs/Views/limb-20.jpg) · [Orbital view](Docs/Views/launch-49.jpg) · [Return](Docs/Views/descent.jpg)

**1X** starts with the headset’s UTC time. An active second in the expedition advances Earth time by one second. **Hold**, sleep and tracking loss suspend the flight. **Lapse** and **Fast** play through a variable amount of simulated time per real second. They follow the same physical trajectory. The separate surface orbit control can also advance station time. The transfer lasts 2,170 simulated days, so use Lapse after the second burn for a roughly 70-second solar coast or Fast for about 23 seconds. Choose 1X to resume ordinary seconds at the new date.

Tap **Helm / Clocks** below Solar Map. Left and Right change yaw by 15 degrees, Up and Down change pitch by 10 degrees, and Bank L and Bank R roll by 10 degrees. The exterior turns smoothly around the seated observer. **Align** restores the flight director’s framing. These offsets steer the nose independently of the guided trajectory. In multiplayer Flight owns the shared attitude and time controls. Both headsets need version 0.20.0 (protocol 14).

**Return to Pad 07** appears on the Helm page at the first 420 km insertion stop, before the first burn. The alternative is to continue toward Saturn. The return uses the outbound altitude profile in reverse with time running forward. Cape Meridian (28.5° N, 80.6° W) and the Enceladus south polar vent field are fixed destinations. You can observe the other planets from the shuttle or in the separate tour. The [atmosphere](https://science.nasa.gov/earth/earth-atmosphere/earths-atmosphere-a-multi-layered-cake/) uses two cloud heights, a spherical horizon, and an exponential density approximation. Port scenery and weather are authored. No contemporaneous satellite or meteorological feed is required.

The flight clock compares the shuttle’s proper time to a sea-level Earth reference in a heliocentric frame. It integrates the special-relativistic factor sqrt(1 − v²/c²) and first-order gravitational contributions from the Sun, Earth and Saturn. The offset is signed in milliseconds. The estimate uses the Earth centre’s orbital speed, omits surface rotation in the reference rate, and does not model every gravity source. See [NIST’s discussion of clock shifts](https://www.nist.gov/publications/relativity-and-optical-clocks). Changing the calendar directly is an observation shortcut and does not simulate an intervening flight.

## Surface detail and Quest performance

[Spaceport](Docs/Views/pad.jpg) · [Service arm](Docs/Views/port-detail.jpg) · [Harbour](Docs/Views/harbour.jpg) · [Landing](Docs/Views/touchdown.jpg) · [Mineral bed](Docs/Views/ice-detail.jpg) · [Systems seat](Docs/Views/touchdown-systems.jpg)

The route has two fixed sites. Loading follows the mission phase and altitude. The shuttle keeps a coarse orbital mesh, cockpit, animated service arms, drill and small effects available throughout. Six Earth layers and sixteen Enceladus layers load separately. At normal detail these are the approach thresholds in metres. A layer unloads at 1.35 times its load altitude or on leaving its destination.

| Location | Content | Load below |
|---|---|---:|
| Cape Meridian | Port and coast | 3,600 m |
| Cape Meridian | Instanced perimeter lights, apron, moving carrier and pipes | 740 / 670 / 390 / 175 m |
| Enceladus | Global maps | During Saturn transfer |
| Enceladus | Two local Cassini images | 1,500,000 m |
| Enceladus | Ridges and dense landing mesh | 4,800 / 3,200 m |
| Enceladus | Contact shadows and broken fault walls | 1,200 / 890 m |
| Enceladus | Four sectors each of shards and small fragments | 145 / 60 m |

Two 8K Earth maps stream in for launch and return, with 2K fallbacks. These and the four lunar image maps use Unity mip streaming. The local cracks and shadows come from a baked 64 m square mask. Faceted plates, minerals, lighting, plume timing, the port and coastal weather are illustrative. The surface geometry is visual and does not change navigation, clearance, drill coordinates or network state.

Every five seconds on Quest the log reports frame timing, resident layers and the detail multiplier. A sample below 69 fps or above 4% of frames over 21 ms reduces optional ranges. At the lowest setting the smallest ice fragments unload. Three consecutive samples over 71 fps with fewer than 1% late frames restore one step. Both seats use the same scene and each headset manages its own budget.

Use **Starling → Bake surface layers** after changing the generators in IceShelf, PolarLandscape, Spaceport or PortDetail. The generated assets live under `Assets/Resources/Flight/Sites`. Run `SurfaceBake.Review -ice -testHands` in place of `CabinReview.Run -ice -testHands` to regenerate and test together. The review exercises asynchronous loads and cancellation, then uses synchronous loads for deterministic snapshots. `StarlingBuild.SiteTrial` produces a temporary `SurfaceTrial.apk` starting on Enceladus for device timing. It shares the package ID with the game. Reinstall the normal `StarlingBuild.Quest` package after testing to start on Earth.

## Instrument design

[Launch consoles](Docs/Views/launch-panels.jpg) · [Flight](Docs/Views/Flight-glass.jpg) · [Systems](Docs/Views/Systems-glass.jpg) · [Overhead](Docs/Views/overhead-Systems.jpg)

Starling’s instrument banks use a black background, swept amber and violet headers and condensed lettering. The numbered tabs identify the station and instrument. Green bands remain the calibration targets. Run `/usr/bin/python3 Tools/instruments.py --helm` on macOS with Pillow, NumPy and DIN Condensed Bold to regenerate just the display atlas and glyph widths. Live graphics are drawn in the Helm scripts.

## Cabin controls

[Cabin commands](Docs/Views/comfort.jpg) · [Sun visor](Docs/Views/sunshade.jpg) · [Frosted glass](Docs/Views/rime.jpg) · [Heated glass](Docs/Views/clear-glass.jpg)

On either console, find **Visor**, **Defrost** and **Lamps** directly above **Mute** and **Hands**. Touch the glass with your index finger or aim and pinch. Each command shows its current setting. If the crew keypad is open, tap **Back** to return to these commands. These optional comfort settings apply locally to your headset. Neither player needs to adjust them to progress.

* **Visor** lowers a smoked shade over the upper canopy. Press again to retract it.
* **Defrost** warms the glass and clears the edges. Switch it off and the frost gradually returns in cold conditions. There is a little mist on the pad.
* **Lamps** switches between reading and dim light.

The two dials on the centre spine follow thrust and temperature. Listen for individual taps on the hull during the ring crossing, a soft fan with the heater on and a motor as the visor moves. **Mute** also silences those sounds. These effects are simulated for atmosphere. The glass remains transparent at eye level and frost never blocks the controls.

To rebuild the procedural frost field, run `/usr/bin/python3 Tools/frost.py` with NumPy installed. For the cockpit demonstration, add `-ice -testHands -comfortFilm` to the Unity review and run `/usr/bin/python3 Tools/comfort_film.py`. The editor drives virtual fingertips through the regular contact logic and uses scripted camera angles. The stereo preview uses exported game sounds mixed for the recording.

## Enceladus expedition

[Saturn](Docs/Views/ice-24.jpg) · [Polar descent](Docs/Views/ice-96.jpg) · [Touchdown](Docs/Views/touchdown.jpg) · [Sampler](Docs/Views/coring.jpg)

The shuttle starts on [Launch Pad 07](Docs/Views/pad.jpg) at the fictional Cape Meridian spaceport on Earth. Sit facing forward as the cockpit appears. To realign the seat, look straight ahead, hold a thumb-to-index pinch on **both** hands together for about 1.5 seconds, then release. Aim away from buttons while doing this. Once calibrated, looking behind you, leaning, pausing or briefly losing tracking leaves the seat fixed. Use the same two-hand gesture after a tracking origin change.

**Launch from Earth.** The shuttle stays on the pad while you settle in or connect a second headset. On the [centre panel](Docs/Views/departure.jpg), Flight slides **Launch Azimuth** into green. Systems sets **Lift Thrust** into green. Flight taps **Launch**. Solo players use both rails. The service arms swing clear during a five-second countdown. Watch the steam roll out as the shuttle lifts past the towers. The display shows altitude above the pad and vertical speed along the guided path. The shuttle climbs through the clouds and reaches [Earth orbit](Docs/Views/earth.jpg) at 420 km. Look for the relay passing on your left and another shuttle on your right.

**Fly the two burns.** At apogee, the simulation waits for Flight to set pitch and Systems to set the change in speed. The left display plots the predicted Earth orbit and shows the required velocity change. Slide both controls into green and tap **Execute Burn**. The [first burn](Docs/Views/insertion.jpg) raises the low point from 160 km to 420 km. After 1,600 simulated seconds in circular orbit the [second burn](Docs/Views/injection.jpg) raises the high point to 428,629 km altitude. The shuttle leaves that ellipse for a guided lunar pass before it reaches the high point. These are instantaneous changes in velocity. Off-target solutions can be previewed and the computer blocks unsafe departures.

**Cabin computer.** Tap the coloured phase heading above the mission controls to repeat the current instruction. The computer responds to hand-operated controls, acknowledges a lock and announces flight events. **Mute** silences all cabin sounds. The dialogue plays locally without recording speech. To regenerate it, use Python with piper-tts 1.9.2 and run `python Tools/voice.py /path/to/en_US-ljspeech-medium.onnx` with the matching JSON alongside the model.

**Cabin light.** The directional sky and coloured bounce follow the simulated Sun and nearby worlds. The reflected colour shifts from blue near Earth to warm light near Saturn and cool light over the ice. Solar eclipses reduce the sunlight while the cabin lamps stay under crew control. This is an approximation for the headset.

Earth recedes and the [Moon](Docs/Views/earth-39.jpg) passes the canopy at a closest altitude of 3,163 km. The launch takes 540 simulated seconds. After the lunar flyby, a solar coast covers 2,170 days. At 1X, allow five seconds for the countdown and nine minutes to reach the first burn. Both burns and crew decisions stop the route until you are ready.

**Look behind you.** The [rear observation window](Docs/Views/aft.jpg) sits above the bunk. It opens onto the same live scene as the canopy. The lower head cushions leave a sightline from either seat.

**Find the shuttle.** The map starts hidden to keep the windshield clear. When enabled, the [hologram](Docs/Views/holo-transfer.jpg) floats 46 cm in front of your own seat, 2.8 cm below seated eye height. Keep a hand low in view of the headset, aim and pinch. There is no need to reach the projection or support it with a hand. Tap **HOLO OFF** or **HOLO ON** directly on the [task panel](Docs/Views/departure.jpg). **Solar Map** shows the projection and opens its controls. Tap **Next View** for [all eight planets](Docs/Views/full-system.jpg), the [inner planets](Docs/Views/inner-system.jpg) and, near a destination, the [Earth–Moon system](Docs/Views/lunar-system.jpg) or [Saturn and Enceladus](Docs/Views/saturn-system.jpg). The base shows the radius of each view. The mint marker tracks the shuttle. Each projection uses a single linear scale in three dimensions. The markers are enlarged, so nearby bodies can overlap in the widest view. **Back to Task** leaves it available for one-handed pointing and zoom.

**Carry the map.** Open Solar Map and press **Palm** with the hand you want to use for pointing. Lift your opposite hand to carry the [projection](Docs/Views/palm-map.jpg). Aim and pinch with the free hand. Close the chart to keep holding the map over the task page. If tracking drops, the projection returns to your seated position until tracking resumes. Press **Front** to keep it in front of you.

**Identify planets.** Tap **Labels** next to Helm / Clocks on the task page. Each [diamond](Docs/Views/planet-labels.jpg) marks a planet’s geometric bearing within about 40° either side of the nose and 25° vertically. Names separate when directions overlap. These are navigation cues, including targets too dim to see or behind another body. Tap again to hide them. This setting is local to your seat.

The sky uses 8,920 fixed HYG catalogue stars to magnitude 6.5 with approximate colours and boosted brightness. The diffuse Milky Way remains illustrative. Pad 07 keeps its daylight lighting regardless of local time. The atmosphere and orbital sky share a solar disc, which moves to the calculated solar bearing after the first orbital burn. The flight director carries a continuous Saturn-facing attitude along the transfer, with manual helm offsets layered on top.

**Inspect the map.** While the hologram is visible, aim at a planet or its name and briefly pinch to read the range. Tap **Zoom +** to [centre and follow it](Docs/Views/zoom-saturn.jpg). Each press halves the displayed radius. **Zoom −** doubles the radius. To explore an empty area, aim at the disc, pinch and pull toward your chest. Push away to widen the view. Drag sideways to rotate. The projection stays within reach from 0.5× to 64×. At 1× and wider the chart returns to its original centre. **Reset** clears focus, zoom, rotation and selection. Pinching both hands is reserved for recentering. Each seat has independent settings.

[Read the solar system validation results](Tests/Accuracy.md).

**Through Saturn’s rings.** The first extra job appears only at Saturn. Either seat can slide the raised amber [shield lever](Docs/Views/field.jpg) to the right with a fingertip or aim and pinch-drag. The shuttle waits until the lever latches. The computer then takes you through the [Cassini Division](Docs/Views/cassini-16.jpg) at about 119,500 km from Saturn’s centre. Watch the gap pass the side windows. A local layer of 2,750 faceted fragments replaces the distant ring texture near the plane. The cleared corridor, ice distribution and protective field are fictional. This guided path uses compressed time with a slower crossing, and does not simulate individual particle orbits or collisions. See [NASA’s Saturn ring table](https://nssdc.gsfc.nasa.gov/planetary/factsheet/satringfact.html) for the ring regions.

**One fault per crossing.** The field draws power and heats the coolant. Watch bus load, reserve, temperature and stress. Engine, reactor, shield and cooling calibration affect these readings and the drive limit. Calibration remains optional. When the computer reports a stalled pump or overloaded bus, press the [raised amber control](Docs/Views/breaker.jpg) once to start the spare or isolate the bus. Either seat can respond. The shuttle slows, then holds automatically if you need more time. There is no failure timer. Open **Task** if you switched away. The repair clears the limiter and the shuttle continues to Enceladus.

After the rings fall behind, Enceladus appears below Saturn and fills the canopy. On the inbound leg the altitude display measures clearance to the ice. Use **Lapse** to advance the approach, **1X** to inspect the scenery or **Hold** for a break. Sampling takes five seconds.

1. **Survey at 12 km.** Slide the upper white marker into the green band to aim the scanner. Match the spectrometer on the lower rail. Tap **Descend**.
2. **Clear the ridge.** Flight trims out sideways drift on the upper rail. Systems adjusts braking on the lower rail. Move both white markers into green. If either setting is off at about 710 m, the shuttle holds until both are correct. The targets change once you clear the ridge.
3. **Line up and land.** Match the new targets for the pad. At 42 m, Systems taps **Deploy Gear**. Wait for the struts to lock, then Flight taps **Land**. The shuttle flares automatically. Watch the twin lights sweep across the ice and the thrusters scatter frost just before touchdown. [Ridge controls](Docs/Views/ridge.jpg) · [Final approach](Docs/Views/wash.jpg)
4. **Extract three samples.** Move the upper slider to a coloured deposit. Amber marks halite, mint marks silica and violet marks soda ash. Match drill power below. Tap **Extract** and watch the arm lift and stow the sample. The overhead display shows vent activity. A quiet interval yields two grams instead of one. The cycle takes five seconds. Repeat for each remaining colour.
5. **Check storage.** The manifest shows all three sealed samples and their combined mass. Try for six grams, or simply stay on the surface and look around. **Fly Again** starts a fresh run.

With two headsets, Flight handles the upper rail and flight confirmations, while Systems sets the lower rail and extends the gear. With one headset either seat can do everything. Both headsets need version 0.20.0. Use **Ship** to reveal all six calibration instruments and **Task** to return to the expedition. Tap **Tour** twice to leave the mission and return to the original route at Saturn. From the tour, use **Hands → Enceladus Mission** to begin again. Leaving the mission or restarting clears the current cargo.

### Watch a full orbit

[View from the south pole](Docs/Views/touchdown.jpg)

After the Earth departure, the upper left task panel at either seat shows a north-pole view of the orbit. White marks Enceladus, gold indicates the direction to the Sun. The chart enlarges the moon marker. The readings give centre-to-centre range, Saturn-relative speed and the simulation clock in TDB. The centre panel separately shows clearance above the moon. Choose **Ship** to use the ordinary calibration instrument underneath.

At the 12 km survey, 42 m hover or landing, tap **Set 600x** on the orbit display. Flight controls the shared clock in paired play. One revolution takes about 3 minutes 17 seconds at that setting. **Set 1x** restores real time. **Hold** freezes the orbit as well as flight progress. Starting a descent or extraction restores normal station time. Sampling and vent cycles stay at gameplay speed. The arrival epoch is computed from the launch date.

From the south pole, Saturn stays on approximately the same bearing as the sky turns. Its apparent equatorial diameter is about 29 degrees. Only part of the disc clears the local hills. Watch the sunlight move across the ice, the shadow on Saturn change and the speed rise near closest approach. The [NASA overview](https://science.nasa.gov/saturn/moons/enceladus/) explains tidal locking and the 32.9-hour period.

### Earth, Saturn and Enceladus

[Solar controls](Docs/Views/solar-map.jpg) · [Polar night](Docs/Views/polar-night.jpg)

The flat **Solar Map** chart shows Earth, Saturn and the transfer in ecliptic projection. The adjacent readouts give distances from the shuttle to the centres of Earth, Saturn and the Sun, the shuttle’s speed relative to the Sun and approximate one-way light time to Earth. **AU** is the astronomical unit, 149,597,870.7 km. Altitudes on the flight panel are above the reference surface. **M/S UP** measures vertical speed above Earth, while **KM/S SUN** measures the full heliocentric velocity. Playback speed changes the rate at which simulated time passes. The simulation date and transfer days per second show that compression.

The flight uses the launch epoch to solve the Earth–Moon and Saturn encounters. The Solar Map **Dates** page is available for the host at stationary Enceladus checkpoints. Calendar stepping is limited to the period between the planned arrival and the end of the ephemeris. Start returns to the planned epoch for that phase. Current UTC is clamped to that same interval.

### Data and limits

For the solar hologram, the game evaluates position coefficients from [JPL DE440s](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/spk/planets/) in double precision. Earth and the Moon use the Earth–Moon barycentre and local offsets. Other system markers use planetary system barycentres, with Saturn transitioning to its centre at arrival. The inclined orbit guides are instantaneous two-body ellipses fitted to the positions and velocities. Positions come directly from the tables. To rebuild the offline subset, run `python3 Tools/planet_data.py /path/to/de440s.bsp`. The editor compares 342 additional vectors with Horizons.

The shuttle’s solar coast solves Lambert’s problem between the moving departure and arrival positions, then propagates a two-body orbit using [JPL’s solar gravitational parameter](https://ssd.jpl.nasa.gov/astro_par.html). It omits planetary perturbations, propellant constraints and detailed burn dynamics. The launch, lunar pass and powered Saturn approach are time-scaled game trajectories with idealised changes in velocity at phase boundaries. The hologram uses their modelled positions. The view through the canopy retains cinematic framing.

The mission uses offline [JPL Horizons](https://ssd.jpl.nasa.gov/horizons/) geometric ICRF vectors from 13 July 2005 to 13 July 2035 TDB. The table includes extra samples at each end. Enceladus (602) is sampled every two hours relative to Saturn (699). Saturn and Earth (399) are measured from the Sun (10) every six hours and every day respectively. Interpolation uses 16 neighbouring points in double precision. Positions are subtracted before converting to the local rendering frame. [NAIF pck00011](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/pck/pck00011.tpc) supplies the body orientation models and Saturn’s radii.

The Sun and Earth directions include the shuttle’s displacement. The date changes solar size, lighting, ring shadows and the seasons. A ray test against flattened Saturn approximates eclipses at the moon’s centre. It omits ring eclipses on the moon, atmospheric refraction and local eclipse timing across the disc. The map’s light time divides simultaneous separation by light speed. It does not iteratively solve signal travel. Now uses UTC plus approximately 69 seconds for TDB. The sky art is illustrative. The orbit data does not describe the fictional shuttle trajectory.

Run `python3 Tools/solar_data.py /private/tmp/star-ephemeris` to regenerate the tables and test samples through the [Horizons API](https://ssd-api.jpl.nasa.gov/doc/horizons.html). The Unity review with `-ice -testHands` compares 604 independent times and vectors across all 30 years, including direct Earth-centred Saturn queries. It also checks the original 96 high-cadence moon samples, full orbital sweeps, solar seasons, eclipse geometry, the clock controls and linked seats. For the recordings add `-orbitFilm -solarFilm -mapFilm` and run `python3 Tools/orbit_film.py`, `python3 Tools/orbit_film.py --solar` and `python3 Tools/orbit_film.py --map` after Unity exits. The editor compresses each demonstration into 600 frames.

### How the descent works

The [USGS Cassini mosaic](https://astrogeology.usgs.gov/search/map/enceladus-cassini-global-mosaic-100m-schenk) and [stereo elevation model](https://astrogeology.usgs.gov/search/map/enceladus-cassini-global-dem-200m-schenk) by Schenk and McKinnon use a common map frame. The reference radii are 256.2, 251.4 and 248.6 km. Elevations are measured relative to that ellipsoid. The input images have 100 m and 200 m pixel spacing respectively. The game resamples them for Quest. An 8192 by 4096 atlas stores brightness and east/north slopes for changing solar illumination. The south polar 45 degrees receive half its rows. A second 2048 by 1024 signed metre grid shapes the curved terrain. [The 2014 colour mosaic](https://science.nasa.gov/resource/color-map-of-enceladus-2014/) contributes a subtle broad tint.

Near the landing area the measured terrain blends with modelled fractures and the flat pad. Cassini views of [Damascus Sulcus](https://science.nasa.gov/photojournal/damascus-sulcus-on-enceladus/) and [polar boulders](https://science.nasa.gov/photojournal/boulder-strewn-surface-narrow-angle-camera-view/) supply local material detail. They are illustrative samples from other locations. Individual vents, deposits, rocks and their shadows are artistic interpretations. The altitude display uses the underlying radial clearance rather than distance to the nearest boulder.

Below 1.8 km two pools of landing light brighten on the terrain. The hull shadow is an approximate silhouette projected along the current sunlight. Ice particles follow short arcs around the two thrusters below 25 m, fading over 1.6 seconds after contact. These effects are designed for the cockpit view.

The derived maps are included. To regenerate them, use the two USGS GeoTIFFs linked above and the commands at the top of `Tools/cassini.cpp`. The reader expects those exact little-endian float products. File hashes and URLs are in `Tools/terrain-sources.txt`.

The [2.2 km view](Docs/Views/ice-84.jpg) shows the ice ridge crossing in front of Saturn. The lunar shaders compress depth beyond 50 scene units while preserving stereo projection. The editor horizon test renders Enceladus, Saturn with rings, and both together at 15 approach times from each eye of both seats. It compares the overlapping pixels for changes in colour and brightness.

To reproduce the expedition checks, append `-ice` to the Unity review command below. Add `-iceFilm` with `-testHands` to render the editor demonstration, then run `/usr/bin/python3 Tools/mission_film.py` with NumPy and FFmpeg. It compresses the flight and final two collections, uses simulated hands for launch, both Earth burns, the shield lever, emergency breaker, survey, gear deployment and first sample, and sends the in-flight corrections, landing clearance and final two selections directly through the panel input code.

## Sharing the cockpit

[Other pilot](Docs/Views/crewmate.jpg) · [Reactor adjustment](Docs/Views/crew-glass.jpg)

Look toward the other seat after pairing. You see just your partner’s uncovered head and their two hands. Turn toward each other, point at a reading or follow a fingertip as it moves a control. Each player controls only their own station. If the other headset loses a hand, that hand disappears until tracking returns. Stale head tracking hides the entire remote pilot after 0.45 seconds. An unpaired seat stays empty.

On Quest, the shuttle requests one bundled [Meta Avatars SDK](https://developers.meta.com/vr/documentation/unity/meta-avatars-overview/) preset per seat. The headset steers the head. The same Meta Interaction SDK hand meshes used for the wearer follow the 26 tracked joints on each hand. The game does not look up personal profiles. Two original heads cover loading, unavailable graphics support and Mac editor previews. The film uses these original heads and simulated tracking. No microphone, face tracking, eye tracking or body tracking is used.

Look up about 32 degrees and out toward your own side window. The [port display](Docs/Views/overhead-Flight.jpg) emphasizes the current planet, altitude, local conditions and next destination. The [starboard display](Docs/Views/overhead-Systems.jpg) emphasizes drive, survey, cabin and shield performance. Each shows both stations’ calibration status. Read the six lights across in instrument order, starting at the top left. Mint means calibrated. A gold light with a mark means the setting needs attention. The displays are read-only.

## Crew watch

[Flight instruments](Docs/Views/Flight-glass.jpg) · [Systems instruments](Docs/Views/Systems-glass.jpg)

Starling is an original survey shuttle. Its instrument values, power model and calibration tasks are fictional game mechanics. The player in the amber chair handles Flight. The player in the blue chair handles Systems. The goal is a steady hum and **12 / 12** on the shared gauge between the seats. Six instruments start in tune. You can take your time. Poor tuning reduces travel speed without damaging the shuttle.

1. Tap an instrument showing **TUNE** or aim and pinch anywhere on its display. The arrow shows which way to adjust. The centre panels show the instrument, current reading, goal and effect.
2. Touch and slide the white marker into the green band. For a dial, follow the arc. For a phase control, slide the lower marker to line up the two waves. At a distance, pinch and hold while moving your hand. Tap **−** or **+** to make fine adjustments.
3. Lift your finger or release the pinch. When **IN TUNE** appears, listen for the chime. Tap **Done**. All adjustments take effect immediately, including changes made before closing a control.

| Flight | Adjustment | Systems | Adjustment |
| --- | --- | --- | --- |
| F01 · Scan focus | Set survey gain with a slider | S01 · Reactor | Match core output to demand |
| F02 · Attitude | Turn the dial to reduce roll error | S02 · Oxygen | Adjust the air mix for cabin comfort |
| F03 · Radar phase | Match waves to resolve nearby rocks | S03 · Shields | Align the dust field for better coverage |
| F04 · Nav clock | Match timing to reduce course error | S04 · Pressure | Turn the dial to steady cabin pressure |
| F05 · Impulse | Balance thrust against available power | S05 · Fuel mix | Turn the dial for better fuel yield |
| F06 · Comms | Tune the relay frequency | S06 · Coolant | Set flow to reduce drive heat |

Approaching each new destination shifts one target per seat over four seconds. A long drift prompts a new pair after 45 seconds. Changing speed also changes the impulse and reactor targets. Press **Hold** to freeze the tour and target changes while you practise.

The reactor, fuel and coolant contribute to drive performance. Reactor power and radar clarity affect the shield field. The cabin air mix, pressure and cooling influence comfort. The shared efficiency reading averages all twelve calibrations. Drive, survey, comfort and field quality determine travel speed. Two engine tones settle into a fifth as the ship reaches full efficiency. Some background graphics, analog gauges and side fittings remain decorative.

## One headset

Start in **Flight**. Touch **Hands** at the lower right, then **Move to Systems** at the lower centre. The cabin fades while the view transfers. Keep your physical seat. **Hands** and **Move to Flight** take you back. Settings remain in place as you switch. You can manage all twelve controls this way.

## Two headsets

Use the same game version and a trusted private Wi-Fi network that allows devices to communicate directly. Both players start seated, facing forward. Keep the **Hands** screen open during pairing.

1. The Flight player taps **Hands** and **Host**. Starling displays the local address.
2. The second player taps **Hands**, **Move to Systems**, then **Hands** and **Join**. Enter the Flight address on the keypad, correcting the prefilled prefix if necessary. Tap **Join**.
3. Compare the four-digit number on both panels. Flight taps **Accept** if the numbers match. Use **Cancel** to reject a request. Tap **Back** on both consoles to fly.
4. Flight sets the route and playback rate and runs the simulation. Systems takes over the six right-hand settings from the host's ship. Both see the same settings and route. Lights, mute and hand feedback are local. Use **Hands** and **Leave** to return to solo play.

Pairing uses a direct TCP connection on port 38767 with a private IPv4 address. Once Flight accepts, the headsets exchange game state, seat-relative head and hand poses, the open calibration instrument and hand pointers about 20 times per second. The game keeps this movement in memory and does not record it. It has no voice chat. The call number helps identify the matching request. The connection is unencrypted and intended for trusted local play. No server runs until Flight chooses **Host**. A disconnect returns each player to solo control.

The seats sit one metre apart. The console is built into the lower window surround and turns into the sidewalls. The [Flight panorama](Docs/Views/Flight-160.jpg) and [Systems panorama](Docs/Views/Systems-160.jpg) show 80 degrees to each side of the centre line. The headset determines how much you see at once.

## Free flight tour

The separate tour shows all eight planets in a loop. Use Prev and Next to inspect Earth, Mars, Jupiter, Saturn, Uranus, Neptune, Venus and Mercury. Tour flybys and satellite separations are staged for visibility. The expedition uses simultaneous geometric positions, with a minimum visible size for distant points. Both modes use the mean pole and prime-meridian terms from [JPL NAIF pck00011](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/pck/pck00011.tpc). Periodic librations and live gas-giant weather are omitted.

## Operate the glass

Enable hand tracking in Quest settings and set the controllers down. Use either hand. Touch with an index fingertip, then lift it at least 3 cm before pressing again. For a relaxed reach, aim until the dot is over a button, pinch thumb and index finger together, then release. The visible hand follows your tracked joints. The index tip glows near the display. Contact sends a ripple across the glass. A command key lights up and moves down with a quiet chime when you press it. Returning to tracking in the middle of a pinch or with a fingertip already on the glass does not select anything.

| Panel | Effect |
| --- | --- |
| Prev / Next in Tour | Fade to the previous or next approach. The route wraps at either end. |
| Hold / Resume | Stop the scenery while retaining head movement and panel control. |
| 1X / Lapse / Fast | Resume real seconds or select time lapse in the expedition. The separate tour has Drift, Cruise and Fast playback. |
| Lamps | Change cabin lighting while keeping the display readable. |
| Mute / Unmute | Quiet the cabin and panel sounds or bring them back. |
| Hands / Back | Try the gesture reader, choose the other seat or return to the instruments. The surrounding keys stay live. |

On the normal instrument view, while aiming at the upper centre instrument, hold thumbs up or down for just over half a second to change the time setting by one step. A stop palm holds the flight. On runtimes that report Meta thumb microgestures, swipe left or right to change destination, forward or backward to change the time setting and tap to hold or resume. These shortcuts are disabled during calibration and while the Hands page is open. Only Flight controls the route in a linked session. The on-screen buttons work independently of shortcuts.

The Hands page names the seven single-hand pose prefabs from Meta Interaction SDK Essentials 210.0.0, the two-hand frame and the forward swipe sequence. Try rock, paper, scissors, L, thumbs up, thumbs down and stop. Also try an index, middle, ring or little finger pinch. The frame needs both hands. Recognition uses Meta's shape, orientation and motion conditions. A pose readout alone never changes the course. System gestures are left to Quest.

## Run

Download [Starling.apk](https://github.com/pishty1/starling/releases/latest/download/Starling.apk) and enable hand tracking and developer mode on your Quest. Connect the headset by USB, allow USB debugging and run `adb install -r Starling.apk` from your download folder with Android platform tools installed. Open **Starling** from Unknown Sources.

For a local build, run `adb install -r Builds/Starling.apk` from the project directory. The package identifier is `com.skyborne.starling`.

Open this **Starling** folder in Unity **6000.3.28f1**, open `Assets/Scenes/Starling.unity` and press Play. The cabin assembles at runtime. Right-drag to look, R to face forward and left-click the panel in the editor. Quest uses only hand input for commands. The rig in `Assets/Resources/Pilot.prefab` contains both tracked hand visuals and the gesture recognizers. Select **Starling → Rebuild Meta hand rig** after updating the SDK. Select **Starling → Build Quest test APK** with Android support installed for a local debug-signed build.

The following commands use the macOS editor with this project closed. The review loads the Meta prefab, exercises control and flight logic and saves views under `Builds/Views`. The review casts rays at quarter-degree intervals across the forward 160 degrees at eye level and three degrees above and below, with a simulated 68 mm eye separation. The editor-only GlassReach fixture feeds two joint chains from Meta’s default skeletons into the hand visuals and checks fingertip positions and a press on Next in each seat. The optional recorded hand test exercises Hold, Cruise and both Lamps settings with synthetic fingertip movements. The tests simulate pinch transitions and do not verify physical tracking. The calibration review exercises all twelve controls and tests two TCP peers over loopback, including approval, bidirectional head movement, joint transfer, loss and disconnect. The crew test checks the rendered fingertip at the other seat. The Quest build includes Meta Avatars SDK 40.0.1 with the two selected presets. Unity resolves the SDK packages and regenerates their caches at first open. The built-in renderer uses linear color space. The URP package supplies headers used by the SDK shaders. Verify hand alignment, tracking recovery, comfortable reach, frame rate and gesture accuracy on a worn headset. Two physical headsets are needed to confirm the Wi-Fi connection on a device.

```sh
UNITY=/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -projectPath "$PWD" -buildTarget Android -executeMethod CabinReview.Run -testHands -logFile /tmp/starling-review.log
"$UNITY" -batchmode -projectPath "$PWD" -buildTarget Android -executeMethod StarlingBuild.Quest -quit -logFile /tmp/starling-quest.log
python3 Tests/check_apk.py
```

To record the 15-second crew clip, append `-crewFilm` to the review command and run `python3 Tools/crew_film.py` with FFmpeg on the path. To capture the earlier films, add `-preview -tuneFilm` to the review command above. Run `python3 Tools/preview.py` and `/usr/bin/python3 Tools/tuning_film.py` with FFmpeg on the path and NumPy available to the latter script. The 18-second calibration exercise starts with nine jobs in tune and captures the last three using the editor hand fixture. The overview uses six camera shots, including a reverse angle of the crew seats. The hand demonstration runs a simulated XR Hands provider in the editor with the game’s actual panel, hand meshes and touch logic. The clips use the cabin audio and touch sounds mixed during export. Camera moves and synthetic poses are confined to the editor.

## Sources

[Credits and licenses](Assets/StreamingAssets/Credits.txt) travel with the APK. Kenney’s CC0 [Space Kit](https://opengameart.org/content/space-kit-remade) and [Space Station Kit](https://opengameart.org/content/space-station-kit) archives are in `ArtSource`. The chairs, floor panels and illuminated side fittings adapt meshes from the station kit. The upholstery and console use [Poly Haven](https://polyhaven.com/license) fabric, leather and wood maps. The [Solar System Scope maps](https://www.solarsystemscope.com/textures/) are in `Assets/Resources/Flight/Maps`. Neris and Vesper use recoloured Neptune and Venus atmosphere maps. [Meta's hand poses](https://developers.meta.com/vr/documentation/unity/unity-isdk-hand-pose-detection/) and gesture samples come from the pinned Unity package `com.meta.xr.sdk.interaction`, under `Runtime/Sample/Prefabs/HandPose` and `HandGesture`. They use the SDK license, separate from the art licenses. The OpenXR setup includes XR Hands, the Hand Interaction Profile, Meta Hand Tracking Aim and Meta Hand Microgestures. Game code keeps gesture state in memory only.

`Tools/crew.py` builds the two fallback portraits and overhead fittings in [Crew.blend](ArtSource/Crew.blend). The editable Blender 3.4 cabin file is [Starling.blend](ArtSource/Starling.blend). Select vertex colour in Solid View to inspect materials. Save manual edits separately before running the generators. `Tools/cabin.py` writes a fresh Blender file and the four game models. `Tools/instruments.py` imports the twelve instrument drawings from `Tools/glass.py` and generates the panel atlas, app icon and two sounds using NumPy, Pillow and the macOS DIN Alternate font.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python-exit-code 1 --python Tools/cabin.py
/usr/bin/python3 Tools/instruments.py
```

### Seated comfort checks

Start facing forward, holding still for about half a second. The cabin waits while you are looking steeply down or moving the headset into place. To realign, sit upright facing forward and pinch both index fingers to your thumbs together for 1.4 seconds. Release before touching the panel.

Run the editor review with `-testHands -ice` for both seat anchors, a reversed starting direction, interrupted tracking, a 1.35 m change of origin, leaning, rail reach, approach braking and mission completion. The automated reach check uses assumed shoulder positions.

For a physical check, wear the Quest through startup, lean to each panel and return upright. Confirm that the glass stays fixed and that your fingertip and highlighted control coincide. Remove and replace the headset, repeat from Systems, then depart Earth, check the lunar pass, test the ridge hold, deploy gear at hover, land and collect the minerals. Run `python3 Tests/quest_report.py` before exiting Starling. Set ADB to override the macOS Unity SDK path. The report uses the current process and exits with status 1 if seat or frame timing data is missing. The offset is measured 0.75 seconds after alignment. Frame times come from Unity and cover active play only. Verify actual comfort and tracking in person.
