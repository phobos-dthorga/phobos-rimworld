# Three frameworks to gather, after the UI kit (6 Dec 2026)

**Status (6 Dec 2026):** research and record only: nothing here is built. Each part waits for the owner's word, and each is built
before the features that lean on it (GAT1 to GAT11 below).

During a research round on radar, jammers, satellites and fittings, the owner asked: **"Is there anywhere worth unifying under one
Framework, like what we've just done with the UI kit?"** [O] The same round's five feature records lean on what is gathered here:
[radar on the move](radar-on-the-move.md), [aircraft countermeasures](aircraft-countermeasures.md), [radio jammers](radio-jammers.md),
[the satellite planner](satellite-planner.md) and [the depth of vehicle fittings](vehicle-fittings-depth.md). The UI kit's own record is
[ui-kit-2026-12-06.md](ui-kit-2026-12-06.md); this record follows its shape.

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise.

## Before you start

- **The emitter model (GAT5 to GAT8) rewires built code that is not yet tested in game**: jamming as radio noise, radar by the sum,
  burn-through. Every step keeps behaviour exactly as it was, proved by the rule tests giving the same figures before and after, and is
  measured with `python scripts/perf.py` before and after (ask the owner first, as for every recording).
- **The radar sum lives in the radio** (`src/PhobosRadio/Physics/RadarRule.cs`), so the vehicles cannot reach it: D'thorga Framework's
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
| **World map kit** (recommended): one way to draw marks, labels, arcs, rings and patches on the globe, with a click to jump or select | **Effects kit**: particles that live on their own, layered glows, moving lights, trails and sounds in the Framework's effects (`src/PhobosFramework/Effects/PhobosFx.cs`). Not chosen: the countermeasures' new looks stay within today's effects code ([aircraft countermeasures](aircraft-countermeasures.md)) |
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
| **A device on a vehicle** | Each fitting is its own flat copy of what its colony twin does (the radar kit gives back aim; no weather kit; litter oxygen apart from Medical's) | [The depth of vehicle fittings](vehicle-fittings-depth.md) finds the cheapest deepening is sharing the colony's code |
| **Picture-drawing pieces** | The waterfall and spectrum curve are private to one tab (`ITab_RadioWaterfall.cs:198-415`); the radar plan display is inside `Dialog_RadarScope`; the sky arc is in `SkyArc` | The jammer console, a vehicle's radar scope and the satellite planner all draw the same kinds of picture |

## The rows

### The world map kit (GAT1 to GAT4)

| Row | What | Notes |
| --- | --- | --- |
| GAT1 | **Marks on the globe**: a blip or icon, a label (always, on hover, or for the selected home), a hover card, an arc, a ring, a patch (a rough place about a tile wide), a line from a home | In the Framework beside the UI kit (`src/PhobosFramework/Kit/` or a `WorldKit` folder next to it [A]), held apart by the same test as the UI kit. `WorldArcs` moves into it. Names promised to other modders from its first version, as the UI kit's are |
| GAT2 | **Click to go there**: a click on a mark selects it; any screen can ask the kit to jump to a world object, a thing, a tile or a point on the globe | **One reusable "selected mark" world object** follows whatever mark is selected, so the game's own info pane, inspect text and buttons work for things that have no world object (an ally's background flight, help on its way). The owner's choice for radar contacts ([radar on the move](radar-on-the-move.md)). **It is never saved**: the game's own world-object saving leaves out any object whose `WorldObjectDef` has `saved` false and puts it back after (`WorldObjectsHolder.ExposeData`, read with `python scripts/query-code.py`, 6 Dec 2026), so its Def says so and a save never holds it |
| GAT3 | **The 8 world drawers move onto it**, one commit each, looking the same as before | Code guard "world-kit" [A]: new globe drawing goes through the kit |
| GAT4 | **The 27 camera jumps** move when each file is next touched, not in a sweep [A] | A jump of a simulated contact goes to its point on the globe, since it has no object |

**Cost**: nothing beyond what each drawer costs today, since the kit draws what they draw. The selected-mark object is one object,
moved once a frame only while selected. Marks are drawn only while the planet is shown.

### One emitter model (GAT5 to GAT8)

| Row | What | Notes |
| --- | --- | --- |
| GAT5 | **An emitter**: anything that transmits or senses, with its place (a cell on a map, or a world tile and a height), owner, what it does (talks, radar, jams, listens), its band span (a list of MHz ranges), radiated watts, antenna gain, and on or standby | The seam in the Framework core, so vehicles, buildings, world sites and other authors' things all register the same way; the physics stays where it is [A]. One registration call replaces today's three |
| GAT6 | **One radar sum in the Framework core**: `RadarRule`'s two-way sum moves to `src/PhobosFramework/Rules/` with its tests, beside `BurnThroughRule` | The four places that ask "does a radar see it" call it; each keeps only what is its own (a building's roof, an aircraft's height) |
| GAT7 | **One jammer shape**: `JamField`, `RadioJammer`, `WorldRadioJammer` and the radar's jam fields become emitters that jam | The radio's noise snapshot (`NoiseService.SnapshotJammers`, about once a second) and the radar's burn-through read the one list |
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
| GAT9 | **A device carried by a vehicle**: where it is (its cell and height when spawned, or its world tile with cruise or mast height in flight or in a convoy, through `FlightPlace.TileUnder` and `TileAir`), whether it works (its part's health and its load running), and what it costs | **The owner's running costs, kept once for every device** [O]: "players will be discouraged from running RADAR sets in their vehicles while parked because not only will it cause wear and tear for their vehicles, but likely consume fuel and battery as well." Power is a switchable electrical load with real amps (`ElectricalLoadSpec`), so fuel through the alternator and battery with the engine off come from the existing model; **wear by running hours on the device's part** is new (`WearRole`, a figure per device). An on/standby switch on each |
| GAT10 | **The first devices**, in order [A]: the radar ([radar on the move](radar-on-the-move.md)); a jammer on a truck ([radio jammers](radio-jammers.md)); a weather kit (the colony's `CompPhobosWeatherInstrument`); litter oxygen (D'thorga Medical's oxygen supply) | Each registers as an emitter (GAT5) where it transmits |

**Cost**: a device's own work runs at its colony twin's intervals. A device that is off or on standby costs nothing.

### The UI kit's next step (GAT11)

| Row | What | Notes |
| --- | --- | --- |
| GAT11 | **Picture pieces in the kit**: the waterfall and spectrum curve (from `ITab_RadioWaterfall`), the radar plan display (from `Dialog_RadarScope`), the sky arc (`SkyArc`) and the time strip, as public kit parts with gallery entries | The jammer console, both scopes and the satellite planner draw with them. Moved when the first of those is built [A] |

## The four questions

These parts are frameworks, not behaviours: what each lets the player do is in the feature records that use them. **What outside
notices** [A]: other modders, through promised names and the modders' guide (`docs/modding/`), as the UI kit; players see marks, radars
and jammers behave the same everywhere.

## For a next game

The radar and jamming sums are game-free C# in the Framework's `Rules/`, with tests. A next game (Ostranauts is also C# on Unity)
would need only its own place source and its own drawing; the world map kit and the vehicle adapter are RimWorld's alone.
