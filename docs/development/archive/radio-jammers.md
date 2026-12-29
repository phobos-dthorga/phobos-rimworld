# Radio jammers we build: from barrage to a chosen slice of a band (6 Dec 2026)

**Status (6 Dec 2026):** **slice 14 is built** (JAM1, JAM2, JAM12's first form and the allies' setting; Radio 0.247.0, Framework 0.496.0, test row 1977; see [slice 14 as built](#slice-14-as-built-6-dec-2026)), with the owner's picks of its pictures. **Slice 18 is built** (JAM3, JAM8, JAM9; Radio 0.248.0, test row 1980; see [slice 18 as built](#slice-18-as-built-6-dec-2026)), the spot jammer as an upgrade on the band jammers, by the owner's choice. **Slice 19 is built** (JAM4, the follower; Radio 0.263.0, test row 2019; see
[slice 19 as built](#slice-19-as-built-7-dec-2026)), with direction finding (EW12) before it. JAM5 to JAM7, JAM10 and JAM11 are built in slice 20 ([as built](#slice-20-as-built-8-dec-2026)). **Slice 21 is built** (our jammer can be found; Radio 0.327.0, test row 2100; [as built](#slice-21-as-built-8-dec-2026)). **Slice 23 is built** (frequency hopping, EW23; Radio 0.328.0, test row 2101; [as built](#slice-23-as-built-frequency-hopping-8-dec-2026)).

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
  UHF 174.975, marine 6.025, the nine HF bands 3.45 together: **about 227.5 MHz**. [Electronic warfare](../signals-and-defence/electronic-warfare.md) (EW1's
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

**EW5 is amended**: noise is noise for every jammer below the top tier ([electronic warfare](../signals-and-defence/electronic-warfare.md)).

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

## Slice 14 as built (6 Dec 2026)

Radio 0.247.0 and Framework 0.496.0; test row 1977. Everything below is as built, untested in game. Every figure is authored [A].

- **Four jammers, not two** (the owner's comment on the picks: "the one selected is the heavy-duty model and the other is a lighter, less
  powerful, one"). Each picture's try 1 is the heavy-duty model, try 2 the light one (`Jammers.xml`):

  | Jammer | Sends | Covers | Draws while sending | Hot after | Research |
  | --- | --- | --- | --- | --- | --- |
  | Heavy barrage | 2,000 W | every band (about 227.5 MHz) | 5 kW | 8 h | Microelectronics basics, high-power amplifiers |
  | Light barrage | 400 W (the Busbar mast's) | every band | 1 kW | 16 h | Microelectronics basics |
  | Heavy band | 1,000 W | up to 3 whole bands | 2.6 kW | 10 h | Software radio, high-power amplifiers |
  | Light band | 150 W (the aircraft pod's) | up to 3 whole bands | 400 W | 20 h | Software radio |

  Three bands because each picture has three aerials. The band jammers start on the 2 m band, where pirate stations are heard today (JAM9).
  The record's research line said the barrage's is the Busbar mast's; the heavy models add high-power amplifiers, and the band jammers
  take software radio for their filter banks [A].
- **How they reach the radio**: `CompJammer` keeps its state; `Jammers` (Radio, `Services/Jammers.cs`) keeps the list as they are built and
  taken down, and registers one source on D'thorga Framework's emitter list, so the noise snapshot hears them as it hears every jammer (GAT5,
  GAT7). A band jammer's frequencies are one narrow range at each picked band's centre, kept per set of bands, so the radio's cache of the
  bands a list covers (`RadioJamming.BandsIn`, by list) holds. Map jammers drown radios on their own map only, as the vehicles' do.
- **Changed in Radio 0.559.0** (slice ms-s8.4, the owner's card ms-radio-heat): its heat is a temperature on the machine model, and too hot it sends at a
  quarter of its power instead of resting ([as built](../machines-and-chemistry/machine-systems.md#the-big-transmitters-heat-as-built-slice-ms-s84-27-dec-2026)). The next point is how it was first built.
- **Heat and duty** (from JAM12's gauge and JAM11's cooling): heat rises while it sends and falls otherwise; at its limit it rests until 30%,
  with a message. On standby or resting it draws a tenth of its power. **Every jammer starts on standby**, as the carried radars do (the
  owner's card of 6 Dec 2026 for radars, carried over [A]).
- **The console** (`Window_JammerConsole`, a kit panel): the spectrum strip (`KitSpectrum`), every band a panel from 160 m to military UHF,
  sorted by frequency; the colony's stations as green peaks (bright while they send), allied towns drowned as amber peaks, each jammer as a
  red bar as bright as its power per hertz (on a scale from -60 to -30 dBW a hertz, for the picture only), dim for one on standby; the floor
  line rising with the jamming at the console. Under it a waterfall (`KitWaterfall`) of the picked band, four rows a second while the game
  runs, our stations' streaks only while they send. Then the jammers (send or standby, the picked band jammed or freed, refusals with their
  reasons) and **who is drowned**: each of our stations' bands that a jammer makes 1 dB or more noisier, with a meter and "drowned" past
  the radio's 6 dB (`jammingRaisesFloorDb`), and the allied towns. **Keys**: left and right, up and down, Space, Enter. A net's place
  across its panel is fixed from its number until JAM8 gives nets places; it is a picture, not a frequency. The console holds the map
  still while open, as the telescope does, since its arrow keys are its own (a named exception to the kit's window flags).
- **One console serves every jammer on its map** [A], for the cables a real one would run. It needs power to open.
- **Allies resent our jamming** (`GameComponent_PhobosJammedAllies`, the setting on): once an hour, a friendly or neutral town that talks on a
  band one of our sending jammers covers, within 1.5 tiles for its nearby radios or 8 for its HF (by the sky), is drowned; after 6 hours its
  faction is warned of, then loses a point of goodwill every 6 hours, never below 0, and the count runs down an hour at a time once it
  stops (all in the radio rules, authored). **A simplification, labelled**: reach in tiles stands for the horizon and the sky, not a sum.
- **Not built in this slice**: the jammer being found by other factions (its own setting, with direction finding); the bearing rose (JAM6);
  the protected gaps (JAM5). **The pictures**: the console's east and north facings are its south pick turned by script (a plan view from
  straight above turns whole), as the paid-image rules' step 8 says, so nothing more was paid; a reference edit is for the owner's eye, if
  the light looks wrong turned. **The radio's own Waterfall tab** moved onto `KitWaterfall` in Radio 0.247.1 (GAT11), on the owner's go,
  so there is one waterfall; the console keeps its list of jammers, filled again only when one is built or taken down.
- **Cost**: as the record's "Cost" above. The list is kept, never searched for; the allies' check runs hourly and does nothing while no
  jammer of ours sends; the console costs nothing shut. **A `python scripts/perf.py` recording with several jammers on is owed** (ask the
  owner first).

## Slice 18: the design before building (6 Dec 2026)

The owner's go, 6 Dec 2026: "Go ahead with slice 18, spot jammer as an upgrade." Written before the code, as the radio's rule asks
(performance first, the cost stated before building). Every figure [A] unless marked.

- **A net's place (JAM8)**: each station's nets sit at one of 16 places across each of its bands [A], from low to high, seeded from the
  station's number and saved with it once moved. One place serves all its bands, a labelled simplification: a real station would pick a
  frequency in each. The net is as wide as its channels side by side (the station's channel count times its band's channel width).
  **Channels stay capacity**: the place only says where in the band they sit. The player moves it on the station, from a button that
  lists the places with the frequency each gives on the station's first band (keyboard: the menu's own keys).
- **What a slice does to a receiver**: a jammer's power spread over its slice; a receiver on a net hears the share of its own bandwidth
  that falls in the slice (the overlap of the net with the slice, as a fraction of the net, since a call may be on any of its channels),
  and a spill outside it 40 dB below the slice's density [A] (a real exciter's skirts). A receiver whose net has no place known to us
  (a town's radios, another mod's building calling out, a hand-held off every net) hears the average over the band: the slice's share
  of the band. **A whole-band or barrage jammer is unchanged**: the slice rules touch only jammers whose range lies inside one band and is
  narrower than it.
- **The pirate's band and place (JAM9)**: a pirate or propaganda station broadcasts on VHF when its town is within 6 tiles of the home
  [A], else on an HF band picked per faction from the 80 m and 40 m bands (evening bands, as it broadcasts in the evening) [A], at a place
  seeded per faction. The check that spares a colonist reads its band and place, not the fixed 2 m band; the console shows it as a red peak
  at its place, bright in its evening hours. A town's radios get a place seeded from the town, so a spot jammer over one town's place spares
  the next town's radios too.
- **The spot jammer (JAM3), an upgrade on the band jammers** (the owner's choice): "spot exciter", fitted to the heavy or light band
  jammer under Construction. A tunable exciter and filters inside the cabinet, so **nothing new to draw** (the shared rule: gear inside a
  case needs no picture). With it fitted, the jammer can switch to a spot: all its power in one slice of one band, from one channel wide to
  a few MHz (seven widths [A]: one channel, 25 kHz, 100 kHz, 250 kHz, 1 MHz, 2 MHz, 4 MHz, never wider than the band), placed at any of the
  16 places. On the console: S switches the selected jammer between its bands and a spot on the band shown; Shift with left or right
  moves the spot; Shift with up or down widens or narrows it; buttons do the same for the mouse. Our own nets show as peaks at their
  places, so the player sees what a slice spares.
- **Cost**, stated before building:
  - The noise snapshot (about once a second, only while a jammer is heard) works out a slice per jammer range from a table kept per list of
    ranges, as the bands are now: nothing new per snapshot but the table's lookup.
  - **Each receiver and jammer when a link is worked out: one overlap test** (a few additions and multiplications) only for a jammer with a
    slice on that band; whole-band jammers cost what they did. A place is a small value carried by a station's end of a link, made when
    the end is made (once a pass), never looked up per receiver.
  - The pirate's band and place: worked out with the stations, once an hour in the broadcast hours, as now.
  - The console: its peaks read each station's place twice a second, as it reads them now.
  - Nothing new is saved but a station's place once the player moves it, and a jammer's spot (band, place, width).
- **The four questions**: it lets the player put all of a jammer into one enemy's net and leave their own nets in the same band clear by
  moving them apart; it stops a spot from touching a net it misses (a wrong place jams nothing), and a pirate on HF from a barrage tuned to
  VHF; it changes jamming from "which bands" to "where in a band", and makes where the colony's nets sit worth a thought. **Outside it**:
  the pirate stations (silenced only where the slice sits on them), allied towns (drowned only if the slice covers their place), and the
  colony's own radios (spared when off the slice).
- **Settings**: none new. Jamming reaching radios and the allies' resentment keep theirs.

## Slice 18 as built (6 Dec 2026)

Radio 0.248.0 (needs Framework 0.497.1); test row 1980. As the design above, untested in game. Where it differs or adds:

- **Names**: a place in a band is `BandPlace` (Physics, game-free, beside `SpotJamming`, its sums and its tests) and the service is
  `BandPlaces`, as the radio already had a `NetPlace` (the net roster's list a radio is in).
- **A slice is told apart by its width**: a jammer's range narrower than the band it lies in is a slice of it
  (`SpotJamming.IsSliceOf`, a thousandth of the band's slack for single-precision numbers); `RadioJamming.SlicesIn` keeps them per list
  of ranges, as `BandsIn` keeps the bands, and `BandsIn` now passes slices over. So the band jammers state their bands from edge to edge,
  where they gave a narrow mark at each centre, and the aircraft and vehicle jammers, all far wider than a band, are untouched.
- **Which place a link uses**: the station end's (a hand-held is on its station's nets); a world link, whichever end has one; the coverage
  picture, its station's; calls out by another mod's building and the console's floor line, none (the average over the band).
- **The spot**: kept on the jammer (on or off, band, place, width), saved; it falls back to the jammer's bands if the exciter is taken off.
  Its slice is kept per band, place and width, so the radio's table of slices holds. Only band jammers take the exciter.
- **The console**: rows are taller for a second line of buttons (Spot or Back to bands, then lower, higher, narrower, wider, each with its
  tip). Pirates are read with the drowned list, every two seconds.
- **The allies' check**: a spot drowns a town only where its slice covers the town's place (its spill alone drowns nobody); it also measures
  within one layer of the world now (a jammer in orbit raised tile errors, as Radio 0.247.2 fixed elsewhere).
- **Cost**: as the design states. A recording with a spot jammer on is owed with the round's others (ask the owner first); the before is
  `20261206-085321` ([performance savings](../tools-and-code/performance-savings.md)).

## Slice 19 as built (7 Dec 2026)

Radio 0.263.0; test row 2019. On the owner's card "Direction finding, then the follower" (`direction-finding-next`, 6 Dec 2026 [O]);
direction finding came first (EW12 in [electronic warfare](../signals-and-defence/electronic-warfare.md#slice-5-direction-finding-as-built), Radio 0.262.0).
Where it differs from JAM4 above:

- **An upgrade, as the spot is** [A]: the **follower's receiver** (`PhobosRadio_UpgradeFollowerReceiver`), on both band jammers, after the
  spot exciter; software radio research; Steel 5, ComponentIndustrial 3, work 900, skill 7 [authored]. A wideband receiver and a switch
  inside the cabinet, so no picture (the shared rule: gear inside a case needs none).
- **It listens on its own aerials, not by direction finding** [A]: a real responsive jammer looks through between bursts on its own
  aerials, and the stations it can follow have a band and a place of their own already, so a fix adds nothing yet. EW12's bearings are for
  finding *where* a sender is; the follower needs only *which channel*. Moving vehicles and raiders' radios (EW17) would change that.
- **Who it follows, labelled**: the pirate and propaganda stations this home hears (`RadioPropaganda.StationsFor` and `AirOf`), on the air
  now, on a band the jammer was set to. The first heard wins; the spot keeps its width. With nobody on the air the spot stays [A].
  Frequency hopping (EW23) is not built, so "moves when they move" is a station's place moved (JAM8) or its band changed (JAM9).
- **Once a game hour**, and at once when switched on, while it has power, sending or on standby (the hour is kept, so a load does not
  look again early). Following is saved (`PhobosJammerFollowing`); Back to bands or taking off the exciter leaves it following, harmlessly.
- **The console**: a **Follow** button beside Spot, and the key **F**; the inspect pane says what it listens across.
- **Cost**: once a game hour per following jammer, the broadcast stations' search (each faction's nearest town in reach). The owner's
  recording `20261206-235945` (the after; the before is `20261206-085321`) shows every jamming method together at a few milliseconds in
  60 seconds, about 0.0% of the main thread; the follower adds a step an hour.

## Slice 20 as built (8 Dec 2026)

Radio 0.325.0; test rows 2021 to 2025. On the owner's cards of 8 Dec 2026 (`slice-20-order`: aimed, then radar, then over-printing,
then the gap; `protected-gap-size`: "As designed, but without the need for a colonist to setup under the premise/idea that
everything's automated by computers at the stage jammers come into play, even simplistic computers"; `jammer-upgrades-later`: "With
slice 20"; `recording-before-slice-20`: the owner makes the recording). Every cost, work, skill, research and figure is the agent's
proposal [A], marked authored where it stands for a real figure. No Framework change: the noise snapshot reads the jammer's comp from
its emitter's source.

- **Aimed (JAM6)**: the **aimed array** upgrade on both band jammers: forward 10 dBi, 50 degrees at the half-power points, 20 dB
  front-to-back [authored, a few stacked Yagis], through the radio's one beam pattern (`BeamRule.GainDbi`, as the HF beams use). A saved
  bearing in sixteen steps; turned from two buttons on the jammer or Q and E at the console, which draws a small **bearing rose** beside
  an aimed jammer. The noise sum adds the beam's gain toward each receiver's cell. **Simplification**: the gain is on top of the jammer's
  power, as an array's forward gain is, with no loss elsewhere beyond its pattern.
- **Radar (JAM7)**: the **radar horns** upgrade gives a sending jammer a radius, 40 cells and 3 world tiles [authored]. On the map the
  emitter carries the cells, so every radar that already reads jammers (raiders' radar vehicles, enemy radar on the map) takes it by the
  burn-through sum (RD5); those checks skip our own faction and friends, so our own radars are not troubled. On the world, another
  faction's radar asked about one of our aircraft within the tiles of a home with one sending sees it only inside
  `BurnThroughRule.Range` of its distance from the jammer. The **taller mast** multiplies both by 1.5; more watts by their square root.
- **Over-printing (JAM10)**: a mode on a band jammer with the spot exciter, saved. When a pirate or propaganda station broadcasts and a
  sending over-printing jammer covers its band and place (its spot reaches it, or the whole band is picked), the evening counts as
  countered, and the message says ours was played over theirs. **Simplification**: it is still noise to every other radio in its slice.
- **The protected gap (JAM5)**, after the spot exciter: no set-up job (the owner's card). At each rare tick while sending, the jammer
  reads the places of the colony's powered stations on its map and notches its noise 35 dB at each [authored], at 5% of its power a
  place, never more than half [authored]. A receiver hears the notch when its net's place is known and protected, on any band the jammer
  covers (one place serves every band, as JAM8 has it). **Labelled**: a notch is cut at a place, not for a side, so anyone else there is
  spared too; a receiver with no known place (a town's radios, a hand-held off every net) hears no notch.
- **JAM11**: the **amplifier stage** (twice the watts, draw and heating) and **jammer cooling** (twice the hours to hot; since Radio 0.559.0, heat shed half as fast again), on all four
  jammers, inside the cabinet, so no picture. The **aimed array**, **radar horns** and **taller mast** show outside, and their pictures
  follow (the owner's yes, about US$3).
- **Cost**, stated before building:
  - The noise snapshot (about once a second, only while a jammer is heard) reads one comp per jammer and copies five figures.
  - Each receiver and jammer, when a link is worked out: for an aimed jammer one bearing (an arc tangent) and the pattern's few
    multiplications; for a gap jammer one bit test. Plain jammers cost what they did.
  - The gap's places: one walk of the net's stations per gap jammer at its rare tick, while sending.
  - Over-printing: one walk of the jammers per station, once an hour in the broadcast hours.
  - The world radar: one walk of the jammers when another faction's radar is asked about one of our aircraft, which happens only near
    one.
  - The rose: drawn only while the console is open.
- **Settings**: none new.

### Slice 20's pictures (8 Dec 2026)

On the owner's yes of 8 Dec 2026 (about US$3) [O]: the request is `assets/phobos-radio/requests/jammer-upgrades-paid.json`
(`gpt-image-2`, medium, our band jammer as the style reference). **Six tries, US$0.29.** Offered on the Picks page as
`jammer-aimed-array`, `jammer-radar-horns` and `jammer-tall-mast`. **Picked 8 Dec 2026** [O]: the aimed array try 2, the radar horns try 1, the taller mast try 2; put in with Radio 0.330.0.

- **Each part is drawn alone on white and laid on by script** [A], not as an edit of one jammer: one picture then serves the heavy and
  light band jammers, and the cabinet cannot move (the 6 Dec pilot's taller mast failed that way; this is its one correction). The
  6 Dec pilots (`band-jammer-aimed`, `band-jammer-taller-mast`, `band-jammer-cooling`, still on the Picks page) are superseded; cooling
  now sits inside the cabinet and needs no picture.
- **Where they stand** [A]: the aimed array on its own thin pole at the pad's left, the radar horns on a short pole at its right, and the
  taller mast in the horns' place when fitted (the framework then hides the horns' own picture). The aimed array's picture does not turn
  with its bearing; the console's rose shows that.
- **As put in** (Radio 0.330.0, Framework 0.541.0): each pick is exported as picked (`ship_picks.py`) and laid on by its overlay's draw
  size and offset, its pole's foot on the pad's corner, so the shipped picture stays the one picked. The taller mast hides the horns' short
  pole through the Framework's new `hidesOverlayOf`. Originals on `art-masters` (picks) and `art-references` (the rest). The three 6 Dec
  pilots were settled without being put in.

## Slice 21 as built (8 Dec 2026)

Radio 0.327.0; test row 2100. On the owner's go-ahead of 8 Dec 2026 [O] ("Let's get this work underway"), for the last unbuilt piece of
the jammer design: **our jammer can be found** ("Risk and settings" above). Every figure is authored [A], in `RadioRulesDef` (`jammerFound*`).

- **Who listens** [A]: the nearest hostile, visible faction with a town in reach and the means to listen (industrial or above). Reach is the
  allies' reach: 1.5 tiles for a jammer on VHF and UHF, 8 for one on any shortwave band. A jammer in orbit is left out, and the aimed array's
  beam is not counted [simplification].
- **The trail** (`JammerHuntRule`, game-free, with tests): each game hour a jammer sends, it grows by its loudness, the square root of its
  watts against 400 W, between 0.5 and 3; each silent hour it cools by 0.5. **At 6 a message warns** of their bearing; **at 18 a letter**
  says they know its place, for 5 days. A new faction coming into reach starts the trail again.
- **The storyteller still chooses every raid** (the shared C# rule of 6 Dec 2026: our mods never add a threat without the owner's word, a
  strong reason and a setting). So a fix does not bring a raid: the next raid the storyteller sends to that map **by that faction** ends its
  letter saying they came for the jammer, and the fix is spent. **Since Radio 0.330.0 that raid makes for the jammer first** (the owner's
  card `jammer-found-raid`, 8 Dec 2026 [O]: "Their next raid goes for it"): a raid sent to assault the colony gets our lord job
  (`LordJob_PhobosForJammer`): the game's assault on things, the jammer, then the game's whole colony assault, attached as its siege
  attaches it. A siege or any other plan keeps its own. **Simplification**: on the way to the jammer they do not give up yet. Cost: one look
  at the map's lords when such a raid lands.
- **Setting**: **Other factions find our jammers**, on (moderate, and seen coming, as the record leaned).
- **Cost**, stated before building: once a game hour, while the setting is on, one walk of the jammers; for each of ours sending at home,
  one walk of the world's towns. Nothing per tick or frame.
- **Our stations and radars found too**: built in Radio 0.336.0 (EW15, RD17; [as built](../signals-and-defence/radar-and-air-defence.md#rd17-as-built-radio-0336-8-dec-2026)),
  the same hunt with its own setting, off.

## Slice 23 as built: frequency hopping (8 Dec 2026)

Radio 0.328.0; test row 2101. On the owner's go-ahead of 8 Dec 2026 [O], for EW23 in [electronic warfare](../signals-and-defence/electronic-warfare.md): "a hopping
net beats a spot, a follower beats a hopping net" made real. (Slice 22 was the marine radar, in another record.) Every figure is authored [A].

- **Who hops** [A]: the pirate and propaganda stations of every spacer (or higher) faction, and of about a third of industrial factions
  (seeded per faction; `pirateHopTech`, `pirateHopShareBelow`).
- **A hopper has no place to sit a spot on**: it is heard as a place not known, which the radio already treats as the average over the band
  (`SpotJamming.Covered`): a spot drowns only its width over the band's, about 22 dB less than a spot sitting on a fixed station's channel on
  2 m (EW23's own sum). A spot never counts as covering it, so over-printing a hopper needs a follower too. A band jammer covering the whole
  band still drowns it, as it would in life.
- **A follower beats it**: following, with power, on its band, the jammer rides that faction's hops (saved, `PhobosJammerRidesHopsOf`), and
  the station is then under its spot wherever it hops, with a message. Its spot keeps its width. **Simplification**: the follower never
  misses a hop; a real one is only as fast as its receiver.
- **The console**: a hopper not ridden is drawn at a place drawn afresh each game second, so its peak jumps and the waterfall shows a
  staircase. A picture, not its real hops.
- **Our own nets hopping: built in Radio 0.338.0** (the owner's word of 8 Dec 2026 [O]), as a research (`PhobosRadio_FrequencyHopping`)
  and a station upgrade (`PhobosRadio_UpgradeFrequencyHopping`, on the base station, terminal and shortwave station). No enemy jams with a
  spot yet, so it was given what it does today [A]: **a hopping station is overheard only by a faction that hops itself**
  (`RadioPropaganda.Hops`, the same rule as the pirates': spacer and above, a seeded third one step below), in `RadioDiplomacy.Ears`, which
  the trader ambush and the mail read on its way both ask; and **direction finders find it at half the rate** (`hopFoundFactor`, RD17).
  Against a spot jammer it would gain about 22 dB on 2 m, once raiders' radios ([NPC radios](../signals-and-defence/npc-radios.md)) give an enemy one.
  Cost: one figure read per station when its ends are made (kept a rare tick), and one faction check per listening town. Seen note
  `radio.hop-unheard`.
- **Cost**, stated before building: one walk of the jammers (a few) each time a hopping station's place is asked for (hourly, and by the open
  console every two seconds); one hash per hopper per console draw. Nothing per tick.
- **Settings**: none new.

## An order of slices [A]

1. GAT5 and GAT7 (one emitter model) from [three frameworks to gather](frameworks-to-gather-2026-12-06.md).
2. **Barrage and band jammers** (JAM1, JAM2) with the console's first form (JAM12) and the allies' setting.
3. **Places in a band** (JAM8), the pirate's band (JAM9), and the **spot jammer** (JAM3).
4. **The follower** (JAM4), with direction finding (EW12).
5. **The protected gap** (JAM5), over-printing (JAM10), aimed antennas (JAM6) and the radar jammer (JAM7).

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X42: jamming cuts devices as it cuts every link; text holds on longer than voice.
