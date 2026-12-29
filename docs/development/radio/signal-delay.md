# Signal delay (14 Dec 2026)

**Status (30 Dec 2026):** Mostly built. **Built:** the delay on every link, showing it, and its rule for aiming through a picture.
**Not built:** the flight computer taking over when a link is too slow, and words about the moon's echo. **Waits on:** hands-on
control of aircraft from a station (row UA17), and a design for towns on other planets, which the owner wants.

## Read this first

- **The owner's guidance (14 Dec 2026): delay must not affect gameplay too negatively.** Every choice below is measured against it.
  The risk is not realism. It is **a curve that is too steep**, or **a penalty the player cannot see**.
- **Nothing on one map, or between nearby tiles, changes.** Light crosses a map, or the world between neighbouring tiles, in well
  under a millisecond, and one game tick at normal speed is about 16.7 ms. The rule is written so that those links come out at
  exactly no effect (LT5).
- **Delay only acts where something happens moment to moment**: aiming and landing by hand through a picture (LT3). Orders, mail,
  trade, the gazette and voice calls are limited by data speed, not delay, so they are left alone (a choice, with its reason, in
  [Where it shows](#where-it-shows)).
- **Hands-on is never worse than handing over.** Past the curve's end, the flight computer flies and aims at its own figure, which is
  the floor (LT4). A long link makes hands-on slower, never useless.
- **Delay slows; it hardly spoils.** People working through a delay "move and wait" (Ferrell, 1965): they move, then wait to see the
  result. So delay mostly makes aiming and landing take longer, with only a small loss of accuracy against moving targets (LT3). This is
  **the owner's choice** (14 Dec 2026, by card: "Mostly slower, a little less accurate").
- **No setting**: the owner's choice of 8 Dec 2026, "as physics dictates", with `dataSpeed` staying the only physics setting,
  **confirmed by card on 14 Dec 2026** ("No setting: physics"). The risk is graded low (below), so the shared rule asks for none either.
  If it feels too harsh in play, the curve is made gentler, not switched off.

## What the owner chose

| When | What | The owner's words |
| --- | --- | --- |
| 8 Dec 2026 | Signal delay follows physics, with no setting (UA24) | "It should be as physics dictates. If that's an issue with the underlying code, then fix it so the simulation is more life-like" |
| 14 Dec 2026 | Delay must not hurt play too much | "With the guidance that the gameplay shouldn't be affected too negatively by such a thing" |
| 14 Dec 2026, by card | How delay is felt: mostly slower, a little less accurate against moving targets (LT3) | "Mostly slower, a little less accurate" |
| 14 Dec 2026, by card | No setting, confirming 8 Dec against the shared rule on risky behaviours | "No setting: physics" |
| 14 Dec 2026, by card (LT7) | The hand-over stays at 2 s and LT4 is built, though no link in the game reaches it today | "Keep 2 s, build LT4" |
| 14 Dec 2026, by card (LT7) | The stacking cap stays at the picture's own worst, 50% | "Keep the cap at 50%" |
| 29 Dec 2026 (LT8) | Factions on other planets are reachable, by space radio, with signal delay; not left out | "Absolutely make them reachable by space radio, with signal delay!" |
| 29 Dec 2026 (LT8) | The delay between planets runs on the colony's clock, not the player's own minutes | "The colony's clock, definitely!", so that no player sits through "a 41 minute torture wait" |

The conversation that led here: the owner compared Starlink's round trip of about 25 to 40 ms with older satellite internet, and asked
whether our mods should have latency, and whether it would hurt play.

## The figures

All arithmetic, from the speed of light (299,792,458 m/s, `EmeRule.SpeedOfLight`) and heights already in our Defs. A round trip is
there and back.

| Link | Distance one way | One way | Round trip | Game ticks (round trip, normal speed) |
| --- | --- | --- | --- | --- |
| Across a map, or between nearby tiles | under 300 km | under 1 ms | under 2 ms | **under 1** |
| Low orbit, 400 km [authored height], overhead | 800 km, up and down | 2.7 ms | 5.3 ms | **under 1** |
| Low orbit, at the edge of a pass (2,290 km slant each side) | 4,580 km | 15 ms | 31 ms | **about 2** |
| Geostationary, 35,786 km, overhead | 71,572 km | 0.24 s | 0.48 s | **about 29** |
| Geostationary, low in the sky (41,121 km slant at the 5° floor, `orbitMinElevationDegrees`) | 82,242 km | 0.27 s | 0.55 s | **about 33** |
| Two geostationary, crosslinked at the widest the 100 km grazing limit allows (162°, 83,315 km), both ends at 5° | 165,557 km | 0.55 s | **1.10 s**, the longest the game makes | **about 66** |
| Moonbounce (EME), to the Moon and back to the same station | about 384,400 km | 1.28 s | 2.56 s, the echo of your own signal | **about 154** |

**Sending a frame takes time too.** A control frame of 64 bytes [A, from UA24] takes about **0.43 s** at the control link's
1,200 bit/s, and about **3 ms** at the full picture's 158 kbit/s. UA24 found that the slow control mode, more than distance, would make
hands-on flying sluggish. **This record answers that: hands-on control rides the picture link's speed** (LT1), because hands-on is
only allowed with a picture at all (the bands in [autonomous aircraft](../aircraft/autonomous-aircraft.md#three-bands-of-control-from-the-links-margin)).
At control speed alone the aircraft flies its mission itself and takes orders, which no delay of under a second harms.

**A relay that rebuilds the signal adds a frame's time; one that only passes it on does not** [A, physics]. A digital relay receives
a whole frame before sending it on, so each such hop adds the frame time. A satellite that repeats the signal as it hears it (a "bent
pipe", as real FM satellites are) adds only the light time. UA24 said "at every hop"; this is the agent's refinement of it, by physics.

## How the delay is felt (the curve)

Sources, and what we took from them (findings first, then our inference):

- **People notice delay from about 100 to 200 ms, and their speed and accuracy fall noticeably at about 200 to 300 ms**, with about
  400 ms where they stop adjusting their speed, in a 2025 study of teleoperated mobile robots (arXiv 2508.18074).
- **Operators "move and wait"** under delay: they move without feedback, then wait for the result (Sheridan and Ferrell, 1963; Ferrell,
  1965). Delay mostly lengthens the task rather than ruining it.
- **One telesurgery path-following study puts the limit for useful work at about 1.5 to 2.0 s** (SRI, via the search summary; the
  original not read: unverified).
- **A figure of 170 ms for tracking**, credited to Chen et al. in reviews, was found only second-hand: **unverified, and not used.**
- **Actions seen through the operator's own eyes are the most sensitive to delay** in games, and those seen from above the least
  (Claypool and Claypool, 2006). A colonist aiming through a drone's camera is the sensitive kind.

The curve [A], every figure in `RadioRulesDef` for tuning in play:

| Round trip | Aim and landing take | Accuracy against a moving target | What the player sees |
| --- | --- | --- | --- |
| Up to **0.2 s** (`delayFeltSeconds`) | as now | as now | Nothing in Plain; the round trip in Operator and Engineer |
| **0.2 s to 2 s** (`delayHandOverSeconds`) | longer, rising evenly to **twice as long** at 2 s (`delaySlowestAim`) | falling evenly to **0.8** at 2 s (`delayWorstAim`); a still target loses nothing | "Slowed by the delay: 0.5 s there and back, by the geostationary relay" |
| Over **2 s** | the flight computer aims and lands | the flight computer's own figure, the floor | "Fly by hand" greyed out, with its reason; a message when the computer takes over |

Worked examples, by that curve:

| Case | Round trip | Aim time | Moving-target accuracy |
| --- | --- | --- | --- |
| A truck's remote gun on the home map | under 2 ms | as now | as now |
| A drone through a low-orbit satellite | about 5 to 31 ms | as now | as now |
| A drone through a geostationary satellite, picture link | about 0.5 s | about 1.17 times | about 0.97 |
| The same through two digital relays at control speed | not allowed: no picture, so no hands-on | | |
| A drone at the Moon's distance (an idea only) | about 2.6 s | the flight computer | the computer's figure |

**Stacking is capped** [A]: delay's accuracy factor multiplies the coarse picture's (`PictureRule.Aim`), but the two together never fall
below the picture's own worst, `pictureWorstAim` (0.5 today). Jamming moves a link down the bands as it does now, and adds no delay.

## Where it shows

| Where | Delay acts? | Why |
| --- | --- | --- |
| Hands-on aim and landing of crewless aircraft (UA17) | **Yes** (LT3, LT4) | Moment to moment; the one place a player's choice of relay changes the result |
| Remote guns on trucks and remote turrets aimed through a picture | **Yes, same rule** (LT5) | The same path as the aircraft (`RemoteGuns.PictureAim`, `RadioNet.PictureAim`); on one map it comes out at no effect |
| Moonbounce contacts (`EmeRule`) | **Text only** (LT6) | The 2.5-second echo is a real thing hams hear; it costs nothing to say |
| Orders, recall, lost-link reports | No | Under a second changes nothing in a game whose hour lasts about 41 s at normal speed |
| Mail, data, trade, the gazette | No | Limited by data speed, which the links already model |
| Voice calls and talks with towns | No | A half-second gap is real, but nothing in RimWorld acts on it moment to moment |

## The four questions

- **What it lets the player do**: choose a relay for what it is good at: a geostationary satellite for cover that is always there, a
  low-orbit one or a ground relay for precise work by hand. It gives low orbit a real reason to exist.
- **What it stops them doing**: fine aiming and landing by hand over very long links (over 2 s there and back); there, the flight
  computer does it.
- **How it changes the way they play**: a player who wants to aim by hand far from home waits for a low pass, builds a ground relay,
  or lets the computer fly. Nothing changes on the home map.
- **What outside notices**: the colony, through the message when the flight computer takes over, and the round trip on the link sheet.
  **Other factions: nothing, as a choice**: their crewless flights use a lighter model with no hands-on aiming (UA20), so there is
  nothing for delay to act on.

## Risk and settings

| Behaviour | What the player can lose | Grade [A] | Its setting |
| --- | --- | --- | --- |
| Slower hands-on aim and landing over long links | A little accuracy against moving targets, and time; nothing at once, and shown before and while flying | Low | **None** [O]: the owner's choice of 8 Dec 2026, "as physics dictates", confirmed by card on 14 Dec 2026 |

## Relays

This record leans on [relays](radio-advice-and-relays.md#relays): **each hop of a relay chain adds its light time, and a digital relay
adds a frame's time** (LT1). Chains stay at most three hops, two relays (`maxRelayHops` is 3 hops; this line said three relays until LT7 checked it), so a chain adds at most three hops' worth. Satellites'
crosslinks are hops like any other. It needs nothing new of the relays themselves: only the slant ranges and modes the link evaluation
already has.

**Which relays rebuild the signal, as built in LT1** [A, each for the owner to revise; `RoundTrips.Rebuilds`]:

| Relay source | What it models | Kind | Adds |
| --- | --- | --- | --- |
| `SatelliteRelaySource` (every satellite) | A transponder in orbit | Repeats as it hears (a bent pipe) | Light time only |
| `RelayMastSource`, `RelayPostSource` | A relay radio; with the data relay fitted, a modem | Speech alone: repeats as it hears. With data: rebuilds | Light time; with data, a frame's time too |
| `HomeStationRelaySource` | A station with the repeater upgrade; with a data modem it sends data on | As the mast | As the mast |
| `VehicleRelaySource`, `AircraftRelaySource` | A vehicle's or aircraft's repeater kit, which passes speech alone | Repeats as it hears | Light time only |

The split is the one the road cameras already make (`RoadCameras.Search`: only data relays and satellites carry a picture), so a chain
that could carry hands-on control is judged the way it carries the picture.

## What the build found (LT1 and LT2, 14 Dec 2026)

- **Worked out only when shown**, as the hand-off leaned: `RoundTrips.Of` sums the hops the world link sheet already holds, while it is
  open, and the map sheet's tile sums one distance. Nothing sits in the link evaluation, so its cost in play is nothing; no `perf.py`
  recording was needed for LT1 and LT2. **LT3 will need one**, as "Its cost" says, once the aim reads the delay.
- **The two ends' own frame time is left out** [A]: it is the same on every link, a map's included, where at the picture's 158 kbit/s it
  would be 3 ms and break "nothing on one map shows a delay". Only relays that rebuild add it.
- **The hop that adds most** owns the frame time of the digital relay it leads into. The line names the hop by its two ends ("most of it
  between your colony and the satellite"), since a geostationary relay's delay is two hops of nearly equal length.
- **The map's sheet shows the round trip as a tile in Operator and Engineer**, always "under 1 ms" on one map; Plain never shows it there.
- One speed of light: `LinkDelay` reads `EmeRule.SpeedOfLight`.

## What the build found (LT3 to LT5, 14 Dec 2026)

- **Nothing in play aims by hand over a long link yet** [found]. Every hands-on aim through a picture today (a truck's remote gun, a
  drone's) goes through one map's radio net (`VehicleRadios.LinkOf`), where a signal takes under a millisecond. The far case the curve
  was designed for is UA17, hands-on from a station, which is not built. **The owner chose by card to build the hook now** (14 Dec 2026,
  over building UA17 first or holding LT3 to LT5): the curve, its figures and the path, with every result in play as before.
- **The curve is one game-free rule**, `HandsOnDelayRule` in the Framework core, with its four figures in `RadioRulesDef`
  (`delayFeltSeconds`, `delayHandOverSeconds`, `delaySlowestAim`, `delayWorstAim`), and the cap as `HandsOnDelayRule.Together`. Its tests
  hold LT7's cases (1.15 times and 97% at a geostationary relay overhead; 1.5 times and 90% at 1.10 s), and **LT5's: one map and two tiles
  apart give exactly no effect**.
- **The path**: a remote-control source gives the round trip and what it does on the link (`RemoteLink.RoundTripSeconds`,
  `DelayAimPace`, `PictureAimMoving`, from `RoundTrips.HandsOn`); the vehicle's comp keeps them with its picture, and `TurretPace` slows
  the aim (the warm-up before a shot) and, against a moving target, the accuracy. The radio source gives the straight line from the station
  on the vehicle's map. **UA17 has only to give its chain's round trip from `RoundTrips.Of` there.**
- **Moving or still is read at the pace's look, once a real second** [A]: a walking pawn or a moving vehicle is moving.
- **Shown**: a slowed weapon's reason, "aimed over a slow link, 0.55 s there and back", in the inspect line and the Systems tab, which now
  share one list of reasons (`TurretPace.Reasons`). In Plain too, as the other reasons are; it is in-world, no decibels.
- **Base turrets are left alone** [A]: a remote turret hangs on its station's feedline, so it is always on that station's map and its delay
  is always none. Its accuracy is read on every shot, so the curve is not added there for a figure that is always 1.
- **No seen-in-play note or test row yet** [A]: nothing in play can be long enough to show it, so a row could never be passed. Both come
  with UA17, which will be the first thing to make the delay felt.
- **Its cost**: one division and a multiplication more per remote vehicle at its rare tick, and two fields read at the pace's
  once-a-second look. No recording was taken: nothing new runs per tick, per frame or per shot, and on every map today the new figures are
  exactly 1. The recording "Its cost" asks for goes with UA17, when a far link first makes them differ.

## Its cost (the radio's performance rule)

- **What it touches**: each link evaluation that serves a picture, once per hop of its chain (three at most).
- **How often**: only when the link is evaluated already (`RadioNet.EnsureFresh`, the picture shares it already keeps). **Nothing runs
  every tick or every frame.** The aim factor is read where `PictureAim` is read now, from the same cache.
- **What makes it run again**: what makes the link run again now (a relay, a satellite's pass, a radio on or off).
- **Measured, never assumed**: a recording with `python scripts/perf.py` before and after LT1 and LT3, on the owner's colony, asking
  first. Expected: one sum per hop; to be confirmed by that recording.

## The rows

| Row | What | Built on |
| --- | --- | --- |
| LT1 | **The delay sum** in the one link-budget service: light time per hop from the slant ranges the evaluation has, plus a frame's time at the speed of the link carrying hands-on (the picture link) for each digital relay; a bent-pipe satellite adds light time only. Both directions; the round trip is their sum. Pure arithmetic, unit-tested | `src/PhobosRadio/Physics/LinkDelay.cs` (new, as UA24 planned); the speed of light kept once, `EmeRule.SpeedOfLight`, never copied |
| LT2 | **Shown**: the round trip on the link sheet in Operator and Engineer; in Plain only once it is felt (over `delayFeltSeconds`), in in-world words, naming the hop that adds most | `LinkSheet`; the display modes change only what is shown |
| LT3 | **Hands-on aim and landing, move and wait**: by the curve above, aiming and landing take longer, and accuracy against a moving target falls a little; capped together with the coarse picture's factor | `PictureRule.Aim`, `RadioNet.PictureAim`, `RemoteGuns.PictureAim`, `TurretPace` |
| LT4 | **Hand-over past the curve's end**: "Fly by hand" stays in view, greyed out with its reason ("Too slow a link to fly by hand: 2.6 s there and back"); the flight computer flies and aims; a message says so once | UA17's console; the shared rule that what is possible stays in view |
| LT5 | **Remote guns and turrets through relays**: the same rule on the same path; a test holds that every link on one map, and between neighbouring tiles, gives exactly no effect | `RemoteGuns`, `CompRemoteTurret` |
| LT6 | **The moonbounce echo**: a contact's text says how long the echo took, from the Moon's distance that day | `EmeRule` |
| LT7 | **The worst cases, in a mock-up running the real rules**, before LT3 ships: a geostationary relay with a coarse picture under jamming, at the curve's end; checked against the guidance that play is not hurt too much | The mock-up pages' practice of running the real rules |

**The steps [A]**: LT1 and LT2 first (the sum and showing it, which change no outcome); then LT7's mock-up; then LT3 to LT5 together;
LT6 at any time. Each on the owner's word, as the radio's slices are. **Done**: LT1, LT2, LT7, and LT3 and LT5 as a hook (14 Dec 2026).
**Left**: LT4 with UA17's console; LT3's far route, test row and recording with UA17; LT6.

## LT7: the worst cases in the mock-up (14 Dec 2026)

**The page**: [Signal delay worst cases](https://claude.ai/artifact/1TfyPhj4kB2ZaPsHfkNusB) (the owner's, private). It runs the game's own rules ported to
JavaScript: the speed of light, `SpaceSightRule`, `SatelliteOrbitRule.CrosslinkMetres`, `LinkDelay`, `PictureRule.Served` and `Aim`, and
jamming as power added to the noise floor. The LT3 curve and its cap sit on top, as designed. The spare signal and the jammer's strength are
inputs, not worked out from a map. **The model was checked outside the browser**: a Python sum written from the C#, and the page's own
model run in Node, agree on every case to a microsecond.

| Case | Round trip | Picture | Aim takes | Hits a moving target |
| --- | --- | --- | --- | --- |
| A truck's gun on the home map | under 1 ms | Whole | as now | as now |
| Low orbit, overhead / at a 5° pass edge (1,804 km slant) | 5.3 ms / 24 ms | Whole | as now | as now |
| Geostationary overhead, whole picture | 0.48 s | Whole | 1.15× | 97% |
| Geostationary at 5°, jammed to a coarse picture (LT7's case) | 0.55 s | Coarse, 42% | 1.19× | 50%, the floor |
| A ground relay that rebuilds, then geostationary at 5° | 0.56 s | Whole | 1.20× | 96% |
| Two geostationary, widest crosslink, coarsest picture | 1.10 s | Coarse, 40% | 1.50× | 50%, the floor |
| At the Moon's distance (an idea only) | 2.56 s | Whole | the flight computer | its own figure |

What it found, against the owner's guidance that delay must not hurt play too much:

- **The longest round trip the game can make is 1.10 s**, well under the 2 s hand-over, so **LT4 never acts on any link today**. The
  owner chose to keep 2 s and build LT4 anyway (by card): honest physics, cheap, and ready for anything longer later.
- **The most delay ever adds is 1.5× the time to aim and land**, at that worst link, with 10% off hits on a moving target and nothing off a still
  one. That is "mostly slower, a little less accurate", as the owner asked.
- **Under a coarse picture the cap swallows delay's accuracy cost**: the picture alone already sits at the 50% floor, so a jammed geostationary
  link aims slower but hits no worse. The owner kept the cap (by card).
- **A frame's wait is lost in the light time**: 8.1 ms even on the coarsest picture, against 0.55 s or more.
- **Jamming adds no delay**: it moves the link down the bands, and below a picture there is no hands-on aiming for delay to touch.

## LT8: towns on other planets (29 Dec 2026)

**The owner's direction [O]**: factions on other planets are reachable by space radio, with signal delay. The question put was whether to leave them
out of our mods or make them reachable only by space radio. Nothing here is designed yet: this section keeps the direction and the facts for the session
that designs it.

**Where such towns come from.** The Workshop mod [Universe: Interplanetary Exploration](https://steamcommunity.com/sharedfiles/filedetails/?id=3858351775)
by Patrick Schwarzer adds four planets and a moon as layers of the world, with ten factions that live only on the four planets. The owner is subscribed and
does not run it yet. Read in its version 1.18.4 on 29 Dec 2026, never seen running with our mods.

**Beside Hard Burn (added 29 Dec 2026).** The owner means to play with Hard Burn. Its own partner for other planets is Interstellar Framework, not
Universe; whether Universe and Hard Burn run together was open on 28 Dec 2026 (Hard Burn's author: "checking that mod now"). Hard Burn also has
one signal delay of its own, the answers of its arriving starship, by light time. The session that designs LT8 reads
[the Hard Burn review](../archive/hard-burn-review-2026-12-29.md) (HB13) and both planet mods first.

**The delays its own distances give.** It keeps a fixed orbit radius and angle for each planet, and the planets do not move along them. The radii read as
astronomical units, with the home world at 1.05; **that unit is our inference, not the mod's word**. The arithmetic is ours:

| From the home world to | Distance | One way | Round trip | Round trip in play, on the colony's clock (normal speed) |
| --- | --- | --- | --- | --- |
| The moon (its distance taken as our own Moon's) | 384,400 km | 1.28 s | 2.56 s | about 2 ticks |
| Esper | 0.74 au | 6.2 min | 12.4 min | 515 ticks, about 9 s |
| Ignar | 1.26 au | 10.5 min | 21.0 min | 875 ticks, about 15 s |
| Kryos | 1.66 au | 13.8 min | 27.6 min | 1,150 ticks, about 19 s |
| Lumis | 2.46 au | 20.4 min | 40.9 min | 1,703 ticks, about 28 s |

**What it changes in this record.** [Where it shows](#where-it-shows) leaves voice calls, mail and trade alone because no link is longer than about a second.
**Between planets that reason no longer holds**: nobody can talk back and forth over a round trip of 12 to 41 minutes. A call becomes a message sent and an answer
waited for. Everything on the home world and in its orbit stays as it is.

**Which clock: the colony's own [O]** (answered 29 Dec 2026, so no card asks it again). A message between planets is timed as the colony's clocks would time it, where an
hour is 2,500 ticks: the answer from Lumis comes in about half a minute of play at normal speed, and sooner at a faster one. The other way, a second as 60 ticks,
would have kept the player waiting 41 minutes. **The hands-on curve keeps its own count** of 60 ticks to a second, as a hand on the controls feels it [A].

**What our code does today [found, by reading]**:

- `SpacePath.Pairs` lets two places talk on one layer, or one on the ground and one in orbit. **Two planets are never a pair**, so no radio of ours reaches them.
- `WorldPlaces.TilesApart` is infinite across layers, so raids, raid reach, war fronts and border tensions leave them out already.
- `WorldPlaces.OnSurface` means "not in space", so it is true on another planet: `WorldComponent_PhobosSkies.PlaceStations` would put radar stations there.
- `WorldWarKeeper.DrawBlocs` takes every faction, so one from another planet could join a bloc and never have a front.
- `JointResearch.BestInWorld` counts every town's technology, whatever its planet.
- **Not read**: the living economy, client states, treaties, the gazette, power lines' customers and merchants.

**For the design to settle**: what a station needs to be heard that far (dish, power, band, and how slow the data is, from the one link budget); whether a planet
is below the horizon for part of the day; what may be done over it (mail, trade, joint research, treaties) and what may not; what a mod that gives no distance falls back
on; and how it is read without tying us to one mod. The designs it meets: [radio from orbit](../archive/radio-from-orbit.md) (which pairs may talk), [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md)
(the way-finder should carry the delay), and the hands-on hand-over (LT4), which every such link is past.

## Still open

**For LT3: the delay along the way control really takes** [A, 14 Dec 2026]. LT1 sums only the hops a link sheet holds. LT3 needs the same
sum where the picture's way is chosen (`RadioNet.PictureAim`, `RemoteGuns.PictureAim`, the road camera's search), worked out when that way
is, never every tick. If the planned way-finder of [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md) (RMD16 to RMD20) is built first,
each way it returns should carry its round trip from `RoundTrips` and `LinkDelay`, so there is one delay sum, not two.

Both questions put on 14 Dec 2026 are answered (above). Left for play: the curve's four figures (`delayFeltSeconds` 0.2 s, `delayHandOverSeconds` 2 s, `delaySlowestAim` 2, `delayWorstAim`
0.8), all authored from the sources above.

## Sources

- Sheridan, T. B. and Ferrell, W. R., "Remote Manipulative Control with Transmission Delay", *IEEE Transactions on Human Factors in
  Electronics*, HFE-4 (1), 25-29, 1963 ([index record](https://scilit.com/publications/840726ddb5774e1378b94cdd73ffbd23)); abstract
  only read.
- Ferrell, W. R., *Remote manipulation with transmission delay*, NASA TN D-2665, 1965, and the MIT doctoral thesis of the same title,
  1964 ([MIT DSpace](https://dspace.mit.edu/handle/1721.1/11065); a related [NASA NTRS record](https://ntrs.nasa.gov/citations/19640028459),
  which of the two it holds not checked): the "move and wait" strategy, as later NASA papers describe it.
- *The Effects of Communication Delay on Human Performance and Neurocognitive Responses in Mobile Robot Teleoperation*, 2025
  ([arXiv 2508.18074](https://arxiv.org/abs/2508.18074)): the 100-200, 200-300 and 400 ms figures.
- Claypool, M. and Claypool, K., "Latency and Player Actions in Online Games", *Communications of the ACM* 49 (11), 2006
  ([CACM](https://cacm.acm.org/?p=1673); [WPI technical report](https://ftp.cs.wpi.edu/pub/techreports/pdf/06-13.pdf)): first-person
  actions the most sensitive.
- SRI, *Determining the Threshold of Time-Delay for Teleoperation Accuracy and Efficiency in Relation to Telesurgery*
  ([SRI](https://sri.com/?p=8282)): 1.5 to 2.0 s; **unverified**, the original not read.
- Heights: geostationary 35,786 km (`mods/PhobosRadioFramework/Common/Defs/Satellites.xml`); low orbit 400 km [authored] and its
  2,290 km slant, from [radio between the ground and orbit](../archive/radio-orbit-and-satellites.md).

## Who chose what

- **Owner**: delay as physics dictates, with no setting (8 Dec 2026, UA24; confirmed by card, 14 Dec 2026); that it must not hurt play
  too much (14 Dec 2026); mostly slower, a little less accurate (by card, 14 Dec 2026).
- **Owner, 29 Dec 2026**: factions on other planets reachable by space radio, with signal delay, on the colony's clock (LT8).
- **Agent's choices [A]**: the curve and its four figures; hands-on riding the picture link's speed;
  a frame's time only at digital relays; the cap on stacking; the hand-over floor; which uses are left alone; the low grade; the steps.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X28: voice at a networked desk through a satellite carries the same delay.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV3: a needlecast would be the first hands-on work over a far link, on `HandsOnDelayRule` and the round-trip sum. Nothing in UA17's plan changes. [Its plan](../other-mods/altered-carbon-plans.md#a-cast-on-our-links-sv-s4) (28 Dec 2026) takes this record's curve as it stands, so SV3's own bands are dropped.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): listening across delay: what is heard from far off is already old, and the screen says how old, most of all for the towns on other planets (LT8). No row here changes.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (14 Dec 2026):** LT1 (the delay sum) and LT2 (showing it) built in Radio Framework 0.461.0, changing no outcome; LT7's mock-up made and
checked (14 Dec 2026, [below](#lt7-the-worst-cases-in-the-mock-up-14-dec-2026)), the owner keeping the curve as designed; LT3 and LT5 built
as a hook in Framework 0.687.0 and Radio 0.474.0 (the owner's card, 14 Dec 2026: no link that aims by hand is long enough to feel yet, so
every outcome in play is as before; [below](#what-the-build-found-lt3-to-lt5-14-dec-2026)); LT4 waits for UA17's console; LT6 designed, not built. It designs in full the delay row of
[autonomous aircraft](../aircraft/autonomous-aircraft.md) (UA24), which the owner chose on 8 Dec 2026, and takes the owner's guidance of
14 Dec 2026 that it must not hurt play too much. **The owner answered both open questions the same day**: mostly slower, a little less
accurate; and no setting. LT1 and LT2 have a [hand-off](../archive/signal-delay-handoff.md) (14 Dec 2026). **LT8, towns on other planets by space
radio, is the owner's direction of 29 Dec 2026**: written down with its facts, not yet designed ([below](#lt8-towns-on-other-planets-29-dec-2026)).
