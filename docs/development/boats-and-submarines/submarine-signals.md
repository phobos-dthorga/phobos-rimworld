# Signals and knowing where she is: the VLF band, the ELF line and her fix (15 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** the VLF band, both stations, letters, the ELF line, her first receiver and her
trailed wire (VL1 to VL12, VL14 to VL16, half of VL17). **Not built:** her other sets through a mast (rest of VL17), a repeater in
the air (VL18), her fix and its drift (VL19), other factions' stations (VL20), and ties to numbers stations (VL11). **Waits on:**
a slice; none holds them.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in our code or the
game's today, **[S]** a source says so ([sources](#sources)), **[I]** the agent's inference from physics or from a source. A figure marked
**arithmetic** is worked from other figures on this page (by the agent, with a short script; each can be checked by hand from the
formula beside it).

## Where it came from

- **The hub** (15 Dec 2026) named Part G: a VLF shore station that reaches a boat a little below the surface, one way, and an ELF line
  that rings a bell deeper still.
- **Two things, not one** [O]: asked whether the far lower band should be its own row, a place on the world map and not a building,
  the owner said "Yes, split SB43 into VLF station and ELF line!"
- **This record's brief** [O, 15 Dec 2026]: the ELF line "reaches hundreds of metres down, not any depth"; both are the radio's (D'thorga
  Signals and Society), stand on land by themselves, and come first in the hub's order; the VLF band is designed **as part of the
  radio's link-budget kit** ([radio links](../systems/radio-links.md)), useful beyond the submarine: one-way broadcasts, the slowest mail
  there is ([radio mail](../archive/radio-mail.md)), and ties to [numbers stations](../signals-and-defence/signals-intelligence.md#numbers-stations-15-dec-2026). Research and record only: build nothing.

## Read this first

- **The VLF station and the ELF line are two separate things** [O]. The station is a building on a map; the line is a place on the
  world map. Either works without the other, and neither needs a boat.
- **The ELF bell reaches hundreds of metres down, not any depth** [O]. Sea water eats ELF at about 0.3 dB a metre (arithmetic, from its
  skin depth); a line that is heard at 300 m would need a budget of 300 dB to be heard at 1,000 m. So the deep-diving hull of
  generation 2 is deaf to it, as the hub already says.
- **Both are one way.** No boat can send on VLF or ELF [S, marked citation needed in its article; I for the reason: a transmitting
  antenna for these wavelengths is kilometres across, as the stations below show]. A boat answers only with a mast up, by the radio's
  other bands (VL17).
- **Speed is set by the antenna, not by the power.** A great VLF antenna is a tuned circuit only 50 to 100 Hz wide [S], so it carries a
  few hundred bits a second at most, however many megawatts feed it. ELF carries a few letters an hour.
- **Under water, signal and the sky's noise sink together.** Lightning's noise is far above a receiver's own [S], and sea water weakens
  both alike, so depth costs nothing until the noise falls to the receiver's own level; only then does each metre cost its decibels [I:
  textbook physics, a simplification]. That one rule (VL5) gives both bands their depths.
- **One link-budget service** (the radio's rule): VLF is a band and modes of the same service, with its own path kind, as HF and MF
  are. ELF is not a band of that service: it rings a bell, and is worked by one rule of its own (VL14 to VL16).
- **Performance first** (the radio's rule): a station's reach is worked out once, when it changes, as a radius in tiles; a boat's depth
  is compared when she changes depth. Nothing runs by the tick ([cost to run](#cost-to-run)).
- **First in the hub's order** [O]: neither waits on any other slice of the hub. The VLF band comes before the ELF line [A, as the hub
  has it].
- **Nothing is measured.** No figure here has been recorded in the owner's game.

## The physics, with each approximation named

### Sea water

**Skin depth** δ = 1 / √(π f μ₀ σ): the depth at which a wave's field falls to 1/e, so each skin depth costs 8.69 dB [textbook form].
Sea water is taken as **σ = 4 S/m** [A: a common textbook figure; ITU-R P.527-6 gives the Earth's surface characteristics but was not
opened, so the figure is not checked against it]. At 5 S/m every depth below shrinks by about a tenth (arithmetic).

| Frequency | Where it is used | Skin depth | Loss a metre | Wavelength in air |
| --- | --- | --- | --- | --- |
| 76 Hz | Project ELF [S] | 28.9 m | 0.30 dB | 3,947 km |
| 82 Hz | ZEVS [S] | 27.8 m | 0.31 dB | 3,659 km |
| 17.2 kHz | Grimeton, SAQ [S] | 1.92 m | 4.53 dB | 17.4 km |
| 19.8 kHz | North West Cape, NWC [S] | 1.79 m | 4.86 dB | 15.2 km |
| 24.0 kHz | Cutler, NAA [S] | 1.62 m | 5.35 dB | 12.5 km |

All arithmetic. Approximations: a plane wave entering the sea straight down (sea water's very high index bends any wave to near the
vertical, so this is close [I]); uniform sea water; no account of temperature or salinity layers.

### Why the depth is not just the loss

Lightning fills VLF with noise far above any receiver's own ("sferics") [S: Wikipedia, Very low frequency]. Below the surface the sea
weakens the signal and that noise by the same decibels, so **the ratio of the two does not change** while the noise is still above the
receiver's own floor [I]. Past the depth where it falls to that floor, every metre costs its full loss.

```text
crossover depth  zc   = (sky noise above receiver noise, dB) / (loss a metre)
reach            zmax = zc + (margin at the surface, dB) / (loss a metre)
```

That is VL5's rule, for both bands [I: our simplification of the textbook picture; real reception also depends on the antenna's own
pick-up below water, which falls with depth alike for signal and noise and so cancels in the ratio]. Worked for a hull loop at 19.8 kHz,
with sky noise 80 dB above the receiver's [A, authored to land on the sources' "a few tens of metres"]:

| Margin at the surface | Crossover depth | Reach |
| --- | --- | --- |
| 40 dB (near a great station) | 16.5 m | 24.7 m |
| 10 dB (far from it) | 16.5 m | 18.5 m |
| 0 dB (the edge of its reach) | 16.5 m | 16.5 m |

All arithmetic from the authored 80 dB. The sources give "a few tens of metres" (Communication with submarines, marked citation
needed), "at least 10–40 metres ... depending on the frequency employed and the salinity" and "at least 40 meters" (Very low frequency,
the two in disagreement) [S]. So the authored figure is set to the middle of what they say. **A boat far from home must come shallower to
hear the same station**, which is true of real reception [I] and costs nothing to work out.

### Along the Earth

VLF travels in the duct between the ground and the ionosphere's D layer, 60 to 90 km up, losing **2 to 3 dB per 1,000 km** and reaching
5,000 to 20,000 km [S: Wikipedia, Very low frequency, citing Hunsucker for the distances]. It bends round mountains [S], so the ground
between does not matter. Ours [A]:

- **Attenuation 2.5 dB per 1,000 km**, one figure for day and night, land and sea [A: the middle of the source's range; day and night
  and ice caps are known to matter but no figure was read, so they are left out rather than invented].
- **Spreading as in a duct**: power falls as 1 / sin(d / R) with the Earth's radius R, not as the square of distance [I: the textbook
  waveguide form, which ITU-R P.684-8, "Prediction of field strength at frequencies below about 150 kHz", treats fully; its text was not
  opened]. Near the far side of the planet the field gathers again, as real VLF does [I].
- **The HF scale, 30 km a tile** (`hfMetresPerWorldTile`) [C: the radio's scale for HF, MF and every distance a player reads]. So 1,000 km
  is about 33 tiles and costs 2.5 dB; 10,000 km is about 333 tiles and costs 25 dB (arithmetic).

### The antenna sets the speed

A VLF antenna is electrically tiny: a quarter wave at 19.8 kHz would be 3.8 km tall (arithmetic), so real ones are a mast or a ring of
masts under a huge web of wire that acts as a capacitor (top loading), radiating 10 to 50 percent of what they are fed, with a
radiation resistance often below one ohm, a Q over 200, **a bandwidth of only 50 to 100 Hz**, and up to 250 kV on the wires [S:
Wikipedia, Very low frequency]. So:

| Mode on VLF | Real figure [S] | Ours [A] |
| --- | --- | --- |
| Morse (CW) | 15 to 20 words a minute | 18 words a minute, hand-keyed or from tape |
| FSK | 50 to 75 bit/s, the shift 30 to 50 Hz because the antenna is narrow | 50 bit/s |
| MSK | up to 300 bit/s, about 450 words a minute | 200 bit/s at the great station; 300 is its top under Shannon |
| Voice | "impossible" | none |

**The rule [I]: a station sends no faster than its antenna's bandwidth in hertz allows**, about one bit a second per hertz for MSK [an
approximation]. It is the physics-sets-the-kit rule of the radio: a bigger antenna is a faster station.

### ELF: the Earth is the antenna

At 76 Hz a half-wave aerial would be some 2,000 km long (arithmetic). Instead a line tens of kilometres long is earthed at both ends,
and the current goes down through the rock, so **the rock beneath is part of the antenna** [S]. Rock that conducts badly forces the
current deeper, through more of it, so the antenna is larger: the American line was laid over the Laurentian Shield for that reason [S:
Wikipedia, Project Sanguine, citing Jones, New Scientist 1985]. It took **2.6 MW and radiated about 8 W** [S], a ratio of −55 dB
(arithmetic), and sent a three-letter group in a reported 15 minutes [S, "reportedly"]. Its waves reach "to depths of hundreds of
metres" [S: Wikipedia, Communication with submarines], the depth at which missile boats work.

