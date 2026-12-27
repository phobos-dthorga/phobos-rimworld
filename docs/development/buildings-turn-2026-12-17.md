# Buildings that turn, the second sweep (17 Dec 2026)

**Status (17 Dec 2026):** built: every D'thorga Chemistry machine turns (the four tank-farm tanks among them), 16 top-down buildings
of Farming, Framework, Medical, Vehicles and Water Tap, and 19 of Signals and Society with the pieces their code draws; a turned
machine's plant looks now turn with it. The 31 pictures drawn from the front or standing are to get side pictures, all of them, and
the asphalt tank a heated pipe (the owner's answers of 17 Dec 2026, below). The heated pipe is built (Framework 0.758.0, Chemistry 0.18.0, the tank farm's TF8); the side pictures are not yet. The VLF stations have their paid
pictures and real footprint since Signals and Society 0.512.0 (fault-read F8), and stay unturned until turned pictures exist.

## Read this first (gotchas)

- **The owner's words** [O, 17 Dec 2026]: "A lot of the new assets cannot be rotated", "the heated asphalt silo doesn't have the
  appropriate markings on it for where to attach the pipes. Check that being able to attach pipes has been even coded in the first
  place", and "Check for anything else in our mods that cannot be rotated and should be able to be rotated".
- **Pipes are coded** (tank farm TF3, Framework 0.743.0): a plant's ports are cells from the building's middle, turned with its
  facing (`PlantPort.At` and `Side` take its `Rot4`), drawn while placing and while selected. The fuel tank and the cold sphere have
  four flanged ports each; the launch silo takes kerosene and liquid oxygen from Chemistry 0.17.0 (TF7).
- **The asphalt tank has no ports on purpose**: the owner's words of 17 Dec 2026 in the tank-farm record, "about 8,000 kg by hatch and
  never piped", as a hot heavy line needs its own heating. The bulk silo holds dry goods. **The owner changed this on 17 Dec 2026**:
  the asphalt tank takes a heated pipe (below), built as the tank farm's TF8 in Chemistry 0.18.0.
- **Why so many slipped by**: the gate's check (`tests/test_def_checks.py`) held only buildings that are not square or have a work
  spot to turning, since the QSL wall. It now holds every building a player places, from the architect menu or by installing it,
  whose picture is not joined to its neighbours'; one that cannot turn yet is listed in `config/def-checks.json`'s `notRotatable`
  with why. 88 of our buildings were set not to turn; 11 are only set out by code or are walls, pipes and cables.

## A fault found on the way

**A turned plant drew its looks where they sit facing north** (Framework 0.753.1). `PlantMapLooks` placed every look (fans, gauges,
glows, frost, heaps) by its box on the north picture and never turned it, so the hydrogen cell's fan and the air separator's gauges,
made to turn on 13 Dec 2026, stayed put on a turned machine. It now turns each look's place and its picture with the building's own
(where the game turns the picture), and takes the game's offset for that facing. Puffs were right already: the effects turn them by
the building's facing themselves. Recorded in `docs/modding/mistakes.md`.

## Batch 1: what turns now

Every choice below is the **agent's choice**, for the owner to revise.

| Mod | Buildings | How its picture turns |
| --- | --- | --- |
| D'thorga Chemistry | lime kiln, ammonia converter, urea works, gas holder, cryogenic air plant, fuel tank, cold sphere, bulk silo, asphalt tank (with Rimefeller) | Drawn from straight above: the game turns the picture. Each picture's small offset is given for each side, the damage marks' too, and the upgrade looks turn (`turns`). Ports turn by themselves. Lit from one side, so a turned one is lit from another, as the hydrogen cell's |
| D'thorga Farming | grain silo, field bin | From above, round: turned |
| D'thorga Framework | power line transformer, the four radioisotope generators, fuel feeder; with Vehicle Framework the camp heater, camp lantern, cargo net, tuning rig and drop zone marker | From above: turned |
| D'thorga Medical | safety shower | From above: turned |
| D'thorga Vehicles | mooring post (it turned already) | Its iron and steel bollard looks now turn with it, and its picture's offset is given for each side |
| D'thorga Water Tap | bottle tap | From above: turned |

