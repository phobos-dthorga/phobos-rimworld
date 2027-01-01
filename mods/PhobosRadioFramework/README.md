# D'thorga Signals and Society: radio, diplomacy and the world

![A colonist calling on a hand-held radio beside an old truck with a whip aerial, a lattice mast and a lit settlement far off at sunset](About/Preview.png)

Radio that works like radio: distance, walls, rock, roofs and your own machines' noise decide every contact, by a real link budget
(doubling the distance costs 6 dB). From a hand-held and a first mast it grows to towns, convoys, the far side of the planet,
satellites, radar and radio telescopes, and with them the life of the wider world that radio carries: mail and newspapers, pen
pals, savings and loans, joint research, help from other factions, client states and wars.

One of House D'thorga's mods (also spelt dthorga). Formerly D'thorga Radio Framework.

Version 0.636.0, built 1 January 2027 for House D'thorga.

## Read this first (gotchas)

- **Needs D'thorga Framework and Vanilla Expanded Framework**, and **RimWorld 1.7**. Load it after Core, the DLCs, Harmony, Vanilla
  Expanded Framework and D'thorga Framework; its About file asks for that order, so RimSort sorts it for you. Harmony comes with
  D'thorga Framework. Convoys, aircraft and boats on the radio need Vehicle Framework.
- **Decide *Metres per map cell* before you start a colony** (1 at first, 0.5 to 30). It changes every distance and coax loss, so
  changing it in a running colony changes which radios reach each other.
- **Every powered machine makes radio noise**: solar panels and lamps a steady hiss, workbenches and heaters clicks, computers
  whistles. **Site antennas away from the workshop and the solar field**; a selected antenna names its noisiest neighbour. HF hears
  machines far worse, **about 36 dB on 40 m against 2 m**: put HF antennas well away, fit a noise blanker for engines and motors, or
  turn on *Gentler machine noise on HF*.
- **The radio terminal's own computer drowns antennas within a few cells**, its stub included (*Computers make radio noise*
  turns it off). **Linear amplifiers only help antennas whose coax passes through them.**
- **A call from outside is heard only while somebody listens**: a neighbour asking for help or an ally's raid warning is missed when
  nobody is at a desk and no awake colonist has a hand-held in touch. Keep **Radio watch** ticked for someone, or fit the
  **selective call** upgrade, which wakes whoever sleeps with Radio watch highest.
- **A station serves only so many radios**: the desk 5, the terminal 20, twice that with their second transceiver or software radio.
  Past that a colonist reads **net busy** and gets no "in touch" mood.
- **HF reaches every faction with radio, across the planet**: expect more radio traffic, some of it from places too far to help.
  **An HF antenna carries one call at a time**, so a contest on your only beam keeps far calls off it until it ends.
- **The hand-held is worn on the belt**, so it cannot go with a shield belt. One carried in the inventory works as well (a Combat
  Extended loadout puts it there).
- **A jammer switched to radios drowns your own radios too**, remote-driven vehicles and radio-linked turrets included.
- **Antennas, stations and amplifiers pack up and move with their upgrades.** Run coax to the new spot, and let an upgrade being
  fitted finish first, or that work is cancelled. Radar does not pack up.
- **The HF tables add about 3.3 MB** to the mod.
- **Safe to add to a running colony.**
- **Client states are factions of their own in your save**: with any client founded or taken, removing this mod leaves factions whose type
  no longer exists, and the save may not load. Try them in a temporary game first ([Client states](../../docs/player-guide/client-states.md)).
- **Safe to remove once you deconstruct every radio building and drop every hand-held**, and **no raid is on a home map**: raiders sent
  first for a radio, a picture's target or your stores are led by this mod, and removing it mid-raid leaves them leaderless, with errors on
  load. The first load afterwards shows one harmless
  "could not find class" error, and one more while a rare station or DX expedition is on the air (its world mark; its quest closes by
  itself). **With Vanilla Achievements Expanded**, our eight achievements leave empty cards in the save. Every
  mod's steps are in [Removing a mod](../../docs/player-guide/getting-started.md#removing-a-mod).

## What it adds

**How to build, use and grow each part is in the player guide's radio chapters; this README keeps the figures, the upgrades and the
settings.** Start at [Radio](../../docs/player-guide/radio.md).

### Care letters, tapes and friends by letter