The US Navy's own summary, kept by the Federation of American Scientists, says that without ELF its boats "would be limited to
operations at much slower speeds and at significantly shallower depths" [S]. **That is why a boat with the VLF station alone must come up
to listen, and why the ELF line exists** (VL14).

## The real stations

| Station | Band and frequency | Power | Antenna | Of note [S] |
| --- | --- | --- | --- | --- |
| **North West Cape (NWC)**, Harold E. Holt, Western Australia | VLF, 19.8 kHz | 1 MW | 13 towers, the tallest 387 m; 386 km of buried copper | Australia's own; the hub's first source |
| **Cutler (NAA)**, Maine | VLF, 24.0 kHz | 1.8 MW (the article's lead; its body says 2 MW: unsettled) | Two "trideco" umbrellas, each a 304 m central mast with rings of six at 266.7 m and 243.5 m, about 1.87 km across; a radial earth of buried cable | A continuously encrypted MSK broadcast; **de-icing heats the wires with 3 MW or more, more than the transmitter**, so one array sends while the other is de-iced; operational 4 January 1961 |
| **Jim Creek (NLK)**, Washington | VLF, 24.8 kHz | 1.2 MW | Ten catenary cables 1,719 to 2,652 m long, slung in a zigzag across a valley between Wheeler and Blue mountains from twelve 200 ft (61 m) towers; buried cables over the valley floor | 1953; a 5,000-acre (2,000 ha) site; two sections of five, so one can be shut for work |
| **Grimeton (SAQ)**, Sweden | VLF, 17.2 kHz | 200 kW Alexanderson alternator (about 80 kW today) | Six 127 m towers carrying a flat-top about 2 km long (the article gives 1.9 to 2.2 km) | Opened 1924; a UNESCO World Heritage site since 2004; still sends Morse on Alexanderson Day, heard all over Europe |
| **Omega**, eight stations worldwide; station G near **Woodside, Victoria** | VLF, 10 to 14 kHz | not read | not read | A navigation chain, about 1971 to 1997, giving a fix to about 4 nautical miles (7.4 km) from three stations; figures in the article differ (5 to 10 km; ±2.2 km) |
| **Alpha (RSDN-20)**, Russia | VLF, 11.9 to 14.9 kHz | not read | not read | A navigation chain of three; partly on air as of November 2017 |
| **TACAMO**, United States Navy aircraft | VLF up to SHF | 200 kW by 1971; now classified | A trailed wire made near-vertical by "stalling" it in a tight orbit | A flying repeater for the order to fire, from the EC-130Q to the E-6 Mercury and the coming E-130J |
| **Project ELF**, Clam Lake (Wisconsin) and Republic (Michigan) | ELF, 76 Hz | 2.6 MW in, about 8 W radiated | 135 km of line on poles: a cross of two 23 km lines, and an "F" of two 23 km and one 45 km; earthed by 1.6 to 4.8 km of buried copper, later 91 m boreholes; 300 A | Over the Laurentian Shield; on air from 1989 (one article says 1985) to 2004 |
| **ZEVS**, Kola Peninsula | ELF, 82 Hz | 10 to 14 MW, **the article's own inference** from two substations' ratings | Electrodes about 60 km apart | **Weakly sourced**: the article says almost all of it comes from satellite pictures; no depth figure. Not to be cited for a figure |
| **Project Sanguine** (never built) | ELF | 800 MW from 100 power plants in bunkers | 6,000 miles of buried cable over 22,500 square miles, two-fifths of Wisconsin | Stopped by opposition over ground currents and fields, and by doubt it would survive |

## Part one: the VLF band in the link-budget kit (SB43)

Each row: what it lets the player do, what it stops, how it changes play, and who notices (the shared rule on behaviours).

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| VL1 | **The VLF band** [A] | A `BandDef`, 3 to 30 kHz, with a new path kind `Vlf` beside `LineOfSight` and `Hf` [C: `BandPath`]. **One channel a station**, the width of its antenna (VL4): capacity, never physics, as the radio's rule on channels asks. No horizon, no terrain, no walls: a VLF wave goes through all of them | **Lets** a station be heard anywhere on the planet it reaches. **Stops** nothing. **Changes** the radio from bands that wait for the sky (HF) or need a line (VHF) to one that is always there, and slow. **Noticed by** the link sheet, which names the station and its reach | None |
| VL2 | **The duct's sum** [A; S for the figures; I for the form] | In `LinkBudgetService`, as every link is: margin = radiated power (dBW) − spreading (VL1's duct form) − 2.5 dB per 1,000 km − the noise in the mode's width − the mode's need. **Worked once a station as a reach radius in tiles** for each of its modes, and kept until the station changes | **Lets** a link sheet show "heard to 410 tiles, by Morse". **Stops** a small station reaching the far side of the world. **Noticed by** the sheet; nothing in the background | None |
| VL3 | **The sky's noise** [A] | One authored figure for VLF's atmospheric noise in 1 Hz, scaled by each mode's width [A: ITU-R P.372-18, "Radio noise", is the source to set it from, but was not opened; our noise tables are worked from VOACAP and reach down to 518 kHz only (C: `scripts/hf-tables.py`; MF's row in [radio links](../systems/radio-links.md#bands))]. **No storm term**: the game holds no weather away from loaded maps, so by the honest-data rule a storm's noise is left out rather than rolled | **Lets** the sum be honest about what limits VLF: the sky, not the receiver. **Stops** nothing. **Noticed by** Engineer mode's sheet, which shows the floor | None |
| VL4 | **Modes: Morse, FSK and MSK** [S for the real speeds; A for ours] | Three `ModeDef`s: `VlfMorse` (18 words a minute), `VlfFsk` (50 bit/s), `VlfMsk` (200 bit/s). A station's antenna has a bandwidth in its Def, and **sends no faster than it** (the rule above). Under `dataSpeed` (the one physics setting), Shannon is worked inside that bandwidth and the antenna caps it | **Lets** a bigger antenna be a faster station, by physics. **Stops** voice on VLF. **Changes** what is worth sending: a word costs air time. **Noticed by** the mail's waiting times | None |
| VL5 | **Below the surface** [I for the rule; A for the figures] | One game-free rule for VLF and ELF alike (`DepthRule` in the radio's `Physics/`, with tests): the crossover depth and the reach of [the formula above](#why-the-depth-is-not-just-the-loss), from the margin at the surface, the band's loss a metre, and the sky's excess over the receiver's own noise. A boat at a depth hears a station if her receiving antenna is above its reach | **Lets** depth be a sum the player can read: "heard to 22 m here". **Stops** a boat hearing a far station from deep. **Changes** where a boat patrols: closer to home is deeper. **Noticed by** the depth ladder of [Part F](strategic-submarine.md#part-f-depth-being-found-being-hit-sb38-to-sb42) (its rungs carry metres, compared with this reach, never a yes or no for each rung) | None |
| VL6 | **Receivers** [A; C for the precedent] | **A VLF receiver** in a case, cheap: it hears and never sends, as the MF receiver already does (`upgradeHearsOnly`) [C]. Fitted to a radio station, a radio desk, a vehicle or a boat. Its antenna is a loop (a ferrite loop is what real receivers use [S]), drawn nowhere because it sits inside. **On a boat**, a loop on her hull and, as a fitting, **a trailed wire** that floats near the surface while she is deeper, down to 60 m at a third of her speed (VL17) [O, by card] | **Lets** a caravan, an outpost or a boat hear home anywhere. **Stops** an answer: a receiver only. **Noticed by** the trade table (a new item has a row, the shared rule on trade) | None |
| VL7 | **The first station: an alternator and a Morse key** [O, by card: two stations; the rest A; S for the parallel] | A station after Grimeton: an alternator turned by a motor, six tall towers in a line carrying a flat-top of wire, and **Morse** at 18 words a minute, keyed by a colonist at the key or sent from tape. About a fifth of the great station's power, 6,000 W [A]. Industrial research | **Lets** a colony have VLF early, with the feel of radio's first decades. **Stops** fast traffic. **Changes** who matters at the station: an operator with a steady hand. **Noticed by** every receiver in reach, and the operator's skill | None |
| VL8 | **The great station** [A; S for the parallels] | A station after North West Cape and Cutler: a ring of tall masts round a taller one, a web of wire between, buried copper beneath, MSK at 200 bit/s from a computer. **Its power is on our scale, not the real megawatt: 30,000 W** [O, by card, against the agent's lean of 12,000 W], about a whole
mid-game colony's output, with de-icing on top of it in frost. **Two arrays, and de-icing** [S: Cutler]: on a map with frost, from the map's own temperature and weather (honest data), ice detunes an array until heated; heating costs more power than sending, so a station with two arrays sends on one while the other is cleared, and a station with one goes quiet while it heats, and says so. Ice never breaks the wires [A: no source read for damage, so none is modelled] | **Lets** the whole planet hear the colony. **Stops** a small grid running it. **Changes** a cold colony's winter: the station's power bill. **Noticed by** the power net, raiders and recon satellites (it is large and seen), every faction's planners (a target, [VL20](#part-four-the-other-side-and-the-boat-sb44-to-sb46)) | None to the player's things |

**Where they stand and what they look like [A].** Both are buildings of the radio, on land, any land: they need no coast. The great
station is the largest thing the radio builds; its picture shows its masts, web and the copper's edge, and an upgrade that adds the
second array is drawn as a second ring (the shared rule that the picture and the upgrade agree). By the art rules, paid pictures with the
owner's pick; nothing is bought by this record.

## Part two: VLF beyond the submarine

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| VL9 | **The broadcast** [A; S for the parallel] | A station keeps **a timetable of what it sends**, in the four grades radio mail already has (Flash first) [C: ML3 of [radio mail](../archive/radio-mail.md#a-the-mailbox)]. Each item goes out a set number of times (three [A]), because nobody can say they missed it. **Anyone with a receiver in reach hears it; only those with its key read it.** Its listeners: the colony's own vehicles, caravans, outposts, boats and client towns | **Lets** one order reach everyone at once, at any hour, where HF would wait for the band. **Stops** knowing it arrived: there is no answer. **Changes** how orders are written: short, standing, trusted. **Noticed by** every listener, the factions who log it (VL11) | None |
| VL10 | **Mail one way, a few lines** [A; S for familygrams] | VLF becomes **a one-way way of [radio mail](../archive/radio-mail.md)**: a letter to someone who can only listen. It is held to a few lines (400 bytes [A]), as the real "familygrams" were held to a few lines (the hub's source), sent blind, repeated, and **waits for the reader's listening hour** (a boat's next time shallow, a caravan's halt). Its answer comes by any other way, later. At 200 bit/s a 400-byte letter is 16 s on the air; by Morse a 2 kB letter is about 17 minutes, so three sends are near an hour (arithmetic). The postmark says "VLF, one way, not acknowledged". The slowest mail of all is the ELF line's (VL16) | **Lets** a crew months away hear from home, and a far caravan be told the news. **Stops** a chat, and any certainty it was read. **Changes** the mail window: a letter can be sent where no answer can come. **Noticed by** moods on both sides (as [SB35](strategic-submarine.md#part-e-her-people-sb32-to-sb37) has it), the mail window | None |
| VL11 | **Numbers stations, below HF** [A; ties to NS1 to NS10] | A VLF broadcast is a numbers station that never needs the band to open. **Ties:** a faction with boats runs one (NS1's rule: honest data, by its wars and clients); its traffic is logged as NS3's is; **a captured pad (NS5) reads its VLF broadcast too**, so one pad tells where its boats are sent; the colony's own station can send NS6's orders and NS7's false traffic at any hour. **Fill traffic** [S: Cutler's is "continuously encrypted"]: a station that keeps sending, with nothing to say, gives traffic analysis (NS4) nothing to count, at the price of always drawing its power; one that sends only when it has traffic is cheaper and is counted. **The player's choice, a button on the station, on at first** [O, by
card] | **Lets** secrecy have a running cost the player chooses. **Stops** a faction's VLF going unread once its pad is taken. **Changes** the HF desk's work: a VLF log beside the HF log. **Noticed by** the factions who log, and theirs by ours | None |
| VL12 | **Flares and the sky's own signals** [S for SIDs; I for the rest] | A solar flare thickens the D layer and changes VLF signals' strength on sunlit paths, which is how more than 2,500 school and amateur monitors track flares [S: Stanford SOLAR Center, SID monitors]. The radio already blacks out HF's sky wave on the sunlit side in the game's flare [C: `RadioFlare`]. **VLF carries on through it** [I: the D layer reflects VLF; it absorbs HF], its strength stepping, and a station's log keeps the step as a record of the flare. **Natural radio**: a VLF receiver also hears lightning's whistlers [S], a sound for a quiet watch [A, flavour only] | **Lets** the colony's orders get through the hour HF is lost. **Stops** nothing. **Noticed by** the radio log; research data for the sky's study, where the radio's astronomy keeps it | None |
| VL13 | **Through the rock** [A; a tie] | The radio's first design named VLF for deep mines ([radio framework design](../radio/radio-framework-design.md), its band table: "Through rock and earth"). With Deep And Deeper's levels, a VLF receiver underground hears the station above. Optional, as that design had it | **Lets** a deep mine be told to come up. **Noticed by** miners | None |

**Signal delay** ([its record](../radio/signal-delay.md)): light crosses any VLF path in a twentieth of a second at most (arithmetic, 20,000 km);
a frame's time is what is felt, and at 50 bit/s a few hundred bytes take a minute (arithmetic). `LinkDelay` already adds a frame's time
[C], so VLF needs nothing new from it. No hands-on control runs over VLF: it is one way.

## Part three: the ELF line (SB73)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| VL14 | **The line** [O for the split and the place on the world map; S; A for ours] | **A place on the world map, not a building**: a line of poles across two tiles or more (a tile is 30 km [C]; the real lines were 23 to 45 km [S]), earthed at both ends. **Its power comes two ways, and the player chooses** [O, by card, in the owner's words: "Offer both a hut and fuel as two choices to
the player?"]: **a transmitter hut on one of the player's maps** draws power there, the line running from that tile to an earthing hut
at the far end; or **a fuel store at the line**, filled by caravan, that burns down while the line sends, and says how many days are left
before it falls quiet [A for the form]. A store that runs dry silences the bell, and its boats hear the silence (VL16). Its huge draw is on our scale, as the VLF station's is [A]. Industrial research after the great station. **It is heard across the whole planet** [S: Sanguine's aim was boats "anywhere in the world"]: ELF loses little along the Earth, and the limit is depth | **Lets** a deep boat stay deep without being deaf. **Stops** nothing: with no line, a boat comes up to listen by her own timetable. **Changes** where a colony that wants one must hold land ([territories](../archive/territories.md)). **Noticed by** the towns whose land it crosses (VL16), the power net, recon satellites (a line that long is seen), and anyone who cuts it | None to the player's things |
| VL15 | **The rock decides its depth** [S for the reason; C for the game's rock; A for the figures] | A line over rock that conducts badly is a bigger antenna (above). Each tile the line crosses counts by its rock [C: each tile has two or three kinds, fixed by the tile, `World.NaturalRockTypesIn`]: **granite counts in full, marble and slate in part, sandstone and limestone least** [A: an authored stand-in; crystalline rock conducts worse than porous, wet sedimentary rock, I]. The share sets the line's **depth budget** in dB, which VL5's rule turns into metres at 0.30 dB a metre. **A line over all-granite rock rings the bell to about 300 m** [O, by card: "About 300 m"]; poorer rock, less. The world map shows each candidate tile's rock before the player commits [A] | **Lets** siting be a puzzle with a real reason. **Stops** a line anywhere giving the same. **Changes** which land a colony wants. **Noticed by** the planning view; nothing else | None |
| VL16 | **A bell, code groups, and slow letters** [O for slow letters; A; S for the speed] | What it sends is **code groups from a short book**, each about 15 game minutes to send [S for the real "reportedly" 15 minutes for three letters; A for using it]: **"come up and listen"** (the text then comes by VLF), "come up now" (Flash waiting), "stay deep", "go home". **And slow letters** [O, by card: "Code groups, and slow letters"]: free letters at about 12 an hour
(arithmetic, from the reported 15 minutes for three), at most 24 to a letter [A], so about two hours on the line, with the bell and
the heartbeat still sounding between letters [A]. **This is the slowest mail there is**: a way of [radio mail](../archive/radio-mail.md) of its
own, one way, to a boat that is deep, and a word of it is worth the wait (a birth, a name, "come home"). **Its steady ringing is also a heartbeat**: a boat that hears neither the bell nor the VLF broadcast for the time set in her standing order knows home is silent, which is when [SB50](strategic-submarine.md#part-h-her-tubes-sb47-to-sb51)'s letter is opened [A: honest data, from what she really heard]. **Towns object** [S: Sanguine was stopped by the people who would have lived on it]: a town whose land the line crosses may object, by its trust in the colony (the trust ledger) and nothing rolled; an objection costs goodwill while the line stands, and a client may ask for it moved [A] | **Lets** a deterrent at sea know home still stands. **Stops** anything fast: two hours for 24 letters. **Changes** what a long silence means. **Noticed by** every boat at sea, the crossed towns, the trust ledger | Low: goodwill, slowly, with warning |

**What the bell reaches, against Part F's ladder** (Part F's figures [A], this record's reach [A], the losses arithmetic):

| Rung (Part F) | Depth | ELF loss on the way down | Heard from a granite line (about 300 m) |
| --- | --- | --- | --- |
| Surfaced | 0 m | 0 dB | Yes |
| Periscope depth | 18 m | 5.4 dB | Yes |
| Launch depth | 50 m | 15.0 dB | Yes |
| Deep, her working depth | 200 m | 60.2 dB | Yes |
| Her hull's limit | 400 m | 120.4 dB | **No**: below the bell |
| The deep-diving hull (generation 2) | 1,000 m; at most the sea floor, if the game's depths are kept | 300.9 dB (150.5 dB at 500 m) | **No**, as the hub says, either way |

**The game's sea is never deeper than 500 m** [C, found by Part F: the world's elevation runs from −500 to 5,000, and sea is elevation
0 or less]. Part F's card `sf-sea-depth` asks whether to keep the game's depths; if kept, the deep-diving hull's rung is at most the
floor, about 500 m, and the bell's lean of 300 m still leaves her deaf there. The 450 m option would come close to it.

**Its pictures [A]:** a mark on the world map along the line's tiles, and a hut at each end; the transmitter hut on its map is a
building of ours with its picture. The poles are too small to draw on the world map.

## Part four: the other side, and the boat (SB44 to SB46)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| VL17 | **Masts at periscope depth** (SB44) [A] | With a mast up (Part F's periscope rung, 18 m), her HF, VHF and satellite sets work through the link-budget service as any vehicle's do, from an antenna a few metres above the sea. **Every second on the air is exposure** to [SB40](strategic-submarine.md#part-f-depth-being-found-being-hit-sb38-to-sb42)'s sums, counted from the real time sent at the mode's speed, so a short message at a fast mode costs least [I: real boats keep transmissions short]. **Her trailed wire** (VL6) hears VLF from below her hull's own reach, down to **60 m, at no more than a third of her speed** [O, by card: "60 m, at a third of her speed"]. The wire is a fitting, not a rung [A, agreed with Part F] | **Lets** her answer, and listen deeper than her hull alone could. **Stops** answering for nothing. **Changes** each message into a choice of how long to be heard. **Noticed by** direction finders and radar | None |
| VL18 | **A repeater in the air** (SB45) [A; S for TACAMO] | **Players read "repeater"** (the radio's naming rule): the hub's "a relay in the air" becomes **a repeater in the air**. One of our large aircraft with a VLF fitting: a transmitter and a trailed wire, flying a tight circle so the wire hangs near-vertical [S: TACAMO "stalls" its wire]. It re-sends the station's broadcast from where it flies, at a smaller reach than the great station [A], and can stand in for a station that is lost or out of reach. Built on [the flying repeater](../systems/radio-links.md#repeaters-and-the-flying-repeater) that exists [C], as a fitting with its own mode | **Lets** command survive the loss of the station. **Stops** the aircraft doing anything else while it circles. **Noticed by** air defences, radar | None beyond flying |
| VL19 | **Where she thinks she is** (SB46) [A; S] | Her error grows with time since her last fix: **1 km a game day** [A: no drift figure was found, the hub's sources say so], so a month deep is about one tile (arithmetic). **A fix comes three ways**: a star sight on the surface; a mast and a navigation satellite (none exists yet: a new kind for [the satellite kit](../archive/satellite-kit.md), its own row there); or **a VLF navigation chain** [S: Omega, 7.4 km from three stations]: three or more VLF stations, the colony's or friends', heard with her wire, give a fix at depth to about a quarter of a tile (arithmetic) [O, by card: "Yes, from three stations"]. A missile lands off its mark by her error plus its own (the hub's rule, no roll) | **Lets** care be rewarded, and allies' stations be worth having. **Stops** firing well after a month deep with no fix. **Changes** what a client town is for: a navigation station. **Noticed by** the strike's place on the target map | None |
| VL20 | **Other factions' stations** [A; S for the parallel] | A faction that has boats has a VLF station at one of its towns, from honest data (its tech level and its boats), and may have a line. **Each is a target**: real stations are named as targets [S: Jim Creek, in the Seattle Times, through Wikipedia]. The colony that strikes or takes a faction's station leaves its boats deaf until they come up, and **a station's sudden silence is news** that every logging desk notices (VL11) | **Lets** a war at sea be fought on land. **Stops** nothing. **Changes** what a raid on a town can win. **Noticed by** that faction, its boats, the trust ledger, the news | With the war's own |

## Slice 1 and 2 as built (Radio 0.496.0)

Built 16 Dec 2026, after the owner opened the submarine for building toward feature-complete ("I really wish to get my Typhoon-like
submarine mod as feature-complete as soon as possible"). What differs from the rows above, and what the build chose [A], for the owner to
revise:

- **VLF is in no radio's band list** [A]. About eighty places in the radio take "not HF" for line of sight, so a VLF band on a station would
  have been treated as VHF. Instead a VLF station is its own comp (`CompVlfStation`) and a receiver is the `vlfReceiver` upgrade figure or a
  carried thing (`VlfReceiverExtension`). The band Def (`PhobosRadio_Vlf`, path `Vlf`) is still there, and `BandDef.Talked` keeps it out of
  the jammers' and the noise's lists of bands: no jammer has an aerial kilometres long. **The one link-budget service still decides**:
  `LinkBudgetService.Vlf`, a partial of the service.
- **VL2's sum, in field strengths** [I]: the power through a ring round the planet, 2πR·sin(d/R) long and the duct's 70 km high, its flux
  turned into a field (E² = S·377 Ω); 2.5 dB per 1,000 km on top. **R is the player's own world** (its radius in tiles at 30 km a tile),
  so a small world is all in reach. Beside the station, and at its far point, the ring is held no narrower than the duct is high.
- **VL3's noise in ITU-R P.372's own form** [S for the formula; A for the figure]: En = Fa + 20 log f(MHz) + 10 log b − 95.5 dB(µV/m), with
  **Fa = 150 dB** authored. P.372's VLF figure is a graph that was not read; a search found that its text says the noise near 10 kHz varies
  little by season, hour or place, which supports one figure and no storm term. With the sky's noise the limit, a small loop and a large aerial
  hear alike, so the receiving aerial never enters the sum.
- **What it comes to** (arithmetic, an Earth-sized world of radius 6,850 km): the first station's Morse is heard to about 9,500 km, its FSK
  less far; on a world of radius 3,400 km or less, everywhere.
- **VL4, the aerial sets the speed** [A]: a mode wider than the station's aerial is refused at start-up (`CompProperties_VlfStation`); FSK and
  MSK are modems, so the one data-speed setting works their speed as for any modem, held to the aerial's width. Morse is 18 words a minute,
  timed at a byte a character (`VlfRule.MorseBitsPerSecond`, 12 bit/s).
- **VL5's depth rule is built and tested** (`SignalDepthRule`, against the worked table above) and the sum gives each place its depth in
  metres; nothing reads the depth until a boat does.
- **VL6, receivers** [A]: the station upgrade on the base station, the terminal and the HF station, through a loop in its case, so no aerial
  and no picture; and **a carried VLF receiver** (an item, made at a machining table, sold by the radio traders as the slow-scan kit is). A
  vehicle's cargo in a caravan counts as the caravan's goods. A caravan hears **only while it has stopped** (the record's "a caravan's halt").
- **VL7, the first station** [A]: 2 by 2, 6,000 W of the game's power, **40 kW radiated** (a fifth of Grimeton's 200 kW alternator, within
  the source's 10 to 50 percent), 17.2 kHz, an aerial 75 Hz wide, so **Morse and FSK**. **Morse goes from tape**: keying by hand is a card
  (`vl-morse-key`). Its picture is **a stand-in** (the coast station's), with a paid request left for the owner (`vlf-stations-paid.json`).
- **VL9 and VL10, the timetable** [A]: `VlfTimetable`, a game component. Twelve items at most; each sent three times, eight hours apart,
  Flash first; each station has an hour of air an hour, and an item takes its real time on the air at the mode chosen (a letter: the fastest
  that reaches; a broadcast: the farthest-reaching). A broadcast reaches every listener of the colony's in reach; a letter only its place.
  Each place hears an item once. Those who hear get **word from home on the long wave** (+2) or **a letter from home on the long wave** (+4),
  agent-authored words. **The mailbox is not used** [A]: its Sent list has no state for "sent, not known to have arrived", so a VLF item
  stands on the station's inspect text and the radio log ("No answer can come") instead of pretending in Sent; the Framework could gain such
  a state later.
- **Cost** (stated, not measured): nothing by the tick; once a game hour, only while something waits, one look at the stations and the
  listeners and a few logarithms for each station, mode and listener. A station's reach is worked once a world.
- **Tests**: rows 2610 to 2612 in the [test pass](../in-game-test-pass.md); the physics in `tests/PhobosRadio.Physics.Tests/VlfRuleTests.cs`.

## Slice 3 as built (Radio 0.497.0)

Built 16 Dec 2026, under the same go as slices 1 and 2. What differs from the rows, and what the build chose [A], for the owner to revise:

- **VL8, the great station** [A unless marked]: 4 by 4, **30,000 W** [O, by card], 2,400 steel and 40 components, after **great VLF
  station** research (VLF radio and computers: "MSK from a computer"). **200 kW radiated on 19.8 kHz** (North West Cape's frequency [S]),
  an aerial 200 Hz wide, so **MSK and FSK**; on an Earth-sized world MSK is heard everywhere (arithmetic). Its picture is **a stand-in**,
  the coast station's drawn larger, with a paid request beside the others in `vlf-stations-paid.json`.
- **Two arrays, built in, not an upgrade** [A]: so no upgrade needs a picture of its own (the shared rule that the two agree). Each array
  radiates half; with one out of use the station sends at half power, 3 dB less, and its reach is worked again at that power (the link
  budget's reach is now kept by the figures a station sends with, not by its Def).
- **Ice from the map's own weather** [S for the reason; A for the figures]: the Framework's new game-free **`IcingRule`** (0.730.0), one
  hour at a time from the map's outdoor temperature, rain and snow. Freezing rain builds 4 mm an hour from +1 down to -12 °C; wet snow 2 mm
  an hour down to -3 °C; dry snow in deeper cold none; a thaw melts 1 mm an hour a degree. At **6 mm an array is out of use**. **One array
  at a time is heated**, shedding 6 mm an hour and drawing **32,000 W more** (more than sending, as at Cutler [S]); the other sends
  meanwhile, and a message says so. Ice never breaks the wires, as the row has it. **The first station's ice is not modelled** [A]: the
  row sets icing for the great station, and the first has no heaters (`deIceWatts` 0; a modder can give one).
- **VL11, fill traffic** [O: the player's choice, on at first]: a **Send filler** button on every VLF station. On, full power always; off,
  **a tenth** of its power standing by, and full power while anything waits on the timetable. Nothing counts traffic yet (NS4 is not
  built), so the ties wait on the card `vl-numbers-ties`.
- **VL12, the flare**: a VLF station now **stays on the air in the game's flare**, as the radio's other stations do (it had counted the
  flare's cut as no power: fixed). Once a flare, the radio log notes the signal stepping and carrying on. **The step is words only** [A]: the
  margin is not changed in the flare. Whistlers wait on the card `vl-whistlers`.
- **Cost** (stated, not measured): at each station's rare tick, one power figure set; once a game hour, for a station with heaters, three
  readings of the map's weather and one sum an array, and one look at the flare. Nothing for a colony without a VLF station.
- **Saved**: each station's ice on each array, the array being heated, and its filler choice (`PhobosVlf_IceMm`, `PhobosVlf_Heating`,
  `PhobosVlf_Fill`). Safe to add to a running colony, as before.
- **Tests**: rows 2613 to 2616 in the [test pass](../in-game-test-pass.md); the ice in `tests/PhobosRadio.Physics.Tests/Rules/IcingRuleTests.cs`.

## The boat's first receiver as built (Radio 0.508.0, Framework 0.754.0)

Built 17 Dec 2026, on the owner's word that day ("If there's another strategic submarine slice or two after this one, you are welcome to
continue"), as the first half of VL17 and VL6's boat row. It comes first because the owner's card `vl-elf-when` puts the ELF line "with
the boat's first receiver". Masts at periscope depth, the repeater in the air, her fix and other factions' stations (the rest of VL17, and
VL18 to VL20) are not built.

- **A bay that only a submarine has** [A]: D'thorga Framework's boat loadout gains a **VLF receiver bay** (`VlfReceiverMount`, appended
  last as lastOrder 5), marked with the new `onlyOnSubmersibles`, the mirror of `notOnSubmersibles`. A boat on the surface hears VLF on a
  station's receiver like any place, so it has no such bay.
- **Two fittings for it, one or the other** [A]: **VLF receiver** (a loop on the hull) and **VLF receiver and trailed wire**
  (`Vlf.xml` in the Signals and Society vehicles folder), after VLF radio. Costs, weight, load and work are authored [A].
- **Every listener now has a depth** [A; C for the rule]: `VlfListener.AerialDepthMetres`. A letter or broadcast is heard only where the
  depth rule (VL5) still carries the station's signal that deep (`DeepEnough`); before this, a submerged boat carrying a receiver case
  heard at any depth, which nothing had tested because no boat could carry one yet. Nought on land, so no home or caravan changes.
- **Where her aerial is** [O for the wire's figures; A for the rest]: with the plain receiver, as deep as she is (her rung's depth, read
  from `CompPhobosSubmersible`); with the wire, **1 m** (authored: the wire floats just under the surface) while she is no deeper than
  **60 m** and no faster than **a third of her speed** (the owner's card, "60 m, at a third of her speed"), and her hull's depth otherwise.
  The figures are the fitting's `VlfWireExtension`, so another boat may carry a longer wire. A receiver case in her hold listens from
  her hull, as deep as the deepest boat of her caravan.
- **A fitted receiver hears under way**, and her crew aboard read what comes (`VlfEar.Aboard`): a case among a caravan's goods still
  hears only at a halt, as before.
- **The choice of station for a letter** counts a boat too deep as not reached, by her metres too deep, so the letter goes to the station
  that comes nearest and is sent as for one out of reach: she hears it if she is shallow enough at one of its sendings.
- **The hook**: `VlfEars.Register` in the radio core, filled by `BoatVlf` in the vehicles' assembly, so the core never names a vehicle.
- **Cost** (stated, not measured): nothing more by the tick. Once a game hour while the timetable has something waiting, one look at each
  of the player's vehicle caravans' fittings; none for a caravan with no vehicle.
- **Saved**: nothing new. The listener is made afresh at each look; the fittings are saved as every fitting is.
- **Tests**: row 2670 in the [test pass](../in-game-test-pass.md). The trailed wire's icon shipped in 0.508.1, the owner's pick; the plain receiver's in 0.510.1, from a second round of four
  (`assets/phobos-radio/requests/vlf-boat-fittings.json`).

## The ELF line as built (Radio 0.508.0)

Built 17 Dec 2026 with the boat's first receiver, on the owner's card `vl-elf-when` ("With the boat's first receiver") and their word that
day. VL14 to VL16, with what is not built named at the end.

- **The aerial is a line of the colony's: a power line, or a wire of its own** [O, by card `elf-own-line`, 17 Dec 2026: "Either: a power
  line, or a line of its own"; the power line alone in 0.508.0, the wire of its own in Signals and Society 0.511.0 with Framework 0.756.0]:
  the transmitter uses the longest run of live D'thorga Framework line leading out from its home tile (`ElfLines`), at least **2 tiles** and
  counted to at most **12** [A]. **The ELF aerial wire** (`PhobosRadio_ElfAerialWire`) is a wire of the Framework's line tools.
  **It carries power too since 0.546.1** [O, 23 Dec 2026: "I would rather fix it so that ELF wire also transmits power either through itself or
  through the lore that there's an 'additional cable'"]: a second, aluminium cable hangs below the aerial on the same poles, with the aluminium
  power wire's ohms [A] and its price on top of the aerial's own [O, 23 Dec 2026: "Let's add the extra materials"], so a tile costs 130 steel and 20 wood, and a component every fifth tile. Until then it carried none
  (`carriesPower`, false; 30 steel and 20 wood), and as only one wire stands between two tiles, a power line planned over it silently
  kept it and fed nothing: the owner's line to Toxo and to a radar site, 23 Dec 2026. Wire laid before carries power with nothing to re-lay. Both kinds cost goodwill where they cross a town's land and can be cut, so VL16's objecting towns and
  anyone who cuts the line come with it, and the data that rides power lines (`WireWays`) rides it too [A]. **With an ELF transmitter
  built, the world map offers Plan before any power place stands** (`RegisterLineUser`). Worked out once for each change to the lines
  (their `Version`), by a walk held to 512 steps.
- **The rock decides its depth** (VL15) [O for 300 m; A for the weights]: each tile scores the mean of its rocks (granite 1, marble and
  slate 0.6, sandstone and limestone 0.3, any other 0.5), the line the mean of its tiles; that share of the budget an all-granite line has
  (300 m at 76 Hz's loss a metre, by VL5's rule) is how deep it is heard. `ElfRule`, game-free, with its tests.
- **Two transmitters, the player's choice** (VL14) [O]: the **ELF transmitter**, 20,000 W from the home's power net, and the **ELF
  transmitter, fuelled**, which carries 300 chemfuel and burns 60 a day while on the air; its inspect text gives the days left [A for the
  figures]. Both after the new research **ELF line** (after the great station, 2500). Their own pictures are the owner's picks of 17 Dec 2026
  (`assets/phobos-radio/requests/elf-huts-paid.json`), shipped in 0.510.1.
- **The bell** (VL16) [A for the book's wording]: **Ring a code group** offers four from a short book: come up and listen, come up now (sent
  as a letter, the rest as messages), stay deep, go home. Each takes **15 minutes** on the line. **Send a slow letter** [O] takes free text
  at **12 letters an hour**, at most **24** letters, and at most **6** items wait at once. Every boat whose aerial is within the line's depth
  hears it, anywhere on the planet; land caravans hear it too.
- **The heartbeat** (VL16) [A]: each game hour on the air, every boat in reach is marked as having heard home. Each game hour, with or
  without a line, every vehicle with a fitted receiver is marked as listening, which starts her silence (0.509.0: before, only a
  colony with an ELF line started it). `GameComponent_PhobosHomeHeard` keeps both (saved, by the hull's ID) for the boat's silence (TB17, in
  [the tubes record](../archive/strategic-submarine-tubes.md)): `Silent(hull, hours)`. A VLF letter or broadcast she hears marks her too.
- **Cost** (stated, not measured): nothing by the tick. Once a game hour for each transmitter on the air, one pass over the VLF listeners;
  the line's tiles once for each change to the power lines.
- **It gets too hot** (Radio 0.559.0, slice ms-s8.4) [O, card ms-radio-heat]: after many hours in hot weather it rings at a quarter of its power, 6 dB down, so about 20 m less deep,
  until it has cooled ([as built](../machines-and-chemistry/machine-systems.md#the-big-transmitters-heat-as-built-slice-ms-s84-27-dec-2026)). The VLF stations do the same.
- **Not built**: a world-map view of each tile's rock before the player commits (VL15's planning view), recon satellites seeing the line,
  and the boat's own answer to a long silence (TB17's).
- **Tests**: rows 2671, 2672 and 2680 in the [test pass](../in-game-test-pass.md). The bell's icon shipped in 0.508.1, the owner's pick; the slow letter's in 0.510.1, from a second round of four
  (`assets/phobos-radio/requests/vlf-boat-fittings.json`).

## The aerial's ground: a real footprint (F8)

**The owner's answer** (card `vlf-aerial-footprint`, 16 Dec 2026): **"Make the towers a real footprint"**, once their paid picture lands
[O]. **Built in Signals and Society 0.512.0**, with the owner's picks of the paid pictures (17 Dec 2026), and split into a hall and its towers in 0.514.0 ([the split](#the-hall-and-its-towers-split-radio-05140)): [as built](#the-real-footprint-as-built-radio-05120),
below. Until then both stations drew the coast station's picture as a stand-in; a footprint must match where the picture puts the towers,
so it waited for the picture.

**What stood before** (Signals and Society 0.502.0, fault-read F8), and still stands for stations built then: the footprint is the hut only, 2 by 2 and 4 by 4. North of it lies an
**open aerial field**, 2 by 12 for the first station and 6 by 16 for the great one, centred on the hut (`CompProperties_VlfStation.aerialField`,
`AerialCells`). The station is off the air, with the reason on its inspect text, while any cell of the field holds a building or a roof, and
placing is refused where the field would run off the map (`PlaceWorker_VlfAerial`). Neither station turns: there is no turned picture.

**What the game does to a saved building whose size has changed** (read in the game's code, `Map.FinalizeLoading` and
`GenSpawn.SpawnBuildingAsPossible`, RimWorld 1.7) [C]. On load it sets down every saved building, smallest first, at its saved position. One
whose footprint now runs off the map, or covers any building or item it would wipe, or a pawn while it is impassable, is **refunded**:
destroyed where it stands, its materials in part left beside it (a station is not minifiable). Plants under it are cleared. The footprint
also grows round the saved position, south of the hut as well as north. **So changing `size` on the two Defs would destroy built stations
in some saves, with no warning.** That is not done.

**The plan, for when the picture lands** [A unless marked; for the owner to revise]:

1. **Before the paid run, the request is redrawn for the footprint.** Today its `size` lines say a 2 by 2 and a 4 by 4 footprint, with one
   mast standing up the canvas from the hut. A real footprint wants the towers drawn on their own ground: the first station's hut at the
   south end of **2 by 14** cells with its line of towers along the rest (Grimeton's six towers in a line), and the great station's hall in
   **6 by 20** cells with its ring of masts round the central one. The run is one try (the owner, 5 Dec 2026), so it must be redrawn first.
   **Done** (the owner's answer to `vlf-footprint-request`, 17 Dec 2026: "Rewrite it now for 2 by 14 and 6 by 20"): both entries of the
   request now draw the new footprints, centred on the canvas (drawSize 8 by 16 and 12 by 24, drawOffset none), seen almost straight
   down so a line of tall towers does not stand up the canvas over itself [A: the coast station's steep view suits one mast, not six];
   the great station takes Cutler's layout, two arrays of a centre mast in a hexagon of six, which fits six cells' width. The first
   station is the pilot: the great one runs only once its picture is looked at native size. Still waiting on `config/art.json`, for the
   owner to run.
2. **New Defs for the new footprint, the old ones kept** for stations already built. The two built Defs keep their 2 by 2 and 4 by 4 and
   their field check, leave the build menu, and work on as they are until deconstructed; their inspect text may say a rebuilt station takes
   the towers' ground. The new Defs take the footprint the picture shows, so the field check and its place worker are retired for them: the
   game itself refuses a footprint off the map or over another building. Saves that hold an old station keep it; nothing is moved or
   destroyed.
3. **A roof over the towers still puts the station off the air.** The game lets a roof be built over a building, so the roof half of the
   field check stays, over the footprint's tower cells, at the same 250-tick look.
4. **Whether colonists walk between the towers** is a choice for then: towers block, the wire overhead does not. One Def has one
   passability, so either the whole ground blocks (as the hut does now) or it is `PassThroughOnly`, slow to cross.
5. **Still not rotatable** until a turned picture exists.

What a next game would need: nothing shared; this is one RimWorld building's ground.

### The real footprint as built (Radio 0.512.0)

The plan above, steps 2 to 5, with these choices [A unless marked; for the owner to revise]:

- **Two new Defs**, `PhobosRadio_VlfStationFull` (2 by 14 [O]) and `PhobosRadio_VlfGreatStationFull` (6 by 20 [O]), drawing the owner's
  picks, try 1 each. The old `PhobosRadio_VlfStation` and `PhobosRadio_VlfGreatStation` keep their defNames, sizes, field check and
  stand-in, are labelled "(old pattern)", and have left the build menu. Both patterns share an abstract parent for their costs, power
  and research, so a figure is written once.
- **The roof check runs over the footprint's tower rows** (`CompProperties_VlfStation.hallRows`): the north 12 rows of the first station
  (its hall on the south 2), and the north 12 of the great one (its hall on the south 8: measured from the picture, where the hall drew
  7.6 rows deep, not the 4 the request planned). The station is no longer the building in its own cells, so only a roof counts there;
  placing one where a roof already covers the tower rows is refused (`PlaceWorker_VlfAerial`). Cost: one look every 250 ticks, over 24
  and 72 cells.
- **The great station's picture is drawn 0.65 cell north** (`drawOffset`), so the hall's foot stands on the footprint's south edge; the
  hall drew 0.7 cell past it. The first station's picture sits as requested. Both draw over open ground beside their footprint: the
  first station's cross-arms, guy anchors, hall and helix hut, and the great one's outer masts and copper ground wires.
- **Step 4, passing**: `PassThroughOnly`, path cost 30, a quarter cover, wind through it: colonists pick their way between the towers.
  The hall's rows are crossed the same way, as one building has one passability. Card `vlf-tower-passing` asked the owner, who chose to split
  the hall from the towers (0.514.0, below).
- **The Morse key is at the hall's south door**: the first station has an interaction cell just south of its footprint, and the key's
  call and walk both go there (`VlfKey.KeyEnd`); an old station is touched anywhere, as before.
- **The first station's picture is cut with `--all-white` at threshold 225 and soft 60** (the request's `art_plan`): the ordinary cut left
  the background's white inside the tower lattices and along the wires, and the default edge a pale rim on the wires. Its white
  ceramic insulators lose their white with it. The great station's ordinary cut was clean.
- **Tests**: rows 2684 to 2688 in the [test pass](../in-game-test-pass.md); 2619 now covers the old pattern's field.

### The hall and its towers, split (Radio 0.514.0)

The owner's answer to card `vlf-tower-passing`, 17 Dec 2026: **"Split the hall from the towers: No save has made use of v0.512.0 yet."** So
0.512.0's two Defs were replaced with no save conversion. The choices are the agent's [A], for the owner to revise:

- **Four Defs in place of two**: `PhobosRadio_VlfStationHall` (2 by 2) with `PhobosRadio_VlfStationTowers` (2 by 12), and
  `PhobosRadio_VlfGreatStationHall` (6 by 8) with `PhobosRadio_VlfGreatStationTowers` (6 by 12), the "great VLF station arrays". The
  halls keep the station comp, the power and the Morse key (its door now the cell just south of the 2 by 2 hall); the towers carry no comp.
  The hall's comp names its towers (`CompProperties_VlfStation.towers`, in place of 0.512.0's `hallRows`), and `TowersRect` puts them just
  north of the hall, centred across it, as the old field was.
- **The hall is solid, the towers are crossed**: a hall is `Impassable`, three-quarters cover and blocks the wind; the towers keep
  0.512.0's `PassThroughOnly`, path cost 30, a quarter cover and the wind through them.
- **One placing, two buildings**: placing a hall shows its towers as a ghost and lays their blueprint (`VlfTowers.LayFor`, called from the
  hall's place worker after placing; in god mode it builds them, as the game does the hall). Where their ground is not free, the hall is laid
  alone, a message gives the game's reason, and the towers are built from the Architect menu later. Towers stand only just north of a hall
  of theirs, built or laid out, and as wide as it, and never under a roof (`PlaceWorker_VlfTowers`, `VlfTowers.MayStand`).
- **Off the air without its towers**: at its look every 250 ticks, the hall finds towers of its Def standing on exactly that ground (the
  things in one cell), then counts the roofed cells under them (24 and 72). Missing, it is off the air and its inspect text says its towers
  are not built behind it. Destroyed towers leave the hall standing; a deconstructed hall leaves its towers, which the player may take down.
- **The cost is shared** [A]: the first station's hall 250 steel, 12 components and 10,000 work, its towers 350 steel and 12,000 work; the
  great hall 1,000 steel, 40 components and 40,000 work, its arrays 1,400 steel and 50,000 work. The totals are 0.512.0's. Hit points: the
  halls keep theirs (700 and 2,000); the towers have 500 and 1,500, and do not burn.
- **The pictures are cut from the one pick** (`ship_picks.py`, the request's `art_plan.parts`): the first station at shipped row 1612 and
  the great one at 1262, where only the aerial's leads cross. Each part keeps its own rows on a canvas the size of the part, clear elsewhere,
  and draws where it stood in the whole: the first hall at (8, 4) with no offset, its towers at (8, 13) half a cell north; the great hall at
  (12, 12) 0.65 cell north, as before, its arrays at (12, 15) 1.15 cells north. The whole is no longer shipped.
- **Tests**: rows 2684 to 2687 rewritten for the split, and row 2689 for towers missing and towers with no hall.

## The four questions, for the whole record

| | |
| --- | --- |
| **What it lets the player do** | Reach anyone of theirs anywhere on the planet, at any hour, one way; command a boat on patrol; ring a deep boat up; get orders through a flare; fix a boat's place at depth with friends' help |
| **What it stops them doing** | Talking back on VLF or ELF; hiding a great station; running one on a small grid; ringing a boat below the bell's depth |
| **How it changes the way they play** | Orders become standing and short; long silences mean something; a winter's power bill for a cold colony's station; rock and land matter for the line; a boat's depth is chosen against what she must hear |
| **Who else notices** | Every listener of the colony's; factions who log VLF and read it with a pad; crossed towns, who may object; raiders and recon satellites; the radio log; moods by the mail; direction finders when she answers |

## The order of slices

**Both come first in the hub's order** [O]: neither waits on rooms that close, the hull or any other part, and every slice gives players
something without a boat [A]. Each slice still waits for the owner's go.

```mermaid
flowchart TD
    V1["1. The VLF band in the kit: band, duct sum, noise, modes, depth rule, receivers (VL1 to VL6)"]
    V2["2. The first station: alternator and Morse; the broadcast and one-way mail (VL7, VL9, VL10)"]
    V3["3. The great station, de-icing, numbers-station ties, flares (VL8, VL11, VL12)"]
    E1["4. The ELF line: rock, bell, heartbeat, objections (VL14 to VL16)"]
    B["With the boat: masts, the wire, a repeater in the air, her fix, other factions' stations (VL17 to VL20)"]
    V1 --> V2 --> V3 --> E1 --> B
    V3 --> B
```

## Cost to run

Stated first, as the radio's rules ask; **nothing here is measured**, and each slice is recorded with `scripts/perf.py` when built,
asking the owner first.

| Work | How often [A] |
| --- | --- |
| A station's reach (VL2) | Once for each of its modes when it is built, changes power, de-ices or loses an array: a handful of sums. Kept as a radius in tiles |
| Whether a listener hears a station | A distance against that radius, when an item is sent and when the listener's state changes (a boat's depth, a caravan's halt). No path walk: VLF has no terrain |
| The depth rule (VL5) | One sum when a boat changes depth or a station's reach changes |
| De-icing (VL8) | One look at the map's temperature and weather a game hour, for each great station |
| The broadcast and its timetable | A small saved list; looked at when an item is posted and once a game hour, as radio mail's waiting list already is |
| The ELF line's depth budget | Once when the line is laid; it never changes after |
| An ELF line's fuel store (VL14) | One subtraction a game hour while it sends; a message when it runs low |
| An ELF letter (VL16) | Its letters counted out as game hours pass, as the broadcast's timetable is |
| The heartbeat (VL16) | One comparison a game hour for each boat at sea |
| The fix (VL19) | One sum when a fix is taken, and her error is a figure that grows with time, read when shown or used |
| Nobody has a VLF station | **Nothing at all** |

## Settings with their risk

Grades are the agent's proposals until the owner confirms them. **No setting is proposed**: nothing here puts the player's things or
people at risk by itself. Towns objecting to a line (VL16) is low (goodwill, slowly, with warning) and follows from the trust ledger's
own settings. Being found when she answers is SB40's, with its own row in the hub.

## Saves and removal

- **Safe to add** to a running colony: nothing exists until a station is built.
- **Saved**: each station's timetable and its fill choice; the ELF line as a world object with its tiles, its power choice and its fuel; an ELF letter part-sent; a boat's last fix and the time
  of it. A station's reach is worked out again on load, never saved.
- **Removal**: the stations are buildings and go as the radio's other buildings do. **The ELF line is a world object**, and a world object
  whose Def has gone breaks a save's load [I: as other world objects of ours], so the radio's uninstall sweep must take lines down first,
  and its README says so. Mail waiting on VLF falls back to "not sent", with a letter.

## Cross-links

- **Repeaters** (the radio's rule): VL18 leans on [the repeaters' record](../radio/radio-advice-and-relays.md#relays) for the flying repeater; it
  needs one new thing of them, a VLF fitting with its own mode. That record's "Relays" section gains a line pointing back here.
- **The hub**: [Part G](strategic-submarine.md#part-g-signals-and-knowing-where-she-is-sb43-to-sb46-and-sb73) links here; [Part F](strategic-submarine.md#part-f-depth-being-found-being-hit-sb38-to-sb42)'s depth
  ladder gives the metres VL5 compares with.
- **Radio links**: when VL1 is built, [radio links](../systems/radio-links.md) gains VLF's rows in the same commit (its own rule).

## The cards

**All eight answered by the owner** on the Decisions page (16 Dec 2026). Every option offered is kept, with the agent's lean and what the
owner chose; the cards are removed from `config/decisions.json`.

| Card | Options offered | The agent's lean [A] | The owner chose [O] |
| --- | --- | --- | --- |
| **Which VLF stations** (VL7, VL8) | Two: an alternator with Morse, then the great station; the great station only; three, with one between | Two | **"Two: an alternator with Morse, then the great station"** |
| **The great station's power** (VL8) | 12,000 W; 6,000 W, as our radar; 30,000 W | 12,000 W | **"30,000 W"**: against the lean, about a whole mid-game colony's output |
| **The trailed wire's depth** (VL6, VL17) | 60 m at a third of her speed; 120 m; 200 m | 60 m | **"60 m, at a third of her speed"** |
| **The bell's depth** (VL15) | About 300 m; about 200 m; about 450 m | About 300 m | **"About 300 m"** |
| **The ELF line's power** (VL14) | From a hut on a home map; its own fuel, brought by caravan; silver upkeep | From a hut | **Other, in the owner's words: "Offer both a hut and fuel as two choices to the player?"** Taken as both, the player's choice [A: the question mark read as a yes, for the owner to revise] |
| **What ELF sends** (VL16) | Code groups from a short book; code groups and slow letters; the one bell | Code groups | **"Code groups, and slow letters"**: against the lean, so the ELF line carries the slowest mail there is |
| **Fill traffic** (VL11) | The player's choice, on at first; always; never | The player's choice | **"Your choice, on at first"** |
| **A navigation chain** (VL19) | Yes, from three stations; no, fixes at the surface only; later, in generation 3 | Yes | **"Yes, from three stations"** |

### The vl- cards (16 Dec 2026)

**All six answered by the owner** on the Decisions page (16 Dec 2026), and removed from `config/decisions.json`. Every option offered is
kept here.

| Card | Options offered | The agent's lean [A] | The owner chose [O] |
| --- | --- | --- | --- |
| `vl-morse-key` (VL7) | Tape, as built; a colonist at the key when one is free, tape otherwise; always a colonist | A colonist when free | **"A colonist at the key when one is free, tape otherwise"**: built in 0.498.0 |
| `vl-elf-when` (VL14 to VL16) | With the boat's first receiver; now, on the world; now, with a land use invented for it | With the boat | **"With the boat's first receiver"** |
| `vl-boat-rows` (VL17 to VL20) | With her, slice by slice; their land halves now | With her | **"With her, slice by slice"** |
| `vl-numbers-ties` (VL11) | Tie each in as its numbers-station row is built; a small VLF part now; keep only the filler button | Each with its row | **"Tie each in as its numbers-station row is built"**: a line for the numbers-station record's slices |
| `vl-whistlers` (VL12) | A line in the radio log; a sound at the receiver; leave it out | A sound | **Other: "Both a sound at the receiver and a line in the radio log"**: built in 0.498.0 |
| `vl-deep-mines` (VL13) | Build the tie now; later, with other underground work; drop it | Drop it | **"Drop it"**: VL13 is not built |

**As built (Radio 0.498.0)** [A unless marked]:

- **The key** (`VlfKey`, `JobDriver_PhobosVlfKey`): a station whose Def says `keyed` (the first station) calls, when a Morse item is due,
  the free colonist with the best Intellectual (ties to the nearest) who can use their hands and reach it. They walk to the station and key
  it at **15 words a minute plus half their skill** (15 to 25; the tape is 18) [A; S that hand telegraphers sent about 20 to 35], for as
  long as that takes, learning a little Intellectual. One pair of hands: a station has one key. With nobody to call, or the call come to
  nothing within the hour, the item goes by tape at the next hour. The radio's desk call (`RadioDeskCall`) is for radio desks; the key is
  at the VLF station itself, so it has its own small call, in the same form.
- **The whistlers** (`VlfWhistlers`): while any map the game keeps has lightning weather, each place that listens on VLF hears them once a
  storm, at night where it is (20:00 to 05:00) [S that they are heard best at night; A for the hours]: a line in the radio log, and at a
  home the sound at its receiver. **The sound is real recordings** by Stephen P. McGreevy (Auroral Chorus II on the Internet Archive,
  marked public domain; credited), ten cuts on the owner's Picks page (`assets/phobos-sounds/recordings/whistlers.json`). **The owner picked
  try 02790 on 16 Dec 2026** (an Alberta nose whistler, June 1996), shipped as `PhobosRadio_VlfWhistlers` through `export_sound.py` in
  Radio 0.501.0, 6 dB under the game's parked generator (agent's choice). Cost: one look at each map's weather
  a game hour; the listeners only during a storm.
- **Tests**: rows 2617 and 2618 in the [test pass](../in-game-test-pass.md).

## Who chose what

- **The owner (15 Dec 2026):** the VLF station and the ELF line as two things, the line a place on the world map; the ELF line reaches
  hundreds of metres down, not any depth; both are the radio's, stand on land and come first in the hub's order; the VLF band as part of
  the link-budget kit, with broadcasts, the slowest mail and numbers stations; research and record only.
- **The owner, by card (16 Dec 2026):** two stations, an alternator with Morse and then the great station; the great station at 30,000 W;
  the trailed wire to 60 m at a third of her speed; the bell to about 300 m; the ELF line powered by a hut or by fuel, as the player
  chooses; code groups and slow letters; fill traffic as the player's choice, on at first; a navigation chain of three stations.
- **The agent's, for the owner to revise:** everything else marked [A]: sea water at 4 S/m; the sky's noise 80 dB above the receiver;
  one attenuation for day and night; the HF scale; the speeds of the three modes; the bandwidth rule; the first station's 6,000 W;
  de-icing from the map's weather; three sends; the 400-byte letter; 24 letters to an ELF letter; the fuel store's form; the rock's
  weights; the heartbeat; drift of 1 km a day; other factions' stations; the order of slices.

## Limits and unknowns

- **Day and night, and ice caps**, change VLF's loss in reality; no figure was read, so ours has one figure for both.
- **The sky's noise is one authored figure.** ITU-R P.372-18 has the real figures by place, season and hour, and was not opened. Our
  VOACAP-based tables stop at 518 kHz.
- **ITU-R P.684-8 and P.527-6 were not opened**: the duct form and sea water's conductivity are textbook forms, not checked against them.
- **How deep a trailed wire lets a boat be, and at what speed**, was not found; the figure is authored.
- **ZEVS is weakly sourced** (satellite pictures and an inferred power), and is named for the parallel only.
- **No VLF figure for Omega's or North West Cape's antennas** beyond what the table gives.
- **A fix's error, and a boat's drift**, have no source read (as the hub found).
- **Whether VOACAP's noise goes below 518 kHz** is unknown; the build looks before choosing VL3's source.
- **Nothing is measured** in the owner's game.

## Sources

Read on 15 Dec 2026. "Wikipedia" is a secondary source and is named as such; where an article marks a claim "citation needed", this
record says so beside it. Nothing here implies any of these authors endorses our design; our figures are authored unless a row says
otherwise.

- **VLF in general**: [Wikipedia, Very low frequency](https://en.wikipedia.org/wiki/Very_low_frequency): 2 to 3 dB per 1,000 km;
  5,000 to 20,000 km (citing Hunsucker); 10 to 40 m and "at least 40 m" into salt water (in disagreement); CW 15 to 20 words a minute,
  FSK 50 to 75 bit/s, MSK up to 300 bit/s; antennas of 50 to 100 Hz bandwidth, Q over 200, up to 250 kV, radiating 10 to 50 percent;
  ferrite loops for reception; sferics and whistlers. The article's later sections (time signals, lightning location, mines, amateur
  use) were read only in summary and are not cited here.
- **Submarines**: [Wikipedia, Communication with submarines](https://en.wikipedia.org/wiki/Communication_with_submarines): VLF "just over
  one hundred feet (30 metres)" and "a few tens of metres" (the latter marked citation needed); about 300 bit/s (marked citation needed);
  the buoy and the trailing wire (both marked citation needed); ELF "to depths of hundreds of metres"; ZEVS's electrodes about 60 km apart.
- **Cutler**: [Wikipedia, VLF Transmitter Cutler](https://en.wikipedia.org/wiki/VLF_Transmitter_Cutler), citing Klawitter, Herold and
  Oexner, *Langwellen- und Längstwellenfunk* (Siebel, 2000) for the masts, and Marten, *Spezial-Frequenzliste 2007–2008* for MSK. Its
  lead's 1.8 MW is marked citation needed and its body says 2 MW.
- **Jim Creek**: [Wikipedia, Jim Creek Naval Radio Station](https://en.wikipedia.org/wiki/Jim_Creek_Naval_Radio_Station), citing the
  Center for Land Use Interpretation for 24.8 kHz and 1.2 MW, and the Seattle Times (Bernton, 26 Feb 2019) for the station named as a
  target.
- **North West Cape**: [Wikipedia, Naval Communication Station Harold E. Holt](https://en.wikipedia.org/wiki/Naval_Communication_Station_Harold_E._Holt),
  as read for the hub; no Australian government page was opened.
- **Grimeton**: [Wikipedia, Grimeton Radio Station](https://en.wikipedia.org/wiki/Grimeton_Radio_Station).
- **Navigation**: [Wikipedia, Omega (navigation system)](https://en.wikipedia.org/wiki/Omega_(navigation_system)) (station G near
  Woodside, Victoria; its accuracy figures differ within the article); [Wikipedia, Alpha (navigation)](https://en.wikipedia.org/wiki/Alpha_(navigation)).
- **TACAMO**: [Wikipedia, TACAMO](https://en.wikipedia.org/wiki/TACAMO) (the article carries a "needs more citations" banner; no wire
  length is given, and none is cited here).
- **ELF**: [Wikipedia, Project Sanguine](https://en.wikipedia.org/wiki/Project_Sanguine) (where "Project ELF" redirects: 76 Hz, the
  lines, 2.6 MW and about 8 W, 300 A, the boreholes, the Laurentian Shield citing Jones, *New Scientist*, 1985; the reported 15 minutes;
  Sanguine's size and why it stopped); [Wikipedia, Extremely low frequency](https://en.wikipedia.org/wiki/Extremely_low_frequency) ("a
  few characters per minute"; the Earth as part of the antenna; it dates the US system 1985 to 2004, against 1989 elsewhere);
  [Wikipedia, ZEVS (transmitter)](https://en.wikipedia.org/wiki/ZEVS_(transmitter)) (its only references are Wikimapia: weak).
- **The US Navy's own summary**: [Federation of American Scientists, "Extremely Low Frequency Communications Program"](https://nuke.fas.org/guide/usa/c3i/elf.htm)
  (maintained by Steven Aftergood, originally by John Pike, updated 26 Feb 2004): "much slower speeds and at significantly shallower
  depths" without ELF.
- **Flares**: [Stanford SOLAR Center, SID Space Weather Monitors](https://solar-center.stanford.edu/SID/): VLF signal strength tracks
  sudden ionospheric disturbances; more than 2,500 monitors; now supported by the Society of Amateur Radio Astronomers.
- **ITU-R, named and not opened**: [P.684-8 (08/2022), "Prediction of field strength at frequencies below about 150 kHz"](https://www.itu.int/rec/R-REC-P.684/en);
  [P.372-18 (09/2026), "Radio noise"](https://www.itu.int/rec/R-REC-P.372/en); [P.527-6 (09/2021), "Electrical characteristics of the
  surface of the Earth"](https://www.itu.int/rec/R-REC-P.527/en). Their landing pages were read for titles and versions only.
- **Textbook forms**: skin depth δ = 1 / √(π f μ₀ σ) and 8.69 dB per skin depth; the earth-ionosphere duct's 1 / sin(d / R) spreading.
- **Code**: our own, read in this repository: `BandPath`, `upgradeHearsOnly`, `RadioFlare`, `LinkDelay`, `hfMetresPerWorldTile`; the game's
  `World.NaturalRockTypesIn`, as the hub read it.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (17 Dec 2026):** **every row is built or waits on a card.** **The boat's first receiver and the ELF line are built** (VL6's boat row, the first half of VL17, and VL14 to VL16; Signals and Society 0.508.0 with Framework 0.754.0: [the receiver](#the-boats-first-receiver-as-built-radio-05080-framework-07540), [the line](#the-elf-line-as-built-radio-05080)). **Slices 1 to 3 are built**: the VLF band, its sums, the depth rule,
the receivers, the first station, the broadcast and one-way letters (VL1 to VL7, VL9, VL10; Signals and Society 0.496.0,
[as built](#slice-1-and-2-as-built-radio-04960)), and the great station with its ice, filler and the flare (VL8, VL11 in part, VL12 in
part; 0.497.0 with Framework 0.730.0, [as built](#slice-3-as-built-radio-04970)). **The owner answered the six vl- cards the same day**
([the vl- cards](#the-vl--cards-16-dec-2026)): a colonist at the first station's Morse key and whistlers as a sound and a log line are
built (0.498.0; the sound waits for the owner's pick); **the ELF line (VL14 to VL16) and the boat's rows (VL17 to VL20) are built with the
boat**; VL11's ties come with each numbers-station row; VL13 is dropped. It is Part G of [the strategic submarine](strategic-submarine.md#part-g-signals-and-knowing-where-she-is-sb43-to-sb46-and-sb73)
(SB43 to SB46, and SB73), written as rows VL1 to VL20. The owner answered its eight cards on 16 Dec 2026 ([the cards](#the-cards)): two
stations, the great one at 30,000 W, the wire to 60 m, the bell to about 300 m, the ELF line powered by a hut or by fuel, code groups and
slow letters, fill traffic as the player's choice, and a navigation chain. **The towers' real footprint** (the owner's card of 16 Dec 2026) **is built**, with the stations' paid pictures (Signals and Society
0.512.0), and each station is a hall with its towers as a building of their own since 0.514.0 (the owner's card vlf-tower-passing):
[the aerial's ground](#the-aerials-ground-a-real-footprint-f8).
