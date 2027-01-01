# Radio, radar and satellite upgrades: the catalogue

**Every upgrade D'thorga Signals and Society has for your stations, antennas, radars, jammers and satellites, and every radio it fits
to a vehicle, with what each does.** [Back to the guide](README.md).

## Read this first

- **To fit one, select the machine and press Upgrades.** A builder brings the materials and does the work. The window draws the machine
  as it will look, and says what the upgrade costs.
- **Some need research, or another upgrade, first.** The window says which.
- **A picture here shows what changes on the outside.** An upgrade that goes inside the case has none.
- **What to fit first, and why**, is in the chapters: [Radio](radio.md#upgrades), [HF](radio-hf.md#antenna-upgrades),
  [radar and jamming](radar.md#upgrades) and [satellites](radio-satellites.md).

<!-- generated: table signals-upgrades -->
<!-- Made from the files by `python scripts/doc-tables.py --write`: change the thing's own files, or its group and sentence in config/doc-tables.json. -->

## Every radio desk

These fit the radio base station, the radio terminal and the HF station.

| Picture | Upgrade | What it does |
| --- | --- | --- |
| | **Subpersona operator** | A small machine mind inside the set that keeps radio watch by itself, day and night |
| | **Morse key** | With it, the station keeps in touch by Morse with a convoy that also has a key, far beyond the reach of voice |
| | **Noise blanker** | A circuit in the receiver that silences the sharp clicks of the colony's own machines (engines, motors, thermostats) as they arrive, almost entirely |
| | **Noise canceller** | It silences the one machine loudest at the station's antenna, with any of its kind right beside it, whatever kind of noise it makes |
| | **Ferrite chokes** | Ferrite rings clipped on the coax and power leads, so the antenna's RF stays outside instead of coming back down the cables into the radio room |
| | **Beacon monitor** | On the HF station's bands tab it shows which far towns each band is really open to now, not just how often it usually is |
| | **Intercept desk** | Whoever is on radio watch can go through the shortwave bands, keep to one, or follow one net from band to band; a subpersona at the station does it alone |
| | **Frequency hopping** | Enemies who cannot hop themselves can no longer overhear its calls |
| | **Lead-acid station battery** | When the power fails the station runs on it, for about seven and a half hours on HF, until it cuts out at half its charge to spare itself |
| | **Lithium station battery** | When the power fails the station runs on it nearly to empty, for about thirteen and a half hours on HF |
| | **Station solar panel** | By day it charges the battery with no grid at all, so a remote station or a repeater hut can stand on its own |
| | **Radioisotope cell** | It gives 70 watts day and night, for longer than anybody will live, with nothing to fill, charge or wear out |
| | **MF receiver** | A receiver in the station for the medium waves ships use: 518 kHz, the band for forecasts and warnings, and the 2 MHz marine calling band |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Fittings/VlfReceiver.png" width="48" alt=""> | **VLF receiver** | The station hears VLF broadcasts and letters sent from your other homes' VLF stations, across much of the world |

## The radio base station and the radio terminal

These fit either desk.

| Upgrade | What it does |
| --- | --- |
| **Selective call** | With it, a call nobody is listening for wakes the colonist on call |
| **Cross-band link** | A small second radio in the station that repeats the hand-helds it hears on to every other station you have on this map, wherever it stands |
| **Data modem** | A box that turns files and pictures into tones a radio can send, and back |
| **Wide data modem** | A faster modem that spreads its signal over a channel eight times as wide |
| **Aviation transceiver** | With aviation antennas on a mast on its coax, the station can talk to aircraft |
| **Marine transceiver** | With a marine antenna on a mast on its coax, the station can talk to boats |
| **AIS receiver** | It hears through the marine antenna, and puts every ship it hears on the world map and the radar scope by name, with no radar |
| **Satellite tracking** | A small computer that knows where each of your satellites is and retunes the station as one passes, following the shift in its signal as it rises, flies over and sets |
| **X-band receiver** | With a satellite dish on its coax that has an X-band feed, a recon satellite passing over empties its memory in a pass or two instead of a few pictures a pass |

## The radio base station alone

| Picture | Upgrade | What it does |
| --- | --- | --- |
| | **Receive preamplifier** | It makes the station's receiver about 3 dB quieter, so it hears faint hand-helds better where the colony is quiet |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Fittings/RepeaterKit.png" width="48" alt=""> | **Repeater** | With it, the station passes your convoys' radio calls on toward your other colonies, on two channels |
| | **All-mode transceiver** | A dearer, less common VHF and UHF set that adds single sideband and Morse to the desk's FM, as weak-signal operators use on two metres and seventy centimetres |
| | **Digital interface** | A small computer and a sound-card interface on the desk's all-mode set, sending and decoding weak-signal digital messages over single sideband |
| | **HF modem** | Mail then crosses the world with no satellite, whenever a band opens |

## The radio terminal alone

| Upgrade | What it does |
| --- | --- |
| **Second software radio** | The terminal works eight channels at once instead of four, so it can serve twice as many radios |
| **Passive radar** | It sends nothing, so nobody can tell it is there, and it follows what it hears to about 100 km |

## The HF station and its amplifiers

Some of these fit another desk too.

| Upgrade | What it does | Fits |
| --- | --- | --- |
| **ALE controller** | It listens on every band at once for its own call sign, answers, and rings a bell | HF station |
| **Speech processor** | Speech on HF is 3 dB stronger wherever it is heard, as if the station sent twice the power | HF station |
| **Diversity reception** | Speech and Morse that come by the sky need 3 dB less signal | HF station |
| **Second transceiver** | A second radio set beside the first, on its own channel, so the station can serve twice as many radios at once, taking turns | Radio base station, HF station |
| **Notch filter** | A narrow filter that finds the whistles of computers and consoles among the speech and takes them out, leaving the rest | Radio base station, HF station |
| **Digital interface** | A convoy with an HF manpack, or a far town, stays reachable for short messages and requests when neither voice nor Morse gets through | HF station, Radio terminal |
| **HF modem** | Mail then crosses the world with no satellite, whenever a band opens | HF station, Radio terminal |
| **Harmonic filter** | Sending at high power no longer spoils the picture for anybody watching close to the antenna | Linear amplifier, Heavy linear amplifier, HF station |

## The mast antenna and the ground-planes

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/WhipTall.png" width="48" alt=""> | **Taller pole** | A longer steel pole that lifts the whip from three metres to five, over most walls, so only walls close to a hand-held still get in the way | Compact ground-plane, Full-size ground-plane |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/MastTall.png" width="48" alt=""> | **Mast extension** | Another lattice section and a second set of guy wires, raising the mast from ten metres to fifteen, so the line to a hand-held clears walls for even longer | Mast antenna |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/MastLong.png" width="48" alt=""> | **Longer collinear** | It squeezes more of the signal towards the horizon, for about 6 dB of gain instead of 3: signals both ways come in about twice as strong | Mast antenna |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeGroundPreamp.png" width="48" alt=""> | **Antenna preamplifier** | It boosts what arrives before the cable weakens it, so the antenna can stand far from the colony's noise without the long cable costing anything on receive | Compact ground-plane, Full-size ground-plane, Mast antenna |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeLinkBeam.png" width="48" alt=""> | **Link beam** | A small five-element beam clamped to the mast and aimed once, at one far place: a repeater, another home, a town | Mast antenna |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeAdaptiveArray.png" width="48" alt=""> | **Adaptive array** | On 2 m and 70 cm it points a beam at everyone it talks to, whichever way they are, and turns a deaf side to the loudest noise | Mast antenna |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeAviationAntennas.png" width="48" alt=""> | **Aviation antennas** | A station with an aviation transceiver on this mast's coax can talk to aircraft through them | Mast antenna |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeMarineAntenna.png" height="96" alt=""> | **Marine antenna** | A station with a marine transceiver on this mast's coax can talk to boats through it | Mast antenna |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeMastMfWhip.png" width="48" alt=""> | **MF whip** | A short fibreglass whip on a side arm of the mast, with a small amplifier at its foot, for the medium waves ships use: 518 kHz and the 2 MHz marine band | Mast antenna |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeMastDirectionFinder.png" width="48" alt=""> | **Direction-finding array** | It takes a bearing on every radar, jammer and transmitter of other people it hears, on the map and across the world | Mast antenna |

## A chimney stack's aerial

These fit D'thorga Chemistry's stacks. See [An aerial on a stack](stacks-and-bone-works.md#an-aerial-on-a-stack).

| Picture | Upgrade | What it does |
| --- | --- | --- |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeStackAerial.png" width="48" alt=""> | **Stack aerial** | Lay coax from the foot of the stack to a base station |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/UI/CoaxHardlineIcon.png" width="48" alt=""> | **Hardline riser** | It loses a third of what the coax does, which matters most on UHF and on the tallest stacks |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeStackLinkBeam.png" width="48" alt=""> | **Stack link beam** | Along that way the stack sends and hears several times as strongly; every other way it is as it was |

## Dipoles and the inverted L: taller masts

These fit every dipole hung flat, the shortened ones too, and the inverted L.

| Picture | Upgrade | What it does |
| --- | --- | --- |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/HfParts/HfMastTelescopic.png" height="96" alt=""> | **Telescopic masts** | Two light telescopic masts, fifteen metres tall, in place of its poles: cheap and quick to raise |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/HfParts/HfMastLattice.png" height="96" alt=""> | **Lattice towers** | Two steel lattice towers, twenty-five metres tall and climbed by their ladders, in place of its poles: dear and slow to raise |

## Inverted Vs: a taller mast

These fit an inverted V for any band.

| Picture | Upgrade | What it does |
| --- | --- | --- |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/HfParts/HfMastTelescopic.png" height="96" alt=""> | **Telescopic mast** | A light telescopic mast, fifteen metres tall, in place of its pole: cheap and quick to raise |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/HfParts/HfMastLattice.png" height="96" alt=""> | **Lattice tower** | A steel lattice tower, twenty-five metres tall and climbed by its ladder, in place of its pole: dear and slow to raise |

## Dipoles and inverted Vs: their wires

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| | **Upright feed** | The feed line itself becomes the antenna, an upright with the long wire across its top: low and far by night, and better along the ground | 160 m dipole, 160 m inverted V, 80 m dipole, 80 m inverted V |
| | **Reflector wires** | A field of copper wires laid on the ground under the whole antenna, so less of what it sends downward is lost in the soil | 160 m dipole, 160 m inverted V, 80 m dipole, 80 m inverted V |
| | **Capacity hats** | Less wire in each coil means less signal turned to heat | 160 m shortened dipole, 80 m shortened dipole, 40 m shortened dipole, 20 m shortened dipole |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/HfParts/HfColdCoil.png" width="48" alt=""> | **Superconducting coils** | They turn none of the signal to heat, so the short wire is as good as a full-size dipole | 160 m shortened dipole, 80 m shortened dipole, 40 m shortened dipole, 20 m shortened dipole |
| | **Fan wires (40 m to 10 m)** | The one antenna then works every HF band, each a little weaker than a dipole of its own | 80 m dipole, 80 m inverted V |
| | **Fan wires (30 m to 10 m)** | The one antenna then works seven bands, each added one a little weaker than a dipole of its own | 40 m dipole, 40 m inverted V |
| | **Fan wires (20 m to 10 m)** | The one antenna then works six bands, each added one a little weaker than a dipole of its own | 30 m dipole, 30 m inverted V |
| | **Fan wires (17 m to 10 m)** | The one antenna then works five bands, each added one a little weaker than a dipole of its own | 20 m dipole, 20 m inverted V |
| | **Fan wires (15 m to 10 m)** | The one antenna then works four bands, each added one a little weaker than a dipole of its own | 17 m dipole, 17 m inverted V |
| | **Fan wires (12 m and 10 m)** | The one antenna then works three bands, each added one a little weaker than a dipole of its own | 15 m dipole, 15 m inverted V |
| | **Fan wires (10 m)** | The one antenna then works both bands, the added one a little weaker than a dipole of its own | 12 m dipole, 12 m inverted V |

## The long wire, the trap vertical and the Yagi beam

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/HfParts/HfMastTelescopic.png" height="96" alt=""> | **Telescopic far mast** | A light telescopic mast, fifteen metres tall, at the wire's far end in place of its pole, so the sloping wire hangs higher all the way along | Long wire |
| | **Counterpoise wires** | An end-fed wire needs something to push against, and bare soil is a poor one: less of its signal is lost, on every band | Long wire |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/VerticalRadials.png" width="48" alt=""> | **Full radial field** | An upright antenna works against the ground beneath it, and with this many wires far less of its signal warms the soil: stronger on every band | Trap vertical, Inverted L |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/HfParts/HfMastLattice.png" height="96" alt=""> | **Taller tower** | More sections for its lattice tower, from eighteen metres to twenty-seven, with the rotator and the beam on top | Yagi beam |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/HfParts/HfYagiHeadLong.png" width="48" alt=""> | **Longer boom** | The beam is stronger where it points, narrower, and hears less from behind, so it has to be pointed better | Yagi beam |

## Antennas that look up at satellites

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeAntennaPreamp.png" width="48" alt=""> | **Antenna preamplifier** | It boosts what arrives before the cable weakens it, so the antenna can stand far from the desk and its machines | Sky antenna, Large sky antenna, Tracking beam, Heavy tracking beam, Satellite dish, Bounce array |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeCooledPreamp.png" width="48" alt=""> | **Preamplifier cooler** | A small cryogenic cooler round the antenna's preamplifier, which then adds hardly any noise of its own | Sky antenna, Large sky antenna, Tracking beam, Heavy tracking beam, Satellite dish, Bounce array |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/SkyGear/SatelliteDishFeedX.png" width="48" alt=""> | **X-band feed** | The dish then also hears X-band, where recon satellites send their pictures down fast, and S-band, where a launched rocket sends its telemetry, and passes both down the coax to a station with an X-band receiver | Satellite dish |

## Microwave dishes

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/Microwave/DishTower.png" height="96" alt=""> | **Dish tower** | A lattice tower under the dish, which then stands twenty metres up and sees farther over the curve of the planet and over hills | Microwave dish, Large microwave dish |
| | **One-watt dish radio** | It stands up to rain better, runs faster on a long link, and reaches farther where nothing is in the way | Microwave dish, Large microwave dish |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeDishLaser.png" width="48" alt=""> | **Laser head** | With one at both ends of a link, the link runs on light while the two see each other through clear air | Microwave dish, Large microwave dish |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeTroposcatter.png" width="48" alt=""> | **Troposcatter set** | The dish can then be aimed just over the horizon at another with a set of its own, and the air high between them turns a little of the beam down | Large microwave dish |

## The coast station

| Picture | Upgrade | What it does |
| --- | --- | --- |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeCoastWeatherRadar.png" height="96" alt=""> | **Weather radar** | It sees rain and squalls over the sea for about 370 km |

## Satellites and the anti-satellite missile launcher

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeReconHeat.png" height="96" alt=""> | **Infra-red camera** | It takes its own pictures by night as well as by day, coarser than the camera's | Recon satellite |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeReconRadar.png" height="96" alt=""> | **Imaging radar** | It pictures the ground by night as well as by day, through its own signal | Recon satellite |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeReconSignals.png" width="48" alt=""> | **Signals receiver** | Day and night it logs each place under its wide track where a station sends on 2 m, 70 cm or the other bands above HF, how strongly it came, and whose it is | Recon satellite |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/SkyGear/SatelliteMissileSilo.png" width="48" alt=""> | **Missile silo** | A charge of gas throws the missile out of the silo, and it lights above the ground, so its flame does not sweep the people and plants around it | Anti-satellite missile launcher |

## Radars

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| <img src="../../mods/PhobosRadioFramework/Radar/Textures/Phobos/Radio/Things/Radar/GapFillerTower.png" height="96" alt=""> | **Lattice tower** | A higher antenna sees further over the curve of the world and over hills in the way, which matters most for aircraft flying low | Gap-filler radar, Air-search radar |
| <img src="../../mods/PhobosRadioFramework/Radar/Textures/Phobos/Radio/Things/Radar/LongRangeTower.png" height="96" alt=""> | **Tall tower** | Lifts the long-range antenna onto a 60 m tower, so it sees further over the curve of the world and over hills in the way | Long-range warning radar |
| | **Automatic plot extractor** | With it, the radar identifies contacts about as well as a skilled colonist on watch, with nobody at the console | Gap-filler radar, Air-search radar, Long-range warning radar |
| | **Moving-target filter** | Hills, trees and buildings fade off the scope, so an aircraft skimming the ground is seen as well as one in clear sky | Gap-filler radar, Air-search radar, Long-range warning radar |
| | **Radar data link** | Sends the radar's picture over the colony's radio network, through repeaters, so a colony elsewhere sees what this radar sees and is warned by it | Gap-filler radar, Air-search radar, Long-range warning radar |
| | **Frequency agility** | Each pulse goes out on a different channel, in an order nobody else knows | Gap-filler radar, Air-search radar, Long-range warning radar, Short-range fire-control radar, Medium-range illuminator radar, Long-range guidance radar |
| | **Space surveillance** (with Odyssey) | A second feed and a signal processor that let the long-range radar look up into orbit | Long-range warning radar |
| | **Watch alarm** | A bell on the console that rings for any aircraft, missile or shell the radars do not know, when nobody is at the scope | Radar console |

## Fire-control radars and missile launchers

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| | **Second tracker** | The radar guides missiles at two targets at once | Short-range fire-control radar, Medium-range illuminator radar, Long-range guidance radar |
| <img src="../../mods/PhobosRadioFramework/AirDefence/Textures/Phobos/Radio/Things/AirDefence/PhasedArrayMediumRange.png" width="48" alt=""> | **Phased-array antenna** | Replaces the turning dishes with a flat array that steers its beam with no moving parts, fast enough to hold four targets at once | Medium-range illuminator radar, Long-range guidance radar |
| <img src="../../mods/PhobosRadioFramework/AirDefence/Textures/Phobos/Radio/Things/AirDefence/OpticalTrackerStand.png" width="48" alt=""> | **Optical tracker** | It follows a target by eye when jamming hides it from the beam, day or night, about half as far as the missiles reach | Short-range fire-control radar, Medium-range illuminator radar, Long-range guidance radar |
| | **Buried launch cables** | It guides launchers of its own kind, and lays gun turrets on aircraft and falling pods, anywhere on the map | Short-range fire-control radar, Medium-range illuminator radar, Long-range guidance radar |
| <img src="../../mods/PhobosRadioFramework/AirDefence/Textures/Phobos/Radio/Things/AirDefence/ReadyRackShortRange.png" width="48" alt=""> | **Ready rack** | The launcher holds twice as many, and takes half as long between launches | Short-range missile launcher, Medium-range missile launcher, Long-range missile launcher |

## Radio jammers

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| | **Spot exciter** | With it, the jammer can put all of its noise into one narrow slice of a single band, from one channel wide to a few megahertz, set and moved at a jamming console | Heavy band jammer, Light band jammer |
| | **Follower's receiver** | Between bursts of noise it listens on the jammer's own aerials across the bands it is set to, and when it hears a pirate or propaganda station there it puts the spot on them by itself, and moves it when they move | Heavy band jammer, Light band jammer |
| | **Protected gap** | It finds where the colony's own nets sit in each band by itself and cuts a deep gap in the jammer's noise at each, so our radios keep talking while others' are drowned | Heavy band jammer, Light band jammer |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeJammerAimedArray.png" height="96" alt=""> | **Aimed array** | Its noise goes mostly one way: about ten times stronger where it points, and a hundred times weaker behind, so it can drown radios on one side and spare the colony's own on the other | Heavy band jammer, Light band jammer |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeJammerRadarHorns.png" width="48" alt=""> | **Radar horns** | While the jammer sends, hostile radars see less near it | Heavy band jammer, Light band jammer |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeJammerTallMast.png" height="96" alt=""> | **Taller mast** | A taller lattice mast for the radar horns, lifting them clear of the ground's clutter: the radar jamming reaches half as far again | Heavy band jammer, Light band jammer |
| | **Amplifier stage** | The jammer sends twice the watts, draws twice the power while it sends, and heats twice as fast, so in all but cold weather it is soon too hot to send at full power | Heavy barrage jammer, Light barrage jammer, Heavy band jammer, Light band jammer |
| | **Jammer cooling** | The jammer sheds its heat half as fast again | Heavy barrage jammer, Light barrage jammer, Heavy band jammer, Light band jammer |

## Computers, tapes and printing

| Picture | Upgrade | What it does | Fits |
| --- | --- | --- | --- |
| | **Shielded lining** | It halves the chance the core goes rogue | Server rack |
| | **Restraint harness** | A cradle of watchdog chips around the persona core's sockets, which slow and question everything it sends | Server rack |
| | **Dead-man switch** | If it stops, an hour after the core turns the switch cuts the rack's power, and whatever the core took is the colony's again | Server rack |
| <img src="images/signals-upgrades/PhobosRadio_UpgradeTapeCamera.png" width="48" alt=""> | **Recorder's camera** | What is recorded at it has pictures as well as a voice, and does more good where there is a screen in the room it is played in | Tape recorder |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/Gazette/DuplicatorMotor.png" width="48" alt=""> | **Duplicator motor** | While it has power it turns the drum two and a half times as fast as a colonist at the crank | Stencil duplicator |

## Vehicles: radios

Everything from here on needs Vehicle Framework, and is ordered as any vehicle fitting is.

| Picture | Fitting | What it does |
| --- | --- | --- |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/DualBandRadio.png" width="48" alt=""> | **Dual-band radio** | Your colonists' hand-helds talk to it from anywhere it reaches on the same map, and it sends their calls on at once toward home |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Fittings/RepeaterKit.png" width="48" alt=""> | **Aviation radio** | With it, the aircraft is in touch with any station on the same map that has an aviation transceiver and aviation antennas on its mast |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Fittings/RepeaterKit.png" width="48" alt=""> | **Marine radio** | With it, the boat is in touch with any station on the same map that has a marine transceiver and a marine antenna on its mast |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/UI/Signal.png" width="48" alt=""> | **Remote control kit** | With a radio station in reach and a colonist working it, the vehicle can be driven from the station with nobody aboard, and any gun on it that no seat works fires while the station has its picture |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Fittings/RepeaterKit.png" width="48" alt=""> | **Repeater kit** | With it, a vehicle standing still on the world map (in a stopped convoy, or left at a depot) passes your convoys' radio calls on toward home |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/SlowScanConsole.png" width="48" alt=""> | **Slow-scan console** | Still pictures from another vehicle's remote control kit come in over a voice channel, about one a minute, so a passenger can drive that vehicle from the road while somebody else drives this one |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Fittings/RepeaterKit.png" width="48" alt=""> | **Morse key** | With a base station at home that has a Morse key too, a convoy keeps in touch with home by Morse far beyond the reach of voice |

## Vehicles: HF sets and their antennas

| Picture | Fitting | What it does |
| --- | --- | --- |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/HfRackSet.png" width="48" alt=""> | **HF rack set** | With an HF antenna on the vehicle, a convoy far beyond the reach of its ordinary radio can still talk to an HF station at home |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/HfMobileSet.png" width="48" alt=""> | **HF mobile set** | An HF radio small enough for a dashboard: single-sideband voice on every HF band from 80 m to 10 m, at a hundred watts, with a tuner inside that matches any antenna, and a Morse key in its side for when voice cannot reach |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/HfCompactSet.png" width="48" alt=""> | **HF compact all-mode set** | A tiny HF radio that does everything |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/HfWhip.png" width="48" alt=""> | **HF whip** | Cheap, and a poor antenna: fair on the shortest HF bands, very weak on the longest |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/HfTunedWhip.png" width="48" alt=""> | **Motorised HF whip** | Clearly better than a plain whip on every band, most of all on the longest, and it tunes itself, so it needs no tuner in the set |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/HfHaltWire.png" width="48" alt=""> | **HF halt wire** | A long wire and a folding pole for the vehicle's HF set, strung out when the vehicle stops and rolled up before it moves |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/HfWireAerial.png" width="48" alt=""> | **HF wire aerial** | A short wire, and a poor antenna on the longest HF bands, but it is always up |

## Vehicles: satellites, very low frequencies, bearings and jamming

| Picture | Fitting | What it does |
| --- | --- | --- |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/SatelliteFlat.png" width="48" alt=""> | **Flat satellite antenna** | With it the vehicle calls through a big-dish satellite at any hour and on the move, and hears low satellites better as they pass overhead |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/SatelliteDome.png" width="48" alt=""> | **Satellite dome** | With it the vehicle calls through a satellite that stands still far above, at any hour and on the move, and holds passing satellites far longer |
| <img src="../../mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Fittings/VlfReceiver.png" width="48" alt=""> | **VLF receiver** | The boat hears the colony's VLF broadcasts and letters while she is no deeper than the station's signal still reaches, under way or not |
| <img src="../../mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/VlfTrailedWire.png" width="48" alt=""> | **VLF receiver and trailed wire** | The wire floats just under the surface, so while she is no deeper than 60 m and running no faster than a third of her best speed, she hears VLF as if she were on the surface |
| | **Direction-finding set** | Switched on, it takes a bearing on every radar, jammer and transmitter of other people it hears, on the map and across the world |
| <img src="../../mods/PhobosFramework/Mods/VehicleFramework/Common/Textures/Phobos/VehicleSystems/Fittings/EcmPod.png" width="48" alt=""> | **Radio jamming pod** | A jamming pod on a pylon that floods the radio bands with noise below the aircraft: every radio under it, ours as well, hears less |

<!-- end generated -->

## Where to read more

- [Convoys on the radio](radio-convoys.md): repeaters, microwave links and vehicles far away.
- [Computers](computers.md): server racks and the persona cores in them.
- [The vehicle workshop](vehicle-workshop.md#radio-with-dthorga-signals-and-society): which part of a vehicle takes which radio.
- [Fittings and tunes](fittings-and-tunes.md) and [vehicle upgrades](vehicle-upgrades.md): everything else that goes on a vehicle.