- **A quiet Care folder**: what a far doctor writes back about a patient waits beside the inbox, with no lamp or alert unless it is
  grave ([the guide](../../docs/player-guide/care-and-tapes.md#the-care-folder)).
- **Tapes for a bad day**: colonists record a tape for each other, played in a breakdown over the listener's own radio where they
  wear one, so nobody has to go near. A wallet holds 24 ([the guide](../../docs/player-guide/care-and-tapes.md#tapes-for-a-bad-day)).
- **A counsellor by mail**: write about somebody low, broken down or unconscious to a friendly town or your other home. The same
  person answers each time, by letter, voice or video, and their words may end a breakdown
  ([the guide](../../docs/player-guide/care-and-tapes.md#somebodys-troubles-to-a-counsellor)).
- **A tape shelf, a tape recorder and its camera**: the shelf keeps 240 tapes or wallets on two cells; the recorder needs no radio
  and no power and keeps four tapes by somebody's bed; with its camera, tapes have pictures
  ([the guide](../../docs/player-guide/care-and-tapes.md#the-shelf-the-recorder-and-its-camera)).
- **People look after each other by mail**: somebody low writes for themself, a friend or doctor for one who has broken down, a
  doctor sends a patient's readings, and tapes play by themselves in a breakdown. Each person has a choice of their own
  ([the guide](../../docs/player-guide/care-and-tapes.md#what-they-do-by-themselves)).
- **Friends by letter**: your people write to radio friends, visitors, family, their own at another home, or a stranger. Out of it
  come moods, small gifts, visits, quarrels, love, and once in a long while somebody who asks to live with you
  ([the guide](../../docs/player-guide/friends-by-letter.md)).
- **A radio licence on the Identity tab**: a colonist's callsign, kept once earned, over the home it was issued at, with their
  hours and cards; some strangers carry one too, and reading it tells you if you have talked to their station
  ([identity](../../docs/player-guide/identity.md)).
- **Frenemies**: two who think both well and badly of each other tease each other with notes; when one lies hurt, the other fetches
  them and complains later ([the guide](../../docs/player-guide/friends-by-letter.md#frenemies)).

### Everything else, by chapter

| Chapter | What it adds |
| --- | --- |
| [Radio](../../docs/player-guide/radio.md) | Hand-helds on VHF and UHF, the base station and the radio terminal, coax and hardline, whip, ground-plane and mast antennas, linear amplifiers, station batteries and solar, and a remote gun turret watched from a station. A link budget for every contact, both ways; coverage painted on the map; the Net and Waterfall tabs; the "In touch with home" mood |
| [Talking on the radio](../../docs/player-guide/radio-people.md) | Calling factions for a trader, military aid, peace or a check-in; radio watch and standing orders; calls for help and sightings, passed on by whoever hears them; advice by radio from your own people or another faction's doctor or mechanic; trading by radio and the evening trade net; chats, a radio friend, callsigns and School of the Air (Biotech); guests and prisoners on the air; pirate and propaganda stations (Ideology); strange signals at night (Anomaly, off); a machine mind that keeps the watch |
| [Towns and neighbours](../../docs/player-guide/radio-towns.md) | Each town's own radios, its past and its years; towns that save up, lose masts and change hands; neighbours who ask for your doctor or mechanic, by radio or by runner; favours owed to you |
| [The Market](../../docs/player-guide/market.md) | Shares in towns and papers of factions, bought through your credit union at prices that follow what each town really had left over; a board of flaps, a map of markets, and what war and conquest do to what you hold. **Shares in your colony** sells a part of your own, and **Holders can rule you** (off) gives those holders power |
| [Betting](../../docs/player-guide/betting.md) | Bets on harvests, wars and your own colony, from one pool that what truly happens decides; slips and a betting board for your people. **A betting habit** can grow from it, and there is a way out |
| [Radio on the road](../../docs/player-guide/radio-convoys.md) | A caravan's, convoy's or aircraft's reach home on the world map, where a tile counts as 1 km for radio and hills between tiles cost signal; repeaters, repeater masts and repeater sites; microwave links, troposcatter and laser heads; road cameras; the slow-scan console; the air and marine bands; calling a loop vehicle for a load |
| [HF radio](../../docs/player-guide/radio-hf.md) | The HF station on every band from 160 m to 10 m; dipoles, verticals, a long wire, an inverted L, a Yagi beam and a manpack; bands that open by the hour, the season and the sun, and close in a solar flare; HF sets and antennas in vehicles; the Morse key; weak-signal digital; the beacon chain |
| [Radar, missiles and jamming](../../docs/player-guide/radar.md) | Radar upgrades and passive radar; other factions' flights, and their wars over your region, never at you; the radar's memory; over-the-horizon radar; jamming radios and enemy uplinks |
| [Satellites and orbit](../../docs/player-guide/radio-satellites.md) | Satellites, the big-dish satellite a hand-held reaches; sky antennas, tracking beams, the satellite dish and the bounce array; a manpack, a dome, a flat antenna and a hand-pointed beam for the road; hailing trade ships overhead; bouncing off things in orbit; recon satellites whose pictures come home over the radio |
| [Radio telescopes](../../docs/player-guide/radio-telescopes.md) | A 13 m dish, a bowl and a whole valley that find pulsars, molecules and galaxies for research, and whose radar sees a meteorite hours or days ahead; a telescope in orbit that maps the galaxy; ties with twelve other mods |
| [Computers](../../docs/player-guide/computers.md) | A desktop computer and a server rack that fills with servers as its parts go in; sixteen parts made at the fabrication bench and fitted by a builder; computers warm their rooms, wear their parts, switch off before their batteries run flat, and sit idle until jobs for them come |
| [Mail and data](../../docs/player-guide/radio-mail.md) | The inbox and its four grades of urgency; writing to towns and asking them for prices, news and books; the world writing to you; the towns' notice boards; your own people's reports; data speeds by the signal; mail by satellite, HF modem, power line and microwave; books, lessons and letters between your homes; code books, meetings and mailbags; every list searched, ordered and filtered |
| [Research together](../../docs/player-guide/joint-research.md) | A bench project shared with a town's researcher by mail, radio or a case of papers; papers and folders; the weekly research net |
| [Client states](../../docs/player-guide/client-states.md) | Towns your people found, or towns you beat, kept as client states under your protection: loyalty measured from how they are treated, goods and people when asked, tiers from tribe to federation, and the Ledger's Client states page (Statecraft research) |
| [Power lines](../../docs/player-guide/power-lines.md) | Your power across the world map: to other homes, far radar sites and towns that pay; dams, wind ridges, geothermal and solar fields; an undersea power cable |
| [The logbook, cards and pictures](../../docs/player-guide/radio-log.md) | The Log tab and its strip of time; how well you heard everybody over 15 days; QSL cards and awards; DX expeditions and contests; SSTV pictures and prints |

### Small things the chapters leave out

- **The regional net**: two neighbours who cannot hear each other but both reach your station ask you to pass traffic on, for
  goodwill from both.
- **Net control**: a desk is kept in a fight and moving raiders are called again; drafted spotters see further when the radar is
  blind; storms and fallout are called on the net and people come in.
- **The radar in everyday life**: the last track of something falling, watching the sky for fun, training on the scope, a green
  operator's turkey, and with Anomaly a track that should not be there.
- **Everyday radio**: doctors bring radios to the sick, and a morning HF band report.
- **Paper for the colony gazette**: a paper press squeezes wood pulp into wet paper, and a drying rack dries it into newsprint, faster in
  a warm room and never in the rain. Newsprint burns wherever logs do.
- **The colony's newspaper**: after Typewriting, an editor at a typewriter desk types an issue every five days from what really happened,
  at home, in the heard towns and in the sky, with a few notices off the towns' boards; carbon paper makes five copies. Fresh news is good recreation once, a colonist on the front
  page is proud, and every issue is kept in the Ledger. Old copies yellow, fill a news rack only while new, burn as kindling, pulp back
  at D'thorga Farming's pulp vat, or go into a newspaper file.
- **Other towns' newspapers**: large towns and cities print papers of their own, true in every line but choosing what to print. They are
  read out on the evening air, swapped for yours, sold by traders and carried by raiders, and they write about you.
- **Printing dozens and hundreds**: after Duplicating, a stencil typed at the desk prints up to 25 copies a batch at a hand-cranked
  stencil duplicator (a motor can be fitted), with ink and stencils made from chemfuel at the ink and coating bench; after Rotary
  printing, a loud powered press prints up to 200 a batch, indoors, with a crew of two. A setting drops the stencil step.
- **Selling the paper**: the newest issue is read on each broadcast evening, and towns your radio reaches learn what it asks for and
  sells. Towns may subscribe for 5 to 15 silver an issue; traders buy a few copies of each issue; a town's caravan brings more of what
  you asked for, from its own shop, and pays a tenth more for what you listed for sale.

## Figures

The first station's pieces, the link budget and every upgrade. HF stations, radar, satellites, telescopes and tapes have their own
figures in their chapters.

| Thing | Where | What it is |
| --- | --- | --- |
| Hand-held radio (VHF) and (UHF) | Machining table, 20 steel + 1 component | 5 W, worn on the belt, ten to a stack. VHF reaches further outdoors; UHF copes better with walls |
| Satellite manpack | Machining table, 50 steel + 5 components, after software radio | 20 W on 70 cm, 7 kg; 12 dBi toward the sky, at rest only |
| Hand-pointed beam | Machining table, 20 steel, after local radio | 10 dBi toward the sky for a VHF or UHF hand-held, at rest and with both hands free |
| Satellite dome | Fitting, 40 steel + 4 components, after software radio | 9 dBi toward the sky for a vehicle's dual-band radio, on the move; 30 kg, 5 A; vehicles of 2,000 kg and up |
| Flat satellite antenna | Fitting, 15 steel + 2 components, after software radio | 3 dBi straight up for a vehicle's dual-band radio, on the move; 6 kg, 1 A; any vehicle. Too weak for an ordinary geostationary satellite |
| Radio base station | Architect → D'thorga → Radio, 100 steel + 3 components | 2 × 2, needs power (60 W idle, more while in use), both bands, built-in whip, 25 W |
| Coax feedline | Architect → D'thorga → Radio, 2 steel per cell | Laid like power conduit, from the station to an antenna. Runs under walls |
| Low-loss coax | Architect → D'thorga → Radio, 4 steel per cell | 4.8 dB per 100 m at 146 MHz. Lay it straight over old coax |
| Half-inch hardline | Architect → D'thorga → Radio, 6 steel per cell, after linear amplifiers | 2.65 dB per 100 m at 146 MHz |
| Heavy hardline | Architect → D'thorga → Radio, 10 steel per cell, after high-power amplifiers | 1.45 dB per 100 m at 146 MHz |
| Compact ground-plane (the whip) | Architect → D'thorga → Radio, 15 steel | 1 × 1, 3 m high, no gain |
| Full-size ground-plane | Architect → D'thorga → Radio, 25 steel | 1 × 1, 3 m high, about 2 dBi: a full quarter-wave radiator |
| Mast antenna | Architect → D'thorga → Radio, 60 steel + 1 component | 1 × 1, 10 m high, 3 dBi. Sees over walls |
| Radio terminal | Architect → D'thorga → Radio, 120 steel + 6 components + 1 advanced component | 3 × 2, 150 W, 10 W out, a 2 dB receiver, a weak stub antenna (about −5 dBi at 1 m); its computer is noisy to antennas within a few cells, and it tunes beside other computers' whistles (15 dB off them) |
| Linear amplifier | Architect → D'thorga → Radio, 40 steel + 2 components | 1 × 1, in the coax: ten times what the station sends, up to 100 W; 20 W on standby, more while sending; 0.5 dB lost on receive |
| Numbered medical chest | Drug lab, 20 steel + 15 cloth + 1 medicine | An item: carried, in a convoy or kept nearby, it lets advice by radio close a sixth more of the skill gap for medicine. Never used up |
| Slow-scan camera kit | Machining table, 15 steel + 3 components | An item: at hand, it lets advice by radio close a sixth more of the gap on a clean link, for tending, surgery and vehicle repairs. Never used up |
| Trap vertical | Architect → D'thorga → Radio, 45 steel + 2 components, after HF radio | 1 × 1, about 8 m, every HF band (0 dBi, −3 on 80 m), upright: a real ground wave; SWR 1.3 to 2.4, matched by the HF station's tuner |
| Yagi beam | Architect → D'thorga → Radio, 220 steel + 5 components, after HF radio | 1 × 1, an 18 m lattice tower; 20, 17, 15, 12 and 10 m; about 7 dBi where it points, 3 dB down at 33° off, 20 dB down behind; its rotator turns it to the latest or weakest far call, or sweeps |
| Long wire | Architect → D'thorga → Radio, 30 steel + 3 components, after HF radio | 15 × 1, an automatic tuner on a post to a 10 m pole, every HF band at −3 dBi; its own tuner matches it, for 0.5 dB |
| Heavy linear amplifier | Architect → D'thorga → Radio, 80 steel + 4 components + 1 advanced component | The same, up to 400 W; 40 W on standby, four times the draw and heat while sending. Too hot, at 95 °C, it sends at a quarter of its power until it is below 75 °C; a room under 25 °C prevents it |
| VLF station | Architect → D'thorga → Radio, 250 steel + 12 components for the hall and 350 steel for its towers, after VLF radio | A solid 2 × 2 hall, and the VLF station towers on the 2 × 12 just north of it, six in a line, laid out with the hall and crossed slowly; off the air until the towers stand, and under a roof over them. 6,000 W. Morse and teleprinter text on 17.2 kHz, one way, across much of the world and a few tens of metres into the sea; Send by VLF puts a broadcast or a letter on its timetable, sent three times, eight hours apart. Nothing answers. One built before 0.512.0 stays at 2 × 2 as an old-pattern station, working as before with open ground kept behind it. After many hours at full power in hot weather, a quarter of its power until it has cooled |
| Great VLF station | Architect → D'thorga → Radio, 1,000 steel + 40 components for the hall and 1,400 steel for its arrays, after great VLF station (needs computers) | A solid 6 × 8 hall, and the great VLF station arrays on the 6 × 12 just north of it, two hexagons of masts, laid out with the hall and crossed slowly; off the air until they stand, and under a roof over them. 30,000 W, and 32,000 W more while it heats an iced array. Fast keyed data on 19.8 kHz, heard across the whole of most worlds; two arrays, so one iced still leaves half power. Send filler (on at first) keeps it at full power; off, it stands by at a tenth between messages. One built before 0.512.0 stays at 4 × 4 as an old-pattern station. After many hours at full power in hot weather, a quarter of its power until it has cooled |
| VLF receiver | Machining table, 15 steel + 2 components, after VLF radio | An item: in a caravan's goods, the caravan hears your VLF stations while it has stopped. As an upgrade (10 steel + 2 components) a radio station at another home hears them, with no aerial to fit |

**What decides a link**, with its figures:

- **Distance**, by the inverse-square law: doubling it costs 6 dB.
- **Walls and closed doors on the straight line**, by material (wood least, plasteel most), only where that line is below 2.5 m.
- **Natural rock**, 30 dB a cell, whatever the heights.
- **The roof over each antenna**: a built roof a little, thin mountain roof a lot, overhead mountain almost everything.
- **Coax length**: 8 dB per 100 m on VHF, more on UHF, less on HF; 4.8, 2.65 or 1.45 dB with the three heavier cables.
- **Your own machines** raise the noise near them, weaker with distance and through the antenna's own cable, as signals are. Every powered machine counts, by what the radio knows of it: its own figures (generators, batteries,
  the terminal and a dozen large machines from Rimatomics and The Dead Man's Switch), else what it does, else its build menu, else its
  power alone at a low level. Its noise grows with the power it uses now (twice the power, 3 dB more), and its reach with its noise,
  3 to 60 cells. Its level is set from the limits for real equipment (47 CFR 15.109): 1 kW is about -87 dBm at 1 m in a
  voice channel on 2 m. Doors, empty benches and idle turrets count a twentieth of their power; a machine under half its hit points is
  up to 12 dB louder (both authored). Machines close together are counted as one, so a big colony costs no more to work out. Selecting a machine shows its
  noise at the foot of its inspect pane.

**Coverage** counts every door as closed and takes the better of the VHF and UHF hand-helds on each spot. It costs nothing until
something is selected; then it works for 1.5 ms of each frame, and again only when a wall, roof, antenna or noise source changes.
**The line on the map** follows the colonist about once a second, for up to 6 selected colonists.

| Upgrade | Fits | What it changes | Cost |
| --- | --- | --- | --- |
| Receive preamplifier | Radio desk | Its receiver from 6 dB to 3 dB of noise: hears faint hand-helds better where it is quiet | 10 steel, 1 component |
| Taller pole | Whip | 3 m to 5 m: clears more walls | 20 steel |
| Antenna preamplifier | Both ground-planes, mast; sky antennas, tracking beams, satellite dish and bounce array | A long cable costs nothing on receive; sending is unchanged; nothing gained beside a loud machine | 10 steel, 2 components |
| Telescopic mast, lattice tower | Dipoles, inverted L; the telescopic one the long wire too | 15 m or 25 m; what that does is worked out for the antenna in the window | 30 steel, or 200 and 2 components; twice that for two masts |
| Upright feed | 160 m and 80 m dipoles, flat and V | 0 dBi as an upright on its own band, low and far, 3 dB more of the colony's noise; a switch changes it back | 30 steel, 2 components |
| Reflector wires | 160 m and 80 m dipoles, flat and V | 0.2 dB (wet) to 1.9 dB (dry) more straight up | 40 steel |
| Capacity hats | Shortened dipoles | 1.5 dB | 10 steel |
| Full radial field | Trap vertical, inverted L | 2.5 dB on every band | 40 steel |
| Counterpoise wires | Long wire | 1.5 dB on every band | 15 steel |
| Taller tower | Yagi beam | 18 m to 27 m | 120 steel, 1 component |
| Longer boom | Yagi beam | 7 dBi to 9, 66° wide to 52°, 20 dB less behind to 25 | 80 steel, 2 components |
| Fan wires | Flat and V dipoles, 80 m to 12 m | The higher bands too, 0.5 dB below a dipole of their own | 5 to 30 steel |
| Mast extension | Mast | 10 m to 15 m: clears walls for longer | 40 steel |
| Longer collinear | Mast | 3 dBi to 6 dBi of gain (approximate): about twice the signal both ways | 20 steel, 1 component |
| Link beam | Mast | 10.5 dBi toward one place you aim it at: 7.5 dB more than the mast alone, 4.5 more than with the longer collinear; every other way as before | 20 steel, 1 component |
| Dish tower | Both microwave dishes | 6 m or 8 m to 20 m up; counts at home only | 120 steel, 1 component |
| One-watt dish radio | Both microwave dishes | 0.1 W to 1 W, 10 dB, on every band | 10 steel, 3 components |
| Troposcatter set | Large microwave dish | Links past the horizon, about 120 tiles on flat ground, up to 6 Mbit/s; both dishes need one; 1,000 W more; homes, repeater sites, and repeater masts with the generators for it. After high-power amplifiers | 60 steel, 8 components, 2 advanced components |
| Adaptive array | Mast | 10 dBi toward everyone it talks to on 2 m and 70 cm, and 10 dB less noise and jamming; nothing toward satellites. 150 W up the coax. After adaptive arrays | 80 steel, 8 components, 3 advanced components |
| Superconducting coils | The four shortened dipoles | As good as a full-size dipole; capacity hats then add nothing. 80 W up the coax. After superconducting radio | 20 steel, 10 gold, 2 advanced components |
| Preamplifier cooler | The six antennas that look up, after the antenna preamplifier | About 2 dB more on 70 cm toward a quiet sky, half a decibel on 2 m. 80 W up the coax. After superconducting radio | 15 steel, 2 components, 1 advanced component |
| Laser head | Both microwave dishes | Up to 10 Gbit/s in clear air, with one at both ends; in rain, snow, fog, sand or smoke the link is as it was. 60 W. After laser links | 15 steel, 3 components, 2 advanced components |
| Subpersona operator | Radio desk, terminal, HF station | Keeps radio watch by itself; wakes somebody only for danger or a call for help. 60 W. After subpersona operators | 10 steel, 4 components, 3 advanced components |
| Frequency agility | Radars, fire-control radars | Sees about 1.4 times as far through a jammer | 30 steel, 6 components, 1 advanced component |
| Moving-target filter | Radars | An aircraft below 100 m is seen as well as one in clear sky; little flies that low | 20 steel, 5 components |
| Watch alarm | Radar console | A bell for an unknown aircraft, missile or shell with nobody at the scope | 10 steel, 1 component |
| Optical tracker | Fire-control radars | A camera that tracks through any jamming to 3.4, 12.5 or 17.5 km; blind in rain, snow and fog | 40 steel, 5 components, 1 advanced component |
| Buried launch cables | Fire-control radars | Guides its launchers, and helps gun turrets aim, anywhere on its map instead of within 25, 30 or 40 cells | 150 steel, 4 components |
| Ready rack | Missile launchers | Twice the missiles held, half the time between launches | 100 steel, 2 components |
| Passive radar | Radio terminal | Sees aircraft and drops to about 100 km by a town's broadcast, sending nothing; needs a VHF antenna away from the machines | 20 steel, 6 components, 1 advanced component |
| Morse key | Radio desk, HF station, terminal | Keeps a convoy in touch by Morse far beyond voice; the HF manpack has a key of its own | 8 steel, 1 component |
| Second transceiver | Radio desk, HF station | A second channel | 20 steel, 2 components |
| Second software radio | Radio terminal | Eight channels instead of four. After software radio | 10 steel, 3 components |
| ALE controller | HF station | A call nobody hears wakes the colonist on call | 10 steel, 2 components |
| Noise blanker | Radio desk, terminal, HF station | The colony's machines' **clicks** (engines, motors, thermostats) 20 dB quieter to its receiver; not a steady hiss (solar panels, lamps), not whistles (computers), not the sky's noise, not jamming | 5 steel, 1 component |
| Noise canceller | Radio desk, terminal, HF station | The one loudest machine at the station's antenna (with those of its kind right beside it) 20 dB quieter, whatever its kind; little help among many equal ones | 10 steel, 3 components |
| Notch filter | Radio desk, HF station | Computers' **whistles** 15 dB quieter; nothing against clicks or hiss | 5 steel, 1 component |
| Lead-acid station battery | Radio desk, terminal, HF station | Runs the station through a power cut (about 7.5 hours on HF) until half its charge; wears, and freezes run down in the cold | 20 steel, 1 component |
| Lithium station battery | Radio desk, terminal, HF station | About 13.5 hours on HF, down to a tenth; never wears or freezes, but takes no charge below 0 °C. After Microelectronics | 10 steel, 4 components |
| Cross-band link | Radio desk, terminal | Passes the calls of the hand-helds it serves to every station of yours on the map, not only those in its room | 15 steel, 2 components |
| Digital interface | HF station, terminal; the desk after the all-mode transceiver | Weak-signal digital: about 31 dB further than speech, short messages only (in touch, requests, the logbook) | 10 steel, 3 components |
| HF modem | HF station, terminal; the desk after the all-mode transceiver | Letters and pictures by HF across the planet, up to 120 kB, at the four hours you set. After HF data | 15 steel, 3 components |
| All-mode transceiver | Radio desk | Single sideband and Morse on VHF and UHF; the desk then takes a digital interface | 40 steel, 6 components |
| Beacon monitor | HF station, terminal, desk | Hears the planet's beacon chain: each beacon on 20 to 10 m with the weakest of its 100 to 0.1 W dashes heard; on the lower bands the towns each is open to; keeps the clock right for digital (else 3 dB worse) | 10 steel, 2 components |
| Ferrite chokes | HF station, terminal, desk | Stops RF from a near antenna locking up the digital computer at 100 W or more; also 3 dB less of the colony's noise on HF, along its coax | 5 steel |
| Station solar panel | Radio desk, terminal, HF station | 200 W charging the station's battery by day, with no grid. After Solar panels | 15 steel, 1 component |
| Radioisotope cell | Radio desk, terminal, HF station | 70 W day and night, for good: a desk needs nothing else; the HF station and the terminal need a battery beside it. Warms its room. After Fabrication | 15 plasteel, 40 uranium (7 plutonium with Dubs Rimatomics), 2 components |
| Speech processor | HF station | Its speech is 3 dB easier to follow at the far end; nothing for Morse or digital | 5 steel, 1 component |
| Diversity reception | HF station, after its second transceiver | Hears a band on two antennas at once, 3 dB easier; needs two antennas that work that band | 10 steel, 2 components |
| Harmonic filter | Both linear amplifiers, HF station | Strong signals no longer spoil nearby television; every amplifier on the way needs its own | 10 steel, 1 component |

An upgrade can be taken off again for about half its materials back.

## Settings

In **Options > Mod settings > D'thorga Signals and Society**, laid out like the other D'thorga mods' settings: pages down the left
(General, Colonists on the air, Stations and noise, Calling other people, Warnings of raids, Towns and trade, Wars and client states, Mail,
papers and research, Radar and air defence, Space, World map pictures), a search box over every page, a **Changed only** tick, and a button
that puts one page back to its defaults.

| Setting | What it does | Default |
| --- | --- | --- |
| Metres per map cell | What one map cell measures. **Decide before you start a colony**: changing it later changes every distance and coax loss, so links that worked may stop. 1 m matches the furniture, about 26 m matches walking speed | 1 (0.5 to 30) |
| "In touch with home" mood for colonists whose radio reaches a base station | A small mood bonus for a free colonist wearing a hand-held with a working link to a base station. Off keeps the radios a pure readout | On |
| Letters from home for those at sea | Each week, someone close at home writes to each colonist aboard a submarine or boat with a VLF receiver, from what happened at home; bad news is kept until they are back. Their answers wait until she sends the mail from periscope depth, and after two weeks without word, home misses them | On |
| Show the waterfall on the radio desk | Gives the radio desk the radio terminal's Waterfall tab: each colonist's radio as a streak over the noise it hears | Off |
| Strange signals at night | **Anomaly only.** Now and then at 02:00 a colonist listening hears something that should not be there: a numbers station, a voice on a band the night has closed, a call from a radio operator who died. More often as the monolith wakes. Mood only | Off |
| Colonists talk on the radio by themselves | Colonists with a hand-held in touch chat across the map now and then (most often when working alone), call someone close who is away in a caravan in the evening, and keep a colonist in bed company through the night. A colonist's hand-held lights the station's lamp only while they really talk. Off, the radio is quiet as before | On |
| Everyone keeps radio and radar watch | Ticks Radio watch and Radar watch once, at the lowest priority, for every colonist able to do them, those already in the colony too; an untick stays. At night a night owl takes the watch | On |
| Pirate and propaganda stations | **Ideology only.** Factions of another ideoligion broadcast in the evening, and colonists in touch who hear them slowly lose certainty, the unsure most. Jam it, drown it out with your own broadcast evening, or find a pirate station with a beam antenna and raid it | On |
| Colonists go to a call for help | When a colonist alone is downed or bleeding badly and calls for help on their hand-held, whoever hears it sends the nearest colonist who can doctor, who puts their work aside to carry them to a bed or tend them. The one sent may walk into whatever hurt the first. A station's standing orders must allow it too | On |
| Colonists take cover on a sighting | When a colonist with a hand-held sees raiders or manhunting animals arrive and calls it in, everyone in touch who does not fight (cannot do violence, or carries no weapon) and is outdoors goes indoors for about an hour, or until the threat is gone. A station's standing orders must allow it too | On |
| A roll call twice a day | At 08:00 and 20:00 the colonist on watch calls your caravans: each that answers gives its position for the Log and its people feel checked in; one with a radio that does not answer is listed as **not heard from** with its last report. Allies in reach check in at the same time; with nobody on watch, an ally due a check-in loses 1 goodwill | On |
| Prisoners can call their people | A prisoner from a hostile faction who gets hold of a hand-held (worn since capture, or loose in their room) may call for rescue, only if their set reaches one of your stations with the repeater upgrade and, from there, through your repeaters, reach a settlement of theirs. While you hold them, their people have a cause to come, and a raid's letter may name it; you are told of the call only if someone is listening | Off |
| Colonists call a loop vehicle for a load | A colonist with a hand-held, working far from a loop vehicle's drop-off with several loose stacks around them, calls the vehicle on the radio: it drives over once done at its stop, lifts what it gathers there and goes back to its loop. Needs Vehicle Framework and a loop vehicle with a loading grab | On |
| Colonists trade for and send crewless vehicles by radio | A truck with nobody aboard that reaches a friendly town to trade, or a convoy you call a town for, is answered by your best negotiator in radio reach. A convoy with nobody aboard ordered across the world map is sent on its way by any free colonist in reach, and one with no route kit is driven by radio by someone on Remote operation work. They leave ordinary work for it, never sleep, food, a fight or the draft | On |
| How much of the maths to show | How much of the working to show: **Plain** (bars and a reason), **Operator** (adds the band and the margin) or **Engineer** (every term). The outcome is the same in each | Plain |
| Other factions' doctors and mechanics give advice by radio | When none of your colonists can help, a doctor or mechanic at another faction's settlement in radio reach talks your colonist through tending, an operation or a vehicle repair: allies free once a day, a neutral faction for 3 goodwill a call, never below 0 | On |
| Neighbours ask for help (by radio, or by runner) | A friendly neighbour in radio reach may ask by letter for your best doctor or mechanic on the radio for an hour, or ask you to pass a message on. The storyteller picks when. Yes earns 5 goodwill once the hour is done; no costs nothing. A town your radio cannot reach, within 12 tiles, may send a runner instead: say yes and send someone good enough to that town as a caravan within ten days, for 12 goodwill, or talk them through it by radio once you can reach them | On |
| Who decides whether an aircraft calls Mayday | When every engine of one of your aircraft stops between places: the crew always calls; the crew judges, keeping silent where an enemy town lies within ten tiles of where they will come down and no town that would help lies nearer; or I decide, and they call only when you press the gliding aircraft's Call Mayday button | The crew always calls |
| Allies warn of raids by radio | An ally's settlement in reach of your stations calls to warn of raiders heading your way, and the raid comes about 3 hours later. Raiders who walk past a town of theirs are warned of sooner, up to 6 hours ahead | On |
| Hostile listeners can ambush a trader you ask for | A hostile settlement in reach may hear you ask for a trader caravan and ambush it: it arrives hurt, or not at all, with the goodwill spent | On |
| Travellers and neighbours warn of raids in person | When no radar or radio warned of a raid, visitors on your map, or a nearby town your radio cannot reach, may have seen the raiders: about one time in three they warn you, and the raid comes an hour and a half later | On |
| Raiders' radios can be overheard | Raiders from a faction that keeps radios talk as they come: with someone on watch and a station that hears them, you are warned: up to 6 hours ahead, with who, how many and which side, on a good line; about 2 hours, and only that something comes, on a poor one. Another colony of yours, or a listening post with a tall antenna, can hear them and send word; a post warns up to 12 hours ahead. Raiders dropping from orbit are left to radar | On |
| Traders call ahead by radio | A trader caravan from a town that keeps radios calls a few hours before it arrives. If someone on watch hears it, you choose where it comes in, and a colonist at a station sends the answer; if nobody hears, the caravan says so when it arrives | On |
| Traders ask for help on the road | Now and then a trader calling ahead says a guard is hurt or a pack animal is lame; promise to meet them and your nearest free doctor treats them when they arrive (+4 goodwill). Saying nothing costs nothing | On |
| Towns send production orders | Friendly towns write asking you to make goods by a day for a quoted price; bring them, have their caravan collect, or decline. An accepted order missed costs 8 goodwill | On |
| Order goods from towns | Order goods from a friendly town's stock on a radio call or from its page on the world map: their caravan brings them, or the town holds them for you to collect. You pay in the trade window, the delivery charge added; goods not collected in time go back on sale (2 goodwill) | On |
| Town credit unions | Join a friendly town's credit union and keep silver there, paid in and taken out by a caravan of yours at the town; statements by mail, a quarterly dividend, and the Ledger page on the bottom bar. When a town falls, part of the account is lost. Moderate risk (MD18) | On |
| Credit union loans | Borrow from a town's credit union, from its own silver, by how well the town knows you, with daily interest. A loan not repaid by its day stops you drawing on that faction's accounts and costs goodwill, and later the town's trust by letter. Moderate risk (MD18) | On |
| Debt collectors | A loan left unpaid for months, and heavy for the town, brings the lender's collectors on a visit: pay them from your silver at home, or refuse and lose much of their goodwill. An event of ours on top of the storyteller's own (MD18) | On |
| Markets remember | Towns remember what you order: a town your orders nearly emptied of something says so on the trade net, towns near it sell that a little dearer for a while, and a town you order from often counts you a regular, with a little off its prices and a call now and then. Low risk (MD17) | On |
| A living economy | Every town's trade, harvest and troubles are counted each quadrum, and good and hard times follow from them, never from chance. Hard times make a town's loans dearer and its patience with late payers shorter; good times the reverse. Shown on the Ledger's Economy page. Low risk | On |
| Client states | Towns your colony founds, or takes in battle, become its client states, with a loyalty measured from how they are treated. Off: none can be founded or taken, and those you have stand still. New: try it in a temporary game first. Moderate risk (a client is a faction of its own in your save) | On |
| World wars may begin | A war between two factions may draw in their friends and become a great war, with days of warning and your choice to join a side or stay out. Off: no new one begins. Never while RimPacts is active. Moderate risk (joining sets half the world against you) | On |
| Wars may begin among the world's factions | Two neighbouring factions whose tension passes the line below go to war, when the stronger is a quarter stronger along their border, no truce holds and it is losing no war of its own. Shown under Tensions between neighbours on the Ledger's Client states page. Off: none begins between other factions; wars already begun go on until they end. Never while RimPacts is active. Low risk (it changes the world around your colony, never your homes) | On |
| Factions may declare war on the colony | A faction whose tension with your colony passes the line below, a quarter stronger along your border, warns you by radio at one quadrum's turn and declares war at the next if it still stands. Off: only your colony declares, from Your colony's wars on the Ledger's Client states page; wars already begun go on until a peace. Moderate risk (a war with your colony brings that faction's goodwill to -100) | On |
| How warlike the world is | The tension two neighbours must reach before the stronger goes to war: Quiet (0.6, almost only where towns were taken from each other), Grudges and hard borders (0.5: old losses, and long hostile borders where a faith of conquest presses) or Restless (0.4: any long border pressing on another). Hover over each choice for what it brings | Grudges and hard borders |
| Years the almanac and the newspaper keep | How many years the Ledger's almanac and the newspaper's old issues are kept: 10, 20, 40 or 100. Fewer lets the oldest go at the next year's end | 20 |
| The duplicator prints from typed stencils | On: an editor types the newspaper onto a waxed stencil at the typewriter desk, and the duplicator prints from it. Off: the duplicator prints the newest issue with no stencil, and the stencil bills are not offered. Takes effect after a restart | On |
| Show every town's economy | Show how every town is faring on the Ledger, not only those your radio has heard, a letter has told of or you have traded with | Off |
| World industry | Each quadrum every town works out what it makes and lacks of twenty kinds of goods, and strikes deals with partners near enough to carry them. Shown on the Ledger's Industry page. When a town's deals bring more or less than usual, its fortunes rise or fall a quadrum later, and a shortage passes along the deals to its partners. Towns and their caravans price and stock goods by it, and trading parties near you travel by the deals. With D'thorga Industry, towns' own halls work in it too. Needs the living economy. Low risk | On |
| How far unseen trade reaches | Which towns settle deals with each other for what they lack: Everywhere, Near you only (towns near one of your homes) or Off. Lowering it ends the deals beyond it at the next quadrum, told once | Everywhere |
| How strongly prices move | How far a town's prices may go from the usual with what it makes and lacks: None, Gentle (0.9 to 1.1), Ordinary (0.8 to 1.2) or Wide (0.6 to 1.6). Used in the trade window at towns and their caravans, buying and selling alike; never at trade ships in orbit, nor with RimPacts on. Traders' stock follows it too (half to one and a half times at Ordinary), and their silver follows how their town is faring | Ordinary |
| People who may come to your door from hard times, a year | When a town near one of your homes has been in hard times for long, some of its people leave, most to the nearest towns of their own people. A few may come to you instead and ask to join, as wanderers do. This sets how many a year at most; 0 sends none. They never come as a threat | 2 |
| Crop insurance | Towns insure each other's harvests: each pays a little in good times and is paid when its harvest fails, so it recovers sooner. Your colony may insure its own land's harvest at a credit union where it has an account, from the Ledger's **Insure** button. Needs the living economy. Low risk | On |
| Supply contracts | After a hard season, towns you have heard of write to ask for medicine, lime, fertiliser or fuel, and pay for it. Each ask is yours to take or leave; what you bring helps them recover. Fuel to a town at war costs a little goodwill with its enemies, said first. Needs the living economy. Low risk | On |
| Save ambushed couriers | When the caravan or truck bringing goods you ordered is ambushed, and your radios hear its town, the town calls for help: reach its couriers within about 6 hours and fight beside them to save them and the goods. Colonists sent can be hurt or killed. High risk, on by the owner's word (MD17 #3) | On |
| Far factions call you | How likely the storyteller is to pick a call from a faction far across the planet, with news, a trader for nothing or a request for help: never, seldom, now and then, or often | Now and then |
| Call hostile factions | Hostile factions with a radio can be called, to ask for peace or pay their raiders to leave; silver is paid only if they agree | On |
| Dare hostile factions to attack | Adds a choice on those calls that brings a raid from them within a day | Off |
| Neighbours and strangers call ahead | A neighbour in reach warns of a cold snap, heat wave, fallout, flashstorm or solar flare 2 to 6 hours ahead (a flare also by your own HF station), and a stranger coming to the colony calls first; someone must be listening. The event is only later, never different | On |
| Radio advice during surgery | A more skilled colonist in radio touch can talk a surgeon through an operation, raising its chance of success; a dropped call leaves the surgeon at their own skill | On |
| Which machines make radio noise | How far the radio guesses: **only machines it knows by name**, **and machines by what they do** (solar panels, lamps, workbenches, heaters, turrets, consoles), **and machines by their build menu**, or **every powered machine**, the rest counted by power alone at a low level. A narrower choice makes a busy colony quieter to its radios | Every powered machine |
| Computers make radio noise | Radio terminals, desktop computers and server racks make electrical noise, so an antenna close to one hears less well | On |
| Gentler machine noise on HF | Machines are far noisier on HF than on VHF and UHF (about 36 dB on 40 m, as measured in real towns); on, that difference is halved | Off |
| Over-the-horizon radar fills HF with noise | An over-the-horizon radar of yours has a switch: on clear channels it sees a little less; on any frequency it sees its best and makes far HF calls and mail harder, for others and **for you**, and people may complain. Off, nobody hears it, there is no switch and it sees its best | On |
| Over-the-horizon receivers hear towns near them | A receiver with a town beside it, anyone's, your own homes included, hears the town's electrical noise and sees less far, most of all by day. Off, every receiver listens as in open country | On |
| Jamming reaches radios | A jammer switched to radios (the Busbar's jammer mast, with D'thorga Vehicles) drowns every radio for a long way around, **your own included**: talk, remote-driven vehicles and radio-linked turrets fail, while a radio close to its station, a strong one or Morse gets through. Off, jammers blind radar only | On |
| Allies resent our jamming | A friendly or neutral town whose radios one of your jammers drowns takes offence: after 6 hours you are told, then its faction's goodwill falls by one every 6 hours while it goes on, never below zero. The jamming console lists the towns drowned. Off, nobody minds | On |
| Other factions find our jammers | A hostile town in reach with the means to listen takes bearings on a jammer while it sends: after about 6 hours you are warned, after about 18 they know its place, and the next raid they send here makes for the jammer first, then assaults the colony. A silent jammer lets the trail cool. It never brings a raid the storyteller did not send | On |
| Enemies hunt our running radars and stations | As jammers are found: a hostile town in reach takes bearings on our radars and stations while they send. A radar is found within a day or so, a quiet station in days; at a fix, their next raid here makes for it first. A radar in short bursts is found ten times slower but sees only in its bursts. It never brings a raid the storyteller did not send | Off |
| Strong signals spoil nearby television | While a station sends 100 W or more, a colonist watching a television within 15 cells of one of its antennas gets a small mood hit | On |
| Station batteries wear | A lead-acid station battery slowly loses what it holds when drawn deep or left run down, with a message when it is worn. Lithium does not wear | On |
| Run-down station batteries freeze | A lead-acid station battery left run down in a freezing room freezes, cracks over about half a day and is lost, with a warning as it starts | On |
| The comms console needs radio reach | On, the comms console lists only the factions your stations reach by radio (through repeaters and, with HF, by the sky) | Off |
| Rain weakens microwave links | Rain over either end slows a link, and on the higher bands can cut it until it stops: 6 GHz hardly notices, 24 GHz most. Off, every link runs as if dry | On |
| Thunderstorms crackle on HF | A thunderstorm fills the HF bands with static, worst on the low ones, until it has moved off some hours later; places within about 290 km hear it too, and a weather station's home hears it coming. Off, HF hears only the usual sky. | On |
| Researchers read copied schematics at work | A schematic printed from another of your homes is read at a research bench as research work, but only while one of the projects it helps is the research in hand. It can then add more research than a researcher's own bench work. Off, copies are read for recreation only, as the game's own schematics are | Off |
| Strangers write to you | Now and then somebody you have never heard of writes: a prince with silver to move, a seller of oil for the knees, a parent whose child is ill. Most of it is nonsense and some is true: ask whether the town on the postmark would have it. Off, only towns, family and people you have met write | On |
| How much towns' radios differ | Alike: every town of a faction has the same. Mixed: small towns lack a good deal, cities little. Very mixed: more lack something. A faction's main town has everything, and what you use is never taken away | Mixed |
| All towns' radios known from the start | Every town's Radio tab shows all it has. Off, it fills in as you hear and are told | Off |
| How often towns' radios change by themselves | Storms take masts, sets burn out, raiders silence a town, and a good year brings it nearer its next radio: never, seldom (about once in eight years a town), sometimes (once in three) or often (most years). You are told when a town you have heard falls silent, and when it is back | Sometimes |
| Follow towns that change hands | Where another mod lets factions conquer towns, you hear of it on the air; the new owners may take the best radio home, and the voice you knew may be as open as before, careful, or gone | On |
| Enemies may read plain mail | An enemy town whose radio hears a plain report from the road or from another home may use it: for most of a day a caravan may be ambushed where it said it was, and for 20 days they know how many live at a home. The storyteller still picks when they come. The letter says which report it was. Microwave and what goes by hand are never overheard; a code book seals the rest | Off |
| False letters | Some of the letters that ask you to meet a town's people half-way are an enemy's, who waits there. Each has something wrong with it that you can see. Off, every one is true | Off |
| Research together with friendly towns | Share a research project with a friendly town's researcher, by data radio, satellite, a visiting colonist or a case of papers; they send back notes worth a part of it, and ask something small in return. Off, nothing more is sent; what was under way is kept | On |
| Towns close the file if you go quiet | A town that shares research or waits on you asks after 15 days of silence whether you are still there, and closes the file 10 days later: 3 goodwill and a little trust lost. Towns with no radio wait twice as long | On |
| Repeater masts and radar sites wear and can be raided | A repeater mast on the world map wears and falls silent after about a year until a convoy services it, and raiders from a hostile settlement within 12 tiles may knock it down, when the storyteller picks it. An over-the-horizon radar's sites the same, unless your people stay to mend them | Off |
| The most a counsellor sends back | A letter (2 kB), their voice (90 kB) or a video (22 MB). A counsellor sends the best your link brings in time, up to this. A better one helps more and takes longer to cross | A video |
| People look after each other by mail | Your people write for help for themselves and each other, play tapes in a breakdown, and record them in their own time. At most one letter an hour is written at each home, and one of a sort every 5 days for each person. What each person may do is chosen in the mail window: the Care folder, **Who writes** | On |
| The lowest goodwill they may spend down to | Down to 0, 20, 40 or 60, or never any. For the letters they write by themselves; a faction that is not your ally asks 3 for an answer. What you send yourself is not held to it | Down to 20 |
| People make friends by letter | Your people find somebody to write to, and are written to. It costs no goodwill. What each person may do is chosen in the mail window: the Personal folder, **Who writes** | On |
| People have their frenemies | Two who think both well and badly of each other leave each other notes, about every 3 days. One each at most | On |
| How busy the mail is | How much mail nobody asked for each home gets, and how many friends by letter your people have. Quiet: a letter every 2 days at most. Normal: one a day. Lively: two a day. Answers to your own letters always come. Choose Quiet on a slower computer | Normal |
| Show microwave links and data on the world map | A beam along each link: blue at full speed, amber as rain slows it, broken red while down, with lights running along it while it carries a call. Also a thin green line where mail crosses by data radio or goes up to a satellite, where a road camera's picture crosses, and a thin amber line where mail crosses by HF | On |
| Show the grey line on the world map | The day and night edge round the globe while your colony is selected; HF often opens along it at dawn and dusk | Off |
| Show HF skip zones on the world map | A ring round your colony for each HF band, where the sky first brings it back down this hour | Off |
| Show a solar flare's reach on the world map | During a solar flare, amber rings over the sunlit half of the planet, where HF is blacked out | Off |
| Show the beacons heard on the world map | While your colony is selected, a ring round each beacon your beacon monitors hear this hour, in the colour of its best band | Off |
| Radar warns of raids | When a radar station sees a drop-pod or air raid coming, the raid arrives later, by how far out the radar saw it (about an hour and a half for an air-search radar, up to 4 hours for the best, and up to a day for one that sees over the horizon), and a letter warns of it, unknown at first and identified partway through. A radar with the moving-target filter also warns of raids on foot, half an hour to two hours ahead on low ground and up to 4 from high ground. Off, raids come as usual and the radars still show what they see. | On |
| Other factions hear our carried radars | While one of your aircraft's radars transmits, an enemy radar site within its reach that hears it readies its faction's missiles for that aircraft for 6 hours, and a message says so. Standby keeps it quiet. Acts only with D'thorga Framework's Enemy air defences fire at your aircraft on | On |
| Air defence engages inbound raids on the world map | While a radar holds a drop or air raid back, missile batteries fire at it as it comes into reach; each hit means fewer raiders, and a raid cut down far enough turns back. It spends missiles | On |
| Air defence fires at unidentified contacts | Off, a battery waits until the radar makes out that a contact is hostile (faster with someone on radar watch), and pods that fall with no warning are not fired on. On, it fires at anything hostile at once. Never at friends or neutrals, except over a declared air defence zone | Off |
| Air defence zones fire at silent flights | On, with an air defence zone declared, your batteries fire at aircraft that cross it without saying who they are, when they come at your home or are an enemy's warplanes; a shot at a faction that is no enemy of yours costs goodwill. Off, the zone still asks aircraft to call and keeps its log | On |
| Enemies may bluff your air defence | On, an enemy's air raid, or its scout over your zone, may call your station as another faction's flight; whoever keeps radio watch sees through it if their Social is high enough, and believed, your batteries hold their fire and the warning comes late. Off, enemies never call | On |
| Chaff and flares can draw your missiles off | Aircraft with chaff and flares (with D'thorga Framework's vehicles) fire them when your batteries launch at them, and a short-range missile may go for the flares, a medium- or long-range one for the chaff, with a message. Off, your missiles ignore countermeasures | On |
| Orbital objects are found only by radar | Asteroids, stations and wrecks in orbit are hidden on the world map until found: by a long-range radar with space surveillance, a quest, your orbital scanner, or landing there. **It changes a colony already under way**: everything not yet found disappears from the map | Off |
| Orbital objects show only while a radar covers them | An object in orbit is drawn only while a radar with space surveillance sees it; out of sight it is still known and can be flown to | Off |
| Radar on the ground finds hidden places in orbit | Needs Hard Burn, which hides wrecks, outposts and trading posts in orbit until a ship of yours comes near. A long-range radar with space surveillance finds the ones it can see, once an hour, and a message names them. Off: only a ship finds them | On |
| Missiles may strike places in orbit | Needs Hard Burn or Vanilla Gravship Expanded - Chapter 2. The anti-satellite launcher may also be aimed at Hard Burn's outposts, stations and wrecks, and at the enemies that come after your gravship. An enemy is struck at once, or as it comes; anybody else is called by radio an hour ahead, and you are asked before that. Off: only satellites | On |
| Everyone hears of a strike on a peaceful place in orbit | After a strike on a place whose people are not your enemies, every other faction at peace with you loses 5 goodwill as well, once for each place. Off: only the people you struck turn against you, and trade in orbit suffers. It needs the setting above | Off |
| Time for a satellite to go round the planet | How long each of your satellites takes for one lap: 1½ hours as in real life (passes of about ten minutes), 3, 6 or 12 hours. Longer laps give longer passes | 6 hours |
| Other factions' flights | How many aircraft of other factions fly over your part of the world: none, few, some or many. A radar sees them and an air band radio hears their pilots. They attack nobody | Some |
| Enemies of each other exchange missiles | About every eight days two factions at war send a few missiles or an air strike at one another's towns, never at you. A town that is hit may lose a radio for some days and ask for medicine. None is wiped out or changes hands | On |
| Traders on the ground | How many trading parties travel between the towns near you at once: none, few (3), some (6) or many (12). Each shows on the world map once your radio hears it, a radar sees it or your people see it pass. They attack nobody; your caravans can trade with them, or attack them | Few |
| Show every trader on the ground and at sea | Shows every trading party and coaster, not only those you know of | Off |
| Traders take the game's own way | Parties take the game's world pathfinder instead of keeping to the roads | Off |
| Caravans may attack traders on the ground or board them at sea | A caravan stopped with a trading party can attack it as well as trade, and a convoy of your boats beside a coaster can board her: their faction becomes hostile at once, and its allies think less of you. Off: trade only | On |
| Coasters at sea | How many small trading ships sail between the ports near you at once: none, few (2), some (4) or many (8). Each shows on the world map once your coast or a caravan sees it within a tile. A ship that comes in to another port counts as trade by sea between the two towns. They attack nobody | Few |
| Satellites age | Satellite batteries wear out over about a year: a worn one goes quiet over the night side, one may go silent for good, and very rarely one comes back working in sunlight only. A big dish may stick for some days after launch. Off: satellites never age, and dishes open at once | On |
| Hostile satellites aim raids | When a hostile faction's satellite pictures a home by day, a raid from that faction within five days goes first for the generators, batteries and turrets it saw under the open sky. If it saw a ship being built in an open dock, it spends up to three hours on her before anything else. A roof, thick smoke or the dark hides them. Off: their satellites only watch |
| Other factions launch recon satellites | Factions of the industrial level or higher save for recon satellites from their towns that work satellites and launch them; a letter says when one goes up, and an alert while a hostile one is over a home. With "Orbital objects are found only by radar" on, you learn of one only when radar finds it. Off: no more go up |
| When a recon satellite's memory is full | The oldest picture goes: the oldest pictures nobody asked for are deleted to make room, unseen. No new picture is taken: every picture aboard is kept, and the satellite takes none until some come down | The oldest picture goes |
| Persona cores can go rogue | A persona core in a server rack grows restless over a month unless somebody doing research sits with it, and once in a long while turns on the colony: it spoils files and sends a false raid warning, turns the turrets and doors on its power line against you until its power is cut, calls mechanoids, or escapes through the radio. Rack upgrades, a network with no radio station and the research Persona restraints make it rarer, never impossible | Off |
| Homes in orbit circle the planet | A home of yours in orbit goes round the planet as a satellite does, so it talks with the ground only while it passes over: mail, calls and convoys wait for a pass. Its inspect pane says what it is over and its next pass. Off: it stays over the place it parked, always in touch with the ground beneath it. **With Hard Burn active it always stays there**, since that mod keeps fixed places in orbit: the setting is greyed out and says so, and your choice is kept | On |
| How fast a data link runs | How the link sheet's data speeds are worked out: **as clear as the signal is** (smoothly, by Shannon's limit less what a modem falls short of it), **in steps** (each modem shifts between a few speeds), or **one speed** (a link carries data at it, or none). The first also covers picture swaps, other colonies' radar pictures, remote guns' cameras and speech by the words that get through, faint lines included; the other two leave those simple | As clear as the signal is |
| Research from huge telescopes | How much a tape and a find help the project in hand. **Strong**: 100 points a tape, and a first of its kind finishes half of the project, to 2,000 points. **A trickle**: a quarter of that. **None**: finds, and no points | Strong |
| Telescope radar sees what falls | While a huge telescope's radar watches, meteorites and other things that fall are held back until their warning has run. Off, they fall without a word | On |
| Answering a signal from the stars may bring visitors | Some days after the colony answers a signal that is not natural, somebody may come, **friendly or not**; the letter warns before you answer. Off, nobody ever comes | On |
| Telescope radar makes your gravship easier to find | **Only with Vanilla Gravship Expanded - Chapter 2.** While a huge telescope's radar watches, the ship's visibility rises each hour. Off, a telescope's radar never gives it away | On |
| DX expeditions a year | How often a radio expedition goes on the air from a far place for a few days, announced by a letter days ahead: none, 1, 2 or 4 a year | 1 |
| Contest weekends a year | How often a radio contest runs, announced a few days ahead: none, 2, 4 or 8 a year | 4 |
| Contests crowd the HF bands | While a contest runs, its bands carry about 3 dB more noise, so far calls on them are harder that weekend | On |
| Our station's callsign | The callsign on every QSL card the colony receives: letters, digits and a stroke (VK3ABC/P), up to ten. Empty works one out from the colony's place on the planet | Empty |

## More

- [The player guide's Radio chapter](../../docs/player-guide/radio.md): the first station, and the way to the other eleven radio chapters.
- [The changelog](CHANGELOG.md): what changed in each version.
- [For modders](../../docs/modding/radio-framework.md): radios, bands, antennas and noisy machines in XML, the dev actions, and
  the checks done; [mail and data](../../docs/modding/mail-and-data.md) for letters of your own.

Community-created content. Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of
Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
