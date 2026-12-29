# A satellite planner: when to launch, and what the colony needs (6 Dec 2026)

**Its screen is replaced by [launch control](../space/launch-control.md)** (Radio 0.538.0, 22 Dec 2026): what the planner showed and did is there, and the
services below (needs, cover, windows, plans) are what launch control reads. The status below is as it was.

**Status (6 Dec 2026):** **SPL1 to SPL4 are built** (Radio 0.235.0, test row 1955, the owner's go of 6 Dec 2026 for the whole round);
**SPL5, SPL7 and SPL10 are built** (Radio 0.238.0 and Framework 0.484.0, slice 15, test row 1959; a `perf.py` recording with the planner
open over a fleet is owed, before and after); **SPL6 and SPL8 are built** (Radio 0.239.0, slice 16, test row 1960; SPL6's towns, aircraft and telescopes in Radio 0.256.0, row 2003, on the owner's card "Now"); **SPL9 and SPL11 to SPL13 are built**
(Radio 0.240.0, slice 17, test row 1961). **A place already covered all day says so** (Radio 0.316.0, test row 2091: the owner saw every window
read "24 h, gap 0" over Amber Anchorage, which the geostationary DO-2 covered all day; the windows now show the trial's own hours too, and are
ranked by them when the cover ties). Every row is built; what each left out is in its row. Each later slice comes in the round's order. The planner's map
leans on the world map kit in [three frameworks to gather](frameworks-to-gather-2026-12-06.md).

The owner, 6 Dec 2026 [O]: **"I would like to make a planner of some kind for the satellite viewer so that the player can have an easier
time of when to plan launches, outline what their needs are currently and in the future, etc. those sorts of things."**

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [S] a figure from a named source;
[authored] a gameplay figure of ours.

## Before you start

- **The satellite viewer today is the passes window** (`Window_SatellitePasses`, `src/PhobosRadio/Space/Window_SatellitePasses.cs`): a
  card per satellite and place with a sky arc, the pass's height and length, and data per pass and per day. **No map, no track over the
  ground, no footprint, no choice of orbit.**
- **The launch heading is random** (`Satellites.PutInOrbit`, `src/PhobosRadio/Space/Satellites.cs:388-395`), though the satellite's
  own `Launch` already takes a heading.
- **The planet does not turn under an orbit today** (`SatelliteOrbitRule`, `src/PhobosFramework/Space/Rules/SatelliteOrbitRule.cs`): a
  satellite's track over the ground is fixed for ever, so a place gets a pass every lap or never. With fixed tracks, *when* you launch
  barely matters (only the spacing of two satellites on one track); *where the rocket happens to head* decides everything, and the
  player has no say.
- **Nothing sums cover across satellites**: no gaps over a day, no "worn by" date, no launch window. The battery wears 1/240 a day and
  a satellite is worn below half (`Satellites.cs:202-223`, setting `satellitesAge`), so a worn date can be worked out.
- **The game's globe never turns on screen**: the sun goes round it. Turning the ground under an orbit is the same as turning the orbit
  the other way about the planet's axis, so nothing on the globe moves; only the satellite's path shifts, and day and night stay as
  they are.

## The owner's cards (6 Dec 2026)

Each card as put: the chosen option first, then the others.

| Card | Chosen | Not chosen |
| --- | --- | --- |
| **Does the planet turn under an orbit** | **The planet turns**: tracks drift west each lap and repeat daily (the lap settings of 90, 180, 360 and 720 minutes all divide a day evenly). One satellite visits most of the world a few times a day; unbroken cover takes a constellation. The planner shows real launch windows. It changes how the built (untested) satellites behave; passes stay cheap because a day's passes are worked out once and kept | **Tracks stay fixed**: keep today's model; the planner lets you pick the heading, draws the track and footprint before launch and sums the cover; "when to launch" is only about spacing. **A setting, fixed by default**: both models; twice the testing, and the planner explains two behaviours |
| **Mock-up pages** | **None** [O] (the jammer console's record has the owner's words) | A page for the planner; for the jammer console; both |

## The turning planet (SPL1 to SPL4)

| Row | What | Notes |
| --- | --- | --- |
| SPL1 | **The ground turns under each orbit** | Each lap, the track moves west by 360° × (lap ÷ day): 22.5° for a 90-minute lap, 90° for a 360-minute lap (the default). Since every lap setting divides a day, **a track repeats exactly each day**. In `SatelliteOrbitRule` (game-free, with tests): the orbit's two axes turn the other way about the planet's axis by the time since launch. A real orbit also slowly swings (the Earth's bulge turns its plane); that is left out, a labelled simplification [A] **Built (Radio 0.235.0)**: `SatelliteOrbitRule.Turn`, `TurnRadians` and a `Direction` over the turning ground; the satellite's place on the world map, the bearing a mount waits at, and every pass read the turned orbit. The planet turns eastward about +Y once a day (`GenDate.TicksPerDay`), so a track moves west; tested: 22.5° a lap on the 90-minute lap, and on each of the four. A lap that did not divide a day would repeat when laps and days first agree, or past ten days after the whole laps nearest a day [A]; no setting offers one. |
| SPL2 | **A geostationary satellite stays put** | Its lap is a day, so it already turns with the ground; nothing changes for it **Built**: a geostationary satellite's place is its fixed point, untouched; its track is `SkyTrack.Fixed` as before. |
| SPL3 | **A day's passes, kept** | With the planet turning, each lap's pass over a place differs, but each day repeats. So a day's passes for each satellite and place are worked out once, kept, and read for every later day; rebuilt only when a satellite is launched, dies or revives, a place is added, or the lap setting changes **Built (Radio 0.235.0)**: `SkyTrack` finds a day's passes when made (360 looks a lap through the day, each edge narrowed by halving 40 times, each top by a golden-section search) and `SatelliteSky.Track` keeps each satellite's track over each place a day, keyed by satellite, tile and lap, so a new satellite, place or lap is found afresh. What is kept is the way alone, so a death or revival needs nothing found again (the figures follow the link as before). `SkyFigures` sums each pass once, gives a day's total, and finishes long mail by whole days. The passes window shows the card's own pass (its highest, what it carries) and a day's sum; it orders by a day's take. A pass shorter than a look (about 15 s on the 90-minute lap) may be missed [A]. With no day given, the track is the closed form of before, so every figure of the still planet is unchanged (the 935 rule tests). |
| SPL4 | **Satellites already in a save** | Their orbit's turning starts from the moment the new version loads [A], so each is where it was, and its track begins to move from then. A letter explains once: tracks now drift, and the planner shows what each covers **Built (Radio 0.235.0)**: a saved turn start (`PhobosSatTurnFrom`), the launch for a new satellite; one loaded without it starts turning at that load, where it stands, and one letter ("Satellite tracks now drift") says so after the load. |

## The planner (SPL5 to SPL13)

A window on the UI kit, opened from the passes window, the silo and a satellite on the world map. Its pages [A]:

| Row | Page | What it shows and does |
| --- | --- | --- |
| SPL5 | **Globe** | The world map in planner view (world map kit, GAT1): each satellite's track for the next laps and its footprint now, coloured by kind; geostationary ones as a fixed footprint; the colony's places and needs marked. A click on a track selects its satellite **Built (Radio 0.238.0): `Window_SatellitePlanner`, opened from the passes window, the silo and each satellite (its icon owed to a night run; the passes picture stands in, as the kit's fallback). The globe view lists each satellite in its kind's colour, with its height and footprint, and while open `SatellitePlannerGlobe` draws on the world map each moving satellite's next two laps (120 points a lap, every 250 ticks) and every footprint now (`SkyTrack.WidestAngle` at the rules' least elevation), with the homes and ground stations marked. **A click on a satellite itself selects it, not anywhere on its track [A].** Needs (the colony's needs marked) come with SPL6.** |
| SPL6 | **Needs** | Every place and use that wants a satellite: homes and outposts, far ground stations and towns the colony trades with (`SatelliteReach`), aircraft (RV4 in [every radio counts](radio-everywhere.md)), mail and data (per day), the telescope in orbit. For each: what it needs (voice, data a day, mail) and what covers it now (hours a day, the longest gap). **Future needs**: the player adds a planned place (a tile picked on the globe) and what it will need **Built (Radio 0.239.0): a Needs view over the next day [A]: the player's settlements and far ground stations, talk (satellites that relay calls) and data (those that carry it) apart, each as hours covered and the longest gap; a ground station needs data only. Planned places, picked on the world map and marked there, with talk and data ticks, are saved (`WorldComponent_PhobosSatellitePlans`, the player's own data). **Towns, aircraft and telescopes built (Radio 0.256.0, Framework 0.501.0; the owner's card of 6 Dec 2026, "Now"), in `SatelliteNeeds`: a town is one a standing mail order names, where no ground way joins it to the home that orders [A], or a planned place on another faction's town (shared with the nearest home); an aircraft is one the hourly look found aloft (`LastHeard.Aloft`), with talk only [A]. Both count the hours one satellite sees both ends (`SpanRule.Overlap`); a way through two satellites is not counted [A]. A telescope counts the hours it is over a home or a far ground station, whether or not that station has a data modem [A], and is short only when its longest gap is longer than its memory holds (`SkySurveyRule.HoursItHolds`). Cost: as the needs before, plus a second place's kept passes for each town and aircraft, while the view is open. Not yet: mail and data in megabytes a day** [A]; hours are the first measure.** |
| SPL7 | **Cover over a day** | A time strip per place, a bar per satellite when it is up, gaps marked; the constellation's sum on top **Built (Radio 0.238.0, Framework 0.484.0): the next 24 hours from now [A], for each home and far ground station, a strip per satellite from its kept day of passes (`SatelliteSky.Track`), all of them together on top with the gaps in red, hours covered and the longest gap (`SpanRule` in the core, with tests; `KitTimeStrip` in the kit). Dead satellites are left out; a worn one silent in shadow is still drawn as up [A].** |
| SPL8 | **A trial satellite** | Pick a kind, a silo, a heading and a launch time: its track and cover drawn as a ghost on the globe and the strips, and what it adds to each need **Built (Radio 0.239.0): `TrialSatellite`: kind (every satellite Def), silo, heading in 15-degree steps and launch in whole hours, by buttons and the arrow keys. Its orbit is the real rule's (`SatelliteOrbitRule`; `SatelliteSky.TrackFor`, moved out of `Track` so a real and a planned satellite are one sum, the figures unchanged). Drawn pale on the world map from its launch, a pale bar on each cover strip with the sum with it, and what it adds to each need. Never saved [A]; it lives while the planner is open (saved plans are SPL11).** |
| SPL9 | **Launch windows** | Given what the trial satellite should do (cover a place, fill a gap), the times today when a launch from that silo gives it (they come back each day); a letter before a window, and an order on the silo to launch at the window **Built (Radio 0.240.0): **found on the way: in this model a satellite's track over the ground depends on its silo and heading alone** (the ground turns under it from its launch, as a real orbit launched from one site on one heading always starts over that site), so launching later only moves its passes later in the day. A window is therefore about the satellites already up: `LaunchWindows.For` steps through a day (15 minutes [authored], `satelliteWindowStepMinutes`) and ranks the times by the hours a day the chosen place is covered together with the others that carry the same (talk, or data for a satellite that relays no calls), then the shorter longest gap; the best three, an hour apart, each with Try it and Plan it. They come back each day. The letter comes `satelliteWindowLetterHours` (2 [authored]) before; the order to launch at the window is SPL11's.** |
| SPL10 | **The fleet** | Each satellite's battery, the day it will be worn (from the wear rule) and the rough time it may last after that (the death rule's mean, labelled as a mean), replacements due on a calendar **Built (Radio 0.238.0): battery, life line, the day it will be worn (`SatelliteLifeRule.DaysUntilWorn`, with tests) as a date at the first home's longitude, and for a sound one the death rule's mean after that, labelled as an average; soonest first, so the list is the replacement calendar. With Satellites age off, it says batteries do not wear.** |
| SPL11 | **The plan** | Planned launches (kind, silo, heading, window), kept with the save (the player's own data, not derived) **Built (Radio 0.240.0): `PlannedLaunch` in `WorldComponent_PhobosSatellitePlans` (kind, silo, heading, slot, window, order; saved). Looked at every 250 ticks: a letter before the window; at the window, with its order on, the silo launches if `LaunchRefusal` allows and it is loaded with that kind (`CompSatelliteSilo.LoadedKind`), else a message says why; a plan not launched waits for the same window the next day [A]. A plan whose silo is gone is dropped with a message.** |
| SPL12 | **Choosing the heading** [A] | The planner chooses it; a launch from the silo's own button, without the planner, keeps today's random heading. The inclination can never be below the silo's latitude, as in life: an orbit through the silo always has at least that tilt **Built (Radio 0.240.0): the trial's heading (15-degree steps; **Choose the best heading** tries all 24 for the chosen place) goes with a planned launch to `Satellites.Launch(silo, heading, slot)`; the silo's own button still launches a random heading, with the random draw unchanged. `SatelliteOrbitRule.InclinationRadians`, with tests: due east is inclined exactly by the latitude, and no heading less, so the rule holds by itself.** |
| SPL13 | **A geostationary slot** [A] | Chosen by longitude within reach of the silo [authored reach], not only the silo's own **Built (Radio 0.240.0): a geostationary trial has a slot instead of a heading, in 5-degree steps up to `satelliteGeoSlotReachDegrees` (60 [authored]) east or west of the silo; `WorldObject_PhobosSatellite.Launch` takes it (`GeoSlot`), 0 being the silo's own longitude as before.** |

## The four questions

- **Lets the player** see where each satellite goes, what each place needs and gets, try a satellite before building it, and launch it
  at the moment that serves the colony best.
- **Stops them** covering everywhere with one satellite: with the planet turning, unbroken cover takes several, well spaced.
- **Changes** satellites from a lucky shot into a plan: a constellation built over time, replacements before the old ones wear out.
- **What outside notices**: the colony's radios and mail (passes change through the day); far towns and ground stations reached by
  satellite; the game's letters (launch windows, the one-time letter for older saves).

## Risk

The turning planet changes service in older saves: a place that had a pass every lap now has passes a few times a day. Nothing the
player owns is lost or harmed, so no setting [A]; the letter (SPL4) and the planner explain it.

## Cost

- **A day's passes** (SPL3): one lap sampled 360 times (as `NextPass` did; it is gone, Radio 0.235.0) for each lap of the day, for each satellite and place:
  16 laps × 360 = 5,760 samples a pair for 90-minute laps, 4 × 360 for the default. Worked out when first asked and kept; for a large
  fleet the work is spread over ticks [A]. Never per tick.
- **The planner** draws only while open; tracks on the globe only while its globe page is shown.
- **Launch windows** (SPL9) are searched when asked, over one day's launch times at a coarse step, then refined [authored].
- **Owed before building**: a `python scripts/perf.py` recording with the planner open over a fleet (ask the owner first).
- **The turning planet as built** (Radio 0.235.0): reasoned, not recorded. A turning track costs 5,760 looks on the 90-minute lap and 1,440 on
  the default, four sines and cosines each, and about 30 more for each pass's rising, setting and top: under a millisecond a pair, once a day
  for each satellite and place asked about. Every other read is a short walk through a few kept passes. **perf recording owed, before and
  after**, with a fleet over several homes (ask the owner first).

## An order of slices [A]

1. **The turning planet** (SPL1 to SPL4), with its tests and the letter: it changes built behaviour, so it comes alone and is tested first.
2. GAT1 (world map kit), then **the globe and cover** (SPL5, SPL7) and **the fleet** (SPL10).
3. **Needs** (SPL6) and **the trial satellite** (SPL8).
4. **Launch windows and the plan** (SPL9, SPL11 to SPL13).

## Links

- **[Launch control](../space/launch-control.md)** (20 Dec 2026, design only): the planner's screen is to be replaced by one screen for every
  launcher, keeping this record's sums. It recorded a fault in SPL8 and SPL11 as built: every silo on a home read alike, so a plan was
  tied to a silo blind (LC1 to LC6). Its first slice put that right in this planner (Radio 0.535.0).
  Its second replaces SPL11's plan tied to a silo: a plan names a home and a satellite, is saved in the Framework, and a held launch goes when
  the hold clears (Radio 0.537.0, Framework 0.846.0).

- **[Mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X38: a device's page says when the next pass gives it a way home.
- [Radio to orbit and satellites](radio-orbit-and-satellites.md): the orbit rule, the silo, ageing.
- [Talking to orbit: gear](radio-orbit-gear.md) and [data over the radio](radio-data-links.md): what each satellite carries.
- [Radio advice and relays](../radio/radio-advice-and-relays.md#relays): satellites are relays; this record needs nothing new from them, only
  their cover through the day.
