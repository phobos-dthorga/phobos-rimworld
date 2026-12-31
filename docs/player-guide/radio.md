# Radio

**D'thorga Signals and Society gives colonists hand-held radios and a base station, joined to antennas by coax.** Distance, walls, rock, roofs and your own machines'
noise decide who hears whom, as with real radios. [Back to the guide](README.md).

![A colonist calling on a hand-held radio beside an old truck with a whip aerial, a lattice mast and a lit settlement far off at sunset](../../mods/PhobosRadioFramework/About/Preview.png)

## The five-minute version

**What it is**: hand-held radios and a base station, joined to antennas by coax. Distance, walls, rock and your own machines' noise decide who hears whom.

1. Research **local radio** (after Microelectronics).
2. Build the **desk** indoors, with power and a chair: Architect's D'thorga tab, under Radio.
3. Lay **coax** outside to a **mast**, well away from machines.
4. Make **hand-helds** at the machining table and give them out, worn or carried in the pack.
5. **Select the station**: the map shows its coverage.

**What bites**: **every powered machine makes radio noise**, so keep antennas away from the workshop and the solar field. **Rock blocks almost everything**: a mountain base needs coax out to an antenna on the surface.

## Where to go next

**This page is the first station.** Everything else has its own page:

| You want to | Read |
| --- | --- |
| Call for help, trade, get advice, keep a watch, and have colonists chat | [Talking on the radio](radio-people.md) |
| Know your neighbours: which radios they have, what they ask, what they owe you | [Towns and neighbours](radio-towns.md) |
| Reach caravans, convoys, aircraft and boats; put up repeaters and microwave links | [Radio on the road](radio-convoys.md) |
| Talk across the planet | [HF radio](radio-hf.md) |
| See raids coming, shoot them down, or jam | [Radar, missiles and jamming](radar.md) |
| Launch satellites, talk to ships, bounce off asteroids | [Satellites and orbit](radio-satellites.md) |
| Listen to the stars, and see falling rocks days ahead | [Radio telescopes](radio-telescopes.md) |
| Write to towns, caravans and your other homes | [Mail and data](radio-mail.md) |
| Share research with a town | [Research together](joint-research.md) |
| Record a tape that helps somebody on a bad day | [Care letters and tapes](care-and-tapes.md) |
| Let your people have friends out in the world | [Friends by letter](friends-by-letter.md) |
| Collect QSL cards, swap pictures, enter contests | [The logbook, cards and pictures](radio-log.md) |

## Read this first (gotchas)