**Built ones keep the facing they were saved with**: a building that could not turn was always north, so nothing already built moves.

## Batch 2: Signals and Society, with its code turning its pieces

From a read of the code on 17 Dec 2026. Each building is drawn from above, but its code drew pieces at a place measured facing north.
Each piece's place now turns with the building through the Framework's `BuildingFacing`, which takes the angle the game turns the
picture by (none for a picture drawn per side; an upright one's own way):

| Buildings | What turns with it now | Where |
| --- | --- | --- |
| Air-defence launchers (3) | the rails' place, and the missiles on the ready rack with their angle | `CompAirDefence.cs` |
| Fire control (3) | the dish's and the camera's places | `CompAirDefence.cs` |
| Strike and interceptor silos, anti-satellite launcher | the hatch leaves' slide and their angles | `CompPhobosHatch.cs` |
| Tracking beams (2), satellite dish, bounce array, great dish | the sky head's place | `CompSkyMount.cs` |
| Great bowl | the towers' cables, the platform and the lamps | `CompBowlReceiver.cs` |
| Linear amplifiers (2), dazzler, remote turret | nothing needed: their marks already turned | |

**Aims stay their own**: where a dish, rails, camera, arm or dome points is its aim, a setting or a link, never the building's facing;
only where the piece sits turns. Every upgrade look on them takes `turns`.

**The radars and microwave dishes moved to the waiting list**: their base is drawn from above, but their tower upgrade is drawn
standing, with the head at its top, so turned it would lie on its side.

## Waiting on the owner: pictures drawn from the front or side

A single picture drawn from the front, turned by the game, lies on its side facing east or west and stands on its head facing south.
These stay listed in `notRotatable` until their side pictures are in; **the owner chose side pictures for all 31** (below):

- **Machines with a front** (15): the anaesthesia machine, bedside oxygen stand, electrolyser, gas alarm, liquid oxygen store,
  nebuliser, oxygen concentrator, oxygen trolley, steriliser and ventilator (Medical); barometer and weather screen (Weather); the camp
  pole light (Framework); the server rack and data switch (Signals and Society).
- **Towers and masts drawn standing** (11): the four jammers, the HF vertical and Yagi, the mast, the two whips and the two sky
  antennas. Their aim is a setting; turning them gives a player nothing but a different picture.
- **A standing tower upgrade** (5): the three radars and the two microwave dishes (above).
- **The VLF stations** (2): their own reason, fault-read F8: no turned picture and an aerial field that always lies north. Since Signals and Society 0.512.0 the stations built new take their towers' whole ground in two new Defs (4 in all), still unturned: their pictures are drawn once, hall to the south.

**What the cable hut's side pictures taught** (Signals and Society 0.559.3, 27 Dec 2026; the owner's note on them):

- **Say in the request which way each part on top points**, not only where it sits: the painter moved the vent and the hatch with the roof and left the slats and the handle facing as on the front.
- **Look at west apart**: the game mirrors east for it, which changes over any two parts that lie one behind the other. Then west needs a picture of its own (`Name_west.png`).
- **Both are mended without a new try** where the parts are flat shapes in a frame: `assets/phobos-radio/turn_cable_hut_roof.py`.

## The owner's answers (17 Dec 2026, by card in the session)

| Card | Question | Agent's lean | **Owner's answer** |
| --- | --- | --- | --- |
| `rotation-front-pictures` | How should buildings drawn from the front or side turn? | Paid side pictures for the 15 machines; the 11 towers stay facing north | **Side pictures for all 31** (about 62 paid tries, a little over US$2): the towers drawn from the side too, and the radars' and dishes' heads moved to the turned tower's top |
| `asphalt-tank-piped` | Should the heated asphalt tank take a pipe after all? | A heated pipe, a new slice of the tank farm | **A heated asphalt pipe**: a pipe that draws a little power per cell to keep asphalt runny, ports on the tank and the crude column, flanges painted on the tank, and a line that sets solid if its power fails, cleared by warming it again |

Both are open work; each is built in a slice of its own, and the VLF stations wait on turned pictures (F8's step 5).
