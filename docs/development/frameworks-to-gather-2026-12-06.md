# Three frameworks to gather, after the UI kit (6 Dec 2026)

**Status (6 Dec 2026):** the round is being built in its order, on the owner's go of 6 Dec 2026 for the whole round; what each slice
delivered is in [the order](#the-order)'s Built column. Rows not marked built are not built yet; GAT12 and GAT13 are built too (see their "as built" sections). Each part waits for the owner's word, and each is built
before the features that lean on it (GAT1 to GAT11 below; GAT12 to GAT14 are realism for the over-the-horizon radar, added on the
owner's word). **Building any slice of the 6 Dec 2026 research round? Start at
[the whole round in one order](#the-whole-round-in-one-order-for-the-sessions-that-build-it)**: 36 slices across six records.

During a research round on radar, jammers, satellites and fittings, the owner asked: **"Is there anywhere worth unifying under one
Framework, like what we've just done with the UI kit?"** [O] The same round's five feature records lean on what is gathered here:
[radar on the move](archive/radar-on-the-move.md), [aircraft countermeasures](archive/aircraft-countermeasures.md), [radio jammers](archive/radio-jammers.md),
[the satellite planner](archive/satellite-planner.md) and [the depth of vehicle fittings](archive/vehicle-fittings-depth.md). The UI kit's own record is
[ui-kit-2026-12-06.md](ui-kit-2026-12-06.md); this record follows its shape.

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise.

## Before you start

- **The emitter model (GAT5 to GAT8) rewires built code that is not yet tested in game**: jamming as radio noise, radar by the sum,
  burn-through. Every step keeps behaviour exactly as it was, proved by the rule tests giving the same figures before and after, and is
  measured with `python scripts/perf.py` before and after (ask the owner first, as for every recording).
- **The radar sum lived in the radio** (`src/PhobosRadio/Physics/RadarRule.cs`, until GAT6 moved it to the Framework core on 6 Dec 2026), so the vehicles cannot reach it: D'thorga Framework's
  vehicle code does not depend on the Radio Framework. That is why the aircraft radar is a flat factor today. Moving the sum to the
  Framework core (`src/PhobosFramework/Rules/`, beside `BurnThroughRule` and `OrbitRule`, which are already there) is the first step.
- **What every vehicle device's running costs need already exists**: the electrical model burns engine fuel through the alternator
  for every load while the engine runs (`CompPhobosVehicleSystems.cs:1484`, `:3006`, `:3035`), drains the battery with the engine
  off, and a halted convoy idles its engines on the world map (`Powertrain.cs:1164`, CaravanIdling). `WearRole`
  (`CompPhobosVehicleSystems.cs:2922`) wears a part by its role. Only wear by running hours is new.
- **Nothing here changes what another author's vehicle looks like** (the owner's rule on other authors' art): the world map kit
  draws marks of ours over the globe, never over their pictures.

## The owner's card (6 Dec 2026)

Asked with four candidates found in the code; several could be chosen.

| Chosen | Not chosen |
| --- | --- |
| **World map kit** (recommended): one way to draw marks, labels, arcs, rings and patches on the globe, with a click to jump or select | **Effects kit**: particles that live on their own, layered glows, moving lights, trails and sounds in the Framework's effects (`src/PhobosFramework/Effects/PhobosFx.cs`). Not chosen: the countermeasures' new looks stay within today's effects code ([aircraft countermeasures](archive/aircraft-countermeasures.md)) |
| **One emitter model**: one model for anything that transmits or senses | |
| **Devices on vehicles**: one adapter so a colony device's logic runs from a vehicle, with its place, power, fuel and wear | |

**A fifth step needed no card**, as the plain next step of the UI kit [A]: the radio's picture-drawing pieces become public parts of
the kit (GAT11).

## What is scattered today

| What | Where it is done today | Why it matters now |
| --- | --- | --- |
| **Drawing on the globe** | 8 files, each its own way: `RadarWorldView`, `RadarSiteView`, `BackboneView`, `WorldCoverView` (radio); `ReachDrawing` (radio's vehicle tie-in); `Rounds`, `WorldComponent_PhobosCaravanReach` (vehicles); `WorldDrawLayer_PhobosPowerLines` (Framework). `WorldArcs` (great-circle arcs and rings) sits in the radio, out of the Framework's reach | Radar contacts, satellite tracks and footprints, jammer reach rings and a vehicle radar's range all need marks, labels and clicks |
| **Jumping the camera** | 27 files call `CameraJumper.TryJump` or `TryJumpAndSelect` themselves | The radar scope needs it for every contact, including simulated ones with no world object |
| **A jammer** | Three shapes: `JamField` (`src/PhobosFramework.Vehicles/Service/JamFields.cs:18`), `RadioJammer` and `WorldRadioJammer` (`src/PhobosRadio/Services/RadioJamming.cs:12`, `:35`), and the radar's jam fields (`RadarTargets.RegisterJammers`, `src/PhobosRadio/Services/RadarPicture.cs:179`), each registered its own way (`src/PhobosRadio.Vehicles/VehicleRadios.cs:70-76`) | Jammer buildings, chosen frequencies and being found would each need adding three times |
| **"Does this radar see it"** | Four places: `CompRadar.SeesMetres` (colony radars), `EnemyRadars.Sees` (other factions' stations), `AirCombat.RadarSeesAt` (aircraft, a flat check), and the SAM batteries (`src/PhobosRadio/Services/AirDefence.cs`) | A carried radar, the warning receiver and countermeasures against our SAMs all need the one sum |
| **A device on a vehicle** | Each fitting is its own flat copy of what its colony twin does (the radar kit gives back aim; no weather kit; litter oxygen apart from Medical's) | [The depth of vehicle fittings](archive/vehicle-fittings-depth.md) finds the cheapest deepening is sharing the colony's code |
| **Picture-drawing pieces** | The waterfall and spectrum curve are private to one tab (`ITab_RadioWaterfall.cs:198-415`); the radar plan display is inside `Dialog_RadarScope`; the sky arc is in `SkyArc` | The jammer console, a vehicle's radar scope and the satellite planner all draw the same kinds of picture |

## The rows

### The world map kit (GAT1 to GAT4)

| Row | What | Notes |
| --- | --- | --- |
| GAT1 | **Marks on the globe**: a blip or icon, a label (always, on hover, or for the selected home), a hover card, an arc, a ring, a patch (a rough place about a tile wide), a line from a home | In the Framework beside the UI kit (`src/PhobosFramework/Kit/` or a `WorldKit` folder next to it [A]), held apart by the same test as the UI kit. `WorldArcs` moves into it. Names promised to other modders from its first version, as the UI kit's are. **Built 6 Dec 2026** (Framework, unreleased): in the kit's own folder and namespace (`src/PhobosFramework/Kit/`, `Phobos.Framework.Kit`), so `tests/test_ui_kit_apart.py` holds it apart with the rest [A]: `KitGlobe` (arcs, rings, lines, marks, jumps), `KitGlobeMark` (a blip or a patch, label shown never, on hover, for the selected home or always, hover card, click), `WorldComponent_PhobosKitGlobe` (drawing and clicks; labels shown always are capped at 12 a frame, lowest order first [A]). `WorldArcs.Arc` and `Ring` moved into it, and their seven callers with them, drawing exactly as before. Code guard `world-kit` refuses new globe drawing outside it; the drawers built before it are named exceptions until slice 7. Three more drawers than the record's eight were found by the guard: `LineButtons` (power lines), `WatchStation` (skies) and `TelescopeSenders` |
| GAT2 | **Click to go there**: a click on a mark selects it; any screen can ask the kit to jump to a world object, a thing, a tile or a point on the globe. **Built 6 Dec 2026** with GAT1 (Framework, unreleased): `KitGlobe.JumpTo` (a point, a tile, a `GlobalTargetInfo`) and `KitGlobe.Select`; `WorldObject_PhobosKitMark`, Def `PhobosKitSelectedMark` with `saved` false, made at the first selection, moved to its mark by key once a frame while selected, and taken off the globe once nothing selects it | **One reusable "selected mark" world object** follows whatever mark is selected, so the game's own info pane, inspect text and buttons work for things that have no world object (an ally's background flight, help on its way). The owner's choice for radar contacts ([radar on the move](archive/radar-on-the-move.md)). **It is never saved**: the game's own world-object saving leaves out any object whose `WorldObjectDef` has `saved` false and puts it back after (`WorldObjectsHolder.ExposeData`, read with `python scripts/query-code.py`, 6 Dec 2026), so its Def says so and a save never holds it |
| GAT3 | **The 8 world drawers move onto it**, one commit each, looking the same as before | Code guard "world-kit" [A]: new globe drawing goes through the kit. **Built (slice 7, 6 Dec 2026)**, one commit each: the kit gained `Segment`, `TileRing` and `ScreenAt` (the game's own calls, so nothing looks different) and `Arc` a lift; moved: `LineButtons`, `WatchStation`, `Rounds` (its own copy of the arc gone), `WorldComponent_PhobosCaravanReach`, `TelescopeSenders`, `BackboneView`, `RadarWorldView`, `WorldCoverView`, `ReachDrawing`. The guard's list holds only the kit itself. Behaviour unchanged; nothing to test in game beyond what each drawer's own row asks. |
| GAT4 | **The 27 camera jumps** move when each file is next touched, not in a sweep [A] | A jump of a simulated contact goes to its point on the globe, since it has no object |

**Cost**: nothing beyond what each drawer costs today, since the kit draws what they draw. The selected-mark object is one object,
moved once a frame only while selected. Marks are drawn only while the planet is shown.

### One emitter model (GAT5 to GAT8)

| Row | What | Notes |
| --- | --- | --- |
| GAT5 | **An emitter**: anything that transmits or senses, with its place (a cell on a map, or a world tile and a height), owner, what it does (talks, radar, jams, listens), its band span (a list of MHz ranges), radiated watts, antenna gain, and on or standby | The seam in the Framework core, so vehicles, buildings, world sites and other authors' things all register the same way; the physics stays where it is [A]. One registration call replaces today's three **Built (slice 9, 6 Dec 2026; Framework, Radio and Patches, unreleased)**: slice 8's `Jammer` became `Emitter` (`Phobos.Framework.Emitters`), with what it does (`EmitterUse`: talks, radar, jams, listens), its MHz span, watts, antenna gain and on or standby, and its list `EmitterList` (`Register`, `RegisterWorld`, `On`, `Overhead`; named so it never meets its namespace's name). `Emitter.Jammer` and `JammerOverhead` make the jammers; every reader takes the switched-on jammers, so **behaviour is unchanged**. Only jammers register so far; a carried radar is next (slice 11). **perf recording owed, before and after.** |
| GAT6 | **One radar sum in the Framework core**: `RadarRule`'s two-way sum moves to `src/PhobosFramework/Rules/` with its tests, beside `BurnThroughRule` | The four places that ask "does a radar see it" call it; each keeps only what is its own (a building's roof, an aircraft's height). **Built 6 Dec 2026** (Framework and Radio, unreleased): `RadarRule` and the free-space loss and horizon under it (`PathLossRule`, which the radio's `Propagation` forwards to) are in the Framework's `Rules/`; its 12 tests moved to `tests/PhobosFramework.Rules.Tests`. **Same figures before and after**: 14 figures (echoes, ranges, rain, horizon, free-space loss) captured to full precision from the radio's copy before the move and from the Framework's after were identical. Code guard `radar-sum` holds the constants to the two files. The aircraft's flat check (`AirCombat.RadarSeesAt`) is not yet on the sum: that changes behaviour, so it comes with the vehicle radars (slice 11). No test row: nothing new happens in play |
| GAT7 | **One jammer shape**: `JamField`, `RadioJammer`, `WorldRadioJammer` and the radar's jam fields become emitters that jam | The radio's noise snapshot (`NoiseService.SnapshotJammers`, about once a second) and the radar's burn-through read the one list **Built (slice 8, 6 Dec 2026; Framework, Radio and Patches, unreleased)**: one shape, `Phobos.Framework.Emitters.Jammer` (where it stands on a map or over a world tile and at what height, its radar reach, faction, thing, radio watts and MHz ranges), and one list, `Jammers` (`Register`, `RegisterWorld`, `On(map)` kept a second as the jam fields were, `Overhead`); slice 9 made them `Emitter` and `EmitterList`. `JamField`, `RadioJammer`, `WorldRadioJammer` and `RadarJamField` are gone, with `JamFields.Register`, `RadioJamming.Register` and `RegisterWorld` and `RadarTargets.RegisterJammers`; the Busbar's mast, the Prowler and the radio pod register once. **Behaviour unchanged**, with one labelled difference: the radio pod over a map was read fresh at each noise snapshot and is now read from the map's list, kept up to a second, as the jam fields always were; the snapshot itself comes about once a second. No rule changed, so the rule tests give the same figures. **perf recording owed, before and after.** |
| GAT8 | **The order of the move** [A]: the sum first (GAT6, pure rules with tests); then jammers (GAT7); then registration (GAT5); each a commit that changes no behaviour | The record keeps the before and after figures from `perf.py` |

**What it opens**: a jammer building registers once and is heard by radios and radars alike; a carried radar registers as an emitter
that transmits, so enemy stations can hear it (RD17 in [radar and air defence](radar-and-air-defence.md)); direction finding (EW12 in
[electronic warfare](electronic-warfare.md)) and the warning receiver by the sum (RD16) read the same list.

**Cost**: the registry is read where today's three seams are read, at the same intervals (radio noise about once a second, radar
targets once a tick for all homes, world jammers every 250 ticks). No new per-tick work. A list of emitters per map, rebuilt when one
is added, removed or switched, never per tick.

### Devices on vehicles (GAT9, GAT10)

| Row | What | Notes |
| --- | --- | --- |
| GAT9 | **A device carried by a vehicle**: where it is (its cell and height when spawned, or its world tile with cruise or mast height in flight or in a convoy, through `FlightPlace.TileUnder` and `TileAir`), whether it works (its part's health and its load running), and what it costs | **The owner's running costs, kept once for every device** [O]: "players will be discouraged from running RADAR sets in their vehicles while parked because not only will it cause wear and tear for their vehicles, but likely consume fuel and battery as well." Power is a switchable electrical load with real amps (`ElectricalLoadSpec`), so fuel through the alternator and battery with the engine off come from the existing model; **wear by running hours on the device's part** is new (`WearRole`, a figure per device). An on/standby switch on each **Built (slice 10, 6 Dec 2026; Framework, unreleased)**: `VehicleDevices` (`PlaceOf` gives a `DevicePlace`: map, cell and mount height when standing, the cruising height when in the air over its map [A]; in flight, the held station's centre or `FlightPlace.TileUnder` at the cruise height over `TileAir`'s plain; in a convoy, its tile at the mount plus `ConvoyRadio.Mast`), `Works` and `WhyNot` through `Feeds`, and `AsEmitter` for GAT5. Wear is three new fields on `ElectricalLoadSpec`, `wearRole`, `wearSharePerHour` and `wearFloorShare` (agent's default 0.25: running alone never wears a part below a quarter [A]), applied at each look of the systems while the load runs (`RunningWear`, `WearRole` without metal in the oil). No device uses it yet: the radar (slice 11) is the first. Cost: a loop over the loads at each look, reading state only for a load that wears |
| GAT10 | **The first devices**, in order [A]: the radar ([radar on the move](archive/radar-on-the-move.md)); a jammer on a truck ([radio jammers](archive/radio-jammers.md)); a weather kit (the colony's `CompPhobosWeatherInstrument`); litter oxygen (D'thorga Medical's oxygen supply) | Each registers as an emitter (GAT5) where it transmits |

**Cost**: a device's own work runs at its colony twin's intervals. A device that is off or on standby costs nothing.

### The UI kit's next step (GAT11)

| Row | What | Notes |
| --- | --- | --- |
| GAT11 | **Picture pieces in the kit**: the waterfall and spectrum curve (from `ITab_RadioWaterfall`), the radar plan display (from `Dialog_RadarScope`), the sky arc (`SkyArc`) and the time strip, as public kit parts with gallery entries | The jammer console, both scopes and the satellite planner draw with them. Moved when the first of those is built [A] **The radar plan display moved first (slice 11, 6 Dec 2026): `RadarPlanDisplay` in the Radio's UI, shared by the colony scope and an aircraft's; it joins the kit with the rest in slice 15.** **Slice 15 (Framework 0.484.0) built the time strip in the kit (`KitTimeStrip`, `KitSpan`, gallery piece `timestrip`, its picture owed to the next picture run) on the core's `SpanRule`. The other three stay in the Radio for now, each tied to the Radio's own types (the plan display to `RadarContact`, the sky arc to `SkyCard`, the waterfall to the station tab): they move into the kit, made game-free, with the jammer console (slice 14), which is their next user [A].** **Slice 14 (Framework 0.496.0) built the spectrum strip (`KitSpectrum`) and the waterfall (`KitWaterfall`) in the kit, game-free, with gallery pieces `spectrum` and `waterfall` (pictures owed to the next picture run), first used by the jamming console. **Radio 0.247.1 and Framework 0.497.0 moved the radio's Waterfall tab onto `KitWaterfall`, in the radio's own colours (a ramp of the screen's own), so there is one waterfall; the tab's curve above it stays in the Radio, as it is painted from the band's levels. The plan display and the sky arc stay in the Radio until their next user.** |

### Realism for the over-the-horizon radar (GAT12 to GAT14)

The owner, 6 Dec 2026, while founding their first receiver on a coast 64 tiles south-west of Amber Anchorage: "Add the realism ideas
to the design record, please ... They'd work brilliantly merged here" [O]. They are not frameworks, but they change the radar sums this
round gathers, so they are built in the same round.

- **GAT12 and GAT13 change built behaviour that is not yet tested in game** (the over-the-horizon radar, Radio 0.200.0 to 0.205.0;
  [its record](radio-over-the-horizon.md)). **Each is its own commit and changelog entry, so it is tested alone.**
- **Nothing gets worse for a remote, inland site.** GAT12 only costs a receiver beside a town; GAT13 only adds, at the coast.

**What the radar assumes today** [C]:

- **Every receiver listens at the quietest site there is.** Its noise comes from our HF tables, which VOACAP made with "man-made noise
  remote (164)" (`scripts/hf-tables.py`, the tables' manifest). That is P.372's quiet rural curve: 53.6 − 28.6 log 3 = 40.0 dB above
  kT₀, or −164 dBW/Hz at 3 MHz [our arithmetic, from the figures below].
- **Every array has the same gain wherever it stands**: 21 dBi sending and 32 receiving (`OverHorizonRules.xml`, `sendDbi` and
  `receiveDbi`, fixed in `OverHorizonRule.MarginDb`). The ground in front of it makes no difference.

| Row | What | Notes |
| --- | --- | --- |
| GAT12 | **A receiver hears the towns beside it.** Each receiver has a man-made noise class, by what stands near it [A]: a settlement of anyone's, your own homes included, on its tile or beside it, makes it **residential**; anything else leaves it **quiet rural**, as today. The class is worked out when the site is founded and again when a settlement near it appears or goes, and kept on the site. **The founding window says it before anything is paid**. **Senders are untouched**: they do not listen | **Source**: the median man-made noise figure Fam = c − d log f (f in MHz): residential c = 72.5, d = 27.7; quiet rural c = 53.6, d = 28.6. [Recommendation ITU-R P.372-18 (09/2026), "Radio noise", §6.1.1, eq. (17), Table 1](https://www.itu.int/dms_pubrec/itu-r/rec/p/R-REC-P.372-18-202609-I!!PDF-E.pdf), read in full on 1 Dec 2026 and recorded in [the reference checks](radio-reference-checks.md). **Residential stands about 20 dB above quiet rural across HF**: 19.5 dB at 5 MHz, 19.8 at 10, 20.1 at 20 [our arithmetic]. **How it is added** [A]: the residential curve is power-summed with the table's noise, so it counts most where the sky is quiet (by day, the higher bands) and little where atmospheric noise already rules (low bands at night). One more term in the noise of `OverHorizonRule.MarginDb`. **What it does**: by the radar's distance⁴ alone, 20 dB is about a third of the reach (10^(−20/40) = 0.32); less harsh than that once the sky's own losses, which shrink with distance, are counted [A]. Real receivers stand far from towns for this reason [A: our reading; no source read this round says so]. **Setting** [A]: **Over-the-horizon receivers hear towns near them**, on. **Cost**: nothing per tick; one power sum for each of the grid's looks, which run once an hour. **Outposts stay quiet** [O, 6 Dec 2026: "Going with the lean: no rural noise for outposts"]: an outpost of yours on the tile does not make it rural (P.372 rural, c = 67.2, would be 14.5 dB above quiet rural at 10 MHz). A few keepers on silent radioisotope generators are close to an empty site, and keepers are there to reward living on it |
| GAT13 | **The sea in front of an array.** A site on the coast, by the engine's own `World.CoastDirectionAt` [C: found with `python scripts/query-code.py find "*CoastDirection*"`, 6 Dec 2026], gains on both halves' gain for the looks whose bearing goes out over the sea side (within 45° of the coast's direction) [A]. **Inland sites keep today's 21 and 32 dBi**, read as the figures for a real inland array (Jindalee's, [EA] in the radar's record), so **nothing gets worse; only coasts gain**. The founding window says "Sea in front: +N dB" for the quarter chosen | **The physics** [A: textbook, not read from a source this round]: for upright (vertically polarised) elements, the ground in front of an array, many wavelengths out, decides how much of the low-angle wave survives its reflection, and a wire mat under the array cannot reach that far. Sea water conducts far better than any land, so a sea front keeps the low angles that the far looks use. **The size is our own sum, done in the slice before any figure is written**: the Fresnel reflection coefficient for vertical polarisation, over the ground constants of [Recommendation ITU-R P.527](https://www.itu.int/rec/R-REC-P.527/en) for sea water against medium dry land (read P.527 before using its constants; `GroundWave.GroundOf` already maps biomes to grounds), at the takeoff angles of the radar's looks (`Skywave.TakeoffDegrees`). **Before using** `CoastDirectionAt`, read which side it reports with `python scripts/query-code.py show World.CoastDirectionAt`. **Setting**: none [A]: it is physics, and it only adds. **Cost**: one sum per site when it is founded, kept |
| GAT14 | **A surface-wave radar for the coast** (design only: **outside the order**). It sends a vertically polarised ground wave along the sea itself, so it sees ships past the horizon with **no blind ring**, but only over the sea, and far nearer than the sky radar [unverified: about 200 to 400 km in real ones, from memory; read a source before using any figure] | **The hard half exists**: our ground-wave table already holds the loss over sea water (NTIA's LF/MF program behind ITU-R P.368, packed in `GroundWave`, Radio 0.62.0). **It belongs with slice 5 of the over-the-horizon radar** (the sea and ships), which waits until the boats are tried in game, as slice 22 does here. **Needs the owner's cards first**: a site of its own, a job for a coastal receiver, or a building on a harbour's map |

**Where the first one stands** (save PG14, 6 Dec 2026): the owner's receiver is on the coast 64 tiles south-west of Amber Anchorage,
with no settlement beside it, so **GAT12 leaves it as it is**. GAT13 helps it only if its quarter faces the sea (west); facing home,
north-east, it faces inland and gains nothing.

**A fifth sum**: `OverHorizonRule.MarginDb` is the same two-way radar sum as `RadarRule`, in dB, with the sky's losses. GAT6 leaves it
where it is [A]; joining the two is for after GAT12 and GAT13, which are easier to test apart.

## The four questions

These parts are frameworks, not behaviours: what each lets the player do is in the feature records that use them. **What outside
notices** [A]: other modders, through promised names and the modders' guide (`docs/modding/`), as the UI kit; players see marks, radars
and jammers behave the same everywhere.

## For a next game

The radar and jamming sums are game-free C# in the Framework's `Rules/`, with tests. A next game (Ostranauts is also C# on Unity)
would need only its own place source and its own drawing; the world map kit and the vehicle adapter are RimWorld's alone.

## The whole round in one order, for the sessions that build it

The research round of 6 Dec 2026 wrote six records. This section is the **one build order across all of them** (the owner asked for it
here, 6 Dec 2026, "for other sessions to follow"). The order is the agent's lean [A]; the owner may reorder it. Each record keeps its own
"order of slices"; this list interleaves them, because several records wait on the same foundations.

### Before building any slice

- **Every slice waits for the owner's word**, given for that slice. A go for one is not a go for the next.
- **Read the slice's record first**, then the rules beside the work: `src/AGENTS.md` (C#), `src/PhobosRadio/AGENTS.md` (anything in the
  radio: performance first, cost written before building), `src/PhobosFramework.Vehicles/AGENTS.md` (vehicles), `mods/AGENTS.md` (Defs,
  language files, changelogs), `assets/AGENTS.md` (any picture or sound).
- **Take claims** for the version numbers, test rows and files you will use (`python -m phobos_modkit claims take ... --by <session>`, from
  `external/phobos-modkit/python`), and release them once committed.
- **Ask the owner before any `python scripts/perf.py` recording** (it attaches to their game; they save first). Slices marked "perf" owe a
  recording before and after, kept in the record. **The before is `20261206-085321`** (Framework 0.477.0, Radio 0.233.0, before every
  slice; [performance savings](performance-savings.md)): ours 1.14 ms a tick, the radio net's pass 0.26. Each slice's "owed" below is now
  the after.
- **Ask before any paid art**, with its cost stated first. Slices marked "art" need it.
- **When a slice is built**: its record's status line says so (`**Status (date):**`), its rows are marked built, its changelog entry goes in
  the same commit, a test row is added with a `Seen.Note` where the behaviour happens (`config/test-evidence.json`), and any setting added
  or changed is reported to the owner (`python scripts/mod-settings.py changes --since REV`). Nothing counts as tested until the owner says so.
- **The gate**: `python scripts/check-all.py && git commit ...` with named paths, then push. Leave other sessions' files alone.

### The order

| # | Slice | Rows | Record | Needs first | Marks | Built |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | The radar's maths into the Framework core, behaviour unchanged | GAT6 | this record | — | rule tests give the same figures before and after | Framework and Radio, unreleased (6 Dec 2026): behaviour unchanged, figures proved the same |
| 2 | The world map kit, and the one selected mark (never saved) | GAT1, GAT2 | this record | — | code guard "world-kit" | Framework, unreleased (6 Dec 2026): the kit, its selected mark and the guard; nothing draws through its marks yet (slice 3 is first) |
| 3 | Clickable, labelled contacts on the world map | RMV10 to RMV15 | [radar on the move](archive/radar-on-the-move.md) | 2 | answers test row 1795 (passed in part) | Radio 0.234.0, Framework 0.478.0 (6 Dec 2026): test row 1951; perf recording owed, before and after |
| 4 | Flares and chaff worth seeing: core and halo, light on the ground, falling arcs, trails, chaff clouds, sound, salvo programmes | ACM1 to ACM8 | [aircraft countermeasures](archive/aircraft-countermeasures.md) | — | perf | Framework 0.479.0 (6 Dec 2026): test row 1952; perf recording owed, before and after; chaff on the scope and the warning tone wait for luring |
| 5 | One flare stock where Potemkin Villager's suite is fitted; the Griffon into the tie-in | ACM16, ACM17 | [aircraft countermeasures](archive/aircraft-countermeasures.md) | — | by-name reads guarded by `check-targets.py` | ACM16: Framework 0.480.0 (6 Dec 2026), test row 1953; ACM17: Vehicles 0.141.0, Patches 0.59.0, test row 1954 |
| 6 | The planet turns under orbits; a day's passes kept; older saves carried over with a letter | SPL1 to SPL4 | [satellite planner](archive/satellite-planner.md) | — | **changes built behaviour: build it alone, so it is tested alone** | Radio 0.235.0 (6 Dec 2026), test row 1955 |
| 7 | The 8 world-map drawers moved onto the kit, looking the same | GAT3 | this record | 2 | one commit each | Framework and Radio, unreleased (6 Dec 2026): all nine (the guard found one more than eight), one commit each; behaviour unchanged |
| 8 | One jammer shape | GAT7 | this record | 1 | perf; behaviour unchanged | Framework, Radio and Patches, unreleased (6 Dec 2026): one `Jammer` and one list; behaviour unchanged but for the pod's up-to-a-second read; perf recording owed, before and after |
| 9 | One way to register an emitter | GAT5 | this record | 8 | perf; behaviour unchanged | Framework, Radio and Patches, unreleased (6 Dec 2026): `Emitter` and `EmitterList`; behaviour unchanged; perf recording owed, before and after |
| 10 | Devices on vehicles: place, power, fuel, battery, wear by running hours | GAT9 | this record | — | — | Framework, unreleased (6 Dec 2026): `VehicleDevices` and the load's running wear; nothing in play changes until a device uses it |
| 11 | Vehicle radars made real: nose and weather radar, their own scope, running costs, being heard | RMV1, RMV2, RMV6 to RMV9 | [radar on the move](archive/radar-on-the-move.md) | 1, 9, 10 | perf; new setting (being heard, on) | Framework 0.481.0, Radio 0.236.0 (6 Dec 2026), test row 1956; data link home, world-map marks and enemy sorties owed; perf recording owed, before and after |
| 12 | Automatic dispensing (off by default), seekers, luring, the world map by the same rule, every aircraft fires on a map, flare fires (setting, off) | ACM9 to ACM13, ACM15, ACM18 | [aircraft countermeasures](archive/aircraft-countermeasures.md) | 4 | perf; new settings | Framework 0.482.0 (6 Dec 2026), test row 1957; a lured missile chasing its flare, the warning tone and chaff on the scope owed; perf recording owed, before and after |
| 13 | Our own SAMs honour countermeasures | ACM14 | [aircraft countermeasures](archive/aircraft-countermeasures.md) | 9, 12 | new setting (on) | Framework 0.483.0, Radio 0.237.0 (6 Dec 2026), test row 1958 |
| 14 | Barrage and band jammers, the console's first form, the allies' setting | JAM1, JAM2, JAM12 | [radio jammers](archive/radio-jammers.md) | 9; GAT11 with it | perf | **Built**: Radio 0.247.0, Framework 0.496.0 (6 Dec 2026), test row 1977, with the owner's picks (heavy-duty and light models of each jammer, on their comment); perf recording owed |
| 15 | The planner's globe, cover over a day, fleet health | SPL5, SPL7, SPL10 | [satellite planner](archive/satellite-planner.md) | 2, 6; GAT11 with it | perf | Radio 0.238.0, Framework 0.484.0 (6 Dec 2026), test row 1959; the time strip joined the kit, the other picture pieces move with slice 14; perf recording owed, before and after |
| 16 | The needs board, a trial satellite | SPL6, SPL8 | [satellite planner](archive/satellite-planner.md) | 15 | — | Radio 0.239.0 (6 Dec 2026), test row 1960; towns, aircraft and the telescope as needs owed |
| 17 | Launch windows, saved plans, choosing the heading, geostationary slots | SPL9, SPL11 to SPL13 | [satellite planner](archive/satellite-planner.md) | 16 | — | Radio 0.240.0 (6 Dec 2026), test row 1961 |
| 18 | Places inside a band, the pirate's own band, the spot jammer | JAM8, JAM9, JAM3 | [radio jammers](archive/radio-jammers.md) | 14 | changes how jamming is shared out | **Built**: Radio 0.248.0 (6 Dec 2026), test row 1980, the spot jammer as an upgrade on the band jammers (the owner's choice); perf recording owed |
| 19 | The follower jammer | JAM4 | [radio jammers](archive/radio-jammers.md) | 18, and direction finding (EW12 in [electronic warfare](electronic-warfare.md), not built) | — | **Built** (Radio 0.263.0, 7 Dec 2026; direction finding first, Radio 0.262.0), rows 2018 and 2019 |
| 20 | The protected gap, over-printing, aimed antennas, the radar jammer | JAM5, JAM10, JAM6, JAM7 | [radio jammers](archive/radio-jammers.md) | 18 | — | Ready: slices 14 and 18 are built (6 Dec 2026); waits for the owner's word |
| 21 | The early-warning dome and the ground radar mast | RMV3, RMV4 | [radar on the move](archive/radar-on-the-move.md) | 11 | art | Framework 0.494.0, Radio 0.246.0 (6 Dec 2026), test row 1975, with the owner's picks: see "RMV3 and RMV4 as built" there |
| 22 | The marine radar | RMV5 | [radar on the move](archive/radar-on-the-move.md) | 11, and the boats tested in game | never on submarines | Skipped (6 Dec 2026): waits for the boats to be tested in game |
| 23 to 34 | The fittings' deepenings, one slice each, in their order | FDP3 to FDP14 | [how deep each fitting runs](archive/vehicle-fittings-depth.md) | FDP3 and FDP10 need 1; FDP6 needs 8; FDP7 and FDP8 need 10; FDP14 needs 11 | FDP5 is a tool, not game code | 23 (FDP3): Framework 0.485.0, Radio 0.241.0 (6 Dec 2026), test row 1962; perf recording owed. 24 (FDP4): Radio 0.242.0, test row 1963. 25 (FDP5): phobos-modkit 1.196.0, effects depth, a tool. 26 (FDP6): Framework 0.486.0, test row 1964. 27 (FDP7): Framework 0.487.0, Medical 0.48.0, test row 1965. 28 (FDP8): on the owner's card "A new weather-mast mount on every loadout" and its pick, Framework 0.495.0, Weather 0.2.0, test row 1976. 29 (FDP9): Framework 0.488.0, test row 1966. 30 (FDP10): Framework 0.489.0, test row 1967; perf recording owed. 31 (FDP11): Framework 0.490.0, Vehicles 0.141.1, test row 1968. 32 (FDP12): on the owner's card "Build the depth model anyway", Framework 0.493.0, test row 1974. 33 (FDP13): Framework 0.491.0, test row 1969. 34 (FDP14): on the owner's card "Two settings: friends only, or answering everyone", Framework 0.492.0, Radio 0.245.0, test row 1973 |
| 35 | An over-the-horizon receiver hears the towns beside it | GAT12 | this record | — | **changes built behaviour: its own commit, tested alone**; new setting (on); outposts stay quiet (the owner) | Radio 0.243.0 (6 Dec 2026), test row 1970: see "GAT12 as built" |
| 36 | The sea in front of an over-the-horizon array | GAT13 | this record | — | **changes built behaviour: its own commit, tested alone**; only adds | Radio 0.244.0 (6 Dec 2026), test row 1971: see "GAT13 as built" |

**Slices 3 to 6 do not depend on one another**: any of them may go first, on the owner's word. GAT4 (the 27 camera jumps) is never a
slice: each moves when its file is next touched. GAT11 (the kit's picture pieces) is built with the first screen that uses them (slice
14 or 15). GAT10 is not a slice: its devices are slices 11, 14 and FDP7 and FDP8.

**Outside the order**: the marine radio can be fitted to land vehicles (`MarineRadio.xml` has no vehicle-kind limit); a fix on the
owner's word, recorded in [how deep each fitting runs](archive/vehicle-fittings-depth.md). Fitting descriptions that promise more than their code
stay as they are until the behaviour is built (the owner's card, same record). **The surface-wave radar (GAT14)** is design only: it
waits with the over-the-horizon radar's slice 5 for the boats to be tried, and for the owner's cards.

## GAT12 as built (slice 35, 6 Dec 2026)

Radio Framework 0.243.0; test row 1970. **Changes built behaviour.**

- **The sum**: `OverHorizonRule.Look` takes whether the receiver is residential; then on each band the town's noise, P.372's residential
  Fam = 72.5 − 27.7 log f dB over kT₀ (−204 dBW/Hz), is power-summed with the HF table's noise (`ResidentialNoiseDbwPerHz`,
  `PowerSumDb`, three new tests: −159.2 dBW/Hz at 10 MHz, 19.8 dB over quiet rural there, and under 0.01 dB where the sky is 30 dB louder).
- **Who is residential** (`RadarSiteNoise`): a receiver with a settlement of anyone's, the player's homes included, within 1.5 tiles
  (its own tile or one beside it) [A: "beside" read as the neighbouring tiles]. Outposts are not settlements, so keepers leave a site
  quiet (the owner's choice). Senders are untouched.
- **When it is worked out** [A changed by the agent]: from the world at most once an hour for each receiver, not worked out at founding
  and kept on the site as the row said. It gives the same answer, follows a town founded or razed beside it within the hour, and saves
  nothing; the cost is one pass over the settlements an hour per receiver.
- **The founding window** says it before anything is paid: "A town stands beside this place ..." or "... listens in quiet country".
- **Setting, new**: Radio, the radio settings' noise section: **Over-the-horizon receivers hear towns near them**, on.
- **The owner's first receiver** (PG14, the coast 64 tiles south-west of Amber Anchorage) has no settlement beside it, so nothing changes
  for it.

## GAT13 as built (slice 36, 6 Dec 2026)

Radio Framework 0.244.0; test row 1971. **Changes built behaviour.** No setting: it is physics, and it only adds.

- **The sum, done before any figure was written** (`SeaFrontRule`, four tests): for an upright element on the ground, the power toward
  elevation ψ is |1 + Γv|², Γv the Fresnel coefficient for vertical polarisation over εc = εr − j 60 λ σ. Grounds from ITU-R P.527-6
  Figure 24 as [our HF record](radio-hf.md) already reads them: sea water εr 70, σ 5 S/m; medium dry ground εr 15, σ 0.001 S/m. The
  gain is sea minus land, never below 0, so an inland array keeps today's 21 and 32 dBi [A: the agent's reading of "inland figures
  stand for a real inland array"].
- **What it comes to, per half** [our arithmetic]:

| Takeoff | 3° | 5° | 8° | 10° | 15° | 20° |
| --- | --- | --- | --- | --- | --- | --- |
| Sea | 4.8 dB | 5.3 | 5.6 | 5.7 | 5.8 | 5.8 |
| Medium dry land | −9.2 dB | −5.7 | −2.9 | −1.7 | +0.2 | +1.3 |
| **The sea's gain at 10 MHz** | **14.0 dB** | **11.0** | **8.4** | **7.4** | **5.6** | **4.6** |

  Nearly the same from 5 to 25 MHz (within 1 dB). The radar's looks, 500 to 3,000 km, take off at about 48° down to about 4°
  (`Skywave.TakeoffDegrees`, one hop): per half the sea gives 2.4 dB at 500 km (48°), 3.6 at 1,000 (28°), 5.7 at 1,750 (15°), 8.7 at
  2,500 (7.5°) and 11.9 at 3,000 (4.3°), so with both halves on the coast a far look gains some 24 dB two ways, a near one some 5 [our
  arithmetic]. **Large, but it is the physics**: real coastal arrays are put on coasts for this. A
  two-ray sum over flat, smooth ground [A]: it leaves out the Earth's curve (it matters only below about a degree) and the sea's
  roughness (small at HF).
- **Where the sea is** (`RadarSeaFront`): the headings of the ocean tiles beside a site; a look within 45° of one goes out over the
  sea [A]. **Not `World.CoastDirectionAt`** as the row said [A changed by the agent]: read with the code tool, it picks one ocean side
  at random by the tile, so a site with sea on two sides would gain on one only. Each half by its own coast: the sender's and the
  receiver's.
- **The founding window** says "Sea in front: +N dB" for the quarter chosen, N at 10 MHz half-way out (1,750 km, about 15°: some 6 dB).
- **The owner's first receiver** (PG14, on the coast 64 tiles south-west of Amber Anchorage): it gains only if its quarter faces the
  sea; facing home, north-east, inland, it gains nothing, as the record foresaw.
- **Cost**: a site's neighbours once a day; a few comparisons and one Fresnel sum per band for each look, which run once an hour.
