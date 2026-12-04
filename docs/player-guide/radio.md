# Radio

**D'thorga Radio Framework** gives colonists hand-held radios and a base station, joined to antennas by coax. Every contact is
decided by a real link budget: distance, walls, rock, roofs and electrical noise all count, and doubling the distance costs 6 dB.
This is the first step, local radio on one map. [Back to the guide](README.md).

![A colonist with a hand-held radio on a hillside, a lattice mast and a lit cabin behind](../../mods/PhobosRadioFramework/About/Preview.png)

## Read this first (gotchas)

- **Needs D'thorga Framework and Vanilla Expanded Framework** (the coax is the latter's pipe network; the upgrades are the former's).
- **Every powered machine makes radio noise** (from Radio Framework 0.115.0): solar panels and lamps a steady hiss, workbenches,
  heaters and engines clicks, consoles whistles. Keep antennas away from the workshop and the solar field: **select an antenna and it names
  its noisiest neighbour** (from 0.158.0). Or choose **Which machines
  make radio noise** in the mod's settings. Select a machine to see its noise at the foot of its inspect pane.
- **The radio terminal is noisy by design**: its computer drowns antennas within a few metres, its own stub included. Site antennas
  away from it, or switch **Radio terminals make radio noise** off in the mod's settings. **Amplifiers only help antennas whose coax
  passes through them.**
- **A station serves only as many radios as its channels hold**: the desk five (ten with its second transceiver), the terminal
  twenty (forty with its second software radio). Past that, a colonist in reach reads **Radio: net busy** and misses the "in touch" mood.
- **The upgrades are experimental**: the desk, whip and mast each have an **Upgrades** button.
- **Decide Metres per map cell before a colony** (default 1). It changes every contact's range.
- **A jammer switched to radios drowns your own radios too**, remote-driven vehicles included: switch the Busbar's jammer mast to radar
  or off, the Prowler to radar, and an aircraft's radio jamming pod off, while your own trucks are out ([Jamming](#jamming)).
- **The hand-held is worn on the belt slot**, so a colonist can't wear a shield belt and a radio together. **One carried in the
  inventory works just as well** (a Combat Extended loadout puts it there), and leaves the belt slot free.
