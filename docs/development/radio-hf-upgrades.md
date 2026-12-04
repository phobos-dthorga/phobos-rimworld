# HF station upgrades, new antennas and three more bands (30 Nov 2026)

**Status (30 Nov 2026):** slice A built in Radio 0.86.0 (the HF station's upgrades, the manpack's key, the noise blanker, 3 kHz HF
channels; rows 850 to 852) and slice B in Radio 0.87.0 with Framework 0.389.0 (the station battery, both chemistries, its two settings,
off-grid solar; rows 854 to 858) and slice C in Radio 0.88.0 (80, 15 and 10 m, seven dipoles, fan wires; rows 859 and 860) and slice D in
Radio 0.89.0 with Framework 0.391.0 (digital, the all-mode desk, the beacon monitor, RF in the shack, the operator's ear; rows 861 to 866)
and slice E in Radio 0.97.0 (the trap vertical, the long wire, the tuner and SWR meter; rows 880, 1723 and 1724) and slice F in Radio 0.109.0
(the Yagi beam and its rotator; rows 893 and 894) and slice G in Radio 0.110.0 (TVI and its setting; row 895): every slice built, none
tested in game. The owner chose every piece by card on 30 Nov 2026 ("I want to make some
upgrades for the HF station! If anything beneficial happens to come out for all the other stations too, then more the merrier"); the
build goes in the slices [below](#build-order-a), each its own commit.

## Read this first

- **Everything here builds on [HF, the radio's Phase 2](radio-hf.md)**: the HF station, the dipoles and their masts, the manpack,
  VOACAP's tables and the ground wave. That record's rules hold: the world's scale for HF (30 km a tile), no licence tiers.
- **Four pieces help every station, VHF too**: the noise blanker, the station battery, the off-grid solar panel and the ferrite chokes.
- **The station battery shares the vehicles' battery model** (the owner, 30 Nov 2026: "we could do more with our building upgrades by
  making it more lifelike as our vehicle sim code is"). The chemistry moves out of the vehicles into D'thorga Framework as one game-free
  rule, used by both; nothing about the vehicles' batteries changes.
- **The Yagi's rotator follows the signal** (the owner, 30 Nov 2026: "perhaps we could have them rotate in the direction for where the
  signal is?"). The link budget learns direction for the first time, for this one antenna.
- **No receive preamplifier on HF, on purpose** [A]: on HF the sky's own noise is far above any receiver's, so a preamplifier gains
  nothing. Physics sets the kit.
- **Already works, nothing to build**: the heavy linear amplifier (400 W) on the HF station's coax, as `Amplifier.ThroughWatts` takes no
  band; and coax loss on HF, already scaled with the square root of frequency from its 146 MHz rating (about 1.8 dB per 100 m on 40 m).
- **ALE is honest about what it adds** [A]: a link between tiles already weighs every band both ends share and keeps the best
  (`LinkBudgetService.EvaluateWorld`), which is what real ALE's band choice does. ALE here is the selective call on HF, under HF's name.
- Marks: **[O]** the owner's, **[A]** the agent's, for the owner to revise. Figures not checked against a source say **authored** or
  **unverified**.

## The owner's cards (30 Nov 2026)

Each card as put; the chosen options first and marked.

### First round

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 1 | Quick upgrades, reusing the VHF desk's (several could be picked) | **All four**: the Morse key on the HF station (and the manpack sends Morse); a second transceiver; ALE (the selective call on HF); the waterfall tab | |
| 2 | New station upgrades (several) | **All four**: digital modes (FT8-style); a beacon monitor; a noise blanker for every station; a station battery for every station | |
| 3 | New HF antennas (several) | **All four**: a vertical with radials; a fan dipole upgrade; a long wire with an automatic tuner; a Yagi beam on a rotator | |
| 4 | More bands (80 m, 15 m, 10 m) | **Now, with dipoles** | Later, in a slice of their own (the agent's lean). Now, multi-band antennas only |

### Second round, after the owner's two notes

The owner's notes between the rounds: the battery "more lifelike as our vehicle sim code is", and the rotators turning "in the
direction for where the signal is"; then "Anything more you can think of yourself along those lines?", answered by the agent's list of
lifelike extras, put as the first two cards.

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 5 | Lifelike extras: weather and antennas (several) | **The tuner and an SWR meter**: multi-band antennas need the tuner to retune on each band change; a station meter shows forward and reflected power, SWR and battery volts | **Coax water ingress** (the agent's lean): outdoor coax slowly takes on water in rain unless its joints are taped; loss creeps up over weeks, shown on the link sheet; self-amalgamating tape as an upgrade or a re-seal job; low risk. **Lightning and grounding**: tall towers draw strikes; a grounding kit and arrestor protect the station, else a strike can break it down or start a fire; a gizmo to disconnect the coax; moderate risk, a setting on. **Wind and ice**: the rotator parks and a crank-up tower winds down in high wind, or the beam is damaged; freezing rain sags or snaps dipole wires; moderate risk, a setting on |
| 6 | Lifelike extras: the radio room and power (several) | **All four**: RF in the shack and ferrite chokes (the agent's lean); TVI, a mood hit for colonists watching a nearby television; the operator's ear; off-grid solar and time sync | |
| 7 | The station battery's chemistry | **Both, as the vehicles' two fittings** (the agent's lean): lead-acid early, LiFePO4 behind Microelectronics | Lead-acid only. Lithium only |
| 8 | The station battery's wear and freezing | **As the vehicles', with two radio settings of its own, both on** (the agent's lean) | Follow the vehicles' two settings. Wear only, no freezing. Neither |

### Third round

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 9 | What a digital-only contact carries | **In touch, the logbook and short requests** (the agent's lean): a convoy reached only by digital is in touch; far settlements can be worked for logbook contacts and QSL cards; short faction requests go through (a trader, help). No chats, lessons or advice | In touch and the logbook only. The logbook only |
| 10 | Art for the three new antenna buildings | **Paid, three pictures** (the agent's lean): the vertical, the long wire's pole with its tuner box, and the Yagi head drawn apart so it can turn; the tower reuses the lattice tower's picture; two tries each, about US$0.33; the new bands' dipoles composed from the existing parts | Paid Yagi only, the others composed from parts. Wait, build first with the game's placeholder shapes |
| 11 | What the beam does with several calls, or none | **The latest call, then it parks** (the agent's lean), **with the other two as a choice on a gizmo** (the owner's words: "settings for the other two as a gizmo for players who wish otherwise") | The strongest need: the call with least to spare. The latest call, then a slow sweep, listening |

### The owner's notes during the design

- **"If SSB is an upgrade or something, then typically, a lot of digital modes rely on that themselves"** (30 Nov 2026): digital is
  audio tones fed into an SSB transmitter, so **the digital interface fits only a station with SSB**: the HF station, and the radio
  terminal (a software radio does any mode). The VHF desk is FM-only.
- **"We should probably change the 25 kHz channel width for HF, because on HF, that is [...] humongous"** (30 Nov 2026): HF channels
  become 3 kHz ([below](#channels-on-hf-o)).

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 12 | An all-mode transceiver upgrade for the VHF desk (SSB and CW on 2 m and 70 cm), so it can take the digital interface | The owner's words: "You can get SSB with VHF and sometimes, UHF, it's just not all that common". **Read by the agent as yes, an uncommon, dearer upgrade**; **confirmed by the owner** on D'thorga Companion's Decisions page, 30 Nov 2026 (`vhf-all-mode-desk`) | Yes, all-mode upgrade (the agent's lean, as put). No, the desk stays FM. Later, in a record of its own |

**A correction the agent made to card 6** [A]: the card said the operator's ear helps "Morse and digital". Digital is decoded by the
computer, not by ear, so the ear shifts **Morse and SSB voice**; digital is unchanged by who sits at the desk.

## The pieces

Every figure is authored unless its line names a source. Each piece answers the four questions (`designs.md`).

### On the HF station: the quick four [O]

The HF station gains the building upgrades comp it lacks, and the existing upgrades list it.

| Upgrade | What it does | Figure |
| --- | --- | --- |
| **Morse key** (existing, `PhobosRadio_UpgradeMorseKey`) | Works a far party by CW when voice cannot reach | CW in 500 Hz needing 3 dB against SSB in 2.4 kHz needing 10 dB: about 14 dB better (the Morse record's figures, approximate) |
| **Second transceiver** (existing) | Two channels instead of one | `channels` 2 |
| **ALE controller** (a new Def on the existing `selectiveCall` figure) | A call nobody hears wakes the on-call colonist, as the selective call does on VHF | Real basis: MIL-STD-188-141 automatic link establishment (named, not read) |
| **Waterfall** | The VHF desk's waterfall tab on the HF station, behind the same setting | No figure |

- **The manpack sends Morse** [A, card 1's note]: real military manpacks have a key socket. It counts as a key at the convoy's end, so a
  convoy with a manpack and a home HF station with a key are in touch by Morse.
- **Four questions.** Lets: the HF station keep far parties in touch by Morse, serve more radios, wake someone for a call. Stops:
  nothing. Changes: the HF desk gets fitted out as the VHF desk is. Outside notices: a convoy's in-touch mood; a faction's call answered.
- **Risk: none. Cost:** as the VHF desk's upgrades: figures read when links are worked out, about once a second, never per frame.

### Digital modes [O]

- **The kit:** a **digital interface** upgrade (a computer and a sound-card interface) on **a station with SSB** (the owner's note):
  the HF station and the radio terminal (a computer and a software radio already, so its upgrade is cheaper). The VHF desk takes it only
  with the all-mode transceiver below.
- **The all-mode transceiver** [O, card 12; confirmed by the owner, 30 Nov 2026]: an uncommon, dearer upgrade on the VHF desk giving SSB and CW on 2 m
  and 70 cm (real basis: all-mode VHF/UHF sets such as Icom's IC-9700, named, not read). SSB voice is about 9 dB better than FM for the
  same power (2.4 kHz needing 10 dB against 12.5 kHz needing 12; the Modes' own figures), but only between ends that both have SSB:
  settlements' stations, the terminal, another all-mode desk. Convoys' FM radios still need FM.
- **Channels:** one 3 kHz HF channel carries **many digital signals at once** (FT8 signals are about 50 Hz wide, sourced from the same
  paper), so a digital use shares its channel among many radios, not one at a time (authored: 20 a channel).
- **The mode:** a new `ModeDef`, weak-signal digital: **decodes at about −21 dB signal-to-noise in 2.5 kHz** (FT8, **sourced**: Franke,
  Somerville and Taylor, "The FT4 and FT8 Communication Protocols", QEX July/August 2020; `radio-reference-checks.md`). About 31 dB better
  than SSB voice. Keyed half the time (FT8's alternate 15-second periods, sourced from the same paper's protocol), and a constant
  envelope, so its amplifier runs more efficiently than for SSB (0.6, authored, as FM).
- **What it carries** [O, card 9]: in touch with a convoy (its mood and its reach home), logbook contacts and QSL cards with far
  settlements, and short faction requests (a trader, help). No chats, lessons or advice.
- **Who answers** [A]: settlements' HF stations, and the manpack (a data modem, as real military manpacks carry). No relays carry it: they
  are voice repeaters, as for Morse.
- **Four questions.** Lets: a far convoy or town be reached when neither voice nor Morse can. Stops: talk; digital carries only short
  messages. Changes: the station's computer becomes worth fitting, and its siting matters (RF in the shack, below). Outside notices:
  factions (requests answered from further), the logbook (far contacts), the convoy's mood.
- **Risk: none. Cost:** one more mode weighed only after voice and Morse find nothing, as Morse is now.

**As built (Radio 0.89.0)** [A]: `RadioDigital` decides who can send it (`Can`), on links between tiles through a receiver's need shift
(`EndSide.NeedShiftDb`, for time sync and the ear); a convoy tries voice, Morse, then digital (`ByDigital`); faction requests try voice,
then a direct digital hop (`RadioDiplomacy.RequestReach`, used by the call menu only, so nothing that talks goes by digital). The desk's
digital interface is a second Def with the all-mode transceiver as its prerequisite. **Not built**: many digital signals sharing one
channel, as no digital use is counted on the map's ledger yet.

### Beacon monitor and time sync [O]

- **What it is:** an upgrade on the HF station: a receiver listening to beacons round the planet (real basis: the NCDXF/IARU
  International Beacon Project, named, not read), and a time-signal receiver for the station's clock.
- **What it shows:** the HF bands tab shows **today's real state** of each band and direction (the day's held roll that decides whether a
  path is open) beside the forecast's chance. Without it, only the chance.
- **Time sync** [O, card 6]: digital needs its clock right to about a second; a station without time sync decodes digital **3 dB worse**
  (authored). The beacon monitor gives it.
- **Four questions.** Lets: the player call at the right hour with certainty. Stops: nothing. Changes: the timetable is read, not
  guessed. Outside notices: nothing beyond the station; a choice.
- **Risk: none. Cost:** the tab reads rolls already held; only while the tab is open.

### Noise blanker, for every station [O]

- **What it does:** cuts the colony's own man-made noise (generators, terminals, engines) at the receiver by **6 dB** (authored; real
  noise blankers act on impulse noise). Never the sky's noise, never jamming.
- Fits the base station, the radio terminal and the HF station.
- **Four questions.** Lets: a station hear past the colony's own machines. Stops: nothing. Changes: where the generator sits matters a
  little less. Outside notices: nothing; a choice.
- **Risk: none. Cost:** a figure read when the noise floor is worked out, as today.

### The station battery, for every station [O]

**The model is the vehicles' house battery** (`house-battery.md`), moved into D'thorga Framework as one game-free rule both use.

| | Lead-acid | LiFePO4 |
| --- | --- | --- |
| Size | 100 Ah at 12 V, 1.2 kWh (50 watt-days) | The same |
| Usable | To **half** (the vehicles' cut-off), a low warning at 60 % | To **a tenth**, a low warning at 20 % |
| Research | Local radio | Microelectronics, as the vehicles' |
| Cold | Freezes run down in a freezing room (the vehicles' curve: about −8 °C flat, −24 °C at half; secondary, unverified) | No charging below 0 °C; never freezes |
| Wear | Deep drains and sitting run down wear its capacity (the vehicles' curves) | None (a simplification, as on vehicles) |

- **How it works:** the station's charger floats the battery from the grid, easing off as it nears full (Framework's
  `BatteryChargeRule`), and its draw is added to the station's from the grid while it charges. When the grid fails, the station runs
  from the battery at its own draw until the cut-off, then goes dark. A station switched off, broken down or out of action in a flare
  stays dark whatever its battery holds.
- **What it means in play:** the HF station's 80 W runs about 7.5 hours on lead-acid and 13.5 on lithium; the desk's 60 W about 10 and
  18 (from the figures above).
- **The battery is lost with the station**: deconstructing returns the upgrade's materials as the framework does for every upgrade;
  the charge is not kept.
- **How the model is shared, as built** [A]: the vehicles' house battery is XML for their system engine, not code that could be lifted
  out, so "moved into the Framework" became a **game-free rule with the same figures** (`StorageBatteryRule`, the chemistry Defs in
  `PhobosBatteries.xml`), and **a gate test holds the vehicles' XML and the Defs to each other figure by figure**
  (`tests/test_battery_chemistry_matches_vehicles.py`). Nothing about the vehicles' batteries changed. A new battery arrives charged
  (an agent default). The radio terminal had no upgrades comp, so it gained one with its battery (a fix: three upgrades named it).
- **Settings** [O, card 8]: **"Station batteries wear"** (low risk: a slow loss shown on the station, on) and **"Run-down station
  batteries freeze"** (moderate: the battery is lost, warned of by a message as it runs down in the cold, on).
- **Four questions.** Lets: the radio stay up through a power cut, the moment it is needed most. Stops: nothing. Changes: a cold radio
  room and a flat lead-acid battery become a thing to watch. Outside notices: the colony's calls for help during a blackout; a message
  when it runs low.
- **Cost:** one sum a station each rare tick (every 250 ticks), only on stations with a battery fitted.
- **Since Radio 0.186.0** a station may carry a radioisotope cell as well, and a battery that cut out waits for some charge before it gives power again ([radioisotope power](rtg.md)).

### Off-grid solar [O]

- **What it is:** a **200 W solar panel** upgrade on any station (the vehicles' panel's figure), charging its battery by daylight (the
  map's sky glow, as the game's solar generator reads it, times the charge controller's 0.85, the vehicles' figure). With no battery
  fitted, it does nothing.
- **Relays** [A]: a station at a remote outpost or a relay hut can stand off the grid. This leans on the relays in
  [radio advice and relays](radio-advice-and-relays.md#relays): a station that is a repeater (`PhobosRadio_UpgradeRepeater`) keeps
  passing calls on through a blackout while its battery and panel hold, so a relay site needs no generator.
- **Simplification:** the panel is assumed outside the room; the station being under a roof does not shade it.
- **Four questions.** Lets: a station with no grid. Stops: nothing. Changes: outposts and relay sites can be built without power lines.
  Outside notices: the calls the relay keeps passing on.
- **Risk: none. Cost:** a term in the battery's sum.

### RF in the shack and ferrite chokes [O]

- **What happens:** a station sending **100 W or more** (after its amplifiers) into an antenna whose feed is within **10 cells** of the
  station (authored), with no chokes, puts RF back down the coax: **its digital interface's computer locks up** while it sends, so its
  digital contacts fail, and the inspect line says why. The radio terminal, itself a computer, loses digital the same way.
- **The cure:** a **ferrite chokes** upgrade, cheap, on any station.
- **Four questions.** Lets: nothing new. Stops: digital from a badly sited, high-power station. Changes: antenna siting and the chokes
  matter. Outside notices: the logbook and requests that do not get through.
- **Risk: low**, nothing is lost; no setting (agent's grade). **Cost:** checked when links are worked out.

### TVI [O]

- **What happens:** while a station sends 100 W or more, a colonist watching a television within **15 cells** of it (authored) gets a
  small mood thought, **"Radio on the telly again" (−2, authored)**, for as long as they watch and a little after.
- **Setting** [A]: **"Strong signals spoil nearby television"**, on (low risk: a small mood hit).
- **As built (Radio 0.110.0)** [A]: `RadioTvi.Spoil`, called from a station's rare tick while it sends, finds the colonists on the game's
  `WatchTelevision` job whose television is within the rules' `tviCells` of an antenna sending `tviWatts` or more (through its
  amplifiers), and gives them `PhobosRadio_Tvi` (-2, 0.1 days, one at a time).
- **Four questions.** Lets: nothing. Stops: nothing. Changes: where the radio room sits against the rec room. Outside notices: the
  colonists, by mood; the colony feels the station.
- **Cost:** while a station sends at that power, a look every rare tick at the colonists watching television on its map.
- **The cure (Radio 0.186.0):** a **harmonic filter** on every amplifier the signal goes through, or on the HF station where there is none ([slice 3](radio-upgrades-review.md#slice-3-as-built-radio-01860)).

### The operator's ear [O, with the agent's correction]

- **What it does:** the colonist at the station shifts the signal Morse and SSB voice need by **up to 3 dB** each way from their skill
  (authored: a beginner needs 3 dB more, a master 3 dB less, the middle none). Digital is unchanged.
- **As built (Radio 0.89.0)** [A, for the owner to revise]: the "skill" is **hours on the air** (`RadioOperators`' practice record),
  not a vanilla skill; the operator is the most practised colonist on radio watch on the station's map, and with nobody on watch nothing
  shifts. Only links between tiles, where Morse and SSB are used.
- **Four questions.** Lets: a skilled operator reach further by ear. Stops: nothing. Changes: who keeps the radio room matters. Outside
  notices: the far parties reached or missed.
- **Risk: none. Cost:** one figure added to the mode's need when a link is weighed.

### The tuner and the SWR meter [O]

- **What it does:** a multi-band antenna (the vertical, the long wire, a fan dipole) is not resonant everywhere. Each such antenna gives an
  SWR per band (authored), and the line's loss rises with it (the mismatched-line loss formula, the ARRL Antenna Book's, **unverified**).
  The HF station's own tuner matches up to **3:1** (common for built-in tuners, unverified); beyond that the long wire's own tuner at its
  feed does it.
- **The meter:** the HF station's inspect line and its net tab show forward and reflected power, SWR and, with a battery, its volts.
- **Retuning** [A]: shown, not timed: the meter says which band the tuner is on. A retune delay was considered and left out, as a
  station weighs all its bands at once.
- **Four questions.** Lets: the player see why one band is weaker. Stops: a long wire without its tuner on a band it does not suit.
  Changes: one good dipole against one cheap multi-band wire becomes a real choice. Outside notices: nothing; a choice.
- **Risk: none. Cost:** a figure per antenna and band, read with the link.

**As built (Radio 0.97.0)** [A]: `TunerRule` (game-free, tested) gives the feed's whole loss from the cable's matched loss, the
antenna's SWR on the band (`swrByBand`; a band not listed is matched), the set's tuner (`tunerMaxSwr`: the HF station's 3, none on the VHF
sets) and a tuner at the antenna (`tunerAtAntenna`, 0.5 dB); the endpoint adds what it costs over the matched loss on each band
(`RadioEndpoint.MatchLossOn`). The meter is a line per antenna on the HF station's inspect text (`RadioTuner`), kept a rare tick.
**For the vehicles' HF sets** (`radio-vehicle-hf.md`): their antennas' stand-in `untunedLossDb` could become an SWR and the set's tuner
range under this rule, so stations and vehicles share one model; left to that record's owner session.

### New antennas [O]

| Antenna | Bands | Gain | Polarisation | Footprint | Notes |
| --- | --- | --- | --- | --- | --- |
| **Trap vertical with radials** | 80, 40, 20, 15, 10 m | 0 dBi, −3 dBi on 80 m (authored) | Upright: a real ground wave | 1 cell, the radials buried | Noisier on receive than a dipole: hears the colony's noise **3 dB** louder (authored). About 8 m tall |
| **Long wire with automatic tuner** | Every band | −3 dBi (authored) | Flat enough to count as horizontal | A pole and a wire to another pole, 15 cells | Cheap; its own tuner box at the feed |
| **Yagi beam on a rotator** | 20, 15, 10 m (a tribander) | **7 dBi forward**, −3 dB at ±33°, about 20 dB less behind (authored, approximate for a three-element tribander) | Horizontal | The lattice tower, 18 m | The beam turns; see below |

**The Yagi, as built (Radio 0.109.0)** [A]: `BeamRule` (game-free, tested) gives the pattern, 12·(θ/θ3dB)² dB off the axis floored at the
front-to-back ratio (the shape ITU-R F.1336's reference patterns use, named, not read), and the rotator's turn the short way round.
`CompYagi` keeps the bearing, the mode (the gizmo, with the three night-20 icons) and the last eight far contacts, which
`RadioBeams.Heard` passes it from `RadioQsl.Worked` (every settlement call) and the roll call's answers; it turns once a rare tick and
is drawn each frame, eased between. `RadioEndpoint.GainToward` and `LinkBudgetService.EvaluateWorld` apply it only between two tiles of
one layer. **Bands**: 20, 17, 15, 12 and 10 m, a five-band beam, once the WARC bands landed (Radio 0.108.0). **Art**: the head, the
owner's pick (try 1; [record](../../assets/phobos-radio/requests/hf-yagi-paid-record.md), US$0.134), on the picked lattice tower drawn 6
cells tall for 18 m. **Cost**: a turn step per beam each rare tick, a few sums per link between tiles, one mesh drawn per beam a frame.

**Per-band gain** [A]: an antenna's gain becomes a list by band where it needs one (the vertical on 80 m), falling back to its one figure.

**As built (Radio 0.97.0)** [A]: the vertical, 1 by 1, its picture the owner's pick (`hf-vertical-1`), SWR 2.4 on 80 m down to 1.3 on
20 m, matched by the HF station's tuner, its colony noise 3 dB louder (`noiseExtraDb`). The long wire, 15 by 1, drawn from the owner's
picked tuner (`hf-autotuner-2`) and the dipoles' pole by a new `DipoleLayout` shape, `LongWire`, the same in the game and in its
placement picture; SWR 4 to 12, matched at the antenna. Art: [the batch record](../../assets/phobos-radio/requests/hf-antennas-paid-record.md),
US$0.256 for four pictures.

**The fan dipole** [O]: an upgrade on each dipole hanging extra wires from the same feed, for every higher band whose half wave fits in
the dipole's span (an 80 m dipole gains 40, 20, 15 and 10 m; a 40 m gains 20, 15 and 10; a 20 m gains 15 and 10), each **0.5 dB** below
a dipole of its own (authored, for the wires' interaction). Drawn as extra wires.

**The rotator** [O, cards 11 and the owner's note]:

- The beam swings to the bearing of the far end of the station's **latest call or contact** (the world's own heading between the tiles),
  at a real rotator's pace: **a full turn in about 3,600 ticks** (about a minute at normal speed; authored on common rotators). With
  nothing on, it stays where it is.
- **A gizmo on the Yagi** chooses: **latest call** (the default), **strongest need** (the call with least to spare), or **sweep** (as the
  latest call, then a slow turn while idle, listening: cosmetic, no gain to anything).
- **In the link budget:** the Yagi's gain toward a far end is its pattern at the angle between the beam and that end's bearing, so calls in
  other directions get its side or back. **Only a link between tiles** reads direction; on one map the Yagi counts as its forward gain.
- **Drawn:** the head is drawn turning, apart from the tower; only Yagis are drawn each frame.
- **Four questions.** Lets: the strongest signal anywhere, one direction at a time. Stops: a beam serving two directions at once.
  Changes: the player sees the beam swing to the call; contention between far calls is real. Outside notices: the far parties reached.
- **Risk: none. Cost:** one turn step per Yagi each rare tick while turning; the net is told when the beam arrives, not each step.

### Channels on HF [O]

- **What changes:** a band may name its own channel width; **the HF bands take 3 kHz** (authored on HF's channelised services, which space
  their SSB channels 3 kHz apart: ITU Radio Regulations Appendix 17, named, not read). VHF and UHF keep the rules' 25 kHz.
- **What it touches:** capacity only, as the radio's rule says: how many channels one use takes (SSB and CW one each on HF) and what the
  link sheet and the waterfall say. No contact is decided by it.
- **The radio's written rule** (`src/PhobosRadio/AGENTS.md`, "Channels are capacity") is amended on the owner's word of 30 Nov 2026 to
  say "25 kHz each on VHF and UHF, 3 kHz on HF".
- **Risk: none. Cost:** none; the width is read where it is read today.

### Three more bands: 80 m, 15 m and 10 m [O]

- **Bands** (Australian amateur allocations, **sourced** in `radio-reference-checks.md` for the class licence; edges as commonly
  allocated): 80 m 3.5 to 3.8 MHz at 3.60, 15 m 21.0 to 21.45 at 21.20, 10 m 28.0 to 29.7 at 28.50: the frequencies VOACAP was run at
  (`scripts/radio/hf_tables.py`).
- **What VOACAP already has**: every one of eight bands, from the full run of 28 Nov 2026; only 40 m and 20 m are packed. Packing five
  bands takes `hf-propagation.bin` from 3.3 MB to about **8 MB** (estimated from its layout); the ground-wave table is rerun by LFMF for
  the three bands (a few kilobytes).
- **Who has them** [A]: the HF station, the manpack and settlements' HF radios (real HF sets cover 1.8 to 30 MHz).
- **Dipoles** [A]: half waves of about 41 m (80 m), 7 m (15 m) and 5 m (10 m) at 1 m a cell. **80 m gets all three kinds** (flat 41 cells,
  inverted V 29, shortened 14). **15 m and 10 m get the flat and the V only**: a dipole of five to seven metres is already short, and
  nobody shortens one with coils, so physics leaves out the third kind (the agent's reading of card 4; the owner may ask for it).
  Composed from the existing parts, as the 40 m and 20 m dipoles are.
- **In play:** 80 m is the night band and NVIS round the colony; 15 m and 10 m open by day when the sun's cycle is high and are closed
  most of a quiet sun's years, as VOACAP's tables say.
- **Four questions.** Lets: the right band for every hour and every year of the sun's cycle. Stops: nothing. Changes: the timetable has
  more lines; an 80 m dipole takes a field. Outside notices: factions reached at hours they were not.
- **Risk: none. Cost:** an HF link weighs five bands instead of two, about **2.5 times** the HF part of each link; links are worked out
  when asked, as today. **To be measured** before and after (`perf.py`, asking the owner first).
- **As built (Radio 0.88.0)**: `hf-tables.py pack` and `ground` with `--bands 80m,40m,20m,15m,10m`: VOACAP's table 7,564,407 bytes (the
  estimate was about 8 MB), LFMF's 13,824 runs with no failures, 34,666 bytes. The fan dipole's added bands come through the bands'
  `upgradeFigure` (`hf40Band` to `hf10Band`), so they reach the link as any upgrade-given band does; their gain is the dipole's less the
  fan's 0.5 dB (`fanBandLossDb`), through the antenna's new per-band gain (`gainByBand`, read by `RadioEndpoint.GainOn`), which the
  vertical will use too. The fan wires are drawn from the feed, each a little lower than the last (`DipoleLayout`, tested).

### Beacons round the world (Radio 0.112.0, 30 Nov 2026) [O]

The owner asked what next, other than testing, and picked by card "Beacons round the world"; the agent had not first checked that the
beacon monitor (slice D) already listed the towns each band was open to, said so, and asked again. **The owner's cards of 30 Nov 2026:
all four additions (power steps, a chain round the world, marks on the world map, the logbook), heard through the beacon monitor only.**

**Real basis**, read 30 Nov 2026 at [ncdxf.org/beacon](https://www.ncdxf.org/beacon/) and its
[schedule](https://www.ncdxf.org/beacon/beaconschedule.html): each beacon sends its callsign at 22 words a minute, "followed by four
one-second dashes", the callsign and first dash "at 100 watts", the rest "at 10 watts, 1 watt and 100 milliwatts"; on 14.100, 18.110,
21.150, 24.930 and 28.200 MHz; "once on each band once every three minutes". The schedule lists 18 beacons (the agent's count; the
page states no number). Neither page gives the beacons' antennas.

| Question | Answer [A] |
| --- | --- |
| What it lets the player do | See how good each path is now, not only whether it is open: the weakest dash heard, beacon by beacon, in every direction |
| What it stops them doing | Nothing |
| How it changes play | A far call is tried when the beacons say the band is good that way; an antenna or mast is judged by the dashes it brings in |
| What outside notices | The logbook (each beacon heard the first time) and the world map (rings, a setting); the chain's towns are other factions' |

**Risk**: none to the player's things or people. The world-map rings are a picture, so off by default (the radio's performance rule).

| Piece | As built | Label |
| --- | --- | --- |
| The chain | 18 towns of factions that keep a radio, spread round the surface (farthest-point sampling from a town the world's seed picks), kept in the save; a town gone is replaced the next hour | [A]; 18 from the real schedule |
| A beacon | `PhobosRadio_Beacon`: 20, 17, 15, 12 and 10 m, 100 W, Morse, an upright antenna at 0 dBi on 10 m | Bands and power real; antenna [A]; the HF bands' own frequencies, not the beacons', a simplification |
| Hearing it | The link budget every call uses, the beacon-to-us direction only, through each of the station's antennas, best kept; the weakest step whose margin is at least the rules' marginal figure (0 dB) | `BeaconRule`, tested |
| The tab | The chain's count; each band 20 to 10 m with every beacon heard, nearest first, its distance and weakest step; the lower bands, which have no beacons, keep the towns-heard list | |
| The world map | A ring round each beacon heard, in the colour of its best band, 150 km wide at 100 W to 600 km at 0.1 W | Setting **Show the beacons heard on the world map**, off |
| The logbook | Radio watch: each beacon the first time it is heard, with band and weakest step | |

**Cost** [A]: once a game hour for each station with a monitor (and when its tab asks for an hour not yet worked): 18 beacons × 5 bands ×
the station's antennas, each a link over the HF tables with no walk over the ground between (a new `LinkBudgetService.EvaluateHfWorld`,
as HF reads no hills). The world map's rings, while shown, 12 short arcs a beacon a frame. Nothing per tick. **Not yet tested in game;
not yet measured** (the radio's rule asks for a `perf.py` recording, on the owner's go).

## Moving antennas (Radio 0.154.0)

The owner, 3 Dec 2026: "can you make it so that the antennae and all of its possible upgrades can be packed up and reinstalled somewhere else?", for a quieter spot, camping and
gravship travel. Built, not yet tested in game.

- **Every antenna on the two base Defs is minifiable** (the game's Uninstall, Reinstall and Install). Fitted upgrades are saved on the building's own comp, so they go with it;
  nothing new is saved. Antennas added later inherit it and need only a `Mass` and, when drawn taller than a cell, a `minifiedDrawScale`.
- **The weight** is the materials' own: 0.5 kg a steel, 0.6 kg a component. Fitted upgrades add theirs through Framework 0.410.0.
- **Agent defaults, for the owner to revise**: nothing is lost in a move; taking one down is 300 to 500 work, the mast 600 and the beam 2,000; putting it up is the game's
  own 150 for anything packed, however tall; a packed wire antenna is drawn as its mast in a crate (`PackedWireAntenna`).
- **Stations and amplifiers too, from Radio 0.156.0** (the owner's yes the same day): the same few lines. A station's battery, charge, standing orders and tune-up are saved on its own
  comps, so they go with it. Uninstalling is 600 work for a station and 300 for an amplifier [A]. **Radar still does not pack up.**

## Build order [A]

Each slice its own commit and version, untested until the owner says so.

| Slice | What | Needs |
| --- | --- | --- |
| A | The HF station's upgrade comp; the quick four; the manpack's key; the noise blanker; 3 kHz channels on HF | Defs, a little code |
| B | The shared battery rule out of the vehicles; the station battery, both chemistries, its two settings; off-grid solar | Framework and radio code |
| C | 80, 15 and 10 m: tables, bands, nine dipoles composed from parts; per-band gain; the fan dipole | The packer, Defs, composed art |
| D | Digital modes, the all-mode desk, the beacon monitor and time sync, RF in the shack and chokes, the operator's ear | Radio code |
| E | The vertical, the long wire, the tuner and the SWR meter | Paid art, code |
| F | The Yagi, its rotator and gizmo | Paid art, code |
| G | TVI and its setting | Radio code, a thought |

## Sources

- Franke, Somerville and Taylor, "The FT4 and FT8 Communication Protocols", QEX July/August 2020: FT8's threshold and periods,
  **checked** (`radio-reference-checks.md`).
- The Radiocommunications (Amateur Stations) Class Licence 2023 (Australia): bands, **checked** (`radio-reference-checks.md`).
- VOACAP and LFMF: as [HF, the radio's Phase 2](radio-hf.md#sources).
- [The house battery, made honest](house-battery.md): the battery's chemistry, cut-offs, wear and freezing, with its own sources.
- The NCDXF/IARU International Beacon Project, [ncdxf.org/beacon](https://www.ncdxf.org/beacon/): the dashes' powers, bands and cycle,
  **read** 30 Nov 2026.
- Named, not read: MIL-STD-188-141 (ALE); the ARRL Antenna Book's mismatched-line loss.
