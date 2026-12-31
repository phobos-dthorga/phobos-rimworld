# HF radio

**HF is the long-distance radio: a tile or two along the ground, and round the world by the sky while a band is open.** Part of D'thorga Signals and Society. [Back to Radio](radio.md).

![A tall lattice tower with long wires strung from it under a green aurora at night](banners/radio-hf.png)

## Read this first (gotchas)

- **Put HF antennas far from machines.** Noise is far worse on HF than on VHF ([cures](radio.md#noise-and-how-to-cure-it)).
- **Bands open and shut with the hour, the season and the sun.** Look at the **HF bands** tab before you blame the antenna.
- **A thunderstorm drowns the low bands** until it has moved off ([storms](#thunderstorms)).
- **A wire antenna needs its whole length clear**, and turns as you place it.
- **An HF antenna carries one call at a time.** A second is worth having if your colonists like contests.
- **In a vehicle, a set with no antenna does nothing.**
- **At 100 W or more**, an antenna within 10 cells of the radio room locks up the digital computer, and one within 15 cells of a television annoys whoever watches it. Move it, or fit **ferrite chokes** for the first and a
  **harmonic filter** for the second.

## Your first HF station

1. Research **HF radio** and build an **HF station** indoors.
2. Build an antenna outside and run ordinary coax to it. **A 40 m or 20 m dipole is a good first one.** Short of room, take the **trap vertical**: one cell, nearly every band.
3. Open the **HF bands** tab.
4. Right-click the station with a colonist to call whoever you reach. **Towns answer anywhere on the planet.**

- **Roughly, with 100 W and a beam**: a town 500 to 3,000 km away most of the day; 4,000 to 8,000 km only at good hours, and better when the sun is busy. [Morse](#morse) reaches much further than speech.
- **A rare station's letter or a DX expedition's**: a colonist calls it from their **Radio calls** or by right-clicking the HF station
  ([how](radio-log.md#how-to-work-a-rare-station)).

## Thunderstorms

**Lightning crackles on every HF band, worst on the low ones.** 160 m and 80 m are lost under a storm. On 15 m and 10 m a strong signal may still get through.

- **Go up in frequency, or wait.** It fades over about 7 hours as the storm moves off.
- **With a barometer or a thermometer screen, you hear it coming**: the static grows for hours before, and the radio log says about how long you have. It hears storms the forecast missed.
- **Places within about 290 km hear it too**, so a town near your storm may not hear you.
- **A noise blanker does not help.** VHF, UHF and microwave hear none of it.
- Select an HF antenna to see how much noisier its band is. Setting: **Thunderstorms crackle on HF**, on.

## Which antenna

| Antenna | Bands | Room | Good for |
| --- | --- | --- | --- |
| **Dipole** | One each (below) | 4 to 80 cells | The best plain antenna for its band |
| **Trap vertical** | 80 m to 10 m | 1 cell | Along the ground, and far places |
| **Long wire** | Every band | 15 cells | Cheap; a few decibels below a dipole |
| **Inverted L** | 160 m and 80 m | 30 cells | The top band without 80 cells |
| **Yagi beam** | 20 m to 10 m | An 18 m tower | Far calls: five times a dipole where it points, and weak behind. Its rotator turns by itself to the call in hand; its button also sweeps, or seeks the weakest call |

| Band | When it is good | Flat dipole | Inverted V (1 dB less) | Shortened (several dB less) |
| --- | --- | --- | --- | --- |
| **160 m** | Night, above all in winter. Along the ground by day | 80 cells | 57 | 27 |
| **80 m** | Night | 41 | 29 | 14 |
| **40 m** | The region by day, far by night | 21 | 14 | 6 |
| **30 m** | Rarely shut | 14 | 10 | |
| **20 m** | Far by day; skips over places close in | 11 | 7 | 4 |
| **17 m** | Far by day | 8 | 6 | |
| **15 m, 12 m, 10 m** | Far by day, in the years when the sun is busy | 7, 6, 5 | 5, 4, 4 | |

- **Along the ground, only an upright antenna reaches**, a tile or two, much further over sea.
- **Height**: on the short bands a low dipole serves the region and a high one far places. On 160 m and 80 m every metre helps everywhere.
- **The station's pane shows each antenna's SWR** by band. Beyond the tuner, power comes back and is lost.
- **Damage does not weaken an antenna's signal.** Below half its hit points a wire antenna shows soot and tears until it is repaired past
  half. A destroyed antenna is gone, and its link with it.
- **The manpack radio** is worn like a hand-held: 20 W and a tall whip. Fair on 20 m to 10 m, weak on 40 m, hardly there below.

### Antenna upgrades

**Select an antenna and press Upgrades**: each is drawn as it will stand, with what it does for places 5, 30 and 80 tiles away.
**See every one, with pictures, in [the catalogue](signals-upgrades.md).**

<!-- generated: table hf-antenna-upgrades -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Upgrade | Fits | What it does | Cost |
| --- | --- | --- | --- |
| **Telescopic mast** (15 m) | Every dipole, the inverted L, the long wire's far end | Higher, cheap and quick | 30 steel; 60 for two |
| **Lattice tower** (25 m) | Every dipole, the inverted L | Higher still | 200 steel, 2 components; double for two |
| **Fan wires** | Flat and V dipoles, 80 m to 12 m | One antenna for the higher bands too, each a little weaker | 5 to 40 steel |
| **Upright feed** | Flat and V dipoles on 160 m and 80 m | Low and far by night, and more of your own noise. A switch changes it back | 30 steel, 2 components |
| **Reflector wires** | The same | Stronger close by, above all over dry ground. Nothing while fed upright | 40 steel |
| **Capacity hats** | Shortened dipoles | Less lost in the coils | 10 steel |
| **Superconducting coils** (spacer research **superconducting radio**) | Shortened dipoles | As good as full size. Hats then add nothing. 80 W up the coax | 20 steel, 10 gold, 2 advanced components |
| **Full radial field** | Trap vertical, inverted L | Stronger on every band | 40 steel |
| **Counterpoise wires** | Long wire | Stronger on every band | 15 steel |
| **Taller tower** (27 m) | Yagi | Lower and further | 120 steel, 1 component |
| **Longer boom** | Yagi | Stronger where it points, quieter behind | 80 steel, 2 components |
<!-- end generated -->

### Station upgrades

<!-- generated: table hf-station-upgrades -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Upgrade | What it does | Cost |
| --- | --- | --- |
| **Morse key** | Keeps a convoy in touch far beyond voice ([Morse](#morse)) | 8 steel, 1 component |
| **Second transceiver** | Two channels instead of one | 20 steel, 2 components |
| **ALE controller** | A call nobody hears wakes the colonist on call | 10 steel, 2 components |
| **Speech processor** | Your speech is heard as if with twice the power | 5 steel, 1 component |
| **Diversity reception** (after the second transceiver) | 3 dB easier to hear. **Needs two antennas that both work the band** | 10 steel, 2 components |
| **Harmonic filter** (after linear amplifiers) | No more complaints from the television. **With an amplifier, fit it on the amplifier** | 10 steel, 1 component |
| **Beacon monitor** | Hears which far places come in ([below](#is-the-band-open)); digital needs it for the right time | 10 steel, 2 components |
| **MF receiver** (also on the base station and radio terminal) | Hears ships' medium waves, 518 kHz and 2 MHz, through an **MF whip** on a mast on its coax ([the coast station](#the-coast-station-and-the-medium-waves)) | 10 steel, 2 components |
<!-- end generated -->

There is no receive preamplifier for HF.

## Is the band open

**The HF bands tab** of the station answers it:

- **The board**: each band against each distance, now. **Filled: speech gets through. Outlined: only Morse. Dark: shut.** A grey band name means this station has no antenna for it.
- **The day**: click a distance to see when each band is open that far, hour by hour.
- It is worked out for 100 W and a plain dipole at both ends. Better antennas reach further.
- **What your beacon monitors heard**, below it, is the same for the last 15 days as it really was. The brighter a box, the more days.
- **The beacons**: 18 far towns send on 20 to 10 m, each with four dashes at 100, 10, 1 and 0.1 W. **A mark for each dash you hear**: all four means an excellent path. Click one to find its town.

**On the world map**, a rose round your colony shows how far each band reaches. Three more pictures are in the mod's settings, all off at first: **the grey line** (day meets night, and HF often opens along it), **skip zones**, and **the
beacons heard**.

**A solar flare** blacks out HF by the sky on the sunlit side. The night side, the ground and VHF carry on.

**A large nuclear blast darkens the sky over it for hours.**

- **Only the biggest do it**: Dubs Rimatomics' high yield (about 400 km round it), and the missile mod's extinction-class warhead
  (about 800 km). Small nukes leave the sky alone.
- **HF by the sky through the area grows weak, then fails.** A letter says where.
- **The low bands are hit hardest and come back last**: 80 m after about 7 to 13 hours, 20 m after about 1 to 5. The HF bands tab says
  when this station's lowest and highest bands come back.
- **Nothing is broken, and nothing is lost**: mail held on the way waits for the sky, and it all clears by itself.
- **To try it**, the dev menu's **Nuclear sky blackout over this home** darkens the sky without striking anything.

**An over-the-horizon radar can look at the true sky for you, or fill the bands with noise**: see [its job](radar.md#its-job-the-air-or-the-hf-bands).

## The coast station and the medium waves

**Ships listen on two medium waves**: 518 kHz, where coast stations send forecasts and warnings, and the 2 MHz marine calling band.

- **To hear them, fit the MF receiver** to a base station, a radio terminal or the HF station, **and the MF whip to a mast on its coax**
  (after HF radio; 10 steel, 1 component). **Both only listen.**
- **To send on them, build a coast station** (after HF radio): a tall mast on a 2 by 2 pad, with its transmitter hut and a desk. It sends a
  kilowatt. At night and in fog a red light burns at the top of its mast, 30 m up.
- **Build it near the shore.** By day its signal runs along the sea for hundreds of kilometres, much less far over land. By night it
  also comes down from the sky, farther away.
- **It sends your sea forecast to the ports nearby, every 4 hours**, reading as far ahead as your best harbour board
  ([the harbour](harbour.md#sea-forecasts-for-the-ports)). With only the chalkboard it sends nothing.
- **No distress calls come on these two.** A [coaster in trouble](radar.md#coasters-at-sea) calls on the marine channel (VHF).
- 518 kHz has no row on the HF bands board.

## HF in a vehicle

**Fit an HF set and an HF antenna** (Fittings tab; every powered land vehicle, boat and aircraft has both places). Home needs an HF station with an antenna on a shared band.

<!-- generated: table hf-vehicle-sets -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column, the Needs column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| HF set | What it does | Cost | Needs |
| --- | --- | --- | --- |
| **HF rack set** | Voice. No tuner, no key. 25 kg | 60 steel, 8 components | HF radio |
| **HF mobile set** | Voice, a tuner, a Morse key. 5 kg | 30 steel, 10 plasteel, 14 components | HF radio |
| **HF compact all-mode set** | Voice, tuner, Morse, digital, a noise blanker, and **works with nobody aboard**. 2 kg | 20 plasteel, 8 gold, 10 components, 4 advanced components | Software radio |
<!-- end generated -->

<!-- generated: table hf-vehicle-antennas -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Antenna | How good | Cost |
| --- | --- | --- |
| **HF whip** | Poor; very weak on 80 m. Works on the move | 15 steel, 1 component |
| **Motorised HF whip** | Clearly better on every band, and needs no tuner | 25 steel, 5 plasteel, 6 components |
| **HF halt wire** | The best, **only standing still**, and it wants a tuner. By the sky only | 20 steel, 10 cloth, 1 component |
| **HF wire aerial** (aircraft) | Poor, always up | 10 steel, 2 components |
<!-- end generated -->

- **The convoy tries its ordinary radio first**, then HF by voice, Morse and digital. Its Radio button names the band.
- **Somebody aboard must be able to talk**, unless the set is the compact one.
- **From a camp**, the vehicle passes on a hand-held's call by HF where its dual-band radio cannot reach. Somebody must sit in it, unless the set is the compact one.
- **Call a faction** from the road: select the convoy on the world map. A trader, aid or a supply drop goes to your nearest colony; **help with a breakdown goes to whatever is stuck**.

**A parked vehicle is a small radio station**, on any map, with an HF set, dual-band, aviation or marine radio.

- People aboard use its **Call a faction** button, or **right-click the vehicle** with a colonist.
- It runs on its own battery: **keep one such truck for a power cut**, parked away from machinery.
- If the button is greyed out and says its radio is gone, fit one on the Fittings tab.

## Morse

**Morse reaches three to four times as far as speech.**

- **Fit the Morse key** to the desk, terminal or HF station, and the **Morse key** fitting to a convoy's vehicle. An **HF manpack** has its own.
- **It goes straight, not through repeaters.**
- **A convoy in touch only by Morse** keeps the mood, and advice closes a quarter of the gap. No lessons or chats.
- **It carries a whole call to another faction** where speech is too weak. The caller needs a [callsign](radio-people.md#getting-good-at-it) (12 hours on the air), and keys for about half an hour first.
- **Who listens matters**: whoever has most hours on the air copies the weakest signals.

## Digital messages

**When neither voice nor Morse gets through, digital may**: it is decoded about 31 dB further down than speech.

- **Fit the digital interface** to the HF station or terminal. The desk needs the **all-mode transceiver** first. Add a **beacon monitor**: without the right time it is a little weaker.
- **It carries only a few words**: a convoy with an HF manpack or compact set stays in touch, and a far town takes a request or a check-in. No advice or chats.

For letters, see [mail by HF](radio-mail.md#by-hf-across-the-planet).

<!-- guide covers: PhobosRadio_HfStation, PhobosRadio_Manpack, PhobosRadio_HfRadio -->
<!-- guide covers: PhobosRadio_Dipole*, PhobosRadio_HfYagi at which-antenna -->
<!-- guide covers: PhobosRadio_CoastStation at the-coast-station-and-the-medium-waves -->
<!-- guide covers: PhobosRadio_HfInvertedL, PhobosRadio_HfVertical, PhobosRadio_HfLongWire, PhobosRadio_PackedWireAntenna at which-antenna -->
<!-- guide covers: PhobosRadio_HfData at digital-messages -->
