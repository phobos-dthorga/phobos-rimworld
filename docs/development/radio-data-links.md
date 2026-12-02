# Data over the radio: bit rate, downloads and uploads (3 Dec 2026)

**Status (3 Dec 2026):** slice 1 built in Radio Framework 0.142.0 ([as built](#slice-1-as-built-radio-framework-01420-3-dec-2026)): the speed
rule, its setting and the first modems, shown on the link sheets; **slice 2 built in 0.144.0**
([as built](#slice-2-as-built-radio-framework-01440-3-dec-2026)): satellites carry mail, and the sky arc; **slice 3 built in 0.150.0**
([as built](#slice-3-as-built-radio-framework-01500-3-dec-2026)): data takes the channels its width needs; **slice 4 built in 0.151.0, its dishes in
the game from 0.152.0** ([as built](#slice-4-as-built-radio-framework-01510-3-dec-2026)): microwave links; **slice 5 built in 0.153.0**
([as built](#slice-5-as-built-radio-framework-01530-3-dec-2026)): what the player's own homes send each other. Not yet tested in game. The rest is research. A working mock-up page runs the
idea on the mod's own link figures ([the mock-up page](#the-mock-up-page)). The owner has answered its six questions
([the answers](#questions-for-the-owner)), and said "Go ^ ^" to slices 1 and 2 the same day. **What comes next was chosen by card the same
day** ([the second and third rounds](#the-cards-of-the-second-and-third-rounds)): the backbone, with data taking channels first (both built), then the
owner's hard-core mode. Slices 6 and 7 are not built.

The owner, 3 December 2026: "I want to explore the idea of adding bitrate, downloads, uploads, etc. to our radio mod for Rimworld but
I'm not sure how to go about it. What can you suggest along these lines to help me explore how this could possibly work? This is
strictly a research and record purview." Then, while it was being written: **"I think satellites in particular will be key here"**,
**"Not to mention microwave relay outposts"**, and: "This is the kind of thing too, that if done right, and made strikingly visual,
would look VERY NICE as a set of features and most players would simply desire despite the drawbacks inherent with such gameplay from
having everything essentially being slowed down and the extra tactics required." [O]

So this record has two centres, **the sky** (satellites, group B) and **the backbone** (microwave relay outposts, group C), and a group
of its own for **how it looks** (group H).

**The owner's answers by card, the same day** ([the cards as put](#the-cards-as-put)): a record **and** a working mock-up page; and
all four kinds of traffic explored in depth (built things given a size, new downloads, new uploads, networks).

How to read it:

- **[C]** read from our code, **[D]** read from a Def, **[S]** a real-world figure with a source read for this record
  ([sources](#sources)), **[unverified]** a real-world claim with no source read, **[authored]** a figure we would make up and label,
  **[inferred]** the agent's reading, **[not read]** a claim about code nobody has read for this record. **[O]** the owner's choice,
  **[A]** the agent's, for the owner to revise.
- Every row answers what it **lets** the player do, what it **stops**, how it **changes** play, and **who else notices**
  (`external/phobos-modkit/rules/designs.md`).
- **Cost** is stated for every row, as the radio's rules require (`src/PhobosRadio/AGENTS.md`, "Performance first"). Every cost here
  is a reading of the code, not a measurement.
- **Lean**: **Take** (worth building first), **Later**, **Ask** (needs the owner's answer); the rest are kept for the record.

## Read this first

- **A row not named as built is a proposal.** Each slice waits for the owner's word; the owner gave it for slices 1 and 2.
- **Start from what is worth moving, not from the bit rate** [A]. A bit rate by itself is a bar that fills. It earns its place when
  payloads differ in size a thousand-fold, so that band, modem, antenna and relay change what the colony can do
  ([sizes](#sizes-and-the-clock)).
- **What the radio already does follows its link fully** [O]: slower than today on a poor link, quicker on a good one. The agent had
  advised never slower than today; the owner chose otherwise ([the answers](#questions-for-the-owner)).
- **The player chooses how a speed is worked out** [O]: all three rules are offered, with Shannon's limit the default for now
  ([the speed rule](#the-speed-rule)).
- **Today's relays carry voice only.** "Digital, like Morse, is not carried by relays: they are voice repeaters"
  ([relays](radio-advice-and-relays.md#relays)). Data through a relay, a satellite or an outpost needs kit that carries it (rows
  DL18, DL24, DL27).
- **The microwave bands are authored** (0.151.0): their widths, speeds, power and receivers. The design's roadmap has "dishes, microwave, relay outposts" in Phase 3, which is
  open (`src/PhobosRadio/AGENTS.md`).
- **"Bandwidth" is Biotech's word** for what a mechanitor can control. Player text says **speed** for a data rate and **width** for a
  channel, and never joins the two capacities ([radio ties](radio-ties-with-other-mods.md) already set that aside).
- **The game's clock is squeezed.** A game hour is 2,500 ticks [C], so one in-world second is 0.69 of a tick. The lean is **real
  rates, authored sizes**: a modem's speed is a real figure a radio amateur recognises, and a payload's size is ours to tune until the
  time feels right ([sizes](#sizes-and-the-clock)).
- **On the ground the link is rarely what limits the speed** ([finding F1](#what-it-found)). The mod's ground links have tens of
  decibels to spare right up to the horizon. Speed on the ground would be decided by the modem and the number of channels. **The link
  itself decides in orbit, in rain, and under noise or jamming.**
- **Real radio practice is written with no names of people from the owner's own radio life** (the owner's card of 28 Nov 2026, [life on
  the air](radio-life-on-the-air.md)). Published protocols and their authors are named, as the attribution rule asks.

## What exists today

Read from the code and Defs on 3 Dec 2026. **No bit rate, throughput, download, upload or file transfer exists anywhere in the radio's
code or records**: a search of both returned nothing. What does exist is most of what a data link needs.

| Exists | Where | What it gives a data link |
| --- | --- | --- |
| A margin in dB, with each direction kept apart, and the signal-to-noise ratio of each [C] | `src/PhobosRadio/Physics/LinkSheet.cs` (`LinkDirection.SnrDb`, `LinkBudget.Forward`, `Reverse`) | The figure a speed is worked from, each way |
| Each mode's width, the signal it needs, and the share of time it is keyed [D] | `ModeDef` (`src/PhobosRadio/Defs/RadioDefs.cs`); `mods/PhobosRadioFramework/Common/Defs/Radio/Modes.xml` | The other half of the sum. The file opens: "Modes trade speed for sensitivity", with no speed anywhere |
| A second mode on a path already walked, with no second walk [C] | `src/PhobosRadio/Physics/OtherMode.cs` | A data modem on a link costs no new path work |
| The channel ledger: kinds, turns, pre-emption [C] | `Physics/Channels.cs`, `ChannelKinds.xml`, `Physics/RelayLedger.cs` | "A new use of the radio (a caravan call, a data link) is a kind in the ledger with its own mode" (the radio's rule) |
| A saved call that advances every 250 ticks and ends when its route breaks [C] | `Services/RadioCallsOnTheGo.cs` | Where a transfer would live. **It has no pause or resume** |
| Two data-like modes: control data (12.5 kHz, 6 dB) and picture (50 kHz, 15 dB) [D] | `Modes.xml`; [autonomous vehicles](autonomous-vehicles.md) | Streams already work as "a signal held": the vehicle's picture link |
| A weak-signal digital mode, 2.5 kHz, decoded 21 dB under the noise [D, S] | `Modes.xml`; `Services/RadioDigital.cs` | It "carries no talk, only a few words at a time": a rule today, an outcome of its speed under this record (row DL47) |
| Picture swaps, spoiled by the link's margin, sent in a fixed 625 ticks [C] | `Services/RadioSstv.cs`, `Work/Sstv.cs` | A file transfer in all but name |
| The radar picture shared between colonies over a "data link" [C] | `Services/RadarPicture.cs` | A stream with no speed yet |
| Satellites: place from the clock, passes listed, kinds, Doppler, tracking, aging [C] | `Physics/OrbitRule.cs`, `SatelliteOrbitRule.cs`, `DopplerRule.cs`, `Services/Satellites.cs`, `SpacePath.cs` | A pass's take can be worked out once, from the clock |
| Relay chains: the worst hop decides, three hops at most [C, D] | `Physics/RelayRule.cs`, `Services/RelayNodes.cs`, `maxRelayHops` | A chain's speed is its slowest hop, with no new search |
| The design's own words | [radio framework design](radio-framework-design.md): "That turns Shannon's limit into the core gameplay choice"; a microwave "Data / video" mode for "Files, camera feeds" | The idea was the owner's from the first day |

**Missing, and what this record designs:** a speed; a size; pause and resume; a microwave band and its dishes; relays and satellites
that carry data.

## The speed rule

A link's signal-to-noise ratio is already known in each direction. Three ways to turn it into a speed were compared on the mock-up.
**All three are to be offered to the player as a setting, with the third the default** [O]: "Offer each as a choice to the player?
Shannon's Limit will the default for now, subject to change as I test out the new features".

| Rule | What it is | For | Against |
| --- | --- | --- | --- |
| One fixed speed | A modem runs at its one speed whenever the link closes | Simplest; matches old packet modems | Spare signal is wasted: over one satellite pass it carried 2.2 MB where the third rule carried 11.0 ([F5](#what-it-found)) |
| Steps by signal | A modem shifts up a step for every few decibels | Feels like real adaptive modems | Every step is an authored figure in a Def, and steps must be checked against the limit by hand |
| **Shannon's limit, less the modem's shortfall** [A, the lean] | speed = width × log₂(1 + signal ÷ noise), with the signal taken a fixed number of decibels lower (the modem's shortfall), and never above the modem's top speed | One formula and **two authored figures a modem** (shortfall, top speed). The first rule is the special case of a low top speed. Every 3 dB of spare signal is worth about one more bit a second for each hertz | Needs the idea of a limit explained once to the player |

- **The limit is real physics** [S]: Shannon's capacity of a channel of a given width in noise ([sources](#sources)).
- **A check on real modes** [inferred, the agent's arithmetic]: at 21 dB under the noise in 2.5 kHz the limit is 28.5 bit/s. The
  weak-signal mode moves 77 bits in 79 symbols of 0.160 seconds [S], 12.64 seconds, about 6.1 bit/s, so it sits 6.7 dB short of the limit. An old 1,200 bit/s
  packet modem in a 12.5 kHz channel at 6 dB sits 17.6 dB short, against a limit of 29 kbit/s. Real modems fall below the limit, as
  they must, and a modern one wastes far less than an old one.
- **A test the rule makes possible** [A]: no modem Def may claim a speed above the limit for its width at the signal it asks for. The
  mock-up's own figures pass it.
- **Where the signal is scarce, wider is not quicker** ([F6](#what-it-found)): to a geostationary satellite with a small antenna, a
  12.5 kHz modem gets 19 kbit/s through and a 100 kHz one hears nothing. This falls out of the rule with no extra code.
- **What offering all three asks for** [A]: every modem carries figures for each rule (its one speed; its steps; its shortfall and top
  speed), and the test above holds the first two to the limit as well. A change of the setting during a transfer settles what is
  already done at the old speed and goes on at the new one. Under the fixed rule a link that closes always gives the same time, so
  there the answer "follows the link fully" shows only as working or not working.
- **A link is two-way** (the radio's rule). For an acknowledged transfer the sending direction sets the speed and the other direction
  must only close, since its answers are tiny (row DL6).

## Sizes and the clock

**Every size is authored** [A], chosen so each step of kit opens a new class of thing to move. Times are in-world time: a game day
is 24 hours.

| Payload [authored] | Size | Weak-signal digital, 6.1 bit/s | Old modem, 1,200 bit/s | Data modem, 9,600 bit/s | Wide data, 128 kbit/s | Microwave, 40 Mbit/s |
| --- | --- | --- | --- | --- | --- | --- |
| Position report | 100 bytes | 2 min | 1 s | at once | at once | at once |
| Short message or request | 250 bytes | 5 min | 2 s | at once | at once | at once |
| Trade list or weather bulletin | 2 kB | 44 min | 13 s | 2 s | at once | at once |
| Still picture (a picture swap) | 30 kB | 10.9 h | 3 min | 25 s | 2 s | at once |
| Weather chart or satellite weather picture | 200 kB | 3 days | 22 min | 3 min | 13 s | at once |
| Survey map of one world tile | 5 MB | 76 days | 9.3 h | 69 min | 5 min | 1 s |
| Research notes, one project | 50 MB | too long | 3.9 days | 11.6 h | 52 min | 10 s |
| An archive (a derelict's library) | 5 GB | too long | 386 days | 48 days | 3.6 days | 17 min |

- **The clock.** A picture swap is built at 625 ticks [C], 15 in-world minutes, where the real thing takes a minute or two [S]. So
  built durations are already stretched about tenfold. The lean keeps speeds real and lets sizes carry the stretch: 30 kB for a
  picture is far more than a real slow-scan picture holds.
- **Streams** are the second kind of traffic: a speed that must be held, not a size to move. Authored: a radar picture kept fresh,
  2.4 kbit/s; digital voice, 4.8 kbit/s (a real narrow digital voice channel carries 4,800 bit/s in 6.25 kHz [S]); a moving camera
  picture, 250 kbit/s.

## What it found

The mock-up runs the mod's rules. Checked outside the browser on 3 Dec 2026 ([the page](#the-mock-up-page)).

| | Finding | What follows |
| --- | --- | --- |
| F1 | **On the ground a link runs flat out right up to the horizon, then is gone.** Mast to mast at 20 tiles has 41.8 dB of signal over the noise; the limit there is 173 kbit/s in one 12.5 kHz channel, and every modem tried sat at its top speed. The mod models no fading between tiles beyond plane earth, and no man-made noise unless a machine or a jammer is near | On the ground, speed is decided by the **modem and the channels**, and by noise and jamming. The antenna matters for reach, as today, far more than for speed |
| F2 | **Sending and receiving differ in signal, and it rarely shows on the ground.** A hand-held to a 100 W base at 15 tiles: 21.9 dB sending, 32.9 dB receiving, both at the modem's top speed. Noise at one end slows receiving there and leaves sending alone | The difference between upload and download is real but hides under the modem's top speed. It shows in orbit (F3) and under noise or jamming |
| F3 | **A satellite pass is where the rule bites.** An overhead pass of the low satellite [D: 5 W, 2 dBi] to a compact ground-plane carries 6.6 MB down; with the tracking upgrade, 10.5 MB; with a hand-pointed beam, 11.0 MB. A low pass (8° at its highest) carries 1.6 MB: a quarter. On the wide modem the spread is 9 MB to 91 MB | Antenna, tracking and the height of the pass all change the take. Sending up (25 W) beats receiving down (5 W): 11.0 MB against 6.6 MB |
| F4 | **The lap setting does not change what a day carries.** At 1½, 3, 6 or 12 hours a lap, a day carries the same 43.9 MB: shorter laps give shorter passes, more often | The setting [D: `satelliteLapMinutes`] stays a matter of rhythm. No rebalancing is needed for data |
| F5 | **The rule matters most in orbit.** One overhead pass: fixed speed 2.2 MB, steps 8.8 MB, the limit less the shortfall 11.0 MB | The fixed rule throws away most of a pass |
| F6 | **Geostationary is the trunk; low orbit is the cheap one.** The geostationary satellite [D: 50 W, 13 dBi, 35,786 km, 176.6 dB of path loss] gives a compact antenna 19 kbit/s on the narrow modem and **nothing on the wide one**. With a 12 dBi beam the wide modem holds 225 kbit/s, about 101 MB an hour and 2.4 GB a day, every day, with no waiting | Physics makes the far satellite out-carry the near one by about six times with the same wide modem and beam (365 MB a day in four passes). The near one's place is small antennas, high latitudes and cost. [A question](#questions-for-the-owner) |
| F7 | **Microwave bands trade speed for weather** [all authored kit: 0.25 W, 30-tile hops]. 6 GHz: 60 Mbit/s, and a downpour costs 3.5 dB, no speed. 10 GHz: 168 Mbit/s; a downpour halves a 0.3 m dish's speed. 24 GHz: 336 Mbit/s; heavy rain cuts a 0.3 m dish dead and a downpour cuts every dish | Three bands give a real choice: slow and sure, or fast and fair-weather. A bigger dish buys rain margin |
| F8 | **The horizon limits a hop, not the signal.** Two dishes on 20 m towers see 37 tiles over flat ground, 58 over small hills, 90 over large hills, 147 from mountains [D: site heights by hilliness]. 480 tiles of flat ground needs 12 outposts; from mountain to mountain, 3. Real routes agree: about 39 km between repeaters on Australia's East–West route and about 48 km on the first route across the United States ([real radio](#real-radio-for-scale)) | **Outposts belong on high ground.** And the mod's chains stop at 3 hops [D], too few for a backbone across flat country. [A question](#questions-for-the-owner) |
| F9 | **The sizes ladder works.** Each step of kit opens a class of payload (the table above) | "What does a better modem let me do?" has a plain answer at every step |
| F10 | **A carrier beats a slow link for big loads.** Over 100 tiles a truck [authored: 100 tiles a day] wins against the old modem above 13 MB, against the 9,600 bit/s modem above 104 MB, against wide data above 1.4 GB, and against microwave only above 432 GB | Carried storage has a real place: research notes over a slow link, and an archive over anything but microwave (group G) |
| F11 | **What the weak-signal mode can carry falls out of its speed.** A message in 5 minutes, a list in 44, a picture in 11 hours | Today's rule "digital carries short requests only" [C] could become an outcome instead of a rule (row DL47) |

## The rows

### Group A. The parts every row leans on

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL1 | **A speed for every data link, each way.** The link sheet gains two lines: speed sending, speed receiving, and in Engineer mode the limit beside each | `LinkDirection.SnrDb`, the modem's width → a figure shown, and read by every row below | **Lets** the player see what a link is worth. **Stops** nothing. **Changes** how an antenna or amplifier is judged: by speed, not only by reach. **Notices**: nothing yet, by choice; this row is the base | C#, a game-free rule with tests. One logarithm a direction, when a link's result is worked out anyway. Nothing a tick | None. **Take**, first |
| DL2 | **A file has a size; time is size over speed.** A transfer keeps its bits done, its speed, and the tick it was last settled | DL1 → a transfer that ends at a known tick | **Lets** large things move at all. **Stops** an instant download of anything large. **Changes** planning: start the big one before the evening. **Notices**: the station's pane, a letter on arrival | C#. Settled only when its link changes or it ends (the 250-tick look that exists). No per-tick work | None. **Take** |
| DL3 | **Pause and resume.** A transfer whose route breaks waits, keeps its bits, and goes on when the route returns | `RadioCallsOnTheGo` ends a call whose route breaks [C] → a kept state | **Lets** a transfer survive a power cut, a solar flare, a satellite setting. **Stops** nothing. **Changes**: a broken link costs time, not the whole job. **Notices**: the pane says what it waits for | C#, saved state (a few numbers a transfer) | None. **Take**; passes need it |
| DL4 | **Streams.** A use that needs a speed held: it runs while the link gives that speed and stops when it does not | The picture and control kinds work so today [C] → one rule for all of them | **Lets** a slow link carry a coarse form (row DL46). **Stops** a stream on a link too slow. **Notices**: whatever reads the stream | C#, no new cost | None. **Take** |
| DL5 | **Listening only.** A broadcast needs one direction: no transmitter, no channel taken at the sender, no licence to send. Errors show as a spoiled result, as pictures spoil today | One direction's signal → a download any receiver can take | **Lets** a colony with a receiver and an antenna download before it can send. **Stops** nothing. **Changes** the first radio a colony wants. **Notices: anyone in reach hears a broadcast**, raiders included (row DL38) | C#. One direction evaluated | Low. **Take** |
| DL6 | **Acknowledged transfers.** Both directions must close; the result arrives clean and can resume | `LinkBudget.Forward` and `Reverse` → speed from the sending side, the other must only close | **Lets** a clean copy over a poor link, slowly. **Stops** a transfer where the far end cannot answer. **Notices**: the far station | C#, none new | None. **Take** |
| DL7 | **Data is a kind in the ledger, served last.** Voice, urgent and guard calls take channels from it; it pauses (DL3) and returns. A wide modem takes several channels | `ChannelKindDef`, `Channels.Allocate` and its pre-emption [C] → a new kind | **Lets** bulk transfers run when the net is quiet, at night. **Stops** data crowding out speech. **Changes** when big transfers run. **Notices**: the waterfall (row DL56) | XML and a little C#. The ledger's own cost | None. **Take** |
| DL8 | **Modems are kit.** The digital interface a station already has [C: `digitalModes`] is the first; a data modem and a wide data modem are station upgrades; a hand-held carries only the slowest | Upgrade Defs → which modems a station has | **Lets** the player buy speed. **Stops** a hand-held sending a survey map. **Changes** the upgrade tree. **Notices**: research, the parts bill | XML | None. **Take**, with DL1 |
| DL9 | **A shared data channel loses speed to collisions unless someone runs it.** Many stations sending when they please carry about a third of the channel's speed [S: slotted ALOHA's 36.8%]; a net control operator [C: built, RE12] schedules them and gives it all back | The number of senders on a data use → a factor on its speed | **Lets** net control matter for data. **Stops** a crowd from all being fast. **Notices**: the operator's work | C#, one factor a use | Low. **Later** |

### Group B. Satellites (the first centre)

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL10 | **A pass has a take.** The speed climbs as the satellite rises and falls as it sets; the sum over the pass is what it carries. The passes window [C: built, 0.103.0] gains a column: "this pass carries 6.6 MB" | `SatelliteOrbitRule.NextPass`, `OrbitRule`, DL1 → a figure a pass | **Lets** the player plan around passes. **Stops** a large download in one low pass. **Changes** which passes are worth staying up for. **Notices**: the passes window | C#. A pass's take is worked out once when it is listed (a few hundred sums), kept until the pass ends | None. **Take**, the first satellite slice |
| DL11 | **High passes are worth more** ([F3](#what-it-found): four times a low one). Passes are ranked by take | DL10 → an order | **Changes** where a ground station is worth building: under the track. **Notices**: nothing more | None beyond DL10 | None. **Take** with DL10 |
| DL12 | **Tracking and a beam pay in megabytes.** The tracking upgrade [C: built] and a pointed antenna raise a pass's take ([F3](#what-it-found)) | The Doppler loss and antenna gain already in the link → the take | **Lets** an upgrade show its worth as a number. **Notices**: the upgrade's own text | None new | None. **Take** with DL10 |
| DL13 | **A mail satellite.** A payload kind [C: `PhobosSatellitePayload`] with a memory: it takes mail up over one station and hands it down over another, later in its lap. One cheap satellite carries mail round the world, slowly; real amateur satellites did exactly this [S] | A pass's take at each end, the satellite's place from the clock → mail that arrives after part of a lap | **Lets** two far colonies, or a colony and a far faction, exchange files with one satellite and no crosslink. **Stops** nothing. **Changes** what the first satellite is for. **Notices**: far factions, the logbook | C# and XML. Mail is a list of sizes aboard; delivery is settled when a pass opens | Low: mail aboard a satellite that dies is lost (a letter says so). **Take**, the owner's "key" |
| DL14 | **Crosslinks make it immediate.** Satellites in sight of each other [C: built] pass data on, so a constellation gives a link with no waiting | The relay search → a data path | **Lets** a constellation earn its cost twice. **Notices**: the same | The relay search's own cost | None. **Later**, after DL13 |
| DL15 | **A weather satellite.** A payload that broadcasts a picture of the weather beneath its track on every pass, to anyone listening (DL5). Real weather satellites broadcast such pictures to any receiver for decades, until 2025 [S] | A pass's take against the picture's size → how much of the picture arrives → hours of forecast | **Lets** a colony see weather coming, further ahead the more of the picture it catches. **Stops** nothing. **Changes** the value of a good receiving antenna. **Notices**: the weather net [C: built], caravans and flights planning a route | C#. Once a pass | None. **Take**: the first new download, and the best-looking (row DL53) |
| DL16 | **A survey satellite.** A payload that maps the tiles beneath its track into its memory; the ground station takes down what a pass allows; the memory holds only so much, and the oldest is written over | Memory against the take → tiles surveyed a day | **Lets** the world map gain detail (sites, ruins, roads, camps) along the satellite's track. **Stops** a survey faster than the downlink. **Changes**: the ground station becomes the bottleneck, as it is for real survey satellites [unverified]. **Notices**: the world map, quests | C# and a hook into what the world map reveals [not read]. Once a pass | Low. **Later**; what it reveals is a question |
| DL17 | **The geostationary trunk.** Always there, far away, a steady speed with a beam and nothing useful without one ([F6](#what-it-found)) | The built satellite [D] → a steady data link over a third of the world | **Lets** a colony hold a link all day. **Stops** small antennas using wide modems. **Notices**: far factions and aircraft, as for its calls today | None new | None. **Take** with DL10 |
| DL18 | **Satellites carry data only with a data payload.** Today's satellites repeat voice [C]. A data transponder is its own payload kind, or an upgrade to the linear one | The payload Def → whether data passes | **Stops** data through a voice satellite. **Changes** what is launched | XML | None. **Take** with DL13 |
| DL19 | **A worn satellite sends only in sunlight.** Aging is built [C: `satellitesAge`]; a worn battery means night passes carry nothing | The built aging state → a pass's take | **Changes** which passes count as a satellite grows old. **Notices**: the passes window | None new | As aging's own setting. **Take** with DL10 |
| DL20 | **A ground station is a place.** A dish that follows the satellite, its own building, beside a base station; the bigger the dish, the bigger the take, and it can stand far from home on a mountain and send its take home by the backbone (group C) | A new antenna Def with a high gain and tracking built in → the take | **Lets** the player build the striking thing: a dish that turns. **Changes** where a colony's best radio site is. **Notices**: the map, visitors | XML, art (in-world art is paid, the owner's rule), and row DL54 | None. **Later**, with art |
| DL21 | **A listening satellite** hears other factions' traffic along its track and brings it down: early word of raids being readied far away | The overheard-raiders rule [C: built] → the same, from orbit | **Lets** warning from further off. **Notices**: hostile factions, who may notice in turn (electronic warfare) | C# | Moderate. **Ask**; belongs with [electronic warfare](electronic-warfare.md) |

### Group C. Microwave relay outposts (the second centre)

**This group leans on relays** ([how relays work](radio-advice-and-relays.md#relays)). It needs two new things of them: a way for
a relay to say it carries data, and a hop limit of its own for a chain the player has built dish by dish. Group B's satellites lean
on the same search, and need the first of the two.

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL22 | **Microwave bands.** Three [authored]: 6 GHz with 10 MHz channels, 10 GHz with 28 MHz, 24 GHz with 56 MHz. Line of sight only; walls and rock stop them outright | `BandDef` [D] → new rows; a rain term in the path | **Lets** speeds a thousand times VHF's. **Stops** any use indoors or over a hill. **Changes**: siting is everything. **Notices**: the link sheet | XML and a rain term in C#. No cost until a link uses them | None. **Take**, the first backbone slice |
| DL23 | **Dishes.** Gain grows with size and with frequency (0.6 m: 29 dBi at 6 GHz, 41 dBi at 24 GHz [unverified: the usual aperture formula at 55% efficiency, no source read]); the beam narrows to a few degrees, so **a dish serves one direction**: a link is a pair of dishes that face each other | Antenna Defs → a link between two named ends | **Lets** very long, fast hops on little power. **Stops** a dish serving the neighbourhood. **Changes**: links are built, one by one. **Notices**: the map | XML and C# (a dish's aim is saved) | None. **Take** with DL22 |
| DL24 | **The microwave relay outpost.** A relay post [C: `RelayPostSource`, built] with dishes: a world object on a tile, best on high ground. It receives and sends on afresh, so **a chain runs at its slowest hop** | `RelayRule.Best`'s worst-hop result → a chain's speed | **Lets** two colonies, or a colony and its ground station, be joined by a fast link across the map. **Stops** nothing. **Changes** where outposts go: mountains ([F8](#what-it-found)). **Notices**: the world map (row DL55) | XML, C# and art. The relay search as built | Low: an outpost can be lost (DL28). **Take** |
| DL25 | **Its own hop limit.** Three hops [D] is too few for a backbone ([F8](#what-it-found)) | A separate limit for microwave chains, about 12 hops [authored]; voice relays keep their 3 [O] | **Lets** a backbone cross flat country. **Notices**: nothing | A longer search, only for chains the player has built (each hop is a pair of aimed dishes, so there is one path, not a search) | None. **Take** with DL24 [O] |
| DL26 | **The backbone carries speech too.** One 10 MHz link has room for hundreds of voice channels, so calls between two joined colonies stop taking repeater channels | The channel ledger at each end → calls routed over the backbone first | **Lets** busy colonies talk without "the net is busy". **Changes** what a backbone is worth to a player who never moves a file. **Notices**: every caller | C#, in the relay search | None. **Take** with DL24; the reason most players would build one |
| DL27 | **Relays carry data only with data kit.** A voice repeater [C] passes no data. A relay mast, post or station needs a data relay upgrade; a microwave outpost has it built in | Relay Defs → whether a chain carries data | **Stops** data through a plain repeater. **Changes** which relays are upgraded first | XML | None. **Take** with DL7 |
| DL28 | **Rain fades the high bands** ([F7](#what-it-found)). The form is ITU-R P.838's [S]; the stretch of a hop under heavy rain is authored | The weather at a hop's ends → dB on that hop | **Lets** a fair-weather link be fast and cheap. **Stops** 24 GHz in a storm. **Changes** band choice by climate. **Notices**: the world map dims the hop (row DL55) | C#. Weather is known only on maps the game has loaded [not read: whether a tile with no map has weather]; elsewhere a seeded chance from the tile's rainfall [authored]. Read when weather changes, never a tick | Low. **Take** with DL22; a harsh form is a setting |
| DL29 | **An outpost needs power and care.** Solar and a battery [designed: [HF station upgrades](radio-hf-upgrades.md), off-grid solar] or fuel brought by vehicle; a breakdown waits for a visit | An outpost's state → whether its hops are up | **Lets** supply runs and crewless trucks [C: built] have somewhere to go. **Changes**: a backbone is kept up, not only built. **Notices**: the fleet board, a letter when a hop drops | C#, checked rarely | Moderate if upkeep is harsh. **Ask**: off by default if it can strand a colony's links |
| DL30 | **Outposts can be raided.** A hostile faction takes or wrecks one; the chain breaks until it is retaken or rebuilt | The game's own site and raid systems [not read] → an outpost lost | **Lets** a backbone be something to defend. **Notices**: hostile factions, the colony's map of its own network | C# | **High** (a built thing lost at once): its own setting, **off** by default. **Ask** |
| DL31 | **A beam is hard to overhear and hard to jam.** A dish's beam is a few degrees wide: a listener or jammer must stand in it. VHF and HF are heard by all | Jamming's geometry [C: built for VHF] → almost no effect on a microwave hop | **Lets** private links: what goes by backbone is not overheard (rows DL5, DL38). **Changes** which link carries what | C#, in the jamming sum | None. **Later**, with electronic warfare |
| DL32 | **Vanilla Outposts Expanded** already hosts our relay outpost [C: built]. The microwave outpost is a kind of the same | The tie-in → a new kind | **Notices**: that mod's own outpost list | XML in its tie-in folder | None. **Later** |

### Group D. New downloads

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL33 | **A weather chart by HF broadcast.** A station far away sends charts on a schedule; any HF receiver takes one down (DL5) while the band is open [C: HF openings are built] | The HF path and its hours → a chart → hours of forecast | **Lets** a colony with no satellite see weather coming. **Changes**: an HF receiver is worth having before a transmitter. **Notices**: the weather net | C#, once a broadcast | None. **Take**, with DL15 |
| DL34 | **A market bulletin.** What towns in reach buy and sell, and their prices, as a list of a few kilobytes | The trade net [C: built] → fuller figures | **Lets** trade be planned before a caravan leaves. **Notices**: the trade window | C# | None. **Later** |
| DL35 | **Research notes from a friendly faction.** A share of one research project, for goodwill or silver; large (50 MB), so it wants a wide link, a satellite or a carrier ([F10](#what-it-found)) | The game's research system (vanilla precedence) → progress on a project the faction's tech level knows | **Lets** research be bought, at the cost of time on the air. **Stops** nothing. **Changes** what goodwill is worth. **Notices**: the faction, the research tab | C# | Low. **Ask**: how much, and whether it unbalances research mods on the owner's list |
| DL36 | **Maps and leads.** A faction sends the place of a ruin, a camp or a wreck: a site on the world map | The game's own site and quest systems [not read] → a site | **Lets** exploring start from the radio. **Notices**: the world map, quests | C# | None. **Later** |
| DL37 | **Listening to the sky.** A quiet dish gathers faint sky signals for research (RN41 of [life on the air](radio-life-on-the-air.md)): listening time is the download, and the faintest things need the longest listening [S: the radiometer equation] | Hours listened, local noise → research | **Lets** a dish do science. **Changes**: radio quiet (the machine-noise rules [C]) becomes worth keeping. **Notices**: research | C#, rarely | None. **Later**; the owner's own interest |
| DL38 | **What is broadcast can be heard.** A download taken by listening (DL5) is also there for anyone else in reach. Raiders who hear a colony's position beacons know where its caravans are | Who is in reach of a broadcast → what they may act on | **Lets** the player overhear others the same way. **Changes** what is sent in the clear. **Notices**: hostile factions | C# | **High** if raiders act on it: its own setting, **off**. **Ask**, with electronic warfare |

### Group E. New uploads

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL39 | **Position beacons.** The owner's pick of 26 Nov 2026 ([the fleet on the air](radio-fleet-ideas.md#1-position-beacons-as-aprs-does-o-picked-the-agents-first-recommendation)): a caravan, vehicle or aircraft sends a 100-byte report now and then. Small enough for the weak-signal mode and for any relay | A sender's link home → its place on the world map, as fresh as its last report | **Lets** the player see where their people are without asking. **Stops** nothing. **Notices**: the fleet board, the roll call [C: built] | C#. A report a sender each game hour, settled when sent | Low; see DL38. **Take** |
| DL40 | **Readings from far places.** A depot's fuel, an outpost's battery, a far weather station: a few bytes each, passed on by relays that carry data (DL27) | A place's state → shown at home, as old as its last report | **Lets** far things be watched. **Changes**: a link lost shows as stale figures, not as nothing | C# | None. **Later** |
| DL41 | **A patient's readings for a far doctor.** Advice by radio is built [C]: half the skill gap on a workable link. With readings sent as data, more of it | The advice rule → a larger share [authored] | **Lets** a monitor at the bedside matter across the map. **Notices**: the adviser, D'thorga Medical's equipment | C#, in the advice rule | None. **Later**, with Medical |
| DL42 | **Research sent out.** A finished project's notes sold to a faction for goodwill or silver | DL35 the other way | **Lets** a research-rich colony trade knowledge. **Notices**: the faction | C# | None. **Later**, with DL35 |
| DL43 | **Our radar picture for an ally.** The colony's radar picture uploaded to a friendly town: they are warned of raids, and goodwill rises | The radar data link [C: built] → an ally's warning | **Lets** radar earn goodwill. **Notices**: the ally | C# | None. **Later** |

### Group F. What the radio already does, given a size

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL44 | **Picture swaps take what the link gives.** 625 ticks today [C] becomes the time on a clean link [A]; a faster modem is quicker, and a poor link is slower than today [O] | The swap's link → its time | **Lets** a modem show in something already played. **Stops** a quick swap over a poor link. **Changes** little on the ground, where links are clean to the horizon ([F1](#what-it-found)); most on HF, through a satellite, and under noise or jamming | C#, one sum a swap | Low: time only. **Later**, and the changelog must say that swaps can now take longer |
| DL45 | **The radar picture is as fresh as its link.** The shared picture [C] updates at the link's speed: a slow link shows older tracks | The link's speed → the age of far tracks | **Changes**: a good link to the far radar gives earlier warning. **Notices**: raid warnings | C# | Low. **Later** |
| DL46 | **The camera picture steps down before it drops.** Today the picture link is there or not [C]. With a speed, a weak link gives a coarse picture: aiming by hand is worse, not gone | The picture kind's link → a factor on remote aiming | **Lets** a vehicle be worked at the edge of cover. **Notices**: remote guns | C#, in the remote-gun rule | None. **Later** |
| DL47 | **The weak-signal mode carries what its speed allows** ([F11](#what-it-found)). "Short requests only" [C] becomes sizes: a request in minutes, a list in most of an hour, nothing larger | The mode's speed → what a contact can ask | **Changes** nothing the player sees, if sizes are chosen to match today | C# | None. **Later**; tidy, not needed |

### Group G. Networks and carried storage

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL48 | **A mailbox station.** A station holds mail for another that is out of reach now and sends it when the path opens: an HF band's opening is a window, as a satellite's pass is | HF's open hours [C: built] → mail that goes at night | **Lets** HF move files across the planet with nobody at the desk. **Changes**: HF gains a use of its own beside calls. **Notices**: far factions | C#, settled when a band opens | None. **Take**, with DL13: one rule for windows of every kind |
| DL49 | **A link between the owner's colonies.** Joined by backbone or satellite, two colonies see each other's stock lists and radar | Each colony's state → shown at the other | **Lets** two bases be run as one. **Notices**: both colonies | C# | None. **Later** |
| DL50 | **A faction's net.** Spacer and Empire towns [C: `SettlementRadios` gives them kit] run a data net: joining it brings bulletins, and what is asked of a member | Faction kit and goodwill → a feed | **Lets** allies matter by data. **Notices**: the faction | C# | None. **Record only** for now |
| DL51 | **Data as a thing that can be carried.** A storage case written at a station, carried by caravan, vehicle, aircraft or drop pod, read at the other end ([F10](#what-it-found)) | A transfer's bits → an item | **Lets** the biggest loads move by road. **Stops** nothing. **Changes**: the transfer window says "by radio, 4 days; by truck, 1 day". **Notices**: whoever robs the caravan | XML and C# | Moderate: a case lost on the road is data lost [O], and the player sees the risk when choosing. **Later** |
| DL52 | **A derelict's archive** [a "what if"]. A wreck in orbit or a buried vault sends an archive, slowly, to whoever keeps listening: a season on a poor link, days on a good one, an hour by backbone from a ground station on a mountain | A long transfer (DL2, DL3) → a large reward | **Lets** a long project come from the radio. **Changes** what the whole network is for. **Notices**: other factions racing for it | C#, quests | Low. **Record only**; a goal to design towards |

### Group H. How it looks

The owner's third note: done right and made strikingly visual, players would want it despite the slowing. Every picture below keeps to
the radio's rule: **a picture that is off, or whose thing is not selected, costs nothing**, and a costly one is the player's choice.

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL53 | **The sky arc.** The passes window draws the pass as the mock-up does: the satellite crossing the sky, the speed curve under it, the take filling in | DL10's figures → a drawing | **Lets** the player read a pass at a glance. **Notices**: nothing | C#, drawn only while the window is open | None. **Take** with DL10 |
| DL54 | **The dish turns.** A tracking dish follows the satellite through a pass; a microwave dish stands aimed at its partner | A pass's clock → a rotation | **Lets** the station look alive. **Notices**: anyone looking at the map | C#, a rotated graphic, only on screen and only during a pass | None. **Take** with DL20 |
| DL55 | **The backbone on the world map.** Beams between outposts, bright by speed, with marks running along them while they carry; a hop in rain dims; a hop down shows broken (RV16 of [radio visuals](radio-visuals.md) asked for this) | Each hop's state → a line | **Lets** the network be seen whole. **Changes** how a fault is found. **Notices**: nothing | C#, drawn only on the world map, with its own switch, off at first if it measures costly | None. **Take** with DL24 |
| DL56 | **Data on the ray line and the waterfall.** The ray line [C: built, RV2] carries marks whose spacing shows speed; the waterfall [C: built, RV3] shows data as a solid block where speech is bursts | A transfer's speed → what is drawn | **Lets** the player see data against speech. **Notices**: nothing | C#, only while a station is selected | None. **Take** with DL7 |
| DL57 | **The transfer on the station's pane.** What is moving, how fast, by when, and the one thing it waits for | A transfer's state → inspect text | **Stops** a silent wait (the rule on every gizmo and pane) | C# | None. **Take** with DL2 |

## The mock-up page

- **Where:** <https://claude.ai/artifact/LZWVuo5Dp583fZNG1wNm3Q>, a private page only the owner can open. Its source is not in this
  repository; this record holds everything it showed.
- **What it runs:** a port to JavaScript of the mod's `LinkSheet` (received level, signal-to-noise), `NoiseFloor` (−174 dBm a hertz,
  bandwidth, noise figure, local noise scaled from 12.5 kHz), `Propagation` (free space, plane earth, the radio horizon, site height
  by hilliness), `OrbitRule` (slant, elevation), `DopplerRule` (shift and loss), with the Defs' own figures: the hand-held's 5 W and
  8 dB, the base station's 25 W and 6 dB, the compact ground-plane, the mast, the 100 W amplifier, the relay post's 50 W at 20 m, the
  low satellite's 5 W and 2 dBi, the geostationary one's 50 W and 13 dBi at 35,786 km, 400 km for low orbit, the 5° mask, 7.67 km/s,
  the 10 dB Doppler cap, the lap setting's four values, 1 km a tile, and 2,500 ticks an hour.
- **What it invents** (marked on the page): every payload size; every modem's shortfall, top speed and steps; a data payload aboard
  the satellites; all of the microwave kit (bands, widths, 0.25 W, a 4 dB receiver, 20 m towers, heavy rain over at most 10 tiles of
  a hop); the carriers' speeds.
- **Checked outside the browser** (3 Dec 2026), against the mod's own tests and records: 75.74 dB of free space at 1 km on 146 MHz
  and 6.02 dB for doubled distance (`PhysicsTests`); −140.0 and −130.0 dBm for 2.5 kHz at noise figures of 0 and 10 dB; −125.0 dBm
  for 12.5 kHz at 8 dB; the horizon at 400 km 19.8° of arc and 2,293 km of slant (`OrbitRuleTests`: 2,280 to 2,300); 127.8 dB
  overhead and 140.8 dB at the mask on 2 m ([orbit and satellites](radio-orbit-and-satellites.md): "about 128 → 141 dB"); radio
  horizons of 20.2 and 26.1 km ([relays](radio-advice-and-relays.md#relays)' record); 176.4 dB to the geostationary satellite on UHF
  (the Def's "some 177 dB"). All sixteen checks passed.
- **Its controls:** every choice is a row of buttons worked with the arrow keys; **P** pauses the pictures.
- **A known limit:** the mod's Doppler record quotes about ±3.4 kHz on 2 m and ±10 kHz on 70 cm; the rule's own formula at the horizon
  gives 3.7 and 11.1 kHz. The page uses the rule.

## Cost

Stated before anything is built; **nothing is measured**. Each is measured with `python scripts/perf.py` before and after, on the
owner's colony, asking first.

| Work | How often | Cost |
| --- | --- | --- |
| A link's speed (DL1) | When that link's result is worked out anyway | One logarithm a direction |
| A transfer (DL2, DL3) | When its link changes or it ends; looked at with the calls on the go, once in 250 ticks | A handful of numbers a transfer. **Nothing a tick**: progress is worked out from the speed and the ticks gone by |
| A pass's take (DL10) | Once, when the pass is listed or opens | A few hundred sums, kept until the pass ends |
| Mail aboard a satellite (DL13) | When a pass opens over an end | A list of sizes |
| A microwave chain (DL24, DL25) | When a dish is built, aimed or lost, or the weather at a hop changes | One link budget a hop. No search: the player built the path |
| Rain on a hop (DL28) | When weather changes on a loaded map | One power and one product a hop |
| The pictures (group H) | Only while their window, map or station is on screen | Each stated in its row; each measured before it ships |

**Saved:** transfers, mail aboard satellites, and each dish's aim. Speeds, takes and chains are worked out again when asked, as every
link is today.

## Risks and their settings

Graded as `external/phobos-modkit/rules/designs.md` asks; each grade is the agent's proposal until the owner confirms it.

| Behaviour | What can be lost | Grade | Setting |
| --- | --- | --- | --- |
| Speeds, transfers, passes, the backbone as such | Nothing: time only | None | Which of the three speed rules, for the player to choose; Shannon's limit by default [O] |
| Mail aboard a satellite that dies (DL13) | The mail, told by letter | Low | Under the built "Satellites age" |
| Rain fade (DL28) | Time; a link down for a storm | Low | On. A harsh form (longer fades) is a setting, off |
| Outpost upkeep (DL29) | A link down until a visit | Moderate | On, unless it can strand a colony: then the owner's call |
| A carried case lost on the road (DL51) | That data, seen coming | Moderate | On [O: it can be lost] |
| Raiders act on what they overhear (DL38) | A caravan ambushed | **High** | **Off** by default |
| An outpost raided (DL30) | A built outpost, at once | **High** | **Off** by default |

## Where the code would go (agent's default)

- **The speed rule** is game-free: Shannon's limit, the shortfall, the top speed, and progress worked out from a speed and ticks gone
  by. By the Framework rule ("generic functions go to the Framework core") the progress part belongs in D'thorga Framework's `Rules/`
  with tests; the radio part in `src/PhobosRadio/Physics/` beside `OtherMode`.
- **Modems** as fields on `ModeDef` or a small `ModemDef`; **the data kind** as a `ChannelKindDef`; **transfers** beside
  `RadioCallsOnTheGo` in the same game component; **satellite payloads** through `PhobosSatellitePayload`; **microwave** as `BandDef`
  rows, antenna Defs and a relay source beside `RelayPostSource`.
- **For another game** (the shared rule, "every game from the start"): the speed rule and the lazily settled transfer name no game.
  A next game would need only its own link figures and its own clock.

## An order of slices (agent's lean)

Each waits for the owner's word, and each is measured. **The owner chose where it starts**: the speed rule, then satellites (slices 1
and 2). The order after that is the agent's.

1. **The rule, shown and not yet used**: DL1 with its setting, DL8, the test. The link sheet shows speeds; nothing in play changes.
2. **Satellites carry data**: DL2, DL3, DL10 to DL13, DL18, with the sky arc (DL53). The owner's first centre.
3. **The first new download**: the weather satellite and the HF weather chart (DL15, DL33, DL5).
4. **The backbone**: DL22 to DL28 with the world-map beams (DL55). The owner's second centre.
5. **Data on the ground and uploads**: DL7, DL39, DL48, then the rest as the owner picks.

**The order from here, after the owner's cards of 3 Dec 2026** (the backbone is the owner's choice; the cutting into slices is the agent's):

| Slice | What | Rows | State |
| --- | --- | --- | --- |
| 3 | **Data takes the channels its width needs.** A data kind in the ledger, served last; satellite mail is its first user. One setting drives both speed and channels | DL7 | **Built**, 0.150.0 |
| 4 | **The microwave backbone**: three bands, rain, dish kits for masts, posts and a dish at home, calls carried first, the beams on the world map | DL22 to DL28, DL55 | **Built**, 0.151.0; its dishes from 0.152.0 |
| 5 | **Data between the player's own colonies**: copies of books, recorded lessons, worked drawings, letters and pictures; by satellite or by backbone | [below](#what-your-own-colonies-send-each-other) | **Built**, 0.153.0 |
| 6 | **The backbone's other loads**: satellite mail taken down at a far ground station, and far vehicles' pictures | DL24, DL26 | Next |
| 7 | **The hard-core mode for what the radio already does** | [below](#the-hard-core-mode) | The rule is reworded (3 Dec 2026); not built |

## The hard-core mode

**The owner, 3 Dec 2026, by card** [O]: "Do you think that for the more realistic settings a player can choose, we use a bandwidth (and signal
quality) equals appropriate bitrate? [...] Lower settings will 'game'ify' it more but for those wanting it hard-core like me, it will be as
realistic as the real-world." **And to another session the same day, as that session passed it on:** "Regarding where we have simplifications in
our code like, "the signal must be at least marginal/clean", we are moving towards replacing those with Shannon's Limit instead for the players
wanting a hard-core mode like me while those wanting a more simplified experience, get a more 'game'ified' one instead, more like the one
in-place currently. I wish to implement actual downloading, uploading, bitrate, etc."

**One setting, three depths** (the owner's card, "Yes, one setting for both"):

| The setting "How fast a data link runs" | Speed | Channels data takes | What the radio already does (slice 7) |
| --- | --- | --- | --- |
| **As clear as the signal is** (the default) | Shannon's limit for the channel's width and the signal over the noise, less the modem's shortfall, up to its top speed | What its width needs: one 25 kHz channel for the data modem, four for the wide one, which narrows itself to those that are free. With none free it runs in the pauses between calls | By how much has to cross and how fast it goes |
| **In steps** | The modem's steps | One, whatever the modem | As today: marginal, workable, clean |
| **One speed** | The modem's one speed | None | As today |

- **What Shannon's limit is and is not.** It is the most that can cross a channel of a width with a signal over noise, and it is exact. How far a
  modem falls short of it, and a modem's top speed, are authored figures. So the rule is the real world's; the kit is ours.
- **Speech is not data.** FM voice and Morse are not sent as bits, so no bit rate describes them directly. The proposal [A]: everything said has a
  size in words, and a line passes words at a pace that falls as the signal does, because more is said again. A request of some length takes longer on a
  weak line, and only gets through where enough words do. The words, the pace and how it falls need a source or an "authored" label before
  anything is built: [unverified].
- **The radio's rule allows it** [O: by card, 3 Dec 2026]. The question: may the rule that player preferences are never physics be reworded, so that **How fast a data
  link runs** may decide how deeply a link is worked out? Offered: **yes, that one setting (picked; the agent's lean)**; yes, any realism setting; no, keep the rule.
  `src/PhobosRadio/AGENTS.md` names the exception. The display modes stay as they are: they change only what is shown.

**Where a test of marginal, workable or clean still decides something** (a list drawn up by another session at Radio 0.149.0, f5a0cc321; not checked
again here, and each place is read afresh when its turn comes):

| Area | Places |
| --- | --- |
| The core | `Physics/LinkSheet.cs` (`MarginBands`); `Defs/RadioDefs.cs` (the three margins, `MarginBands`); `LinkBudgetService` (`InTouch`: workable or better, used very widely); `NetworkRule`; `AdviceRule` |
| Advice | `RadioAdvice`: the skill shared, and the picture aid that needs a clean line |
| Calls | `RadioDiplomacy`: cheaper on a clean line, misheard on a marginal one; `FactionDoctors`; `RadioNeighbours`; `RadioTalk`; `RadioUrgent` |
| HF and the log | `HfReach`; `HfForecast` with `HfCarryRule`; `RadioBeacons`; `RareStations`; `RadioLog` |
| The world map | `WorldCover`; `WorldLinkPath`; `MapRelays` |
| Vehicles | `OrderDuty` (slow-scan driving), `HomeReach`, `CaravanTouch`, `CrossBand`, `FlightRadio`, `VehicleRadios` |
| Mood | `ThoughtWorker_RadioInTouch` |
| Timed, not tested | A picture swap takes a fixed 625 ticks; `RadioSstv` spoils the picture by the margin |

**A gap to close first:** `RadioData.Of` gives a speed for one direct link. A chain through relays carries only its worst hop's margin, so nothing
that goes through a relay has a speed yet. Slice 4 needs each hop's speed for the backbone, and slice 7 uses the same.

## What your own colonies send each other

The owner's card of 3 Dec 2026 chose all four [O]. **Each limit is the agent's** [A], as the card put it, to be balanced in play. **All four are built**
([slice 5](#slice-5-as-built-radio-framework-01530-3-dec-2026)), which says where the build differs.

| What | What it does | What stops free goods |
| --- | --- | --- |
| **A copy of a book** | One home scans a book it owns; another prints it | Uses up paper or cloth where it is printed; one quality lower; a copy is never scanned again, and never sells for more than its materials |
| **A recorded lesson** | A skilled colonist spends hours recording; others elsewhere watch it and gain skill | Only up to a level below the teacher's; each person learns from a lesson once |
| **Worked drawings** | A crafter who made a masterwork sends the drawings; a crafter at the other home has a better chance of good quality on one such piece | Used up by that one piece |
| **Letters and pictures** | Colonists in two homes write and swap views, for mood and the album | No goods in it |

## Slice 1, as built (Radio Framework 0.142.0, 3 Dec 2026)

DL1 with its setting, DL8 and the test. **Shown, not yet used**: nothing in play takes longer or less time.

| Part | Where | As built |
| --- | --- | --- |
| The rule | `src/PhobosRadio/Physics/DataSpeed.cs` | Game-free: Shannon's limit, the three ways of working a speed out, the answer the other way needs, and the fault check. Tests in `tests/PhobosRadio.Physics.Tests/DataSpeedTests.cs`, one of which reads the shipped modems |
| Modems | `ModeDef.modem` and `basicModem`; `Defs/Radio/Modes.xml` | Four: weak-signal digital (6.1 bit/s), control data (1,200 bit/s, in every FM radio), the data modem and the wide data modem, with the mock-up's figures |
| Who has one | `RadioData.ModemsOf` | A radio's basic modem, its Def's `modems`, a station's upgrades (a figure each, as bands have), and weak-signal digital where `RadioDigital.Can` says so. On HF only what fits a 3 kHz channel. `relayOnly` radios have none |
| A link's speed | `RadioData.Of` | The link's own signal-to-noise each way, moved to the modem's width (`OtherMode.SnrDb`), less what that end needs more in the mode. The best modem the ends share is taken for each way by itself |
| Shown | `LinkSheetView.DataTiles` | Two tiles on both sheets, at every depth: a speed is no decibel, so Plain shows it too |

- **Cost, as built:** a few logarithms for each shared modem, once for each link a window shows, kept on the link until it is worked out
  again or the setting changes. Nothing otherwise.
- **The colony's own noise is taken to widen with the channel**, as `OtherMode` says: near a noisy machine the wide modem does a little better
  in life than shown.
- **Agent's choices, for the owner to revise:** both modem upgrades need only **local radio** researched; their costs; which towns have which; one
  figure for each modem rather than levels; data shown on a link voice cannot use (it needs less signal).

## Slice 2, as built (Radio Framework 0.144.0, 3 Dec 2026)

DL2 and DL3 (for satellite mail), DL6, DL10 to DL13, DL17 to DL19, DL53 and DL57.

| Part | Where | As built |
| --- | --- | --- |
| A satellite's way across a sky | `src/PhobosRadio/Physics/SkyPass.cs`, `SkyTrack` | Game-free and exact: the planet does not turn, so each pass is the last one a lap later. Where it rises, sets and stands highest come from the place's angle off the orbit's plane; no sampling |
| What a pass carries | `SkyLink` and `SkyFigures`, same file | The link worked out once as if overhead; each moment costs 20 log10 of how much farther it is, and the shift in its signal unless the station tracks it. Summed in steps of at most 10 ticks. Any stretch of time can be asked for, so a pass shorter than a look is never missed |
| Store and forward | `src/PhobosRadio/Physics/MailRule.cs` | Game-free: five stages there and back, whole pieces only, what is across stays across, one link a place and satellite used in turn, and the finish worked out ahead |
| Over a home or a town | `Services/SatelliteSky.cs` | The home's best powered antenna; a town's own set through the small beam it points at the sky. The mail, the passes window and the satellite's panel read the same figures |
| The mail | `Services/SatelliteMail.cs`, `SatelliteMailWorkers.cs`; `SatelliteMailDef`; `Defs/Radio/SatelliteMail.xml` | Letter, picture, scanned book. The satellite that would have the answer home first is chosen by the sum, again once a game hour while a piece waits on the ground |
| What carries it | `PhobosSatellitePayload`: `mailRadio`, `memoryMegabytes`, `relaysCalls` | A mail satellite (64 MB, low orbit, no calls); the geostationary satellite as well (256 MB). Voice satellites carry none (DL18) |
| How it looks | `UI/SkyArc.cs`, `Window_SatellitePasses`, `Window_SatelliteMail` | The sky over each home by its own daylight, the arc with the satellite moving by the clock, marks running down and up the beam by speed, the speeds beneath with what has gone by filled in |

**It agrees with the mock-up** ([what it found](#what-it-found)), held by tests (`SkyPassTests`, `MailRuleTests`): an overhead pass to a base station carries about 6.6 MB
down, 10.5 MB with tracking and 11 MB with a beam; 2.2 MB by the one-speed rule and 8.8 MB in steps. A test compares the exact passes with the sampled
orbit rule over two laps.

- **Cost, as built.** Nothing while no mail is under way and no window is open, save a modulo a tick. With mail, every 250 ticks and for each piece (at most
  eight a home): two lookups and, only while its satellite is up over the place in question, about 25 sums. One link budget for each antenna of a home, once
  in 250 ticks, while something asks. Choosing a satellite is a few hundred sums for each that serves both places, when a piece is sent and once a game hour
  while it waits. The passes window draws about two hundred small boxes and lines a card, only for cards on screen. **Not measured yet**: a recording before and after needs the owner's
  word.
- **Risk** (`designs.md`): low. Goodwill spent on a book, or a piece of mail, lost with a dead satellite. The satellites' aging setting already turns the cause
  off, so no setting of its own.
- **No value from nothing**: a book costs 12 goodwill and may be asked for once in 15 days; a letter earns 2 goodwill, once in four days a faction.
- **Simplifications, labelled:** the station's link with a satellite is the same for a whole look (its noise and power are read every 250 ticks); a satellite gives and takes one piece
  at a time at each place, whichever way; whether it is in shadow is read at the look, not at each moment; the signal's shift is taken as everywhere else in the mod.

**Agent's choices, for the owner to revise:** a station button and no pawn work; the three kinds, their sizes, times, goodwill and how often; eight pieces a home; 64 MB and 256 MB;
the mail satellite's cost and its sharing the first satellite's research; the picture we send being a view of our place, not of the screen (the window is over it); a piece
may be called back until it has all gone up; what is lost may be asked for again at once; the mail satellite's borrowed picture (its own since 0.152.0).

**Left for later:** a channel of the station's for data (DL7, since built as slice 3); crosslinks between mail satellites (DL14); mail between the player's own colonies; weather and survey
satellites (DL15, DL16); a dish that turns (DL20, DL54).

## Slice 3, as built (Radio Framework 0.150.0, 3 Dec 2026)

DL7, with satellite mail as its first user.

| Part | Where | As built |
| --- | --- | --- |
| The room data has | `src/PhobosRadio/Physics/DataRoom.cs` | Game-free: the channels calls leave, side by side; with none, the pauses of the quietest channel (two of five radios on it: three fifths of the time). A second transfer finds the pauses taken |
| A modem in less width | `ModemFigures.Within`, `SkyLink.Within` | Its top speed falls with the width, and the same power in less width lifts the signal over the noise by as many decibels as it was narrowed. Never above Shannon's limit in the new width: a test |
| Who holds what | `Services/DataChannels.cs` | Reads the net's own count of calls and notes what data used, until the mover's next look. **The ledger is untouched**, so calls are served exactly as if there were no data |
| Shown | Net tab, the station's channel counts, the mail's wait | A pale blue block with what crosses it; "waits for a free channel"; "in the pauses between them" |

- **Changed from the card, and why** [A]. The card said the wide modem "drops to the narrow modem when fewer are free". A desk has one channel and two at most, so a wide
  modem there could never have run. And colonists in touch hold a channel all day by taking turns, so on a desk mail would hardly ever have moved. Narrowing step
  by step, and using the pauses, is what real adaptive and packet radio do [unverified: no source read for this slice], and both keep the owner's rule: the
  width and the signal give the speed.
- **Cost, as built.** Nothing while no mail moves. While it does, every 250 ticks and for each satellite up over a home: the net's count, at most a second old,
  and a few sums; a pass is summed afresh once for each amount of room it meets. **Not measured yet.**
- **Simplifications, labelled:** the room is read every 250 ticks, so a call may share a channel with data for up to six game minutes on paper, though the call
  itself is never delayed; a home's data uses the one station whose link and channels together are fastest; a town's channels are not modelled.
- **Risk** (`designs.md`): low. Mail slows on a busy net. The setting's other two choices ease it.

## Slice 4, as built (Radio Framework 0.151.0, 3 Dec 2026)

DL22 to DL28 and DL55, calls first. It leans on the [relays](radio-advice-and-relays.md#relays): a relay mast, a relay post and a home's repeater are what a dish joins, and they
need nothing new for it.

| Part | Where | As built |
| --- | --- | --- |
| The sums | `src/PhobosRadio/Physics/BackboneRule.cs` | Game-free, tested: a dish's gain from its size and frequency (55% efficiency), what rain costs a hop, rain where no map is loaded, and the best way along built links (the widest weakest hop, then the fewest) |
| A link | `Services/Backbone.cs` | Two dishes aimed at each other on one band; saved as two ends, a band and when it is ready. The one link budget decides it, with the dishes' gain, the horizon, the ground and the rain. **Up while data crosses both ways** |
| Rain | `Services/BackboneWeather.cs` | A loaded map's own weather; elsewhere made up from the tile's yearly rainfall, the same for a quarter of a day over five degrees. The wetter end counts, over ten kilometres at most. Snow and frost are dry |
| Calls | `RelayNodes.HopMargin`, `Crossed`, `OnAir` | Two places joined by up to 12 links are one hop of a call's three. It is worth the clean line's margin and the weakest link's spare on top. The line home, its sheet and its picture show each link; a QSL card names the band the town heard |
| Dishes away | `IDishSite`: the mast, the post | A caravan fits and takes down packed dishes. A mast holds four, a post eight. A mast that holds any cannot be taken down; one knocked down by raiders loses them, and the letter says so |
| Dishes at home | `Comps/CompMicrowaveDish.cs` | Power and open sky. The head turns toward its partner |
| The window, the alert | `UI/Window_Backbone.cs`, `UI/BackboneView.cs` | A card a dish, with the link sheet's own side view; the places joined; what is wrong in one sentence |
| The beams | `WorldComponent_PhobosBackboneView` | Brighter and wider the faster, amber in rain, broken when down, lights while it carries |

**The figures, all authored** [A]:

| | 6 GHz | 10 GHz | 24 GHz |
| --- | --- | --- | --- |
| Width | 10 MHz | 28 MHz | 56 MHz |
| Fastest (six bits a second a hertz) | 60 Mbit/s | 168 Mbit/s | 336 Mbit/s |
| 30 km on 60 cm dishes, dry | Up | Up | Up |
| The same in 25 mm an hour | Up | Up | **Cut** (held by 1.2 m dishes) |
| The same in 50 mm an hour | Up | Up | **Cut**, on 1.2 m dishes too |

Both ends send 0.1 W and have a 6 dB receiver; 8 dB over the noise is needed, and the modems fall 6 dB short of Shannon's limit. Test: `BackboneRuleTests.RainDecidesByBandAndDish`.

- **Who chose what.** The owner by card: microwave next, every kind of site, all four loads in the end, three bands with real rain and a switch for it, a higher hop limit. The
  agent: **the packed dish is the kit** (no kit item, so two pictures fewer); one dish one partner; 12 links as one hop; an hour to aim and four to change bands; the band
  picked for the player; both settings on; the figures above.
- **Changed from the rows** [A]. DL27's data kit for relays is not needed here: a dish carries its own modem, and a voice repeater still passes no data on the air.
- **Simplifications, labelled.** A home's wiring between its stations and its dishes is taken as there. Aiming and changing bands take time but no work from anybody. A beam's
  clearance over the ground is the radio's existing ground rule, with nothing of its own for the beam's width. Distances are the radio's squeezed kilometre a tile. Dishes away from
  home need no power and do not break down; the mast's own wear and the post's keeper stand for them. No jamming or listening on microwave yet (DL31).
- **Cost, as built.** Nothing with no link. With some, every 250 ticks: each end looked at and its rain read; a link is weighed again only when its ends, band, rain or the speed
  setting change. The best ways are worked out once a change, when first asked, and a call search that crosses them skips a link budget. Beams: about a dozen short lines a link,
  only while the world map is shown. **Not measured yet.**
- **Risk** (`designs.md`): low. A link slows or drops in rain, said beforehand in the window; a mast lost to raiders takes its dishes, only with that setting (off) on.
- **Its pictures** (the owner's picks of 3 Dec 2026 on the Picks page; shipped in 0.152.0). Of the stand: try 1, with "Maybe we can use both as two types of differing dishes?", so
  try 1 stands under the 60 cm dish and try 2 under the 1.2 m one [O]. The dish itself: try 1, the only one made before the paid credit ran out. Their Defs are in
  `mods/PhobosRadioFramework/Backbone/`, loaded since then.
- **What a next user of it needs** (slices 5 and 6): `Backbone.Fastest` gives a way between two places and its slowest link's speed; `BackboneLink.CarriesUntil` lights its beams.

## Slice 5, as built (Radio Framework 0.153.0, 3 Dec 2026)

[What your own colonies send each other](#what-your-own-colonies-send-each-other), all four kinds. It leans on no [relay](radio-advice-and-relays.md#relays) of its own: the microwave
links and the mail satellites carry it.

| Part | Where | As built |
| --- | --- | --- |
| One mail, two kinds of place | `Services/SatelliteMail.cs` | A piece goes to a town or to another home (`otherHome`), in the same list, window, satellites, memories and channels. Both homes' channels are used, each by its own calls |
| One way, and directly | `Physics/MailRule.cs` | `OneWay`: done once it is down. `AdvanceDirect`: a microwave leg is across once it has left. Tests in `MailRuleTests` |
| Microwave first | `SatelliteMail.Way`, `ByMicrowave` | The fastest way by links between the two homes, at its slowest link's slower way. Found or lost on the way, a piece changes over; what had not crossed whole starts again. Its beams carry lights for two looks |
| A copy of a book | `Things/BookCopy.cs` | One Def for every kind: it takes its original's comp figures, so it looks, opens and teaches as that kind does, scaled to the lower quality by the game's own tables. Only plain books (the game's `Book` class exactly), never a quest a book holds |
| A recorded lesson | `Things/RecordedLesson.cs`, `Work/HomeData.cs` | A book with a part of its own: experience in one skill up to the teacher's level less one, ten hours of study a person, counted by teacher, skill and level, so a second copy adds nothing |
| Worked drawings | `Things/WorkedDrawings.cs` | Three Harmony patches: the two places the game finishes a piece say what is being made, and the quality roll is made twice. The game's letter about a masterwork then tells the truth |
| What is made once, and unfinished work | `Services/DeskWork.cs` | Saved keys; a job broken off goes on from where it was |
| Printing | `Services/HomePrinting.cs` | Radio watch work: the materials fetched, an hour at the desk |
| The window | `UI/Window_SatelliteMail.cs` | Homes above towns; a kind that sends a thing opens the list of what there is; what waits to be printed stands under what is under way |

**The figures, all authored** [A]: a letter 2 kB, a picture 30 kB, drawings 8 MB, a book 24 MB, a lesson 60 MB (a mail satellite's memory is 64 MB, so a lesson fills it: a reason to aim
dishes). A lesson gives 500 experience an hour, what the game's legendary textbook does, for ten hours in all.

- **Changed from the card, and why** [A]. **A lesson teaches at its own home too**, not only elsewhere: a tape does not know where it is, and each person's ten hours already hold it
  down. **Drawings help only at another home**: where they were drawn, the piece itself is there to look at, and without this each masterwork would have given its own maker a second
  roll for nothing. **Lessons and drawings take paper too** when they arrive as data.
- **No value from nothing** (`designs.md`): a copy, a lesson and drawings are worth 8 silver before quality. A copy and a printed lesson are worth less than their cloth or wood; drawings
  are the one set there is, so printing them makes no second one to sell. Letters and pictures carry no goods.
- **Simplifications, labelled.** Scanning a book takes no work. Pieces crossing the same microwave link each have its whole speed. A home's wiring between its station and its dishes is
  taken as there. The teacher's voice needs no microphone upgrade.
- **Cost, as built.** Nothing while nothing is sent. With a piece under way, every 250 ticks: a kept answer about the way by microwave, or what satellite mail already costs. A lookup of one
  Def's list when a piece of quality is finished. The map's things are gone through once when a player opens the list of masterworks. **Not measured yet.**
- **Risk** (`designs.md`): low. Drawings aboard a satellite that dies are lost, with the aging setting to turn that off.
- **Its pictures** are the game's own textbook, schematic and book pictures, used in place. Pictures of our own for the lesson and the drawings would be two paid pictures, not asked for yet.
- **Left for later:** data straight between two homes' own VHF or HF stations, with no satellite or dish (DL39, DL48).

## Why a satellite cannot be reached (Radio Framework 0.153.1, 3 Dec 2026)

The owner's word, after a geostationary satellite read only "No powered station here can talk to it" over a noisy colony: **say that the machines drown it, and how many dB short** [O].

- **Where:** `Physics/SkyFaultRule.cs` (noise or jamming is blamed only where the link would close without it, and only for the way down), `SkyLink.ShortAt`, `SatelliteSky.WhyNot`, and the
  words in `SatelliteMail.WhyText`. The mail window, the passes window and waiting mail all read it. Tests in `SkyPassTests`.
- **The station named** is the one that comes nearest, at the highest moment of a pass [A]. **Changes nothing about who hears whom.**
- **Cost:** one link budget for each antenna, once a rare tick, only while such a window is open or mail waits on it. Not measured.

## The cards as put

| Card | Options offered | Chosen |
| --- | --- | --- |
| What should this piece of work produce? | **Record and mock-up** (the lean): a design record and a dark working page on the radio's real link figures. **Record only**: the record alone. **Mock-up first**: build the page first, then write the record from what it shows | **Record and mock-up** [O] |
| Which kinds of traffic to explore in most depth? (several) | **Built things, given a size**: picture swaps, the radar picture, the vehicle camera, trade lists. **New downloads**: weather charts, a satellite's weather picture, survey maps, research data, a quiet dish. **New uploads**: beacons, readings from outposts, a patient's readings, research sent out. **Networks**: a mailbox station, a satellite that takes mail on one pass and delivers on another, microwave links between colonies | **All four** [O] |

### The cards of the second and third rounds

3 Dec 2026, after slice 2 was committed and before it was tested. Every option as offered; the agent's lean in bold.

| Card | Options offered | Chosen [O] |
| --- | --- | --- |
| What should be built next? | **Wait for your test**; microwave outposts; weather and survey satellites (the weather on its way, and surveys of places on the world map); linked mail satellites (mail passed between satellites in sight of each other) | **Microwave outposts**, against the lean |
| Should satellite mail also go between your own colonies? | **Yes, something useful**; yes, letters and pictures only; no, towns only | **Yes, something useful** |
| Should satellite mail take one of the station's channels? | **Yes, lowest priority**; yes, equal to calls; no, keep it free | In their own words: a speed from the width and the signal's quality for the realistic settings ([the hard-core mode](#the-hard-core-mode)) |
| The mail satellite's picture? | **A paid picture**; made on the owner's PC; keep the borrowed one | **A paid picture** |
| Should the realism setting decide the channels too? | **Yes, one setting for both**; two separate settings (real speeds with free channels, or the other way round); always realistic (mail takes its real width on every setting) | **Yes, one setting for both** |
| Where should the dishes go? | **Every kind of site** (a kit for the relay mast and the staffed relay post, and a dish on the ground at home); new unstaffed microwave towers only; staffed posts only | **Every kind of site** |
| What should the backbone carry in its first version? (several) | Calls between your places; data between your colonies; satellite mail from afar; far vehicles' pictures | **All four** |
| How much should weather matter? | **Three bands, real rain** (6 GHz shrugs it off, 10 GHz slows, 24 GHz can be cut; a bigger dish buys safety; a switch turns rain off); three bands, no rain; one band, no rain | **Three bands, real rain** |
| What should your own colonies send each other? (several) | Copies of books; recorded lessons; worked drawings; letters and pictures | **All four** |
| May the pictures be bought? | **Yes, up to US$1.00**; the mail satellite only, US$0.25; not yet | **Yes, up to US$1.00** |

**Changed since the last card, by the agent:** the card said a dish "seen from three sides". A stand and a separate dish that turns towards its partner, as our
radars' antennas do, needs fewer pictures and really points where it is aimed, so those were asked for instead.

## Questions for the owner

**All six answered on the Decisions page, 3 Dec 2026** [O].

| Question | Options offered (the agent's lean in bold) | The owner's answer |
| --- | --- | --- |
| How should a data link's speed be decided? | **Shannon's limit, less a shortfall**; steps by signal; one fixed speed | In their own words: "Offer each as a choice to the player? Shannon's Limit will the default for now, subject to change as I test out the new features" |
| May what the radio already does become slower on a poor link? | **Never slower than today**; follows the link fully; leave it alone | **Follows the link fully**, against the lean |
| How many hops may a chain of microwave outposts have? | **Its own, higher limit** (about 12); no limit; keep 3 | **Its own, higher limit** |
| Should the geostationary satellite out-carry the low one? | **As the physics says**; limit it by channels; decide when it is built | **As the physics says** ([F6](#what-it-found)) |
| Can data also be a thing carried by road, air or drop pod? | **Yes, and it can be lost**; yes, but never lost; no, by radio only | **Yes, and it can be lost** |
| Which slice comes first, when building opens? | **The speed rule, then satellites**; the weather satellite; the microwave backbone; not yet | **The speed rule, then satellites** |

The last answer says what comes first, not when: building waits for the owner's word.

## Who chose what

- **The owner's:** the exploration itself; research and record only; a record and a mock-up; all four kinds of traffic in depth;
  satellites as the key; microwave relay outposts; that it be strikingly visual; and the six answers above, among them a choice of all
  three speed rules and that what the radio already does follows its link fully.
- **The owner's, by the later cards of 3 Dec 2026:** the backbone next; one setting for speed and channels; dishes on every kind of site; all four loads on
  the backbone; three bands with real rain; all four kinds of data between their own colonies; paid pictures up to US$1.00; and the hard-core mode, in their own words.
- **The agent's, for the owner to revise:** "start from what is worth moving"; real rates with authored sizes; every size,
  shortfall, top speed, step and microwave figure; what slice 2 built of satellite mail, as its section lists; about 12 hops as the higher limit; today's 625 ticks as a swap's time on a clean
  link; the groups, the rows and their leans; the grades of risk; the order of slices.

- **The agent's, in slice 5:** what its section lists as changed from the card; the levels of 8; four hours of desk work each; the paper; the sizes and the experience.

## Commands to run again

- The link figures: `python scripts/query-defs.py` for a Def as patched; the rules are in `src/PhobosRadio/Physics/`.
- Cost, when something is built: `python scripts/perf.py` (ask first).

## Real radio, for scale

What real radio does, so the authored figures can be judged against it. Each figure was read in the source named on 3 Dec 2026
unless marked. **None of these is a figure in a Def**: they are here for scale.

| Real thing | What the source says | Where it bears on this record |
| --- | --- | --- |
| The limit itself | The capacity of a band W in white noise N with power P is W log((P + N) / N) (Shannon, 1948, Theorem 17) [S1] | The speed rule |
| The weak-signal mode (FT8) | 77-bit messages in 15-second periods; 79 symbols of 0.160 s; eight tones at 6.25 baud, 50 Hz wide; decoded at −20.8 dB in a 2,500 Hz reference [S2] | About 6 bit/s: the bottom of the ladder |
| Packet radio | 1,200 bit/s on 2 m is "the most commonly found"; 300 bit/s on HF single sideband [S3]. 9,600 bit/s through voice-band FM radios, about 20 kHz wide [S4] | The "old modem" and the 9,600 bit/s modem |
| Adaptive HF modems | PACTOR-4: up to 5,500 bit/s uncompressed in 2,400 Hz [S5]. VARA HF: 5,629 bit/s at 14.5 dB in the 2017 version, 7,050 bit/s in 2,300 Hz by its author's later word [S6] | A modem that climbs with the signal, on HF |
| Narrow digital voice (NXDN) | 4,800 bit/s in 6.25 kHz; 9,600 bit/s in 12.5 kHz [S7] | The digital voice stream |
| Slow-scan pictures | Martin 1: 114.3 s; Scottie 1: 109.6 s; Robot 36: 36 s [S8] | A picture swap's real length |
| Weather satellite pictures (APT) | 137 to 138 MHz, 5 W, two lines a second, 4 km detail, analogue [S9]. The last three satellites sending it were shut down in June and August 2025 [S10] | The weather satellite (DL15): its 5 W is our low satellite's 5 W |
| HF weather fax | 120 lines a minute on almost every schedule line; charts start 10 to 15 minutes apart [S11; a chart's length is inferred from the schedule] | The HF weather chart (DL33) |
| Store-and-forward satellites | Two with four 1,200 bit/s uplinks and one 1,200 bit/s downlink, one at 9,600 bit/s each way; "visible to a particular user for about 14 minutes, four or five times a day at middle latitudes" [S12] | The mail satellite (DL13): ours is up 30 minutes four times a day at the 6-hour lap |
| The first of them | SCORE, 1958, relayed "delayed" as well as live; Courier 1B, 1960, would "receive, store, and transmit" [S13] | The same |
| A low orbit | The space station circles in 90 to 93 minutes [S14]; contacts with it last about 10 minutes [S15] | A pass's real length |
| Rain | Loss in dB a km is k × (rain in mm an hour)^α; at 6, 10 and 24 GHz, horizontal: k 0.0007056, 0.01217, 0.1425; α 1.5900, 1.2571, 1.0101 [S16]. So a 50 mm/h downpour costs 0.35, 1.66 and 7.41 dB a km [inferred: our arithmetic] | Rain fade (DL28); the mock-up uses these |
| A shared channel | Senders that send when they please: 18.4% of the channel at best (the 1970 paper prints 0.186); in agreed slots, 36.8% [S17, S18] | DL9 |
| Long microwave routes | Australia's East–West route, Northam to Port Pirie: opened July 1970, about 2,300 to 2,400 km, about 60 repeaters, 2 GHz, most sites on wind generators with batteries [secondary only: S19, S20]. The first route across the United States, 1951: 107 towers about 30 miles apart, near 4,000 MHz [S21, a 1951 article as reproduced] | Hop spacing ([F8](#what-it-found)) and the hop limit (DL25) |
| Amateur microwave data | A 128 kbit/s data mode in one published standard [S22]; mesh networks on 2.4, 3.4 and 5.8 GHz with channels 5, 10 or 20 MHz wide [S23] | The microwave bands' widths are of this order |
| The far end of the scale | Voyager: 160 bit/s of cruise data, the most a 34 m dish can take [S24, a 2014 document] | The "what if" archive (DL52) |
| Listening to the sky | Noise in a measurement falls with the square root of width × listening time [S25] | DL37 |
| Speech | About 39 bit/s of information, across 17 languages [S26] | The weak-signal mode carries about a sixth of what speech does |
| A carrier against a link | "Never underestimate the bandwidth of a station wagon full of tapes hurtling down the highway" (Tanenbaum) [secondary only: S27] | Group G |

## Sources

Read on 3 Dec 2026. The author or body is named first; the site hosting the copy read is named where it is not theirs. Our own
inference, simplified models and authored figures are marked as such where they appear; none of these sources endorses this design.

- **S1.** Claude Shannon, "A Mathematical Theory of Communication", Bell System Technical Journal 27, 1948.
  [The corrected reprint, hosted at Harvard](https://people.math.harvard.edu/~ctm/home/text/others/shannon/entropy/entropy.pdf).
- **S2.** Steve Franke, Bill Somerville and Joe Taylor, "The FT4 and FT8 Communication Protocols", QEX, July/August 2020.
  [The WSJT project's copy](https://wsjt.sourceforge.io/FT4_FT8_QEX.pdf). Already this repository's source for the mode
  ([reference checks](radio-reference-checks.md)).
- **S3.** Greg Jones, "Packet Radio Transmission FAQ", TAPR publication 95-1, 1995.
  [A copy hosted on qsl.net](https://www.qsl.net/l/lu7did/docs/ax25/ax25faq.htm).
- **S4.** James Miller, "9600 Baud Packet Radio Modem Design", ARRL 7th Computer Networking Conference, 1988.
  [AMSAT's copy](https://www.amsat.org/amsat/articles/g3ruh/109.html).
- **S5.** SCS (the maker), [PACTOR-4](https://www.scs-pactor.com/pactor-4.html) (in German).
- **S6.** José Alberto Nieto Ros, ["VARA HF Modem"](https://rosmodem.wordpress.com/2017/09/03/vara-hf-modem/), 2017, and his reply
  to a comment there. The signal the higher speed needs was **not** found: [unverified].
- **S7.** The NXDN Forum, ["Technical specifications of NXDN"](https://www.nxdn-forum.com/what-is-nxdn/technical-specifications-of-nxdn).
- **S8.** JL Barber, "Proposal for SSTV Mode Specifications", Dayton, 2000.
  [A copy hosted by DARC](https://www.darc.de/fileadmin/filemounts/distrikte/q/ortsverbaende/01/images/SSTV/Dayton_Paper.pdf).
- **S9.** NOAA, the NOAA KLM User's Guide, section 4.2.
  [NOAA's copy](https://www.ncei.noaa.gov/pub/data/cdo/documentation/podguides/N-15%20thru%20N-19/pdf/2.1%20Section%204.0%20Real%20Time%20Data%20Systems%20for%20Local%20Users%20.pdf).
- **S10.** NOAA NESDIS, ["Legacy in Orbit: NOAA Decommissions the POES Satellite Constellation"](https://www.nesdis.noaa.gov/news/legacy-orbit-noaa-decommissions-the-poes-satellite-constellation), 20 August 2025.
- **S11.** NOAA National Weather Service, ["Worldwide Marine Radiofacsimile Broadcast Schedules"](https://www.weather.gov/media/marine/rfax.pdf), 7 March 2025.
- **S12.** Harold Price and Jeff Ward, "PACSAT Protocol Suite: An Overview", ARRL 9th Computer Networking Conference, 1990.
  [TAPR's copy](https://files.tapr.org/meetings/CNC_1990/CNC1990-PacSatOverview-NK6K-K8KA.pdf).
- **S13.** Melissa Ziobro, Fort Monmouth Historical Office, US Army,
  ["Early Signal Corps satellite programs remembered"](https://www.army.mil/article/37602/early_signal_corps_satellite_programs_remembered), 2010.
- **S14.** NASA Johnson Space Center, [Space Station Orbit Tutorial](https://eol.jsc.nasa.gov/Tools/orbitTutorial.htm).
- **S15.** ARISS (Amateur Radio on the International Space Station), [press releases](https://www.ariss.org/press-releases/archives/10-2025).
- **S16.** ITU-R Recommendation P.838-3, ["Specific attenuation model for rain for use in prediction methods"](https://www.itu.int/rec/R-REC-P.838-3-200503-I/en), 2005, Table 5.
- **S17.** Norman Abramson, "THE ALOHA SYSTEM: Another alternative for computer communications", Fall Joint Computer Conference, 1970.
  [A scan hosted at Berkeley](https://people.eecs.berkeley.edu/~pister/290Q/Papers/MAC%20protocols/ALOHA%20abramson%201970.pdf).
- **S18.** Leonard Kleinrock and Fouad Tobagi, "Packet Switching in Radio Channels: Part I", IEEE Transactions on Communications, 1975.
  [Kleinrock's copy at UCLA](https://www.lk.cs.ucla.edu/data/files/Kleinrock/Packet%20Switching%20in%20Radio%20Channels%20Part.pdf).
- **S19, S20 (secondary).** Two enthusiasts' pages on the East–West route, one citing the 1970 opening press release, the other an
  Engineers Australia article of 1980: [the first](https://nickvsnetworking.com/australias-east-west-microwave-link-of-the-1970s/),
  [the second](https://oldaustraliantelephones.weebly.com/8203telephone-transmission-systems-wa.html). They differ: 2,400 km and 59
  repeaters against 2,300 km and 60. No primary source was opened: **[unverified]** until one is.
- **S21.** William Alberts, "Bell System Opens Transcontinental Radio-Relay", Radio & Television News, October 1951,
  [as reproduced by RF Cafe](https://rfcafe.com/references/radio-news/bell-system-radio-relay-radio-television-news-october-1951.htm).
- **S22.** JARL (the Japan Amateur Radio League), ["Digitalization Technology Standard for Amateur Radio: D-STAR"](https://www.jarl.org/English/7_dstar/STD6_0_E.pdf).
- **S23.** The AREDN project, ["Radio Spectrum Characteristics"](https://arednmesh.readthedocs.io/en/latest/arednNetworkDesign/frequency_bands.html).
- **S24.** Roger Ludwig and Jim Taylor (JPL), "Voyager Telecommunications".
  [NASA's copy](https://voyager.gsfc.nasa.gov/Library/DeepCommo_Chapter3--141029.pdf).
- **S25.** James Condon and Scott Ransom, "Essential Radio Astronomy" (NRAO), [chapter 3](https://www.cv.nrao.edu/~sransom/web/Ch3.html), equation 3.154.
- **S26.** Christophe Coupé, Yoon Mi Oh, Dan Dediu and François Pellegrino, "Different languages, similar encoding efficiency",
  Science Advances, 2019. [The copy at PubMed Central](https://pmc.ncbi.nlm.nih.gov/articles/PMC6984970).
- **S27 (secondary).** [Wikiquote](https://en.wikiquote.org/wiki/Andrew_S._Tanenbaum), citing Andrew Tanenbaum's "Computer Networks",
  third edition, page 83. The book was not opened: **[unverified]**.

**Not found, and so not claimed:** the tones of the old packet modem; the signal the fastest HF modem speeds need; a primary source
for the East–West route; a title for the ITU's recommendation on designing line-of-sight links.