- **A call is heard only while someone listens** (from 0.73.0): tick **Radio watch** for someone, keep hand-helds in touch, or fit
  the **selective call** ([Radio watch and standing orders](#radio-watch-and-standing-orders-from-0730)).
- **A colonist alone in trouble calls for help, and those who do not fight take cover on a sighting** (from 0.76.0): both on, each with
  a setting and a standing order ([Calls for help and sightings](#calls-for-help-and-sightings-from-0760)).
- **Before removing it**, deconstruct every radio building and drop every hand-held.

## What to build

![Radio kit: hand-held radio, base station, whip antenna, mast antenna, coax feedline, and the radio button with its signal bars](images/radio-kit.png)

Research **local radio** (after Microelectronics basics).

| Thing | Where | What it is |
| --- | --- | --- |
| Hand-held radio, VHF or UHF | Machining table: 20 steel, 1 component | 5 W, worn on the belt, ten to a stack (a colonist takes one). **VHF reaches further outdoors; UHF copes better with walls** |
| Radio base station | Architect, D'thorga, Radio: 100 steel, 3 components | 2 x 2, needs power, both bands, a built-in whip |
| Coax feedline | Architect, D'thorga, Radio: 2 steel a cell | Laid like conduit, from the station to an antenna. Loses signal along its length; runs under walls. [Heavier cables](#which-coax-to-lay-from-01570) lose less |
| Whip antenna | Architect, D'thorga, Radio: 15 steel | 3 m high. The cheap way to get the antenna outside |
| Mast antenna | Architect, D'thorga, Radio: 60 steel, 1 component | 10 m high, with a little gain. **Sees over walls** |
| Remote gun turret | Architect, D'thorga, Radio: 120 steel, 6 components, 1 advanced component; after **remote turrets** | A .50 that **fires only while a colonist at a station watches it**: connect it to the station **with coax**, or put it **within radio reach** of one (it then needs its picture through the air, so walls and distance count; from 0.173.0 a weak signal leaves the picture coarse and it aims worse, down to half as well, before the picture goes). That colonist can aim it. **While enemies are about, a colonist with Remote operation takes the console.** It takes one of their two hands, after any vehicles they drive. Haulers feed its belt with steel (**with Combat Extended, colonists reload it with .50 BMG**); it needs power |

### Moving antennas and stations (from 0.154.0)

**Every antenna packs up and goes up again somewhere else, with every upgrade still on it**: the whips, the mast, the trap vertical, the
beam, and every wire antenna. **From 0.156.0 so do the radio desk, the radio terminal, the HF station and both amplifiers**; a station keeps its battery's charge and its
standing orders too. Radar does not pack up.

- **To another spot on the same map**: select it, press **Reinstall** and click the new place. Builders take it down, carry it over and put it up. **While you choose, the
  cursor shows the colony noise there** and the machine that makes most of it: "A quiet spot" is what you want.
- **To a camp, another colony or a gravship**: press **Uninstall**. The packed antenna goes in a vehicle, a caravan or a transport pod like any other cargo, or into storage. Select
  it at the other end and press **Install**.
- **Run coax to the new spot first.** An antenna off the cable does nothing, and a long run loses signal, so use [a heavier cable](#which-coax-to-lay-from-01570) for a far one.
- **Let an upgrade being fitted finish before you move it.** Otherwise that work is cancelled, and what was brought for it is left on the ground.
- **A radio camp that needs no generator**: a station with a **station battery** and a **station solar panel** fitted ([below](#station-batteries-and-solar)), a mast, and a few
  cells of coax. About 100 kg for the radio desk's, so take a vehicle or a pack animal.
- **A wire antenna still needs its whole length clear** at the new place. The 40 m shortened dipole (6 cells), the trap vertical (1 cell) and the mast suit a camp best.

| Antenna | Weighs | Upgrades add |
| --- | --- | --- |
| Compact ground-plane, full-size ground-plane | 7.5 kg, 12.5 kg | Taller pole 10 kg; antenna preamplifier 6 kg |
| Mast | 31 kg | Mast extension 20 kg; longer collinear 11 kg; aviation antennas 13 kg; marine antenna 8 kg; antenna preamplifier 6 kg; link beam 11 kg; adaptive array 47 kg |
| Trap vertical | 24 kg | Full radial field 20 kg |
| Wire antennas | 11 kg (12 m inverted V) to 81 kg (160 m dipole) | Telescopic mast 15 kg and lattice tower 101 kg, twice that where there are two; fan wires 3 to 20 kg; the rest 5 to 20 kg each |
| Yagi beam | 113 kg | Taller tower 61 kg; longer boom 41 kg |
| Radio desk, radio terminal, HF station | 52 kg, 64 kg, 63 kg | Batteries 7 to 11 kg; solar panel 8 kg; radioisotope cell 45 kg; the rest 3 to 24 kg each |
| Linear amplifier, heavy linear amplifier | 21 kg, 43 kg | Harmonic filter 6 kg |
| Sky antenna, large sky antenna | 8 kg, 21 kg | Antenna preamplifier 6 kg; its cooler 9 kg |
| Tracking beam, heavy tracking beam | 52 kg, 124 kg | Antenna preamplifier 6 kg; its cooler 9 kg |
| Satellite dish, bounce array | 136 kg, 166 kg | Antenna preamplifier 6 kg; its cooler 9 kg |
| Microwave dish, large microwave dish | 25 kg, 80 kg | Dish tower 61 kg; one-watt radio 7 kg; laser head 11 kg; troposcatter set 36 kg |

### Which coax to lay (from 0.157.0)

**Near home, ordinary coax is fine. For an antenna more than about 25 cells away, lay low-loss coax; for a distant hilltop, hardline.**

| Cable | Cost a cell | Needs | Signal left after 50 cells, VHF / UHF | After 150 cells, VHF / UHF |
| --- | --- | --- | --- | --- |
| Coax feedline | 2 steel | Local radio | 40% / 20% | 6% / 1% |
| Low-loss coax | 4 steel | Local radio | 58% / 38% | 19% / 6% |
| Half-inch hardline | 6 steel | Linear amplifiers | 74% / 59% | 40% / 20% |
| Heavy hardline | 10 steel | High-power amplifiers | 85% / 75% | 61% / 42% |

*With the setting "Metres per map cell" at 1. A link is counted by doubling and halving, so 50% left costs far less reach than it sounds: about a third in the open.*

- **Lay a better cable straight over the old one.** Choose it in the Architect menu and drag along the run. The radio keeps working while builders go along it, and each old cell's
  steel comes back.
- **Grades mix in one run.** Every cell counts by its own cable, so you can improve a long run a piece at a time.
- **HF loses much less in the cable**, so ordinary coax is enough for a wire antenna.
- **In a quiet place the saving counts twice**: once on what you send and once on what you hear. **In a noisy one it mostly helps what you send**, as the
  cable weakens the colony's noise along with the signal (from 0.158.0).

### Working the radio at the desk (from 0.51.0)

- **The base station has one seat and the radio terminal two**, in front of the edge with the microphone or keyboard. The spot shows as
  you place it, as a workbench's does. **Put a chair there**: whoever works the radio sits and is comfortable; with no chair they stand.
- **One person to a seat.** A colonist who wants the radio while the seats are taken uses their hand-held if they are in touch, or does
  something else.
- **A call made at the desk takes a channel**, as a hand-held does: a radio chat, talking someone through a job, a lesson, a neighbour's
  call. When every channel is in use the desk is passed over, and a call cut off by a vehicle's orders ends with a message.
- **Teaching in person**: at the terminal, a teacher sits beside the child when both seats are free, and the lesson takes no channel.
- **A station built before 0.51.0** may have a wall or a machine where its seat now is: its pane says "Nobody can sit at it". Clear the
  spot or move the station.

### Calling other factions on the radio (from 0.53.0)

- **Select a colonist and right-click a radio station**: you can call every faction whose settlement your radio reaches, each with the
  distance, the band, the antenna and how good the line is. The colonist sits at the desk; the call takes a channel. The game's comms
  console still reaches every faction.
- **Factions you cannot reach now are listed in grey with the reason** (from 0.137.0): they keep no radio, you need an HF station, a
  Morse key or a colonist with a callsign would do it, no band is open yet (with about how long), or it is too weak today.
- **Every call uses the best of all your antennas** (from 0.137.0), not the nearest one. Antennas do not add up: one carries the call.
- **An HF antenna carries one call at a time** (from 0.138.0): while somebody is calling a faction, answering a neighbour, or working a
  contest or an expedition on it, the next call takes the next-best free one, or the menu says who is on it. **A second HF antenna is
  worth having** when your colonists like contests. Hand-helds and VHF are not affected.
- **They may take a while to answer**: up to about two hours, while the beam antenna turns, the call is keyed by Morse (about half an hour), or things are said
  again on a weak line. A bar fills over the caller, and their job line says which it is and how long is left. Then the call's window opens.
- **On the call**: ask for a **trader caravan** (it comes from that settlement, so a near one arrives sooner than the console's two
  days), **military aid**, or **check in** for a little goodwill (every 5 days, up to 75).
- **Agree a regular call** (from 0.138.0): on a call, choose **Agree to talk every 3 days at this hour**. From then on whoever is listening
  at the radio takes it by themselves, for up to **2 goodwill** each time (to 75). Agree it at an hour when the band is open: a band shut
  at the hour is tried for three hours more. **Three in a row with nobody listening and they stop calling.** End it from the same menu.
- **Far factions call you** (from 0.138.0): now and then, while a band is open, a faction from beyond your neighbours calls the HF station
  with news, an offer of a trader for nothing, or a request for your best doctor or mechanic for an hour. **Somebody must be listening.**
  The radio's settings say how often (**Far factions call you**; about every 10 days to begin with, or never).
- **Call a hostile faction** (from 0.138.0): those with a radio are in the same menu, marked **(hostile)**. **Ask for peace** (up to 2,000
  silver; they become neutral, not friends) or **pay their raiders on your map to leave**. **Silver is paid only if they agree**, and must
  lie near a powered **orbital trade beacon**. A better negotiator has the better chance. Some factions never make peace, but any takes
  silver to leave. A setting, **Dare hostile factions to attack** (off), adds a choice that **brings their raid within a day**.
- **The line matters**: a **clean** line makes requests cheaper. From 0.177.0 the call window says **how many words in 100 get through**, and the
  price, the time a call takes and the chance a request is **misheard** (the goodwill spent all the same) go by that:
  see [speech by the words that get through](#speech-by-the-words-that-get-through-from-01770). Raise a mast or use a relay first.
- **Others listen**: a hostile settlement in reach of your stations may hear you ask for a trader and ambush the caravan. It arrives
  hurt, or not at all. A setting switches this off.
- **Allies warn of raids**: with an ally's settlement in reach, raiders heading your way are reported by radio, and the raid comes
  about three hours later. A setting switches this off.
- **A first call to a settlement earns its QSL card**, and every call goes in the station's logbook.
- **What they send, by radio** (from 0.204.0): everything a comms console offers of
  [help from other factions](help-from-other-factions.md), a supply drop from an ally and help with a breakdown, at **two thirds of the
  console's price on a clean line**. On a weak voice line **they read back what they wrote down, and it may be wrong**:
  [read it before you say yes](help-from-other-factions.md#by-radio).
- **See who you can call** (from 0.54.0): select your colony on the world map, and a line runs to each faction settlement your radio
  reaches, in the colour of how good the line is.

## Talking to aircraft

**Aircraft talk on their own bands**: the civil **air band** (118 to 137 MHz) and **military UHF** (225 to 400 MHz), by AM voice. Your
hand-helds and a station's built-in whip cannot work them. To hear your aircraft:

1. Fit the **aviation transceiver** upgrade to the radio desk or the radio terminal (its Upgrades button: 20 steel, 4 components).
2. Fit **aviation antennas** to a **mast** on that station's coax (25 steel, 1 component).
3. Every aircraft already has its **aviation radio**, fitted at the factory (10 W). Its **Comms** system on the Systems tab then reads
   **in touch** while it is on the map within reach of that mast.

**In flight too** (from 0.139.0): select the aircraft on the world map.

- **Its panel says whether it reaches home**, by its aviation radio, its dual-band radio or its HF set, whichever serves best. **Home needs a
  station that works one of them**: the two fittings above for the aviation radio, any VHF station for the dual-band radio, an HF station for HF.
- **Height is reach.** From 3,000 m it is heard over 200 tiles away. The ring round it shows how far, and a line shows its way home.
- **Radio** opens its way home seen from the side, as for a convoy. **Call a faction** calls any town its radios reach, by the best talker
  aboard. Most industrial towns have no aviation radio, so **a dual-band radio or an HF set reaches more of them**. A trader or help goes to
  your nearest colony.
- **Beyond its own reach, a [geostationary satellite](#satellites-from-01010-no-dlc-needed) carries it home.**
- The people aboard get the **in-touch mood** and **advice by radio**.

A station with both shows the air band and military UHF on its Waterfall tab. **Jamming reaches these bands too.**

**You hear other factions' pilots too** (from 0.213.0), with the same two fittings: [what flies over your part of the world](#what-flies-over-your-part-of-the-world-from-02130).

## Talking to boats

**Boats talk on the marine band** (156 to 162 MHz), by FM voice. As with aircraft, your hand-helds and a station's built-in whip
cannot work it. To hear your boats:

1. Fit the **marine transceiver** upgrade to the radio desk or the radio terminal (its Upgrades button: 15 steel, 3 components).
2. Fit a **marine antenna** to a **mast** on that station's coax (15 steel, 1 component).
3. Every new boat comes with its **marine radio**, fitted at the factory (25 W). Its **Comms** system on the Systems tab then reads
   **in touch** while it is on the map within reach of that mast. **A boat you had before keeps its dual-band radio**: a mechanic can
   swap it for the marine radio in the same bay (Fittings).

## How a contact is decided

- **Distance**: doubling it costs 6 dB, a quarter of the power.
- **Walls and closed doors on the straight line**, by material (wood least, plasteel most), but only below 2.5 m: **a tall antenna
  sees over walls**, and the last few cells near the hand-held bite.
- **Natural rock** blocks almost everything. **A mountain base needs coax out to an antenna on the surface.**
- **The roof over each end**: a built roof costs a little, thin mountain roof a lot, overhead mountain nearly everything.
- **Your own machines** raise the noise near them, weaker with distance: twice as far away is a quarter of the noise. The more power one uses,
  the louder and the further, up to about 60 cells. A machine the radio knows by name has its own noise; others are judged by what they do, then by their build menu, and
  the rest by their power alone, quietly. **Narrow modes hear less of it**: Morse much less than speech, a remote vehicle's video link
  more. **It is far worse on HF**: a solar panel's hiss or an engine's clicks are about 36 dB louder on 40 m than on 2 m, and an HF
  station hears them at its antenna on every link, so **put HF antennas well away from machinery**. A noise blanker silences clicks
  but not hiss; *Gentler machine noise on HF* in the mod's settings halves the difference.
- **Finding the noisy neighbour** (from 0.158.0): select an antenna, and its pane says how noisy its spot is, which machine makes the most of
  it and how far away that is. **Move the antenna or the machine.** What else helps:
  - **Machines at rest are nearly silent**: doors, workbenches with nobody at them, and turrets with no target.
  - **Repair worn machines.** Below half its hit points a machine arcs, and is up to 12 dB louder, which can be heard four times as far.
  - **The worst neighbours** are spark gaps (Tesla coils, high-voltage fishing gear), railguns, shield generators and sun lamps.
  - **The radio terminal tunes beside computers' whistles**, so near consoles and research benches it hears better than the desk.
- **Each kind of noise has its own cure**, fitted from the station's **Upgrades** button. Select a machine to see which kind it makes:

  | What you hear | What cures it | Fits | Cost |
  | --- | --- | --- | --- |
  | **Clicks**: engines, motors, thermostats, radars | **Noise blanker**: almost silenced | Every station | 5 steel, 1 component |
  | **Whistles**: computers, consoles, screens | **Notch filter** (from 0.164.0): 15 dB quieter. The terminal does this by itself | Desk, HF station | 5 steel, 1 component |
  | **A steady hiss**: solar panels, lamps, generators | Only distance, or the canceller when it is mostly one machine | | |
  | **One loud neighbour**, of any kind | **Noise canceller** (from 0.164.0): that one machine 20 dB quieter | Every station | 10 steel, 3 components |
  | **All of it, on HF** | **Ferrite chokes**: 3 dB less comes in along the coax (from 0.164.0) | Every station | 5 steel |

  **Before buying a noise canceller, select the antenna.** If its pane says *Mostly from* a machine, the canceller will help greatly. If it says *Loudest of
  many*, it will hardly help: move the antenna instead. The canceller always takes whichever machine is loudest at the time.
- **A jammer switched to radios** drowns every radio for a long way around, yours included ([Jamming](#jamming), below).
- **Both directions count, and the worse one decides**: usually the 5 W hand-held, not the 25 W station.

A colonist wearing or carrying a hand-held has a **Radio** button with signal bars; click it for the full working. The station's **Net** tab
says who is in touch ([below](#the-net-tab)) and which antennas it has: each link uses whichever antenna on its coax is best, or its built-in whip
if that is better or nothing is connected. **Select the station or an antenna and the map shows its coverage**: brighter where a hand-held
would reach it well, dark red where it would not, with every door counted as closed. It fills in roughly at once and finely over a
few seconds, and redraws when you build, so you can see a wall's radio shadow appear. **Select a colonist wearing a hand-held** and a line runs to the antenna they use, in
the colour of their signal, with a mark on everything in the way: a filled orange square on a wall that cost signal, a hollow ring on
one the line passed over, a red diamond on rock. The radio button's window shows the same path from the side. **The desk, whip and mast take upgrades** from their Upgrades button,
fitted by builders: a quieter receiver for the desk, a taller pole for the whip, an extension or a longer antenna for the mast, and an antenna preamplifier for either (from 0.167.0).
Select the station afterwards and the coverage shows what it bought. **A second station, and amplifiers:** the **radio terminal**
(research software radio) is a computer driving a software-defined radio, only 10 W but able to hear faint hand-helds the desk
misses; its little stub antenna works poorly, and its computer makes noise that spoils antennas close to it, so run coax to a whip
or mast a few metres away. A **linear amplifier** (up to 100 W) or **heavy linear amplifier** (up to 400 W) joined into the coax
raises what either station sends, for the antennas whose cable runs through it, and draws power and warms its room while the
station is sending. The **full-size ground-plane** is a slightly better whip.

**The mast's link beam** (from 0.187.0; 20 steel, 1 component) is a small beam for one far place: a relay, another home, a town you talk to often.

1. Fit it from the mast's **Upgrades**, then press **Aim the link beam** and pick one of your places, or any place on the world map.
2. Along that way the mast sends and hears **several times as strongly** (7.5 dB; 4.5 with the longer collinear). Every other way it is as it was. **Aim it again whenever you like.**

- **It does nothing until it is aimed.** The mast's pane says where it points, and so does its picture.
- **It does not bend over the horizon**: where the curve of the planet or high ground is in the way, height helps more.
- **It is about 50 degrees wide**, so a place 25 degrees off its way still has half of it.

**The adaptive array** (from 0.194.0; spacer research **adaptive arrays**) is a ring of eight small antennas round the mast, with a computer. On **2 m and 70 cm** it points a beam at everyone it talks to, whichever way they are (10 dBi),
and makes your own machines' noise and any jammer a tenth as strong.

- **Nothing to aim.** It draws 150 W **up the coax from the station**: no conduit to the mast.
- **It does nothing for satellites, or for the aviation and marine bands.** For those the mast is as it was.
- With it, the link beam and the longer collinear add little along the ground.

**Channels.** Each station has channels, 25 kHz each, as a trunked radio system does: the desk one, the terminal four. Radios
share a channel by taking turns, five to a channel for voice. The station's text and **Net** tab say how many are in use and who is
on which channel; a colonist with no free channel reads **no free channel** there, and
**net busy** on their own Radio button. A vehicle with a radio fitted is listed too, as standing
by until you ask for it to be driven from a station; then it takes a control channel, and **a colonist assigned to Remote
operation must work the station** (one each, driving two vehicles at once). How driving from a station works is in [vehicles on the road](vehicles-on-the-road.md#driven-from-a-station). The station's text has a line for each kind of
use (local voice, guard, urgent, vehicle control and picture): how many channels it holds, for how many radios, and how many more it has room for. The desk's **second transceiver** upgrade adds a channel, and the terminal's **second software radio** adds four.

<a id="the-waterfall-tab"></a>

**The Waterfall tab** (its new look from 0.145.0) is on the radio terminal; the desk and the HF station have it too with the setting
**Show the waterfall on the radio desk**, off by default. It shows what the station hears, as a software radio does:

- **Left to right is the channels.** Each has a plate at the foot in its use's colour, the same colours as on the Net tab. While someone
  talks, the plate shows their name.
- **The curve** is right now: the higher, the stronger. The low, ragged part is noise. **Above the dashed line, a voice can be understood.**
  The faint trace is the last few seconds' peaks, sinking.
- **The picture under it** is the last 13 seconds, newest at the top. Each bright streak is somebody talking, wider on the louder words.
- **Noise here**, on the front panel, is how much the station hears when nobody talks: less is better. Machines, storms and jamming raise it.

<a id="the-net-tab"></a>

**The Net tab** (its new look from 0.143.0). Select a station, or press its **Net** button:

- **The front panel**: the station's callsign, how many radios are on it, its antennas and the power it sends. **ON AIR** lights red while
  someone is talking through it. Under that, how many links are clean, workable, marginal or lost.
- **The channels**, a block each, in the colour of what uses it: teal for colonists talking, amber for the guard net, red for urgent calls,
  orange for vehicles' orders, violet for their pictures, pink for a [road camera](#road-cameras-from-01800) you are watching, grey when free. A slot is filled for each radio sharing it; while one is
  talking, its slot lights and its name shows.
- **The radios, in three lists**: on a channel here; in reach but not on a channel here (standing by, waiting for a free channel, or on
  another station); and too weak or out of reach, with the reason. Each has its S-meter: how strongly the station hears them.
- **Click a row** for the full working of the link, or **click the portrait** to find them on the map.

**Signs of life.** The desk's lamp lights and its needle swings while it sends; an amplifier's needle shows its output; the
mast flashes red at night. Select a station and its coax glows, dimming along the cable as it loses the signal. The radio
terminal has a **Waterfall** tab ([below](#the-waterfall-tab)); at
Operator and Engineer the link-budget window adds the budget as steps. A colonist in good contact gets a small **in touch with home** mood, and a fainter one on a weak
link. **While placing** an antenna or the station, the cursor shows its height, the roof and the noise there; red means overhead
mountain.

**How much of the maths to show** (its settings): **Plain** shows bars and one reason in plain words; **Operator** adds the band, the
signal-to-noise ratio, the margin and which direction limits the link; **Engineer** shows every term. The window a radio's button
opens starts at your setting, and its **Plain**, **Operator** and **Engineer** buttons switch it to any of them. Under its charts it
shows the verdict in the link's colour, tiles with what is to spare, how far above the noise, the distance and which direction limits
the link, and the two antennas; in Engineer, each direction's every gain and loss as a table, gains in blue and losses in orange with
a bar for their size, and the margin lit in the link's colour.

### How fast data runs (from 0.142.0)

**The link sheet's "Data, sending" and "Data, receiving" say how fast files would move over a link, each way.** What uses them: what
[your own homes send each other](#data-between-your-own-homes-from-01530), [picture swaps](#sstv-pictures-from-01330), [another colony's radar
picture](#radar) and [satellite mail](#satellite-mail-from-01440).

- **Both ends need the same kind of modem.** Every FM radio has a slow one (1,200 bit/s). The radio desk and the radio terminal take a
  **data modem** (up to 48 kbit/s), then a **wide data modem** (up to 400 kbit/s on a strong signal), from their **Upgrades** button.
  Industrial towns have the first, spacer towns and the Empire both.
- **A clearer signal is faster**, so antennas, height and quiet surroundings count for data as for voice. The two ways often differ:
  a strong station is heard well by a hand-held, and hears it back less well.
- **It says none when nothing gets through, and why** when you rest the pointer on it. Voice satellites and vehicles' repeater kits
  pass on calls only, and so do relay masts and relay posts until they have a **data relay**.
- **Data relays** (from 0.174.0): with a caravan or convoy on a relay mast's or a relay post's tile, press **Fit data relay**. It takes **15 steel
  and 2 components** from what they carry and stays there. A station of yours with the **repeater** upgrade and a **data modem** needs nothing more.
  - **Every relay on the way needs one, and so does each end.** Up to two relays, as for calls.
  - **The whole way runs at its slowest hop.** Put a relay on a hill half way rather than near one end.
  - **Calls come first.** While calls fill a relay's channels, data through it waits.
- **Choose how speeds are worked out** in the mod's settings (Radar page, **Data links**): smoothly with the signal (the default), in
  steps, or one speed for each modem. From 0.173.0 the default also decides how [picture swaps](#sstv-pictures-from-01330) are sent, how fresh
  [another colony's radar picture](#radar) is, and how sharp a remote gun's picture is; from 0.177.0 it decides
  [how speech gets through](#speech-by-the-words-that-get-through-from-01770) as well. The other two leave those as they were.
- **If the station's pane says somebody has put the kettle on the set** (from 0.194.0), it has been sending for over an hour. Nothing is wrong, and nothing comes of it.
- Not yet tested in game.

### Speech by the words that get through (from 0.177.0)

With **How fast a data link runs** on **As clear as the signal is** (the default), a voice line is as good as the words that get through it. The link
sheet shows it as **Words heard**.

| Signal to spare | Words heard | Advice closes | A trader costs | A request is misheard | A request takes |
| --- | --- | --- | --- | --- | --- |
| 0 dB, the weakest that counts | 81 in 100 | 33% of the skill gap | 15 goodwill | about 1 in 4 | 15 minutes longer |
| 3 dB | 90 | 41% | 12 | 1 in 14 | 7 minutes longer |
| 6 dB, a fair line | 95 | 45% | 11 | 1 in 60 | 3 minutes longer |
| 14 dB and over, a clear line | 99 | 50% | 10 | never | no longer |

- **Every radio reaches further** (from 0.178.0). A hand-held, a vehicle, a caravan, an aircraft, a relay, a satellite or a town is in touch from 0 dB up, where
  it used to take 6. Over open ground that is up to twice as far. The [coverage maps](#convoys-on-the-world-map) count it.
- **Faint towns can be called.** Where there is no good line, no satellite and no Morse, a town from 0 dB up is in the call menu, as a marginal line. Ask for
  what you need, and expect to pay for it twice now and then.
- **A convoy on a faint line** says so in its pane, with how many words in 100 get through. Talk, advice and lessons work, the poorer for it.
- **Orders to a vehicle with nobody aboard want a good line** (6 dB), and so does slow-scan driving: an order is heard whole or not at all. Morse and digital carry one too.
- **A call for help can lose its detail** on a colonist's own weak line, about one in ten at the very edge: you hear who called, but not what is wrong, and nobody is sent by
  themselves. A sighting can lose which side.
- **Work goes slower too** while somebody is talked through it over a weak line: steps are said again.
- **Morse loses no words.** It is slower on every line, and the better choice on a weak one.
- **What helps**: height, a better antenna, less noise near the radio, a relay half way.
- **On the setting's other two choices** a line is marginal, workable or clean, as it was: advice closes a quarter of the gap on a marginal one, and being in touch takes a workable line.
- Not yet tested in game.

## Convoys on the world map

**A convoy with a working radio on any of its vehicles can reach home** while it is near: the **dual-band radio**, the **remote control
kit's**, a boat's **marine** or a landed aircraft's **aviation radio**, whichever serves best (home must work its band). The convoy's line
says whether it is in reach, how far home is, and the horizon of the two aerials. A powered **radio station** at home with a **mast
antenna** reaches furthest. **For radio, a world tile counts as 1 km** (a gameplay choice), so a convoy reaches home from about **20
tiles**, or **26 with a Datum's mast up** (Raise the mast, at a halt). **Distances are shown as a vehicle would drive them**, about 30 km
a tile; where one is weighed against the horizon, the radio's own figure stands beside it, marked **on the radio's scale**. In reach:

- **Home warns of ambushes** ahead: each way out is a little likelier, and likelier still when home sees the road through a [road camera](#road-cameras-from-01800).
- **A caravan on foot can call home too** (from 0.44.0): by a **hand-held**, worn by anyone in it or **packed in its goods**, while
  someone there is awake enough to talk. A hand-held reaches a station's mast about **12 tiles** off on flat ground, further from a
  hill or through relays. In reach, the caravan's pane says so, an aircraft can drop supplies to it, it can call a **medevac**, and it
  can put up a relay mast at a halt. A convoy with no vehicle radio uses a hand-held the same way.
- **In touch on the road** (from 0.44.0): colonists in any caravan of yours in reach, on foot or in vehicles, get the in-touch mood.
- **Calls pass through relays**: a convoy of yours **standing still**, or a vehicle **left at a depot**, with a radio and the **repeater
  kit** fitted (a Datum's mast lifts it), or a **relay mast** (Put up a relay mast, on a stopped convoy: 60 steel and 4 components). Up to
  two relays; the convoy's line names them. A relay mast stands until you take it down from the world map. **Hills reach further**: small
  hills lift an aerial 30 m, large hills 100 m, mountains 300 m. **Fixed relays come first** (from 0.125.0): when a way through masts,
  relay posts, repeaters and satellites alone is about as good (within about 3 dB) as one through a vehicle or convoy, the fixed one
  carries the call.
- **High ground on the way blocks the signal** (from 0.41.0): the hills and mountains of the tiles between a convoy and home stand
  in the line between the two aerials. Grazing it costs a little; in a range's shadow the call is lost, and UHF loses more than VHF.
  The convoy's line says when ground is the reason. **Raise the mast, halt on a hill, put a relay on the high ground, or go round.**
  Impassable mountains block the most.
- **See reach on the world map** (from 0.37.0): select a convoy, a relay mast or a relay post there. A ring shows how far its radio
  reaches a home station's mast on level ground; a convoy also shows its chain home, hop by hop, **the weakest hop in amber**.
- **Radio coverage on the world map** (from 0.42.0): select a colony of yours with a powered station, a relay mast, a relay post or
  a convoy with a radio, press **Radio coverage** and pick the radio at the far end: a **vehicle radio**, the same with its **mast
  up**, a **relay mast**, a **relay post**, or a **vehicle by Morse** (only where a station there has a Morse key). Every tile is
  then coloured by how well that radio would reach the place from there (from 0.44.0 also a **hand-held**, for a caravan on foot): **brighter is stronger, dark red is too weak, and unpainted
  ground is past the horizon**. Hills light up from further off; a range casts a shadow behind it. The picture follows whichever of
  your radio places you select, and stays until you pick **Off**. It shows signal only: a relay with every channel in use still
  refuses a call. A colony with a station also shows a reach ring now, as a mast and a post do.
- **The whole network at once** (from 0.43.0): the same button's menu has **Home, through relays** for a vehicle radio, the same
  with its mast up, and Morse. It paints everywhere a call could get home from, straight to a station or passed on by your relay
  masts, relay posts and halted repeater vehicles, **the weakest hop deciding**. Park a repeater vehicle or put up a mast and the
  picture grows to match. Morse goes straight home only.
- **The path home, seen from the side** (from 0.48.0): a convoy or a caravan on foot with a radio has a **Radio** button on the world
  map, with the same signal bars a hand-held has. Press it for each hop of the way home drawn from the side: the hills of each tile on
  the way, the line between the two aerials, and **the ground that decides in orange**. **Show that ground** looks at its tile.
  Under each hop, as in a hand-held's window: the verdict, why a hop fails, tiles with the distance and the **horizon** (how far the
  two aerials see each other over the curve of the planet), and the figures and tables at **Operator** and **Engineer**.
- **A hop by satellite is drawn up into the sky** (from 0.151.1), true to scale: the planet's curve, the satellite at its height and the
  line to it. Its tile is how many **degrees above the horizon** it stands. The higher, the nearer and the stronger; a radio needs it at least 5° up.
- **Planning a relay** (from 0.48.0): in the Radio coverage menu, **Planner: where a new relay mast would reach home** (or relay
  post) paints every tile a new one would itself reach home from. Put it where the vehicle picture has a gap and the planner is bright.
- **A full relay is marked** (from 0.48.0): the whole network's picture leaves out a relay with every channel in use, marks its tile
  **pink** and names it in the pane, as a new call would be refused there.
- **Relay masts and radar sites wear and can be raided** (from 0.37.0; a setting, **off by default**; until 0.200.0 its name spoke of relay masts alone): on, a mast stops passing calls on after about a
  year until a convoy on its tile presses **Service the relay mast** (one component), and raiders near their own lands may knock it
  down. **A worked example of the whole network:** [Setting up a supply network](supply-network.md).
- **A radio relay post** (from 0.24.0): an outpost you found from **Create outpost** with **120 steel and 8 components**, leaving at
  least one colonist to keep it. A 20 m mast and four channels; **put it on a hill**. With nobody left there, it passes nothing on.
- **Your other colonies' stations** pass calls on once their base station has the **repeater** upgrade (25 steel, 3 components, after
  remote-controlled vehicles). This only helps a call meant for one colony, such as **advice by radio** from a doctor there: a call that
  reaches any of your colonies is home already.
- **A relay has only so many channels** (from 0.24.0): a repeater has two, enough for **five convoys talking by turns, or two vehicles
  driven by radio**; a relay post has four. **Orders to a vehicle push talk aside.** A full relay is passed over, and the convoy's line
  says so; the relay's own pane says how busy it is.
- **An aircraft can drop to the convoy** (Airdrop to the convoy, when choosing where to fly): the convoy talks it in, and everything
  dropped joins it.
- **An aircraft is a flying relay** (from 0.50.0): fit it with the **repeater kit** and the **dual-band radio** (for convoys and
  hand-helds; its aviation radio passes on aircraft calls). In flight it passes calls on **from its height**: from 3,000 m its
  horizon is over 200 tiles, where a mast's is about 20. Press **Hold station over...** on it in flight to keep it circling over one place
  ([aircraft](aircraft-and-sling-loads.md#holding-station)); it relays **on the way** too. The whole network's picture draws a holding
  aircraft as a relay, and **names one relaying on the way** in its pane without drawing it, as its place keeps changing; calls pass
  through it all the same.

### Microwave links (from 0.152.0)

Two **microwave dishes** aimed at each other join two of your places by a narrow beam. Calls cross it clearly, and a chain of them reaches as far as you
care to build.

**To join two homes:**

1. Research **microwave links** (after software radio).
2. Build a **microwave dish** at each, under open sky, with power (60 W). The **large dish** (80 W) sends and hears four times as strongly.
3. Select one, press **Microwave links**, then **Aim it at...** and pick the other place. The list says how fast it would run, or what is in the way.
4. Wait an hour while the dishes find each other.

**To go further,** put dishes on a **relay mast** or a **relay post** between them: uninstall a dish at home, send it with a caravan, and press **Fit a microwave dish** there.
Nobody needs to power it.

- **One dish serves one other dish.** A place in the middle of a chain needs **two**. A mast holds four, a post eight.
- **Dishes see only to the horizon**: about 25 world tiles between masts on flat ground, much more from hills. High ground between them can block the beam.
- **Up to twelve links in a row count as one hop of a call**, which may take three. So a convoy that reaches a joined mast reaches home, however long the chain.
- **The chain runs at its slowest link.** The window lists every place joined to this one, with that speed.
- **Rain is the catch on the fast bands:**

  | Band | Fastest | In the rain |
  | --- | --- | --- |
  | **6 GHz** | 60 Mbit/s | Hardly notices |
  | **10 GHz** | 168 Mbit/s | A downpour slows a long link |
  | **24 GHz** | 336 Mbit/s | Steady rain cuts a long link, unless the dishes are large; a downpour cuts it whatever they are |

  The game picks the fastest band that heavy rain does not cut. **Change band...** swaps it in four hours. A cut link comes back by itself. The setting **Rain weakens
  microwave links** turns rain off.
- **On the world map** each link is a beam: blue at full speed, amber as rain slows it, broken red while it is down. Lights run along it while it carries a call.
- **Gotcha: a relay mast with dishes on it cannot be taken down** until a caravan takes them off. Raiders who knock a mast down destroy its dishes too.
- **Gotcha: a dish at home under a roof does nothing.** The alert **Microwave link down** names what to mend.

**Upgrades for the dishes** (from 0.187.0; select one and press **Upgrades**):

| Upgrade | Fits | What it does | Cost |
| --- | --- | --- | --- |
| **Dish tower** | Both dishes | Stands it 20 m up. Two small dishes on towers see about **37 tiles** over flat ground, where two without see 20. **Only at home**: on a relay mast or post that place's own height counts | 120 steel, 1 component |
| **One-watt radio** | Both dishes | Ten times as strong on every band: faster on a long link, and far better in rain. **It helps what this dish sends, so fit one at both ends** | 10 steel, 3 components |
| **Troposcatter set** (after high-power amplifiers) | Large dish | Works **past the horizon, with nothing between** | 60 steel, 8 components, 2 advanced components |

**Links on light** (from 0.194.0; spacer research **laser links**): fit a **laser head** (15 steel, 3 components, 2 advanced components; 60 W) to **both** dishes of a working link.

- **In clear air it runs at up to 10 Gbit/s**, some thirty times the fastest band. The window says **on light**.
- **Rain, snow, fog, blown sand and smoke round a dish stop light.** The link goes back to its own band by itself, and to light again when the air clears. **It is never worse than it was without.**
- **The dishes must truly see each other.** Radio bends a little past the horizon and light does not; the window says **no clear line**.
- **Is it worth it?** For calls and mail, no: the bands carry those already. It is for the pleasure of it, and for whatever a colony sends by the gigabit one day.

**Links past the horizon, by troposcatter:**

1. Fit a **troposcatter set** to a large dish at each end. **Both need one.**
2. Aim them at each other as usual. Where they cannot see each other, the **troposcatter** band is picked by itself.

- **It reaches about 120 world tiles** over flat ground, 130 with towers: five times as far as the same dishes see. Each points just over its horizon, and the air high between them turns a
  little of the beam down. The **link sheet** draws where they meet.
- **Hills weaken it and do not stop it.** Choose open ground in front of each dish.
- **It is slow for microwave**: 1 to 6 Mbit/s. Plenty for calls, mail and a camera.
- **It draws 1,000 W more** at each home, for as long as a link is set to it.
- **A relay post can use one; a relay mast cannot**, as it has not the power.

The links carry calls, [what your own homes send each other](#data-between-your-own-homes-from-01530), satellite mail from [a far ground station](#a-far-ground-station-from-01790), and the picture from [a convoy's road camera](#road-cameras-from-01800).

### Road cameras (from 0.180.0)

**See the road through a convoy's own camera, live, from home.** Select a convoy on the world map and press **Road camera**.

- **You need** a vehicle in the convoy with the **remote control kit** or a [slow-scan console](#the-slow-scan-console). Their own cameras do it; there is nothing more to fit.
- **You see** the country it is in: the hills, the biome's trees and stones, its road or railway (or open water, for a boat), the light of the hour and the weather there. The **headlights** come on at night, and a **town's lamps** show when
  it is the next thing on the way. With the game paused the picture stands still.
- **The picture needs more than speech does: a clear signal, and two channels at once.** So it reaches a little less far. Its ways home (three hops at most, and the microwave links between two places count as one):

  | Way | What it takes |
  | --- | --- |
  | **Straight home** | A powered station with **two channels free**. **Hand-helds worn at home use channels too**, up to five of them to a channel, so a base station with its **second transceiver** has two free only while nobody there is on one. The **radio terminal** has four |
  | **By a relay and microwave** | A relay mast or relay post near the convoy with a **data relay**, joined to a home by [microwave links](#microwave-links-from-01520), and a powered station at that home |
  | **Through relays by radio** (from 0.181.0) | Relay masts or posts with a **data relay**, each within a clear signal of the next. A relay that takes the picture in and sends it on by radio needs channels for both: **a relay post has the four it takes, a relay mast only two** |
  | **By satellite** (from 0.181.0) | A **linear-transponder** or **geostationary** satellite over the convoy, and home or [a far ground station](#a-far-ground-station-from-01790) that hears it too. The first, one-channel satellite carries no picture. A **satellite dome** on the vehicle helps most |

- **The window says which way it comes, or what is missing**, with how many dB short the best place is.
- **A mast can still pass on half a picture by radio**, with **How fast a data link runs** on **Follows the signal**. It is coarser, and needs one channel in and one out.
- **A weak signal makes it coarse and jerky, with blocks missing, before it goes**, with **How fast a data link runs** on **Follows the signal**. On the other choices it is whole or not there.
- **An ambush is easier to get away from** while home sees the road: driving through and turning back are each **10 points likelier**, besides the 10 for a warning by radio. You need not have the window open.
- **At a halt the camera serves as the slow-scan camera kit** for [advice by radio](#advice-by-radio), on a clean line home.
- **Gotcha: while the window is open, the picture holds its channels** (from 0.181.0), and a new call may find the relay or the station full. **Close the window to free them.** To start, it still needs channels that nobody is using.
  **Urgent calls, colonists in a fight and orders to vehicles push it aside.** The convoy's own call goes with the picture and is never shut out by it.
- **Next camera** goes round every convoy that has one. On the world map the way the picture takes is drawn while you watch.
- Not yet tested in game.

### Talking home from a camp or a site (from 0.25.0)

**Fit the dual-band radio** to a vehicle (a voice radio bay every land vehicle has; 12 steel, 2 components, after local radio; about
2 A on the battery). **A colonist's hand-held, VHF or UHF, talks home through it** from anywhere on the same map it reaches, through any
relay, as a real cross-band set does. **Your colonies' maps don't need it**: there, the station serves. **From 0.34.0** colonists there
get the **in touch with home** mood through it, and the vehicle's pane says whom it passes calls home for.

### How well you heard them (from 0.215.0)

Small pictures show the last 15 days of a signal, with now at the right. **Nothing to build and nothing to press.**

| Where | Whose signal |
| --- | --- |
| A station's **Log** tab, under each settlement in reach | The best you heard of that faction, over the ground or by HF |
| The window of the **microwave links**, on each link | That link. Rain shows as a dip |
| **Mail and data**, **Write**, somebody away from home | Their radio, from wherever they were |

- **A column is an hour. The higher, the more signal there was to spare**, in the same colours as the radio's lines on the map.
- **Red at the foot: nothing got through. Empty: nobody listened**, for example because the station had no power.
- **Did the new mast help?** Look for a step up at the day you built it.
- **Hold the mouse over it** for what each hour was, and how much of the time you were in touch.

**When does HF open, really?** The **HF bands** tab has the forecast. With a **beacon monitor** fitted there is a second board right below it: **what your beacon monitors heard**, for the same hours of the day, over the last 15 days.
The brighter a box, the more days a beacon came through at that hour. On the right is each band's best hour.

- It fills as time goes by, from the day you install this version.
- Not yet tested in game.

## Advice by radio

**A more skilled colonist can talk another through their work by radio**: tending, an operation, a repair of one of our vehicles, or
trade talks. Nothing to press: it happens by itself when both are in radio touch.

- **Who gives advice**: a colonist more skilled in the work, with that work **switched on in the Work tab** (Doctor for tending and
  operations, Construction for repairs; anyone not incapable of social work for trade), awake, and not busy with something more
  urgent. They stop and take the call **on a hand-held where they stand**, **in bed** if they are resting there, or **at a radio
  station's desk** if they carry no radio.
- **Who is helped**: a colonist wearing a hand-held in touch with a station, or anyone in a **convoy whose radio reaches home**, or
  (from 0.25.0) a colonist with a hand-held **on a camp, site or ambush map** within reach of a vehicle of yours with the **dual-band
  radio** fitted, when that vehicle reaches home, or (from 0.169.0) one there whose own
  [antenna for the sky](#satellites-on-the-road-from-01690) reaches it.
- **How much**: the carer works as if **half the gap** to the adviser's skill were closed, a little
  slower while every step is spoken. On a weak link it is less, down to about a third of the gap
  ([by the words that get through](#speech-by-the-words-that-get-through-from-01770), from 0.177.0); by Morse, a quarter. A Medicine 3 colonist talked through by a Medicine 16 doctor works as Medicine 9. The carer's
  stat card shows the help.
- **A numbered medical chest** (drug lab, after local radio and medicine production: 20 steel, 15 cloth, 1 medicine), carried, in the
  convoy or kept nearby, closes **a sixth more** for medical advice. It is never used up.
- **A slow-scan camera kit** (machining table, after local radio: 15 steel, 3 components), at hand the same way, sends the adviser a
  picture of the wound or the engine: **a sixth more** for tending, surgery and vehicle repairs, **on a clean link only**. With the
  chest too, both add. A vehicle's [slow-scan console](#the-slow-scan-console) serves as the kit for its convoy, and close by it when parked. So does a [road camera](#road-cameras-from-01800) at a halt, while its picture gets home.
- **Repairs**: a repair that needs more Construction than your mechanic has can be done while someone better talks them through it,
  at home or with the convoy's repair button.
- **On the road and in trade talks**, which have no job of their own, the adviser stays on the radio for a while afterwards: about
  half an hour after a convoy's tend, an hour after a repair or trade.
- **If the call drops** (out of touch, or the adviser called away), the carer carries on alone, at their own skill.
- **Surgery talked through** has its own setting, **Radio advice during surgery**, on by default.
- **The carer learns while talked through**: the skill rises half again as fast during the call, and the adviser gains a little Social.
- **Other factions' doctors and mechanics**: when none of your colonists can help with tending, an operation or a repair of one of our
  vehicles, a doctor or mechanic at another faction's settlement in radio reach may. **Allies help free, once a day**; a **neutral** faction asks **3 goodwill** a call and never takes its
  goodwill below 0; hostile factions and those without radio (tribes, medieval kingdoms) never help. Masts, hilltops and relays bring
  more settlements into reach. A call stays open for an hour after its last use, so a convoy's tends an hour apart cost once. Setting:
  **Other factions' doctors and mechanics give advice by radio**, on by default.

## Who keeps a radio

**Each faction's towns keep a radio that suits them** (Radio Framework 0.77.0). Tribes and medieval towns keep **none**: they never
hear you, help you or overhear you, until you [bring one a radio](#towns-that-change-from-02080). Industrial towns keep a **base station on a 20 m mast** (VHF, UHF and HF). Spacer and more
advanced towns keep a **stronger, quieter set on a 30 m mast**, on every band, so they are heard further away; with Royalty, **the
Empire's** stations are the strongest of all. That is how strong a faction's sets are; **what each town has of them differs** (below). Every call, friend, doctor and neighbour reaches only towns with a radio.

### Each town has its own mix (from 0.199.0)

**One town has only VHF, another HF and no VHF, a harbour marine VHF, a small village perhaps only a receiver, or nothing.** The same town always has the same.

| What decides | How |
| --- | --- |
| **How many live there** | A village of about 180 often has one set. A city of 4,000 has nearly everything, and a stronger set on a taller mast |
| **The land** | In large hills and mountains more have HF and fewer VHF. Only towns by the sea have marine VHF |
| **Neighbours** | A town with nobody within 5 tiles more often has HF |
| **Beliefs** (Ideology) | Those who love machines have more, those who love wild nature less, and those who preach have HF |

**To see it**: select a town on the world map and open its **Radio** tab. It says what kind of town it is and how many live there. Each thing is **heard**, **they have it**, **they have none**, or **not heard yet**.

**It fills in as you go:**

- **By radio**: calls with them, beacons, contests, the research net and their propaganda each show what they were heard on.
- **By being told**: a group that visits your home tells of one town of theirs, and a radio friend may after an hour's chat. Your own caravan or people in a town see all of it.

**What it means for you:**

- **You need what they have.** A town with only HF does not hear your VHF mast, however near it is. A town with no set is reached on foot.
- **Mail and calls by satellite** reach only towns where somebody works satellites. **Fast mail by data radio** needs their fast data.
- **Passive radar** has fewer towns to listen by.

**Gotchas:**

- **A colony from before loses nothing it uses.** Every town you have worked, written to or shared research with keeps its whole set. So do the 3 nearest towns of a faction where you have a radio friend or a regular call.
- **A faction's main town has everything, always.** The Empire's towns are all alike.
- **Settings** (Calling other people, under Other factions): **How much towns' radios differ** (Mixed at first; Alike is as it was before) and **All towns' radios known from the start** (off).
- With **Custom Base Framework**, a town is the kind that mod builds there: a metropolis, a modern village, a vicus.

### What a town remembers (from 0.201.0)

**Every town has a past, and you hear it one thing at a time.** How it began, its first radio, and two to five things from the years your colony has been there. One of them usually says **why the town has the radios it has**.

| Who tells you | When |
| --- | --- |
| **Visitors** at your home | Each group tells of one town of theirs, a near one you know little of |
| **A radio friend** | Now and then, after an hour's chat |
| **Anybody you call** who is not an enemy | About one call in three, at most one story a day |
| **Your own people in the town** | One story a day while they are there. Enemies tell them nothing |

**To read it**: select the town on the world map and open its **Radio** tab. The right side lists the years and what happened, and says whether there is more to hear. Each story is in the station's log as well.

- **Tribes have pasts too**, though most keep no radio. Ask them by having them visit, or go there.
- **Neighbours share their hard years.** If one town tells of a great storm, the next may have lost its mast in it.
- **The day you first talked with a town** is in the list, if you have a QSL card from that day.
- **A colony that began this year** hears only of the time before it.
- **These older stories change nothing in play**, and never make up a war, a death or something your colony did. What happens to a town [from now on](#towns-that-change-from-02080) joins them.

### Towns that change (from 0.208.0)

**Towns fall silent and come back, save up for radios, and change hands. You can help them along, or watch.** It all shows on the town's **Radio** tab, on the world map.

**What happens by itself:**

| What | What it does |
| --- | --- |
| **A storm, or a burnt-out set** | One of their radios is silent. A small village takes about three weeks to put up a mast, a city about four days; a burnt-out set takes half as long |
| **Raiders** | Everything they send on is silent, and some of their savings are gone. Only where an enemy's town is within 40 tiles |
| **A good year for trade** | Their next radio is a good deal nearer |

- **You are told a day or two later**, if your station has heard them on that before, and again when they are back.
- **Nothing is lost for good.** A town you work with is silent for **7 days at most**. One with your joint research or mail under way is never struck.
- **A faction's main town, and the Empire's towns, do not change.**

**How to help a silent town:**

- **Give it something.** A gift pays for the mending first.
- **Talk them through it.** Call their faction: with someone good at **Construction** at home, the call has the choice. An hour on the radio, and they are back within a day.
- **Go there.** With **2 components** in the caravan and someone good at Construction, press the mending button on the town's **Radio** tab. They are back at once, for up to 8 goodwill.

**How a town gets a new radio:**

- **Savings.** The tab says what they save for and how far along they are. **A gift counts for all it is worth**; a twentieth of what you buy and sell there counts too, and half of that for a trade with their faction's visitors at your home. By their own trade alone it takes years.
- **You may say what for.** The button **Gifts are for** on a friendly town's tab. It counts once you have helped.
- **When they buy it**, and your station hears them on it, **they call you first**.
- **Or bring them a set.** Given or sold to a town, by caravan, pods or an airdrop, it is on the air there at once:

| You bring | They have from then on |
| --- | --- |
| A **base station** or a **radio terminal** | VHF and UHF |
| An **HF station** or an **HF manpack** | HF |
| A **satellite manpack** | Satellites, where they have VHF or UHF |

- **Hand-helds bring nothing**: they do not reach out of a town.
- **Tribal and medieval towns too.** Bring one a set, or choose what your gifts are for and give it silver. Then their faction can be called through that town. Silver given with no purpose chosen buys no radio there.

**When a town changes hands** (RimPacts and others let factions take each other's towns):

- **The radios, the people and what you know of the town stay.** Conquerors sometimes take the best radio home, never the last one.
- **The voice you knew** is there as before, or is **careful**, or is gone and a stranger answers. Your first call tells you. A careful voice speaks freely only at night, between 22:00 and 04:00.
- **If the new owners are your enemies** the town will not answer you. But a careful voice may **whisper** to your station at night, for about a year and a half, and what it tells is true.
- **Nothing in this mod takes a town or wipes one off the map.**

**How it went over the years (0.214.0):** below all that, the tab has a strip of time, with now at the right.

| Row | What its marks are |
| --- | --- |
| **Silent** | A bar for as long as something was off the air |
| **Radios** | Sets they bought (blue), had with your help or from you (green), or lost to new owners (red) |
| **Owners**, **From the air** | Who took it over, and what came down on it |
| **From you** | Gifts and mending; a thin stroke for trade |
| **Savings** | A line: up with gifts and trade, down when they buy |

- **Hold the mouse over a mark** for what it was and the day. A row with nothing in it is not there.
- **Only what you know shows.** Find out about a town's radio later, and it stands on the day it came.

**Settings** (Calling other people, under Other factions): **How often towns' radios change by themselves** (Never, Seldom, **Sometimes** at first, Often) and **Follow towns that change hands** (on). With Never, your trade and gifts still count.

### The main station

**Each faction's oldest town is its main station** (from 0.137.0), with a far stronger HF transmitter and antenna than its other towns,
so it is often the one you hear from the other side of the planet. The call menu says when you are calling one. If it falls, their
next oldest town takes over.

## Evenings on the air

**The neighbours, your colonists and visitors keep the colony in touch with the world** (Radio Framework 0.80.0). Nothing to press.

- **The gossip hour**: at **6 pm**, when your stations reach a neighbour, the air opens for an hour with the day's news. Colonists at
  their leisure listen at a radio or on a hand-held. Each neighbour in reach gains **1 goodwill**, at most once a season.
- **Broadcasts**: a colonist with **Artistic or Social 6 or more** may go on the air for the colony from a radio desk between **5 pm and
  10 pm**, for two hours, once a day. Colonists with a hand-held may listen; colonists away in a caravan your stations reach feel **+3**.
- **Your radio friend calls first** now and then, with news. When a friend dies they are first **not heard from** for two days; when
  their people fall, they may **come to join you**.
- **Breaks on the air**: a colonist with a hand-held may rant on the open channel (**-3** for those listening) or call out to nobody;
  sometimes someone answers.
- **Silent key**: when a colonist with a callsign of their own dies, the colony holds a **memorial net** at the next 6 pm: **+4** for
  six days for everyone in touch, at home or away.
- **Word of mouth**: visiting traders, visitors and travellers of any faction, **with a radio or without**, tell you the news they
  carry and warn of a hostile town close by. It all goes in the station's **Log**.
- **Strange signals at night** (from 0.124.0; **needs Anomaly**; the setting of that name, **off**): now and then at **02:00** a colonist
  listening on the radio (at a desk, or awake with a hand-held; nobody is woken for it) hears something that should not be there: a
  **numbers station** on a channel nobody uses; once the monolith has woken, a **voice on an HF band the night has closed**, or **a call
  from a silent key**, a radio operator of yours who died, by name; with a radar watching (from 0.128.0), **a track that should not be
  there** closes on the colony on the scope, and nobody comes. More often as the monolith wakes (3% a night, up to 15%). Mood only:
  **-3** for a day, **-8** for three days for the dead.
- **Campfire radio** (from 0.127.0): a caravan of yours resting at night with a radio and two or more colonists sits round it by the
  campfire: **+3** for the night.
- All of it, word of mouth aside, follows the setting **Colonists talk on the radio by themselves** (on).

## Where the radio cannot reach: word of mouth

**Neighbours with no radio, or out of your stations' reach, still help, more slowly and in person** (Radio Framework 0.81.0). A relay
or repeater that brings a radio town into reach hands it back to the radio, which is quicker and surer.

- **Raids warned of in person**: when no radar or radio warned of a raid, visitors on your map, or a town within 8 tiles your radio
  cannot reach, may have seen the raiders: about **one time in three** they warn you, and the raid comes **half as much later** as a
  radio warning gives. Setting: **Travellers and neighbours warn of raids in person** (on).
- **A runner with a request**: about once a fortnight, a friendly town your radio cannot reach, within **12 tiles**, may send a runner
  asking for your healer or builder. Say yes, then **form a caravan** with a colonist good enough at that skill and send them to the
  town within **ten days**: **12 goodwill** when they arrive. It follows **Neighbours ask for help (by radio, or by runner)** (on).
  If a relay or a better antenna brings the town into reach in that time, you can
  [help them by radio](#help-a-town-by-radio-instead-of-going) instead.
- **Pen friends**: a colonist who gets on well with a visitor from such a faction keeps in touch. Each later caravan or visit of that
  faction brings a **letter** (**+3**) or the **friend in person** (**+5**), with news; and word of their death when it comes.
- **Ask a caravan to send another**: select a colonist, **right-click the trader**, and pick the kind of caravan. The game's own
  terms: an **ally**, a good season, **15 goodwill** (nothing if they [owe you a favour](#favours-owed-to-you)); it comes in about **two days**. Most useful with the comms console set to need
  radio reach.
- **A visiting healer**: select a colonist, **right-click a visitor with Medicine 6 or more**, and ask them to **stay by your doctors**.
  While they stay, they talk a weaker doctor through tending and operations, on another faction's doctor's terms (free for an ally once
  a day, **3 goodwill** a time for a neutral faction, never below 0).

## A radio friend

**A colonist with a radio can make a friend at another faction's settlement and chat with them as recreation.** Nothing to press: a
colonist picks it like any other recreation.

- **What it needs**: a hand-held in touch with a station (in bed too, awake), or a powered station's desk to walk to; and a faction
  that is not hostile and has radio (not tribes or medieval kingdoms), with a settlement your stations reach. Masts, hilltops and
  relays bring more settlements into reach.
- **The friend** is a named person of that faction, the same each time.
- **After each chat** the colonist's mood lifts: **+2** with a new friend, **+4** with a friend (about 10 hours of chats), **+6** with
  a close friend (about 30 hours).
- **A chat of an hour or more** raises the friend's faction's goodwill by **1**, at most **3 times a quadrum** for each faction.
- **If the friend dies or their faction turns hostile**, the colonist mourns them (**-6** for 6 days), and finds a new friend next time.

## Colonists talk on the radio by themselves (from 0.63.0)

**Give colonists hand-helds and they talk to each other on the radio without being told.** Nothing to press. The setting **Colonists
talk on the radio by themselves** (on by default) switches it all off.

- **Chats across the map**: a colonist in touch now and then calls another who is out of earshot, someone they like. **Working alone**
  (mining at the edge, hunting, a long haul) they call about **every three hours**; with others near, about every twelve. Both get the
  game's usual chit-chat mood, and the chat shows in the social log. **On a weak link a chat can be misheard** and taken as a slight.
- **The evening call**: between **19:00 and 21:00**, someone at home calls their **partner, family or a friend who is away in a caravan**,
  once a day, from a hand-held or a station's desk. Through, both are cheered (**+4** for a partner, **+3** family, **+2** a friend).
  If the caravan has a radio but is out of reach, or the desk has no free channel, the caller **couldn't get through** (**-2**). Masts,
  relays and repeaters keep a caravan in reach.
- **Company through the night**: a colonist in bed who should rest, or one working alone at night, is kept company on the radio by
  whoever likes them best and is awake, or by their radio friend (**+3**; the one keeping company likes them a little more).
- **The station's Log** lists the evening calls and the nights' company. **Its inspect text names who is on the air.**
- **The station's lamp and waterfall now show real talk**: a colonist's hand-held lights them only while they are really talking.
- **The guard net**: when you draft colonists, their hand-helds go on a channel of their own that takes priority over chatter, so a
  full station never cuts off a fight.

## Calls on the go (from 0.135.0)

**A colonist with a hand-held in touch talks on the radio while they go on working**, as people do with a real hand-held, even mid-job.
Only a colonist with no hand-held in touch still walks to a desk.

- **By themselves**: evening calls, neighbours' calls, advice by radio and radio-school lessons now run **beside** whatever the
  colonist is doing. Advising and teaching need **close attention**: while one lasts the colonist has **split attention** (shown in
  their health tab) and works **about 15% slower**. Chats, evening calls and neighbours' calls cost nothing.
- **Radio calls button**: select a colonist with a hand-held for every call they can make from where they stand: **call a faction**,
  **go on the air for the colony**, **work the contest**, **call the expedition**, and **send a picture**. Each line says **through**
  which station it goes, or why it cannot. While a call is on, the button offers to **hang up**. Working the contest needs close
  attention too.
- **Which station carries a call**: the station the hand-held reaches, or **another station in the same room** (a shack's radios are
  wired together). So an **HF station in the same room as your VHF base station** lets a hand-held work HF contests and expeditions, and
  a station with the **digital interface** lets it send pictures. That station needs a free channel for a faction call or a broadcast.
- **Stations in different rooms** (from 0.141.0): fit the **cross-band link** (select the radio desk or the radio terminal, **Upgrades**; 15
  steel, 2 components) to the station your hand-helds reach. It passes their calls to **every station of yours on the map**.
- **At a camp or a site** (from 0.141.0): a colonist whose hand-held reaches home only through a vehicle's **dual-band radio** can **call a
  faction** or **go on the air for the colony**, through the station at home the vehicle reaches. What they ask for goes to that colony.
  Contests, expeditions and pictures still need a station on their own map.
- **Pictures need the slow-scan camera kit at hand** (in the colonist's pack or close by).
- **Still at the desk**: tuning a station up, the logbook, printing pictures, the radar scope, bouncing off orbit, the vehicle console,
  and a guest's call home.
- **Not yet**: colonists **riding in a vehicle** are not on the radio yet.

## Trading by radio (from 0.136)

**A truck or aircraft with nobody aboard can trade at a friendly town while a colonist haggles over the radio.** Set a supply run's town stop
(or a crewless aircraft round's) to **trade by radio**. Needs Vehicle Framework and D'thorga Framework's supply runs or rounds.

- **Who is called**: the colonist with the best trade price who can talk and hear, and whose radio **reaches the town's radio or the
  vehicle's** (through relays): at a station on **any of your maps**, or in a **caravan** with a radio, who is on the line at once.
- **On a hand-held there is no walk** (from 0.146.0): if the colonist's hand-held reaches a station, straight or through repeaters, and that station can reach the
  town or the vehicle and has a channel free, they take the call where they are and go on working. Its **Radio calls** button hangs up.
- Towns whose faction keeps no radio can still trade through the vehicle's own set.
- **They drop ordinary work** to go, as a doctor does for a patient, but **never sleep, food, a fight or the draft**. Too tired or hungry
  on the line, they leave, and the next best is called.
- **A letter says they are on the line**; its **Trade by radio** button opens the game's own trade window, for as long as the vehicle
  waits. What you sell comes out of the vehicle; what you buy goes into it, and **what does not fit waits in a depot at the town**.
  **People and animals are not traded this way.**
- **Call a town yourself** (from 0.140.0): select **any vehicle convoy standing at a friendly town** on the world map and press **Call**, with the
  town's name. Someone is called the same way, and the button becomes **Trade by radio** once they are on the line. It works with nobody
  aboard, on a supply run or not. With people aboard, the game's own Trade button is there too.
- **One colonist speaks for every convoy of yours at that town.** They hold a call for **a game day**, and let the line go **an hour after
  the last thing done over it**. **End the call** lets them go at once.
- **On the line they can also ask the townsfolk for help** with your vehicles there:
  [help from a friendly town](vehicles-on-the-road.md#help-from-a-friendly-town).
- **Nobody reaches, or nobody is free**: the vehicle goes on after its wait and says why. A **relay** or a better aerial is the first
  answer to reach.
- **Sending a vehicle on its way** works the same (from 0.146.0): right-click a place for a truck with nobody aboard, and anyone free who reaches it by radio sends it.
  **One without a route kit is driven by radio until it arrives** (from 0.148.0), by someone who does **Remote operation** work, at a station or beside a [slow-scan console](#the-slow-scan-console) in a convoy.
  More in [sending a truck with nobody aboard](vehicles-on-the-road.md#sending-a-truck-with-nobody-aboard).
- **Setting**: **Colonists trade for and send crewless vehicles by radio** (on by default; the network's calls in the radio's settings). Off,
  those stops only wait, and a truck with nobody aboard sets off by itself only with a route kit and in reach of home.

## Radio watch and standing orders (from 0.73.0)

**A call from outside is heard only while someone is listening.** That is someone at a station's desk, or an awake colonist, not
drafted, whose hand-held is in touch (through repeaters, relays or a vehicle's radio too). A call nobody hears is **missed**: the
station's Log says so, and a neighbour tries once more about three hours later. A neighbour asking for help is such a call, and from
0.74.0 so is an ally's raid warning: missed, the raid comes unannounced.

- **The station's pane says who is listening**, or that calls will be missed.
- **The trade net** (from 0.122.0): every evening at 18:00, the settlements your stations reach call out **what they have plenty of**
  (their three costliest goods for trade) and **what they are short of** (everyday goods their traders deal in and have none of:
  medicine, components, steel, chemfuel and the like). Whoever is listening logs it: one line a settlement in the station's **Log**
  tab, and a quiet message. Plan a caravan by it, or let the trader order call the right faction. Nobody listening, it goes by.
- **Radio watch** is a new work, near the end of the work list. A colonist with it ticked sits at a station's desk and listens while
  nobody else is, an hour at a time, and leaves when someone else is listening or a vehicle needs the console. **From 0.126.0 it is
  ticked for everyone** who can do it, once, at the lowest priority (the setting **Everyone keeps radio and radar watch**, on), so
  whoever has nothing better to do keeps the desk. Untick anyone in the Work tab and it stays unticked. **At night a night owl** with the
  work takes the watch over others.
- **Listening to the region** (from 0.131.0; rides on **Neighbours ask for help**): about every 6 days, whoever is listening overhears
  other people's business. A friendly settlement in reach calling its friends for help becomes a request like a runner's (bring someone
  good enough as a caravan within 10 days, or [talk them through it by radio](#help-a-town-by-radio-instead-of-going), for goodwill); a trader caravan setting out from a settlement in reach can be asked to **come
  here instead, for nothing**.
- **Found radios** (from 0.131.0): about one map in four with ruins on it holds an old, battered hand-held by a wall (forbidden at first).
  Whoever of yours first takes it up reads its last log: a quest to an item stash, as the game's own.
- **Tinkering** (from 0.130.0): a colonist with a callsign of their own who can craft sometimes spends their recreation tuning a
  station up: **+1 dB at every antenna for three days**, shown in the station's pane. Radio tinkering is a recreation of its own.
- **Keeping the logbook** (from 0.130.0): while the QSL bureau holds cards or certificates, a colonist with **Radio watch** spends half an
  hour at a desk on the logbook. With it kept, and no visitors for three days, **the bureau posts what it holds by drop pod**.
- **The morning band report** (from 0.127.0): at **07:00**, on a map with an HF station, whoever is listening logs the day's HF
  outlook in plain words: each band open (how far, which way) or closed. In the station's **Log**, with a quiet message.
- **The selective call** is a cheap upgrade for the base station or the terminal (5 steel, 1 component). With it, a call nobody hears
  rings and **wakes the colonist asleep with Radio watch highest in their work**, who wakes with the game's "disturbed sleep".
- **The subpersona operator** (from 0.194.0; spacer research **subpersona operators**; 10 steel, 4 components, 3 advanced components; 60 W) keeps the watch by itself, on any station. **No call is missed, and nobody need sit there.**
  - Routine calls, the trade net and the band report it takes by itself. The **Log** says who it left word for. Nobody is woken.
  - **It wakes somebody for raiders, other danger on its way, and a colonist calling for help**, and only when nobody is up.
  - In a fight somebody still goes to the desk, and you can always send someone.
  - **What takes a person still takes one**: chats, pictures, strange signals, ships' talk and digital contacts wait for somebody who listens.
- **Standing orders**: a button on each station opens a list of what whoever is listening may do without asking you. An order ticked
  on any working station of the colony counts, and the Log says who carried it out.
  - **Answer neighbours who ask for help** (on): your best doctor or mechanic goes on the radio at once, as if you had said yes, with
    a message in place of the letter.
  - **Ask an allied trader in when there is silver to spend** (off): once a day in the morning, if the colony has at least the silver
    you set (2,000 to start), the one listening asks an ally in reach to send a trader. Each request costs goodwill, as asking by radio
    does (it never spends a favour owed to you), and a hostile settlement listening may ambush the caravan. From 0.122.0 it asks a faction heard on that day's trade net first.
  - **Send help to a call for help** and **Pass sightings to everyone** (both on, from 0.76.0): see below.

## Calls for help and sightings (from 0.76.0)

**A radio can save a colonist working alone.** Two settings in the mod's settings, **Colonists go to a call for help** and **Colonists
take cover on a sighting**, both on, and the matching standing orders on a station, both ticked, decide what the colony does by itself.

- **A call for help**: a colonist with a hand-held in touch, with nobody else within about 12 cells, who is **downed**, **bleeding
  badly** or **under attack**, calls for help. It needs someone listening, like any call. Heard, you get a message, and for someone
  downed or bleeding **the nearest colonist who can doctor puts their work aside** to carry them to a bed or tend them. Nobody is sent
  to someone only under attack: that fight is yours.
- **A sighting**: a colonist with a hand-held who sees raiders or manhunting animals arrive, within about 40 cells, calls it in: how
  many, who, and which side of the map. Everyone in touch who **does not fight** (cannot do violence, or carries no weapon) and is
  outdoors goes into the nearest room indoors for about an hour, or until the threat is gone. The game's own raid letter still comes.
- **Someone passes it on** (from 0.120.0): a colonist whose own hand-held can't reach home (no station hears it, no cross-band
  vehicle takes it) is still heard if a colonist in touch is near enough to hear them radio to radio. That colonist stops a moment, takes
  the call down and passes it on: a call for help one moment later, a sighting at once. Over a faint link it may come through garbled:
  who called, but not what about (nobody is sent by themselves then; the message points at them) or not which side. Only urgent calls
  are passed on this way, and only by one person. A repeater or a vehicle with cross-band does it better.
- **Net control in a fight** (from 0.129.0): while hostiles are on the map, a colonist with **Radio watch** sits at a station's desk
  even if others are listening on hand-helds. With net control there, a group already reported is called again when it moves to another
  side, and a call passed on by a colonist goes through at once.
- **Spotters when the radar is blind** (from 0.129.0): with no working radar on the map, a colonist **drafted and standing still
  outdoors** with a hand-held in touch sees threats twice as far (about 80 cells) for a sighting.
- **Weather on the net** (from 0.129.0; rides on **Neighbours and strangers call ahead**): when a flashstorm, toxic fallout, volcanic
  winter or noxious haze begins, whoever is listening calls it on the net, and everyone in touch who is outdoors and free goes in.
- **Urgent calls go first**: on a station whose channels are all taken, a call for help or a sighting takes one from colonists
  chatting. If every channel holds something it cannot cut off (orders to vehicles, the guard net), it waits, and the Log says so.
- **A radio for the sick** (from 0.127.0): a colonist resting in bed for their health with no hand-held of their own is brought one from
  storage by a colonist with **Doctor** work, into their pack, so they have company through the night and can call for help from bed.
- **The Elmer** (from 0.127.0): someone new to the air who talks with a colonist who already has a callsign learns **twice as fast**
  towards their own, with a little Social; the mentor is glad of it (+2).
- **Radio hogs** (from 0.127.0): an **abrasive** colonist's chats run half as long again; a colonist in touch who finds every channel
  taken while one chats thinks less of them (-3 opinion).
- **A callsign of their own**: at about 12 hours on the air (chats, calls, company at night) a colonist goes by a callsign, shown
  beside their name in the radio's messages, its Log and a station's pane. A practised voice is misheard less on a faint link; an
  **abrasive** colonist sometimes sours a clear chat, and a **kind** one smooths a chat over.
- **Carry radio**: the **Assign** tab has a **Carry radio** column beside **Carry**. Set a colonist to **1** and they fetch a hand-held
  off the shelf into their pack, as they fetch medicine to carry; it works as a worn one and goes with them in a caravan. They keep it
  when home.

## The network: the roll call, calls ahead, the road channel and loads (from 0.82.0)

**Keep someone on Radio watch** and the radio tells you where everyone is and what is coming. Each piece has its own setting, all on.

- **The roll call** (**A roll call twice a day**): at **08:00 and 20:00** the colonist on watch calls your caravans. Each one that answers
  gives its position for the station's Log ("near Amber Anchorage, 14 tiles north-east of home: all well") and its people feel **checked
  in with home**. A caravan **with a radio** that does not answer, or one heard before that no longer is, brings up a **Not heard from**
  alert with each colonist's last report and how long ago. A relay or a repeater on the way brings them back. Allies in reach check in
  at the same time; **with nobody on watch there is no roll call, and an ally due a check-in loses 1 goodwill**. A caravan's reach home
  needs **Vehicle Framework**, as the evening call does.
- **Calls ahead** (**Neighbours and strangers call ahead**): a neighbour in reach, not hostile, warns of a **cold snap, heat wave, toxic
  fallout, volcanic winter or flashstorm** about **2 hours** before it comes, an hour sooner for each further neighbour, up to 6. A
  **solar flare** is warned of the same way, or with no neighbour by your own **HF station** hearing a space weather bulletin. A **stranger**
  coming to the colony (a wanderer, a transport pod, the man in black) calls an hour first. The event is only later, never different.
- **Raiders overheard** (**Raiders' radios can be overheard**): raiders from a faction that keeps radios (industrial or later) talk as
  they come. With someone on watch and a station that hears them a few tiles out, the raid is **held about two hours** with a letter: on a
  good line how many and from which side, on a poor one only that something is coming. **Your own jammer deafens you too.** Raiders
  dropping from orbit are left to radar; tribes carry no radios.
- **The road channel** (from 0.83.0; needs Vehicle Framework): a convoy with a radio hears other travellers within about **3 tiles**, a
  caravan or town of a faction that keeps radios and is not hostile. When home is out of reach, one heard **warns of an ambush ahead**,
  as home would, and the ambush choice names who warned.
- **A call for a load** (from 0.83.0, **Colonists call a loop vehicle for a load**; needs Vehicle Framework): a colonist with a hand-held,
  at least **60 cells** from a loop vehicle's drop-off with **4 or more loose stacks** around them that the vehicle gathers, calls the
  nearest loop vehicle with a **loading grab**. Once done at its stop it drives over, lifts what it gathers there, and goes back to its
  loop; its inspect line says who called it. At most once a day each colonist.
- **Guests call home** (from 0.123.0): at **19:00** a guest of your colony from a faction that keeps radios and is in reach walks to a
  free station desk and calls home for about ten minutes, one guest a faction each day. Their faction gives **1** goodwill and the guest
  is glad of it (a good mood for a day). Nothing to set; it needs a free seat and channel at a desk.
- **Prisoners can call their people** (from 0.123.0; the setting of that name, **off**): a prisoner from a hostile faction who gets hold
  of a hand-held (**still wearing one from their capture**, or one left loose in their room) calls for rescue, once. It goes only the way
  real radio would: their set must reach one of your stations **with the repeater upgrade**, and that repeater, through your relays, a
  settlement of theirs. Then their people come for them, after the travel time from that settlement (six hours at least). **If someone
  is listening** on the radio then, a letter warns you; if not, they simply come. Take hand-helds off prisoners and keep none in their
  room.

## School of the Air

- **A child who wants to radio-talk** (the game's own learning) and has no comms console to use goes to radio school at one of our stations instead (from 0.54.0).

**Children can learn by radio** (needs Biotech). After the microelectronics research, a child may choose **radio school**: at a radio
station's desk, or anywhere with a hand-held in touch with a station.

- **With nobody to teach**, it fills their learning, as the game's radio talking at a comms console does.
- **With a teacher in radio touch** it is a lesson: an adult **assigned to childcare**, on the map with a hand-held or at a desk, or
  **away in a convoy whose radio reaches home**. The child learns one of the teacher's best skills, at three quarters of a lesson at a
  school desk; the teacher gains Social. A parent is asked first.

## Neighbours ask for yours

**Now and then, about once a fortnight, a friendly neighbour asks by radio for your best doctor or mechanic for an hour.** Only a
faction that is not hostile and has radio, with a settlement your stations reach, asks; and only for a colonist with Medicine or
Construction **6 or more**, free and in radio touch.

- **Yes**: the colonist goes to the radio for an hour (a hand-held, or a station's desk), gains a little of that skill and Social, and
  the faction's goodwill rises by **5** once the hour is done.
- **If the one they asked for is busy** when you open the letter, the button offers the **best person who is free** instead (from 0.166.0).
  It is greyed out only when nobody good enough is free.
- **No** costs nothing. A letter left unanswered goes after 6 hours.
- Setting: **Neighbours ask for help by radio**, on by default.
- **The regional net** (from 0.121.0): when your stations reach two neighbours who cannot hear each other, now and then (about every 8
  days) one asks you to **pass a message on** to the other: a call for help, a trade request, news. Yes sends your colonist best with
  people to the radio for half an hour; both factions give **2** goodwill when it is done, and think a little better of each other. The
  standing order **Answer neighbours** says yes by itself. A station between two neighbours makes a good hub.

### Help a town by radio instead of going

When a town's healer or builder is gone and they ask for someone to come, the letter has **three answers** (from 0.159.0):

| Answer | What it costs | What it earns |
| --- | --- | --- |
| **Tell them we will come** | A colonist away for days, as a caravan or by vehicle, within **10 days** | **12 goodwill** when they arrive |
| **Have ... talk them through it by radio** | About an hour of your best free colonist at that skill, on a hand-held or at a desk | **5 goodwill**, and a little of the skill |
| **We cannot spare anyone** | Nothing | Nothing |

- **After the radio you can still go**, for the other **7 goodwill**. The two together never earn more than going.
- **Said you would come, and cannot?** Call that faction by radio: the call offers to talk them through it, until the ten days are up.
- **The radio answer is greyed out** when none of your stations can talk with them, or nobody good enough is free. It says which.
- **A call cut short earns nothing**, but costs nothing either: call them again.

### Favours owed to you

**A faction at 100 goodwill cannot think better of you, so it owes you instead** (from 0.159.0). Goodwill you earn by helping them that has
no room is remembered, and **every 12 is one favour: a trader caravan for nothing, or up to 12 goodwill off what they send you**.

- **What counts**: going to a town that asked, an hour on the radio for a neighbour, messages passed on, and (from 0.160.0) a
  [research project](#research-together-with-a-town-from-01600) finished together, and (from 0.166.0)
  a [contract](vehicles-on-the-road.md#contracts-from-settlements) done with your vehicles. One journey or contract at 100 goodwill earns
  a whole favour; hours on the radio add up to one. Chats and check-ins do not count.
- **To use it**: call them by radio and ask for a trader caravan, which says **free, as a favour**; or ask a visiting trader, where your
  radio cannot reach the faction. They must still be an ally, and the usual wait between caravans stands.
- **For supplies or help with a breakdown** (from 0.204.0): on a radio call each offer has a second line, **as a favour they owe us**.
- **At most 3** are owed at once. The **comms console** does not know of favours and still charges goodwill.
- **A poor line that garbles the request** leaves the favour owed. A caravan ambushed on its way is gone, and the favour with it.

## Station batteries and solar

**Fit a battery to a station so it keeps working through a power cut.** Select the radio desk, the terminal or the HF station and press
**Upgrades**:

| Upgrade | Through a power cut | Its catch |
| --- | --- | --- |
| **Lead-acid station battery** | About 7.5 hours on the HF station, 10 on the desk; cuts out at half its charge | Drawn deep or left run down it wears; **run down in a freezing room it freezes and cracks** |
| **Lithium station battery** (after Microelectronics) | About 13.5 hours on HF, down to a tenth | **Takes no charge in a room below 0 °C** |
| **Station solar panel** (after Solar panels) | Charges the battery by day with no power line at all | Needs a battery; does nothing alone |
| **Radioisotope cell** (after Fabrication, from 0.186.0) | 70 watts day and night, for good: **a radio desk needs nothing else, ever** | Dear: 15 plasteel, 40 uranium and 2 components (7 plutonium instead of the uranium with Dubs Rimatomics). It warms its room, summer too. **A blast that wrecks the station can crack it**, rarely, and leave [radioactive dust](getting-started.md#radioisotope-generators) |

- The battery charges from the grid while the power is on: the grid shows a little more draw until it is nearly full.
- Messages say when the station goes onto its battery (with the hours left), runs low, cuts out, starts to freeze, cracks or wears.
  The station's inspect line shows the charge.
- **A station with a battery and a solar panel needs no generator**, so a repeater at a far outpost keeps passing calls on through
  the night. Two settings, both on, switch off the lead-acid battery's wear and freezing.
- **The cell alone is too little for the HF station (80 watts) and the terminal (150)**, so give those a battery as well. An HF station that
  only listens then lasts about 4.5 days of power cut on the lithium battery, or 2.5 on the lead-acid.
- **A battery that has cut out waits for some charge before it starts the station again**, so the station does not come and go.

## HF radio

**Research HF radio, build an HF station, and run coax to a dipole outside.** HF (all nine amateur bands from 160 m to 10 m, single-sideband
voice) is the long-distance radio: along the ground a tile or two, and **round the world by the sky when a band is open**:

- **A dipole for each band**, turned as you place it:

  | Band | Flat (best signal) | Inverted V (one mast, a decibel less) | Shortened (coils, several decibels less) |
  | --- | --- | --- | --- |
  | **160 m**, the top band | 80 cells | 57 cells | 27 cells |
  | **80 m**, the night band | 41 cells | 29 cells | 14 cells |
  | **40 m** | 21 cells | 14 cells | 6 cells |
  | **30 m**, the quiet band | 14 cells | 10 cells | none |
  | **20 m**, the day band | 11 cells | 7 cells | 4 cells |
  | **17 m**, day, far | 8 cells | 6 cells | none: already short |
  | **15 m**, busy sun | 7 cells | 5 cells | none: already short |
  | **12 m**, busy sun | 6 cells | 4 cells | none: already short |
  | **10 m**, busy sun | 5 cells | 4 cells | none: already short |

- **A beam for the far calls**: the **Yagi beam** (an 18 m tower; 20, 17, 15, 12 and 10 m) is about five times as strong as a dipole
  where it points, and weak to the sides and behind. **Its rotator turns it for you**: to the colony's latest far call (a town you call,
  a caravan answering the roll call), or, by its button, to the weakest call, or sweeping slowly round while nothing is on. One
  direction at a time: a caravan the other way may be lost while it points elsewhere. **When you call a faction the beam turns to
  them first** (from 0.137.0), up to about half a minute at normal speed, and the colonist waits for it. **Before 0.136.3 a fault kept
  every beam pointing north.**
- **One antenna for every band**: the **trap vertical** (1 cell, upright on its radials; every band from 80 m up) reaches along the
  ground as only an upright antenna can and throws its signal low for far places; the **long wire** (15 cells, its own tuner at the near end) is cheap and works
  every band, a few decibels below a dipole. **The HF station's inspect text shows each antenna's SWR** by band: matched, matched by the
  set's tuner (a little more lost in the cable), matched at the antenna, or beyond the tuner, when power comes back and is lost.
- **Fan wires** (a flat dipole's or inverted V's Upgrades button, on every band from 80 m to 12 m) hang more wires from the same feed, so one
  antenna works every higher band, each a little weaker than a dipole of its own. From 0.167.0 they are no longer offered on 160 m; one that has them keeps them.
- **15 m and 10 m follow the sun's cycle**: open far by day for years when the sun is busy, shut most of the quiet years. The HF
  bands tab shows which.
- **160 m, the top band**, is the lowest: by day the sky swallows it, but along the ground from an upright antenna it reaches
  furthest of all; by night it covers the region round you, and far away in the long nights of winter. It is noisy, and its
  dipoles are huge, so its own upright antenna is the **inverted L** (30 cells: a wire up a mast and across to a second one, a tuner
  at its foot; 160 m and 80 m). The manpack's whip is far too short for it; vehicle sets work it, weakly.
- **The narrow bands between them (30 m, 17 m and 12 m)** behave like their neighbours: 30 m sits between 40 m and 20 m and is
  rarely shut; 17 m stays open for far places a little longer than 15 m as the sun quietens; 12 m is a busy sun's band. The trap
  vertical works them only through the station's tuner, a little weaker than on its own bands. By custom 30 m is kept for Morse and
  digital modes; the game leaves that to you.
- **The manpack radio** is worn like a hand-held: twenty watts and a tall whip, every band from 160 m to 10 m. Its whip is short for HF:
  fair on 10 m to 20 m, weak on 40 m, very weak on 80 m and barely there on 160 m.
- **Along the ground HF reaches a tile or two from an upright whip** (a tile is about 30 km for HF), much further over the sea, and
  little from a flat dipole, whose strength is the sky. A caravan with a manpack near home stays in touch with an HF station that
  has an upright antenna, or with another manpack.
- **By the sky**: 40 m reaches the region round you by day and far by night; 20 m reaches far by day and skips over places close
  in. A path opens and shuts as the hours turn. **The HF bands tab** on the HF station shows it:
  - **The board**: each band against each distance, now. **Filled: speech gets through. Outlined: only Morse. Dark: shut.** Brighter means open on
    more days. A grey band name means this station has no antenna for that band.
  - **The day**: click a distance at the top of the board to see when each band is open that far, hour by hour, with the hours at the right.
  - **It is worked out for 100 W and a plain dipole at both ends** (from 0.147.0). Higher or bigger antennas reach further.
  - The world map shows a rose round the colony, in the same colours: how far each band reaches in each direction this hour.
- **Two pictures on the world map**, each switched on in the radio's mod settings: **the grey line** (day meets night; HF often
  opens along it at dawn and dusk) and **skip zones** (a ring for each band where the sky brings it back down this hour).
- **Solar flares**: your radio stations keep working through a flare, but HF by the sky is blacked out on the sunlit side of the
  planet until it passes; a letter says so. HF along the ground, the night side, VHF and hand-helds carry on.
- **Height matters, and what it does depends on the band.** On the short bands a low dipole throws its signal upward, for the region round you, and a high one throws it low, for far
  places. **On 160 m and 80 m even a tower is low, so every metre helps near and far.** A dipole comes on 10 m guyed poles (8 m for the V and the shortened one).
- **Select an antenna and press Upgrades to see what suits it** (from 0.167.0): each upgrade is drawn on it as it will stand, with what it would do by the sky for places 5, 30 and 80
  tiles away.

  | Upgrade | Fits | What it does | Cost |
  | --- | --- | --- | --- |
  | **Telescopic mast** (15 m) | Every dipole, the inverted L, the long wire's far end | Higher, cheap and quick | 30 steel; 60 for two masts |
  | **Lattice tower** (25 m) | Every dipole, the inverted L | Higher still, dear and slow | 200 steel, 2 components; twice that for two |
  | **Upright feed** | 160 m and 80 m dipoles, flat and V | The feed line becomes the antenna: low and far by night, better along the ground, and it hears more of the colony's noise. **A switch on the antenna changes it back** for the region close by; fan wires work only then | 30 steel, 2 components |
  | **Reflector wires** | 160 m and 80 m dipoles, flat and V | Stronger for the region close by: a little over wet ground, more over dry. They do nothing while it is fed as an upright | 40 steel |
  | **Capacity hats** | The four shortened dipoles | Less signal lost in its coils, on its band | 10 steel |
  | **Superconducting coils** (from 0.194.0; spacer research **superconducting radio**) | The four shortened dipoles | As good as a full-size dipole, in half the room. **Hats then add nothing.** Draws 80 W up the coax | 20 steel, 10 gold, 2 advanced components |
  | **Full radial field** | Trap vertical, inverted L | Stronger on every band: an upright antenna works against the ground | 40 steel |
  | **Counterpoise wires** | Long wire | Stronger on every band | 15 steel |
  | **Taller tower** (27 m) | Yagi beam | Lower and further | 120 steel, 1 component |
  | **Longer boom** (five elements) | Yagi beam | Stronger where it points, narrower, and quieter behind | 80 steel, 2 components |
  | **Fan wires** | Flat and V dipoles, 80 m to 12 m | One antenna for the higher bands too | 5 to 30 steel |

- **Settlements answer on HF, anywhere on the planet** (from 0.137.0; before, only within 3,000 km), while a band is open: calls,
  advice, radio friends, neighbours' news and requests. Some of what you hear will be about places too far to help. A setting makes
  the comms console call only the factions your radio reaches (off by default).
- **Roughly, with 100 W and a beam**: a town 500 to 3,000 km away most of the day; 4,000 to 8,000 km only at good hours, and better
  when the sun is busy. **Morse reaches much further than speech** ([below](#morse)).
- **Select the HF station and press Upgrades** to fit:

  | Upgrade | What it does | Cost |
  | --- | --- | --- |
  | **Morse key** | Keeps a convoy with a manpack in touch by Morse, far beyond voice ([Morse](#morse)) | 8 steel, 1 component |
  | **Second transceiver** | Two channels instead of one, so it serves twice as many radios at once | 20 steel, 2 components |
  | **ALE controller** | A call nobody hears wakes the colonist on call, as the selective call does on the desk | 10 steel, 2 components |
  | **Noise blanker** | The colony's own machines' **clicks** (engines, motors, thermostats) almost silenced at its receiver; no help against a steady hiss (solar panels, lamps) or computers' whistles. It fits every station | 5 steel, 1 component |
  | **Speech processor** (0.186.0) | Your **speech** is easier to follow at the far end, as if you sent with twice the power. Nothing for Morse or digital | 5 steel, 1 component |
  | **Diversity reception** (0.186.0, after the second transceiver) | Hears the same band on **two antennas at once**, so one fills in as the other fades: 3 dB easier to hear. **It needs two antennas that both work that band**; the station's pane says which do | 10 steel, 2 components |
  | **Harmonic filter** (0.186.0, after linear amplifiers) | Your strong signals no longer spoil nearby television. **With an amplifier, fit it on the amplifier instead**, on each one | 10 steel, 1 component |

  **No receive preamplifier on HF**: the sky's own hiss is far louder than any receiver's, so it would gain nothing. HF's channels are
  3 kHz wide, not VHF's 25 kHz. With "Show the waterfall on the radio desk" on, the HF station has a **Waterfall** tab too.

### HF in a vehicle (from 0.90.0)

**Fit an HF set and an HF antenna** to a vehicle: the set goes in its **HF radio bay**, the antenna on its **HF antenna mount**
(Fittings tab; every powered land vehicle, boat and aircraft has both). **A set with no antenna does nothing**, and the vehicle's
inspect text says so. You need an **HF station at home** with an antenna on a band the two share.

| HF set | What it does | Cost | Needs |
| --- | --- | --- | --- |
| **HF rack set** | Voice. No tuner, no Morse key of its own. 25 kg of your cargo room | 60 steel, 8 components | HF radio research |
| **HF mobile set** | Voice, a tuner inside, a Morse key in its side. 5 kg | 30 steel, 10 plasteel, 14 components | HF radio research |
| **HF compact all-mode set** | Voice, tuner, Morse key, digital, a noise blanker, and it works with nobody aboard. 2 kg | 20 plasteel, 8 gold, 10 components, 4 advanced components | Software radio research |

| Antenna | How good | Cost |
| --- | --- | --- |
| **HF whip** | Poor: fair on 10 m and 15 m, very weak on 80 m. Works on the move | 15 steel, 1 component |
| **Motorised HF whip** | Clearly better on every band, and needs no tuner. Works on the move | 25 steel, 5 plasteel, 6 components |
| **HF halt wire** | The best, **but only while the vehicle stands still**; it wants a tuner. It reaches home by the sky, not along the ground | 20 steel, 10 cloth, 1 component |
| **HF wire aerial** (aircraft only) | Poor, always up | 10 steel, 2 components |

- **The convoy tries its ordinary radio first.** When that finds no way home, the HF set tries: by voice (also where the ordinary radio's
  line is not clean, and then the better one carries the call), then by Morse
  (the mobile or compact set, or a rack set with the vehicle's **Morse key** fitting, to a home station with a key), then by digital
  (the compact set, to a home station with the digital interface). The convoy's radio button names the band.
- **Someone in the convoy must be able to talk**, unless the set is the compact one.
- **A tuner matters**: behind the rack set, a whip loses a little and the halt wire a great deal.
- **On the move the engine drowns weak signals a little** (the compact set's noise blanker cures it). Halting helps twice with
  the halt wire.
- **From a camp or site**: a colonist's hand-held still talks to the vehicle's **dual-band radio**; where that radio cannot reach
  home, the vehicle's HF set passes the call on. **Someone must sit in the vehicle** for that, unless the set is the compact one.
- **Call another faction from the road** (from 0.92.0): select the convoy on the world map and press **Call a faction**. It lists
  the settlements the convoy's radios reach now (its ordinary radio through any relay, or a vehicle's HF set); the convoy's best
  talker makes the call. **A check-in** is the convoy's own, **a first call earns a QSL card worked from the road**, and **a trader
  or help you ask for goes to your nearest colony**, and so does an **allied supply drop**; **help with a breakdown goes to whatever is stuck**, the convoy itself too. Where no voice reaches a town, a convoy with the **compact set** still gets a request or a check-in through by **digital** (from 0.95.0).
- **A parked vehicle is a small radio station** (from 0.139.0). With an HF set, a **dual-band radio**, an aircraft's **aviation radio** or a boat's **marine radio** (these two from 0.196.1; few towns have their bands), on any map, home included:
  **people aboard** use its **Call a faction** button; or **select a colonist and right-click the vehicle** to send them to its radio. It runs
  on the vehicle's battery, so **keep one such truck for a power cut**. **Park it away from machinery**: its noise drowns weak signals.
  From home it calls hostile factions too. Regular calls still need a station. **Greyed out, saying its radio is gone?** The radio was lost with its
  bay, or taken off: fit one on the Fittings tab.
- **Another faction's doctor or mechanic** is reached through the HF set too, where the ordinary radio finds none.
- **An aircraft works its HF set in flight too** (from 0.95.0), beside its other radios: home, advice and calls to other factions
  ([talking to aircraft](#talking-to-aircraft)). Not yet tested in game.

## Digital messages

**When neither voice nor Morse gets through, digital may.** Fit the **digital interface** (Upgrades) to the HF station or the radio
terminal; the radio desk needs the **all-mode transceiver** first.

- It is decoded far below the noise, about 31 dB further than speech, but carries only a few words at a time: **a convoy with an HF
  manpack stays in touch** (no advice, lessons or chats), and **a far town takes requests**: a trader, aid, a check-in.
- **Fit a beacon monitor** too: it keeps the clock right, which digital needs (without it, a little weaker), and on the HF bands tab
  it listens to **the planet's beacon chain**: 18 far towns spread round the world, each sending its call on 20, 17, 15, 12 and 10 m
  and then four dashes at 100, 10, 1 and 0.1 watts. The tab lists each beacon heard this hour with **a mark for each dash you
  still hear**: all four, down to 0.1 W, and the path is excellent; one, the 100 W dash, and it is barely open. Click a beacon to find its town. The lower bands, which have no beacons, list the towns
  heard on the air. Each beacon goes in the logbook the first time it is heard, and **Show the beacons heard on the world map** (the
  radio's settings, off by default) rings them on the world map.
- **Keep antennas away from the radio room**, or fit **ferrite chokes**: at 100 W or more into an antenna within 10 cells, RF gets back
  in and locks up the digital computer while the set sends. The station's inspect text says so.
- **Keep the rec room's television away from the antennas**: while a station sends 100 W or more, anyone watching a television within
  15 cells of one of its antennas grumbles about the radio on the telly (a small mood hit; a setting turns it off). **A harmonic filter cures
  it** (from 0.186.0): select the amplifier, or the HF station if it has none, and press **Upgrades**.
- **Who listens matters**: by Morse and SSB, the colonist on radio watch with the most hours on the air copies weaker signals; a newcomer
  needs a little more. Digital is decoded by the computer.

## Morse

**A Morse key keeps a convoy in touch with home far beyond the reach of voice.** Fit the **Morse key** upgrade to a base station's desk or a radio terminal,
and the **Morse key** fitting to a convoy vehicle with any voice radio. **On HF**, fit the key to the HF station: the
**HF manpack** has a key of its own, so a caravan carrying one needs no keyed vehicle.

- Morse is narrow and copied by ear on a weak signal, so it reaches **three to four times as far** as speech between tiles. Direct only:
  relays carry voice, not Morse.
- A convoy in touch only by Morse keeps the in-touch mood, and advice by radio still helps, but only **a quarter** of the gap. No radio
  lessons or chats go over it.
- **Morse carries a whole call to another faction** (from 0.137.0) where speech is too weak: a trader, military aid, a check-in. You
  need the **Morse key on the HF station** and a caller with a **callsign** (12 hours on the air). They key for about half a game hour
  before the other side answers. A convoy whose HF set has a key can do it too, with no wait.

## Jamming

**A jammer switched to radios floods the radio bands with noise, and every radio for a long way around hears it, yours as well.** Three
jammers do:

| Jammer | How to switch it to radios | What it covers |
| --- | --- | --- |
| The Busbar generator set's **jammer mast** | Its **Jammer** button: **radios** or **radar and radios** ([working vehicles](working-vehicles.md#busbar-generator-set)) | Every band |
| A **radio jamming pod** on any aircraft (a fitting, on the self-protection pod's pylon: one or the other) | Its own switch on the aircraft, **off** to begin with; it jams only in the air | VHF and UHF, **never HF** |
| The **EA-6B Prowler** (with D'thorga Patches) | Its **Jams** button: **radios** or **radar and radios**. On radios alone its turret, shield and power jamming stops; with the **ICAP III** suite, radar and radios keeps its pods on radar at full strength | The real pods' bands: 2 m, the air band, 70 cm |

- **Calls between places are jammed too**: a station whose map has a jammer on, and anywhere under an aircraft with its pod switched
  on, flying over that place on the world map (holding station or passing over), hears the noise, so convoys, faraway advice, medevac and
  faction calls can fail there. A relay outside the jammed ground is the way round.

- **What fails, in order**: a remote vehicle's video link first (its remote guns fall silent), then speech, then a vehicle's control
  link; **Morse lasts longest**. A radio-linked turret stops firing; **a turret linked by coax is untouched**.
- **What still gets through**: a radio **close to its station, or nearer the station than the jammer is**, and a strong one: an
  amplifier helps.
- **How to tell**: at Plain, a jammed radio's reason reads **jamming drowns the signal**; a vehicle driven from a station that loses
  its link says it is jammed; the Engineer sheet adds a line with the jamming at each end.
- **Jamming has no edge on the map**: its noise falls off with distance, as a signal does, so it is felt everywhere and strongest near
  the jammer. Walls and rock do not yet shield from it.
- **With The Dead Man's Switch: jam the call.** At one of its bases, a **reinforcement uplink** or **fire support uplink** cannot call
  for help while jamming drowns it: bring a Busbar, set it up, switch its mast to radios, and the alarm brings no drop pods and no
  mortar fire. A message says when a call was drowned. **The call goes out at the next alarm once the jamming stops**, so destroy the
  uplink or keep jamming. Your own radios on that map are drowned too.
- Setting: **Jamming reaches radios**, on by default. Off, jammers blind radar only.

## Radar

**A radar station sees drop pods and aircraft coming long before they land, and holds a drop or air raid back so you have time to
prepare.** Research **radar** (after local radio), then build a station **under open sky** with power, and a **radar console** beside your
colony's heart.

- **The console needs no cable**: it sees every working radar on its map by itself, so leave the coax off. Select it to see how many
  radars it has: a radar without power, switched off, broken down or with any roof over it is not counted.

| Station | Size | Sees a ten-pod drop | Warning | Power |
| --- | --- | --- | --- | --- |
| **Gap-filler radar** | 3 x 3 | about 14 km | about 20 minutes | 600 W |
| **Air-search radar** | 5 x 5 | about 71 km | about an hour and a half | 2,000 W |
| **Long-range warning radar** (research long-range radar) | 9 x 9 | to the horizon, about 300 km | up to four hours | 6,000 W |

- **Early warning**: when a radar sees a **drop-pod or air raid** coming, a letter says how many (a range, "7 to 13"), from which side
  and how long until it lands; a diamond closes on your colony on the world map, and the **Inbound** alert counts down. **Raids that walk
  in are not held.** Partway through the warning a second letter names who they are.
- **The scope**: press **Scope** on the console (or **Scope** on a station, to look only). North is up; the sweep turns, rings give the
  range in kilometres, and each contact is a diamond: **yellow unknown, blue friend, white neutral, red hostile**. **Over the colony** shows
  aircraft and falling pods over your map.
- **Radar watch**: give a colonist the **Radar watch** work. They sit at the console only while something is still unknown, and identify
  it sooner the better their intellectual skill. Without anyone, the radar still warns, just slower to say who. From 0.126.0 it is
  ticked for everyone once, like Radio watch, with night owls taking the night.
- **The radar on the net** (from 0.126.0): when the radar holds a raid, **the radar alarm** wakes whoever sleeps with Radar watch
  highest if nobody is at a scope, and whoever is listening (at a scope, a desk or on a hand-held) **calls it on the net**: who, how
  many, which side, how long. When it lands, a second call: everyone in touch who does not fight takes cover, by the standing order
  **Pass sightings to everyone**. Those who heard the first call feel **ready** (+3); those caught outdoors with no radio in touch feel
  **caught unawares** (-2).
- **The last track** (from 0.128.0): something falling alone on your map while a radar works (a pod crash, a ship chunk, a supply pod)
  is followed down, and a message says which side it landed on. A colonist of yours downed where it fell calls for help.
- **Watching the sky** (from 0.128.0): at night, with a satellite of yours in orbit, a colonist may sit at a radar console for fun,
  following the satellites over (the game's telescope recreation).
- **Training on the scope** (from 0.128.0): a radar watcher learns twice as fast with a better one on watch beside them.
- **"Turkey!"** (from 0.128.0): a green operator (Intellectual 5 or less) on radar watch sometimes calls a flock of birds as a contact,
  and corrects it. Once a day at most.
- **The radar is noisy** (from 0.128.0): a running radar's pulses are machine noise on the radio, clicks the noise blanker cuts.
- **Upgrades** (the Upgrades button on a station): a **lattice tower** or **tall tower** to see further, an **automatic plot
  extractor** that identifies as a skilled watch would, and a **radar data link** that shares the radar's picture with another of your
  colonies your base stations reach by radio, relays and repeaters included.
- **From 0.192.0** the towers are drawn, with the antenna turning on top, and the window says what each upgrade does at that very station. Two more:
  - **Frequency agility** (the fire-control radars take it too): sees about 1.4 times as far through a jammer, which must come twice as close to blind it.
  - **Moving-target filter**: an aircraft below 100 m is seen as well as one in clear sky. **Little flies that low**, so buy it last.
- **The watch alarm** (from 0.192.0, the console's own Upgrades button): a bell for any **aircraft, missile or shell** nobody has identified, when nobody is at the scope. It wakes whoever has Radar watch highest, once an
  hour at most. **Raids the radar holds ring without it.**
- **A far radar's picture is as fresh as its link** (from 0.173.0): about every 3 minutes of game time over a clean VHF link, 23 over a weak
  HF one, about every half a minute between data modems, through [data relays](#how-fast-data-runs-from-01420) too (0.174.0), all but live by [microwave](#microwave-links-from-01520), and once an hour by a bounce off something in orbit. The scope says which,
  and speeds are in the tip. **Between two pictures a contact only that colony sees stays where it was, and fades.** What your own radars see
  is always live. A raid only a far radar sees is warned of a picture later. **How fast a data link runs** on another choice makes it live again.
- **Siting**: any roof over a station blinds it (an alert says so). A station on a hill, or on a tower, sees further; high ground
  between it and the raid's way in cuts its warning short.
- **Weather and jamming**: rain shortens a radar's reach, the small X-band gap-filler most and the long-range radar hardly at all; snow
  does not. A hostile jammer near a station blinds it to anything beyond how far it can see through the jamming, which is shorter the
  nearer the jammer; the bigger the radar, the further it sees through.
- **Passive radar: seeing with no radar at all** (from 0.192.0): fit it to a **radio terminal**, after the radar research. It listens for other people's broadcasts coming back off aircraft, and warns of raids as a radar does,
  to about 100 km. It sends nothing, so no radar jammer touches it.
  - **It needs a broadcast**: a town with a radio within 12 tiles, friend or enemy, or your own evening programme from **another** station.
  - **It needs a quiet antenna**: an ordinary VHF one that hears all round (not a beam), **well away from your machines**. Beside them it is deaf. Its pane says how far it follows a drop and what the noise costs it.
  - A drop's carrier flies high and is seen far off; **a low air raid only by a town close by**.
  - The terminal has a **Scope** button, the same scope as the console's.
- **With other mods**: InterRim Ballistic Missile's enemy missiles and Combat Extended's long-range shells show on the scope and warn you
  by letter as they head for your lands; Fortified Features Framework's missiles and radars, and a Rimatomics radar dish, are listed too.
- **Drop pods and shuttles on their way across the world** show on every radar in reach (from 0.200.0), yours and others'.
- Setting: **Radar warns of drop and air raids**, on by default. Off, raids come as usual and the radars still show what they see.

### What flies over your part of the world (from 0.213.0)

**Other factions fly: trade, patrols, doctors, survey flights, and now and then somebody who is lost.** A radar sees them, and an air band radio hears them. They land nowhere near you and attack nobody. Not yet tested in game.

| You have | You notice |
| --- | --- |
| **A radar** | Each flight near you, as far as its height lets your radar see it: a transport at 6,000 m far off, a light aeroplane only close by |
| **An [air band radio](#talking-to-aircraft)** and somebody listening | Their pilots, as they pass within about 40 tiles: one line in the log each. Patrols speak on military UHF |
| Both | Who it is, where from and where to, on the scope |

- **Civil aircraft answer your radar** and are known at once. **Patrols are unknown** until somebody identifies them. Neither calls anybody to the scope nor rings the watch alarm.
- **Some come again and again.** After three sightings you know a flight by its route. **When it does not come, you are told**: its town may be silent, or was struck, or it is the weather.
- **A lost pilot** may ask the way. Somebody at a radio can talk them home. **A radar that sees them makes it certain**; without one, a good head for maps helps. It earns goodwill.
- **Helpers you asked for** show on the radar on their way to you.
- **With vehicle mods**, the flights are named after the aircraft in your game.

**When two other factions are at war**, they now and then send a few missiles or an air strike at each other's towns. **Never at you.**

- Your radar follows them, and sees some of them stopped on the way.
- Afterwards you hear **what each side says of it, and the two do not agree**. Your own radar's count goes in the log too.
- A town that is hit may lose a radio for some days. If they are no enemy of yours, **they may ask for medicine: bring or send 5 of any kind within 10 days**, as a gift. Some of their people may pass your home.
- No town is wiped out and none changes hands by this.

#### Looking back

**The radar scope shows where things came from, and what you missed.**

- **A trail** behind each contact: the last three hours.
- **The slider below the scope winds the sky back, up to a day.** The buttons beside it do the same: an hour back, an hour on, play, and back to now. **The world map shows the same moment** while the scope is open.
- **The strip at the bottom is the last 15 days**: a row for each regular flight, with a **?** where it did not come; then other aircraft, missiles, raids. **Click a mark of the last day** to wind back to it.
- **Only what your radars saw is there.** A day without power is a gap.
- **On the world map** the contacts and their trails show by themselves. Put the mouse on one to read what it is, or select your colony to read them all.

**A small yellow dot** beside a row means that it changed since you last looked, and the tooltip says what it was before. It is on the strip and on towns' **Radio** tabs. It goes away once you have looked. D'thorga Framework's setting **Mark what changed since you last looked** turns it off.

**Settings** (Radar, under The sky over the region): **Other factions' flights** (None, Few, **Some** at first, Many) and **Enemies of each other exchange missiles** (on).

### Seeing over the horizon (from 0.200.0)

**A radar that bounces its beam off the sky.** It sees aircraft, drop pods and shuttles **500 to 3,000 km away (17 to 100 tiles)** on one side of it, and warns of drop and air raids **up to a day ahead**. Not yet tested in game.

**Read this first:**

- **It is two places, both away from home**: a **sender** and a **receiver**, 3 to 6 tiles apart. Caravans build them.
- **It sees nothing nearer than 17 tiles.** Stand the receiver **about 17 tiles behind your home, looking over it**: then raids are followed almost to your door. Beside home the warning is longer, but a raid is out of its sight for the last 12 hours or so.
- **It looks one way for good.** You choose the side when you found the receiver. The world map shows what it would watch, and the menu says how many enemy towns and which homes lie there.
- **Raiders on foot are never seen**, nor anything small and far off.
- **The sky decides how far it sees**, hour by hour. Dusk is best; summer noon and the quiet years of the sun are poor; a solar flare shuts it by day. It is blind then, not broken.

**How to build one:**

1. **Research over-the-horizon radar** (4,000 points), after long-range radar and HF radio.
2. **Send a caravan to the place, stop it there and press Found a radar site.** Open land only. The window says what every stage takes before you pay.
3. **Leave people there to build**, as a halted caravan or an outpost on the tile. Each of the three stages is about 2 days' work for three people, and the last two need **Construction 6**. Bring more with **Hand over materials**.
4. **Bring electricity**: packed **radioisotope generators**, with **Set up a generator**. Ours and Rimatomics' will do. Or lay a **[power line](power-lines.md)** from home: 3,600 W over 10 tiles loses about a fifteenth of it.
5. **Give the receiver a way home**, if it has none (below), and have a working **radar console** at home.

| | The sender | The receiver |
| --- | --- | --- |
| 1. Camp, clearing and ground wires | 150 steel, 8 components | 150 steel, 8 components |
| 2. Masts | 600 steel, 10 components | 500 steel, 10 components |
| 3. The set | 200 steel, 25 components, 6 advanced | 100 steel, 15 components, 4 advanced |
| Electricity | **1,000 W at least, 3,600 W at its best** | **500 W** |
| Room for generators | 12 | 6 |

**The way home.** The receiver sends its picture by the fastest there is: **microwave** (dishes, as on a relay mast), then **data radio**, then a **power line** from home, then the **HF set it has by itself**, for which home needs an HF station with the HF modem. On HF it hears a little less, and a new picture comes less often. The scope and the site say which it is. **With no way home**, the scope keeps what it last had for 12 hours.

**On the scope** a far contact is placed to about a tile, with no height, and says **(over the horizon)**.

**A raid seen far out** comes with a letter that says whether this radar will follow it in or lose it, and when. More than 4 hours out it has an ordinary alert, not a red one, and nobody is woken for it.

**People there, or nobody.** It runs by itself. With people of yours on the receiver's tile, contacts are told apart twice as fast, and neither half wears or is raided with people of its own.

**If you ask for danger**: with **Relay masts and radar sites wear and can be raided** on (it starts **off**), a site wears out in about a year unless somebody stays or services it (2 components), and an enemy town within 12 tiles may find it. **Raiders take its generators, dishes and masts**, and leave the first stage standing.

**With Vanilla Outposts Expanded: Power Grid**, an outpost of it that feeds no home gives its power to a site its towers reach.

#### Its job: the air, or the HF bands (from 0.205.0)

**The radar does one thing at a time.** Use **Radar's job** at the receiver, at a radar console, or beside its line on the radar scope. Not yet tested in game.

| Job | What you get | What you give up |
| --- | --- | --- |
| **The air** (as it starts) | Far aircraft, pods and shuttles, and raids by air up to a day ahead | |
| **The HF bands** | The true HF sky of today, and HF that is 3 dB better through it | **No far aircraft and no early raid warnings.** Ordinary radars go on as ever |

- **A change takes an hour**, in which it watches nothing.
- **Give it the bands for 3 or 6 hours** and it goes back to the air by itself. That is the safe way to have a look before an evening of calls.
- **Look at the HF bands tab** of an HF station at home, under the day's forecast: **The true sky, by radar**. The home needs a working radar console, as for the radar's picture.
    - A row for each place and a box for each band. **Filled: speech gets through now. Outlined: only Morse.**
    - **The number is for how many hours yet.** A grey **+3** says that it opens in three hours.
- **The forecast above it gives chances. This is today as it is**, for 12 hours ahead. Only a solar flare can spoil it.
- **Only some places are there**: those where the way from home goes through the sky that the radar looks at, about halfway. Select the receiver on the world map to see that sky in blue, and a line from home to everybody open now in the colour of the best band.
- **Your own HF on those ways is 3 dB better**: calls, mail and data, as the radar hears which channel is the clearest.
- **If the radar sends on any frequency, its own noise is still there**, whatever its job. For the quietest bands, turn that off too.

#### Its noise on HF (from 0.202.0)

**The radar sends where HF radio lives, so you choose who pays for what it sees.** Select the sender or the receiver and use **Any frequency**. Not yet tested in game.

| Any frequency | What the radar sees | Who hears it |
| --- | --- | --- |
| **Off** (as it starts) | A little less | Only HF sets within 3 tiles of the **sender** |
| **On** | Its best | Everybody on the bands it works by, wherever the sky brings them down: **12 dB more noise on the side it looks at, 4 dB elsewhere**. Your own HF too |

- **What 12 dB does**: far voice calls fail, and mail and data by HF are slower. Morse often still gets through.
- **The bands change by the hour**, as it uses those that see farthest. **The HF bands tab** of a station marks them, says which radar it is and why, draws the sound and lets you hear it.
- **As a call begins on such a band**, the buzz comes from the set, and the words **Radar noise on 20 m** stand over the caller.
- **Towns that hear it write.** Promise to keep to clear channels, which turns the switch off and pleases them, or say that it goes on, which does not. **They mind a broken promise.**
- **Somebody may send dots back at its own rate.** Half the time it moves off, and keeps to clear channels for 8 hours.
- **Rust makes it worse**, if sites can wear in your game (**Relay masts and radar sites wear and can be raided**, off by default). Under 60% it leaks into the bands beside its own, and under 30% to twice its frequency as well, **even with the switch off**. A service or people there cure it.
- Setting: **Over-the-horizon radar fills HF with noise**, on by default. Off, nobody ever hears it, there is no switch, and it sees its best.

### Missile batteries (from 0.91.0)

**A missile battery shoots at what the radar sees: aircraft and drop pods over the colony, and raids while they are still on their
way in.** Research **surface-to-air missiles** (after radar). A battery is three things, all **under open sky** with power:

1. **A radar station** (above), which finds the targets.
2. **A fire-control radar**, which guides the missiles. It handles **one target at a time**; the **second tracker** upgrade makes it
   two, the **phased-array antenna** four (four sloping faces in place of the dishes, drawn from 0.192.0).
3. **One or more launchers of the same system**, within the fire-control radar's reach (select it to see the ring and the links).

**Missiles are items**: make them at the **fabrication bench**, and colonists haul them to the launcher as they haul fuel.

| System | Reaches | Height | Missiles held | Fires at |
| --- | --- | --- | --- | --- |
| **Short-range** | 400 m to 6.8 km | Up to 3 km | 4 | Aircraft and drop pods **over the colony**; air raids in their last few kilometres |
| **Medium-range** | 1.5 to 25 km | 60 m to 13.7 km | 3 | Drop and air raids **on their way in** |
| **Long-range** | 7 to 35 km | 450 m to 27 km | 1 | A drop's carrier **on its way in**; never a low air raid |

- **Only the short-range system fires over the colony itself.** The others need room to arm, and work on raids the radar is holding
  back: each hit means fewer raiders arrive, and a raid cut down far enough turns back.
- **A pod that is hit still lands**, with everyone inside downed.
- **It fires only at what the radar has identified as hostile.** A colonist on radar watch makes that sooner. Pods that fall with
  no warning are not fired on, unless you turn on **Air defence fires at unidentified contacts** (mod settings, Radar page). It
  never fires at friends or neutrals.
- **Hold fire** on a fire-control radar stops its launchers, to save missiles, or while a friend flies in: with D'thorga Framework's setting for
  [mistakes](help-from-other-factions.md#your-own-missiles) on, a battery may take them for an enemy.
- **The ready rack** (from 0.192.0, the launchers' Upgrades button): a rack beside the rails. The launcher **holds twice as many missiles** (8, 6 and 2) and takes half as long between launches. Taken off, what the rails cannot hold
  is put down beside it.
- **The optical tracker** (from 0.192.0, on a fire-control radar): a camera that follows a target when jamming hides it, day or night, to 3.4, 12.5 or 17.5 km. **Rain, snow and fog blind it.** It helps against what is over the
  colony; firing at raids still on their way in never minded jamming.
- **Gun turrets near a fire-control radar aim better at aircraft and falling pods** (from 0.96.0): any gun turret within its
  ring, with the radar working. At raiders on the ground they aim as ever.
- A launcher or radar **under any roof does nothing**; its inspect line says what it waits for.
- Approximate figures, after the Rapier, the Hawk and the S-75. Not yet tested in game.

### Finding things in orbit (from 0.96.0, needs Odyssey)

**Off unless you turn it on.** Two settings (mod settings, Radar page) change how the orbit is explored:

- **Orbital objects are found only by radar**: asteroids, stations and wrecks are hidden until found. Research **space
  surveillance** and fit the upgrade to a **long-range radar**; it finds what circles **more or less overhead** (about 30 world
  tiles each way). A quest or your orbital scanner also reveals its own site, and so does landing there: you may still fly anywhere.
- **Orbital objects show only while a radar covers them**: a found object is drawn only while such a radar sees it.
- Your own things in orbit, places you have a map on and quest sites always show.
- **On a colony already under way, the first setting hides everything not yet found.** Not yet tested in game.

## Radio to and from orbit (from 0.100.0, needs Odyssey)

A home in orbit (an orbital platform) and a station on the ground talk **straight up through open space**: no hills and no horizon
in the way, only distance. The home in orbit must stand **at least 5° above the horizon** where you are, which is roughly the region
beneath it; further out it is too low in the sky.

- **VHF and UHF work** (hand-helds, the desk, convoys' radios), as real astronauts talk to schools on 2 m.
- **HF works only on 20 m and up** (14 MHz and higher). Lower bands bounce off the sky's charged layers and never reach orbit.
- A home in orbit can call factions on the ground beneath it, and convoys below it can reach it.
- Far HF stations (the rare stations, the logbook's distant contacts) are still heard only from homes on the ground.
- Not yet tested in game.

### Antennas for the sky (from 0.163.0)

**What you build decides what you can reach in orbit.** Real upright antennas hear along the ground, and the more they gain there, the less they hear overhead.

**If you already have satellites, your reach changed with this version**: a tall mast is weak toward one high overhead, and **only a tracking beam or a satellite dish holds a geostationary one**. Build one,
or set **How fast a data link runs** to **One speed** to have it as before.

| Antenna | Along the ground | Toward the sky | Good for |
| --- | --- | --- | --- |
| Whip on a short pole | As now | Fair, weakest straight overhead | Hand-helds, and the odd pass on 2 m |
| Mast, above all with the longer collinear | The best | **Poor overhead**, fair low in the sky | Hand-helds, neighbours, convoys |
| **Sky antenna** | Very little | Good high up, less when low | Every low satellite. Very cheap, and needs no power |
| **Large sky antenna** | Very little | Good over the whole sky | Low satellites from soon after they rise until they set, so more mail in each pass. No power |
| **Tracking beam** (2 × 2, 30 W) | Very little | Strong: it follows each satellite | 70 cm from horizon to horizon; **it just holds a geostationary satellite** |
| **Heavy tracking beam** (3 × 3, 60 W) | Very little | Twice as strong again | **A geostationary satellite with strength to spare**, and more bounces |
| **Satellite dish** (3 × 3, 60 W; from 0.172.0) | Very little | **The best on 70 cm**; on 2 m a little weaker than a tracking beam | A geostationary satellite **cleanly, with no amplifier**; the most mail in each pass |
| **Bounce array** (3 × 3, 80 W; from 0.172.0) | Very little | **The best on 2 m; nothing on 70 cm** | [Bounces](#bouncing-off-objects-in-orbit-from-01320) off things lower in the sky, so more of the world |

- **What they need**: the sky antennas, **local radio**; the tracking beam, **software radio**; the heavy one, the dish and the array, **communications satellites**. All six are in the radio tab, after
  the mast, and pack up as other antennas do.

- **Build one for the ground and one for the sky, on the same coax.** A station uses whichever is best for each call by itself.
- **The geostationary satellite needs a tracking beam or a dish.** A mast, a whip or a sky antenna does not reach it. With the light beam keep the cable short, or fit the antenna preamplifier
  and an amplifier; the heavy one has room to spare.
- **Dish or heavy beam?** The dish for 70 cm, which the geostationary and linear satellites use. The heavy beam if one antenna must do both bands. **Fit the dish an antenna preamplifier**:
  it is what makes it clean without an amplifier.
- **You see the dish's face or its back, by where its satellite stands.** Its back shows only when the satellite is low in the north.
- **A tracking beam or a dish follows the satellite that carries your mail first**, then the highest one, and rests on a geostationary one between passes. Select it to see what it follows.
  Without power, or under a roof, it hears next to nothing.
- **The antenna preamplifier** (an upgrade for all six, and from 0.167.0 for both ground-planes and the mast too) boosts what arrives before the cable weakens it, so the antenna can stand
  far from your machines. It helps most on 70 cm. It takes the place of the desk's preamplifier; the two do not add up. **It gains nothing beside a loud machine**, whose noise arrives
  with the signal, and sending still loses what the cable takes. From 0.194.0 its box is drawn on the antenna.
- **The preamplifier cooler** (from 0.194.0; spacer research **superconducting radio**; after the antenna preamplifier, on all six): about **2 dB more on 70 cm** toward a quiet sky, enough for a faster pass or a steadier bounce. **On 2 m it is
  hardly worth having**, as the sky itself is louder there. It draws 80 W up the coax.
- **Hand-helds lose little**: whoever holds one tilts it at the satellite. Aircraft have an antenna of their own for it.
- **Away from home** there are three more: see [satellites on the road](#satellites-on-the-road-from-01690).
- **Would you rather keep every antenna alike?** Set **How fast a data link runs** to **One speed**. It also makes data simpler and slower.

### Satellites on the road (from 0.169.0)

**A traveller with the right antenna calls home by satellite, from far beyond any mast.** Nothing to press: the caravan's line says when home is in reach, and how.

| What | For | Works | Reaches a geostationary satellite |
| --- | --- | --- | --- |
| **Satellite manpack** (50 steel, 5 components, after **software radio**) | Anyone on foot; worn on the belt or packed in the caravan | **Only at rest**: the caravan has stopped, or the wearer stands or works in one place | **Yes**, at any hour |
| **A plain UHF hand-held** (from 0.183.0) | Anybody | Always, in the open | **Only the [big-dish satellite](#satellites-from-01010-no-dlc-needed)**, with nothing to point |
| **Flat satellite antenna** (15 steel, 2 components, after **software radio**; from 0.183.0) | Any land vehicle or boat, **beside a working dual-band radio** | On the move too. About 1 A | **Only the big-dish satellite**. It also helps with low satellites overhead |
| **Satellite dome** (40 steel, 4 components, after **software radio**) | Land vehicles and boats of 2,000 kg and up, **beside a working dual-band radio** | On the move too. About 5 A on the battery | **Yes** |
| **Hand-pointed beam** (20 steel, after **local radio**) | A VHF or UHF hand-held | **Only at rest, with both hands free**: somebody at work cannot point it | No: low satellites only |

- **Home must reach the satellite too.** For a geostationary one, that is a [tracking beam](#antennas-for-the-sky-from-01630). The satellite's own line on the world map says whom it hears.
- **A low satellite must be over both of you** at that moment. With a geostationary one there is no waiting.
- **On a camp or a site**, somebody with a manpack in the open reaches home by themselves, and can be advised while they tend. **A roof overhead stops it.** Point at their radio button:
  it says what the antenna waits for, or which home it reaches.
- **The beam goes in the inventory**, or in the caravan's goods, beside a hand-held. One beam serves one hand-held.
- **The manpack on the move** is an ordinary 70 cm radio on a short whip.
- **The dome or the flat antenna goes on the satellite dome mount**, a row of its own in [Fittings and tunes](vehicle-workshop.md). The vehicle's pane says so when it lacks its radio. It shows on
  the vehicle: on its roof, its foredeck, or behind its turret.
- **A caravan now calls with every kind of radio it carries**, so a hand-held still reaches a nearby mast when somebody also has an HF manpack.
- Not yet tested in game.

### Satellites (from 0.101.0, no DLC needed)

1. Research **communications satellites** (after HF radio and advanced fabrication).
2. Build a **satellite launch silo** (3 × 3, power, **open sky above**) from the Architect's radio tab.
3. Make a **communications satellite** at the fabrication bench. Colonists load it into the silo like fuel.
4. Press **Launch satellite**. It rises over the silo and circles the planet, **coming back over the same places every lap**
   (6 in-game hours by default; mod settings, Radar page, Satellites: 1½ hours as in real life, 3, 6 or 12).

- **Select a satellite on the world map** to see when it next passes over each of your homes, and for how long; **Show passes**
  (on the silo or any satellite) lists them all in one window. Its panel also says **who it hears now** (your homes, convoys and aircraft,
  from 0.139.0), each with how much it has to spare, and how many calls pass through it. **Radio** shows its link to the home it hears best.
- **While a satellite is over two stations, they talk through it**, however far apart on the ground. A convoy beyond every horizon
  reaches home during a pass.
- **Call far towns through it** (from 0.139.0): any call to another faction, from a station, a convoy or an aircraft, may go through a
  satellite overhead to a town beneath it, **on any side of the planet**, or through a second satellite in sight of the first. The menu
  names the satellite. It is used where no nearer way gives a clean line. **A satellite over both you and the town is needed at that
  moment**: look again after the next pass.
- **Satellites in sight of each other pass calls on**, so several on different headings can carry a call round the world.
- **Five kinds of satellite for calls and mail**: the first (an FM repeater: **one conversation at a time**, shared by up to five calls), the **linear-transponder** satellite (**8
  conversations at once**), and, after its own research, the **geostationary** satellite: it hangs still over the equator and is **always up** for
  about a third of the world, but it is so far away that a **hand-held cannot reach it**; use a tracking beam at home, and a
  [satellite manpack or dome](#satellites-on-the-road-from-01690) away from it. **An
  aircraft in flight reaches it with its own radio** (from 0.139.0), and so home from far beyond its own reach, as long as a UHF
  station at home reaches the satellite. The fourth, the **mail satellite** (from 0.144.0), passes no calls on: it carries [mail](#satellite-mail-from-01440). The
  silo launches whichever kind it was loaded with (its inspect text says which).
- **The big-dish satellite** (from 0.183.0) is the fifth, for the late game: a geostationary one whose ten-metre dish opens in orbit like an umbrella. **A plain UHF hand-held reaches it**, with nothing to point,
  from about a third of the world: in a caravan on the move, or at a camp **in the open**. A VHF hand-held does not. It carries 12 conversations at once, aircraft in flight, and mail. Research **unfolding dishes** (after
  geostationary satellites), then 250 plasteel, 60 gold, 16 components, 12 advanced components and 900 chemfuel at the fabrication bench, Crafting 14.
  **About one launch in ten its dish sticks** for 3 to 15 days; a letter says so, and another when it opens. Until then it works as an ordinary geostationary satellite.
- **Satellites age** (a setting, on by default): batteries wear out over about a year. A worn satellite goes **quiet over the night
  side**; one may go **silent for good**, and very rarely a silent one **comes back**, working in sunlight only. Launch
  replacements as yours wear out. A big dish may stick at launch, too. Turn it off in mod settings (Radar page, Satellites).
- **Satellite tracking** (an upgrade for the VHF desk and radio terminal): a satellite's signal slides off frequency as it rises and
  sets (the Doppler shift), so without the upgrade it is heard a few decibels worse low in the sky. With it, the whole pass is clean.
- **Gotcha:** the planet does not turn under a satellite, so a place far from its path never sees it. Launch more on other headings.
- Not yet tested in game.

### A radio telescope in orbit (from 0.185.0)

**It maps the galaxy by its cold hydrogen**, one strip of the sky at a time, and every world has a galaxy of its own. High above the planet it hears none of your machines.

1. Research **radio telescopes in orbit** (after communications satellites).
2. Make a **radio telescope satellite** at the fabrication bench: 80 plasteel, 30 gold, 8 components, 4 advanced components and 200 chemfuel, Crafting 10. Load it into the launch silo and launch it.
3. **At home you need two things**: a radio station with a **data modem** and an antenna that hears the satellite, as for [satellite mail](#satellite-mail-from-01440), and a **powered research bench** with somebody who does
   research.
4. Press **Sky map** on the telescope or on any radio station to see what is known.

- **A strip takes it 6 hours.** It keeps about 43 strips aboard (eleven days of them) and sends them down whenever it passes a home that hears it. Mail and calls go on as before.
- **A researcher works each strip out** in about half an hour, before their ordinary research. It adds the strip to the map and gives **20 research points** to the project in hand, less for a strip looked at before. With no
  project chosen the points wait.
- **The whole sky is 60 strips: about 15 days for one telescope.** It then goes over it all three times more, which makes the map clearer and brings out faint things. Two telescopes are twice as quick.
- **Things are found, and whoever works out that strip is the finder**: clouds nobody has listed (60 points each), how many arms the galaxy has, and how it turns (250 points each). The finder names the clouds, and the
  galaxy once the sky is whole. **You can rename them** on the map.

**On the map:**

| Where | What it shows |
| --- | --- |
| **Strength** | How much hydrogen there is: deep blue for little, gold for most. The bright wave is the galaxy's own disc, seen from inside |
| **Speed** | Blue gas comes towards you, red gas goes away |
| **From above** | The galaxy as it would look from far above, with a ring where you are. **It opens once somebody has worked out how the galaxy turns** |
| **The line**, under the map | How much comes from the place under the mouse, at each speed. In the bright band each bump is an arm of the galaxy |

- **Click a strip** to have a telescope listen there next.
- **There is no danger in it, and no setting.** A telescope ages as other satellites do.
- **Gotcha:** if its pane says it cannot send, it says why; the table under [satellite mail](#satellite-mail-from-01440) says what helps. With its memory full it stops listening, and nothing is lost.
- Not yet tested in game.

### Huge radio telescopes (from 0.193.0)

**Three telescopes, each best at something. You need only one, and none replaces another.** They listen for what nobody on this planet has heard: the beat of dead stars, the chemistry between the stars, other galaxies. Their radar sees a falling rock long before it lands.

| | **Great dish** | **Great bowl** | **Valley telescope** |
| --- | --- | --- | --- |
| **Best at** | Chemistry, and nearly all of the sky. It is also the best satellite antenna there is | Pulsars, and the longest warning of any on a map | Everything faint or far, and days of warning |
| **Weak at** | Wind: above 35 km/h it lies face up and waits | Sees only what passes nearly overhead | A journey away. It needs people there |
| **Size** | 7 by 7, and the 13 by 13 round it must stay clear of roofs, trees and walls | 25 by 25, with open sky over all of it | A place of its own on the world map |
| **Costs** | 700 steel, 120 plasteel, 20 gold, 20 components, 6 advanced | 1,300 steel, 250 plasteel, 40 gold, 30 components, 10 advanced | 120 steel and 8 components to found, then four stages (below) |
| **Power** | 600 W, or 1,800 W with its radar | 800 W, or 3,000 W with its radar | Its own |
| **Research** | **Great telescopes**, 3,000 points, after radio telescopes in orbit | The same | **The valley telescope**, 5,000 points |

Both buildings need Construction 10 and firm ground.

#### Read this first

- **Your own colony is the enemy.** Every powered machine makes radio noise, and a telescope hears it all. **Build the dish far from home**; the bowl's walls keep most of it out. While you place one, the mouse shows the noise there: **below 60 K is good, above 400 K it hears little but you**. Its window names the loudest machines.
- **Somebody has to work the tapes out.** A telescope fills one every 6 hours. A colonist who does **research** works it out at a powered **research bench** in about half an hour, before their ordinary research. With **12 tapes waiting it stops listening**.
- **Where you live decides which sky you see.** Near a pole some of it never rises, and the bowl sees only the ring of sky that passes overhead.

#### What it gives

- **Each tape: 100 research points** for the project in hand, half for one that shows nothing new. That is about 400 a day for each telescope while somebody keeps up.
- **A great find finishes half of the project in hand at once, up to 2,000 points.** Each is the first of its kind: the first pulsar, the first fast one, the first molecule, the first maser, the first one with two hands, a cloud's warmth, another galaxy and its arms, the pulsar clock, the first rock, and one more. **Choose a dear project while you wait for one.**
- **Any other find: 60 points**, a page in the book and a good mood for the finder. Chemistry goes to a drug, medicine or chemistry project first, if one is open.

#### Its window

Press **Telescope** on it, or on any radio station, where the book of finds stays in reach even with no telescope left. **The telescope chooses by itself what is worth most**, so you never have to; pick something and press **Listen to this** if you want to. Number keys change pages, up and down pick a dial, left and right turn it.

| Page | What it shows |
| --- | --- |
| **Sky now** | The sky over you at this hour, with what is found in it, and which part of the whole sky it can reach |
| **Pulsars** | Its beats one under another. Turn the dials until they stand straight. **The lamp shows the beat as light**, and **Hear it** plays it. Nothing flashes more than twice a second: fast ones are shown slowed, and it says by how much |
| **Chemistry** | Slide the comb until every tooth meets a note, and you know what is there. The molecule turns beside it |
| **Rocks** | The echo of one that is coming, its shape as it grows clearer, where it lands, and how long ahead each of your telescopes sees one |
| **Galaxies** | Another galaxy at each speed of its gas: blue comes towards you, red goes away |
| **Book of finds** | A page for each find. Rename it, or **print it and hang it on a wall** |

**Show me** sets a page's dials right. There is nothing to win by doing it yourself but the fun of it.

#### Rocks and other falling things

1. Press **Watch for falling rocks** on a telescope. It costs power and a quarter of its listening time.
2. A meteorite is then **held back until its warning has run**: a bit over an hour with the dish, about 3 hours with the bowl, about 2 days with the valley, longer for a large one.
3. The letter says when, **where on the map**, and what it is made of. Move your people, and take away what you would miss.

Ship chunks, pods and what other mods drop from the sky are seen coming too, with the time and no place. While a telescope works, a solar flare is heard about 5 hours early.

#### Quiet hours, and the oven

In the window, **Quiet hours** switches off every powered workbench on that map in the hours you choose, and on again afterwards. Whoever is at work at one finishes first. The telescope hears better. With no telescope left on the map, they stay on. Without them, now and then, somebody cooks near a telescope that listens, and half an hour of work on a strange signal ends at the oven.

#### The pulsar clock

Listen to a pulsar for a few tapes and its beat is known exactly. **Four of them make a clock.** While a telescope works, radars tell better how many raiders are coming, a pirate or propaganda station is found a night sooner, and a caravan in touch by radio travels 6% faster.

#### The valley, step by step

1. Research **the valley telescope**, and send a caravan with at least two people, 120 steel and 8 components to a tile of **large hills or mountains**. With Odyssey, a basin or hollow will do on any land, and **saves the first stage**.
2. Press **Create outpost** and choose it. Hold the mouse over it there to read what each stage will take.
3. Bring each stage's materials by caravan and leave them there. Everybody there who can build works on it; four people take about six days a stage.

| Stage | Takes |
| --- | --- |
| Camp and earthworks | 300 steel, 400 stone blocks of any kind |
| Ring and cables | 800 steel, 30 components, 6 advanced |
| Panels | 1,000 steel, 300 plasteel |
| The receiver | 200 steel, 200 plasteel, 80 gold, 30 components, 14 advanced |

- **Its tapes come home over a radio data link**, as a relay post's data does. With no link a caravan fetches them: **Take tapes**, then walk home.
- **With a link home it also bounces calls off things in orbit**, far better than any station of yours: see [bouncing](#bouncing-off-objects-in-orbit-from-01320).
- **If everybody leaves, what is built stays.** Found one again on the same tile and go on.

#### The signal nobody can explain

Some time after sixteen tapes, one may hold a note far too thin for nature. The telescope rules out home first, then gathers its pulses, and in the end they are a picture. Each world has its own. It may also name a place, as one of the game's own quests.

Then you are asked whether to answer. **Answering may bring visitors some days later, friendly or not, and the letter says so first.** Staying silent costs nothing, and you can still answer later in the window.

#### Settings and the rest

- **Mod settings, Radar page, Huge telescopes**: how much research they give, whether their radar holds falling things back, and whether answering may bring visitors.
- **Friendly factions may ask for 12 hours** on your telescope, for 8 goodwill.
- Colonists sit by one for **recreation**, as they do at the game's own telescope.
- Not yet tested in game.

#### With other mods (from 0.195.0)

**None of these is needed, and each works by itself where you have the mod.**

| With | You get |
| --- | --- |
| **InterRim Ballistic Missile** | A ring on the world map round each hidden relay of its submarine quest. The relay is somewhere inside. A bigger telescope draws a smaller ring |
| **Vanilla Gravship Expanded - Chapter 2** | **Careful**: while a telescope's radar watches, your gravship is found sooner. Listening gives nothing away. There is a setting for it |
| **Vanilla Gravship Expanded - Chapter 1** | The pulsar clock gives a black box about 12 gravdata a day. Navigators can study the stars at the dish and the bowl |
| **Vanilla Trading Expanded** | Radar sees a meteorite of gold, and **the price of gold falls when it lands. Sell before that.** So with any other ore. It comes back about 15 days later |
| **Research Commission** | Whoever pays you for research asks for telescope time more often. Say yes, and they bring points for that research |
| **Vanilla Outposts Expanded** | A science outpost within 12 tiles of the valley works its tapes out, so nobody at home has to |
| **Vanilla Ideology Expanded - Memes and Structures** | The rite to read the stars, even under cloud or rain, at a ritual spot within 30 cells of a telescope that works |
| **Real Ruins** | Now and then a tape holds an old beacon, and it leads to a ruin |
| **Vanilla Skills Expanded** | An expertise in radio astronomy: 10% faster with tapes for each level |
| **RimTalk, Vanilla Books Expanded, Vanilla Achievements Expanded** | Colonists talk of a great find, newspapers print it, and there are eight achievements |

### Satellite mail (from 0.144.0)

**Near towns need no satellite** (from 0.175.0): see [towns by data radio](#towns-by-data-radio-from-01750). For the rest:

1. Make a **mail satellite** at the fabrication bench (the same research as the first satellite) and launch it. The **geostationary satellite** carries
   mail too.
2. Press **Mail and data** on any radio station, then **Write**. Pick a town, say how urgent it is, then **Send**. Nobody has to sit at the desk.
3. The answer comes into [the inbox](#the-inbox-from-01840).

| What you send | Size | What you get | How often |
| --- | --- | --- | --- |
| **Letter** | 2 kB each way | A letter back, and 2 goodwill | Every 4 days, each faction |
| **Picture** | 30 kB each way | A view of their place in the picture album, with no snow on it; a little goodwill, once a day at most | Every 2 days |
| **Scanned book** (under **Ask** from 0.191.0) | 2 kB there, **24 MB back** | A novel, textbook or schematic, printed beside the station. **Costs 12 goodwill** | Every 15 days |

- **The satellite must pass over both you and the town.** Only towns it does pass over are listed, and those in reach of data radio. It takes your mail up over your home, carries it in
  its memory, gives it down over the town, and brings the answer back the same way on a later pass.
- **A pass carries only so much.** If the satellite sets half-way, the rest goes at its next pass; nothing has to start again. The window says when each
  answer should be home, and the station's pane says **the one thing it waits for**.
- **To carry more in a pass:** a **data modem** (about thirty times faster than the slow modem every set has), a better antenna, **satellite tracking**,
  and a satellite whose path runs nearly overhead. A high pass carries about four times a low one.
- **If a satellite cannot be reached, its line says why** (from 0.153.1), with how many decibels it is short:

  | What it says | What to do |
  | --- | --- |
  | **Drowned out by your colony's machines** | Select the antenna to see its noisiest neighbour, then put it farther from that: **twice as far from the loudest is 6 dB less of its noise**. More antenna gain helps too. A noise blanker cuts clicks, a notch filter whistles, and a noise canceller the one loudest machine |
  | **Drowned out by jamming** | Wait for the jammer to go, or switch yours off |
  | **Too weak, even with no noise here** | An antenna with more gain, or a shorter cable |
  | **No antenna for its bands** | Build a VHF or UHF antenna and connect it to a station with power |

- **Your calls come first** (from 0.150.0). Mail has only the **channels** they leave free, and with none free it crosses in the pauses between calls. On a
  busy desk it can crawl. The **radio terminal** has four channels and is the better home for a **wide data modem**, which needs four side by side and narrows
  itself to those it gets; a desk has one, or two with the **second transceiver**. The **Net** tab shows data as a pale blue block.
- **How real it is is your choice**: the setting **How fast a data link runs** (Radar page, Data links).

  | Setting | Speed | Channels |
  | --- | --- | --- |
  | **As clear as the signal is** (the default) | The real-world limit for that width and signal, less what the modem falls short of it | As many as its width needs |
  | **In steps** | The modem's few speeds | One |
  | **One speed** | One speed, or nothing | None |

- **Gotcha: mail can be lost.** What is in a satellite's memory when its battery fails is gone. A worn satellite also carries nothing over the night side.
  Two mail satellites are safer than one.
- **Show passes** (on the silo, on any satellite, or in the mail window) draws each satellite crossing your sky: the arc it takes, the speed of its data
  beneath, and what the pass carries down and up. **Carries most first** puts the best passes at the top.
- Mail goes to other factions' towns that are willing to talk, and [between your own homes](#data-between-your-own-homes-from-01530).
- Not yet tested in game.

### The inbox (from 0.184.0)

**Press Mail and data on any radio station.** Everything that comes by mail is kept there, for all your homes together: towns' answers, pictures, books, what your other homes send, and what researchers write.

| Pane | What it is for |
| --- | --- |
| **Inbox** | Read what has come. [Search, order and filter it](#search-order-and-filter-any-list-from-02190), answer, pin, throw away, one letter or many |
| **Under way** | What is on its way and the one thing each piece waits for. Anything that has not left yet can be called back |
| **Write** | Send from this home |
| **Ask** (from 0.191.0) | [Ask a town for something](#ask-a-town-for-something-from-01910): prices, news, HF openings, a lead, a book. Once, or every few days |
| **Who writes** | Every sender: how their mail makes itself known, whom you take none from, and (from 0.189.0) [how often your own report](#your-own-people-by-mail-from-01890) |
| **Places and hours** (from 0.188.0) | Who holds your mail on its way, and when your stations connect by [HF](#mail-across-the-planet-by-hf-from-01880) |

**How urgent mail is, and what it does:**

| Grade | How it makes itself known | On the air |
| --- | --- | --- |
| **Flash** | Opens by itself, and pauses the game if your own options pause it for a major threat | Before all else that waits |
| **Immediate** | Opens by itself | Before Priority and Routine |
| **Priority** | A letter at the side of the screen | Before Routine |
| **Routine** | One alert, and **an amber lamp winking on your radio stations** | In turn |

- **You choose the grade when you write**, and the answer comes back with the same one. Urgent mail goes ahead of what waits; it does not break off what is already crossing.
- **Want it otherwise for somebody?** Under **Who writes**, pick how all their mail comes: by its grade, opens, letter, lamp, silent, or not kept.
- **A stranger's letters only ever count as routine**, whatever they write on them. **Accept** takes them in as anyone you know; **Block** keeps nothing more from them, and they are never told.
- **Blocking costs you only the words.** Goodwill, notes, pictures and books still come.
- **Every letter says the way it came**: the round postmarks on the paper, and under it each place in order with its time.
- **The map across the top** shows your homes, the towns mail reaches, where it is night, and everything under way. **Click a town to write to it.**
- **Moving the map** (from 0.218.0):

  | Do this | And |
  | --- | --- |
  | Click empty ground | It comes to the middle |
  | Drag the map | It comes along |
  | Turn the mouse wheel over it, or press **+** and **-** under it | It comes closer, or shows more of the planet |
  | Press **Fit** | It goes back to showing your homes, your mail and the nearest towns by itself |

  It stays where you put it until you press **Fit** or close the window. Ground that is not painted yet is dark, and is painted once you stop moving. **If a box says it is still painting, pause the game for a moment**: it goes much faster then.
- **How much is kept:** 1,000 letters, by the setting **Most mail kept** (D'thorga Framework's settings, General, Mail). At the limit the oldest read routine letter goes first. **An unread or pinned letter never goes to make room**, so pin what you want to keep.
- **Gotcha: if all that is kept is unread or pinned, new routine letters are turned away**, and you are told.
- Letters that researchers wrote before this version are listed too, without postmarks. They cannot be pinned or thrown away.
- Not yet tested in game.

### Folders (from 0.220.0)

**Above the inbox's list is a row of folders: Inbox and Care.** The number beside each is how many of its letters you have not read yet. Click one to see its letters.

- **Care holds letters about your people's health**: what a far doctor wrote back about a patient. More kinds come with later versions.
- **Care is quiet.** Its letters light no lamp, show no letter at the side of the screen and count in no alert. They wait until you look.
- **Gotcha: look in Care now and then.** Its own number is the only sign of ordinary new mail there.
- **You are still told when it cannot wait**: a doctor's answer that comes when the patient has died, or is in danger of their life.
- **A letter you open from an alert or from the side of the screen opens in its own folder.**
- **Each folder has its own order and ticks.**
- **When the mailbox is full, read Care letters go first**, before the inbox's. **Pin** one to keep it.
- Under **Who writes**, a sender set to **Not kept** stays so. Any other choice for a sender gives way to a quiet folder.
- Not yet tested in game.

### Search, order and filter any list (from 0.219.0)

**Every list of the radio station has the same bar above it**: the mail window's lists, **Compare prices**, the towns of joint research, the station's **Log**, the QSL album, the picture album, and the papers not in a folder.

| On the bar | What it does |
| --- | --- |
| **The search box** (on the longer lists) | Shows rows that hold every word you type, in any order |
| **Order: ...** | Choose what the list is ordered by. The small button beside it turns the order round |
| **Filter** | Opens tick boxes under headings. Press on one and go over others to tick many |
| **A tag** above the list | Something that is ticked. Click it to untick it |
| **12 hidden**, **Show all** | How many rows your ticks keep out of sight, and one press to see them all |

- **Ticks under one heading widen the list; headings narrow each other.** Tick **Ally** and **Neutral** to see both. Tick **Ally** and, under **Code book**, **Shares one with this home** to see only allies that share a code book with you.
- **Each list remembers its order and ticks**, with your game. A new game starts every list as it always was.
- **Gotcha: a list that looks short may have ticks on it.** Look for tags and for the count of hidden rows.
- **A letter you open from an alert is always shown**, whatever is ticked. Counts, the alert and the lamp never look at ticks.
- **Towns to write to** can be ordered by **nearest**, **goodwill**, **last written to** or **quickest answer now**. The last is worked out a few towns at a time while you look, so its figures fill in over a few seconds.
- **Give a town a star** by the small star at the right of its row, then tick **With a star** to see your favourites only.

**Many letters at once:**

1. **Tick the box at the left of a letter.** Press on one box and go over the others to tick them too. No drag is needed: **Shift with a click** ticks every letter between two, and the box above the list ticks all that are shown.
2. Press **Read**, **Unread**, **Pin**, **Unpin** or **Throw away**.

- **Throw away asks first**, says how many, and how many of them you have not read. **Pinned letters stay.**
- **A tick goes when its letter is no longer shown**, so nothing out of sight is thrown away.
- Not yet tested in game.

### Mail across the planet by HF (from 0.188.0)

**Letters cross the world with no satellite and no relays.** They wait for a band to open, then go in seconds.

1. Research **HF data** (after HF radio).
2. Fit the **HF modem** (15 steel, 3 components) under **Upgrades** on an **HF station** or a **radio terminal**. A **radio desk** takes one too, after its **all-mode transceiver**. Each needs an HF antenna.
3. Press **Mail and data**, then **Write**. Towns anywhere in the world that keep an HF set are in the list now, with how long each thing takes.

**Gotchas first:**

- **Nothing over 120 kB goes by HF.** Letters, pictures and echoes do. Books, lessons, drawings and research papers need a satellite, data radio or microwave.
- **Your station connects by itself only at the hours you set**: 2, 8, 14 and 20 at first. Change them under **Places and hours**, four at most, to hours when the places you write to are open.
- **What a mast's or a post's mailbox holds is lost if that place is destroyed.** A letter tells you what it was.

**Somebody at the station is sooner than the machine.** Give a colonist **Radio watch**. When a letter waits that they could send or fetch now, they sit down and work the mail: in the hour it is, and with a signal 3 dB weaker than the machine needs. They have a word about
it in the radio log, and a small good mood for a day.

#### Along a power line (from 0.210.0)

**A [power line](power-lines.md) is a slow data link as well**, with nothing more to buy. Not yet tested in game.

- **It joins its ends**: a home with a transformer, a radar site, a relay mast or post on its way, and a town that takes your power.
- **1,200 bits a second**, whatever its length. A letter is there in seconds. A book takes far longer than by microwave, but it gets there.
- **Nobody overhears it, and no weather stops it**, unless the line comes down. No power need flow.
- **Mail takes it by itself** where it is the soonest way, and the postmark says **power line**.

**An old line hums on HF.** One that carries power and that nobody has seen to for half a year spoils HF at every place it ends at or passes: 3 dB more each year, 12 at most, and worst on the lowest bands. The **HF bands**
tab says so. Send a caravan along it with **Go over this line**, and it is silent again. With **Power lines wear, and storms bring them down** off, lines never hum.

**Places that hold your mail** make a long way into shorter steps. A letter can go to a friendly town by day, wait there, and go on at night.

| Who can hold it | What it needs |
| --- | --- |
| A friendly town | 20 goodwill, and an HF set (industrial towns and better) |
| Another home of yours | A radio station with power |
| A **relay mast** or a **relay post** | A **mailbox**: on its tile, a caravan presses **Fit mailbox** (25 steel, 3 components). It has no HF, and sends mail on by [microwave](#microwave-links-from-01520), [data radio](#how-fast-data-runs-from-01420) or [a satellite](#a-far-ground-station-from-01790) |

- **Choose up to three** under **Places and hours**. The 24 boxes beside each are the hours of the day at your home: lit while HF reaches there, and with a taller bar the faster it is. **Pick one that is open when the others are not.**
- **Nothing more to press.** Each letter takes the way that gets it there soonest, by HF, satellite, microwave, data radio or a power line, with three stops at most.
- **An echo** is an empty message that comes straight back. It tells you which way your mail goes and how long it takes. It is free: use it before you count on a way.
- **The strip along the bottom** of the window shows each crossing: the signal on a falling picture, and the letter block by block. Click a line at its right to see one again.
- **On the map**, HF is amber. A dotted line is a way that is still shut; point at it to see when it opens.
- A town that turns hostile keeps what it holds until you are friends again.
- Not yet tested in game.

### Your own people by mail (from 0.189.0)

**Caravans, convoys, aircraft, your other homes and your far places now tell you how they are**, and people who are apart write to each other. **Nothing to build.** It needs a radio station at home, and a radio with whoever is away.

**Gotchas first:**

- **Only what your radio hears is known.** Out of reach, the marks stay where you last heard somebody. Relays, HF and satellites on the road all help.
- **Overdue does not mean lost.** Their radio may only be out of reach or without power. The message says where they were last heard.
- **Reports from another home need a way for mail between the two**: a satellite, microwave, data radio or HF.
- **A place that holds your mail lets a caravan fetch and leave letters far beyond its radio.** Choose some under **Places and hours** before a long journey.

| Who | What comes, until you choose otherwise | Grade |
| --- | --- | --- |
| A convoy, caravan or aircraft | Its place by the hour, kept on the map. No letter for it | |
| The same, **overdue** | One message: when and where last heard, and where they ought to be | Immediate: it opens by itself |
| A convoy or caravan at a halt | A report each day: the road, what happened, wounds, fuel, food | Routine. With trouble, Priority. If they cannot go on, Immediate |
| Another home | A report each week: people, food, stores, what runs low, fields and works in trouble | Routine. With trouble, Priority |
| A relay mast or post with data gear, and a depot or outpost on its tile or beside it | Only when something is wrong, or after two and a half days of silence | Priority |

**Set how often.** Under **Who writes** your own come first. The button beside each says **trouble only**, **daily** or **weekly**. Whatever you choose, they write when something is wrong, and say it again after three days if it still is.

**With more than one home**, the others report to the one with the most colonists. Above the list, **Your homes report to** changes that. Reports are written at the first of your hours under **Places and hours**.

**When are they overdue?** Twelve hours after the hour they said they would arrive. If they gave none: after a day of silence on the move, or three days standing still.

**Write to them.** In **Write**, the list **Away from home** stands above the towns, or click their blue diamond on the map.

1. Press **Write to them**. Whoever at home has most to do with one of them writes.
2. It is read out when their radio gets through clearly. Out of reach, they fetch it by stopping at a place that holds your mail.
3. Everybody there is a little happier for four days, and those close to the writer more. Somebody writes back in the evening.

One letter at a time to each, every three days at most.

**Letters in somebody's own hand.** Away for a day or more, somebody may write home in the evening: to their partner, family or a friend, or else to everybody. **There is nothing to press.** Each writes in a manner that fits their traits, about where they really are. The reader is happier for four days (+6 from
someone they love, +4 from a friend, +2 read out to all) and answers by themself. A colonist you have **lent to another faction** writes too, from that faction's nearest town, if mail gets through from there. You cannot write back to them.

**When a home runs low** its report has a button for each thing, such as **Send 200 steel**. It opens the game's caravan window at your home with that much chosen. Add who goes, and change what you like.

**A patient's readings.** With a patient in a bed beside a powered **vitals monitor**, choose **a patient's readings** under **Write**. A friendly town's doctor, or a better doctor at another home of yours, answers some hours later. **For three days whoever tends or operates on that patient works
as if that doctor had talked them through it**, and no slower. A town asks what it would for [advice by radio](#advice-by-radio): nothing from an ally, goodwill from others. A call helps at once and needs a good line; a letter needs only that mail gets through.
**The answer waits in the [Care folder](#folders-from-02200)** (from 0.220.0), with no lamp or alert, unless the patient has died or is in danger of their life as it comes. **Readings called back before they have left give their goodwill back** (from 0.220.0).

**On the world map**, a selected caravan shows a thin blue line through the places home heard it from. Amber marks in the mail window are those overdue.

- Not yet tested in game.

### Ask a town for something (from 0.191.0)

1. Press **Mail and data** on a radio station, then **Ask**. Pick a town at the left, or click one on the map.
2. Tick what you want. A click anywhere on a row ticks it.
3. Press **Ask for what is ticked**. The answers come into [the inbox](#the-inbox-from-01840).

| Ask for | Size back | What comes | Costs | How often |
| --- | --- | --- | --- | --- |
| **Prices** | 4 kB | What they sell and what they pay for what you have, their silver, and when new stock comes | Nothing | Daily, each town |
| **News** | 2 kB | The weather, their trader, who trades near them, whom they are at war with | Nothing | Daily, each town |
| **HF openings** | 3 kB | The next seven days of HF, as a picture. You and the town both need an HF set | Nothing | Daily, each town |
| **A lead** | 30 kB | Somewhere near you that is worth a journey, with a sketch map. It becomes a quest | **8 goodwill** | Every 10 days, each faction |
| **Scanned book** | **24 MB** | A novel, textbook or schematic | **12 goodwill** | Every 15 days, each faction |

**Gotchas first:**

- **The scanned book is here now, and no longer under Write.**
- **Prices go old.** When a town gets new stock, its list is marked **old**: what it has may be quite different. Ask again before a caravan sets out.
- **The prices are for your best negotiator.** Somebody worse at trading will be given worse ones.
- **What they pay is listed only for goods your colony counts as resources**, and not for single weapons, clothes or works of art.
- **The week of HF knows nothing of solar flares.** One shuts HF on the day side of the planet, whatever the letter says.
- **If they know of nowhere worth a journey**, a letter says so and the goodwill comes back.

**Compare prices.** This button, on a price letter and in **Ask**, shows the last list from each town side by side, the nearest first. A green frame marks the best price in a row. **What they sell** and **What they pay** change the table over. Click a town to see it on the world map.

**What was on their earlier lists?** (0.216.0) **Click a thing** at the left of that table. Below it opens a graph with a line for each town: what they asked or paid, and how many they had. Their last 12 lists are kept.

- **How many they had is what changes most.** A town has a new stock every month or so. A thing that was on one list of five is luck; one on all of them is worth a caravan.
- **Prices move little by themselves.** They are the game's own, and get better with your negotiator. An arrow in the table marks one that has turned by 3% or more, green where that is good for you.
- **Hold the mouse over a town's name** for the silver it had on its lists so far.
- **Set prices to every 7 days** (below) for each town you trade with, and it fills by itself.

**Read a week of HF.** Each row is a day and each box is two hours, by your home's clock. **A full box means speech gets through. A low bar means only Morse does. Empty means shut.** The number is the band in metres, and the red frame is now. The line above each picture says when it is open longest. It tells of the
town you asked, whoever [holds your mail](#mail-across-the-planet-by-hf-from-01880), your other homes and the nearest towns, four places at most. It is worked out for a plain wire antenna at each end.

**Every few days by itself.** The button at the right of prices, news and HF openings says **Only when asked**. Press it for every 3, 7 or 15 days. Your station then asks with nobody at the desk, and costs no goodwill by it. You can have 12 of these. The list at the bottom says when each is asked for
next, or what it waits for.

**A lead** comes as a letter at the side of the screen. **Open the quest** and **Show where it is** are under it. The sketch shows the real hills, woods and shores between your home and the place, with a dotted way and a red cross.

- Not yet tested in game.

### The world writes to you (from 0.196.0)

**Towns, people you have met and strangers write to you of their own accord.** You need only what any mail needs: a station that can take it in, and a way between a town and you ([satellite](#satellite-mail-from-01440), [HF](#mail-across-the-planet-by-hf-from-01880), [data radio](#towns-by-data-radio-from-01750)).
Expect a letter every few days.

**Gotchas first:**

- **Your answer is mail too. It counts when it is there**, not when you press the button.
- **You never have to answer.** Nothing is lost by it, but a town that is never answered writes less.
- **Silver is lost only if you send it.** Most strangers are having you on. **A few are telling the truth, and their letters read just the same.**
- **The sick child may be real.** If so, and nobody helps, that child dies.

| Who | What they write | What you can do |
| --- | --- | --- |
| **A town** | Everyday news, thanks, a new leader | Send good wishes: a little goodwill |
| **A town, after a raid on you** | Are you alive? | Say so: 2 goodwill |
| **A town** | It needs something, and pays a fifth over its worth | Bring it: **Load a caravan** chooses the goods for you, and **Hand over** appears once the caravan stands at the town. 7 goodwill. A gift by drop pod with all of it inside counts too, unpaid |
| **A town** | Come to our feast, on a day 11 to 16 days off | Have a caravan stand at the town that day: 8 goodwill, a good mood for days. **If you said you would come and nobody does, it costs 3** |
| **A town** | It has fallen out with another | Stand by it, urge peace (your best talker's chance is shown), or stay out of it |
| **Somebody you healed, let go or traded with** | What became of them. Perhaps a present | It comes by itself. Whoever was good to them is glad for days |
| **The same people** | May I come and live with you? | **Yes** brings that very person, some days later. **Who is ...?** shows what they can do first |
| **A colonist's own family** | A letter to them | Nothing. They are glad of it |
| **Strangers** | Silver to move, oil for the knees, a map, a newsletter, a chain letter | Pay, cancel, send on, or throw it away |
| **A stranger** | My child is ill | Bring medicine, or let a doctor of yours write what to do. If your doctor's letter is not enough, medicine still helps |
| **Nobody you know** | A letter meant for somebody else | **Send it on** for a little goodwill with both towns, or **open it** and learn what is in it. If you do both, they may notice |

- **A town that is wiped out** may have written to you before. That letter still comes.
- **Too many strangers?** Block one under the letter, or turn **Strangers write to you** off (D'thorga Radio Framework's settings, Calling page, under Mail). Towns, family and people you have met write as before.
- The newsletter stops when you cancel it, or after six issues.
- Not yet tested in game.

### Sealed letters, false ones, and mailbags (from 0.197.0)

**Write a code book, take it to a town or another home, and nobody on the way can read what you write to each other.** Besides that, towns may ask you to meet them half-way, and what is too big for the air can go by hand.

**Gotchas first:**

- **Two settings are off until you turn them on**, both in D'thorga Radio Framework's settings, Calling page, under Mail: **Enemies may read plain mail** and **False letters**. With both off, code books are worth the goodwill and a nice red seal, and no more.
- **A code book works only once it is there.** Until then your mail is plain.
- **A lost book is no use to anybody**: write another.
- **A mailbag that is lost is lost with what is in it.**

**Code books**

1. Right-click a **radio station** with a colonist and choose **Write a code book...**, then whom it is for. It takes about 4 hours, and can be carried on with later.
2. One copy stays. **Take the other there**: with a caravan (**Hand over code book** appears at the town), or as a gift by drop pod. At another home of yours it only has to lie there.
3. **For the road** is the third choice: pack it with a caravan or a convoy, and what they write home is sealed for as long as they carry it.

A sealed letter has **red wax** on it. Where you write, a small mark says **Sealed** or **Plain**. **Places** in the mail window lists your code books. A town that gets one thinks better of you: 4 goodwill, once.

**Who may read what, with Enemies may read plain mail on**

| It goes by | Who may read it |
| --- | --- |
| VHF or UHF data radio | Enemy towns whose radio hears it |
| HF | A few enemy towns with HF, even far off |
| Satellite | Enemy towns near either end, half as often |
| **Microwave, light, by hand** | **Nobody** |
| **Anything sealed** | **Nobody** |

- Only **reports** tell them anything: from a caravan or convoy, which may then be **ambushed** some hours later, and from a home, which may be **raided** a day or more later if few people live there. Prices and orders do not.
- **A caravan that turns aside is not found.** Go another way than you wrote.
- The letter of the attack says **which report they read, when, and on which stretch**.
- At most one ambush in 8 days and one raid in 20 come of it.

**Meet us half-way**

A town may ask you to meet its people on the way between you, until the end of a day it names. **Show the place** goes to it on the world map. A caravan that stands there presses **Meet them** and trades as if it were at the town. The first time is worth 4 goodwill. If you do not go, nothing is lost.

**With False letters on, two in five of those are an enemy's, who waits there instead.** Each false one has **two** things wrong with it:

| Look at | What is wrong |
| --- | --- |
| **The first postmark** | Always: it is from another town, not the one that says it wrote |
| **One more** | The stamp has not their colour, or it is signed by nobody who writes for them, or it has the season wrong |

- **Look at it closely** has your cleverest reader (Intellectual) go over it, once. Finding nothing proves nothing.
- **Ask them whether they wrote** is sure, but takes as long as the mail both ways. They thank you for it: 2 goodwill.
- **A town that has your code book never writes without it**, so a false letter in its name is seen through as it comes.

**Mailbags**

A whole book, a lesson on tape or a set of drawings is too big for HF. Where you have no satellite, microwave or data radio to the place, the mail window offers **By mailbag**:

- **From a town** (in **Ask**): a small letter asks them to pack it. **Under way** says when it is ready. Send a caravan, press **Fetch the mailbag**, and bring it home: it opens by itself.
- **To another home** (in **Write**): the bag is packed beside your station at once. Take it there by caravan or drop pod, and it opens there. **Unpack** takes everything out again while it is still at home.

- Not yet tested in game.

### A far ground station (from 0.179.0)

**Make a relay mast or a relay post a second place where satellites pick up and bring down your mail, and pass on your calls.** It has passes of its own, so answers come sooner, and none of your
machines' noise reaches it.

1. **Join it to a home by [microwave links](#microwave-links-from-01520).** Mail and calls go between the two by those.
2. At home, uninstall an antenna that looks up: a **sky antenna**, a **tracking beam** or a **satellite dish**.
3. Send a caravan with it and **20 steel, 3 components and 1 advanced component** for the satellite radio. On the place's tile, press **Set up ground station**.

- **Nothing more to press.** Each piece of mail goes by whichever place has it across sooner, and its line says which.
- **Where to put it:** far from home along the satellite's path, so that its pass falls between two of yours. For a **geostationary satellite**, anywhere it stands higher in the sky than at home.
- **The better the antenna, the more a pass carries.** A tracking beam hears far more than a sky antenna. A geostationary satellite needs a tracking beam at least. An antenna keeps its **antenna preamplifier**.
- **It runs no faster than the microwave links home.** Those carry megabits, so it is the satellite that sets the pace.
- **Gotcha: home still needs a radio station with power.** It sends and keeps the mail.
- **Gotcha: if a link on the way is down, so is the ground station.** Rain on a fast band can do that for a while.
- **Gotcha: raiders who knock a mast down destroy its antenna too.** A mast with one on it cannot be taken down until a caravan takes the antenna off.
- **Calls go by it too** (from 0.181.0): from home to a far town, and between home and a convoy, through any satellite that passes calls on. The call menu says **by microwave to** that place, then through which satellite. Your own station is used while it hears the
  satellite cleanly.
- **Gotcha: a call takes two of that relay's channels**, and a relay mast has only two. Five calls can take turns on them. A relay post has four. Mail takes none.
- Not yet tested in game.

### Towns by data radio (from 0.175.0)

**Everything you can send a town by satellite also goes by data radio, with no satellite**: letters, pictures, scanned books, and the papers of
[research together](#research-together-with-a-town-from-01600).

- **Your station needs a data modem.** Industrial towns and better have one already.
- **The town must be in reach by VHF or UHF**, straight or through up to two relays. **Every relay on the way needs a [data relay](#how-fast-data-runs-from-01420).**
- **Press Mail and data on a station.** Towns in reach are in the list, and the window says how long each thing takes. Nobody has to sit at the desk.
- **It picks the radio or a satellite**, whichever is sooner. If the radio falls out of touch half-way, what has crossed stays across.
- **At a data modem's top speed (48 kbit/s)** a book takes about an hour of game time to cross once the town has scanned it, and a round of research from minutes to about 3 hours each way. A weak link can take days.
- **Data uses one channel and gives way to calls**, one piece at a time between you and a town. A **beam antenna** stays as it points, because nobody is there to turn it.
- **Far towns need a satellite, or from 0.188.0 [an HF modem](#mail-across-the-planet-by-hf-from-01880).** Tribes and medieval towns have no radio at all.
- Not yet tested in game.

### Research together with a town (from 0.160.0)

**You need a research bench with power, and a way to reach the town**: [data radio](#towns-by-data-radio-from-01750) (from 0.175.0), satellite mail (a satellite that passes over you both), or from 0.168.0
[a colonist who goes there](#towns-with-no-radio-and-papers-by-road-from-01680). The town's faction must have a goodwill of 10 or more.

1. Press **Mail and data** on a station, then **Joint research**. (With no mail yet, **Joint research** is a button of its own on the station.)
2. Pick a town. Each has **one researcher**, with a name and a manner of their own.
3. Pick a project. The window says **how long it would take alone and together**. Press **Begin together**.
4. **Research that project as you always do.** When a tenth of it has been done at the bench, the work goes up as papers, by itself.
5. The town works on it for eight hours to a day and a half, and sends **notes and a letter**.
6. A researcher **reads the notes in** at a bench, for half an hour, and the project gains points. This is ordinary Research work, and comes first.

| What | How much |
| --- | --- |
| What their notes add | **40%** of the bench work you sent, rising to **55%** as they come to know you |
| In a field the town is good at (from 0.161.0) | **15% more**, and **5% more** again while they are taken up with it. So 75% at the very most |
| The most they do of one project | 40%. The rest is yours |
| What they ask back | Bench work on a problem of their own, worth **15%** of what their notes gave, or (from 0.165.0) [something else](#what-a-town-asks-for-in-return-from-01650). **The next round waits for it** |
| How big a round is | 50 kB for each point of work, each way: 1 MB at least, 64 MB at most |
| When you finish one together | 6 goodwill (or [towards a favour](#favours-owed-to-you) at 100), and a last letter |

- **It pays most on big projects, and over several with the same researcher.** A small project may be done before a round can come back; the window says so.
- **A faster link helps**: a **data modem**, a better antenna, or a second mail satellite. A colony that researches quickly needs it most.
- **Nothing is lost if the link is broken.** Rounds wait. If a satellite fails with your papers aboard, the work in them is sent again.
- **Work left over is kept**: what you had not sent yet, and points of theirs that came too late, go to the next project you share with the same researcher.
- **If neither data radio nor a satellite joins you both**, the window says so, and how long the other ways would take.
- **One project for each researcher, and one researcher for each project.** You may work with several towns at once.
- **Which projects?** Any you could begin now at a bench of yours, from any mod, if the town's faction is at least as advanced as the project (towns with no radio know
  [more in their own fields](#towns-with-no-radio-and-papers-by-road-from-01680)). Anomaly's knowledge projects cannot be shared.
- **Only your own bench work counts.** Progress from a techprint, or research bought some other way, is never sent.
- **Choose when to send**: untick **Send rounds without asking**, and press **Send a round now** when it suits you.
- **The letters stay in the window**, up to 40 from each researcher. From 0.184.0 they come into [the inbox](#the-inbox-from-01840) as well.
- **A town you keep waiting for long closes the file** (from 0.171.0): see [If you keep a town waiting](#if-you-keep-a-town-waiting-from-01710).
- Turn it off in mod settings (Calling page, **Research together with friendly towns**). What was under way is kept.
- Not yet tested in game.

#### What a town is good at (from 0.161.0)

**Every town is good at two or three fields of research, and helps more with those.** Select a town on the world map to see them, or look under its name in the Joint research window.

- **The fields**: growing, food and drink, medicine, arms, clothing and armour, power and heat, making and materials, building, engines and machines, signals and computing.
- **A project's field is worked out from what it unlocks**, for any mod's research. A project that fits nowhere is **general**: no town is good at it, and it can still be shared.
- **Towns differ by land and by how advanced they are.** A cold town is more often good at clothing and heat, a fertile one at growing.
- **One field is what they are taken up with now.** It changes each quadrum.
- In the list of projects, what the town is good at comes first, with a coloured edge. Point at a project to read what it would add.

#### Towns with no radio, and papers by road (from 0.168.0)

**Tribes and medieval towns keep no radio, so no mail reaches them. Somebody has to go there.** Their researcher is an **elder**, with a manner of their own. There are three ways for papers to go:

| Way | How much | What you do |
| --- | --- | --- |
| **By mail** | Up to 64 MB (about 1,300 points) | Nothing. Only to towns with a radio |
| **Read out by a visitor** | Up to **400 points**, at **100 an hour** each way | Stop a caravan at the town, with a radio that **reaches home**, and stay |
| **In a case by road** | Any amount | Pack it, take it there, and bring the notes back |

**To have them read out:**

1. Send a caravan with a colonist who can talk, and a hand-held radio or a vehicle with one. If it does not reach home, a relay between the two helps.
2. Stop at the town. The caravan's **Research together** button opens the window: pick a project there, if you have not yet.
3. Wait. When your people at home have done enough at the bench, the visitor reads it out; the elder works on it; the visitor reads the notes home. **Any number of rounds goes by itself while they stay.**
4. With **Send rounds without asking** off, the caravan's **Read the papers out** button starts a round.

- **The visitor learns** (100 experience in Intellectual for each hour of reading), and is in a better mood for five days.
- **If the call drops, the reading stands still** and goes on when it is back. Nothing is lost.

**To send papers by road:**

1. Press **Pack for the road** in the window. A case appears beside the bench, with **all** the work gathered and whatever they had asked for.
2. Take it there with a caravan and press **Hand over the papers**. Or send it as a **gift** by drop pod, airdrop or a vehicle's supply run. **Do not sell it there.**
3. When the notes are ready you get a letter. Press **Take the notes** with a caravan at the town. At any home of yours they are taken out of the case by themselves.

- **You need not fetch them yourself** if somebody who stays there can read them home (up to 400 points), or if the town has a radio and data radio or a satellite joins you both: then they come by mail.
- **The window says how long each way takes**, the quickest first. By road it reckons with people on foot, there and back: a truck is faster.
- **A case can be lost**: burnt, taken with whoever carried it, or left behind. **Your own bench work never is lost**: it goes with the next papers. What the town had worked out is.
- **Call it off** in the window stops a round by road or by voice, and throws its case away.

**What an elder knows**: projects as advanced as their own people, and up to **industrial** in the two or three fields the town is good at. They never ask for a radar log, a log of beacons or a picture.

- A town is listed when it is **within 60 tiles by land**, when your mail reaches it, or while a caravan of yours stands there.
- Not yet tested in game.

#### What a town asks for in return (from 0.165.0)

**With each set of notes the town asks for one thing.** The letter says what, and the Joint research window shows how far it is. They ask only for what you can do at that moment, and most often
for what suits the town's own fields.

| They ask for | What you need | What happens |
| --- | --- | --- |
| **Bench work** | A research bench with power | A researcher works on their problem, before your own research |
| **A weather log** | A station with power | Kept by itself, for two days at most |
| **A radar log** | A radar with power and open sky, and a station with power | Kept by itself, for a day at most |
| **A log of the HF beacons** | A station with the [beacon monitor](#digital-messages) and power | Kept by itself, for a day at most |
| **A picture** of one thing of yours | The thing, at home | A researcher goes and takes it |
| **Samples**, 25 pieces at most | Them in your stores, and the town within 60 tiles with a road or a way to it | You take or send them there |

- **A log never holds you up**: it takes no longer than the bench work for the next round does, and six hours at least. If the power fails it stands still, and goes on after.
- **Logs and pictures go up with your next papers**, and make them a little bigger.
- **To give samples:** stop a caravan at the town and press **Hand over samples**. Or send them as a **gift** by drop pod, airdrop or a vehicle's supply run: they are taken out of the gift first.
  **Do not sell them there**: a sale does not count.
- **They are patient about samples**: one more round goes before the next waits. You may bring them in parts.
- **You cannot, or do not want to?** In the window, **Do bench work instead** swaps it for bench work of the same worth. **Say no** drops it: it costs **3 goodwill**, and the work you share goes on.
- **If the thing is gone** (the animal died, the sculpture burnt), it becomes bench work by itself.
- **Their next letter thanks you**, by name where somebody did it.
- **Their own people gain as well.** Each medical project you finish together makes that faction's **doctor by radio 2 levels better**, up to 4. Projects in **making and materials** or **engines and
  machines** do the same for its **mechanic**. Point at how well they know you, in the window, to read it.
- Not yet tested in game.

#### When a town writes to you first (from 0.171.0)

**Every 12 to 24 days one friendly town's researcher may write to you of their own accord**, whether or not you have ever worked together. A letter comes with two answers: **We will help** and
**Not this time**.

- **They ask for one thing**: about four hours at a bench, a log, a picture, some samples, or **to be taught something you have finished**.
- **A no costs nothing.** If you do not answer within **6 days** they find another way, and that costs nothing either.
- **You can answer later**, in the Joint research window, where the same two buttons stand.
- **Once you have said yes**, do it as you would do [anything else they ask for](#what-a-town-asks-for-in-return-from-01650). Papers you share with them do not wait for it. Changing your mind costs
  the usual 3 goodwill.
- **It goes to them by itself when it is ready**: with your next papers if you share a project, or else by mail, or with somebody of yours who stays there. You can also **pack it for the road**.

| When they have it, you get | How much |
| --- | --- |
| They know you better | As much as a quarter of a project together |
| More in the next papers you share | **15% more**, once |
| Goodwill | **4** (or [towards a favour](#favours-owed-to-you) at 100) |
| If you taught them something in medicine, making and materials, or engines and machines | That faction's doctor or mechanic by radio gets better, as after a project together |

- **Who writes**: a town you could share research with, with goodwill 10 or more, and nothing between you just then. One that knows you writes three times as often. Nobody writes to a colony
  with no powered research bench.
- **How it comes**: by mail if data radio or a satellite joins you both, or with a traveller if the town is within 60 tiles by land. So towns with no radio write too.
- **What they ask to be taught** is one step beyond what their people know, and in a field the town is good at. It is never the price of their notes.
- Not yet tested in game.

#### The weekly research net (from 0.176.0)

**Once a week, at 21:00, the towns' researchers come on the air one after another and say what they are working on.** It is the easiest way to find somebody to work with.

1. **Have somebody at a radio that evening**: keeping watch at a desk, or awake with a hand-held in touch. Nobody is woken for it. If nobody listens it is missed, and there is another one a week later.
2. Press **Mail and data**, then **Joint research**, then **Research net**, to read what each town said and to see when the next one is.
3. **If a town asks for somebody to work with, a letter says so.** Press **Look at the project** and begin it with them before the next net: they add **15% more** to your first papers.

| What you see beside a town | What it means |
| --- | --- |
| **clear** | You hear each other |
| **faint** | Part of what they said was lost. A better antenna brings in the rest |
| **clear, cannot hear you** | You hear them, but your signal does not reach them. More power helps |

- **Listening is enough.** Up to seven towns are heard: those you work with, some straight off the air, and some your radio already reaches. Better antennas and HF bring in more of them from farther away.
- **If your listener can talk and is heard, they say what your colony is researching.** A town that is good at it may offer to do it with you. Towns that heard you also write to you first more often.
- **Everybody who listens learns a little Intellectual.** A colonist a town speaks of by name is glad of it for four days.
- Towns that keep no radio, and hostile ones, are never on it.
- It comes and goes with **Research together with friendly towns** in mod settings (Calling page).
- Not yet tested in game.

#### When their figures and yours do not agree (from 0.171.0)

**Now and then, from the second round on, a letter says that the two sets of figures do not agree.** It comes in place of anything else they would have asked for. You choose:

| Choose | It costs | It gives |
| --- | --- | --- |
| **Run it again** | The same bench work as they would have asked for anyway. The next round waits for it | **15% more** in the next round, whoever was right |
| **Let it stand** | Nothing | Nothing. Their next letter has something to say about it |

- **The notes that came with the letter count either way.**
- **If you do not choose**, the figures are let stand after 6 days, or when your next papers go.
- It is as likely to be their slip as yours. The next letter says whose it was.
- Not yet tested in game.

#### If you keep a town waiting (from 0.171.0)

**A town that shares research with you, or waits for something you said yes to, does not wait for ever.**

1. After **15 days** without a sign of life from you, the researcher writes to ask whether you are still there. The letter says what they wait for, and how long you have left.
2. After **10 days more** they close the file. You no longer share that project, and you lose **3 goodwill** and a little of how well they know you.

- **Any work you do for it is enough** to start the days again: an hour at the bench on the project, work on what they asked for, sending papers, or reading their notes.
- **Towns with no radio wait twice as long**: 30 days, and then 20.
- **These days do not count**: while your papers are on their way or with the town, and while your work is ready but nothing can get through to a town with a radio.
- **No work is lost.** Your own research keeps its points, bench work not yet sent goes to the next project with them, and so do notes that had come home. You may begin again at once.
- **To stop without any of this**, let the project go in the window.
- Turn it off in mod settings (Calling page, **Towns close the file if you go quiet**). Then they wait for ever.
- Not yet tested in game.

#### Papers, and the folders to keep them in (from 0.161.0)

**You and the town's researcher write three papers about each project you share**: the first findings (about a third of the way), the method (about two thirds), and the results, with their
last letter.

1. A message says a paper is written. **Somebody on radio watch prints it** at a station, with **5 cloth or 3 wood** in one stack.
2. The colonist whose name is on it gets **+3 mood for five days**.
3. It stands on a **bookshelf** and is read like a book. Select it and press **Open** to see its summary, its figure and both signatures.
4. **The first time it is read through** (about an hour), it gives **2% of a project's cost** to the research you have in hand, if that is in the **same field** and is not the paper's own project.
   If not, the start waits for a later reading. Each paper does this once.

**To put papers in a folder:** select a paper, or a bookshelf with one on it, and press **Papers**. Tick two or more, then **New folder**.

- **Papers on one shelf, or lying within three cells of each other, go in at once.** The others are brought by somebody who hauls.
- **A folder holds 24 papers and takes one place on a shelf.** It costs nothing. It names itself after what is in it, and you can rename it.
- **Nothing is lost by it.** Take one paper out, take all out, or move everything into another folder. An empty folder is gone.
- **Whoever reads a folder reads the papers in it**, one that can help with the research in hand first.
- **If a folder burns, its papers burn with it.**
- A green edge in the window means the paper can still give its start.
- Only these papers go in: not books, and not another mod's papers.
- Each paper is written **once a game**: letting a project go and sharing it again gives no second set.
- Not yet tested in game.

### Data between your own homes (from 0.153.0)

**You need a second home of your own, with a radio station that has power at both.** Press **Mail and data** on a station: your other homes are at the top of the list, marked **ours**.

- **By microwave, at once**, where your [microwave links](#microwave-links-from-01520) join the two homes. No satellite is needed.
- **By data radio** (from 0.174.0), where a station at each home has a **data modem** and they reach each other, straight or through up to two
  [data relays](#how-fast-data-runs-from-01420). No satellite is needed. At a data modem's top speed (48 kbit/s) a lesson takes about 3 hours of game time, a book about 1,
  drawings about 20 minutes; a weak way can take days.
- **By mail satellite**, if one passes over both homes: up from one, down to the other.

**The window picks** microwave if there is any, else the radio or a satellite, whichever is sooner, and says how long it will take. Data by radio uses one channel at each home, one piece at a time, and
**gives way to calls**. If the radio falls out of touch half-way, what has crossed stays there and it goes on later. On the world map a thin green line with lights shows its way while it crosses.

| What you send | Size | What it does there | What it costs |
| --- | --- | --- | --- |
| **Letter home** | 2 kB each way | Mood for everyone: +3 for three days, **+6 for those with family or a friend here**. An answer comes back and does the same for you | Once in 4 days |
| **Picture of home** | 30 kB each way | A view of each home for the picture album | Once in 2 days |
| **Copy of a book** | 24 MB | The same book, **one quality lower**. Yours stays | 30 cloth or 20 wood to print it |
| **Recorded lesson** | 60 MB | Colonists there learn a skill from yours | 15 cloth or 10 wood to print it |
| **Worked drawings** | 8 MB | A better chance of good quality on one piece | 5 cloth or 3 wood, and **the drawings go** |
| **A tape** (from 0.221.0) | 90 kB | [A colonist's voice](#tapes-for-a-bad-day-from-02210), for one person there | Nothing: it needs no printing. Yours stays |

**Printing.** A book, a lesson or drawings wait at the other home until someone with **Radio watch** work prints them at a station: an hour, and the cloth or wood **in one stack**.

**To record a lesson:**

1. Right-click a station with a colonist who has a skill at **level 8 or more**, and pick **Record a lesson...**
2. It takes four hours at the desk. If they are called away, right-click again later and it goes on from where it was.
3. The lesson is a book: colonists pick it up in their recreation time, at home or wherever you send it.

- **It teaches up to one level below the teacher's**, at 500 experience an hour. Each person gets **ten hours** out of one lesson, and no more out of copies of it.
- **A teacher can record the same skill again only once they have gained a level.**

**To draw a masterwork up:**

1. Right-click a station with a colonist who has **Crafting or Construction at 8 or more**, and pick **Draw up a masterwork...** Masterwork and legendary things are listed, except works of art.
2. They measure the piece, then work four hours at the desk. **Each piece can be drawn up once, ever.**
3. Send the drawings, or carry them, to another home. **They do nothing where they were drawn.**
4. Leave them anywhere on that map, not forbidden. Whoever next makes such a piece there has its quality **rolled twice and the better one kept**. The drawings are used up, better or not.

- **Gotcha: in a game already begun**, tick lessons, printed copies and worked drawings in your bookcases and stockpiles. Reading policies are changed for you, once.
- **Gotcha: what is aboard a satellite when its battery fails is gone**, and for drawings that is the only set.
- **Copies, lessons and drawings sell for next to nothing.** They are for your own people.
- Not yet tested in game.

### Tapes for a bad day (from 0.221.0)

**A colonist can record a tape for another on a calm day. Played on a bad one, it lifts their mood, and now and then it ends a breakdown at once.**

**To record one:** right-click a radio station with a colonist, pick **Record a tape for...**, then who it is for. It takes **an hour**. If they are called away, right-click again later and it goes on from where it was.

- **Who speaks matters.** A tape is worth more the more the listener thinks of the speaker, and then the better the speaker's **Social** skill. Somebody they do not care for is greyed out.
- **It needs a calm day**: no danger about, and a speaker who is not low themself.
- **The same two can make another after 10 days.**

**To play one:** select the person it is for and press **Play a tape**. Each tape in the list says how fresh it is and which way it would take:

| Who they are | How the tape reaches them |
| --- | --- |
| **Somebody well** | They fetch it and listen at a station, half an hour |
| **Somebody who has broken down, or lies unconscious** | It plays **in their room**, if a station there has the tape in the same room. Else **over the radio they wear**, if a station serves it. Nobody goes near them either way |
| **The same, with the tape elsewhere** | Somebody takes it to the station first, and then it goes over their radio |
| **A station in their room, the tape elsewhere, no radio on them** | Somebody goes into the room with it. **Look at who it is first**: the list says so, and a violent person hurts whoever comes |

**So keep a hand-held radio on anybody who breaks down often**, and their tapes beside the station.

| What it does | How much |
| --- | --- |
| **Mood** | From about +2 to +7, for three days. One at a time: the stronger stands |
| **Ends a breakdown at once** | At most 1 in 10. **Half that** if they have heard the tape before, or are violent |
| **A harmless coma** | Up to about a sixth of what is left is taken off |

- **A breakdown means one from their own mood**, a catatonic one too. A state put on them by a psychic power, a drug or a creature is left alone, and so are comas the body needs.
- **A tape goes stale when played often**: a quarter staler each time. Half of that is gone after ten days, and it is never worth less than a fifth. **Copies share the wear.**
- **Four hours must pass** between one tape and the next for the same person.
- **When somebody with a tape breaks down, a message says so.** Nothing plays by itself.
- **The voice of somebody who has died asks first**, and says what is likely to come of it. Dear to them and lost more than 15 days ago, it is a comfort (+5). Sooner than that it hurts (−6). It never ends a breakdown.

#### Keeping tapes, and the tape wallet

**A tape stands on any bookcase**, and nobody picks it up to read. Press **Tapes** on a tape, a wallet, a station or a bookcase with tapes in it to see every tape at that home, wherever it is.

- **Search, order and filter** them by who it is for, who speaks, how fresh it is, and where it is.
- **A tape wallet holds 24 tapes and takes one place on a shelf.** It costs nothing: tick two tapes or more and press **New wallet**. It names itself, you can rename it, and an empty one is gone.
- **All of one person's together** puts every tape made for them in one wallet. Tapes on one shelf, or lying within three cells of each other, go in at once. The others are brought by somebody who hauls.
- **A tape in a wallet is played like any other.** Nobody takes it out first.
- **The keyboard does it all**: Up and Down move along the list, Home and End jump, Space ticks.
- **Gotcha: if a wallet burns, its tapes burn with it.** For a tape you could not bear to lose, send a copy to another home (**Mail and data**, then your home, then **A tape**).
- In a game already begun, bookcases and stockpiles that take all the game's own books take tapes too. You change that as for any other thing.
- Not yet tested in game.

### Ships passing overhead (from 0.182.0)

**Your own radio station can hail a passing trade ship, with no comms console.** The console works as before. No DLC is needed, except Biotech for the children.

**To trade**
1. Have a **powered orbital trade beacon** with your goods and silver round it, as for the console.
2. Select a colonist (a good negotiator), **right-click the radio station** and choose **Hail** and the ship's name. From a worn hand-held radio, use its list of calls; the station passes it on.
3. After a few seconds the trade window opens. A weak line takes longer.

**What you need**: a station with power and an antenna on **2 m or 70 cm**. Ships are straight overhead, where a mast hears worst, so an
[antenna for the sky](#antennas-for-the-sky-from-01630) helps. Select the station while a ship is there: it says whether the ship is in reach, or only heard, and how long it stays.

**Hearing one before it comes**

| Your best antenna | How early |
| --- | --- |
| A mast | Usually not at all |
| A sky antenna | 1 to 3 hours |
| A tracking beam | 3 to 6 hours |
| A heavy tracking beam | 6 hours |

- **Somebody must be listening at a radio.** Nobody is woken for it, and a ship that nobody hears still comes, with no early word.
- The letter says **what kind of trader it is**, so you can bring the right goods to the beacon. It is the ship that then comes.
- With no comms console, whoever listens also tells you that a ship has come, within an hour, and when it leaves.

**The first contact with each ship** is in the station's Log tab and brings a **QSL card** from its operator, with a picture of the ship and an award of its own.

**Children can talk to the crew** (needs Biotech), **once for each ship**. Select a child and right-click the station, or leave them free to learn: they choose it by themselves, as radio school.
It takes an hour, and the ship must stay that long. The child who asks learns a great deal; **other children in the same room learn about half as much**, so let them gather first. All of them remember it
fondly, and a letter has what was said. It needs no trade beacon.

Not yet tested in game.

## Bouncing off objects in orbit (from 0.132.0)

**A station can bounce its signal off something in orbit and reach the far side of the world.** It works as real "moonbounce" does,
nearer: you need a lot of signal, because so little comes back.

- **What you need**: a station with the **digital interface** upgrade (weak-signal digital) on a band that reaches orbit (VHF and up),
  and a lot of signal: the **400 W heavy linear amplifier**, the **longer collinear** on a mast and a short cable. The Yagi beam does not help: it is for HF, and a bounce is made on
  VHF and up. **A town turns its own beam up at what you both see** (from 0.155.0), which helps most. A [tracking beam](#antennas-for-the-sky-from-01630) makes
  bounces easy, the heavy one more so.
- **The bounce array** (from 0.172.0) is built for this. It gives 3 dB more than the heavy beam each way, so with 400 W an object may stand about 35 degrees up at both ends, where a light
  tracking beam needs about 50. **It works on 2 m only**, and still wants an amplifier. It turns to whatever the best open bounce comes off; select it to see what, and whom it reaches.
- **What you bounce off**: with **Odyssey**, the asteroids, stations and wrecks in orbit (big, and they stay put over the world, so a
  bounce off one holds while both ends see it); and **your own satellites** (small, and moving, so only in short passes and only with
  very good kit). Both ends must see the object at least 5° above their horizon.
- **What it brings**: the station's pane says when a bounce is open and off what. **Right-click the station with a colonist: Work a
  bounce**: an hour of patient digital, then a contact with a far settlement, its **QSL card** (a card of its own, even for a settlement
  you have worked before) and the award **Worked by bounce**. **Requests**: a faction no voice or direct digital reaches can still be
  asked for a trader, aid or a check-in while a bounce to it is open. **Your own colonies** that share a bounce count as linked (the
  radar's data link carries over it).

## The slow-scan console

**A passenger in a convoy can drive a truck with nobody aboard, from the road** (from 0.149.0, with Vehicle Framework).

1. **Build a slow-scan camera kit** (machining table) and fit it as the **slow-scan console** at the vehicle workshop, after remote vehicle control: the kit, 10 steel and
   a component. It goes in a land vehicle's **slow-scan bay**.
2. **That vehicle also needs a voice radio**: the dual-band radio, or a remote control kit's.
3. **Seat a passenger in it** who has **Remote operation** work switched on. **The driver and gunners cannot do it.**
4. **Right-click a place on the world map for the crewless truck**, which needs a working **remote control kit**. The passenger takes it by themselves.

- **The signal must be clean**, straight or through relays, and each relay needs room for one more call. Contact good enough for speech is not enough for pictures.
- **One passenger drives up to two trucks.** A second console is a second operator.
- **If they tire, take the wheel or lose the signal**, the truck stands still, and after a game hour does what its **If the link is lost** button says.
- **It draws on the battery** (1.5 A), and works only with that load on.

## SSTV pictures (from 0.133.0)

**Swap pictures over the radio, as slow-scan television.** It needs a station with the **digital interface** upgrade.

- **Send one**: right-click the station with a colonist: **Send an SSTV picture to** your colonist's radio friend, or to a settlement
  in reach. A quarter of an hour at the desk; a picture comes back. What you send is **a picture of your colony** if its map is on
  screen at the time (the middle of your view), else the colonist's portrait; what comes back is **their place** (drawn from their
  biome, hills, sky and sea), or sometimes **their portrait**. A swap with a faction gives 1 goodwill, once a day.
- **The link shows**: a picture over a weak link comes with noise, and over a very weak one the lines slip sideways and some are lost,
  as real SSTV does. A clean link gives a clean picture.
- **As data, quicker and clean** (from 0.173.0): with a **data modem** on your station, and at the town (industrial ones and up), a swap goes as data:
  about **6 minutes** of game time, and not a speck of noise. The menu says so. It needs the two in touch straight or, from 0.174.0, through
  [data relays](#how-fast-data-runs-from-01420) (not a satellite), and **How fast a data link runs** on its default.
- **Friends send pictures too**, now and then, while someone is listening.
- **The album**: the station's **Log** tab, **Pictures**: every picture sent and received, newest first. Click one to see it large,
  with the sender's callsign. **Print and frame** marks it: a colonist with **Radio watch** prints it at a station with the digital
  interface (an hour), and a **framed SSTV picture** (beauty 12) comes out packed, to place where you like. The album keeps 60
  pictures (12 of them pictures of your colony); one marked to print is kept until printed.

## Pirate and propaganda stations (from 0.134.0, needs Ideology)

**Other factions use the radio to win your people over.** The setting **Pirate and propaganda stations** (on) switches it all off.

- **Who broadcasts**: a faction with radio whose ideoligion is not yours, from its settlement nearest your colony within about 40 tiles,
  in the evening (**19:00 to 22:00**). A hostile one runs a **pirate station**; others broadcast **propaganda**.
- **Who hears it**: your colonists in radio touch (a hand-held, or at a desk) of another ideoligion than theirs. Each hour they hear it
  they **lose a little certainty** in their own beliefs: about 1% for someone sure of their faith, more for the unsure. The Log says each
  evening who was on the air and how many heard.
- **What you can do**:
  - **Jam it**: a colonist where your jammer drowns the air does not hear it.
  - **Drown it out**: on a day your colony holds its own **broadcast evening**, the foreign station reaches nobody, and those who
    listen to yours grow a little surer (2%).
  - **Find it and take it** (pirate stations only): with a **Yagi** (a beam antenna) on the map, three nights of logging fix where the
    station is. A letter shows its site on the world map, held by its faction. Take it, and the broadcasts stop for 60 days.

## The logbook and QSL cards

**Select a radio station or terminal and open its Log tab.** It lists your colonists' radio friends, the settlements in reach, and the
log, newest first: advice calls, other factions' help, friends made and lost, radio lessons, neighbours' calls and medevacs.

- **The front panel**, at the top: the station's callsign, the time in UTC, its grid square and the date, and **TX**, the watts it
  sends. That is what goes into its antenna after the strongest working **linear amplifier** on its cable, with the radio's own
  power beside it; rest the pointer on it to see each amplifier. Under it, counts of your cards, awards, radio friends and
  settlements in reach, and each award as a framed certificate.
- **Radio friends**: each colonist's portrait, their friend and faction, and a bar filling towards the next stage (a new friend
  becomes a friend at 10 hours on the radio, a close friend at 30).
- **Settlements in reach**, in their faction's colours: an ally or neutral, the band and mode, any relays, the watts sent, and an
  **S-meter**: bars from S1 to S9 and beyond, as a receiver's meter reads them (each S-unit is 6 dB, as IARU Region 1's
  recommendation sets it). In the Plain display mode it says a word, such as strong, instead. **Click a settlement** to see it on
  the world map.
- **Under each settlement, its last 15 days** (0.215.0): [how well you heard them](#how-well-you-heard-them-from-02150).
- **The log by day or as a logbook**: **By day** gives each day a heading and each entry its hour, with a coloured edge and icon for
  its kind (red for urgent traffic, amber for radio watch, gold for cards). **Logbook** rules it into a station log's columns:
  date, UTC, call, band, mode, signal report, power and remarks. QSL cards, other factions' advice, calls to factions, new radio
  friends and neighbours' calls fill every column; entries with no one station at the far end, and older entries, leave dots. The
  tab remembers which you chose.
- **The log at a glance** (0.217.0): above the lines is a strip of time, now at the right, with a row for each kind of entry and how many there are. A busy night is a cluster. Hold the mouse over a stroke to read it, and
  **click it to go to its line**, which stands out for a few seconds. The log keeps its last 200 entries, and the strip shows as far back as they go.
- **A card's signal report** (such as 57) reads its strength off the settlement's S-meter, the same scale as the Log tab's.

- **QSL cards**: the first contact with each settlement (a faction's doctor or mechanic, a radio friend's chat, a neighbour's call)
  earns its card, shown on the tab in that faction's colours. A card carries the station's **callsign** (its three-letter prefix comes
  from the named place it lies in or nearest to, a mountain range, sea, lake or bay of your world, named under the callsign; the
  digit says how far north it is), yours, the time in UTC as operators log it, the station's
  **grid square** (the real Maidenhead locator of its place on the planet), your signal report, the distance and a few words for
  what the contact was. Its front is a picture of the station's home, painted from its place on the planet: the sky at the hour you
  made contact, its hills, its trees, desert or ice, the sea if it is on the coast. **Click a card to turn it over**: the back says the
  band and mode the contact was worked on, and the relay stations that carried it. **Your own callsign**: type it in the radio's mod
  settings (*Our station's callsign*) and every card is addressed to it.
- **Cards you can hold**: each card also comes as a real card, **by the QSL bureau**: the next friendly trader or visiting group
  brings every card awaited, all together. Colonists read them for recreation like books, and keep them on a shelf; a card lifts
  the reader's mood a little, more from far away.
- **The QSL wall and the ham shack**: hang a **QSL wall** (Architect, radio) on a wall, as you would a wall lamp: place it in the
  cell in front of the wall and turn it (Q and E) until it faces the wall. It is drawn as the board's edge against the wall, and
  colonists pin the cards on it, six to a board; each card shows as a thin edge in front of the board. Select the board to browse its
  cards, as with a bookcase; colonists read them from there. A room with a radio station and a QSL wall is a **ham shack**: radio work
  there goes 10% faster, and radio operators enjoy a decent one (+2). Each award comes as a **framed certificate** to place;
  colonists admire it as art.
- **The QSL album**: on the Log tab, **Open the album** shows every card. [Search, order and filter it](#search-order-and-filter-any-list-from-02190) by date, faction, distance, callsign, kind of contact or band.
- **Rare stations**: now and then, by letter, a rare station is on the air for a few hours (a ship at sea, an expedition on the
  ice, a lone outpost). Select your HF station and press **Call** while a band is open to it, for a rare card.
- **DX expeditions**: about once a year (the radio's settings: **DX expeditions a year**), a letter days ahead says a radio
  expedition is going on the air from a far place, for 3 to 7 days on every HF band. While it is on the air, **right-click an HF
  station with a colonist: Call the expedition**. They sit up to four hours calling through the crowd: a signal with room to spare
  and a good talker (Social) get through soonest; the beacons and the HF bands tab say when a band is good that way. Worked, it
  earns a card through the bureau, the award **Worked a DX expedition**, and a happy operator.
- **Radio contests**: a few times a year (the radio's settings: **Contest weekends a year**) a letter announces a contest: a day or
  two of every station calling every other on its bands. **Right-click an HF station with a colonist: Work the contest**. They sit up
  to four hours making contacts; each is a point, and each new named place worked multiplies the score. At the end a letter gives
  the colony's placing, and a framed certificate comes with the bureau. Or leave it be: the bands are just busy (a little more
  noise on them, the setting **Contests crowd the HF bands**), and more far stations are heard.
- **Listener cards**: a settlement your station hears but cannot reach sends a listener's card, heard only.
- **More awards**: every kind of land a station stands on, 10 and 25 grid squares, a contact 10,000 km away or more (HF reaches
  that far), and every landmass with a station on it.
- **Awards**: cards from three factions, from every faction on the air, from 1,500 km away or more, or from ten settlements each earn an
  award. Colonists who work the radio (wearing a hand-held, or with a radio friend) are proud of it: **+2** an award, up to **+6**.

## Try it

1. Research local radio. Build the station indoors under a built roof, craft a VHF hand-held and wear it.
2. Walk outside, then behind a stone wall, then into a mountain: watch the bars, the reason, and the line to the antenna.
3. Lay coax from the station out to a mast antenna, and see the station switch to it.
4. Stand near a running generator: the noise appears and the margin falls. Select an antenna near one: it names the generator.
5. Select the station: the map shows its coverage. Build a stone wall near a mast and watch its shadow; select a mast near a running
   generator and see the whole map dim.
6. Open the Engineer sheet: every term should add up to the margin, and the limiting direction should make sense (the 5 W hand-held
   usually limits, not the 25 W station).
7. Check the needs tab for "in touch with home".

The figures and the settings are in [D'thorga Radio Framework's README](../../mods/PhobosRadioFramework/README.md); the notes
for modders are in [Radio Framework for modders](../modding/radio-framework.md).

## Tested in game

The owner has not yet passed anything in this chapter ([the test list](../development/in-game-test-pass.md)).

Everything in this chapter is not yet tested in game.
