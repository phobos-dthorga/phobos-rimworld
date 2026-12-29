# Data over the radio: bit rate, downloads and uploads (3 Dec 2026)

**Status (10 Dec 2026):** slice 1 built in Radio Framework 0.142.0 ([as built](#slice-1-as-built-radio-framework-01420-3-dec-2026)): the speed
rule, its setting and the first modems, shown on the link sheets; **slice 2 built in 0.144.0**
([as built](#slice-2-as-built-radio-framework-01440-3-dec-2026)): satellites carry mail, and the sky arc; **slice 3 built in 0.150.0**
([as built](#slice-3-as-built-radio-framework-01500-3-dec-2026)): data takes the channels its width needs; **slice 4 built in 0.151.0, its dishes in
the game from 0.152.0** ([as built](#slice-4-as-built-radio-framework-01510-3-dec-2026)): microwave links; **slice 5 built in 0.153.0**
([as built](#slice-5-as-built-radio-framework-01530-3-dec-2026)): what the player's own homes send each other; **slice 7, part 1 built in 0.173.0**
([as built](#slice-7-part-1-as-built-radio-framework-01730-3-dec-2026)): picture swaps, far radar pictures and remote guns' cameras by the link's speed; **slice 7, part 2 built in 0.174.0**
([as built](#slice-7-part-2-as-built-radio-framework-01740-3-dec-2026)): relays that send data on, and the homes' own mail by data radio, **and in 0.175.0 towns' mail and joint research too**
([as built](#towns-by-data-radio-as-built-radio-framework-01750-3-dec-2026)); **slice 7, part 3 built in 0.177.0** ([as built](#slice-7-part-3-as-built-radio-framework-01770-3-dec-2026)): voice by the words that get through, **and in 0.178.0 faint lines everywhere**
([as built](#faint-lines-everywhere-as-built-radio-framework-01780-4-dec-2026)); **slice 6, part 1 built in 0.179.0**
([as built](#slice-6-part-1-as-built-radio-framework-01790-4-dec-2026)): satellite mail by a far ground station; **slice 6, part 2 built in 0.180.0**
([as built](#slice-6-part-2-as-built-radio-framework-01800-4-dec-2026)): the road seen from home through a convoy's camera; **its cards answered in 0.181.0**
([as built](#calls-by-ground-stations-and-more-ways-home-as-built-radio-framework-01810-4-dec-2026)): calls by ground stations, more ways home for the picture, and a picture that holds its channels.
The rest is research. A working mock-up page runs the
idea on the mod's own link figures ([the mock-up page](#the-mock-up-page)). The owner has answered its six questions
([the answers](#questions-for-the-owner)), and said "Go ^ ^" to slices 1 and 2 the same day. **What comes next was chosen by card the same
day** ([the second and third rounds](#the-cards-of-the-second-and-third-rounds)): the backbone, with data taking channels first (both built), then the
owner's hard-core mode, then slice 6. **Joint research with friendly towns** (rows DL58 to DL81,
[its section](#joint-research-with-friendly-towns)) is the owner's idea of the same day, its ten cards answered and
[its mock-up page](#the-joint-research-mock-up) made; **its first slice, J1, is built in 0.160.0**
([as built](#slice-j1-as-built-radio-framework-01600-3-dec-2026)), **and its second, J2, in 0.161.0** ([as built](#slice-j2-as-built-radio-framework-01610-3-dec-2026)): fields, papers and folders;
**and its third, J3, in 0.165.0** ([as built](#slice-j3-as-built-radio-framework-01650-3-dec-2026)): what a town asks for, and what its people gain;
**and its fourth, J4, in 0.168.0** ([as built](#slice-j4-as-built-radio-framework-01680-3-dec-2026)): towns with no radio, and papers by road;
**and its fifth, J5, in 0.171.0** ([as built](#slice-j5-as-built-radio-framework-01710-3-dec-2026)): what towns do of their own accord;
**and the weekly research net** (DL77) in 0.176.0 ([as built](#the-research-net-as-built-radio-framework-01760-3-dec-2026)); **and every project in a field, with research beyond every town shared by the best**, in 0.382.0 ([as built](#every-project-in-a-field-and-research-beyond-every-town-as-built-radio-framework-03820-10-dec-2026)); **our own projects pinned, and a fifteenth field, letters and statecraft**, in 0.471.1 and 0.472.0 (14 Dec 2026, [DL87 and DL88](#our-own-projects-pinned-and-a-fifteenth-field-14-dec-2026)); **and a vote for every other project's field**, in 0.473.0 ([DL89](#a-vote-in-place-of-the-cascade-dl89-14-dec-2026)). Rows
DL75, DL76 and DL78 to DL80 wait for the owner to pick from.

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
  ([relays](../radio/radio-advice-and-relays.md#relays)). Data through a relay, a satellite or an outpost needs kit that carries it (rows
  DL18, DL24, DL27).
- **The microwave bands are authored** (0.151.0): their widths, speeds, power and receivers. The design's roadmap has "dishes, microwave, relay outposts" in Phase 3, which is
  open (`src/PhobosRadio/AGENTS.md`).
- **"Bandwidth" is Biotech's word** for what a mechanitor can control. Player text says **speed** for a data rate and **width** for a
  channel, and never joins the two capacities ([radio ties](../radio/radio-ties-with-other-mods.md) already set that aside).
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
| Satellites: place from the clock, passes listed, kinds, Doppler, tracking, aging [C] | `SpaceSightRule.cs`, `SatelliteOrbitRule.cs` (D'thorga Framework's `Space/Rules/`), `Physics/DopplerRule.cs`, `Space/Satellites.cs`, `SpacePath.cs` | A pass's take can be worked out once, from the clock |
| Relay chains: the worst hop decides, three hops at most [C, D] | `Physics/RelayRule.cs`, `Services/RelayNodes.cs`, `maxRelayHops` | A chain's speed is its slowest hop, with no new search |
| The design's own words | [radio framework design](../radio/radio-framework-design.md): "That turns Shannon's limit into the core gameplay choice"; a microwave "Data / video" mode for "Files, camera feeds" | The idea was the owner's from the first day |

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
| DL15 | **A weather satellite** (its forecast: [the weather station](../world/weather-station.md)). A payload that broadcasts a picture of the weather beneath its track on every pass, to anyone listening (DL5). Real weather satellites broadcast such pictures to any receiver for decades, until 2025 [S] | A pass's take against the picture's size → how much of the picture arrives → hours of forecast | **Lets** a colony see weather coming, further ahead the more of the picture it catches. **Stops** nothing. **Changes** the value of a good receiving antenna. **Notices**: the weather net [C: built], caravans and flights planning a route | C#. Once a pass | None. **Take**: the first new download, and the best-looking (row DL53) |
| DL16 | **A survey satellite.** A payload that maps the tiles beneath its track into its memory; the ground station takes down what a pass allows; the memory holds only so much, and the oldest is written over | Memory against the take → tiles surveyed a day | **Lets** the world map gain detail (sites, ruins, roads, camps) along the satellite's track. **Stops** a survey faster than the downlink. **Changes**: the ground station becomes the bottleneck, as it is for real survey satellites [unverified]. **Notices**: the world map, quests | C# and a hook into what the world map reveals [not read]. Once a pass | Low. **Later**; what it reveals is a question |
| DL17 | **The geostationary trunk.** Always there, far away, a steady speed with a beam and nothing useful without one ([F6](#what-it-found)) | The built satellite [D] → a steady data link over a third of the world | **Lets** a colony hold a link all day. **Stops** small antennas using wide modems. **Notices**: far factions and aircraft, as for its calls today | None new | None. **Take** with DL10 |
| DL18 | **Satellites carry data only with a data payload.** Today's satellites repeat voice [C]. A data transponder is its own payload kind, or an upgrade to the linear one | The payload Def → whether data passes | **Stops** data through a voice satellite. **Changes** what is launched | XML | None. **Take** with DL13 |
| DL19 | **A worn satellite sends only in sunlight.** Aging is built [C: `satellitesAge`]; a worn battery means night passes carry nothing | The built aging state → a pass's take | **Changes** which passes count as a satellite grows old. **Notices**: the passes window | None new | As aging's own setting. **Take** with DL10 |
| DL20 | **A ground station is a place.** A dish that follows the satellite, its own building, beside a base station; the bigger the dish, the bigger the take, and it can stand far from home on a mountain and send its take home by the backbone (group C) | A new antenna Def with a high gain and tracking built in → the take | **Lets** the player build the striking thing: a dish that turns. **Changes** where a colony's best radio site is. **Notices**: the map, visitors | XML, art (in-world art is paid, the owner's rule), and row DL54 | None. **Built** in 0.179.0 on a relay mast or post, with the antennas there are ([as built](#slice-6-part-1-as-built-radio-framework-01790-4-dec-2026)) |
| DL21 | **A listening satellite** hears other factions' traffic along its track and brings it down: early word of raids being readied far away | The overheard-raiders rule [C: built] → the same, from orbit | **Lets** warning from further off. **Notices**: hostile factions, who may notice in turn (electronic warfare) | C# | Moderate. **Ask**; belongs with [electronic warfare](../signals-and-defence/electronic-warfare.md) |

### Group C. Microwave relay outposts (the second centre)

**This group leans on relays** ([how relays work](../radio/radio-advice-and-relays.md#relays)). It needs two new things of them: a way for
a relay to say it carries data, and a hop limit of its own for a chain the player has built dish by dish. Group B's satellites lean
on the same search, and need the first of the two.

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL22 | **Microwave bands.** Three [authored]: 6 GHz with 10 MHz channels, 10 GHz with 28 MHz, 24 GHz with 56 MHz. Line of sight only; walls and rock stop them outright | `BandDef` [D] → new rows; a rain term in the path | **Lets** speeds a thousand times VHF's. **Stops** any use indoors or over a hill. **Changes**: siting is everything. **Notices**: the link sheet | XML and a rain term in C#. No cost until a link uses them | None. **Take**, the first backbone slice |
| DL23 | **Dishes.** Gain grows with size and with frequency (0.6 m: 29 dBi at 6 GHz, 41 dBi at 24 GHz [unverified: the usual aperture formula at 55% efficiency, no source read]); the beam narrows to a few degrees, so **a dish serves one direction**: a link is a pair of dishes that face each other | Antenna Defs → a link between two named ends | **Lets** very long, fast hops on little power. **Stops** a dish serving the neighbourhood. **Changes**: links are built, one by one. **Notices**: the map | XML and C# (a dish's aim is saved) | None. **Take** with DL22 |
| DL24 | **The microwave relay outpost.** A relay post [C: `RelayPostSource`, built] with dishes: a world object on a tile, best on high ground. It receives and sends on afresh, so **a chain runs at its slowest hop** | `RelayRule.Best`'s worst-hop result → a chain's speed | **Lets** two colonies, or a colony and its ground station, be joined by a fast link across the map. **Stops** nothing. **Changes** where outposts go: mountains ([F8](#what-it-found)). **Notices**: the world map (row DL55) | XML, C# and art. The relay search as built | Low: an outpost can be lost (DL28). **Take** |
| DL25 | **Its own hop limit.** Three hops [D] is too few for a backbone ([F8](#what-it-found)) | A separate limit for microwave chains, about 12 hops [authored]; voice relays keep their 3 [O] | **Lets** a backbone cross flat country. **Notices**: nothing | A longer search, only for chains the player has built (each hop is a pair of aimed dishes, so there is one path, not a search) | None. **Take** with DL24 [O] |
| DL26 | **The backbone carries speech too.** One 10 MHz link has room for hundreds of voice channels, so calls between two joined colonies stop taking repeater channels | The channel ledger at each end → calls routed over the backbone first | **Lets** busy colonies talk without "the net is busy". **Changes** what a backbone is worth to a player who never moves a file. **Notices**: every caller | C#, in the relay search | None. **Take** with DL24; the reason most players would build one |
| DL27 | **Relays carry data only with data kit.** A voice repeater [C] passes no data. A relay mast, post or station needs a data relay upgrade; a microwave outpost has it built in | Relay Defs → whether a chain carries data | **Stops** data through a plain repeater. **Changes** which relays are upgraded first | XML | None. **Built** (0.174.0, [as built](#slice-7-part-2-as-built-radio-framework-01740-3-dec-2026)) |
| DL28 | **Rain fades the high bands** ([F7](#what-it-found)). The form is ITU-R P.838's [S]; the stretch of a hop under heavy rain is authored | The weather at a hop's ends → dB on that hop | **Lets** a fair-weather link be fast and cheap. **Stops** 24 GHz in a storm. **Changes** band choice by climate. **Notices**: the world map dims the hop (row DL55) | C#. Weather is known only on maps the game has loaded [not read: whether a tile with no map has weather]; elsewhere a seeded chance from the tile's rainfall [authored]. Read when weather changes, never a tick | Low. **Take** with DL22; a harsh form is a setting |
| DL29 | **An outpost needs power and care.** Solar and a battery [designed: [HF station upgrades](radio-hf-upgrades.md), off-grid solar] or fuel brought by vehicle; a breakdown waits for a visit | An outpost's state → whether its hops are up | **Lets** supply runs and crewless trucks [C: built] have somewhere to go. **Changes**: a backbone is kept up, not only built. **Notices**: the fleet board, a letter when a hop drops | C#, checked rarely | Moderate if upkeep is harsh. **Ask**: off by default if it can strand a colony's links |
| DL30 | **Outposts can be raided.** A hostile faction takes or wrecks one; the chain breaks until it is retaken or rebuilt | The game's own site and raid systems [not read] → an outpost lost | **Lets** a backbone be something to defend. **Notices**: hostile factions, the colony's map of its own network | C# | **High** (a built thing lost at once): its own setting, **off** by default. **Ask** |
| DL31 | **A beam is hard to overhear and hard to jam.** A dish's beam is a few degrees wide: a listener or jammer must stand in it. VHF and HF are heard by all | Jamming's geometry [C: built for VHF] → almost no effect on a microwave hop | **Lets** private links: what goes by backbone is not overheard (rows DL5, DL38). **Changes** which link carries what | C#, in the jamming sum | None. **Later**, with electronic warfare |
| DL32 | **Vanilla Outposts Expanded** already hosts our relay outpost [C: built]. The microwave outpost is a kind of the same | The tie-in → a new kind | **Notices**: that mod's own outpost list | XML in its tie-in folder | None. **Later** |

### Group D. New downloads

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL33 | **A weather chart by HF broadcast** (its forecast: [the weather station](../world/weather-station.md)). A station far away sends charts on a schedule; any HF receiver takes one down (DL5) while the band is open [C: HF openings are built] | The HF path and its hours → a chart → hours of forecast | **Lets** a colony with no satellite see weather coming. **Changes**: an HF receiver is worth having before a transmitter. **Notices**: the weather net | C#, once a broadcast | None. **Take**, with DL15 |
| DL34 | **A market bulletin** (built 4 Dec 2026 in [radio mail, slice 4](radio-mail.md#slice-4-as-built)). What towns in reach buy and sell, and their prices, as a list of a few kilobytes | The trade net [C: built] → fuller figures | **Lets** trade be planned before a caravan leaves. **Notices**: the trade window | C# | None. **Later** |
| DL35 | **Research notes from a friendly faction.** A share of one research project, for goodwill or silver; large (50 MB), so it wants a wide link, a satellite or a carrier ([F10](#what-it-found)) | The game's research system (vanilla precedence) → progress on a project the faction's tech level knows | **Lets** research be bought, at the cost of time on the air. **Stops** nothing. **Changes** what goodwill is worth. **Notices**: the faction, the research tab | C# | Low. **Ask**: how much, and whether it unbalances research mods on the owner's list. **The owner doubted plain exchange** (3 Dec 2026): [group I](#group-i-joint-research-with-friendly-towns) takes its place |
| DL36 | **Maps and leads** (built 4 Dec 2026 in [radio mail, slice 4](radio-mail.md#slice-4-as-built)). A faction sends the place of a ruin, a camp or a wreck: a site on the world map | The game's own site and quest systems [not read] → a site | **Lets** exploring start from the radio. **Notices**: the world map, quests | C# | None. **Later** |
| DL37 | **Listening to the sky** ([its own record](radio-hydrogen-line.md) since 3 Dec 2026). A quiet dish gathers faint sky signals for research (RN41 of [life on the air](radio-life-on-the-air.md)): listening time is the download, and the faintest things need the longest listening [S: the radiometer equation] | Hours listened, local noise → research | **Lets** a dish do science. **Changes**: radio quiet (the machine-noise rules [C]) becomes worth keeping. **Notices**: research | C#, rarely | None. **Later**; the owner's own interest |
| DL38 | **What is broadcast can be heard.** A download taken by listening (DL5) is also there for anyone else in reach. Raiders who hear a colony's position beacons know where its caravans are | Who is in reach of a broadcast → what they may act on | **Lets** the player overhear others the same way. **Changes** what is sent in the clear. **Notices**: hostile factions | C# | **High** if raiders act on it: its own setting, **off**. **Built for reports by mail** (0.197.0, [as built](radio-mail.md#slice-6-as-built)); beacons and broadcasts are later, with electronic warfare |

### Group E. New uploads

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL39 | **Position beacons.** The owner's pick of 26 Nov 2026 ([the fleet on the air](radio-fleet-ideas.md#1-position-beacons-as-aprs-does-o-picked-the-agents-first-recommendation)): a caravan, vehicle or aircraft sends a 100-byte report now and then. Small enough for the weak-signal mode and for any relay | A sender's link home → its place on the world map, as fresh as its last report | **Lets** the player see where their people are without asking. **Stops** nothing. **Notices**: the fleet board, the roll call [C: built] | C#. A report a sender each game hour, settled when sent | Low; see DL38. **Take** |
| DL40 | **Readings from far places.** A depot's fuel, an outpost's battery, a far weather station: a few bytes each, passed on by relays that carry data (DL27) | A place's state → shown at home, as old as its last report | **Lets** far things be watched. **Changes**: a link lost shows as stale figures, not as nothing | C# | None. **Later** |
| DL41 | **A patient's readings for a far doctor.** Advice by radio is built [C]: half the skill gap on a workable link. With readings sent as data, more of it | The advice rule → a larger share [authored] | **Lets** a monitor at the bedside matter across the map. **Notices**: the adviser, D'thorga Medical's equipment | C#, in the advice rule | None. **Later**, with Medical |
| DL42 | **Research sent out.** A finished project's notes sold to a faction for goodwill or silver | DL35 the other way | **Lets** a research-rich colony trade knowledge. **Notices**: the faction | C# | None. **Later**, with DL35; as teaching a town, see DL72 |
| DL43 | **Our radar picture for an ally.** The colony's radar picture uploaded to a friendly town: they are warned of raids, and goodwill rises | The radar data link [C: built] → an ally's warning | **Lets** radar earn goodwill. **Notices**: the ally | C# | None. **Later** |

### Group F. What the radio already does, given a size

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL44 | **Picture swaps take what the link gives.** 625 ticks today [C] becomes the time on a clean link [A]; a faster modem is quicker, and a poor link is slower than today [O] | The swap's link → its time | **Lets** a modem show in something already played. **Stops** a quick swap over a poor link. **Changes** little on the ground, where links are clean to the horizon ([F1](#what-it-found)); most on HF, through a satellite, and under noise or jamming | C#, one sum a swap | Low: time only. **Built, otherwise than written** (0.173.0, [as built](#slice-7-part-1-as-built-radio-framework-01730-3-dec-2026)): slow-scan keeps its fixed time, and two data modems send the pictures as data |
| DL45 | **The radar picture is as fresh as its link.** The shared picture [C] updates at the link's speed: a slow link shows older tracks | The link's speed → the age of far tracks | **Changes**: a good link to the far radar gives earlier warning. **Notices**: raid warnings | C# | Low. **Built** (0.173.0, [as built](#slice-7-part-1-as-built-radio-framework-01730-3-dec-2026)) |
| DL46 | **The camera picture steps down before it drops.** Today the picture link is there or not [C]. With a speed, a weak link gives a coarse picture: aiming by hand is worse, not gone | The picture kind's link → a factor on remote aiming | **Lets** a vehicle be worked at the edge of cover. **Notices**: remote guns | C#, in the remote-gun rule | None. **Built** (0.173.0, [as built](#slice-7-part-1-as-built-radio-framework-01730-3-dec-2026)); a road camera's steps down the same way (0.180.0) |
| DL47 | **The weak-signal mode carries what its speed allows** ([F11](#what-it-found)). "Short requests only" [C] becomes sizes: a request in minutes, a list in most of an hour, nothing larger | The mode's speed → what a contact can ask | **Changes** nothing the player sees, if sizes are chosen to match today | C# | None. **Later**; tidy, not needed |

### Group G. Networks and carried storage

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL48 | **A mailbox station** (since 4 Dec 2026 in [radio mail](radio-mail.md), ML7 to ML10). A station holds mail for another that is out of reach now and sends it when the path opens: an HF band's opening is a window, as a satellite's pass is | HF's open hours [C: built] → mail that goes at night | **Lets** HF move files across the planet with nobody at the desk. **Changes**: HF gains a use of its own beside calls. **Notices**: far factions | C#, settled when a band opens | None. **Take**, with DL13: one rule for windows of every kind |
| DL49 | **A link between the owner's colonies.** Joined by backbone or satellite, two colonies see each other's stock lists and radar | Each colony's state → shown at the other | **Lets** two bases be run as one. **Notices**: both colonies | C# | None. **Later** |
| DL50 | **A faction's net.** Spacer and Empire towns [C: `SettlementRadios` gives them kit] run a data net: joining it brings bulletins, and what is asked of a member | Faction kit and goodwill → a feed | **Lets** allies matter by data. **Notices**: the faction | C# | None. **Record only** for now |
| DL51 | **Data as a thing that can be carried** (since 4 Dec 2026 in [radio mail](radio-mail.md), ML13). A storage case written at a station, carried by caravan, vehicle, aircraft or drop pod, read at the other end ([F10](#what-it-found)) | A transfer's bits → an item | **Lets** the biggest loads move by road. **Stops** nothing. **Changes**: the transfer window says "by radio, 4 days; by truck, 1 day". **Notices**: whoever robs the caravan | XML and C# | Moderate: a case lost on the road is data lost [O], and the player sees the risk when choosing. **Built for joint research** (0.168.0, [as built](#slice-j4-as-built-radio-framework-01680-3-dec-2026)) **and, as the mailbag, for mail too big for the air** (0.197.0, [as built](radio-mail.md#slice-6-as-built)) |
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

### Group I. Joint research with friendly towns

Recorded on the owner's word of 3 Dec 2026. **DL58 to DL62, DL65 and DL66 are built** (Radio Framework 0.160.0,
[as built](#slice-j1-as-built-radio-framework-01600-3-dec-2026)), **DL63, DL64, DL68 and DL81** (0.161.0, [as built](#slice-j2-as-built-radio-framework-01610-3-dec-2026)),
**DL67 and DL69** (0.165.0, [as built](#slice-j3-as-built-radio-framework-01650-3-dec-2026)),
**DL70 and DL71** (0.168.0, [as built](#slice-j4-as-built-radio-framework-01680-3-dec-2026)),
**DL72 to DL74** (0.171.0, [as built](#slice-j5-as-built-radio-framework-01710-3-dec-2026)),
**and DL77** (0.176.0, [as built](#the-research-net-as-built-radio-framework-01760-3-dec-2026)); the rest is a proposal. The reasoning, the figures and what was read are in
[its section](#joint-research-with-friendly-towns). Two more marks are used in this group: **[G]** read from the game's own code for this
record (build 1.7.9805), **[RC]** read from Research Commission's code and summarised in our words.

| # | Row | Reads → changes | Lets · Stops · Changes · Who else notices | Kind and cost | Risk and lean |
| --- | --- | --- | --- | --- | --- |
| DL58 | **A joint project with a town's researcher.** At a station's mail window the player picks a project the colony could start now and a friendly town that knows its field; one researcher there takes it up | The game's research list [G], the faction's tech level and goodwill, the town's kit [C: `SettlementRadios`] → a joint project, saved | **Lets** research go faster with a friend's help. **Stops** nothing. **Changes** which towns are worth keeping friendly and in reach. **Notices**: the faction, the research tab, the researcher | C#. The list is built when the window opens | None. **Take**, first |
| DL59 | **A round is two pieces of mail.** Working papers go up, the town works on them for some hours or a day and a half, worked notes come down. A new kind of mail [C: `SatelliteMailDef` and its worker], its size following the bench work it carries | A round's bench work → sizes each way → the mail's own passes, links and channels | **Lets** a slow or broken link still carry the work, later. **Stops** nothing: a lost link delays a round and loses none of it (DL3). **Changes** when the big transfer is started. **Notices**: the mail window, the channels, a satellite's memory | XML and a worker in C#. Mail's own cost, nothing new a tick | None. **Take** |
| DL60 | **Worked notes give points for a share of the bench work sent** [O: by card]. A researcher reads the notes in at a bench; the project gains points [G: the game's own `AddProgress`] | The bench work a round carried, the town's share [authored] → progress on that project | **Lets** a project finish on about two-thirds of the bench work. **Stops** the town doing most of it: its points never pass a set share of the project. **Changes**: a researcher's hour goes on reading notes in. **Notices**: the research tab; the game's own finished-research window when the notes complete it | C#, once a round | None. **Take** |
| DL61 | **Bench work is measured, never claimed.** A round carries the smaller of two figures: what the project gained, and what the colony's people researched in that time [G: each person's research record], less anything a town gave | Two readings when a round is sent | **Stops** an empty round, and stops progress that came from elsewhere (a techprint, research bought by another mod, the town's own notes) being sent as work | C#, two sums a round | None. **Take**: this is what makes it safe |
| DL62 | **Any mod's research, by the game's own test.** A project can be worked on jointly when the game says it can be started now [G: `CanStartNow`], it has a bench cost and no knowledge category, and a powered bench of the colony's can research it [G: `CanBeResearchedAt`]. Asked when listed, when a round is sent and when notes are read in [RC: it checks again when it pays] | The game's own answers → the list | **Lets** another player's mods be handled with no work of ours. **Stops** joint work on anything the game would refuse: unmet techprints, a study not done, knowledge projects | C#. A few checks a project, only while the window is open | Low: a mod that earns research some other way may be listed and never gather work. **Take** |
| DL63 | **A field for every project, from what it unlocks.** Plants, medicine, arms, power, making, clothing and more, read from the kinds of thing a project unlocks [G: `UnlockedDefs`]; its tab's name where that says nothing; "general" otherwise. The tests are a Def of ours, so a modder adds a field in XML | A project's unlocks → its field, kept once worked out | **Lets** a town be good at something. **Notices**: letters, the paper's picture, the town's ask | XML and C#. Once a project, when first asked; never saved | None. **Take**, with DL64 |
| DL64 | **A town's fields and this season's interest, from a seed.** Two or three fields a town, from its own number and the world's seed, weighted by its tech level and the land it stands on; one of them is what it works on this quadrum | A seed → fields; the date → the interest | **Lets** the player learn which town to ask about what. **Changes**: a match gives a larger share. **Notices**: the world map's town pane, the news [C: built] | C#, worked out when shown; nothing saved | None. **Take** |
| DL65 | **One named researcher a town, who remembers you** [O: by card]. A name from the faction's own names, a field, a manner, a callsign and a signature [C: as QSL operators have]. Work carried together builds trust, kept across projects | A seed, and a few saved numbers a town → the share, the letters' tone | **Lets** a friendship form with a person, not a faction. **Changes**: going back to the same town pays. **Notices**: the colonist who did most of the bench work, who is named with them | C#, saved: a few numbers a town worked with | None. **Take** |
| DL66 | **Letters written from what happened.** Each reply's note is put together by the game's grammar [G; RC uses it for names] from rule packs in XML, fed real facts: the project, a thing it unlocks, the colonist's name, the link it came by, how long it took, the weather, how well they know you | Facts of the round, a saved seed → a letter that reads the same each time | **Lets** every exchange read as its own. **Notices**: the mail window's list of letters | XML and C#, once a reply | None. **Take** |
| DL67 | **The town's ask** [O: all four kinds, by card]. Each reply asks for something the colony can make: bench hours on the town's own problem; its observations (a weather log, a radar picture, HF soundings, a picture of a named thing); a few samples by road. Kinds are Defs, each saying what counts, how big it is and which fields it suits | What the colony has and does → an upload, or a load for a carrier | **Lets** the colony pay in work and airtime, never in silver. **Stops** the next round until the ask is met or let go. **Changes** what a weather station or a radar is worth, and gives supply runs an errand. **Notices**: the faction | XML and C#, when a reply arrives | None. **Take**: bench hours first |
| DL68 | **Papers through a project's run** [O]. A few a project, each made from a seed as a QSL card is: a title, both names, a short summary and a drawn figure, on the stock its tech level uses [C: QSL stock]. Each is a thing of the game's book class, so it stands on a bookshelf [G: a bookcase holds books]. Read, it gives what a book gives, and once ever a small start to the next project in its field [O: by card] | The project, its stage, the two authors, a seed → a printed paper | **Lets** the colony keep, shelve and read what it did with whom. **Stops** nothing. **Changes**: a library fills with the colony's own work. **Notices**: the colonist named on it; readers; later letters that mention it | XML and C#. Drawn only while open; the start is given once, when a paper is first read through | Low: a paper burnt or stolen is lost. **Take**, in slice J2 |
| DL69 | **The town gains too, where it shows** [O: by card]. After a joint project in medicine the town's doctor by radio is better; in making, its mechanic [C: both built] | The project's field → a town's helper | **Lets** the player see the other side gain. **Notices**: every later call for that town's help | C#, read when help is asked | None. **Take**, in slice J3 |
| DL70 | **Towns with no radio: a visitor relays home** [O: by card]. Tribes and medieval towns keep none [D: `PhobosRadio_KitNone`]. A colonist visiting such a town sits with its elder and relays home over the convoy's own radio [C: convoys' calls are built] | A convoy at a friendly town, in touch with home → rounds by voice, in the fields that town knows | **Lets** every friendly faction take part. **Stops** nothing. **Changes** why a colonist goes visiting. **Notices**: the town, the convoy's radio | C#, with convoys' calls | Low. **Take**, in slice J4 |
| DL71 | **A round by carrier.** The papers in a storage case, by truck, caravan or drop pod (DL51), where the link is slow. The window says which is quicker ([F10](#what-it-found)) | A round's size, the link's speed, the road → a choice | **Lets** a colony with a poor link still work with a town. **Notices**: whoever robs the caravan | With DL51 | Moderate, as DL51. **Later** |
| DL72 | **A town writes first.** Its researcher asks for help with the town's own work: bench hours and an ask. In return trust, and a better share next time, never points to keep. A town below a project's level may ask to be taught something the colony has finished (DL42) | The town's interest, goodwill → a letter the player may take up | **Lets** the colony be the one that helps. **Changes** who starts things. **Notices**: the faction | C#, a roll now and then | None. **Built** (0.171.0, [as built](#slice-j5-as-built-radio-framework-01710-3-dec-2026)) |
| DL73 | **Going quiet: the file closes, and a little is lost** [O: by card]. A colony that leaves a round or an ask unanswered for long is warned, then finds the joint project closed | Days with no answer → a warning, then the project closed, a little trust and a little goodwill lost | **Stops** a town being kept waiting for nothing. **Notices**: the researcher, the faction | C#, looked at once an hour | Low: seen coming, small. Its own setting, on. **Built** (0.171.0, [as built](#slice-j5-as-built-radio-framework-01710-3-dec-2026)) |
| DL74 | **A reply can disagree.** Now and then the notes say the two sets of figures do not agree. The player may have the work run again (bench hours, a larger share next round) or let it stand | A roll from the round's seed → a small choice in the letter | **Lets** the letters carry a decision now and then. **Notices**: the researcher | C#, in the reply | None. **Built** (0.171.0, [as built](#slice-j5-as-built-radio-framework-01710-3-dec-2026)). **Who was right** was a coin flip until 0.582.0; now it is whose bench work was more and better, with both sides' figures told ([RW8](../mail-and-data/research-letters-and-payback.md#as-built)) |
| DL75 | **Experiments one site cannot do.** Sounding the HF path between two stations gives a better forecast of openings to that town [C: the HF forecast is built]. Two direction-finders place a hidden transmitter (DL36). Two dishes far apart listen more sharply (DL37) | Two stations' readings → a result that is not research points | **Lets** joint work give something neither side could make. **Notices**: the HF board, the world map | C#, each its own piece | None. **Record only** for now |
| DL76 | **Review before the last step.** A project nearly done is sent to be checked. It costs a round; a checked project gives the next one in its field a small start [authored] | A finished round → a mark on the field | **Lets** care be worth something. **Changes**: finishing at once or finishing checked | C# | None. **Later** |
| DL77 | **The research net.** A weekly round on the air where towns say what they are working on [C: nets and schedules are built]. Listening is enough (DL5) | The towns in reach → this season's interests, heard | **Lets** the player find a partner by ear. **Notices**: anyone listening | C#, once a week | None. **Built** in 0.176.0 ([as built](#the-research-net-as-built-radio-framework-01760-3-dec-2026)) |
| DL78 | **A season away.** With enough trust a town sends a student to work at the colony's benches for a season, or takes one of the colony's | Trust → a guest, or a colonist away [G: the game's own guests and quests, not read] | **Lets** the friendship reach the map. **Notices**: the colony | C#, quests | Moderate: a colonist away can be lost. **Record only** |
| DL79 | **Rounds overheard.** Papers sent in the clear on VHF or HF can be heard by a hostile faction in reach (DL38); a dish's beam and a satellite's are far harder to hear (DL31) | Who is in reach of the link → what they learn | **Changes** which link carries research. **Notices**: hostile factions | C# | **High** if they act on it: **off** by default. **Record only**, with electronic warfare |
| DL80 | **Research Commission, side by side: left alone** [O: by card]. That mod sells research for silver and pays for research done; this is neither, and needs nothing from it. Its uploads and downloads (a fixed time of its own [RC]) could have taken our link's real time; the owner chose no tie-in | Nothing | **Notices**: nothing, by choice | None | None. **Not built** |
| DL81 | **A folder for papers** [O: the owner's own idea]. Several papers are put together in one folder of ours, which takes one place on a shelf. The papers stay whole inside it and come out again. It needs no materials: it is there when papers are put together from a button. Papers on one shelf or in one pile go in at once; papers further apart are fetched by a colonist first [O: by card]. Ours only: Research Papers' own papers are not taken [O: by card] | Papers picked → one folder holding them; a folder emptied is gone | **Lets** a shelf hold a long game's papers. **Stops** nothing. **Changes** how a library is kept. **Notices**: whoever reads from the folder | XML and C#: a thing of the book class with a store of its own inside [inferred from G; not built] | Low: a folder lost is all its papers lost. **Take**, with DL68 |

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
  horizons of 20.2 and 26.1 km ([relays](../radio/radio-advice-and-relays.md#relays)' record); 176.4 dB to the geostationary satellite on UHF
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
| 6 | **The backbone's other loads**: satellite mail taken down at a far ground station, and far vehicles' pictures | DL20, DL24, DL26 | **Part 1, the far ground station, built** in 0.179.0 ([as built](#slice-6-part-1-as-built-radio-framework-01790-4-dec-2026)). **Part 2, far vehicles' pictures, built** in 0.180.0 ([as built](#slice-6-part-2-as-built-radio-framework-01800-4-dec-2026)) |
| 7 | **The hard-core mode for what the radio already does** | [below](#the-hard-core-mode) | **Part 1, pictures, built** in 0.173.0 ([as built](#slice-7-part-1-as-built-radio-framework-01730-3-dec-2026)). **Part 2, speeds through relay chains, built** in 0.174.0 ([as built](#slice-7-part-2-as-built-radio-framework-01740-3-dec-2026)). **Part 3, voice calls and advice, built** in 0.177.0 ([as built](#slice-7-part-3-as-built-radio-framework-01770-3-dec-2026)) |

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
  anything is built. **Sources found and built in 0.177.0** ([as built](#slice-7-part-3-as-built-radio-framework-01770-3-dec-2026)).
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
| Timed, not tested | A picture swap took a fixed 625 ticks; `RadioSstv` spoils the picture by the margin. Since 0.173.0 that is slow-scan alone ([as built](#slice-7-part-1-as-built-radio-framework-01730-3-dec-2026)) |

**A gap to close first:** `RadioData.Of` gives a speed for one direct link. A chain through relays carries only its worst hop's margin, so nothing
that goes through a relay has a speed yet. Slice 4 needs each hop's speed for the backbone, and slice 7 uses the same. **Closed for the radar picture alone** in
0.173.0: `RelayNodes.CarriedBps` gives a chain already found the speed of its slowest hop. **Closed for data in 0.174.0**: `DataWays.Between` finds the fastest way
through relays that send data on ([as built](#slice-7-part-2-as-built-radio-framework-01740-3-dec-2026)).

## What your own colonies send each other

The owner's card of 3 Dec 2026 chose all four [O]. **Each limit is the agent's** [A], as the card put it, to be balanced in play. **All four are built**
([slice 5](#slice-5-as-built-radio-framework-01530-3-dec-2026)), which says where the build differs.

| What | What it does | What stops free goods |
| --- | --- | --- |
| **A copy of a book** | One home scans a book it owns; another prints it | Uses up paper or cloth where it is printed; one quality lower; a copy is never scanned again, and never sells for more than its materials |
| **A recorded lesson** | A skilled colonist spends hours recording; others elsewhere watch it and gain skill | Only up to a level below the teacher's; each person learns from a lesson once |
| **Worked drawings** | A crafter who made a masterwork sends the drawings; a crafter at the other home has a better chance of good quality on one such piece | Used up by that one piece |
| **Letters and pictures** | Colonists in two homes write and swap views, for mood and the album | No goods in it |

## Joint research with friendly towns

**Recorded 3 Dec 2026 on the owner's word. Slices J1** ([as built](#slice-j1-as-built-radio-framework-01600-3-dec-2026)), **J2**
([as built](#slice-j2-as-built-radio-framework-01610-3-dec-2026)), **J3** ([as built](#slice-j3-as-built-radio-framework-01650-3-dec-2026)) **and J4** ([as built](#slice-j4-as-built-radio-framework-01680-3-dec-2026)) **are built; the rest is a proposal.** The rows are
[group I](#group-i-joint-research-with-friendly-towns); the cards and the owner's answers are
[below](#the-cards-on-joint-research).

**The owner, 3 Dec 2026** [O]: "What if you could collaborate on research with friendly factions over an (intermittent) radio link? I thought
about maybe exchanging research for likewise research, with some kind of mark-up, but you can still cheese it even then. Plus what's the fun in
that? [...] It should still at least come at the benefit where you achieved what you wanted to research, faster in the end, and the other party
was satisfied in some manner too, so both parties leave happy. Oh, and this should absolutely rely on our new mailing, data, download,
uploading, etc. systems that are taking place."

**And after the agent's first answer** [O]: "this should be something that's highly personalized both where possible and appropriate because
not only do other players love such things, but I happen to be a player myself!"; "this should be genericized where possible too, so for mods
and their research we haven't accounted for, they'll just simply be accounted for (as much as reasonably possible) when another player and
their unique list of said mods loads a game with our code. We can perhaps even take inspiration from, "Research Commission", for this because
they seem to do it quite well. Lastly, we should perhaps procedurally generate things where appropriate too as that has worked out really well
for our QSL cards and added excellent depth and character just where it needs to be".

### Joint research: read this first

- **Nothing is traded** [A]. A project may one day end in a thing given, never bought (a culture, a key or a pattern: the owner, 24 Dec 2026,
  card `fc-culture-result` of [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md); design only). No research is bought or sold, for silver, goodwill or other research. A town does part of the work on a project
  the colony is researching itself, and is paid in things only that colony can make. So there is no price to work round.
  **Work may be paid for; research is still never sold** [O, card 2 of 29 Dec 2026, [research, letters and payback](../mail-and-data/research-letters-and-payback.md#the-owners-answers-29-dec-2026)]: a town
  may commission bench work on its own problem and pay in goods and favours, never silver (RW15). Design only: nothing here is built.
- **The gain is a share of the colony's own bench work.** With nobody at a bench there is nothing to send, and nothing comes back.
- **A round is mail** [C: built]. It uses the mail window, the satellites, the microwave links, the channels and the speeds that exist. A faster
  link gives more rounds in a season; a lost link delays a round and loses none of it.
- **Tribes and medieval towns keep no radio** [D: `PhobosRadio_KitNone`], so they cannot take a round by mail. Row DL70 is their way in, built in 0.168.0 ([as built](#slice-j4-as-built-radio-framework-01680-3-dec-2026)).
- **Research Papers is on the owner's list** and already makes a paper for each finished project, which can be lost and the research with it
  [its own description, read; its code not read]. Ours are named as joint papers and hold no research: losing one loses only the paper.
- **Research Commission's code was read for this** (its version 1022, by Marukun, on the owner's list). What it taught is
  [below](#what-research-commission-taught); none of its code, words or figures is used.
- **Every figure here is authored** [A], to be balanced in play.

### How a joint project runs

```mermaid
sequenceDiagram
    participant B as The colony's bench
    participant S as The colony's station
    participant T as The town's researcher
    B->>S: Bench work done since the last round
    S->>T: Working papers go up (mail: a satellite, a link, or a carrier)
    Note over T: Eight hours to a day and a half of work
    T->>S: Worked notes come down, with a letter and an ask
    S->>B: A researcher reads the notes in: the project gains points
    S->>T: The ask is answered (bench hours, a log, a picture, samples)
    Note over B,T: The next round may start. When the project is done: the joint paper
```

1. **Start.** At the mail window: a project from the list (DL62), and a town whose researcher knows its field. One town a project; one project
   a researcher.
2. **Work.** The colony researches the project as it always does.
3. **Send a round.** Once enough bench work has gathered, the papers go up as mail.
4. **Wait.** The town works on them. The colony keeps researching meanwhile; that work goes in the next round. Work left over when a project ends goes
   in the next round on a project in the same field.
5. **Read the notes in.** The reply waits at the station. A researcher spends half an hour with it at a bench, and the project gains its
   points. If the project is finished already, the points wait for the next one in its field.
6. **Answer the ask.** The next round to that town waits until the ask is met, or the player lets the project go.
7. **Papers along the way.** One about a third of the way through, one about two-thirds, one at the end ([below](#papers-and-the-folder)).
8. **Finish.** The last paper, and what the researcher now thinks of the colony.

### Joint research: the figures, all authored

| What | Figure [A] | Why |
| --- | --- | --- |
| The town's share | 0.4 of the bench work a round carried; 0.15 more where the project's field is one of the town's; 0.05 more for this season's interest; up to 0.15 more with trust. So 0.4 to 0.75 | At 0.5 a project is done on two-thirds of the bench work: a third faster, and still mostly the colony's own |
| The most a town does | 40% of a project's cost, over all rounds and papers' starts. **New ways of helping a project would be extra, above this** [O, card `rw-outside-help`, 29 Dec 2026, [research, letters and payback](../mail-and-data/research-letters-and-payback.md#four-rules-the-record-rests-on)]: design only, and this figure is unchanged | The bench always does more than half |
| The least a round carries | A tenth of the project's cost | At most about seven rounds a project: enough letters to know someone, few enough to read |
| A round's size | 50 kB for each point of bench work, each way; never under 1 MB (first written as 20 kB) | A 1,000-point project is the table's 50 MB. At 20 kB every link did equally well |
| The most a round holds | 64 MB, a mail satellite's memory [C]; by a visitor's voice, 400 points | 1,280 points; a bigger round goes in two, by microwave, or by carrier. Without its own limit a voice out-carried the data modem |
| The town's time | Eight hours to a day and a half, by the round's part of the project (first written as one to three days) | Many of the game's projects take a colony less than three days |
| Reading notes in | Half an hour at a bench (first written as an hour) | The reply costs the researcher something |
| An ask met with bench hours | 15% of the hours the reply saved (first written as four hours, whatever the round) | An ask can never cost more than the help was worth |
| Late notes and work left over | Kept for the next project in the same field | Nothing sent is wasted |
| Trust | Grows with the bench work carried together, to its most after about three whole projects; kept across projects | Counting work, never rounds, so many small rounds earn nothing extra |

**The shares are of the project's own cost**, never a number of points, so a list with 500 research projects from fifty mods needs no tuning of them
[A]. **The times are not**: how fast a colony researches decides how many rounds fit, which is what [the mock-up](#the-joint-research-mock-up) showed. Research Commission meets the same problem another way: it weighs modded research against the game's own before it
sizes anything [RC].

### Why it cannot be worked round

| The attempt | What stops it |
| --- | --- |
| Buy research, sell it on, round a ring of factions | Nothing that can be handed on is ever made |
| Be paid for bench work that was never done (RW15 of [research, letters and payback](../mail-and-data/research-letters-and-payback.md), design only) | The pay is for bench hours measured (DL61), and its last part waits until the town's own hall makes the thing |
| Send empty papers | A round's size, and so its reply, is the bench work measured (DL61) |
| Count progress from somewhere else as bench work: a techprint, research another mod sold, the town's own notes | The round takes the smaller of what the project gained and what the colony's people researched [G: each person's research record], less what towns gave |
| Many towns on one project | One town a project |
| One town on many projects | One project a researcher |
| Farm trust with tiny projects | Trust counts bench work carried, in shares of a project |
| Take the notes and skip the ask | The next round waits on the ask |
| Sell the notes or the papers | Notes are data and never a thing; a printed paper is worth less than what it is printed on |
| Read one paper again and again, or copy it, for its small start | A paper gives its start once, whoever reads it, and says so afterwards. The copier takes only the game's plain books [C: `BookCopy.CanCopy`], so never a paper |
| Send a paper's start back to a town as bench work | It counts as given, as a town's points do, so DL61 takes it off |
| Have the notes finish a chain of projects | The game's `AddProgress` only, on a project the game says can be started now. Never its `FinishProject`, which finishes unfinished earlier projects too [G] |

### Any mod's research

The owner's rule: research from mods nobody has looked at is handled as far as reasonably possible. **So nothing here names a mod or a project.**

- **Which projects.** The game's own answers [G], asked again each time they matter (DL62). They already hold every gate a mod sets through the
  game's fields: earlier projects, techprints, a required bench and its attachments, a study, a mechanitor, a gravship inspected. Knowledge
  projects (Anomaly's, and those of Dead Man's Switch on the owner's list) have no bench cost, so they never appear.
- **Which field.** Read from what a project unlocks (DL63): a new mod's weapons project is "arms" because it unlocks weapons, with no entry
  of ours. The tests are XML, so a modder corrects or adds one.
- **Which town knows it.** The faction's tech level at or above the project's, as Research Commission does [RC]; and the town's fields (DL64).
- **Adding points.** Through the game's own call, so whatever watches research progress sees it happen.
- **A project whose mod is removed.** Its joint project closes when the save loads, with one line saying so. Nothing is lost: nothing was paid.
- **A setting for each kind of ask** is not needed: an ask is offered only where the colony has what it takes (a radar, a weather log, a bench).

**Limits, stated** [inferred, none tested]:

- A mod that earns research in some way other than a bench (Vanilla Gravship Expanded's gravtech, which Research Commission leaves out by name
  [RC]) may be listed and never gather bench work. Harmless, and the list should say why a project has nothing to send.
- A mod that replaces how bench work is counted (Research Reinvented; not on the owner's list, not read) may not write each person's research
  record. Then DL61 falls back to the project's own gain, less what towns gave.
- Semi Random Research (on the owner's list, not read) limits which project may be chosen. Joint work counts only work really done at a bench,
  so it cannot get round that mod's limit.
- A mod that acts when a project finishes acts as it always does when the notes complete one. Dead Man's Switch takes goodwill for some of its
  projects [XML read earlier]; those are knowledge projects and never listed.

### What Research Commission taught

[Research Commission](https://steamcommunity.com/sharedfiles/filedetails/?id=3822832387) is Marukun's mod: a faction pays silver for research
the colony does on a project the mod makes up, and sells real unfinished projects for silver. Read on 3 Dec 2026 from the build on the owner's
PC (version 1022), by a helper, and summarised here in our own words. Its author has not seen or endorsed this design.

| What it does [RC] | What we take from it [A] |
| --- | --- |
| It chooses projects by the game's own tests, and leaves out whole kinds by their fields: knowledge projects, techprints, a study, a gravship inspection | The same, with fewer exclusions: the game's "can be started now" already holds most of them (DL62) |
| It checks a project again at the moment it pays, not only when it offers | The same, at sending and at reading in |
| It adds progress only through the game's own calls, and only buys what could be started now, because finishing a project finishes those before it | `AddProgress` only (DL60) |
| It never lets a real project be sold, and buys at three times what it pays | No spread is needed where nothing is traded |
| A faction's tech level decides what it can sell. Beyond that a faction has no character: every choice is a plain roll | Tech level too; then a seed for each town, so a town is someone (DL64, DL65) |
| Its names and lines come from the game's grammar, with word lists and a memory against repeats | The same means for letters and paper titles (DL66, DL68) |
| It makes research projects while the game runs, and needs a layer of fixes for five other research mods because of it | We make none, so we need none of that layer |
| When a project's mod is gone, a download of it vanishes with the silver paid | Close with nothing lost |
| Its uploads and downloads take a fixed short time | Where both mods are on, they could take our link's real time (DL80) |

### Personal, and made from a seed

The QSL cards showed how far a seed goes [C: `QslRule`, `QslArtRule`]: the same place always gives the same card, and nothing is stored but the
seed. The same here. **All words live in XML** (rule packs and Defs), as the rule for creative content asks, so writers and players can add to
them.

| Made from a seed | From what | Where it shows |
| --- | --- | --- |
| **The researcher** | The town's number and the world's seed: a name from the faction's own names, a field, a manner (brisk, careful, talkative, dry), a callsign and a signature [C: as QSL operators have] | The mail window, every letter, the paper |
| **A town's fields** | The same seed, weighted by tech level and the land: a desert town, a cold one, one on the coast | The town's pane; the share (DL64) |
| **This season's interest** | The seed and the quadrum | The news, the research net (DL77), the share |
| **A letter** | The round's own seed and its facts: the project, a thing it unlocks, the colonist's name, the link it came by, how long it took, the weather at each end, how well they know each other, whether the colony was late | The mail window's letters |
| **A paper's title and summary** | The project's own name, how far along it is, the field's words, both authors | The paper, on a shelf or open |
| **A paper's figure** | A drawn chart from the seed: a curve with its points, bars, or a scatter, by field; on the stock its tech level uses [C: hide, parchment, card, glossy] | The paper, drawn only while open |
| **The ask** | The town's fields and what the colony has | The reply |

**What is the colony's own in it:** the colonist who did most of the bench work is named in every letter and on the paper; the home's name; its
link, its weather, its lateness. **What grows:** trust with that one researcher, their tone as it grows, and in time a radio friend for that
colonist [C: radio friends are built; whether they need a pawn for the far end is not read].

### The joint research mock-up

- **Where:** <https://claude.ai/artifact/8mXSoMjoaGcFrM8dD1AsMY>, a private page only the owner can open, made 3 Dec 2026 on the owner's card. Its source is
  not in this repository; this section holds what it showed.
- **What it runs:** the rules above, an hour at a time, over a field's projects one after another with one town. It also makes the towns,
  researchers, letters and papers from seeds, and has the shelf and folder to try.
- **Real in it:** 0.00825 research points a tick of work [G: `ResearchPointsPerWorkTick`], which is 20.6 an hour; 28 of the game's projects and their costs
  [D, the game's]; what a pass carries ([F3](#what-it-found), [F6](#what-it-found)); callsigns' and signatures' rules [C].
- **Invented in it:** every town, person and word; every figure in the table above; an eight-hour bench day; half of the asks met at the bench; and no order
  between projects.
- **Checked outside the browser:** 900 runs (four bench speeds, five links, three shares, three mixes of asks, five lists of projects). In all of them the
  points added up, no town passed its 40%, no more was sent than was worked, and none was slower than the colony alone by more than four hours. Every
  letter and paper of 360 towns was put together with no gap in it. The page's buttons were pressed by a script in a browser. **None of this is a test in the game.**

| | Finding | What follows |
| --- | --- | --- |
| J-F1 | **The figures first written down failed the owner's one condition, "faster in the end".** At normal research speed and a share of 0.55, a 600-point project took 22% longer than alone; microelectronics (3,000) was 11% faster; at three times the speed most lists gained nothing or lost a little | Corrected in the table above. The causes: an ask's fixed four hours cost more than a small round gave; the town's days outlasted the project; late notes were lost |
| J-F2 | **Corrected, a list of projects is done 26 to 31% sooner** at normal speed on the data modem, and by up to about a third with a trusted friend in the right field. A 600-point project alone gains 6% | A partnership pays over several projects in a field, not over one small one. The window should say what a project would gain before it starts |
| J-F3 | **Fast colonies need fast links.** At three times the speed the data modem saves 7 to 13%, the wide one 28% | The link matters, as the owner asked. It did not at 20 kB a point |
| J-F4 | **Losing the link costs little.** Five days without it in a 51-day run cost two days | The broken link the owner asked for works: rounds wait and nothing is lost |
| J-F5 | **Papers fill a shelf at once.** Two lists of four projects make 24 papers, a whole bookshelf | The folder is needed from the start, so it belongs in the same slice as the papers |
| J-F6 | **Two opening lines for each manner and degree of trust are too few**: the same greeting comes back every other letter | About six of each before it is built, and the same for closings. Each is a line of XML |
| J-F7 | **A paper's start is small where projects are small**: 2% of a 500-point project is 10 points | Keep it: it is a pleasant extra. A player is told the figure |

### Papers and the folder

**The owner's** [O]: a few papers through a project's run, made as the QSL cards are, kept on bookshelves, and several put together in a folder
without harm to any of them. **The agent's** [A]: how many, what each holds, and every figure here.

**Built in 0.161.0**; where the building changed what is written here, [its section](#slice-j2-as-built-radio-framework-01610-3-dec-2026) says so.

**The papers.** Three a project: *first findings* at about a third, *the method* at about two-thirds, *results* at the end. Each is printed at
the station as a book copy is [C: an hour at the desk, with the materials fetched].

- **It is of the game's book class** [G: `Book`], so it shelves, shows its spine, is read for recreation, and is found by readers as any book is.
- **The small start** [O: by card]. The first time a paper is read through, the project being researched gains 2% of its cost, if it is in the
  paper's field and is not the paper's own project. With no such project, the start waits for one. So a whole project's papers are worth at most 6%
  of one later project. A paper whose start is spent says so.
- **What is kept:** the project's name, the stage, the authors, the date and a seed. Everything shown is worked out from those, so a paper
  still reads properly when the project's mod is gone.

**Why a folder.** The game's bookcase counts books, not their size [G: `MaximumBooks`], so three papers a project would fill shelves over a long
game.

- **The folder looks possible** [inferred from the game's code; not tried]. A bookcase takes anything of the book class that its settings allow, and
  counts it as one [G]. So the folder is a book of ours with a store of its own inside, and the papers in it are the same things they were.
- **Putting together.** With two or more papers picked, a button puts them in a folder, with no materials. Papers on one shelf or in one pile go in at
  once; papers further apart are fetched by a colonist first [O: by card]. Papers can be added later, and one folder's papers put in another.
- **Taking out.** The folder's window lists its papers, each with a button to open it and one to take it out; one more takes out all. A folder with
  nothing in it is gone.
- **Room:** 24 papers, the number the owner gave for a bookshelf: eight projects' worth.
- **Reading from it.** A reader who takes the folder reads one paper in it, those with a start unspent first. The game's search for something to read
  sees only what stands on a shelf or lies about [G], so without this the papers inside would never be read.
- **Its worth and weight** are its papers' together, and nothing more.
- **If it is destroyed**, its papers go with it. Taking it apart loses none.
- **To read before it is built** [not read]: what happens to things inside a thing on a shelf when the shelf is taken down, when a caravan packs it,
  and when wealth is counted.

**Removing the mod** loses the papers and folders, as it does every thing a mod adds. No research is lost: the points are the game's own.

### What the town asks

**Built in 0.165.0**, but for the last row; where the building changed what is written here, [its section](#slice-j3-as-built-radio-framework-01650-3-dec-2026) says so.

| Kind | What the colony does | Size | Built already? |
| --- | --- | --- | --- |
| Bench hours | A researcher works some hours on the town's own problem, for nothing of the colony's own | Small | Since J1; since J5 also to run the colony's own work again, or to write up a lesson |
| A weather log | The home's weather over some days | Middling | The weather net is [C] |
| A radar picture | Where a radar stands | Middling | The radar picture is [C] |
| HF soundings | The bands logged over some days | Small | Beacons and the forecast are [C] |
| A picture of a named thing | A still picture, by slow scan or as data | 30 kB | Slow scan is [C] |
| Samples | A few of something the colony grows or digs, by truck, caravan or pod | A load | Supply runs are [C] |
| A patient's notes, a crop's figures | With D'thorga Medical and D'thorga Farming | Small | Later: among the new asks of [RW1](../mail-and-data/research-letters-and-payback.md) (29 Dec 2026, design only) |

An ask is a Def (what counts, its size, the fields it suits), so a modder adds a kind in XML.

### Joint research: where it would cost

Stated before anything is built, as the radio's rules ask; **nothing is measured**.

| Work | How often | Cost |
| --- | --- | --- |
| The list of projects and towns | Only while the mail window is open | The game's own tests for each project not finished |
| A project's field | Once a project, when first asked; kept, never saved | A walk over what it unlocks |
| A round | When sent, and when its notes are read in | Two sums and one call to the game |
| Rounds in flight | Mail's own look, once in 250 ticks [C] | As mail today |
| A letter | Once, when a reply arrives | One run of the game's grammar |
| Going quiet | Once a game hour, as the rest of a joint project is | A few numbers a joint project |
| A paper's figure, and a folder's list | Only while its window is open | A small drawing |

**Saved:** each joint project (its project, town, rounds, the bench work counted so far, the points given, its ask and its seeds) and, for each
town worked with, trust and the papers written. Fields, researchers, letters and figures are worked out again from their seeds.

### Joint research: risks and settings

Graded as `external/phobos-modkit/rules/designs.md` asks; each grade is the agent's proposal.

| Behaviour | What can be lost | Grade | Setting |
| --- | --- | --- | --- |
| Joint projects, rounds, letters, papers | Nothing: time on the air | None | One switch for the whole part |
| A round aboard a satellite that dies, or in a case lost on the road | That round's papers; the bench work stays, and is sent again | Low | The built "Satellites age"; none for a case, which only the player sends |
| Going quiet (DL73, built) | The joint project, a quarter of a project's trust and 3 goodwill, seen coming 10 days before | Low | Its own, on |
| A colonist away for a season (DL78) | A person | **High** | **Off**; record only |
| Rounds overheard (DL79) | Whatever a hostile faction does with it | **High** | **Off**; record only |

### Joint research: where the code would go (agent's default)

- **Game-free rules** in D'thorga Framework's `Rules/`, with tests: the share, the cap, trust, and a round's size from its work. They name no
  game.
- **In the radio:** a kind of mail and its worker beside the three there are; a service beside `SatelliteMail` holding the joint projects;
  Defs for fields, manners and asks; rule packs for the words; an album beside the QSL album's.
- **No Harmony is needed for the core** [inferred]: the game's research record and its own calls are enough.
- **It leans on no relay of its own.** Mail's satellites and links carry the rounds, and a visiting colonist's call home (DL70) is an ordinary
  call, carried by [relays](../radio/radio-advice-and-relays.md#relays) as every call is.
- **For another game** (the shared rule): the rules above, and a person made from a seed, name no game. A next game would need its own list of
  what can be researched, and its own names.

### Joint research: an order of slices (agent's lean)

Each waits for the owner's word. **J1 to J5 are built** ("Go ahead with the first slice", then four times "Go ahead with the next slice", 3 Dec 2026 [O]).

| Slice | What | Rows |
| --- | --- | --- |
| J1 | A joint project by mail with one named researcher: rounds, measured bench work, points, letters, bench hours as the one ask | DL58 to DL62, DL65, DL66 |
| J2 | Fields, a town's interests, the papers and the folder | DL63, DL64, DL68, DL81 |
| J3 | The other asks, and the town's gain | DL67, DL69 |
| J4 | Towns with no radio, and rounds by carrier | DL70, DL71 |
| J5 | A town writes first; going quiet; a reply can disagree | DL72 to DL74 |
| The research net | Built in 0.176.0, on the owner's "Go ahead with the weekly research net" (3 Dec 2026) | DL77 |
| Later | The rest, as the owner picks. **On a list since 29 Dec 2026**: `config/designs/rw.json` of [research, letters and payback](../mail-and-data/research-letters-and-payback.md) holds DL75, DL76, DL78, DL79 and DL86 as slices, none with a go | DL75, DL76, DL78 to DL80 |

### Real radio, for joint work

Scientists and amateurs did work this way. **Neither page below was opened**: both lines are from a search's summaries on 3 Dec 2026, so they
are **[unverified]** and no figure rests on them.

- The International Geophysical Year ran from July 1957 to December 1958, with stations in many countries pooling what each could measure.
- The ARRL gathered amateurs' reports of VHF propagation for it, under a contract with the United States Air Force, as
  [an ARRL editorial by David Sumner](https://www.arrl.org/news/it-seems-to-us-technology-and-science-a-two-way-street) is summarised as saying;
  [a review by Nathaniel Frissell and others](https://www.frontiersin.org/articles/10.3389/fspas.2023.1184171) (Frontiers in Astronomy and
  Space Sciences, 2023) is summarised as covering amateur radio's part in that year.

### The cards on joint research

3 Dec 2026, three rounds. Every option as offered; the agent's lean in bold.

| Card | Options offered | Chosen [O] |
| --- | --- | --- |
| What should the town's reply give? | **Points on the project** (worth about half the bench work sent, when a researcher reads the notes in); a faster bench for some days, with no points; both, each smaller | **Points on the project** |
| What should the town get? (several) | **Your observations** (weather logs, radar pictures, HF soundings, pictures); **bench hours** on the town's own problem; a gain you can see there (its doctor or mechanic by radio is better); samples by road | **All four** |
| How personal should the town's researcher be? | **One named researcher** who remembers you; several a town, each with a field; names only | **One named researcher**, and in their own words: "a few research papers are procedurally generated similarly to the QSL cards throughout the projects' run. They can be stored in bookshelfs", several of them put together in "a singular manilla folder object of our own creation", which "should just 'exist' as well when you choose several papers to non-destructively combine with a gizmo action" |
| How should towns with no radio take part? | **A visitor relays home** over the convoy's own radio; carried notes only; leave them out | **A visitor relays home** |
| What should a paper do when it is read? | **Read as a book** (recreation and a little Intellectual experience); also a small head start for the next project in its field, once a paper; a keepsake only | **Also a small head start**, against the lean |
| How should papers get into the folder? | **At once if together** (on one shelf or in one pile; otherwise a colonist fetches them first); always at once, from anywhere on the map; always a colonist's job | **At once if together** |
| Should the folder hold Research Papers' papers too? | **Both, once its code is read**; ours only; anything a rule in XML calls a paper | **Ours only**, against the lean |
| What if a round or an ask goes unanswered for long? | **The file closes, a little lost** (trust and goodwill; its own setting, on); the file closes, nothing lost; the researcher remembers (trust falls far, and they may refuse for a season) | **The file closes, a little lost** |
| What about Research Commission? | **Leave it alone**; a tie-in, switched off at first, that gives its transfers our link's real time; decide later | **Leave it alone** |
| What comes next for joint research? | **A mock-up page first**; build slice J1; build J1 and J2 together; record only until the data slices are tested | **A mock-up page first** |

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
| A satellite's way across a sky | `src/PhobosFramework/Space/Rules/SkyPass.cs`, `SkyTrack` | Game-free and exact: the planet does not turn, so each pass is the last one a lap later. Where it rises, sets and stands highest come from the place's angle off the orbit's plane; no sampling |
| What a pass carries | `SkyLink` and `SkyFigures`, same file | The link worked out once as if overhead; each moment costs 20 log10 of how much farther it is, and the shift in its signal unless the station tracks it. Summed in steps of at most 10 ticks. Any stretch of time can be asked for, so a pass shorter than a look is never missed |
| Store and forward | `src/PhobosRadio/Physics/MailRule.cs` | Game-free: five stages there and back, whole pieces only, what is across stays across, one link a place and satellite used in turn, and the finish worked out ahead |
| Over a home or a town | `Space/SatelliteSky.cs` | The home's best powered antenna; a town's own set through the small beam it points at the sky. The mail, the passes window and the satellite's panel read the same figures |
| The mail | `Space/SatelliteMail.cs`, `SatelliteMailWorkers.cs`; `SatelliteMailDef`; `Defs/Radio/SatelliteMail.xml` | Letter, picture, scanned book. The satellite that would have the answer home first is chosen by the sum, again once a game hour while a piece waits on the ground |
| What carries it | `PhobosSatellitePayload`: `mailRadio`, `memoryMegabytes`, `relaysCalls` | A mail satellite (64 MB, low orbit, no calls); the geostationary satellite as well (256 MB). Voice satellites carry none (DL18) |
| How it looks | `UI/SkyArc.cs`, `Window_SatellitePasses`, `Window_RadioMail` | The sky over each home by its own daylight, the arc with the satellite moving by the clock, marks running down and up the beam by speed, the speeds beneath with what has gone by filled in |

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

DL22 to DL28 and DL55, calls first. It leans on the [relays](../radio/radio-advice-and-relays.md#relays): a relay mast, a relay post and a home's repeater are what a dish joins, and they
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
- **Since Radio 0.187.0** a dish takes upgrades: a tower, a one-watt radio and, on the large one, a troposcatter set for links past the horizon ([slice 4 of the upgrades](radio-upgrades-review.md#slice-4-as-built-radio-01870)).
- **What a next user of it needs** (slices 5 and 6): `Backbone.Fastest` gives a way between two places and its slowest link's speed; `BackboneLink.CarriesUntil` lights its beams.

## Slice 5, as built (Radio Framework 0.153.0, 3 Dec 2026)

[What your own colonies send each other](#what-your-own-colonies-send-each-other), all four kinds. It leans on no [relay](../radio/radio-advice-and-relays.md#relays) of its own: the microwave
links and the mail satellites carry it.

| Part | Where | As built |
| --- | --- | --- |
| One mail, two kinds of place | `Space/SatelliteMail.cs` | A piece goes to a town or to another home (`otherHome`), in the same list, window, satellites, memories and channels. Both homes' channels are used, each by its own calls |
| One way, and directly | `Physics/MailRule.cs` | `OneWay`: done once it is down. `AdvanceDirect`: a microwave leg is across once it has left. Tests in `MailRuleTests` |
| Microwave first | `SatelliteMail.Way`, `ByMicrowave` | The fastest way by links between the two homes, at its slowest link's slower way. Found or lost on the way, a piece changes over; what had not crossed whole starts again. Its beams carry lights for two looks |
| A copy of a book | `Things/BookCopy.cs` | One Def for every kind: it takes its original's comp figures, so it looks, opens and teaches as that kind does, scaled to the lower quality by the game's own tables. Only plain books (the game's `Book` class exactly), never a quest a book holds |
| A recorded lesson | `Things/RecordedLesson.cs`, `Work/HomeData.cs` | A book with a part of its own: experience in one skill up to the teacher's level less one, ten hours of study a person, counted by teacher, skill and level, so a second copy adds nothing |
| Worked drawings | `Things/WorkedDrawings.cs` | Three Harmony patches: the two places the game finishes a piece say what is being made, and the quality roll is made twice. The game's letter about a masterwork then tells the truth |
| What is made once, and unfinished work | `Services/DeskWork.cs` | Saved keys; a job broken off goes on from where it was |
| Printing | `Services/HomePrinting.cs` | Radio watch work: the materials fetched, an hour at the desk |
| The window | `UI/Window_RadioMail.cs` (its Write and Under way panes since 0.184.0) | Homes above towns; a kind that sends a thing opens the list of what there is; what waits to be printed stands under what is under way |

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
- **Left for later:** data straight between two homes' own VHF or HF stations, with no satellite or dish (DL39, DL48). By VHF and UHF it was [built in 0.174.0](#slice-7-part-2-as-built-radio-framework-01740-3-dec-2026); by HF it waits for DL48.

## Why a satellite cannot be reached (Radio Framework 0.153.1, 3 Dec 2026)

The owner's word, after a geostationary satellite read only "No powered station here can talk to it" over a noisy colony: **say that the machines drown it, and how many dB short** [O].

- **Where:** `Physics/SkyFaultRule.cs` (noise or jamming is blamed only where the link would close without it, and only for the way down), `SkyLink.ShortAt`, `SatelliteSky.WhyNot`, and the
  words in `SatelliteMail.WhyText`. The mail window, the passes window and waiting mail all read it. Tests in `SkyPassTests`.
- **The station named** is the one that comes nearest, at the highest moment of a pass [A]. **Changes nothing about who hears whom.**
- **Cost:** one link budget for each antenna, once a rare tick, only while such a window is open or mail waits on it. Not measured.

## Slice 7, part 1, as built (Radio Framework 0.173.0, 3 Dec 2026)

On the owner's "Go with Slice 7, part 1, please! ^ ^" [O], after the agent cut slice 7 into three parts: **pictures** (rows DL44 to DL46, this one), **speeds through relay chains**, and **voice calls and advice**.
With D'thorga Framework 0.422.0. Test rows 1170 to 1173.

**All of it runs only while How fast a data link runs is As clear as the signal is**, the default. On **In steps** and **One speed** each of the three is exactly as it was.

| What | Before, and by the other two choices | Now | Where |
| --- | --- | --- | --- |
| **Picture swaps** (DL44) | 625 ticks (15 minutes of game time), spoiled by the margin | Between two data modems in touch straight: 240 ticks of talk and two pictures of 30 kB at the link's speed, and clean. On VHF a data modem is at its top, so about 250 ticks, 6 minutes | `PictureRule.SwapTicks`, `RadioSstv.WayOf` |
| **The shared radar picture** (DL45) | Live while linked | A whole picture of 200 kB takes as long as the link takes to carry it. What only a far radar sees is held as it was in the last one | `PictureRule.RefreshTicks`, `RelayNodes.CarriedBps`, `MapComponent_PhobosRadar` (`FarRadarPicture`) |
| **A remote gun's camera** (DL46) | Whole at 15 dB or more, gone below | Whole at 15 dB or more, as before; below that coarse, down to 40% of its speed (about 7.5 dB), then gone. The gun keeps from all to half its accuracy | `PictureRule.Share` and `Aim`, `RadioNet.PictureAim`, `RemoteLink.PictureAim` |

**How often a far radar picture comes**, worked out with the shipped figures:

| The way | Speed | A new picture |
| --- | --- | --- |
| FM on VHF or UHF, clean or better | 9.6 kbit/s, its modem's top | About every 3 minutes |
| FM, only workable | 5 kbit/s | About every 5 |
| Single sideband on HF, clean | 5 kbit/s | About every 5 |
| Single sideband on HF, only workable | 1.2 kbit/s | About every 23 |
| Two data modems, straight, strong | 48 kbit/s | Every half a minute |
| Microwave | Megabits | Live |
| A bounce off something in orbit | Next to nothing | The plots alone, once an hour |

- **Slow-scan keeps its time** [A], and this is not what row DL44 proposed. A slow-scan picture is sent line by line at a fixed pace whatever the signal: a weak one is a noisy picture and not a slower one, which
  the mod already does. So what a speed can change is a picture sent as data, and that is what a pair of data modems now does.
- **The radar link has a modem of its own** [A], tones 2.4 kHz wide, so that a repeater, a relay mast or an HF set passes it as it passes speech. So the radar picture is the one kind of data that voice relays carry.
  It works at any signal two stations could already talk on, so **no link that shared a radar before has stopped**. Its shortfall, 20 dB, is large because nobody answers for a lost piece: each is sent more than once.
- **Where two stations share a data modem and no relay stands between, that is used if it is faster**; so is a way by microwave.
- **Your own radars always win.** Whatever they see is live, and a far picture is only asked about what they do not see. Of two far pictures the newer one is used.
- **A missile or a shell seen only from afar** gives its letter when a far picture first holds it. **A raid** seen only from afar is held, and warned of, one picture's time later: its distance out is cut by how far it has come on
  meanwhile.
- **The scope** has a line for each linked colony with how often its picture comes (its speed in the tip). A contact from an old picture stays where it was, fades to a third over an hour, and says how many minutes old it is.
  On the world map its line goes to where it was.
- **The camera's edge stays inside the orders' edge** [A]: the least share is set so that the picture still goes before the control link does, and a test holds that.
- **A base turret on coax is always sharp**, and a gun set to fire on its own does not look through the picture, so neither is changed.
- **Authored figures** [A], all in `RadioRulesDef` and `Modes.xml`: the 240 ticks of talk; the 200 kB; the radar modem's shortfall and top speed; once an hour for the plots; the camera's 6 dB shortfall, 40% and one half.
- **Simplifications, labelled.** A far picture shows the moment it was begun and arrives at once, so its age runs from nothing to one picture's time; a real one would be one picture older throughout. A radar picture takes none of a
  station's channels, and neither does a swap as data, as before. A radio friend's own picture, sent of their own accord, is always slow-scan. The chain used is the clearest one, which is not always the fastest.
- **Cost, as built.** The radar: one link budget for each hop of the chain already found, once a game hour for each linked colony; the far radars are then asked **less** often than before, once a picture rather than once every 30 ticks,
  and still only while somebody looks. The camera: two logarithms for each camera too weak to be whole, at each of the net's passes; a lookup for each shot. A swap: one look at the link as it starts. **Not measured yet.**
- **Risk** (`designs.md`): low. Warnings from a far radar come minutes later on a good link, and up to an hour later on the worst; the scope shows it coming, better gear shortens it, and the setting turns it off. A remote gun gains reach and
  loses aim at the edge.
- **It leans on relays** ([relays](../radio/radio-advice-and-relays.md#relays)): the radar picture goes through them, and needs nothing new of them.

## Slice 7, part 2, as built (Radio Framework 0.174.0, 3 Dec 2026)

On the owner's "Go with Slice 7, part 2, please! ^ ^" [O]. The agent had put it as "speeds through relay chains, so part 1 works at a distance too". Test rows 1174 to 1177.
Nothing in this section was asked of the owner: **every choice and figure in it is the agent's** [A], for the owner to revise.

| What | Before | Now | Where |
| --- | --- | --- | --- |
| **Relays that send data on** (DL27) | No relay passed data on the air, save the radar picture's tones | A relay mast or post does once a caravan fits a **data relay** there. A home station does with the repeater and a data modem | `DataRelays`, `IDataRelaySite`, `PhobosRadio_DataRelayUnit`, `PhobosRadio_DataRelayPostUnit` |
| **The fastest way for data** | A speed for one straight link only | From a home to another home or a town, over the stations and the relays that send data on | `DataWays.Between`, `DataWayRule` |
| **What the player's homes send each other** (slice 5) | By microwave, or by satellite | Also by data radio, straight or through relays, when that is sooner or there is nothing else | `SatelliteMail.ByRadio` |
| **Picture swaps** (DL44) | As data only straight | As data through such relays too | `RadioSstv.WayOf` |
| **The shared radar picture** (DL45) | Tones at 9.6 kbit/s at most through relays | As data where that is faster, up to 48 kbit/s through relays | `MapComponent_PhobosRadar.SetSpeed` |

**How long things take** at the data modem's top speed of 48 kbit/s, worked out from the shipped sizes: a letter at once; drawings (8 MB) 22 minutes of game time; a book (24 MB) 1.1 hours; a lesson (60 MB) 2.8 hours. At 5 kbit/s the
lesson takes 27 hours.

- **The fastest way need not be the clearest.** A call wants the chain whose worst hop has the most to spare; data wants the one whose slowest hop is fastest, and past a modem's top speed more signal gains nothing. So data has a search of its own:
  `RelayRule.Best`, the same one, over bits a second instead of decibels, with the same three hops [C]. Between equals it takes the fewer hops.
- **Each relay takes a piece in and sends it on afresh**, so hops do not slow each other beyond the slowest. A real relay with one radio would hear and send by turns, and halve the speed [simplification]. A mast's two channels stand for a radio each way.
- **A hop by microwave counts as one**, at its links' speed, so a way may go by dish to a post and by radio from there.
- **A way is worth having from 100 bit/s** [authored]: below that even a letter takes most of an hour. A hop counts for its slower direction, as everything sent is answered for.
- **The data relay costs what a station's data modem does** (15 steel, 2 components, the same research), read from that upgrade's Def, so the two cannot drift apart. It is no item of its own, so it needed no new picture. It is fitted at once, as
  a relay mast is serviced, and cannot be taken off again. It has the narrow modem only: a wide one would win little, as data between places takes one channel.
- **A fitted relay has the same radio with a modem**, a second Def that a test holds to the first. So its link sheets, its reach and its pictures on the world map work as they did, and the sheets now show a speed.
- **Who does not send data on:** a vehicle's repeater kit and a voice satellite, which pass speech alone; a mail satellite, whose memory is its way of doing it.
- **Data takes one channel** at each home, and one piece crosses between two homes at a time. It is served last, as satellite mail is: in the channels the calls leave, or their pauses, at both ends. At a relay it books nothing, and waits while calls hold every
  channel there. On **One speed** no channel is counted, as elsewhere.
- **Radio or satellite:** worked out when a piece is sent, and once a game hour from then on. The radio takes it where it would be across sooner, or where no satellite serves both homes. **What is across stays across** when the radio falls out of touch; a satellite that would
  be sooner even from the start takes it over. Microwave comes before both, as before.
- **All three choices of How fast a data link runs** work between homes, each by its own rule. Swaps and radar pictures follow the signal only on the default, as in part 1.
- **HF carries none of this.** A data modem's channel is four times as wide as HF's. Files by HF are row DL48's.
- **On the world map** a thin green line with lights runs along each hop on the air while something crosses; a microwave hop's own beam lights up. It has the microwave links' setting, whose label and words now say so.
- **Cost, as built.** Nothing without a data modem at both ends. With them, one search kept a game hour for each pair of places: a link sum for each pair among the ends and the relays that send data on (about 15 for four such relays), and again whenever a modem is fitted
  or something on the way fails. While something crosses: each 250 ticks, a lookup, the two stations' channel counts, and each relay's. The line on the map: a few short arcs a hop a frame, only while the world map is shown. **Not measured yet.**
- **Risk** (`designs.md`): low. It gives a way with no satellite to what microwave and satellites already carry, for modems and relays that cost something and stand in the open. Nothing a player has now is slower.
- **It leans on relays** ([relays](../radio/radio-advice-and-relays.md#relays)), and changes nothing for a call.
- **Left for later:** towns' mail and joint research by data radio (built since, [in 0.175.0](#towns-by-data-radio-as-built-radio-framework-01750-3-dec-2026)); files by HF (DL48); satellites passing live data on; far vehicles' cameras (built since, [in 0.180.0](#slice-6-part-2-as-built-radio-framework-01800-4-dec-2026)). Slow-scan
  driving from a convoy keeps its own rule.

## Slice 7, part 3, as built (Radio Framework 0.177.0, 3 Dec 2026)

On the owner's "Go with Slice 7, part 3, please as well! ^ ^" [O]. Test rows 1180 to 1182, and 726 reworded. It is for **As clear as the signal is** alone; the setting's other two choices keep marginal, workable and clean.
That calls may become slower on a poor link is the owner's card, "Follows the link fully" [O]. **The rest of this section is the agent's** [A], for the owner to revise.

**The rule** (`Physics/SpeechRule.cs`) is how people hear speech in noise, and not a speed in bits:

1. What is heard is the share of speech's 30 dB of levels that stands above the noise [S28, equation 29].
2. The chance a single sound is missed is 0.015 to the power of that share [S28, equations 30 and 31].
3. A syllable is three sounds, all of them heard [S28, equation 32].
4. Knowing what is talked about makes a word easier than a syllable: the chance of missing it is the syllable's, to a power [S28, equation 33].

**Three figures fit it to a radio, each from a measurement:**

| Figure | Value | Fitted to |
| --- | --- | --- |
| How much of the full range a radio's channel ever passes | 0.5655 | 90.7% heard rightly in the modified rhyme test over 12.5 kHz analogue FM, no noise in the room [S29, table 5]. The test's six words differ in one sound, so it scores single sounds [inferred] |
| How far below a mode's need the last sound is lost | 16 dB | Two sources agree: 59.0% over a degraded FM channel, at 9.0 dB in 8.0 kHz [S29, tables 2 and 13], gives 16.2; single sideband's 10 dB with peaks 6 dB over the speech [S30, note 18] gives 16 |
| What context does (the power in step 4) | 3.55 | Single sideband at 47 dB over the noise in 1 Hz is "just usable", with 90% of sentences understood [S30, table 1 and note 11]: 3.2 dB more than our mode needs |

**What it gives:**

| Signal to spare | Words heard | Said over | Advice closes | Pace of the work | Trader, aid | Misheard | A passed-on call for help loses its detail |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 0 dB | 81 in 100 | 1.51 times | 33% | 69% | 15, 25 | 25% | 46% |
| 3 dB | 90 | 1.23 | 41% | 73% | 12, 25 | 7% | 27% |
| 6 dB | 95 | 1.10 | 45% | 75% | 11, 22 | 1.7% | 13% |
| 14 dB and over | 99 | once | 50% | 77% | 10, 20 | 0 | 0 |

- **A thing is said over until both sides have it**: the question has to get there, and the answer back, so it is one over the share of words, squared. Advice teaches that much less, the work it guides is that much slower in the part that is spoken, and a
  request costs that much more of their patience, up to the comms console's price.
- **A request is misheard** when one of the words that matter is lost both times it is said: once, and read back. **Eight words** [authored] make the weakest line about as bad as the owner's own card for a marginal one, one in four [O].
- **A call for help passed on by a colonist** is said once. **Three words** [authored] make the weakest hop lose about half, as before.
- **A long talk is longer**: a request by up to 15 minutes of game time (half an hour's talk [authored], said over), a neighbour's call by its own length.
- **What it found: no request was ever misheard.** Between tiles every hop had to be workable, 6 dB, and only a marginal line mishears [C]. So the owner's card of 27 Nov had never been in play.
- **So faint lines count now**, from 0 dB, for a call to another faction: the last thing tried before weak-signal digital, after a workable line, a satellite and Morse, as Morse loses nothing. For requests, an agreed regular call, a parley and another faction's doctor or
  mechanic. A talk for its own sake (a radio friend, a neighbour's call, the logbook's list of who is in reach) still wants a workable line.
- **Not changed**: what is in touch at home, the way home from a convoy, relays' and satellites' own hops, the coverage maps, the mood of being in touch, the camera kit's picture (it is noise on a picture, and wants a clean line). The owner
  has since had the rest count faint lines too ([0.178.0](#faint-lines-everywhere-as-built-radio-framework-01780-4-dec-2026)).
- **A chain is as good as its worst hop**, as it was. Real repeaters add each hop's noise to the next [simplification].
- **An operator's practice** shifts what Morse and single sideband need, so it moves the words with it [C]. A chat is misheard less by a practised voice, as before.
- **One place decides** (`Services/SpeechLines.cs`): words or names, and nothing else asks the setting.
- **Cost, as built.** Nothing each tick. A few powers for each answer, and an offer of advice keeps its pace. For a faction with no workable line and no Morse, one more search when a call menu opens, kept a game hour as the others are: the same chain search and the same
  HF search with a lower least. **Not measured yet.**
- **Risk** (`designs.md`): low. More can be asked for from further off, at the console's price and a one in four chance it is wasted, and the window says so before anything is spent.
- **It leans on relays** ([relays](../radio/radio-advice-and-relays.md#relays)) and on [calling other factions](radio-comms-console.md).

## Faint lines everywhere, as built (Radio Framework 0.178.0, 4 Dec 2026)

On the owner's answer on the Decisions page, **"Everywhere"** [O], against the agent's lean. With D'thorga Framework 0.429.0. Test rows 1192 to 1195. It is for **As clear as the signal is** alone.

| Question | Offered (the agent's lean in bold) | The owner's answer |
| --- | --- | --- |
| Should faint voice lines count everywhere, as they now do for a call to a town? | **Only calls to towns**; convoys' way home too (orders to crewless trucks and slow-scan driving still need a workable line); everywhere (hand-helds, relays and satellites too, and the coverage maps show the wider reach) | **Everywhere** |

**The rule** is one line in one place (`SpeechLines.LeastDb`): speech is in touch from 0 dB, and everything else from 6 dB, as before. It is asked by every link budget, so a station and its hand-helds, caravans, aircraft, relays, satellites, HF, towns,
the coverage maps and the HF forecast all follow it.

**The agent's, for the owner to revise** [A]:

- **Orders want a good line.** An order to a vehicle with nobody aboard is heard whole or not at all, so it keeps 6 dB, or Morse or digital. It is the option before the owner's, kept as a limit of theirs. Such a vehicle tries Morse and digital before a faint voice line.
- **A call to a town keeps its order**: a good voice line, a satellite, Morse, a faint voice line, a faint satellite, digital. A talk for its own sake takes faint lines too now.
- **A call for help or a sighting over a colonist's own line can lose its detail** (9.6% at 0 dB, 0.7% at 6 dB): three words that matter, each read back once. One passed on by another colonist is still said once. Before, such a caller was simply not heard.
- **A relay's own hop is worked out by its own mode's figures**, as before, and the words counted are the caller's [simplification].

**Found: 0.177.0 let a relay's data hop count from 0 dB** in its search for faint lines to towns. Speech at 0 dB can be followed; data at 0 dB below its need cannot. It wants 6 dB again.

**Cost, as built.** Nothing each tick. A convoy's way home is one search, as before, and one more only for a crewless one whose best voice line is faint. Radio friends and neighbours work out one faction at a time in turn, as they did, with a second search where
the first found nothing. More far radios in touch means more hops for a relay search to weigh. **Not measured yet.**

**Risk** (`designs.md`): moderate. Every radio reaches further, so a mast, a relay or a satellite is needed a little later than it was; what they buy now is a clear line. The way back is the setting's other two choices, or **Convoys' way home too**.

It leans on relays ([relays](../radio/radio-advice-and-relays.md#relays)).

## Slice 6, part 1, as built (Radio Framework 0.179.0, 4 Dec 2026)

On the owner's "Go with Slice 6, please! ^ ^" [O]. The slice's two loads are two parts: **satellite mail taken down at a far ground station** (this one), and **far vehicles' pictures**. Test rows 1196 and 1197.

**What it is.** A relay mast or a relay post, fitted by a caravan with one packed antenna that looks up and a satellite radio. A mail satellite passing over it takes mail up and gives it down as it does at home, and the
microwave links carry it between there and home.

| Question | Answer |
| --- | --- |
| What does it let the player do? | Get mail back sooner, reach a satellite that never passes home or is drowned by the colony's noise, and choose where a colony's best radio site is (DL20, "Changes") |
| What can stop it? | No microwave way home, an unkept post, a worn-out mast, rain on a link, an antenna too weak for that satellite; each is said on the place's pane or its card |
| What does it change elsewhere? | Joint research rounds by satellite take the same ways, so they come sooner too. Voice calls and the relay's own work do not change |
| Who notices? | The mail window, the passes window, the piece's own line, the world map |

**How it is worked out.** `SatelliteSky.Grounds` lists the places that hear a satellite for a home: its own best station, then each ground station with a microwave way to it. Each has its own track across the sky and its own link, the far
ones' capped at the way's slowest link (`SkyLink.CapBps`). When mail moves, the ground that carried the most since the last look is used; when a time is foretold, each leg is taken at whichever has it across first (`MailRule.Finish`).
What is across stays across when the ground changes, so a piece may start up over home and finish over the ground station.

**The agent's, for the owner to revise** [A]:

- **No new building and no new art.** DL20 asked for a dish of its own; the sky antennas, tracking beams and satellite dishes have come since ([radio orbit gear](radio-orbit-gear.md)), so a ground station holds one of those.
- **The satellite radio**: 50 W, a 2 dB receiver, both bands and both modems, and it follows the satellite's shift. It takes the wide data modem's cost and research, and stays when the antenna goes.
- **Its power is its own solar panel's**, a turning mount's motor and all [simplification], as a relay's dishes are.
- **One antenna a place.** A post with several uses the best.
- **Home's own station must have power**, as it sends and keeps the mail. It needs no antenna for satellites.
- **Mail only.** A voice call through a satellite by way of a far ground station would want the relay search to know of it; calls already cross the microwave links themselves.

**Cost, as built.** Nothing with no mail and the windows shut. One link budget for each ground station and kind of satellite, once a game hour. For each home and satellite in use, every 250 ticks: one walk over the world's places for ground stations and one lookup
of each one's way. A pass over one is summed once, as a home's is. On the world map, three lines for each place mail crosses at. **Not measured yet.**

**Risk** (`designs.md`): low. It adds to what there was and takes nothing away. A mast's antenna can be lost to raiders while that setting is on. Saved with the mast or post: the antenna as a thing, and whether the radio is fitted.

It leans on relay masts and posts ([relays](../radio/radio-advice-and-relays.md#relays)).

## Slice 6, part 2, as built (Radio Framework 0.180.0, 4 Dec 2026)

The slice's other load: **far vehicles' pictures**, with D'thorga Framework 0.430.0. The owner chose the load by card and left the rest open, so **what follows is the agent's** [A]. Test rows 1198 to 1200.

**What it is.** The camera of a remote control kit or a slow-scan console, in a convoy on the world map, sends its moving picture home. The **Road camera** button opens a live view of the road ahead.

| Question | Answer |
| --- | --- |
| What does it let the player do? | See the country a convoy drives through; judge how good a way home is by looking at it; send a picture with a call for advice from the road |
| What can stop it? | A weak signal, too few channels, a relay with no data relay, no microwave way on, no powered station at home; the window says which |
| What does it change elsewhere? | An ambush home saw coming is easier to get away from; at a halt the camera serves as the slow-scan camera kit. A relay near a road is worth a data relay and two dishes |
| Who notices? | The ambush choice, the adviser, the world map |

**How it gets home.** `RoadCameras.Search` weighs the convoy's own radios with every home station and every relay mast and post **in the picture mode a vehicle driven from a station uses** (50 kHz, 15 dB over the noise, two channels). Straight home wins a tie. A relay
must have a data relay, and the microwave way on to a home with a powered station must hold the picture's speed: about 158 kbit/s for a whole one, which any link up does many times over. `PictureRule.Served` is the net's own rule for how much of a picture a signal carries,
taken out of `RadioNet` so both read it: whole or nothing, and where speeds follow the signal down to 40% of it.

**What is painted.** There is no map out there to film, so `RoadView` makes the view up from what the world map says: hilliness, biome, road, the sun's height, the weather that fades microwave links, winter's snow, the next tile's town, and the vehicle's own paint on
its bonnet. The same tile looks the same each time. It draws 240 by 135 points twelve times a second for a whole picture; for a share of one, fewer points and fewer frames, each by its root, with blocks missing. **No art was made or bought.** Its button is the slow-scan
camera kit's own picture.

**Choices for the owner to revise** [A]:

- **Any camera already fitted will do**; there is no new fitting and no research of its own.
- **The picture books no channel**: it takes what calls leave, as data does. The convoy's own call at the same relay is not counted against it, as its speech goes with the picture.
- **One radio hop, then microwave.** A picture does not cross from relay to relay by radio, nor by satellite, nor by a vehicle's repeater kit.
- **Nobody need sit at the screen at home** for the warning, as for the warning by speech that came before it.
- **10 points more** on each way out of an ambush (`AmbushRule.WatchedBonus`), besides the 10 for a warning, and never over 90%.
- **It stands in for the camera kit only at a halt**, as the camera looks forward and somebody has to stand before it. A slow-scan console's still does on the move, as before.
- **The road goes by on the screen for looks**: 5 to 16 m a second by how the convoy's speed compares with walking, whatever the game's speed.

**Cost, as built.** Nothing until somebody asks: the button of a selected convoy, the window, an ambush, or advice by radio. Then one link sum for each pair of the convoy's radios (one to three) with the home stations' antennas and the relays, kept 250 ticks. The window paints up to
twelve frames a second: one to two milliseconds each on the agent's bench, outside the game; with the game paused, one frame and no more. **Not measured in game yet.**

**Risk** (`designs.md`): low. It adds to what there was, and saves nothing. The one change to play that could be felt is the ambush's odds.

It leans on relays ([relays](../radio/radio-advice-and-relays.md#relays)).

## Calls by ground stations and more ways home, as built (Radio Framework 0.181.0, 4 Dec 2026)

The owner asked for cards on four of the agent's choices in slice 6. Test rows 1201 to 1203.

| The card | Offered | The owner's answer [O] |
| --- | --- | --- |
| Should a far ground station carry voice calls by satellite too? | Mail only (the agent's lean); voice calls too | **Voice calls too** |
| Should the road camera's picture have more ways home? | One radio hop, then microwave (the lean); add satellites; add radio relay chains; add both | **Add both** |
| At a busy relay, do calls come before the picture? | Calls come first (the lean); the picture holds its channels while the window is open, and urgent calls still push it aside | **The picture holds its channels** |
| Must somebody be at the radio for the ambush bonus? | Nobody needed (the lean); someone at a station; a smaller bonus unwatched | **Nobody needed**, as it was built |

**Calls.** A ground station is a relay that faces a satellite with another antenna. `GroundStations.Facing` gives it that end wherever a hop has a satellite at the other side, inside the one link budget, so the relays' search, the world map's pictures and the link
sheet all have it at once. Far towns by satellite (`SatelliteReach`) are looked for from each ground station that microwave joins to the home, besides the home's own antennas. A call by one takes a place at that relay and at each satellite.

**The picture's way.** `PictureWayRule` tries every way of up to three hops through masts and posts with a data relay and through satellites. It is its own search because what a relay must have free depends on both the hops beside it:

| The relay takes it in, and sends it on | Channels for a whole picture | A mast (2) | A relay post (4) | A linear satellite (16) | A geostationary one (8) | The first satellite (2) |
| --- | --- | --- | --- | --- | --- | --- |
| By radio, by radio | 4 | no | yes | yes | yes | no |
| By radio, by microwave | 2 | yes | yes | | | |
| From a satellite by a ground station, by microwave | 0 | yes | yes | | | |

**Its channels.** At relays the picture is a lease in `RelayLedger` with channels of its own. At the home station it comes in at, it is one use of a new channel kind, `PhobosRadio_KindRoadPicture`, between the guard net and local voice. Both last until the next look, 250 ticks on,
and go when the window closes. A kind that pre-empts takes them back; the window then finds another way, or says what it lacks.

**The agent's, for the owner to revise** [A]:

- **It holds only while the window is open.** The ambush bonus and the camera in advice by radio only ask whether a picture could get home, and hold nothing, or every convoy out would fill the relays for good.
- **It takes only free channels to begin with.** Opening the window never cuts a call short.
- **The convoy's own call shares its picture's channels**, as before, so watching a convoy never cuts it off.
- **Half a picture through a relay with channels for no more**, where speeds follow the signal: one channel in and one out. Without it a mast could never pass a picture on by radio.
- **The home's own station is kept for a call** while it hears the satellite cleanly, so that the links and the relay stay free.
- **A call by a ground station takes the relay's own two channels**, though another radio does the work [simplification]: one count for everything that passes through a place. Mail and pictures from a satellite take none there.
- **Satellites carry a picture by their channels alone**: those with four or more. There is no satellite of its own for pictures.

**Cost, as built.** For calls: one link budget more for each ground station and satellite above it, only where a town is looked for by satellite, kept 250 ticks. For the picture: the convoy's link to each relay, satellite and home antenna as before, and then one for each pair of relays, satellites and
homes that a way could still go by, kept 250 ticks and only while asked. A home with ten relays and three satellites is at most some 80 pairs, the ones past the horizon without a walk over the ground. **Not measured yet.**

**Risk** (`designs.md`): low to medium. Nothing new is saved. A window left open can keep calls off a relay mast, which is what was asked for; the guide says to close it.

It leans on relays ([relays](../radio/radio-advice-and-relays.md#relays)).

## Towns by data radio, as built (Radio Framework 0.175.0, 3 Dec 2026)

The owner's answer "Yes, all of it" [O], against the agent's lean. Test rows 1178 and 1179. How it does it is the agent's [A].

- **The same pieces, the same sums.** A town's mail and a round of joint research now use `DataWays.Between` as the homes' own mail does (`SatelliteMail.RadioWay`, `ByRadio`): chosen when sent and once a game hour, the radio where it would be home
  sooner or where no satellite serves both. Sizes, the town's time over its answer, goodwill, how often, and the most a round holds are all unchanged.
- **Which towns:** those that talk, keep a data modem (industrial and better, as their kits had), and stand within the tiles a call by VHF, UHF and relays is looked for (`factionSearchTiles`, 100) [C].
- **Nobody is at the desk**, so a beam stays as it points, as between homes. A picture swap still turns it, as somebody calls.
- **At the town's end** nothing is counted but its one channel: what else a town's radio does is its own affair [simplification].
- **Satellites keep their place by reach**: a radio way ends at the third hop, and one satellite serves every town it passes over. What they lose is being the only way to the nearest towns.
- **The letters** ask `sky==true` where they speak of a satellite, where they asked `way==mail`; three new lines are for the radio, and two of the towns' replies are for satellites alone (`repliesBySatellite`).
- **Cost, as built.** While the mail window is open, once a game hour: a search for each town within the 100 tiles that talks. The hops between relays, and from home to them, are weighed once for all of them in that tick, so each town adds one link sum for each of the
  home's ends and each relay that sends data on; most are past the horizon, where the ground between is not walked. The same, when a town is looked for to write first (joint research). While a piece crosses, as between homes. **Not measured yet.**
- **Risk** (`designs.md`): low. Friendly towns near home are reached with two modems' worth of kit, and earlier than before.
- **It leans on relays** ([relays](../radio/radio-advice-and-relays.md#relays)), as part 2 does.

## Slice J1, as built (Radio Framework 0.160.0, 3 Dec 2026)

DL58 to DL62, DL65 and DL66: [joint research](#joint-research-with-friendly-towns) by mail with one named researcher a town, its one ask bench work. It leans on no
[relay](../radio/radio-advice-and-relays.md#relays) of its own: the mail satellites carry it. No Harmony patch.

| Part | Where | As built |
| --- | --- | --- |
| The sums | `src/PhobosRadio/Rules/JointWorkRule.cs` (Framework 0.411.0) | Game-free, tested: trust, share, what is measured, a round's size and time, the most a partner does, the ask, and how long a project takes alone and together. A test holds the mock-up's finding: never more than four hours slower than alone |
| Partners, rounds, letters | `Services/JointResearch.cs` | Saved. Once a game hour the colony's own work is counted, and a round goes by itself when there is enough |
| Measured, never claimed (DL61) | `JointResearch.Count` | The smaller of what the project gained and what the colonists' own research records gained. Each hour counts for one project. Where nothing writes those records, the project's gain stands |
| A round is mail (DL59) | `SatelliteMailDef.fromItsOwnWindow`, `SatelliteMail.SendSized` | A piece can now have a size of its own. The passes, memory, channels and waiting are the mail's, unchanged |
| At the bench (DL60) | `Work/JointResearchJobs.cs` | Research work above ordinary research: notes are read in first, then the town's own problem |
| The researcher (DL65) | `JointResearchers` in `Services/JointLetters.cs` | A name from the faction's own people, and one of four manners, from the town's number and the world's seed. Saved once worked with. The signature is a QSL card's |
| The letters (DL66) | `JointLetters`, `Defs/Radio/JointResearch.xml` | The game's grammar over our rule packs: six openings and six closings for each manner and degree of trust. `tests/test_joint_letters.py` puts every letter together in every state |
| The window | `UI/Window_JointResearch.cs` | Opened from the mail window. It says what a project would gain before it is begun, and the one thing it waits for |

**The figures** are [the table's](#joint-research-the-figures-all-authored), in the radio's rules Def (`jointWork` and the fields beside it), so XML can change them. Without
fields (J2) a town's share is 0.40, and 0.55 at full trust.

- **Added by the agent, for the owner to revise** [A]. A faction needs a goodwill of 10 before its towns begin. Finishing a project together gives 6 goodwill, once; what has no
  room under 100 is remembered as [a favour](radio-help-and-favours.md), as every thanks for help is. A finished
  project's **last word** is sent for when no round is away: 1 MB, no work in it, and a letter comes back. Rounds go by themselves unless the player unticks it for that partner. At
  most 40 letters are kept from each researcher. Every word of the letters.
- **Changed from the record, and why** [A]:
  - **Letters are kept as written**, not as a seed, so that a letter reads the same after its words are changed or a mod is gone.
  - **The ask is counted in points of bench work**, not in hours, so a slow researcher is not asked for less than a quick one. The window gives it in hours of the best researcher.
  - **Left-over work and points wait for the next project with the same researcher**, since fields come in J2.
  - **Work not sent, points left over and the ask belong to the partner**, so letting a project go loses nothing and settles nothing.
  - **A project whose mod is removed** is let go without a line saying so: its name is gone from the save by then.
- **Simplifications, labelled.** The town's researcher is a name and a manner, not a person on the world map. The town's weather in a letter is its season's usual temperature. The
  hours shown take the home's best researcher to be at the bench for eight hours a day.
- **Not read or tried.** Research mods that change how bench work is done ([the limits above](#any-mods-research)).
- **Cost, as built.** Nothing with no partner. With a project under way, once a game hour: each colonist's research record and a few sums. A researcher looking for work reads a list
  of partners. A letter is one run of the grammar. The window reads its state once a second, and its lists once a game hour. **Not measured yet.**
- **Risk** (`designs.md`): low. Papers aboard a satellite that dies are lost, and the work in them goes back to be sent again. One setting, **Research together with friendly towns**, on.
- **What J2 needed:** a field for a project and fields for a town, read in `JointWorkRule.Share`; and the papers. [Built next](#slice-j2-as-built-radio-framework-01610-3-dec-2026).

## Slice J2, as built (Radio Framework 0.161.0, 3 Dec 2026)

DL63, DL64, DL68 and DL81: what a project is about, what a town is good at, and [the papers and the folder](#papers-and-the-folder). It leans on no
[relay](../radio/radio-advice-and-relays.md#relays) of its own. No Harmony patch.

| Part | Where | As built |
| --- | --- | --- |
| The sums | `src/PhobosRadio/Rules/JointWorkRule.cs`, `SeededPickRule.cs` (Framework 0.412.0) | Game-free, tested: what a field and an interest add, and a weighted choice from a seed |
| A project's field (DL63) | `Services/JointFields.cs`, `Defs/JointFieldDef.cs`, `Defs/Radio/JointFields.xml` | Everything it unlocks (things to build, sow and make, floors, operations) goes by the tests of ten fields; the highest sum wins. Its own name and its tab's only where that says nothing. General otherwise. Never saved |
| A town's fields (DL64) | `JointFields.Of(town)` | Two or three, by the town's number, the world's seed, its land and its faction's tech level; one of them each quadrum is what it is taken up with. On its pane on the world map and in the window |
| A paper (DL68) | `Things/JointPaper.cs`, `Defs/JointKindDefs.cs` (its kinds, as data since 0.583.0: [rw-s2](../mail-and-data/research-letters-and-payback.md#rw-s2-the-kinds-are-data-signals-and-society-05830)), `Services/JointPapers.cs`, `Defs/Radio/JointPapers.xml`, `UI/Dialog_JointPaper.cs` | The game's book class. Its words are put together once by the game's grammar and kept; its figure is drawn from its seed, and its words say what the figure shows (since 0.586.0 from real measurements where the game keeps them, and it has another copy, an open question and true thanks: [rw-s3](../mail-and-data/research-letters-and-payback.md#rw-s3-papers-that-keep-their-promises-signals-and-society-05860)). On the QSL cards' stock. Printed as data from another home is |
| Its start | `JointResearch.StartFor`, `GiveStart` | 2% of the project in hand, in the paper's field and not its own. On a project shared with a town it counts as the partner's part, so the 40% still holds, and it is never sent as bench work |
| The folder (DL81) | `Things/PaperFolder.cs`, `UI/Window_PapersAndFolders.cs` | A book with a store of its own. One window picks the papers, as the game lets only one book be selected at a time |
| Papers fetched | `Work/PaperFiling.cs` | Hauling work, above ordinary hauling, as the player asked for it |
| Papers read as research (Radio 0.470.1, Framework 0.684.0) | `src/PhobosFramework/Items/StudyAtWork.cs`, the extension on both Defs in `JointPapers.xml` | The owner's report of 14 Dec 2026: the game reads books only for recreation, so a paper's start waited for somebody to pick it for fun. Research work now, just above the game's own (104 [A]): while a paper or folder would give its start to the research in hand, a researcher takes it to the nearest research bench, reads it there and puts it away. One reader to a paper, since a paper is one pair of hands; the paper keeps how far it has been read, so a sitting cut short (4000 ticks at most, as the game's own research job) is taken up again. **Cost**: a home's papers and folders are listed at most every 250 ticks, when a researcher looks for work; each is then checked against that researcher, nearest first |
| Lessons and copies read as work (Radio 0.471.0, Framework 0.685.0) | `RecordedLesson.StudiedAs`, `BookCopy.StudiedAs`, `StudyGivers` in `StudyAtWork.cs`, the extension on both Defs in `HomeData.xml` | The owner's cards of 14 Dec 2026: "Recorded lessons too", and copied schematics behind a setting, off, limited to the research in hand. A lesson is read by whoever does a work that uses its skill, on a chair, one sitting a day (the owner's card of 14 Dec 2026, "First, one sitting a day"), and **at the bottom of its work type**, below the type's own work, so a doctor tends and a warden feeds before reading up (the owner's card of 16 Dec 2026, `study-giver-place`: "At the bottom of each type", replacing "first"; fault-read G5) [O]: one below the lowest `priorityInType` the type has when the Defs are made (`WorkGiverOrderRule.Bottom`), Research's bench giver unchanged; a reader who sits through a full sitting rests from study for a day, so ten hours take about a week. An Intellectual lesson goes to Research's bench giver. A copy is read as research only with **Researchers read copied schematics at work** on and one of its projects in hand, and the sitting ends when that changes; it then gives as the game's own schematic does. **Copied textbooks stay read for recreation only**, as the game's own are (the owner, 14 Dec 2026: "Leave copied textbooks as they are") [O]. The work givers for every work type with a skill are made while the game makes its implied Defs (a Harmony postfix: the game has no extension point there). **Cost**: one list of a home's studied books every 250 ticks, sorted by work type as often; a work type with none of them is skipped on a count |

`tests/test_joint_letters.py` puts every paper together in every state, as it does the letters.

**The sorting was run over the owner's mod list** with a script that reads the same Def [C: 623 projects]: machines 104, medicine 100, arms 72, general 65, making 57, power 52, building 49,
clothing 38, food 32, signals 31, growing 23. The game itself may sort a few differently; the dev action lists them.

**The figures, all authored** [A], beside [the table's](#joint-research-the-figures-all-authored): papers at a third and two thirds of the project; 5 cloth or 3 wood to print one; an hour to read
one through; +3 mood for five days for the colonist named on it; 3 silver; 24 papers a folder; within three cells counts as together.

- **The agent's choices, for the owner to revise** [A]:
  - **Each paper is written once a game** for a project, however often it is let go and shared again, so papers cannot be farmed.
  - **The colonist named on it** is whoever did most of the work last sent.
  - **A general paper's start goes to a general project.** No town is good at general research.
  - **A new folder is made where most of the papers are.** A folder names itself after what its papers share, until it is renamed.
  - **Someone reading a folder** reads a paper whose start is of use now, then one not read through.
  - **Old shelves and reading policies** that allow all three of the game's plain books are taught to allow papers and folders, once a game.
  - **No new setting**: all of it is under **Research together with friendly towns**.
- **Changed from the record, and why** [A]:
  - **A paper's words are kept as written**, not worked out again from its seed, as the letters' are: it reads the same after its lines are changed or a mod is gone.
  - **The folder weighs the same whatever is in it, and is worth nothing itself**: the game counts what is inside things when it adds up wealth, so a folder worth its papers would count them
    twice. A simplification, labelled.
  - **The news** does not speak of a town's interest yet. The research net does, from 0.176.0 ([DL77](#the-research-net-as-built-radio-framework-01760-3-dec-2026)).
- **Read in the game's code for this** [G]: a book burnt or destroyed is the folder's own doing, so its papers go with it; a shelf taken down drops its books, the folder among them; wealth counts
  what is inside. **Not tried in game:** a folder in a caravan.
- **Found on the way:** every kind of book could be given to a new colonist as a belonging, so a recorded lesson or a printed copy could have been, blank. Closed for all four of ours.
- **The pictures are the game's own books**, the folder's tinted as card. Pictures of our own wait for the owner's word and credit.
- **Cost, as built.** One pass over what research unlocks, the first time a project's field is asked for; then each project's and town's once. A paper is two runs of the grammar. A hauler
  looking for work reads one count while nothing is to be brought. The window looks up the home's papers once in 60 ticks while open. **Not measured yet.**
- **Risk** (`designs.md`): low. A paper burnt is lost, and a folder burnt is all its papers; both say so.

## Slice J3, as built (Radio Framework 0.165.0, 3 Dec 2026)

DL67 and DL69: [what the town asks](#what-the-town-asks), and what its own people gain. It leans on no [relay](../radio/radio-advice-and-relays.md#relays) of its own: logs and pictures
go up with the papers, by satellite.

| Part | Where | As built |
| --- | --- | --- |
| The sums | `src/PhobosRadio/Rules/JointWorkRule.cs` (Framework 0.414.0) | Game-free, tested: how long a log is kept, how many make a sample, how much better their people are |
| A kind of ask | `Defs/JointAskDef.cs`, `Defs/Radio/JointAsks.xml` | What it needs, the fields it suits, its size, what the notes must have saved, how patient they are, its texts and its two packs of words. **A new kind of log is a Def alone** |
| What counts, and whether it can be met | `Services/JointAsks.cs` (`JointAskWorker` and six of them) | Bench, a log (weather, radar, HF soundings), a picture, samples |
| Choosing one | `JointAsks.New` | When notes come: among the kinds this home could meet now, by weight, those that suit the town's fields five times as often, never the same twice running while another will do; bench work where nothing else fits |
| Logs | `JointAskWatch` | An hour counts while the station works and the radar, or the beacon monitor, does. Nobody is needed |
| A picture | `Work/JointResearchJobs.cs` | Research work, above the bench's. Of a work of art, an animal with a name, or a building from research in the town's fields |
| Samples | `JointAsks.Gizmos`, `Services/JointSamplesGiftPatch.cs` | A caravan's button at the town; and one Harmony prefix on the game's own call for a gift that lands, which drop pods, airdrops and supply runs all end in |
| The two other answers | `JointAsks.Instead`, `Refuse` | Bench work worth as much, with what is done counted; or no, for goodwill |
| The thanks | `JointLetters.cs`, each kind's `thanks` pack | What went up with a round is thanked for in the letter that answers it, with who did it and what was seen |
| Their own people (DL69) | `JointResearch.HelperLevels`, read in `FactionDoctors.Counted` | Counted for the faction by the fields of projects finished together, and added to its doctor's or mechanic's skill when a call is weighed. The person in the world is not changed |

`tests/test_joint_letters.py` puts every letter together with every kind asked for and thanked for.

**The figures, all authored** [A]: logs of 48 hours (weather) and 24 (radar, HF), never longer than the next round takes to gather and never under 6; 600, 2,000 and 300 kB, and 30 for a picture;
samples worth 40 silver together, 25 pieces and half of what there is at most, within 60 tiles; one round's patience for samples; notes must have saved two hours at the bench for a log or a picture
and six for samples; 3 goodwill for saying no; 2 levels a project for their helper, 4 at most.

- **The agent's choices, for the owner to revise** [A]:
  - **"Let go" is a no that costs 3 goodwill.** The record said only that an ask may be let go. Free, it would make every ask empty.
  - **Bench work in its place** is always offered, so no ask can stand in the way for good.
  - **Samples do not hold up the next round**, as a journey takes days; the round after does wait.
  - **The weather needs no building**: a station keeps the log. No mod of ours has a weather station.
  - **Samples are never silver, and never what came from a person.** What each field asks for is a list of thing categories, so another mod's crops and cloth count.
  - **Engines and machines help the mechanic too**, beside making: the record named making alone, and it is vehicles the mechanic talks people through.
  - **A faction's doctor is better for what any of its towns did with the colony**, since each faction has one. If that town is lost, so is the gain.
  - **No new setting**: all of it is under **Research together with friendly towns**.
- **Changed from the record, and why** [A]:
  - **The letters' fact `[hours]` is now `[asked]`**, as an ask is no longer always hours.
  - **A picture is not drawn.** What goes up is its size on the air; the town's letter is what the player sees of it. Showing the picture itself could come with the album, later.
  - **A patient's notes and a crop's figures** are not built, as the record said.
- **Read in the game's code for this** [G]: every gift that reaches a town by pod goes through one call, and the caravan's own gift window through another, so samples given in that window are only
  a gift: the button is for them.
- **Cost, as built.** Nothing with no ask under way. With one, once a game hour: a log looks at the home's stations and radars, and soundings read what the beacon monitor has worked out for
  that hour already. Choosing an ask looks over the home's buildings and stores once. A gift that lands costs one look through the towns worked with. **Not measured yet.**
- **Antennas hear satellites by height since 0.163.0**, so a round takes longer over a tall mast and less time over a tracking beam. The estimates in the window ask the mail
  itself, so they follow.
- **Risk** (`designs.md`): low. A few samples and a little goodwill, both by the player's own hand.

## Slice J4, as built (Radio Framework 0.168.0, 3 Dec 2026)

DL70 and DL71, with as much of DL51 as they need: rounds by a visitor's voice, rounds in a case by road, and the towns with no radio that those two let in. **It leans on
[relays](../radio/radio-advice-and-relays.md#relays)**: a visitor's call home is carried by them as every caravan's is.

| Part | Where | As built |
| --- | --- | --- |
| The sums | `src/PhobosRadio/Rules/JointWorkRule.cs` (Framework 0.417.0) | Game-free, tested: a round's limit by what carries it, and how long it takes to read out |
| The journey of a round | `Services/JointJourneys.cs` | Each round has a way (mail, voice, road) and a stage. Once a game hour each round by voice or road moves on |
| Can a caravan talk home? | `Services/AwayCallHome.cs` | A convoy's own radio answers through Vehicle Framework's tie-in; any other caravan by the radios its people carry (since 0.169.0 every kind, with an antenna pointed at the sky once it stops) and the relays. **A voice is needed**: Morse and digital messages do not count, and a convoy must stand still |
| Who sits with them | `JointJourneys.Speaker` | The colonist of that caravan who can talk and knows most of research |
| The case | `Things/JointCase.cs`, `Defs/Radio/JointResearch.xml` | One thing, worth nothing, 2 kg, which names its town. The round itself stays in the colony's books: the case only points to it |
| By gift | `Services/JointSamplesGiftPatch.cs` | The patch J3 made for samples also takes the case out of what lands |
| The way back | `JointJourneys.Bring` | Whatever there is: the visitor's voice, the town's own mail (`SatelliteMail.SendBack`, the one transfer that begins at a town), or a caravan |
| Elders | `JointResearch.ElderKnows`, two `JointMannerDef`s marked `elder` | Help up to their own tech level, and up to industrial in their town's fields |
| Letters | `JointLetters.cs`, `JointResearch.xml` | Know the way, the elder and the visitor; `tests/test_joint_letters.py` reads every letter by every way, and refuses a satellite in one that did not come by it |
| The window, the caravan's buttons | `UI/Window_JointResearch.cs`, `JointJourneys.Gizmos` | Every way and its time, the quickest first; Pack for the road, Call it off; at the town: Research together, Read the papers out, Hand over the papers, Take the notes |

**The figures, all authored** [A]: 400 points a round by voice (the record's) at 100 an hour each way, an hour at least; 60 tiles by land for a town to be listed; industrial as the most an elder knows;
100 experience in Intellectual for an hour of reading; +4 mood for five days; a case of 2 kg.

**The four questions** (`designs.md`):

- **Lets**: every friendly faction take part, a colony with no satellite begin, and a big round go whole.
- **Stops**: nothing that went before. Mail is still tried first wherever there is any.
- **Changes**: why a colonist goes visiting, what a caravan carries, and what a radio or a relay on the way to a tribe is for.
- **Notices outside it**: the visitor's skill and mood, relays and convoys' radios, gifts, whoever robs the caravan, and the letters.

- **The agent's choices, for the owner to revise** [A]:
  - **A round goes by road only when the player packs it.** By itself it goes by mail, or else by a visitor who is there. So no case is ever on the road unasked, and no new setting was needed.
  - **A case holds all the work gathered**, with no limit.
  - **Any town may be read to**, not only one with no radio: it is the way in before the first satellite.
  - **Reading goes on day and night** while somebody stays, and takes nobody from anything else: a caravan that stands still has nothing else to do.
  - **If the call drops, the reading waits**; it does not begin again.
  - **A case opens by itself** at any home of the colony's, the hour it is there. Reading the notes in is still work at a bench.
  - **A case of notes lost makes the round go again whole**, with the work in it, and what the town had done is gone.
  - **A picture, a radar log and a log of beacons** are not asked of a town with no radio, and cannot be read out: they wait for papers that go by mail or by road.
  - **A last word that cannot be fetched waits**, and the next project begins without it.
  - **The case uses the game's own picture of a schematic, tinted**, until the owner wants one of its own.
- **Changed from the record, and why** [A]:
  - **Not a storage case written at a station, but papers in a case.** A tribe could not read a storage case. A case for data in general (DL51: letters, books, pictures) is still to come.
  - **An elder is not held to their fields alone**: what their own people know they help with anyway, as every town does.
- **Read in the game's code for this** [G]: a thing left on a map that is closed counts as discarded, and one that a kidnapped or foreign pawn carries still exists, so both are asked about; Vehicle Framework
  counts the people riding in a convoy among the caravan's own, so a passenger can be the one who reads [its code].
- **Cost, as built.** Nothing with no such round. With one, once a game hour: one walk over the caravans, and while somebody reads, their call home, kept a tenth of a game hour. Which towns are in reach by
  road is kept an hour, and a journey's time a day. **Not measured yet.**
- **Risk** (`designs.md`): moderate by road, as the record said, and only by the player's own hand: a case lost is the town's part of one round. None by voice.

## Slice J5, as built (Radio Framework 0.171.0, 3 Dec 2026)

DL72 to DL74: what a town's researcher does of their own accord. They write first, they disagree, and they give up waiting. **It leans on no relay of its own**: an answer goes as a round does, by mail or
with a visitor, whose call is [carried by relays](../radio/radio-advice-and-relays.md#relays) as before.

| Part | Where | As built |
| --- | --- | --- |
| The sums | `src/PhobosRadio/Rules/JointWorkRule.cs` (Framework 0.419.0) | Game-free, tested: whether the figures disagree, when a partner asks and when they close the file, and what that costs in trust |
| All three behaviours | `Services/JointInitiative.cs` | Who writes and how it comes; offers and their answers; the doubt; whose turn it is |
| What is asked | `Services/JointAsks.cs`, `Defs/Radio/JointAsks.xml` | The kinds there were, and two new ones: the work run again, and a lesson. Each kind says how often a town asks for it of its own accord |
| What goes by itself | `JointResearch.ByItself` | A round with no project in it: what they asked for goes up, and only thanks come back |
| The letters | `JointLetters.cs`, `JointResearch.xml` | Four shapes: an answer, one written first, one that asks whether anybody is there, and the last. `tests/test_joint_letters.py` reads each in every manner, and lets no letter without notes speak of them |
| The choice | `ChoiceLetter_PhobosJointOffer`, `UI/Window_JointResearch.cs` | Two answers in the letter, the same two in the window, and a third to think it over |

**The figures, all authored** [A]: one letter every 12 to 24 days from all towns together; an offer stands for 6 days; somebody who knows the colony writes three times as often; 4 hours at the bench; help is
worth a quarter of a project in trust, 4 goodwill and 15 points of a hundred in the next share; 15 answers of a hundred disagree; 15 days to be asked, 10 more to a closed file, twice that for a town with no
radio; a closed file costs a quarter of a project in trust and 3 goodwill.

**The four questions** (`designs.md`):

- **Lets**: the colony be the one that helps, and be asked by people it has never met; a letter carry a decision.
- **Stops**: a town being kept waiting for ever, and nothing else.
- **Changes**: who starts things; what a spare hour at the bench is for; whether a project left lying is let go or lost.
- **Notices outside it**: the faction (goodwill, favours), its doctor or mechanic by radio, whoever stays in the town, and the next project's share.

- **The agent's choices, for the owner to revise** [A]:
  - **One clock for all towns**, so a large world writes no more often than a small one.
  - **Only a town with nothing between it and the colony writes**, at goodwill 10 or more, and only to a colony with a research bench in use.
  - **It is never points to keep**, as the record said: what helping gives is in the next project with them.
  - **A lesson is one tech level beyond the town's people**, in a field it is good at, and each is asked for once. It makes that faction's helper by radio better, as a project together does.
  - **A lesson is never the price of notes.** The owner wanted no plain exchange of research, so it is asked for only where nothing is given for it.
  - **Figures disagree from the second round on, never twice running**, and never when the town has done its part of the project. It takes the place of any other ask, so a letter never asks two things.
  - **Who was right is even odds, and pays the same**: both know more afterwards.
  - **Letting it stand is free**, and remembered only in a line of the next letter.
  - **Time stands still when it is nobody's fault**: papers on their way or with the town, or no way through to a town with a radio. A town with no radio has never had one and waits for people, so there
    the days count, and are twice as many.
  - **Any work at all starts the days again**, on the project or on what was asked.
  - **A closed file keeps the colony's work**, as letting a project go does.
- **Changed from the record, and why** [A]: going quiet is looked at once an hour and not once a day, because each town worked with is looked at then in any case.
- **Cost, as built.** With nobody to write, one comparison of two numbers a game hour. When a town is to write, one walk over the towns in reach, every two weeks or so; with none that could, once a
  day. For each town worked with, once a game hour, whose turn it is. **Not measured yet.**
- **Risk** (`designs.md`): none for a letter or a doubt. Low for a closed file: small, told ten days before, and with its own setting, on, as the owner chose by card.

## The research net, as built (Radio Framework 0.176.0, 3 Dec 2026)

DL77, on the owner's "Go ahead with the weekly research net ^,==,^" (3 Dec 2026). Every seventh evening the researchers of the towns come on the air one after another and say what they are working
on. **It leans on [relays and satellites](../radio/radio-advice-and-relays.md#relays) as calls do**: a town they bring into reach may be heard through them.

| Part | Where | As built |
| --- | --- | --- |
| The sums | `src/PhobosRadio/Physics/JointNetRule.cs` | Game-free, tested: which evening, how a voice comes in by its margin, how far a season's work has come |
| The evening | `Services/JointNet.cs` | Who is heard, who wants somebody, the order of voices, who learns, the letter and the logbook. The last evening of each home is saved as it was heard |
| The words | `Services/JointNetWords.cs`, `Defs/Radio/JointNet.xml` | The game's grammar, as the letters: lines for anybody, and lines for each manner with a radio. `tests/test_joint_net.py` reads every part in every state, also for a manner with no words of its own |
| The window | `UI/Window_ResearchNet.cs` | Every voice in order, with its field, how it came in and whether it hears the colony; the town that wants somebody has a button to the project |

**The figures, all authored** [A]: 21:00 by the home's own clock, every 7 days; 7 towns at most; 24 towns tried off the air; 6 evenings of ten with a town that asks; 15 points of a hundred more in the first
round; 200 points of Intellectual for each listener; mood +2 for 4 days. The margins are the radio's own: workable at 6 dB, clean at 15 dB.

**The four questions** (`designs.md`):

- **Lets**: the player find a partner by ear, and hear who is out there; a better antenna bring in more of the world each week.
- **Stops**: nothing. A net nobody hears is only missed.
- **Changes**: which town and which project to begin next; whether somebody is at the radio that evening.
- **Notices outside it**: everybody listening (Intellectual); a colonist named on the air (mood); towns that heard the colony's word (they write first as often as friends do); the next project with whoever asked.

- **The agent's choices, for the owner to revise** [A]:
  - **Listening is enough** (DL5): a town is heard where its signal reaches the home, whether or not it could hear the home. A voice between workable and clean is faint, and part of it is lost.
  - **Somebody must listen** (RN4), at a desk or on a hand-held, **and nobody is woken for it**: the selective call is for calls, and this one is to everybody.
  - **Who is heard changes**: the towns worked with first; then, for about half the places left, towns straight off the air, a third of them the nearest and the rest from anywhere, so that the bands decide;
    then those the radio already reaches.
  - **What a town is at stays the same for a season**, and moves from begun to nearly done. A project shared with the colony is spoken of instead, with the colonist's name where it is known.
  - **One call for a partner an evening at most.** If whoever listens can talk and is heard, they say what the colony is researching, and a town good at it answers. Otherwise a town may ask for help with
    something in its season's field. Only a clear voice, and only a project that could really be begun.
  - **What answering is worth** is the 15 points a favour gives, once, if the project is begun with them before the next net.
  - **A letter only when a town calls**; otherwise a quiet message, and the window.
  - **No new setting**: it is under **Research together with friendly towns**. A colony with no station, and one with that setting off, never hears of it.
- **Simplifications** [A]: the net takes none of a station's channels and holds no antenna; an operator is taken to turn a beam to whoever speaks; the towns hear each other, whatever lies between them.
- **Cost, as built.** A look at the hour, once a game hour for each home. Once in seven days: the list of towns in reach, which is kept anyway; one link sum for each of the station's antennas and each of up to
  24 towns; one run of the grammar for each voice; and one walk over the research projects for each town heard. Its window works out the height of its texts when they change. **Not measured yet.**
- **Risk** (`designs.md`): none.

## Every project in a field, and research beyond every town, as built (Radio Framework 0.382.0, 10 Dec 2026)

DL82 to DL85, from the owner's report of 10 Dec 2026: joint research on **Vacuum energy** (InterRim Ballistic Missile) was offered by nobody, and "there seems to be missing
categories and research". Asked for: a scan of their list's research, tie-ins found from it, and vanilla as "just a given", **for any player's mod list** ("if this kind of thing can
be genericized [...] so for those players with mod sets totally different to ours [...] they can still somehow be supported").

**What the scan found** (agent's one-off reading of the patched Defs of 7 Dec 2026, 656 shareable projects from 405 mods, the game's sorting copied in Python; an
approximation, and the dev action **Joint research: log every project's field** is the game's own answer):

- **Vacuum energy is marked Archotech by its mod, and no faction in any game is Archotech**: the highest is Ultra (the Empire, the Splinter Empire, RimPacts' Ultra puppets). All
  nine Archotech projects, every one from IRBM, were refused by every town as "beyond what it knows", and refused rows sink to the bottom of the list. The fields were not the cause.
- **118 of 656 projects fitted no field** (66 once recipes made from an item's own recipe maker are counted, as the game does). Most unlock nothing of their own (IRBM, Altered
  Carbon, Glittertech, More Injuries), or are of kinds no field covered: instruments and art, genes and the mind, orbit, strategic weapons.
- **Some of the game's own research sat oddly**: air conditioning under food, machining under clothing, microelectronics under arms, compact weaponry under medicine.

| Row | As built | Owner's choice (by card, 10 Dec 2026) |
| --- | --- | --- |
| DL82 | Four more fields: **genes and the mind**, **strategic weapons**, **arts and music**, **space and orbit**, each data only (`JointFields.xml`). Words they take over leave the older fields (genes and neuro from medicine, statue and sculpt from building, satellite from signals) | "Arts and music, Genes and the mind, Space and orbit, Strategic weapons" |
| DL83 | **Every project of the game and its expansions is pinned** to a field by name (`projects` on `JointFieldDef`): 124 of them. `scripts/check-research.py` fails the gate when one is unpinned, pinned twice, or a pin is misspelt | "Pinned list + check" |
| DL84 | **A project that says nothing takes its neighbours' field**: the field most of what it needs and what needs it are in (by pin or their own unlocks, never by their neighbours', so none lean on each other in a ring); then its tab's, where four in ten of the tab's projects share one, so a mixed tab such as the game's main one lends none | "Tree, then tab" |
| DL85 | **A project above every town in the world** can be shared with the towns of the most advanced factions there are, for **half** their usual share (`jointBeyondShare`, 0.5); other towns still say it is beyond them. "The world" is the factions with a town on this world map, read once a game hour, so it holds for any mod list | "Cap, but slower" |

**After the change** (the same scan): 8 of 656 projects have no field (warcaskets, bronze working, road building, a trash bin, dumpsters, mercenary tactics); **all 21 of IRBM's are
strategic weapons**, Vacuum energy and Atomic annihilation among them.

**The four questions** (`designs.md`):

- **Lets**: the player share any project their list has with a town good at it, Archotech research included; find modded research in the field a person would look in.
- **Stops**: nothing new. Towns below the world's best still refuse what is beyond them.
- **Changes**: which town is worth asking for a project; the most advanced factions' goodwill is now worth more to a colony researching what nobody knows.
- **Notices outside it**: the towns themselves (a stretching researcher's notes are worth less, and the window says why); the research net, whose calls follow the same fields.

- **The agent's choices, for the owner to revise** [A]: half as the stretching share; four in ten for a tab to lend its field; the new fields' commonality (strategic weapons 0.5, space
  0.7, genes and the mind 0.8, arts 1.0), their land weights, icons, samples, helper skills, measures and words; which field each of the game's 124 projects is pinned to (for example
  firefoam and sterile tiles under building, biosculpting under medicine, beam weapons and hunter drones under arms, the AI persona core under signals).
- **Cost, as built.** Once per game: one more pass over the research projects for who needs whom, and one over a tab's projects the first time it is asked for; every answer is kept, and
  none is saved. The world's best tech level: one pass over the world's towns at most once a game hour, and only while the joint research window or a round asks. **Not measured yet.**
- **Risk** (`designs.md`): none. No setting is added.

**A direction, not built (DL86, the owner's of 10 Dec 2026)**: "introduce subterfuge and the like to steal from those that are Archotech, such as the Mech-related factions". Research no
town can share might instead be **taken**: a hacked mechanoid relay or a captured core read at a bench, a spy among a hostile faction's researchers, signals from an archotech structure
recorded and worked through. It needs its own design (what is risked, who notices, what a failure costs, its own setting by risk grade) and waits for the owner's word.

### Our own projects pinned, and a fifteenth field (14 Dec 2026)

The owner's report of 14 Dec 2026: crude distillation was shown as food and drink. Nothing it unlocks says a field the tests can read, so its name was read, and
food's "distill" found it. Much of what our projects unlock (vehicle fittings, upgrade trees, building upgrades) is not a thing, floor or recipe, so the same could
befall most of ours.

| Row | As built | Owner's choice |
| --- | --- | --- |
| DL87 | **Every project of ours is pinned** to a field by name, as the game's are (Radio 0.471.1): 105 of them. `scripts/check-research.py` fails the gate on one left unpinned. Food looks for "distiller", making for "distillation", "kiln" and "petro" | The report; which field each is in is the agent's [A] |
| DL88 | **A fifteenth field, letters and statecraft** (Radio 0.472.0): printing, newspapers, books and records, and running a state. Typewriting, duplicating, rotary printing and statecraft are pinned to it; its words find other mods' presses, bookcases, libraries and government research | By card, 14 Dec 2026: "A new field: letters and statecraft", and "there's quite a few mods which make use of that now too" |

- **The agent's choices, for the owner to revise** [A]: the field's commonality (0.9), no land weights and no least tech level (a tribe keeps laws too), the textbook as its
  icon, no samples, its words, measures and against; duplicating moved there from making with the other three, as the step between typewriting and the press.
- **Cost**: none new. One more field in the same passes, each answer kept, none saved.
- **Risk**: none. No setting is added; nothing about a field is saved, so a town good at three fields may be good at a different three after the update.

### A vote in place of the cascade (DL89, 14 Dec 2026)

The owner's idea of 14 Dec 2026, after DL87: "a scoring system", from the build menu's categories, the research before it and words in it, "not
meant to be some kind of overly complex system". Go-ahead the same day: "go ahead with the scoring version".

**How it was chosen.** `python scripts/joint-fields.py` (new) sorts every shareable project of the owner's game offline, from the patched Defs of
13 Dec 2026 (670 projects, 405 mods), both ways, and grades each against the 226 pinned projects with its own pin hidden. The game's flags (is it food,
a weapon, a work table) are read from XML, an approximation. A sweep of 648 sets of weights found a broad plateau near 190 of 226, so no one set is a
lucky fit; one of the best was taken.

| | The cascade (to 0.472.0) | The vote (0.473.0) |
| --- | --- | --- |
| The game's 124 pinned projects, pins hidden | 94 right | 109 right |
| Our 102 pinned projects, pins hidden | 78 right | 84 right |
| Other mods' 444 with no pin: general | 8 | 14 |

| Row | As built | Owner's choice |
| --- | --- | --- |
| DL89 | **A pin still decides; every other project's field is a vote** (`EvidenceVoteRule`, Framework 0.686.0; `JointFields.Voted`). Each kind of evidence casts one vote of its weight, shared between the fields it points to by how strongly: what it unlocks by the fields' tests (2), the architect tabs and thing categories of what it unlocks, by the fields of the pinned projects' things there, once three are (1.5), its name (2.5), its description, read for the first time (1.5), its neighbours in the tree (0.75). The research tab, whose vote added nothing in the sweep, is dropped. The winner needs 0.75, or the project is general. "launcher" and "rocket" move from engines and machines to arms | "go ahead with the scoring version" |

- **The four questions** (`designs.md`): it **lets** other mods' research be shared with the towns a player would expect; it **stops** nothing; it
  **changes** which town is worth asking for such a project; **outside it**, the towns' interests and the research net, which follow the same fields.
- **The agent's choices, for the owner to revise** [A]: every weight above (`jointFieldVotes` in the radio's rules Def, changeable in XML); three things
  before a tab or category leans; dropping the tab's vote.
- **Read by hand, of the 66 unpinned projects where the two first differed**: about 40 better (Vanilla Brewing's espresso and mixology, and Vanilla
  Cooking's soups, out of medicine and power into food; Vanilla Gravship's six into space; oil drilling out of signals into making), about 7 worse,
  mostly missiles (launchers then went to machines: hence the moved words), about 19 either way.
- **Cost, as built.** Once per game, with the passes it had: one more over the pinned projects' unlocks for each tab's and category's lean. Every
  answer is kept, none is saved, nothing runs again in play. **Not measured yet.**
- **Risk**: none. No setting is added; a town may be good at different fields after the update.
- **What a next game would need**: `EvidenceVoteRule` is game-free; another game's sorting would bring its own kinds of evidence and weights.

**Missiles to strategic weapons (Radio 0.475.1, Framework 0.688.1; the owner, 14 Dec 2026: "Fix the missile research going to arms instead of
strategic").** Three causes, read with `joint-fields.py`: machines' "engine" found "missile engineering" (Dead Man's Switch's three missile projects);
"missile" alone was an arms word only; and two of IRBM's projects read as space or engines by their descriptions, with nothing to say they sat on IRBM's
own tab. So: a test may list **whole words** (`wholeWords`), found only as themselves, and machines' "engine" and "engines" are whole words; strategic
weapons takes "missile" at 1.2, above arms' 0.8, and "re-entry" and "MIRV" with its warheads; and **the research tab votes again, at 0.5**, which put all
21 of IRBM's projects under strategic weapons and left the grade at 193 of 226 (it was dropped at 0 above because the sweep found it added nothing
overall). Projects with nothing to go on fell from 14 to 9. Air defence stays arms, as our own surface-to-air missiles are pinned.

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

**A seventh, put and answered on the Decisions page the same day** [O]: may mail to friendly towns, and research together with them, go by data radio as well as by satellite? Offered: **no, towns need a
satellite** (the agent's lean, as the owner said satellites "will be key here"); letters and pictures only; yes, all of it. The owner's answer: **"Yes, all of it"**. Built in
[0.175.0](#towns-by-data-radio-as-built-radio-framework-01750-3-dec-2026).

**An eighth, put on 3 Dec and answered on 4 Dec 2026** [O]: should faint voice lines count everywhere? The owner's answer: **"Everywhere"**, against the lean. Built in
[0.178.0](#faint-lines-everywhere-as-built-radio-framework-01780-4-dec-2026), where its options are.

## Who chose what

- **The owner's:** the exploration itself; research and record only; a record and a mock-up; all four kinds of traffic in depth;
  satellites as the key; microwave relay outposts; that it be strikingly visual; and the six answers above, among them a choice of all
  three speed rules and that what the radio already does follows its link fully.
- **The owner's, by the later cards of 3 Dec 2026:** the backbone next; one setting for speed and channels; dishes on every kind of site; all four loads on
  the backbone; three bands with real rain; all four kinds of data between their own colonies; paid pictures up to US$1.00; and the hard-core mode, in their own words.
- **The agent's, for the owner to revise:** "start from what is worth moving"; real rates with authored sizes; every size,
  shortfall, top speed, step and microwave figure; what slice 2 built of satellite mail, as its section lists; about 12 hops as the higher limit; today's 625 ticks as a swap's time on a clean
  link; the groups, the rows and their leans; the grades of risk; the order of slices.

- **The owner's, on joint research (3 Dec 2026):** the idea; that it be no plain exchange; that it be personal, made from seeds, and work with any
  mod's research; papers through a project's run and the folder for them; and the ten answers in [its cards](#the-cards-on-joint-research).
- **The agent's, on joint research:** rounds, measured bench work, every figure and its correction after the mock-up, the fields, the checks against abuse, three papers a project, 2% a
  paper, 24 papers a folder, and the order of its slices.
- **The agent's, in slices J1 to J5 and the research net:** what their sections list as added, chosen and changed from the record.
- **The owner's, on slice 6 (by card, 4 Dec 2026):** voice calls by far ground stations; satellites and radio relays for the road camera's picture; that the picture holds its channels while watched; nobody needed at the radio for the ambush bonus.
- **The agent's, in slice 6:** what its sections list, but for those four.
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
  ([reference checks](../radio/radio-reference-checks.md)).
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
- **S28.** Jont B. Allen, "How Do Humans Process and Recognize Speech?", IEEE Transactions on Speech and Audio Processing 2(4), 1994, pages 567 to 577, equations 29 to 33.
  [The author's copy](https://jontalle.web.engr.illinois.edu/Public/Allen-pdf/AllenHowDoHumans94.pdf).
- **S29.** National Telecommunications and Information Administration (United States), [Technical Report TR-13-495](https://its.ntia.gov/publications/download/TR-13-495.pdf), 2013, tables 2, 5 and 13.
- **S30.** International Telecommunication Union, [Recommendation ITU-R F.339-8](https://itu.int/dms_pubrec/itu-r/rec/f/R-REC-F.339-8-201302-I!!PDF-E.pdf), February 2013, table 1 and its notes 11 and 18.

**Not found, and so not claimed:** the tones of the old packet modem; the signal the fastest HF modem speeds need; a primary source
for the East–West route; a title for the ITU's recommendation on designing line-of-sight links.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): RMD1 and RMD16: what crosses the way out is a DL2 transfer, and the way-finder gives `DataWays` an end with no map.

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): a joint research result that is a thing, not research points (DL75). The owner answered card fc-culture-result on 24 Dec 2026: yes, as a new kind of result, given and not bought; noted beside "Nothing is traded". Design only.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): its research would fall in the field "genes and the mind" (DL82). A genome's sizes (about 4 MB as differences from a reference, about 775 MB for the reference; GN27) join the payload table when its slice `gn-s3` is planned.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): ways of joint research beyond the built ones (RW1 to RW8), research that pays differently (RW13 to RW18) and papers that mean what they show (RW19 to RW27). The owner's card 2 is noted beside "Nothing is traded", and DL74's coin flip beside its row. `JointResearch.Count()` and a paper's home author name a person by the pawn's `ThingID` text, which slice `sv-s2` now sorts as following the mind.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): DL31, and what is left of DL38 (beacons and broadcasts heard), are held by slice `si-s11`: a cable, a narrow beam and a very short sending as three honest ways to be hard to hear (SI46). DL79 stays with slice `rw-s22`, which now comes after `si-s2`, so a round overheard is kept as an intercept file (SI7).
