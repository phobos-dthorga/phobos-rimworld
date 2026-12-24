# The radio's upgrades, reassessed (3 Dec 2026)

**Status (3 Dec 2026):** the owner chose every row by card ([the owner's choices](#the-owners-choices)). **Slice 1 is built in Radio 0.164.0** (RU15 to RU18, the noise
cures; [as built](#slice-1-as-built-radio-01640); rows 1093 to 1096, not yet tested). RU10 became a heavier tracking beam of its own ([talking to orbit](archive/radio-orbit-gear.md)).
**Slice 2 is built in Radio 0.167.0** with the owner's low-band choices ([the low bands](#the-low-bands-and-the-pictures-owner-3-dec-2026), [as built](#slice-2-as-built-radio-01670);
rows 1105 to 1111, not yet tested). **Slice 3 is built in Radio 0.186.0** (RU19 to RU21 and RU25; [as built](#slice-3-as-built-radio-01860); rows 1255 to 1262, not yet tested), on the owner's
word of 4 Dec 2026, "Yes please, start on slice 3 and 4". **Slice 4 is built in Radio 0.187.0** (RU2, RU12 and RU13; [as built](#slice-4-as-built-radio-01870); rows 1263 to 1270, not yet
tested). **Slice 5 is built in Radio 0.192.0** (RU23, RU26 to RU29 and RU31; [as built](#slice-5-as-built-radio-01920); rows 1391 to 1401, not yet tested), on the owner's word of
4 Dec 2026, "Yes please, start on radio upgrades slice 5". **Slice 6 is built in Radio 0.194.0** (RU3, RU8, RU11, RU14 and RU22; [as built](#slice-6-as-built-radio-01940);
rows 1451 to 1461, not yet tested), on the owner's word of the same day, "start on slice 6 as well". **RU30 has its own record** ([the over-the-horizon radar](radio-over-the-horizon.md), 4 Dec 2026), and its slices 1 to 4 are built in Radio 0.200.0, 0.202.0 and 0.205.0 (rows 1536 to 1552, 1591 to 1599 and 1705 to 1713, not yet tested). Left: RU24 (later, if at all), and the carried gear RU32 to RU34, which waits for pictures.

**The owner's request**, 3 Dec 2026, on the offer of a noise canceller: "Yes, that would be a good station upgrade though, let's use this opportunity to reassess all upgrades,
for stations, antennae, RADARs, and what other things remain. I feel for some objects, antennae especially, the upgrades available are not suitable for some in particular and
alternatives that do not exist now should be offered instead. I'm also open to the idea of offering new types of upgrades to objects that don't have any as of now, as long as they
are appropriate and would belong there if it were the real world. We could perhaps even consider some that might fit a far flung future which is fitting for the world of Rimworld,
and this covers anything under our purview within the Radio mod."

How to read it: **[C]** read from code, **[D]** from a Def, **[A]** the agent's suggestion or figure, for the owner to revise, **[O]** the owner's choice, **[authored]** a figure
we make up and label, **[unverified]** a real-world claim from memory, with no source read for this record. A source marked **read** was read on 3 Dec 2026, as a search summary
unless it says the page itself was opened; **each figure is read at its source before the row that uses it is built**.

## Read this first

- **All six slices are built, and none of it is tested in game.**
- **Every row is chosen, and each slice is built when the owner says so** ([build order](#build-order-a-each-slice-on-the-owners-word)).
- **An upgrade that would be seen on the building is drawn on it**, and one that is not seen is not offered as if it were (the owner, 3 Dec 2026; a shared rule for every game since the same day, `rules/designs.md` in phobos-modkit). New carried things (RU32 to RU34) need pictures, and the paid picture credit has run out, so they wait.
- **No row puts the player's people or things at risk**, so none needs a setting of its own by the shared rule. Each only adds or helps, except RU17, which changes what a built
  upgrade does (it helps more).
- **No faster-than-light radio is offered.** RimWorld's world has none, and it would end the game the radio plays: reach, relays, satellites and the sky.
- **Figures are ballpark**, as the owner allows, and each says where it comes from.

## What stands today

Read from the Defs by a script (40 upgrades, 3 Dec 2026) [D]:

| Thing | Upgrades it takes today |
| --- | --- |
| Radio desk | 19: Morse key, selective call, repeater, receive preamplifier, noise blanker, two batteries, solar panel, second transceiver, aviation and marine transceivers, cross-band link, all-mode transceiver, digital interface, beacon monitor, two data modems, ferrite chokes, satellite tracking |
| Radio terminal | 14: as the desk, less the Morse key, repeater, preamplifier, second transceiver and all-mode set |
| HF station | 10: Morse key, ALE controller, noise blanker, two batteries, solar panel, second transceiver, digital interface, beacon monitor, ferrite chokes |
| Compact and full-size ground-planes | 1: taller pole |
| Mast antenna | 5: mast extension, longer collinear, aviation antennas, marine antenna, MF whip (Radio 0.466.0, drawn by `compose_upgrades.py`) |
| 22 dipoles and the inverted L | 2: telescopic mast, lattice tower; the eight full-size 160, 80, 40 and 20 m dipoles also take fan wires |
| Sky antennas and tracking beams, two of each (in play since Radio 0.163.0) | 1: antenna preamplifier |
| Three radars | 3 each: a tower, the automatic plot extractor, the radar data link; the long-range one also space surveillance |
| Three fire-control radars | Second tracker; the two larger also the phased array |
| **Trap vertical, long wire, Yagi beam** | **None** |
| **Both linear amplifiers, both microwave dishes, the radar console, the three launchers, the remote turret, the launch silo** | **None** |
| Hand-helds, the HF manpack | None: they are worn, and upgrades are for buildings |

## What does not fit

1. **Three HF antennas have no upgrade at all**: the Yagi stays at 18 m for ever while a plain dipole can go to 25 m, and the long wire is left out of the two masts though raising its
   far end is the first thing anybody does to one.
2. **Upright antennas are offered height, and want ground.** What improves a trap vertical or an inverted L is more radial wires under it, and nothing offers that.
3. **Shortened dipoles are offered only towers**, which do nothing for their real weakness: the coils that turn signal into heat.
4. **The preamplifier at the antenna exists only for the sky antennas.** Since 0.158.0 the colony's noise comes down the cable with the signal, so a preamplifier at a far mast is
   what makes a long cable run pay on receive. The owner is moving their antennas to a quiet, distant spot: this is the upgrade for it.
5. **Only the eight largest dipoles take fan wires.** A 30 m or 15 m dipole can carry wires for the shorter bands just as well.
6. **The radio terminal cannot take a Morse key or a second receiver**, though a software radio does both more easily than any other set.
7. **Three kinds of machine noise, one cure.** The blanker cuts clicks. Nothing a desk or an HF station can fit cuts whistles, and nothing anywhere answers one loud neighbour.
8. **The amplifiers cause the television interference and cannot fit its cure**, a low-pass filter.
9. **The microwave dishes cannot be raised**, though the horizon is what stops their hops.

The masts on the inverted L were looked at and **are kept** [A]: hanging an inverted L from a tall tower is what operators on the top band really do.

## The rows

**Kind** says what building it takes: Defs alone, or code. **Where** is the building that takes it.

### Antennas near home

| Row | What | Where | What it does | Real? | Kind |
| --- | --- | --- | --- | --- | --- |
| RU1 | **Antenna preamplifier, for every VHF and UHF antenna** | Both ground-planes, the mast | On receive the cable's loss stops counting, and the station hears as a quiet preamplifier does (about 1 dB [authored]). Sending is unchanged. Nothing gained beside a loud machine: that noise arrives with the signal | Masthead preamplifiers are standard for weak-signal VHF and for long cable runs [unverified] | Code, small: links along the ground read the figure the sky links already do [C: `SkyAntennas`] |
| RU2 | **Link beam** | The mast | A small beam antenna clamped under the collinear and aimed once at one far place: a relay, another colony, a regular camp. About 9 dB more that way [authored; a five-element 2 m beam, unverified], nothing elsewhere | Fixed link beams on repeater masts [unverified] | Code: an aim button, the HF beam's rule [C: `BeamRule`] |
| RU3 | **Adaptive array** (far future) | The mast | A ring of elements and a computer that forms a beam on each caller and a null on the loudest noise: 10 dBi both ways and 10 dB off the colony's noise at that antenna [authored] | Adaptive beam-forming is real and in every modern mobile-phone mast; this one is better than ours [unverified] | Code; a spacer research project of its own |

### HF antennas

| Row | What | Where | What it does | Real? | Kind |
| --- | --- | --- | --- | --- | --- |
| RU4 | **Full radial field** | Trap vertical, inverted L | Sixty more wires in the ground under it: about 2.5 dB more on every band | Rudy Severns, N6LF, measured 2.5 dB between 4 and 64 radials on 160 m ([his notes](https://antennasbyn6lf.com/Misc_notes/160_m_vertical_measurements.pdf), **read**) | Code, small: an upgrade figure that adds to an antenna's gain, where today's replaces it [C: `RadioUpgrades.GainDbi`] |
| RU5 | **The long wire's far pole, and a counterpoise** | Long wire | It joins the telescopic mast (its far end from 6 m to 15 m), and gains a set of counterpoise wires at its tuner: about 1.5 dB [authored, unverified] | The usual two improvements to an end-fed wire [unverified] | Defs, with RU4's figure |
| RU6 | **A taller tower and a longer boom** | Yagi beam | Tower sections from 18 m to 27 m, for a lower angle to far places. A five-element boom: 9 dBi for 7, a narrower beam (about 52° for 66°), 25 dB front to back for 20 [authored, unverified] | Both are what a station does next after its first beam [unverified] | Defs for the tower; code, small, for the beam's figures. Its picture stays as it is unless redrawn |
| RU7 | **Capacity hats** | The four shortened dipoles | Spokes at the wire's ends take the place of part of each coil: about 1.5 dB of the 6 dB they lose comes back [authored, unverified] | End loading loses less than coils [unverified] | Defs, with RU4's figure |
| RU8 | **Superconducting coils** (far future) | The four shortened dipoles | Coils that lose nothing, kept cold by a small cooler that draws power: a six-cell antenna as good as a full-size one [authored] | Laboratories have built small superconducting antennas [unverified]; a colony could not, short of spacer work | Code, small: it needs power |
| RU9 | **Fan wires for the smaller dipoles** | 30, 17, 15 and 12 m dipoles, flat and V | Each takes wires for the bands shorter than its own, as the large ones do | The same antenna, smaller | Defs alone |

### The sky and the microwave links

| Row | What | Where | What it does | Real? | Kind |
| --- | --- | --- | --- | --- | --- |
| RU10 | **Longer booms**: **built in Radio 0.163.0 as a building of its own, the heavy tracking beam**, not an upgrade, after the owner's note on its picture: "One can be the lighter-duty model and the other a more, heavy-duty, upgraded, one?" | Tracking beam | 15 dBi toward the sky for 12 [authored] | A real pair on 5.7 m booms: 14.4 dBic on 2 m, 18.9 on 70 cm ([talking to orbit](archive/radio-orbit-gear.md#sources), S8) | Built |
| RU11 | **Cooled preamplifier** (far future) | Sky antenna, tracking beam | A preamplifier in a small cryogenic cooler: about 2 dB more on 70 cm toward a cold sky, where it decides an orbit bounce or a far, still satellite; almost nothing on 2 m, where the sky is the noise [authored] | Radio telescopes cool their receivers for exactly this [unverified] | Defs and a line of code; draws power |
| RU12 | **Tower section and a stronger radio** | Both microwave dishes | The dish from 6 or 8 m up to 20 m, so the horizon comes later; a 1 W radio for 0.1 W, 10 dB more against rain [authored] | Height is what every microwave route is planned round [unverified] | Code, small: the dish reads figures [C: `CompMicrowaveDish`] |
| RU13 | **Troposcatter set** | Large microwave dish | A link beyond the horizon, with no relay between: to about 250 km, slow, and hungry for power | Typical links are 50 to 250 km, with dishes of 1.2 to 12 m and 10 W to 2 kW ([Wikipedia, "Tropospheric scatter"](https://en.wikipedia.org/wiki/Troposcatter), **read**); the sum is ITU-R P.617, not yet read | Code, medium: a second way across for a link the horizon stops [C: `BackboneState.Horizon`] |
| RU14 | **Laser head** (far future) | Both microwave dishes | Light in place of microwaves: data many times faster, no radio noise, nothing a jammer can touch; down in rain, fog, snow and smoke | Free-space optical links are real today [unverified] | Code, medium |

### Stations

| Row | What | Where | What it does | Real? | Kind |
| --- | --- | --- | --- | --- | --- |
| RU15 | **Noise canceller** [O: yes, 3 Dec 2026] | Desk, terminal, HF station | A second small antenna and a phasing box: the single loudest machine heard at the station's antenna is cut by 20 dB [authored]. One loud neighbour vanishes; among many equal ones it does almost nothing. **The antenna's pane already tells which you have**: "Mostly from" or "Loudest of many" (0.158.0) | The MFJ-1026 and its kind, 1.8 to 30 MHz; its manual gives no figure in dB ([manual](https://www.manualslib.com/manual/1474656/Mfj-Mfj-1026.html), **read**), so 20 dB is ours. On VHF such boxes are rare [unverified] | Code: each place's noise keeps its loudest source apart |
| RU16 | **Notch filter** | Desk, HF station | Computers' whistles 15 dB quieter, as the terminal hears them already | Automatic notch filters are in most sets since the 1990s [unverified] | Code, tiny: the terminal's figure as an upgrade's |
| RU17 | **Ferrite chokes also keep machine noise off the cable** | Where the chokes fit now | 3 dB off the colony's noise on HF [authored]. Changes a built upgrade: it helps more | Common-mode chokes are the first cure hams reach for [unverified] | Code, tiny |
| RU18 | **Morse key and second receiver for the terminal** | Radio terminal | As the desk's: Morse to a convoy with a key, and twice the channels | A software radio does both in software | Defs alone |
| RU19 | **Speech processor** | HF station, terminal, a desk with the all-mode set | Single-sideband speech 3 dB stronger where it is heard [authored; makers claim 3 to 6, unverified] | In every HF set | Code, small |
| RU20 | **Diversity reception** | HF station with its second transceiver and two HF antennas | Two receivers on two antennas, so a fade on one is filled by the other: HF speech and Morse need 3 dB less [authored] | Commercial and military HF since the 1930s [unverified] | Code, small |
| RU21 | **Radioisotope battery** | Every station | A sealed heat source and thermocouples: about 60 W for ever, no charging, no wear, warm to the room. Costs uranium and plasteel [authored] | Remote lighthouses and weather stations ran on them [unverified] | Code, medium: a battery kind that fills itself [C: `PhobosBatteryChemistryDef`] |
| RU22 | **Subpersona operator** (far future) | Every station | The station keeps radio watch by itself: answers routine calls, logs them, and wakes someone only for what matters. The radar's plot extractor, for the radio | Fiction, of RimWorld's own kind | Code, medium [C: `RadioWatch`] |
| RU23 | **Passive radar** | Radio terminal | Listens for the echoes of broadcasts off aircraft: a short air picture, to about 100 km, that sends nothing, so it makes no radio noise and gives a homing missile nothing. Needs a broadcast in reach: a town's, or our own propaganda station | A commercial FM passive sensor reaches about 100 km, and researchers have seen aircraft to 150 km; hobbyists build them from software radios ([IEEE Spectrum](https://spectrum.ieee.org/passive-radar-with-sdr), **read**) | Code, medium: one more source for the radar picture |
| RU24 | **Meteor-burst modem** | Radio terminal | A few words at a time to a far town or colony, off the trails of meteors: any hour, no satellite, no help from the sun. Later, if at all [A] | Real; ranges not read [unverified] | Code, medium |

### Amplifiers

| Row | What | Where | What it does | Real? | Kind |
| --- | --- | --- | --- | --- | --- |
| RU25 | **Harmonic filter** | Both linear amplifiers, the HF station | Strong signals no longer spoil nearby television [C: `RadioTvi`] | The low-pass filter, the standard cure for television interference [unverified] | Code, small; the amplifiers gain the upgrades button |

### Radar and air defence

| Row | What | Where | What it does | Real? | Kind |
| --- | --- | --- | --- | --- | --- |
| RU26 | **Moving-target filter** | The three radars | A low target among the ground's echoes is seen as well as one in clear sky [C: the sum asks more for it today] | Doppler filtering, in every radar since the 1950s [unverified] | Code, small |
| RU27 | **Frequency agility** | The three radars and the three fire-control radars | It hops between pulses, so a jammer must come twice as close to blind it [authored; C: `BurnThroughMetres`] | The usual answer to noise jamming [unverified] | Code, small |
| RU28 | **Watch alarm** | Radar console | A bell wakes the colonist on radar watch when something unknown appears and nobody is at the console: the selective call's twin | Every air-defence room has one | Code, small |
| RU29 | **Optical tracker** | The three fire-control radars | A camera that tracks with the radar silent: jamming cannot touch it, in clear weather only, at about half the range [authored] | Rapier and Crotale carry one beside the radar [unverified] | Code, medium |
| RU30 | **Over-the-horizon radar** | A building of its own, by the long-range radar's research | An HF radar that bounces off the sky: coarse contacts 1,000 to 3,000 km out, blind nearer than that, and only while the bands are open, by the HF forecast we already have | Australia's Jindalee network works at 1,000 to 3,000 km ([Defence Science and Technology](https://www.dst.defence.gov.au/innovation/jindalee-operational-radar-network), **read**). Its arrays are kilometres long, so it is a building, not an upgrade | **[Its own record](radio-over-the-horizon.md)**, 4 Dec 2026: two sites away from home; its first two slices are built (0.200.0) |
| RU31 | **Ready rack** | The three launchers | Missiles kept beside the rails: half the time to reload [authored] | Usual | Code, small |

### Carried gear (not upgrades: new things, which need pictures)

| Row | What | What it does | Real? |
| --- | --- | --- | --- |
| RU32 | **Hand-held with a long whip** | About 3 dB more both ways, and awkward in a doorway only in real life [authored, unverified] | The first thing most people buy for a hand-held |
| RU33 | **Dual-band hand-held** | VHF and UHF in one, using whichever is better | The commonest hand-held there is |
| RU34 | **Manpack wire kit** | Thrown into a tree when a caravan camps: the manpack reaches home by the sky far better while halted, as the vehicles' halt wire does [C: `PhobosFitting_HfHaltWire`] | Every manpack carries one [unverified] |

**An honest aside [A]:** our hand-held's own antenna counts 0 dBi [D]; a real short flexible one is several decibels worse [unverified]. Making it honest would make the long whip
matter, and would shorten every hand-held's reach. It is not proposed here; say the word and it becomes a choice.

**RU22 and RU23 are leaned on** by the design of [a radio station for music and talk](radio-broadcast-station.md) (4 Dec 2026): a subpersona that plays and reads the news, and a programme for passive radar to listen by all day.

## What each lets, stops and changes, and who notices

By group, as the shared rule asks of a new behaviour. **Stops** is "nothing" throughout unless said: these only add.

| Rows | Lets the player | Changes how they play | Who else notices |
| --- | --- | --- | --- |
| RU1 | Put antennas far from the colony's noise without losing what the cable takes | Siting: distance stops being a tax on hearing | Everyone called from that station; the link sheet |
| RU2, RU3 | Reach one far place, or everyone, better | The mast becomes worth planning round | Convoys, camps, other colonies |
| RU4 to RU9 | Improve the HF antenna they have instead of replacing it | Each antenna has a next step that suits it | Far towns, the logbook, contests |
| RU10, RU11 | Hold the faintest things in the sky | Orbit work has a top end | Satellites, bounce contacts |
| RU12, RU13, RU14 | Longer, faster or jam-proof links between homes | Fewer relays; weather matters more | Every colony on the link |
| RU15 to RU17 | Answer each kind of noise with its own cure | Noise becomes a thing to diagnose: which kind, from what | The antenna's pane, the link sheet |
| RU18 to RU20 | Get more from the set they have | Small steps before a bigger antenna | Whoever they call |
| RU21, RU22 | Leave a station to itself: no grid, no watch | Relay huts and camps need less care | The watch roster, colonists' sleep |
| RU23 | See aircraft without sending | A quiet watch for a colony hiding from homing missiles | The radar picture; raiders' aircraft |
| RU25 | Run high power beside the recreation room | Stops nothing; removes a mood penalty | Colonists watching television |
| RU26 to RU29, RU31 | Keep the air picture and the missiles working under jamming, low flyers and an empty console | Air defence has answers to each counter | Raiders' aircraft and jammers; the colony's alerts |

## Cost

Radio's first rule is performance, and a design states its cost before it is built [A, none measured]:

- **Every row but four is a figure read when a link or a radar look is worked out, as today's upgrades are**: no new work per tick, per frame or per cell.
- **RU15, the noise canceller**: each place's noise keeps one more number (its loudest source). The sum is as before.
- **RU23, passive radar**, and **RU29, the optical tracker**: one more source or check at each radar look (every 30 ticks [D], per station), nothing between.
- **RU22, the subpersona operator**: it takes work away; nothing added.
- **RU30**: its cost is in [its own record](radio-over-the-horizon.md#what-it-costs) (4 Dec 2026).

## Offered before, and not repeated here

- **A direction-finding set** (a station upgrade) and **frequency hopping**: [electronic warfare](electronic-warfare.md), rows EW12 and EW23, recorded and not built.
- **Data kit for relays**: [data links](radio-data-links.md), row DL27.
- **The sky antennas, their preamplifier and the sets for orbit**: [talking to orbit](archive/radio-orbit-gear.md), SG1 to SG15.
- **Chokes on single machines, and filters on the power grid**: [machine noise](radio-machine-noise.md), rows MN9 and MN10.
- **Weather on antennas** (water in coax and sealing tape, lightning and a grounding kit, wind and ice): offered on 30 Nov 2026 and not chosen then
  ([HF station upgrades](archive/radio-hf-upgrades.md), card 5). They would bring upgrades of their own if the owner ever wants them.

## Left alone, and why

- **Coax**: its grades are its upgrade (0.157.0).
- **Satellites**: what one carries is chosen when it is built.
- **The launch silo, the QSL wall, pictures and certificates**: nothing a real one would be fitted with that the game would show.
- **The remote turret**: a night sight was thought of; how its aim is worked out was not read, so nothing is proposed.
- **Vehicles' radios and aerials**: they are fittings, with their own record ([HF in vehicles](radio-vehicle-hf.md)); a round of their own if the owner wants one.

## The owner's choices

By card, 3 Dec 2026. Each card as put, with every option offered; the first six let the owner pick any number, and **the owner picked every option on each** [O].

| Card | Options offered | Chosen |
| --- | --- | --- |
| Antennas near home | Antenna preamplifier (the agent's lean) · Link beam · Adaptive array, far future | **All three** (RU1 to RU3) |
| HF antennas | Radials and the long wire's pole (the agent's lean) · The Yagi's tower and longer boom · The shortened dipoles' coils, both kinds · Fan wires for the small dipoles | **All four** (RU4 to RU9) |
| Stations, besides the noise canceller | Notch filter, chokes and the terminal's key (the agent's lean) · Speech processor and diversity · Radioisotope battery · Subpersona operator, far future | **All four** (RU16 to RU22), with the owner's own words on the battery, below |
| Amplifiers, dishes and sky antennas | Harmonic filter (the agent's lean) · Dish tower, 1 W radio and longer booms · Cooled preamplifier, far future · Troposcatter and the laser head | **All four** (RU10 to RU14, RU25) |
| Radar and air defence | Moving-target filter, frequency agility and the watch alarm (the agent's lean) · Optical tracker and ready rack · Passive radar · Over-the-horizon radar, its record first | **All four** (RU23, RU26 to RU31) |
| Our own RTG: what form | **Both, the stations' cell first** (the agent's lean): the cell as an upgrade now, then the generator building in D'thorga Framework after a record of its own · The generator building only · The station cell only | **Both, the cell first** |
| Carried gear, which needs pictures | **Record them, build when their pictures can be paid for and picked** (the agent's lean) · Build now with recoloured copies of our own pictures · Leave them out | **Record, build with pictures** (RU32 to RU34) |
| How to build it all | Slices, starting now (the agent's lean) · **Record only for now** · The far-future rows first | **Record only for now** |

The noise canceller (RU15) had the owner's yes before the cards: "Yes, that would be a good station upgrade". The meteor-burst modem (RU24) was on no card: it stays the agent's
"later, if at all".

### Our own RTG

The owner, on the stations card: "Perhaps we can make our own RTG that is similar to the one found in Rimatomics? I was going to suggest that we use the Rimatomics RTG as a soft-dep
but if we make our own, there are no dependencies plus we can improve on it, use our own radiation modelling all the way, etc. ^ ^ Although... we could still use their plutonium
as a soft-dep and fallback to uranium which is vanilla."

- **Rimatomics' own** [D, `python scripts/query-defs.py patched RimatomicsRTG`, 3 Dec 2026]: one cell, can be packed up, **1,200 W**, for 100 steel, 250 silver, **120 plutonium**,
  4 components and 1 advanced component. What its own class does beyond making power was not read.
- **Ours, as chosen** [O]: no dependency; fuelled by Rimatomics' plutonium where that mod is active and by uranium otherwise; our own radiation model throughout.
- **Two things, the cell first** [O]: RU21's sealed cell for a station (an upgrade, no picture), then a generator building in D'thorga Framework that powers anything.
- **The building needs a record of its own before it is built** [A]: its output and how it falls over the years, its heat, what a damaged or destroyed one does under our radiation
  model (a risk, so by the shared rule a grade and a setting), its fuel by either mod, its picture, and how a save keeps it. The cell's figures (RU21's 60 W) are set with it, so the two agree.

## Build order [A], each slice on the owner's word

One version a slice, so each can be installed and tested alone.

| Slice | Rows | What |
| --- | --- | --- |
| 1, **built** (0.164.0) | RU15 to RU18 | The noise cures: the noise canceller, the notch filter, chokes against machine noise, the terminal's Morse key and second receiver |
| 2, **built** (0.167.0) | RU1, RU4 to RU7, RU9, and the low bands' two | Antenna fixes: the antenna preamplifier, radial fields, the long wire, the Yagi, capacity hats, fan wires |
| 3, **built** (0.186.0) | RU19, RU20, RU25, then RU21 | Station and amplifier extras: speech processor, diversity, the harmonic filter; the stations' RTG cell, with the RTG's own record |
| 4, **built** (0.187.0) | RU2, RU12, RU13 (RU10 was built before) | Beams and dishes: the link beam, the dishes' tower and radio, troposcatter |
| 5, **built** (0.192.0) | RU26 to RU29, RU31, RU23 | Radar: moving-target filter, frequency agility, the watch alarm, the optical tracker, the ready rack, passive radar |
| 6, **built** (0.194.0) | RU3, RU8, RU11, RU14, RU22 | The far future: adaptive array, superconducting coils, cooled preamplifier, laser head, subpersona operator, behind spacer research of their own |
| Records first, **both written** | RU30, the RTG building | [The over-the-horizon radar](radio-over-the-horizon.md) (slices 1 to 4 built, 0.200.0 to 0.205.0) and [the RTG generator](rtg.md) (built) |
| With pictures | RU32 to RU34 | The carried gear, when its pictures can be paid for and picked |

## Slice 1 as built (Radio 0.164.0)

On the owner's word, 3 Dec 2026: "Build slice 1 please". Every figure is authored [A], for the owner to revise.

- **RU15, the noise canceller** takes 20 dB from the one source loudest to that receiver: on its own band, and after its blanker and notch filter. A source here is a merged one, the
  machines of one kind in the same 8 by 8 cells, which is what a real one does too: it turns a null toward a direction, not toward a machine. It works on VHF and UHF as well,
  where real ones are rare.
- **RU16, the notch filter** is the terminal's own figure, 15 dB, as an upgrade for the desk and the HF station.
- **RU17, the chokes** take 3 dB off all the colony's noise, on HF only and only for a station with coax on that antenna. Chokes already fitted gain it.
- **RU18 was wrong about the terminal** [C]: it has four channels already, so the desk's second transceiver, whose figure of two replaces the station's own, would have halved them. It
  has an upgrade of its own instead, the **second software radio**, eight channels for four: twice as many, as the desk's gives. The Morse key is the desk's own.
- **The culprit is named by band and after the gear** [A], an addition: on HF an engine is about 36 dB louder than at the reference frequency and a console is not, so the same antenna
  can have two different loudest neighbours. A machine the canceller has silenced is no longer blamed on the link sheet; the antenna's pane speaks of the place, and still names it.
- **Cost** [not measured]: three more numbers kept with each place's noise, and one comparison a source. Nothing new runs.
- **Costs to build** [A]: canceller 10 steel and 3 components, notch filter 5 and 1, second software radio 10 and 3 (after software radio); the rest as they were.

## The low bands and the pictures (owner, 3 Dec 2026)

The owner sent the Upgrades window of a 160 m dipole (telescopic mast, lattice tower, fan wires): "It was things like this which felt unsuitable." The cards, as put:

| Card | Options offered | Chosen |
| --- | --- | --- |
| What felt unsuitable | The words don't fit · Masts as an upgrade · Fan wires on it · Nothing made for 160 m | **Masts as an upgrade**, **Fan wires on it**, and "The fact that it describes a lattice tower as well when visually, you can see none." |
| The two masts on 160 m and 80 m | Keep, made honest (the agent's lean) · Only the lattice tower · Neither mast | The owner's own words: "The tower and any like it should resemble visually what the upgrades can offer and vice versa. It's disingenious otherwise in my opinion." |
| Upgrades made for the low bands | Separate receiving antenna · Feed it as an upright · Reflector wires beneath | **Reflector wires beneath** and **Feed it as an upright** |
| When | With slice 2, now (the agent's lean) · Only these fixes now · Record only for now | **With slice 2, now** |

**What was wrong** [C]:

- **The mast's words were false on 160 m and 80 m.** They said a higher dipole sends less to the region close by. By our own rule, from 10 m on 160 m: 15 m gives 3.2 dB more near and 3.5 far;
  25 m gives 6.8 and 7.9. On 80 m the tower still gives 2.9 dB straight up. The words were written for 20 m.
- **The window never showed the tower.** A fitted mast has been drawn on the map since 0.64.0, and the player who has not bought one could not know.
- **Five upgrades of the VHF and UHF antennas were never drawn at all**: the ground-planes' taller pole, and the mast's extension, longer collinear, aviation and marine antennas.
- **A mast on an inverted L did almost nothing by the sky**: the rule for an upright ignores its height.
- **Two masts cost as one.**

**How the agent read the answers** [A], for the owner to revise:

- **The masts stay, and are shown**: on the map, in the window, and with what they do for that very antenna.
- **Fan wires are no longer offered on 160 m**, as the owner ticked them as feeling wrong, and confirmed by card on 3 Dec 2026: "No, leave them off" [O], over offering them again. An antenna that has them keeps them.
- **An antenna with two masts pays for two.**

## Slice 2 as built (Radio 0.167.0)

With D'thorga Framework 0.416.0. Costs and work are authored [A], and so is every figure not sourced below.

- **The window draws the building** with each upgrade on it, from the same list of pieces as the map's own picture, and says what the upgrade does by the sky for 5, 30 and 80 tiles away,
  by the links' own rules, so the two cannot differ [C: `AntennaFigures`, `AntennaText`, `UpgradePicture`].
- **RU1, the antenna preamplifier** for both ground-planes and the mast: 20 dB of gain and a 1 dB noise figure, by Friis's formula, as the sky antennas' [C: `RadioEndpoint.NoiseFigureOn`]. On VHF
  and up only: on HF the sky is the noise.
- **RU4, the radial field**: 2.5 dB, N6LF's measurement from 4 to 64 radials on 160 m, used on every band.
- **RU5, the long wire**: its telescopic far mast counts as 9 m on average for 6. The counterpoise adds 1.5 dB.
- **RU6, the Yagi**: the taller tower, 27 m; the five-element boom, 9 dBi, 52 degrees and 25 dB, with a picture of its own.
- **RU7, capacity hats**: 1.5 dB.
- **RU9, fan wires** for the 30, 17, 15 and 12 m dipoles, 0.5 dB below a dipole each.
- **The upright feed**, 160 m and 80 m, flat and V: 0 dBi as an upright, with 3 dB more of the colony's noise, the inverted L's figures. It works its own band alone, and a switch makes it a
  dipole again. Real: MFJ's manual for its MFJ-1777 says to "connect together the bottom ends of the feedline" on 160 m and feed it "against the station ground", with four or more long
  radials at least ([page 3](https://www.manualslib.com/manual/2456460/Mfj-1777.html?page=3), opened).
- **Reflector wires**, 160 m and 80 m: 0.2 dB over sea or fresh water, 0.4 wet, 1.0 medium, 1.9 dry or ice, straight up, and nothing at the horizon.
  **Generous** [A]: those are a full ground screen's figures by L. B. Cebik, W4RNL, from a search summary. His page, opened, says "Simple one wire and multi-wire ground screens are simply not
  good enough" and wants one 1.5 by 1 wavelengths ([his note](https://antenna2.github.io/cebik/content/wire/nvisht.html); its tables are pictures and were not read). We draw seven wires and
  let them stand for it: at a true 160 m size it would cover the colony.
- **Height for an upright wire** (the inverted L, and a dipole fed so): the radiation resistance of a short upright with a long top, 160 pi squared (h / wavelength) squared, at most 36 ohms, against
  10 ohms lost [authored]. On 160 m telescopic masts give an inverted L 1.9 dB, and towers 3.2.
- **Pictures**: all put together from our own shipped ones by `assets/phobos-radio/compose_upgrades.py`; nothing was generated.
- **Cost** [not measured]: the pictures are in the map's mesh; a figure more is read when a link is worked out; the window works its pictures out only while open.

**Nothing is left to match, by the same rule** [C]: the radars' taller towers and the larger fire-control radars' phased array are drawn since slice 5, and the preamplifier's box on the six antennas that look up since slice 6.

## Slice 3 as built (Radio 0.186.0)

With D'thorga Framework 0.440.0. Everything here sits inside a case, so by the shared rule none of it has a picture. Costs, work and the figures not sourced below are authored [A].

- **RU19, the speech processor**: 3 dB, taken off what the **other end** needs to follow speech, as it makes this end's talk denser and changes nothing it hears. Elecraft measured about 4 dB more
  average power from its best one ([its note](https://elecraft.com/blogs/elecraft-news/elecraft-k4-compression-with-cessb), a search summary), so 3 is modest. It does nothing for Morse or digital.
  **For the HF station alone: the row was wrong about the desk and terminal** [C]. Nobody in this mod talks on single sideband on VHF or UHF, so there it would have done nothing.
- **RU20, diversity reception**: 3 dB less needed by the station itself, on a band **at least two of its antennas work**, for a path the sky carries, as fading is the sky's doing. Beverage and Peterson of
  RCA patented it in 1928 ([US 1,874,866](https://patents.google.com/patent/US1874866), a search summary): short waves faded differently on antennas a few hundred feet apart. No source read
  gives a figure in decibels for two, so 3 dB stays authored, and **how far apart the two antennas stand is not asked** [A]. It needs the second transceiver, as that is the second receiver.
  The station's pane names the bands it hears on two, or says it has none yet.
- **RU25, the harmonic filter** on both linear amplifiers and the HF station. The signal is clean only when **every amplifier it goes through** has one, or, with none, the station has [C: `RadioEndpoint.Filtered`].
  The amplifiers gained the Upgrades button with it.
- **RU21, the radioisotope cell**: 70 W and not 60, with its reasons, and the generators built after it (Framework 0.441.0), in [radioisotope power](rtg.md).
- **Cost** [not measured]: two numbers more on an antenna's end of a link, and the list of doubled bands worked out when the net is.

| Upgrade | Fits | Cost | Work and skill | After |
| --- | --- | --- | --- | --- |
| Radioisotope cell | Desk, terminal, HF station | 15 plasteel, 40 uranium (or 7 plutonium), 2 components | 2,400, 7 | Fabrication |
| Speech processor | HF station | 5 steel, 1 component | 500, 4 | HF radio |
| Diversity reception | HF station, after its second transceiver | 10 steel, 2 components | 700, 5 | HF radio |
| Harmonic filter | Both linear amplifiers, HF station | 10 steel, 1 component | 500, 4 | Linear amplifiers |

## Slice 4 as built (Radio 0.187.0)

What each of these shows from outside is drawn on the building, put together from our own pictures by `assets/phobos-radio/compose_upgrades.py`; nothing was generated. Costs, work and the figures not sourced below are authored [A].

- **RU2, the link beam**: 10.5 dBi toward the place it is aimed at. DK7ZB's five-element beam for 2 m, on a 1.5 m boom, has 10.6 dBi, 51 degrees and 24 dB front to back
  ([its page](https://www.qsl.net/dk7zb/PVC-Yagis/5-Ele-2m.htm), **read**). **The row said about 9 dB more; it is 7.5 over the mast's own antenna and 4.5 over the longer one** [C: `CompLinkBeam`]. The better of beam and mast
  counts along each way, so it can only help. Simplified: one gain on VHF and UHF alike, no loss in joining the two, and it works the mast's own bands, not the aviation and marine antennas'.
  Aimed by the player, at one of the colony's places or any tile, and kept so, even when the mast moves. Aiming is free and at once [A]. Its picture is one of sixteen.
- **RU12, the tower**: 20 m for 6 or 8, so two small dishes see 37 tiles over flat ground and not 20. Away from home the mast's or the post's height counts, as before. **The radio**: 1 W for 0.1 on the three ordinary
  bands. It is inside the dish's case and has no picture.
- **RU13, troposcatter**. The sum is **ITU-R P.617-6 (09/2025), section 4.1, read in full** [C: `TroposcatterRule`]: the loss grows with the angle the wave must turn at, the distance and the frequency, with a penalty for narrow beams.
  Checked by hand in its test, and against the older method it replaced (about 222 dB for 224, at 4.7 GHz and 250 km over a smooth planet). The horizon at each end is the planet's edge or the highest ground on the way, so **hills raise
  the angle and cost, and do not block**. The direct way still counts where it loses less.
  - *The set* [A]: 4.4 to 5 GHz, 2 MHz wide, 100 W, a 3 dB receiver, 1 to 6 Mbit/s. It draws 1,000 W more at home while a link is set to it, whether or not anything crosses.
  - *The reach* [run]: 120 tiles between two large dishes on flat ground, 130 with towers, on the radio's squeezed kilometre a tile. That is about five times what they see, as with real ones, whose links are 50 to 250 km.
  - *Simplified*: steady. It is planned for nine hours in ten; the real loss swings 5 to 10 dB through a summer's day and 10 to 15 through the year (P.617-6), and its fast fading is taken as evened out by the set. The air's two world maps are one figure each.
  - **Homes and relay posts only.** A post's keepers are taken to run a generator, which is not modelled; a relay mast's panel could not give a kilowatt. **Since Radio 0.552.0 a mast may too, on its generators** (the owner's report of 24 Dec 2026, that the option was "never available"): masts took packed generators in 0.488.0, and this refusal had never been read again. A set in use asks the same 1,000 W as at home, after the mast's extras and before its amplifiers, in the order the links were put on the band [A]; a radar site gives what its radar at its best leaves [A]. Cost: a walk over the colony's links, a handful, when a link is looked at. It leans on the [relays](radio-advice-and-relays.md#relays) for the posts.
- **Two dishes of a kind can now differ**, and a link away from home names only its dish's kind. So the best fitted serves a link first, and a troposcatter link chooses before the rest [A].
- **The four questions** for troposcatter: it **lets** two homes be joined with nobody between; it **stops** a hill or a lost relay ending a link; it **changes** where a chain is worth building, as one hop is slow but goes five times as far;
  **everyone who calls or gets mail** at either end notices.
- **Cost** [not measured]: the link beam is one bearing when a link is worked out. A troposcatter link walks the ground between its ends once each time it is weighed, which is when something about it changes. The pictures are in the map's mesh, but for a dish's head, which was drawn each frame already.
- **Risk**: none to people or things, and no setting.

| Upgrade | Fits | Cost | Work and skill | After |
| --- | --- | --- | --- | --- |
| Link beam | Mast | 20 steel, 1 component | 900, 5 | Local radio |
| Dish tower | Both microwave dishes | 120 steel, 1 component | 4,000, 8 | Microwave links |
| One-watt radio | Both microwave dishes | 10 steel, 3 components | 1,200, 6 | Microwave links |
| Troposcatter set | Large microwave dish | 60 steel, 8 components, 2 advanced components | 5,000, 8 | High-power amplifiers |

## Slice 5 as built (Radio 0.192.0)

Costs, work and the figures not sourced below are authored [A], for the owner to revise. What shows from outside is drawn on the building, put together from our own pictures by
`assets/phobos-radio/compose_radar.py`; nothing was generated or paid for.

- **RU26, the moving-target filter**: below 100 m the ground's echoes cost a radar 10 dB, and with the filter nothing [C: `CompRadar.SeesMetres`]. Textbook filters are said to give 20 dB and more (search
  summaries only), so 10 is modest. **Honest finding: little in the game flies that low.** Air raids come in at 300 m and nothing of ours cruises below 600, so it matters only for something that crosses high
  ground low down, or another mod's low flyers. The description says it changes nothing higher up.
- **RU27, frequency agility**: 6 dB, as the jammer must cover four times the band. A jammer that spreads over ten times the bandwidth puts about a tenth of its power in the channel
  ([the US Air Force Academy's course](https://usafa-ece.github.io/ece-495-ew/block02/L17_ElectromagneticAttack_Reading.html), **read**), and four times is ours. A radar then sees 1.41 times as far through
  the same jammer, which is what a jammer twice as far off would allow: the row's "twice as close" [C: `RadarRule.SeesThroughFactor`].
- **RU28, the watch alarm**. **Honest finding: the radar alarm (RR1, 0.126.0) already rings for a raid the radar holds, free, at any working console.** So the bell is for what that leaves out: an aircraft,
  a missile or a shell that is not ours and still unknown. Once a game hour at most [A], never while somebody is at a scope. What it has rung for is not saved, so it may ring once more after a load.
- **RU29, the optical tracker**: a camera for heat and daylight on each fire-control radar, seeing half of its own missiles' reach: 3.4, 12.5 and 17.5 km. Crotale carries a thermal camera for 19 km and a
  daylight one for 15 beside a 30 km radar, and Rapier began with an optical tracker for clear weather (Wikipedia on both, **read**). Day and night alike; rain, snow and fog blind it.
  - It serves shots over the map, the guns a fire-control radar lays, and the scope, which shows what jamming hides from the radar while the camera sees it.
  - **It changes nothing for raids still on their way in**: firing at those has never asked about jamming.
  - **No switch to go silent** [A]. Nothing homes on a radar of the player's in the game today, so it would have done nothing.
- **RU31, the ready rack**: half the time between launches, as the row says. **That alone was nearly worthless**, at 90 to 300 ticks, so it **also holds as many missiles again** [A]: 8, 6 and 2, for 4, 3 and 1.
  Taken off, what the rails cannot hold is put down beside the launcher. The three launchers gained the Upgrades button with it.
- **RU23, passive radar**, on the radio terminal. It is one more eye in the radar picture: it holds raids back, marks contacts and opens a scope of its own.
  - *The sum* is the bistatic radar equation [C: `PassiveRadarRule`], with Howland, Maksimiuk and Reitsma's figures (*FM radio based bistatic radar*, IEE Proceedings 152(3), June 2005,
    [the paper](https://theiet.org/media/11278/fm-radio-based-bistatic-radar.pdf), **read**): 96.8 MHz, 47 dB of gain from listening long, 15 dB wanted. Theirs followed aircraft to 150 km by a 50 kW station on a
    375 m mast. With an authored 5 dB receiver our sum gives their result with about 11 dB in hand. **They give no noise figure**, and name the direct signal, up to 90 dB over the echo, as the true limit. We take it as cancelled.
  - *The broadcast* [A]: any town with a radio within 12 tiles (360 km), hostile or not, counts as 10 kW on a 100 m mast, for a small town's. Or our own evening programme, from another station than the one listening.
  - *The antenna*: any VHF one that hears all round; beams and those that look up are left out [simplification]. 100 km at most.
  - *What spoils it*: the colony's own noise and a radio jammer. **A radar jammer does not touch it.** No data link carries it, and it has no ring on the world map, as it sees differently on every side.

  | Ten-pod drop, best side and worst side, km [run] | No added noise | 20 dB | 30 dB | 40 dB |
  | --- | --- | --- | --- | --- |
  | Town 60 km off | 100, 100 | 100, 49 | 80, 20 | 9, 6 |
  | Town 150 km off | 100, 100 | 64, 30 | 11, 9 | 0 |
  | Town 300 km off | 100, 32 | 19, 16 | 3, 2 | 0 |

  **So where the antenna stands decides it**, as the owner found for every other radio: beside the machines it is deaf. A low air raid (300 m) is seen only by a near town's broadcast, 84 and 52 km at 60 km off, and
  not at all at 150: it is under the broadcast's horizon.
- **The pictures that were owed**: the radars' towers, with the antenna turning at the top, and the larger fire-control radars' array, four sloping faces in place of their dishes. The window shows each before paying, and says how far a low
  aircraft is seen from that very station without and with the tower.
- **The four questions**: passive radar **lets** a colony watch its sky with no radar of its own; it **stops** a radar jammer blinding it altogether; it **changes** where an antenna is worth a long cable; **whoever is raided**
  notices. The rest keep the radars and launchers working where a counter would have stopped them.
- **Cost** [not measured]: a figure more at each radar's look. The watch alarm looks at the contacts every 250 ticks, only with one fitted. Passive radar weighs its station's few antennas every 250 ticks, lists the towns round it
  once a game hour, and does one sum a broadcast for each thing in flight the picture looks at. Without the upgrades, one figure read a station and a console in that time. The pictures are in the map's mesh, but for the turning ones.
- **Risk**: none to people or things, and no setting. The alarm costs a colonist a night's sleep, which is what it is for.

| Upgrade | Fits | Cost | Work and skill | After |
| --- | --- | --- | --- | --- |
| Moving-target filter | The three radars | 20 steel, 5 components | 2,500, 7 | Radar |
| Frequency agility | The three radars, the three fire-control radars | 30 steel, 6 components, 1 advanced component | 3,500, 8 | Radar |
| Watch alarm | Radar console | 10 steel, 1 component | 500, 4 | Radar |
| Passive radar | Radio terminal | 20 steel, 6 components, 1 advanced component | 3,000, 8 | Radar |
| Optical tracker | The three fire-control radars | 40 steel, 5 components, 1 advanced component | 4,000, 8 | Surface-to-air missiles |
| Ready rack | The three launchers | 100 steel, 2 components | 3,000, 6 | Surface-to-air missiles |

**Added since:** buried launch cables for the three fire-control radars (Radio 0.551.0, [RD37](radar-and-air-defence.md#rd37-a-battery-laid-out-freely-23-dec-2026)).

## Slice 6 as built (Radio 0.194.0)

Costs, work, watts, research and the figures not sourced below are authored [A], for the owner to revise. What shows from outside is drawn on the building by
`assets/phobos-radio/compose_far_future.py`, by script and from our own pictures; nothing was generated or paid for. The subpersona is inside the case and has no picture.

- **Research**: four spacer projects [A]. *Superconducting radio* (4,000) after HF radio; *adaptive arrays* (4,000) after software radio; *subpersona operators* (5,000) after those; *laser links* (4,000) after microwave links.
  The first two and the last also want the game's advanced fabrication.
- **Power** [A]: gear at an antenna draws it **up the coax from the station**, as real masthead preamplifiers do, so no conduit goes to a mast. The first working station on a cable pays [C: `FeedlineService.CoaxWatts`].
- **RU3, the adaptive array**: a beam of 10 dBi on whoever it talks to, on 2 m and 70 cm, along the ground, and 10 dB less of the colony's noise and of any jammer. Eight elements gain at most 9 dB over one [textbook], so 10 dBi with the
  element's own is near the most there is; a null of 10 dB is shallow beside real ones [A]. The better of array and antenna counts, as for the link beam. **Left out**: the aviation and marine antennas, and the sky, where the
  mast is as it was.
- **RU8, superconducting coils**: 1.8 dBi. A short dipole that loses nothing has 1.76 against a full-size one's 2.15 [textbook]. **Capacity hats then add nothing**, as they only spare the coils' loss. Real ones would be so narrow in band that
  each change of frequency meant tuning again; left out [simplification].
- **RU11, the cooled preamplifier**: 0.8 dB off its 1 dB [A]. Toward a quiet sky that is **about 2.2 dB on 70 cm and 0.6 dB on 2 m** [run], as the row guessed. It wants the ordinary antenna preamplifier first.
- **RU14, the laser head**. The sums are **ITU-R P.1814-1 (September 2025)**, equations 2, 8, 9 and 11 ([the recommendation](https://www.itu.int/rec/R-REC-P.1814-1-202509-I/en), **read**) [C: `LaserRule`]:
  the beam's spreading, what hangs in the air by how far one sees, and what falls. **It states them for paths up to 5 km**; ours are longer, by the same sums.
  - *The set* [A]: 1 W at 1,550 nm through 20 cm of glass, spread over a tenth of a milliradian, 9 dB lost besides; 10 Gbit/s, 2.5 or 622 Mbit/s as less light arrives. A real link of both kinds, light with radio behind it, is described at 10 Gbit/s
    (the abstract of a 2020 SPIE paper, search summary only).
  - *Light rides on the link and never makes one* [A]. The band behind it decides whether there is a link at all, so weather only slows it. Light needs a clear straight line, where radio bends a little past the horizon.
  - *The weather* is each end's own map's, read from the game: how far one sees by what the weather does to aim. Where no map is loaded, rain is the one the links already had and fog is a roll by the land's yearly rainfall, a tenth of the time at most [A].
    Smoke counts round a dish at home.
  - **Honest finding: the row's other two gains were there already.** Nothing in the game jams a microwave link and no machine noise reaches one, so light adds speed alone: 10 Gbit/s for at most 336 Mbit/s. Little that crosses a link today needs it.
  - [run] **45 km of clear air carries the full 10 Gbit/s, and light rain or fog over 20 km stops it.** One kilometre in steady rain still runs at full speed.
- **RU22, the subpersona operator**: every call that reaches the station is heard. It answers what is routine, writes it in the log and leaves word, or tells whoever is up. **It wakes somebody only for raiders, other danger on its way, and a colonist's call for
  help** [A]. Nobody goes to keep watch by themselves any more, but in a fight; whoever the player sends still does. **What takes a person still takes one** [A]: a chat, a picture, a strange signal, ships' talk, a digital contact.
- **The kettle** (not a row; the owner, 4 Dec 2026: "Just something harmless and non-consequential beyond a mere mention"). A station that has sent data for an unbroken game hour says: "The set is too hot to touch. Somebody has put the
  kettle on it." Nothing is saved and nothing comes of it. The duty cycle that would burn a real set out is left out, on the owner's word.
- **The four questions**: the array **lets** one mast do what a ring of beams would; the subpersona **stops** calls being missed and nights being lost to the watch; light **changes** what a clear day is worth; **the watch roster and whoever slept** notice.
- **Cost** [not measured]: the array, the coils and the cooler are one figure more where a link is worked out already. A station looks at its cable's upgrades every 250 ticks. A link with two lasers reads the weather at both ends when the links are looked at,
  and weighs light only when something changed. The subpersona is one figure more at the watch's own look. The pictures are in the map's mesh, but for the laser, which turns with its dish.
- **Risk**: none to people or things, and no setting. *Rain weakens microwave links* now speaks for light as well: off, the air is taken as dry and clear.

| Upgrade | Fits | Cost | Work and skill | Draws | After |
| --- | --- | --- | --- | --- | --- |
| Adaptive array | Mast | 80 steel, 8 components, 3 advanced components | 8,000, 10 | 150 W | Adaptive arrays |
| Superconducting coils | The four shortened dipoles | 20 steel, 10 gold, 2 advanced components | 4,000, 8 | 80 W | Superconducting radio |
| Preamplifier cooler | The six antennas that look up | 15 steel, 2 components, 1 advanced component | 2,500, 8 | 80 W | Superconducting radio |
| Laser head | Both microwave dishes | 15 steel, 3 components, 2 advanced components | 3,500, 8 | 60 W | Laser links |
| Subpersona operator | Radio desk, terminal, HF station | 10 steel, 4 components, 3 advanced components | 5,000, 8 | 60 W | Subpersona operators |
