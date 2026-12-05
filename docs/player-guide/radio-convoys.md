# Radio on the road

**How caravans, convoys, aircraft and boats stay in touch with home, and how to build the relays and links that carry them further.** Part of D'thorga Radio Framework; convoys need Vehicle Framework.
[Back to Radio](radio.md). For a worked example, see [setting up a supply network](supply-network.md).

## Read this first (gotchas)

- **Not yet tested in game**: the owner has passed nothing in this chapter yet ([what has been](tested-in-game.md)).
- **Home needs a powered station with a mast.** That is what reaches furthest.
- **High ground between you blocks the call.** The convoy's line says so. Raise a mast, halt on a hill, put a relay on the high ground, or go round.
- **A relay has few channels.** A full one is passed over.
- **Aircraft and boats talk on bands of their own**, so home needs [two fittings for each](#aircraft-and-boats).
- **A relay mast with microwave dishes or an antenna on it cannot be taken down** until a caravan takes them off.
- **Distances are shown as a vehicle drives them**, about 30 km a tile. The radio counts a tile as 1 km, and says **on the radio's scale** where it shows that.

## How far it reaches

| Who is away | Reaches home's mast from about |
| --- | --- |
| **A caravan on foot**, with a hand-held worn or packed, and somebody awake | 12 tiles |
| **A convoy** with the dual-band radio, the remote control kit, or a boat's marine radio | 20 tiles |
| **The same, with a Datum's mast raised** at a halt | 26 tiles |
| **An aircraft** at 3,000 m | Over 200 tiles |

**Hills help**: small hills lift an antenna 30 m, large hills 100 m, mountains 300 m. Further still: [HF in a vehicle](radio-hf.md#hf-in-a-vehicle) and [satellites on the road](radio-satellites.md#on-the-road).

**In reach, they get:**

- **The in-touch mood**, the [evening call and the roll call](radio-people.md#company-on-the-air), and [advice by radio](radio-people.md#advice-by-radio).
- **Warnings of ambushes ahead**: getting away is a little likelier.
- **Airdrops and a medevac**, talked in by radio.
- **Other travellers' warnings**, even out of reach of home: a friendly caravan or town within about 3 tiles.

### See it on the map

**Select a convoy, a relay or your colony on the world map.**

| Press or select | You see |
| --- | --- |
| **A convoy or a relay** | A ring for how far it reaches on level ground, and a convoy's way home, hop by hop, **the weakest in amber** |
| **Radio** on a convoy or caravan | Each hop from the side: the hills, and **the ground that decides in orange**. **Show that ground** goes to it |
| **Radio coverage**, then the radio at the far end | Every tile coloured by how well it would reach this place: brighter is stronger, dark red too weak, unpainted past the horizon |
| **Radio coverage**, **Home, through relays** | Everywhere a call could get home from, through all your relays. A full relay is marked **pink** |
| **Radio coverage**, **Planner** | Every tile where a new relay mast or post would itself reach home |

## Relays

**A call may pass through up to two relays.** The convoy's line names them.

| Relay | How | Channels |
| --- | --- | --- |
| **Relay mast** | A stopped convoy or caravan presses **Put up a relay mast**: 60 steel, 4 components | 2 |
| **Radio relay post** | **Create outpost** with 120 steel and 8 components, and leave at least one colonist. A 20 m mast. **Put it on a hill** | 4 |
| **A vehicle** standing still, or left at a depot | A radio and the **repeater kit** | 2 |
| **An aircraft** in flight, or [holding station](aircraft-and-sling-loads.md#holding-station) | The **repeater kit** and the **dual-band radio**. It passes calls on from its height | 2 |
| **Another colony's station** | The **repeater** upgrade (25 steel, 3 components) | Its own |

- **Two channels carry five convoys talking by turns, or two vehicles driven by radio.** Orders to a vehicle push talk aside.
- **With Relay masts and radar sites wear and can be raided** on (it starts **off**), a mast stops after about a year until a convoy presses **Service the relay mast** (1 component), and raiders near home may knock it down.

### Talking home from a camp

**Fit the dual-band radio** (12 steel, 2 components; after local radio) to a vehicle. **Any colonist's hand-held on that map then talks home through it.** On your colonies' own maps the station serves, and you do not need it.

## Microwave links

**Two dishes aimed at each other join two of your places by a narrow beam.** A chain of them reaches as far as you care to build, and carries calls, [mail](radio-mail.md) and pictures.

1. Research **microwave links** (after software radio).
2. Build a **microwave dish** at each home, under open sky, with power (60 W). The **large dish** (80 W) is four times as strong each way.
3. Press **Microwave links**, then **Aim it at...** and pick the other place. The list says how fast it would run, or what is in the way.
4. Wait an hour.

**To go further**, put dishes on a **relay mast** (four) or a **relay post** (eight) between them: uninstall one at home, send it with a caravan, press **Fit a microwave dish** there. It needs no power there.

- **One dish serves one other dish.** A place in the middle of a chain needs two.
- **They see only to the horizon**: about 25 tiles between masts on flat ground, more from hills.
- **Up to twelve links count as one hop of a call**, so a convoy that reaches a joined mast reaches home.
- **The chain runs at its slowest link.**
- **On the map**: blue at full speed, amber slowed by rain, broken red while down. The alert **Microwave link down** says what to mend.
- **A dish under a roof does nothing.**

| Band | Fastest | In the rain |
| --- | --- | --- |
| **6 GHz** | 60 Mbit/s | Hardly notices |
| **10 GHz** | 168 Mbit/s | A downpour slows a long link |
| **24 GHz** | 336 Mbit/s | Steady rain cuts a long link, unless the dishes are large |

The game picks the fastest band that heavy rain does not cut. **Change band...** swaps it in four hours. The setting **Rain weakens microwave links** turns rain off.

<!-- generated: table microwave-upgrades -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Upgrade | Fits | What it does | Cost |
| --- | --- | --- | --- |
| **Dish tower** | Both, **only at home** | 20 m up. Two small dishes on towers see about 37 tiles over flat ground, and 20 without | 120 steel, 1 component |
| **One-watt radio** | Both | Ten times as strong, and far better in rain. **Fit one at both ends** | 10 steel, 3 components |
| **Troposcatter set** (after high-power amplifiers) | Large dish | Works past the horizon | 60 steel, 8 components, 2 advanced components |
| **Laser head** (spacer research **laser links**) | Both ends of a working link | Up to 10 Gbit/s in clear air. Rain, snow, fog or smoke sends it back to its band, so it is never worse. The dishes must truly see each other. **Calls and mail do not need it** | 15 steel, 3 components, 2 advanced components; 60 W |
<!-- end generated -->

**Past the horizon, by troposcatter:** fit a set to a **large dish at each end** and aim them as usual. It reaches about **120 tiles** over flat ground. Hills weaken it and do not stop it. It is slow (1 to 6 Mbit/s: plenty for
calls, mail and a camera) and draws **1,000 W more at each home**. A relay post can use one; a relay mast cannot.

## Road cameras

**See the road through a convoy's own camera, live.** Select a convoy on the world map and press **Road camera**. The vehicle needs the **remote control kit** or a [slow-scan console](#the-slow-scan-console); there is nothing more
to fit.

- **While home sees the road**, getting away from an ambush is **10 points likelier**, besides the 10 for a warning by radio. You need not have the window open.
- **At a halt it serves as the slow-scan camera kit** for [advice](radio-people.md#advice-by-radio), on a clean line.
- **While the window is open it holds its channels. Close it to free them.** Urgent calls, fights and orders to vehicles push it aside.
- **A weak signal** makes it coarse and jerky before it goes.

**It needs a clear signal and two channels at once.** The window says which way it comes, or what is missing:

| Way | What it takes |
| --- | --- |
| **Straight home** | A powered station with **two channels free**. Hand-helds at home use channels too, so the **terminal** with its four is the better home for it |
| **By a relay and microwave** | A relay mast or post near the convoy with a [data relay](radio-mail.md#how-fast-data-runs), joined to home by [microwave](#microwave-links), and a powered station there |
| **Through relays by radio** | Each with a data relay, and within a clear signal of the next. **A relay post has the four channels that takes; a relay mast has only two** and at best passes on half a picture |
| **By satellite** | A **linear-transponder** or **geostationary** one over the convoy, and home or a [far ground station](radio-mail.md#a-far-ground-station) that hears it too. A **satellite dome** on the vehicle helps most |

## The slow-scan console

**A passenger in a convoy drives a truck with nobody aboard.**

1. Make a **slow-scan camera kit** (machining table). Fit it as the **slow-scan console** at the vehicle workshop, after remote vehicle control: the kit, 10 steel and 1 component.
2. The vehicle also needs a voice radio.
3. Seat a **passenger** with **Remote operation** work ticked. The driver and gunners cannot do it.
4. **Right-click a place on the world map for the crewless truck**, which needs a working **remote control kit**.

- **The signal must be clean**, through relays too.
- **One passenger drives up to two trucks.**
- **If they tire or lose the signal**, the truck stands still, and after an hour does what its **If the link is lost** button says.
- It draws 1.5 A on the battery, and works only with that load on.

## Calling a loop vehicle for a load

**A colonist with a hand-held calls the nearest loop vehicle with a loading grab** when they are at least **60 cells** from its drop-off with **4 or more loose stacks** it gathers round them. It finishes at its stop, comes, loads, and
goes back to its loop. Once a day for each colonist. Setting: **Colonists call a loop vehicle for a load**, on.

## Aircraft and boats

**Hand-helds and a station's built-in whip cannot work their bands.** Fit two things at home:

| | On the desk or terminal (Upgrades) | On a mast on its coax |
| --- | --- | --- |
| **Aircraft** | **Aviation transceiver**: 20 steel, 4 components | **Aviation antennas**: 25 steel, 1 component |
| **Boats** | **Marine transceiver**: 15 steel, 3 components | **Marine antenna**: 15 steel, 1 component |

**Every aircraft comes with its aviation radio (10 W), and every new boat with its marine radio (25 W).** A boat from before keeps its dual-band radio; a mechanic can swap it on the Fittings tab. **Comms** on the Systems tab reads
**in touch** when it works.

**In flight**, select the aircraft on the world map:

- **Its panel says whether it reaches home, and by which radio.** The dual-band radio and an HF set count too.
- **Call a faction** calls any town its radios reach. Few towns have an aviation radio, so **a dual-band radio or an HF set reaches more of them**.
- **Beyond its own reach, a [geostationary satellite](radio-satellites.md#which-satellite-to-launch) carries it home.**

With these fittings you also hear [other factions' pilots](radar.md#what-flies-over-your-part-of-the-world).