- **It needs D'thorga Framework and Vanilla Expanded Framework.**
- **Every powered machine makes radio noise.** Keep antennas away from the workshop and the solar field. **Select an antenna and it names its noisiest neighbour.**
- **The radio terminal's own computer drowns antennas within a few metres**, its own stub included. Run coax to one further off.
- **Amplifiers help only the antennas whose coax passes through them.**
- **A station serves only so many radios**: the desk five, the terminal twenty; twice that with their second set. Past that a colonist reads **Radio: net busy**.
- **A call from outside is heard only while somebody listens.** Tick [**Radio watch**](radio-people.md#radio-watch) for someone, or keep hand-helds in touch.
- **A jammer switched to radios drowns your own radios too**, remote-driven vehicles included ([jamming](radar.md#jamming)).
- **A hand-held worn on the belt leaves no room for a shield belt.** One carried in the inventory works just as well.
- **Choose *Metres per map cell* before you start a colony** (1 at first). It changes every contact's range.
- **Before removing the mod**, deconstruct every radio building and drop every hand-held.

## What to build

![Radio kit: hand-held radio, base station, whip antenna, mast antenna, coax feedline, and the radio button with its signal bars](images/radio-kit.png)

Research **local radio** (after Microelectronics). The buildings are in the Architect's D'thorga tab, under Radio.

<!-- generated: table radio-build -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Thing | Cost | What it is |
| --- | --- | --- |
| **Hand-held radio**, VHF or UHF | 20 steel, 1 component; at the machining table | 5 W. **VHF reaches further outdoors; UHF copes better with walls** |
| **Radio base station** (the desk) | 100 steel, 3 components | 2 x 2, needs power, both bands, a small built-in whip |
| **Coax feedline** | 2 steel; for each cell | Laid like conduit from the station to an antenna, under walls too. It loses signal along its length |
| **Whip antenna** | 15 steel | 3 m high. The cheap way to get the antenna outside |
| **Mast antenna** | 60 steel, 1 component | 10 m high. **Sees over walls** |
| **Radio terminal** (research software radio) | 120 steel, 6 components, 1 advanced component | A computer radio. Only 10 W, but it hears faint hand-helds the desk misses, and has four channels to the desk's one |
| **Linear amplifier** (research linear amplifiers) | 40 steel, 2 components | Up to 100 W, for antennas whose cable runs through it. Warms its room while sending |
| **Heavy linear amplifier** (research high-power amplifiers) | 80 steel, 4 components, 1 advanced component | The same, up to 400 W. **Keep its room under 25 °C**: long traffic at full power in a warmer one makes it too hot, and it sends at a quarter of its power until it has cooled |
<!-- end generated -->

### Your first station, step by step

1. Build the **desk** indoors, with power. **Put a chair where its seat shows**; with no chair they stand.
2. Lay **coax** outside to a **mast**, well away from machines.
3. Make **hand-helds** and give them out: worn, or carried in the pack. In the **Assign** tab, set **Carry radio** to 1 and colonists fetch their own.
4. **Select the station.** The map shows its coverage: bright where a hand-held would reach it well, dark red where it would not.
5. Select a colonist with a hand-held. A line runs to the antenna they use, with a mark on everything in the way: **orange square**, a wall that costs signal; **hollow ring**, a wall the line passes
   over; **red diamond**, rock.

**A colonist in good contact is in a better mood** (**in touch with home**). Their **Radio** button shows signal bars; click it to see why.

### A gun watched from the radio

**The remote gun turret** (120 steel, 6 components, 1 advanced component; after remote turrets) is a .50 that **fires only while a colonist at a station watches it**.

- **Join it by coax**, or keep it in radio reach. Through the air a weak signal makes the picture coarse, and it aims down to half as well.
- While enemies are about, a colonist with **Remote operation** work takes the console by themselves.
- Haulers feed it steel. **With Combat Extended, colonists reload it with .50 BMG.**

## What decides a contact

- **Distance.** Twice as far is a quarter of the power, or 6 dB less.
- **Walls and closed doors** on the straight line, wood least and plasteel most, but only below 2.5 m: **a tall antenna sees over them**.
- **Rock** blocks almost everything. **A mountain base needs coax out to an antenna on the surface.**
- **The roof over each end**: a built roof costs a little, thin mountain roof a lot, overhead mountain nearly everything.
- **Noise** from your own machines, weather and jammers ([below](#noise-and-how-to-cure-it)).
- **Both directions count, and the worse one decides.** That is usually the 5 W hand-held, not the 25 W station.

**Each link uses whichever antenna on the station's coax is best for it.** Antennas do not add up.

**How much of the working you see** is a setting. The window behind a Radio button can switch between the three:

- **Plain**: bars and one reason in words.
- **Operator**: adds the band, the signal and what is to spare.
- **Engineer**: every gain and loss.

**The round trip** is how long a signal takes to get there and back. A call between tiles says it above its hops, naming the one that
adds most: about **0.48 s through a geostationary satellite**, a few milliseconds through a low pass or a ground repeater. It changes
nothing yet.

### Words that get through

**A voice line is as good as the words that get through it.** The link window shows it as **Words heard**.

| Signal to spare | Words heard | Advice closes | A trader costs | A request is misheard | A request takes |
| --- | --- | --- | --- | --- | --- |
| 0 dB, the weakest that counts | 81 in 100 | 33% of the skill gap | 15 goodwill | about 1 in 4 | 15 minutes longer |
| 3 dB | 90 | 41% | 12 | 1 in 14 | 7 minutes longer |
| 6 dB, a fair line | 95 | 45% | 11 | 1 in 60 | 3 minutes longer |
| 14 dB and over, a clear line | 99 | 50% | 10 | never | no longer |

- **What helps**: height, a better antenna, less noise near the radio, a repeater half way.
- **Orders to a vehicle with nobody aboard want 6 dB**: an order is heard whole or not at all.
- **A faint call for help can lose its detail**: you hear who called, but not what is wrong, and nobody is sent by themselves.
- **Morse loses no words.** It is slower, and the better choice on a weak line.
- The setting **How fast a data link runs** decides this. On its other two choices a line is only marginal, workable or clean.

## Noise, and how to cure it

**Select an antenna.** Its pane says how noisy its spot is, which machine makes most of it, and how far away that is. **Move the antenna or the machine**: twice as far is a quarter of the noise.

<!-- generated: table radio-noise-cures -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| What you hear | Who makes it | What cures it | Fits | Cost |
| --- | --- | --- | --- | --- |
| **Clicks** | Generators' and petrol vehicles' engines, motors, thermostats, radars | **Noise blanker**: almost silenced | Every station | 5 steel, 1 component |
| **Whistles** | Computers, consoles, screens | **Notch filter**: 15 dB quieter. The terminal does this by itself | Desk, HF station | 5 steel, 1 component |
| **A steady hiss** | Solar panels, lamps, generators | Only distance | | |
| **One loud neighbour** | Any kind | **Noise canceller**: that one machine 20 dB quieter | Every station | 10 steel, 3 components |
| **All of it, on HF** | | **Ferrite chokes**: 3 dB less comes in along the coax | Every station | 5 steel |
<!-- end generated -->

- **Before you buy a noise canceller, read the antenna's pane.** *Mostly from* a machine: it will help greatly. *Loudest of many*: it will hardly help.
- **Machines at rest are nearly silent**: workbenches with nobody at them, doors, turrets with no target. **Antennas, dishes and telescopes make no noise themselves**; a troposcatter set's amplifier or a laser on a dish does.
- **A petrol vehicle clicks while its engine runs**, yours or a raider's: the light ones, such as the Dirtbike. Diesels, turbines and electrics are silent. Park it away from the mast.
- **Repair worn machines.** Below half its hit points a machine arcs, and can be heard four times as far.
- **The worst neighbours** are spark gaps (Tesla coils, high-voltage fishing gear), railguns, shield generators and sun lamps.
- **Noise is far worse on HF.** Put HF antennas well away from everything.
- **Settings**: **Which machines make radio noise**, **Computers make radio noise** and **Gentler machine noise on HF**.
- **On HF, a thunderstorm is louder than any machine**: [storms](radio-hf.md#thunderstorms).

## Making it reach further

### Which coax to lay

**Near home, ordinary coax is fine. For an antenna more than about 25 cells away, lay low-loss coax; for a distant hilltop, hardline.**

<!-- generated: table radio-coax -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost a cell column, the Needs column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Cable | Cost a cell | Needs | Signal left after 50 cells, VHF / UHF | After 150 cells, VHF / UHF |
| --- | --- | --- | --- | --- |
| Coax feedline | 2 steel | Local radio | 40% / 20% | 6% / 1% |
| Low-loss coax | 4 steel | Local radio | 58% / 38% | 19% / 6% |
| Half-inch hardline | 6 steel | Linear amplifiers | 74% / 59% | 40% / 20% |
| Heavy hardline | 10 steel | High-power amplifiers | 85% / 75% | 61% / 42% |
<!-- end generated -->

*With Metres per map cell at 1. Half the signal left costs only about a third of the reach in the open.*

- **Drag a better cable straight over the old one.** The radio keeps working meanwhile, and the old steel comes back.
- **Grades mix in one run**, so you can improve a long one a piece at a time.
- **HF loses far less in the cable**: ordinary coax is enough for it.

### Upgrades

**Select a station or an antenna and press Upgrades.** Builders fit them. Select the station afterwards: the coverage shows what it bought.
**See every one, with pictures, in [the catalogue](signals-upgrades.md).**

| On | Worth fitting |
| --- | --- |
| **Desk and terminal** | A quieter receiver (desk), a **second set** for twice the channels, the [selective call](radio-people.md#radio-watch), the noise cures above, a [data modem](radio-mail.md#how-fast-data-runs) |
| **Whips** | A taller pole; the **antenna preamplifier**, which helps most on a long cable. The **full-size ground-plane** is a slightly better whip |
| **Mast** | An extension, a longer collinear, the antenna preamplifier, the link beam and the adaptive array |

**The mast's link beam** (20 steel, 1 component) is for one far place: a repeater, another home, a town you talk to often.

1. Fit it, then press **Aim the link beam** and pick a place. **It does nothing until you aim it.** Aim it again whenever you like.
2. That way, the mast sends and hears several times as strongly (7.5 dB; 4.5 with the longer collinear). Every other way stays as it was.

It is about 50 degrees wide, and does not see over the horizon: height helps more there.

**The adaptive array** (spacer research **adaptive arrays**) points a beam by itself at everyone the mast talks to on 2 m and 70 cm, and makes your own noise and any jammer a tenth as strong.

- **It draws 150 W up the coax.**
- It does nothing for satellites, aviation or marine bands.
- It makes the link beam and longer collinear nearly pointless.

### Moving a station or an antenna

**Antennas, stations and amplifiers pack up with every upgrade still on them.** A station keeps its battery's charge and standing orders too. Radar does not pack up.

- **On the same map**: press **Reinstall** and click the new place. The cursor shows the noise there.
- **To a camp, another home or a gravship**: press **Uninstall**, take it as cargo, and press **Install** at the other end.
- **Run coax to the new spot first**, and **let an upgrade finish before you move it**, or that work is cancelled.
- **A camp that needs no generator**: a station with a **station battery** and **solar panel**, a mast and a few cells of coax. About 100 kg, so take a vehicle or a pack animal.

<!-- generated: table station-weights -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Weighs column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| What | Weighs | Its upgrades add |
| --- | --- | --- |
| Compact, full-size ground-plane | 7.5 kg, 12.5 kg | 6 to 10 kg each |
| Mast | 30.6 kg | 6 to 20 kg each; adaptive array 47 kg |
| Trap vertical | 23.7 kg | Full radial field 20 kg |
| Wire antennas | 11 kg (12 m inverted V) to 81 kg (160 m dipole) | Telescopic mast 15 kg, lattice tower 101 kg; the rest 3 to 20 kg |
| Yagi beam | 113 kg | Taller tower 61 kg; longer boom 41 kg |
| Desk, terminal, HF station | 51.8 kg, 64.2 kg, 63 kg | Batteries 7 to 11 kg; solar panel 8 kg; radioisotope cell 45 kg; the rest 3 to 24 kg |
| Linear, heavy linear amplifier | 21.2 kg, 43 kg | Harmonic filter 6 kg |
| Sky antenna, large sky antenna | 8.1 kg, 21.2 kg | 6 and 9 kg |
| Tracking beam, heavy tracking beam | 52.4 kg, 124 kg | 6 and 9 kg |
| Satellite dish, bounce array | 136 kg, 166 kg | 6 and 9 kg |
| Microwave dish, large microwave dish | 25 kg, 80 kg | Dish tower 61 kg; one-watt radio 7 kg; laser head 11 kg; troposcatter set 36 kg |
<!-- end generated -->

## Channels, and the station's tabs

**Radios share channels by taking turns, five to a channel.** The desk has one channel and the terminal four.

- **At a full station**, a colonist reads **Radio: net busy** and misses the good mood. Build a second station, or fit the second set.
- **Urgent calls push in**: a call for help or a sighting takes a channel from people who are only chatting.
- **Driving a vehicle by radio holds a channel**, and needs a colonist with **Remote operation** at the station, one for every two vehicles
  ([driven from a station](convoys-and-remote.md#driven-from-a-station)).
- **One person to a seat**: the desk has one, the terminal two. Others use their hand-held if they are in touch.
- **"Nobody can sit at it"** in the pane means a wall or machine stands on its seat.

<a id="the-net-tab"></a>

**The Net tab** (or the **Net** button) shows who is on the air: **ON AIR** lights red while somebody talks through the station, each channel is
coloured by what holds it, and the radios are in three lists: on a channel, in reach but waiting, and out of reach with the reason.
**Click a row** for that link; **click the portrait** to find them.

<a id="the-waterfall-tab"></a>

**The Waterfall tab** shows what the station hears. It is on the terminal, and on the desk and HF station with the setting **Show the waterfall on the radio desk** (off).

- **Above the dashed line a voice can be understood.** Left to right are the channels.
- **The picture under the curve** is the last 13 seconds: each bright streak is somebody talking.
- **Noise here**: how much it hears when nobody talks. Less is better.

## Station batteries and solar

**A battery keeps a station working through a power cut.** Press **Upgrades** on the desk, the terminal or the HF station:

| Upgrade | Through a power cut | Its catch |
| --- | --- | --- |
| **Lead-acid station battery** | About 7.5 hours on the HF station, 10 on the desk | Wears when drawn deep or left run down. **Run down in a freezing room, it cracks** |
| **Lithium station battery** (after Microelectronics) | About 13.5 hours on HF | **Takes no charge in a room below 0 °C** |
| **Station solar panel** (after Solar panel) | Charges the battery by day, with no power line | Does nothing without a battery |
| **Radioisotope cell** (after Fabrication) | 70 watts for good: **a desk needs nothing else, ever** | 15 plasteel, 40 uranium and 2 components (7 plutonium in place of the uranium with Dubs Rimatomics). It warms its room. **A blast that wrecks the station can crack it** and leave [radioactive dust](home-power-and-machines.md#radioisotope-generators) |

- **Battery and solar together need no generator**, so a far repeater passes calls on all night.
- **The cell alone is too little for the HF station (80 W) and the terminal (150 W).** Give those a battery as well.
- **The station's Machine tab shows the battery**: its charge, how much it holds of new, frost and cracking.
- **A battery that has cut out gathers some charge before it starts the station again.**
- Two settings switch off the lead-acid battery's wear and freezing.

## A nuclear blast's pulse

**A nuclear blast on your map knocks radios off the air for a while. Nothing is broken.** A letter lists what went off.

| What | How it is hit |
| --- | --- |
| **Stations, amplifiers, radars and jammers** | Most: nearly all near the blast, about half at the map's far side |
| **Hand-helds** | Rarely: their carrier switches them on again within the hour |
| **A vehicle's radio** | Only while its engine runs; parked, it is spared |

- **Back on the air**: a colonist on **radio watch** resets a set in a quarter of an hour, or it comes back by itself within a day.
- **Before a strike**: **Unplug antennas** on a station takes it off the air and keeps it safe from the pulse. **Unplug every antenna** does
  every station at once; afterwards press **Plug every antenna back in**.
- **An EMP grenade or shell** knocks a set off the air the same way, once.
- **Large blasts reach the region too**: see [towns](radio-towns.md#towns-that-change).
- **To try it**, the dev menu's **Nuclear pulse here (radios only)** strikes nothing and doses nobody.

## Try it

1. Wear a VHF hand-held and walk outside, behind a stone wall, then into a mountain. Watch the bars, the reason, and the line.
2. Lay coax to a mast and see the station change over to it.
3. Stand near a running generator and see what is to spare fall.
4. Open the **Engineer** sheet: every term adds up.

Every figure and setting is in [the mod's README](../../mods/PhobosRadioFramework/README.md). Modders: [Signals and Society for modders](../modding/radio-framework.md).

## Different from vanilla

| With RimWorld | Here |
| --- | --- |
| A comms console reaches anybody in the world, at once | A radio reaches as far as its antenna, the ground between and the noise allow |
| A machine disturbs nobody by being switched on | Every powered machine makes radio noise, and an antenna beside it hears that instead of the caller |
| Whoever wants you is always announced | A call from outside is heard only while somebody listens, on **Radio watch** or with a hand-held |

<!-- guide covers: PhobosRadio_BaseStation, PhobosRadio_Handheld*, PhobosRadio_Whip*, PhobosRadio_Mast, PhobosRadio_LocalRadio -->
<!-- guide covers: PhobosRadio_LinearAmplifier, PhobosRadio_HeavyLinearAmplifier, PhobosRadio_LinearAmplifiers, PhobosRadio_HighPowerAmplifiers at making-it-reach-further -->
<!-- guide covers: PhobosRadio_RadioTerminal at what-to-build -->
<!-- guide covers: PhobosRadio_Coax* at which-coax-to-lay -->
<!-- guide covers: PhobosRadio_RemoteTurret, PhobosRadio_RemoteTurretGun, PhobosRadio_RemoteTurrets at a-gun-watched-from-the-radio -->
<!-- guide covers: PhobosRadio_SoftwareRadio, PhobosRadio_Superconducting at upgrades -->
