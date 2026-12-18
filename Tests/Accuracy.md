# Starling 0.20 solar system checks

These are maximum sampled differences from the reference calculations. They measure agreement with a model. They do not bound the uncertainty of real celestial positions or the appearance of a rendered surface.

| Quantity | Comparison | Largest difference |
|---|---|---:|
| Planet and lunar vectors | 342 DE440 samples | 2.883 m |
| Earth, Saturn and Enceladus vectors | 604 JPL samples | 0.829 m |
| Enceladus intermediate positions | 96 JPL samples | 8.507 m |
| Pole direction | 56 SPICE frames | 0.000011° |
| Prime meridian direction | 56 SPICE frames | 0.000012° |
| Geometric sunlight direction | 56 SPICE frames | 0.000012° |
| Scene bearings, axes and shader inputs | Seven planet meshes at one transfer instant against in-game calculations | 0.000016° |

## How to repeat

Run the README Unity review with `-ice -testHands`. See FrameReview, NavigationReview, OrbitReview, SolarReview and TrackReview in Assets/Editor. The reference files in Tests are checked offline. Use a common TDB epoch and geometric ICRF vectors in kilometres for comparison with [JPL Horizons](https://ssd.jpl.nasa.gov/horizons/manual.html). Comparing apparent sky positions directly introduces observer and light-time differences.

To refresh Frames-check.csv and the periodic coefficients, install SpiceyPy in an isolated environment and run `python3 Tools/check_frames.py /path/to/kernels` from the Starling directory. Supply [NAIF pck00011.tpc](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/pck/pck00011.tpc) and [DE440s](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/spk/planets/de440s.bsp). SPICE computes the pole and zero-longitude unit vectors and the direction to the Sun for all eight planets on 16 December at 12:00 TDB in 2006, 2010, 2015, 2020, 2026, 2030 and 2034. The Earth model uses the game's fixed 69.184-second time correction. The non-Earth solar reference uses planetary system barycentres. The game uses Saturn's centre where available.

## What remains approximate

Earth orientation uses a mean model without measured daily Earth rotation or polar motion. The flight director and paths near the surfaces are authored. Pad 07 preserves a daylight launch until the first burn. The flight uses geometric locations without apparent light-time or aberration. The separate tour is staged. Planet glyphs and unresolved points are enlarged. Gas-giant cloud patterns, atmosphere, artistic exposure, material brightness, colour and visual shadow softness are not calibrated observations.

For visual checks, inspect the illuminated limb and ring shadow at several dates, rotate the helm while holding simulated time, and compare both eyes. A change of helm should move the lit surface with its planet. A photometric test would additionally require linear image captures with fixed exposure, known reflectances and reference solar irradiance at each planet.
