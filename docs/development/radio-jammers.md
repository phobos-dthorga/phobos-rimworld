# Radio jammers we build: from barrage to a chosen slice of a band (6 Dec 2026)

**Status (6 Dec 2026):** research and record only: nothing here is built. Each slice waits for the owner's word, and leans on the
one emitter model in [three frameworks to gather](frameworks-to-gather-2026-12-06.md) (built: slices 8 and 9). **Slice 14 (JAM1, JAM2,
JAM12) waits for its paid art**: the jammers and the console stand in the game world, so their pictures are paid, and nothing of ours
ships with stand-in art (the owner's rules). The night's go (6 Dec 2026) said to build it only if this record allowed that without
art; it does not, so **the art list and its cost are below, with a decision card**, and the round moved on to slice 15. Slices 18 and
20 need slice 14, so they wait with it.

The owner, 6 Dec 2026 [O]: **"So... pirate stations. What if we not only made our own jammers, but we made more higher-tech ones,
possibly upraded ones at that, which could selectively jam particular frequencies? And we could make the UIs strikingly visual too, so
that they are a really nice feature in their own right."**

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [S] a figure from a named source;
[authored] a gameplay figure of ours.

## Before you start

- **No jammer building exists.** Today's jammers are all on vehicles: the Busbar generator set's jammer mast (`GroundJammer`,
  `UpgradeTree_GeneratorSet.xml:135`; all bands, 400 W radiated), the radio jamming pod for any aircraft (30 to 512 MHz, 150 W;
  `RadioJammerPods.cs`), and the Prowler through our tie-in.
- **Jamming is noise, not a switch**: a jammer's power is spread over the bands it covers, a receiver takes its share by its own
  bandwidth, and a link is "jammed" when its noise floor rises more than 6 dB (`src/PhobosRadio/Physics/Jamming.cs`,
  `NoiseService.JammingDbm`, `jammingRaisesFloorDb`). **Fewer bands means more power in each.**
- **Jamming by whole band already works** (`RadioJammer.Bands`, from the 6 Dec 2026 round's slices 8 and 9 the one `Emitter` shape's `mhz`; `RadioJamming.BandsIn` turns MHz ranges into whole bands by their
  centre). **A slice of a band cannot be jammed today**: channels are capacity, not frequency (`StationChannels`), so a net has no place
  inside its band.
- **A pirate station has no band of its own**: the check that spares a colonist from its broadcast always uses the VHF band
  (`RadioPropaganda.cs:113`, `rules.callOutBand` = `PhobosRadio_VHF`). A jammer must cover VHF to stop one today.
- **Found on the way: the barrage is about 10 dB weaker than designed.** A jammer naming no bands spreads its power over every band
  people talk on (`NoiseService.AllBandsSpanHz`). Summed from the band Defs (6 Dec 2026): VHF 4 MHz, UHF 20, air band 19.025, military
  UHF 174.975, marine 6.025, the nine HF bands 3.45 together: **about 227.5 MHz**. [Electronic warfare](electronic-warfare.md) (EW1's
  as-built row) quotes 24 MHz, from before the aviation, military and marine bands came. 10 × log10(227.5 / 24) ≈ **9.8 dB less per
  hertz**. Nothing is wrong in the code; the figure in the record is old, and every all-bands jammer (the Busbar mast) is that much
  weaker than when it was balanced. **The owner's card: keep the physics** (below).
- **Our own radios in a jammed band are drowned too** (the owner's card of 27 Nov 2026, EW5: "noise is noise"). The top tier here
  changes that, on the owner's new card.
- **The owner prefers the keyboard to the mouse**: the console works fully from the keyboard.

## The owner's cards (6 Dec 2026)

Each card as put: the chosen option first, then the others.

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **How fine a jammer picks** | **Bands, then slices of a band**: the first tier jams everything, the next picks whole bands, the top tiers jam a slice of one band (a spot jammer) and can follow a signal that moves. Each net gets a place inside its band, so a slice hits some nets and misses others. A moderate change to the radio's model | **Whole bands only**: tiers differ by power, bands at once, antenna and aim; no change to channels. **True frequencies everywhere**: every net, station and jammer a real frequency in MHz on every dial; reverses "channels are capacity" and touches every radio screen |
| **Sparing our own radios** (EW5 asked again) | **A gap as the top tier**: noise is noise for every ordinary jammer; only the top research tier can leave a gap for our own nets, as real jammers protect chosen frequencies, at a cost in power and a set-up for each net protected | **Noise is noise, always**: spare your radios by jamming bands you are not using, or moving your nets first. **A gap from the first jammer**: every jammer spares our nets automatically |
| **The barrage, about 10 dB weaker than designed** | **Keep the physics**: a barrage really is thin when it covers more bands, which is the reason to build band and spot jammers; only the old record's figure is corrected. The Busbar mast still drowns nearby radios, over a shorter reach | **Raise the mast's power** about ten times, to jam as far as designed (more than a truck plausibly carries). **The mast jams its old bands only** (2 m, 70 cm and HF, about 27 MHz); the aviation, military and marine bands need a band jammer |
| **Mock-up pages** | **None** [O]: "No need for a mockup, we have a central framework for the UI now, I kind of know what to expect, and I've been extremely happy with everyone of your designs so far ^ ^" | A working page for the console; one for the satellite planner; both |

**EW5 is amended**: noise is noise for every jammer below the top tier ([electronic warfare](electronic-warfare.md)).

## The jammers (JAM1 to JAM7)

Every power and figure [authored], sized against the vehicles' jammers above. Buildings need power from the grid like any other.

| Row | Tier | What it does | Notes |
| --- | --- | --- | --- |
| JAM1 | **Barrage jammer** (a building) | Everything at once, thinly: about 227.5 MHz of spread | The simplest, the weakest per hertz. Research: the same as the Busbar mast's (Microelectronics basics) |
| JAM2 | **Band jammer** | Picks one or more whole bands | Picking only the 2 m band puts all of it into 4 MHz: about 17.5 dB more per hertz than the barrage |
| JAM3 | **Spot jammer** | A slice of one band, from one channel wide to a few MHz | Needs JAM8. A slice over an enemy's net and not ours spares us without the gap |
| JAM4 | **Follower** | Listens across a band, finds who transmits (direction finding, EW12), puts its spot on them, and moves when they move | The answer to frequency hopping (EW23), and hopping is the answer to it |
| JAM5 | **The protected gap** (top tier) [O] | Leaves our own nets in a jammed band clear | A notch costs power (a share of the jammer's output, [authored]) and **a set-up for each net protected**: a colonist's job at the jammer, which knows only the colony's own nets. A net moved to a new place needs setting up again |
| JAM6 | **Aimed antennas** | A beam that jams one way more than the others (EW24) | Uses the antenna patterns electronic warfare left for later; the Yagi (`CompYagi`) is the first |
| JAM7 | **Radar jammer** | Noise against other factions' radars, by the burn-through sum (RD5) | Hides our aircraft near home from enemy stations (`EnemyRadars`) |

**Upgrades** (JAM11, by the shared rule that an upgrade is drawn on the thing it is fitted to): power amplifier stages, cooling
(a jammer runs hot: a duty limit before it must rest [authored]), a taller mast, aimed antennas, and the follower's receiver.

## The model changes (JAM8 to JAM10)

| Row | What | Notes |
| --- | --- | --- |
| JAM8 | **A net has a place in its band** | Each station's channels sit at a place inside their band: seeded from the station at first (stable, saved with it), and settable by the player on the station [A]. **Channels stay capacity**: the place only says which slice of the band they occupy. A receiver's jamming share becomes the overlap of its channel with the jammer's slice: inside the slice, all of a much denser noise; outside it, a small spill [authored] |
| JAM9 | **A pirate station has a band and a place** | Its broadcast is on a band and at a place of its own (seeded per faction [A]: HF for a far one, VHF for a near one), shown on the console; the check that spares a colonist uses it, not the fixed VHF |
| JAM10 | **Over-printing** | A jammer may play our own broadcast over a station instead of noise: listeners hear ours, which counts as the counter-broadcast of the propaganda rules (PP4 in [orbit bounce, SSTV, propaganda](radio-eme-sstv-propaganda.md)), without an evening on air |

## The console (JAM12)

A console building beside each jammer (or one for several, linked by cable [A]), opening a window on the UI kit's picture pieces
(GAT11 in [three frameworks to gather](frameworks-to-gather-2026-12-06.md)). **Built to be striking** [O]:

- **The whole spectrum on one strip**: every band as a panel, HF to UHF, each scaled to show its nets as glowing peaks (ours, friends',
  enemies', strangers', in the scope's colours), the noise floor as a living line.
- **A waterfall** under the selected band, time flowing down, so a hopping net shows as a staircase and a follower's spot as a bright
  trail after it.
- **Jam bars** laid over the strip, one per jammer, moved and widened with the keyboard (arrow keys, with modifiers for width) as well as
  the mouse; power per hertz shown in the bar's brightness.
- **Who is drowned**: a list of every net in reach with its signal and noise in dB and an S-meter, marked ours, friend or enemy, with
  the protected gaps cut visibly out of the bars.
- **Heat and duty**: a gauge per jammer, and its rest when it overheats.
- **A bearing rose** for aimed antennas and the follower's lock.

## Risk and settings

- **Allies resent our jamming**: an allied town whose radios we drown for long loses goodwill (`SettlementRadios` knows which towns talk).
  Gradual and warned (the console lists them, and a message comes first). Moderate [A]: **a setting, on by default**.
- **Our jammer can be found**: a jammer is an emitter (GAT5); other factions find it by direction finding (EW15, RD17) and may come for it.
  Seen coming (a message when they take a bearing on it). Moderate [A]: **a setting, on by default**.

## The four questions

- **Lets the player** build jammers, from a blunt barrage to a spot that follows one net; silence a pirate or propaganda station;
  drown raiders' radios and calls for help (EW17, EW18), drop pods' navigation (RD20) and a siege's spotting (RD21); hide aircraft from
  radars; and, at the top tier, keep their own nets clear.
- **Stops them** jamming for free: power, heat, research, and their own radios drowned below the top tier; allies take offence; the
  jammer can be found.
- **Changes** radio from listening into a contest: where your nets sit in a band matters, a hopping net beats a spot, a follower beats a
  hopping net.
- **What outside notices**: allied towns (goodwill), enemy factions (they find the jammer), raiders (their calls and radios), pirate and
  propaganda stations (silenced, or over-printed), the colony's own radios (drowned below the top tier).

## Cost

- **Jammer buildings** register as emitters, read by the radio's noise snapshot about once a second, as today's vehicle jammers are.
- **Slices** (JAM8) add one overlap test per receiver and jammer when a link is worked out; links are worked out only when something
  changes or someone looks, as now.
- **The follower** looks for transmitters on the same rare tick as direction finding, only while it is switched on.
- **The console** draws only while open; its waterfall's picture is updated a few times a second while open [authored], never closed.
- **Owed before building**: a `python scripts/perf.py` recording with several jammers on (ask the owner first).
- **Art**: a picture each for the jammer buildings and the console (paid art, about US$1 for a family of pictures at earlier rounds'
  prices; the cost is stated and agreed before any is made). The list for slice 14 is below.

## The art slice 14 needs (6 Dec 2026)

Paid, in-world pictures (the owner's rule of 22 Nov 2026), two tries each, at the 25 Nov 2026 round's real price of about US$0.055 a
1024-pixel picture with references (its ceiling 0.149). Nothing is made until the owner agrees the cost (the decision card
`jammer-art`).

| Picture | Size in game [A] | Facings | Notes |
| --- | --- | --- | --- |
| **Barrage jammer** (JAM1) | 2 x 2 | one (it looks the same from every side) | A cabinet of amplifiers under a short wideband mast (a discone or log-periodic), cables to the ground; the Busbar mast's look, standing alone |
| **Band jammer** (JAM2) | 2 x 2 | one | The barrage's frame with banks of filters and a band-switch panel; set apart by its antennas, one per band picked |
| **Jammer console** (JAM12) | 2 x 1 | south, east, north | A desk with two screens (the spectrum strip and its waterfall), a keyboard and a power-per-hertz meter; drawn like the radio's station desks |

**Cost: five pictures (one, one and three), two tries each: about US$0.55, at most US$1.50 at the ceiling.** The upgrade overlays
(JAM11: amplifier stages, cooling, a taller mast, aimed antennas, the follower's receiver) come later, with their own list. The console's
button icons (open the console, pick bands) are not paid: they go to a local night run with the other icons.

**Made on the owner's card of 6 Dec 2026, "Buy them, up to US$1.50"**: the request is `assets/phobos-radio/requests/jammers-paid.json`
(`gpt-image-2`, medium quality, references our radio mast, amplifier and HF station desk, all our own art). The barrage jammer was the
pilot, one try first, looked at at native size, then its second; the band jammer and the console's south facing two tries each. **Six
tries, US$0.29**, against US$1.50. Each is offered on the Picks page; the console's east and north facings are made from its pick, by a
reference edit of it, when slice 14 is built. Not yet picked.

## An order of slices [A]

1. GAT5 and GAT7 (one emitter model) from [three frameworks to gather](frameworks-to-gather-2026-12-06.md).
2. **Barrage and band jammers** (JAM1, JAM2) with the console's first form (JAM12) and the allies' setting.
3. **Places in a band** (JAM8), the pirate's band (JAM9), and the **spot jammer** (JAM3).
4. **The follower** (JAM4), with direction finding (EW12).
5. **The protected gap** (JAM5), over-printing (JAM10), aimed antennas (JAM6) and the radar jammer (JAM7).
