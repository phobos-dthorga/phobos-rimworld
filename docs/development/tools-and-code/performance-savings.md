# Performance savings, December 2026

**Status (30 Dec 2026):** kept current: a round after each of the owner's recordings, seven so far. **Built:** each round's
savings, or a written reason for leaving one alone. **Not built:** the last of what one systems model would save (U3 to U7), which
comes with that model, and cheaper look-ups in an attack run. **Waits on:** a recording with aircraft flying, for the look-ups. No
card waits.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- R3 as waiting on a design: round three built it (N1 to N4).

The owner asked on 4 Dec 2026: "Are there any performance savings we can make throughout our code?" This record keeps the figures from before, what
was changed, and what was left alone and why, so the next recording has something to stand against.

## How it was measured

- **The recording**: `20261204-191950`, made by the owner in D'thorga Companion. 60 seconds in their own colony (save PG11, about 360 mods), 29.89 ms a
  tick.
- **The report**: `python scripts/perf.py savings` (phobos-modkit 1.174.0). It counts each sample once, at the innermost method of ours on the stack,
  and gives its file and line.
- **Ours in all**: 11.9% of ticking, 3.56 ms a tick, and 2.8% of the main thread outside ticking.
- **A sampled share is an estimate.** Time in a lock especially is an upper limit, as samples land where the runtime can stop.

## What was changed

Nothing here changes a result; each does the same sum fewer times.

| What | Before, ms a tick | The change |
| --- | --- | --- |
| The radio net's pass (`RadioNet.Recompute`) | 1.079 | The noise at an antenna is kept for the pass (`NoiseService.LocalNoiseAtAntenna`) |
| Each radio's own end (`RadioEndpoint.BuiltIn`) | 0.344 | Built once a pass, not once a station; a kind with no upgrades answers at once (`DefComp`) |
| The noise reaching a receiver (`NoiseFloor.ReachingMilliwatts`) | 0.235 | The same kept noise |
| Walls on a line (`ObstructionService.Walk`) | 0.177 | A kind's loss is kept for the session |
| Testing notes (`SeenInPlay.Wants`) | 0.176 | No lock to read. Only with the testing setting on |
| A link's sheet (`LinkDirection`) | 0.127 | Put together when first read |
| Hostile aircraft for air defences (`AirdropHooks`) | 0.056 | The map's hostile vehicles are kept for 15 ticks |
| The Log tab, while open | 1.2% of the main thread | Friends looked for once a game second |

## What was left alone

- **Factory belts** (`TryPullFromDirPatch`, 0.154; `StuckBelts`, 0.065): VFE Factory already keeps each belt's neighbours. Keeping them again would save
  little and risk a belt using the wrong store.
- **Medical's nearest helper** (0.100): nearly all of it is the game's own lock, below.

**The owner's own Crisis Prayer fix** (0.383) was left at first, as it does not ship, then changed at the owner's word the same day (its 0.2.0, kept
outside git). Nearly all of it was Enhanced Ideology's search for a religious book, which lists the bookcases by going through every thing on the map
(`ListerThings.GetThingsOfType`, about 53,000 things there). Asking for them by kind is the same search without the walk. **A lesson for our own code**:
`GetThingsOfType` is a walk of the whole map, whatever it is asked for.

## The game's lock

RimWorld 1.7's `ThingWithComps.GetComp` asks `GenTypes.IsSealedWithCache` whenever a thing with three or more comps has not got the one asked for. That
method takes a lock and looks in a dictionary, to learn something the runtime answers at once (`Type.IsSealed`). In this recording it was 15% of our own
time, through 43 of our methods, and up to about 40% of all ticking, the game's and every mod's together. **That second figure is an upper limit.**

**Built in Framework 0.442.2** as `Patching/CompLookupLock`: the method's body becomes `return type.IsSealed`. It is the same answer for every type.

| Threads asking at once | With the lock | Without |
| --- | --- | --- |
| 1 | 14.4 ns | 3.8 ns |
| 2 | 64.9 ns | 4.7 ns |
| 4 | 175.0 ns | 4.2 ns |

These are from a small program of our own on the owner's PC, with a copy of the method's logic, not from the game.

- **A setting, "Quicker checks of what things can do"** (General, Performance; on by default, agent default), puts the patch in and takes it out at once.
  So one install gives both recordings: one with it on, one with it off.
- **It stands down** where the method is gone, has another shape, or calls nothing in `System.Threading`; the load line says why.
- **What it cannot help**: after the question is answered, a comp class that is not sealed is still looked for one by one.

## What the recordings after say (5 Dec 2026)

Three recordings by the owner, 60 seconds each, one game session, two maps and 416 to 419 pawns, Framework 0.442.2 and Radio 0.194.0. The owner meant the second to have the setting off and found it was still on, so it is a second look at "on". The report shows which is which: `IsSealedWithCache` is 39% of the samples in the third and absent
from the other two.

| | Before, `20261204-191950` | On, `20261204-235159` | On again, `20261204-235524` | Off, `20261205-000109` |
| --- | --- | --- | --- | --- |
| Ticking, ms a tick | 29.89 | 31.24 | 34.31 | 37.49 |
| Pawns | 339 | 416 | 419 | 419 |
| Ours, share of ticking | 11.9% | 6.2% | 6.5% | 6.1% |
| **Ours, ms a tick** | **3.56** | **1.94** | **2.22** | **2.30** |
| The radio net's pass, ms a tick | 1.079 | 0.292 | 0.294 | 0.413 |
| The Radio Framework, share of ticking | 7.0% | 1.8% | 1.5% | 1.7% |

- **Our own savings are clear.** Ours costs about a third to nearly half less a tick, with 80 more pawns on the maps and thirteen more versions of radio in it. The net's pass is down to between a quarter and two fifths.
- **The lock's setting helps, by less than its share of samples.** Off against on is 37.49 against 31.24 and 34.31 ms: 3 to 6 ms, or about 8 to 17%. The 39% was the upper limit this record warned of.
- **That second figure is a rough one.** The two recordings with it on differ from each other by 10%, and there is only one with it off. So it stays on by default, and no figure for it belongs in anything players read.
- **The old recording's whole tick cannot be compared** with the new ones: 339 pawns against 416, and 389 mods against 392.
- **The tool misread the third at first**: it took the engine's sound mixer for the main thread, and said the game had hardly ticked. Put right in phobos-modkit 1.176.1.

**What is largest of ours now**, in ms a tick, as three recordings have it. None is changed by this round:

| What | ms a tick |
| --- | --- |
| The radio net's pass (walls on a line, then the link itself) | 0.29 to 0.41 |
| Builders loading an upgrade's materials (`WorkGiver_PhobosBuildersLoadUpgradeMaterials`): all of it is Vehicle Framework's own search, run once more for builders | 0.12 to 0.31 |
| Factory belts (`TryPullFromDirPatch`) | 0.17 to 0.23 |
| Storage by a belt (`BeltAccess.SwitchedOnStorage`) | 0.10 to 0.12 |
| Where the fallout is (`FalloutFields.Active`) and the rooms' gases (`MapComponent_PhobosRoomGases.For`): both spend it in the game's search for a map component | up to about 0.1 each |

## The constant lag (5 Dec 2026)

The owner, of short freezes against steady slowness: "the real issue for me is the constant lag, which is always there. That's what irritates me." So the same recordings were read again for what costs a little in **every** tick, whoever's it is.

**Why it is constant.** A tick takes 31 to 34 ms, and full speed leaves about 17. The main thread does nearly all of it. The owner's home map holds about 314 pawns, some 100 of them their own mechs, and a second map, another faction's base, holds about 100 more and 56,000 things. Nearly all the cost is spread thin: many small questions, each asked by or of
every pawn. Two things stood out that could be answered quicker with every answer the same.

### A "no" from a thing's comps

After the lock was taken out, `GetComp` still had one slow step. When a thing has not got the comp asked for, it tries every comp in turn, in case one is built on the class it wants. Only for a sealed class does it know better, and most mods' comps are not sealed, though nothing is built on them.

**Built in Framework 0.455.1**, in the same setting: the method that answers "is it sealed" also says yes for a comp class **no loaded class is built on**. Nobody but `GetComp` asks it, in the game or in any mod's code read here.

| In the owner's 391 mods | Kinds | What it means |
| --- | --- | --- |
| Comp classes in all | 1,490 | |
| Nothing built on them | 1,334 | A "no" is now one look in a table. Forbidding, quality, a mech's overseer, breakdowns, firing arcs |
| Something built on them | 156 | As before, every comp is tried. **Some of the busiest are here**: power, switches, fuel, light, Combat Extended's ammunition |

- **What it saves is not known yet.** The step was up to 10% of the main thread by samples, which is an upper limit twice over: samples land where the runtime can stop, and the busy kinds in the last row gain nothing.
- **Why the answers stay the same**: the game has just looked for the class itself in the thing's table. If nothing is built on the class, there is nothing else to find. That rests on the table being right, as the game's own answer for sealed classes does. Of the mods read, only Hospitality swaps a comp in place, and it writes the table anew
  itself.
- **It minds later code**: should a mod load more code after the start, the set is emptied and every comp is tried again, with a line in the log.
- **A dev action checks the promise** on every thing on every map: **Framework: check the quicker comp lookups**.

### Our own map lookups

`Map.GetComponent` walks every mod's map components, and there are hundreds. Ours asked it about 0.3 s in 60: where the fallout is, a room's gases, the protective gear lines, who is visiting a vehicle. `RememberedPart` finds each once. A [code guard](../archive/code-tidy-2026-12-01.md) keeps new ones from walking. **Left**: the radar's and the radar warnings' own (0.08 s in 60), as other sessions
were at work in the radio.

### Apex Mechanoids' search for its repair stations

Apex Mechanoids asks whether a repair station has claimed a mech, each time the game asks whether that mech may be repaired: for the damaged mech alert and for repair work, of some 100 mechs. It answered by going through every building on the map. That was about 2.5 s in 60 of the main thread, and 44% of the time the game's alerts took, **with no
repair station on the map**.

**Patches 0.57.0** hands its own loop the map's repair stations instead, by their kinds. Its rules and its answers are its own. It is temporary and stands down by itself ([register](../temporary-patches.md), row 30). The owner chose to patch it although its author is active.

### What else the steady cost is made of

Others' code, in ms a tick, as the two recordings with the setting on have it. Nothing here is changed.

| What | ms a tick | Note |
| --- | --- | --- |
| The game: each pawn's health, where it copies its list of conditions | About 4 | By samples. Copying is where samples land, so the true figure may be far lower. Only a change and two recordings would tell |
| The colonist bar's drawing | 1.4 | Once a frame |
| Fortified Features Framework: mechs looking for bills they may do alone | 1.0 to 1.5 | |
| Search and Rescue: its coordinator | 0.9 | |
| Vanilla Furniture Expanded - Factory: conveyors | 0.8 | |
| InterRim Ballistic Missile: whether a CIWS has power | 0.7 to 0.8 | |
| RimPacts: looking for a grav engine | 0.4 | |

## The recording of 6 Dec 2026, before the overnight slices

One recording by the owner, `20261206-085321` ("2 x maps, made after the unification of UI code and creation of the UI kit"), 60
seconds at superfast, save PG14, two maps, 278 pawns, 391 mods. It ran Framework 0.477.0 and Radio 0.233.0: the UI kit round, before
any slice of the 6 Dec round (Radio 0.234.0 on). So it is the **before** for every slice there that owes a recording
([frameworks to gather](../archive/frameworks-to-gather-2026-12-06.md), "The whole round in one order"); the owner's next recordings are the after.

| | 5 Dec, off, `20261205-000109` | 6 Dec, `20261206-085321` |
| --- | --- | --- |
| Ticks a second | 16 | 41 |
| Ticking, ms a tick | 37.49 | 17.17 |
| Pawns | 419 | 278 |
| Ours, share of ticking | 4.7% | 6.7% |
| **Ours, ms a tick** | **1.75** | **1.14** |
| The radio net's pass, ms a tick (with what it calls) | 0.413 | 0.26 |

- **The game ran more than twice as fast**, mostly from others' code costing less in this save and moment: The Dead Man's Switch fell
  from 8.4% to 0.4% of ticking and Combat Extended from 11.4% to 4.8%. Another save with 140 fewer pawns, so the whole tick is not
  comparable; ours, in ms a tick, is the fairer figure.
- **Ours is about a third lower** a tick. Our share rose only because the whole tick shrank.
- **The radio net's pass is steady, not a storm**: about 50 ms in every 5 seconds over the minute, from its once-a-second pass on each
  map (`recomputeIntervalTicks`, 60), never from being marked out of date again and again.
- **What is largest of ours** (`perf.py savings`): factory belts 0.18 ms a tick, the comp lookup lock's "nothing built on it" 0.10, the
  radio net's own work 0.10, belts waking stuck ones 0.10. Nothing new of ours above 0.1.
- **One small saving taken at once** (Framework 0.497.1): the night drive's and the power lines' `Current` asked the world for their
  component on every call, about 0.03 ms a tick between them. They, and three more like them, now keep it (`KeptWorldPart`), and a code
  guard (kept-world-part) refuses a new one.
- **166 errors in the log** in the minute, all "Attempted to access a tile with ID #, but it is out of range": ours. The owner's
  `Player.log` of the same day (`triage-log.py`) had 332 in under a minute, from the Radio's counselling and readings look
  (`CareWriters.PlacesFor`) measuring from a home in orbit to towns on the ground. Fixed in Radio 0.247.2, with fourteen more lists
  that put places nearest first, through `WorldPlaces.TilesApart` (infinity across layers). About 60 more calls of the game's measure
  remain in our code; most measure within one layer by construction, and none showed in the log.

## Round two: the recordings of 10 Dec 2026 (11 Dec 2026)

The owner asked on 11 Dec 2026: "Is there any optimizations that can be made, both presently and perhaps, with the planned unification of the
framework(s)?", and added: "Every little bit makes a difference". **Listed here; none of it is built yet.**

**Read from** the owner's recording `20261210-054831` ("2 x maps, with new living world sim updates, new microwave links"): save PG19, 400 mods,
301 pawns, 18 ticks a second, 31.65 ms a tick. Tools: `python scripts/perf.py savings`, `compare` against `20261206-085321`, and `callers`.

**Ours has more than doubled since 6 Dec**, in ms a tick: D'thorga Radio Framework from about 0.33 to 0.92 (1.9% to 2.9% of ticking), D'thorga
Framework from about 0.45 to 0.98 (2.6% to 3.1%). **All our mods: 8.2% of ticking, 2.60 ms a tick**, against 1.14 on 6 Dec. Most of the rise is work
added since: the radio's links between world tiles (Radio 0.233.0 to 0.369.0) and 91 Framework versions (0.477.0 to 0.568.0). Another save and nine
more mods, so the comparison is not like for like.

### What could cost less today

"Now" is the row's time in `perf.py savings`, ms a tick on average. "Saves" is the agent's guess [A], for the owner's next recording to measure.

| # | Where | Now | What wastes it | The change | Saves | Mod |
| --- | --- | --- | --- | --- | --- | --- |
| **R1** | Links between world tiles (`LinkBudgetService.EvaluateTiles` into `WorldTerrain.Between`) | 0.262 | Each look walks the planet's tiles from one end to the other again (`TileAir.StepToward`, 82%), though the ground never changes in a game | Keep each pair of tiles' ground profile once walked, for the game | about 0.2 | Radio |
| **R2** | Factory belts' pull (`TryPullFromDirPatch.Prefix`) | 0.234 | While any hopper anywhere is switched off or obeys its filter (the corpse fridge), every belt's every pull finds the building beside it, its comp and its Def's extension (`BeltAccess.StorageBeside` 55%, `RefusesBelts` 20%, `ObeysFilter` 15%) | Keep the cells that hold such storage, counted where `BeltGate` already counts them; a pull then asks one set whether the cell beside it is one | about 0.2 | Factory |
| **R3** | The radio net's pass (`RadioNet.Recompute`) and its walk through walls (`ObstructionService.Walk`) | 0.241, and part of 0.159 | Once a second every link on the map is worked out afresh, all in one tick, though turrets and stations never move and most wearers have not moved since | Keep a link whose two ends have not moved while nothing has marked the net out of date; spread what is left over a few ticks | 0.1 to 0.2 | Radio |
| **R4** | Waking stuck belts (`StuckBelts.WakeIfStuck`) | 0.124 | Every belt, every tick, reads both its state and its item count (`BeltRule.IsStuck` takes both as arguments) | Read the state first, the count only while it is Waiting | about 0.1 | Factory |
| **R5** | Hidden conduits and pipes under parked vehicles (`PipeUnderlay.Clear`) | 0.038 | **Vehicles at Work starts a vehicle by drafting it** (`VF.Ignition`); our vehicle event then takes up all its hidden conduits and pipes through the game's `Destroy`, and lays them again when it parks. Each piece taken up or laid makes the game rebuild that power or pipe net | Take them up only once the vehicle has left its cells: an engine started and stopped in place changes nothing | about 0.04, and fewer net rebuilds | Framework (vehicles) |
| **R6** | "Does this kind have that comp" (`DefComps.DefComp`) | 0.083 | A concurrent dictionary hashed on every ask | An array by the Def's index | about 0.06 | Framework |
| **R7** | Lights on standby (`CompPhobosStandby.SetInUse`) | 0.079 | Each light that changes asks the game to redraw its light grid (`CompGlower.UpdateLit`, 53%), as people walk in and out | **The owner's word first**: a light kept on a short while after its room empties would flip less, which players would see | up to 0.05 | Framework |
| **R8** | Triage's pass (`TriagePlanner.IngredientsPresent`) | 0.068 | Each operation's ingredients searched for again for every patient in the same pass (`RecipeDef.PotentiallyMissingIngredients`) | Ask once a recipe in each pass | about 0.04 | Medical |
| **R9** | The lookup lock's answer (`CompLookupLock.NothingBuiltOn`) | 0.067 | A set lookup, then the runtime's sealed check, on every comp lookup in the game | One table holding both answers | about 0.02 | Framework |
| **R10** | Engine sounds (`EngineSound.Tick`) | part of 0.035 | Every tick, a parked vehicle with its engine off works out its silence and sets four sounds off again | Return at once while off and already silent | about 0.01 | Framework (vehicles) |
| **R11** | A held thing's temperature (`HeldTemperature.TryGet`) | 0.036 | A dictionary look for each ask | Keep the last holder type's answer | about 0.01 | Framework |
| **R12** | A radio station's buttons while one is selected (`RadioPulse.Stations`) | **5.2% of the frame** outside ticking | Each frame, every colony building on the map is asked for a radio comp (`GetComp`, 70%) to find the stations | Read the net's own list of stations | most of it | Radio |

**Together, about 0.9 to 1.1 ms a tick of our 2.6** [A]: roughly a third of ours, a few percent of the whole tick. The game itself (56%) and other
mods (InterRim Ballistic Missile's CIWS 8.5%, Combat Extended 6%) stay far larger; these are the part that is ours to cut.

**R5 may also explain the 606 ms stall** [A, a lead, not shown]: that stall was the game rebuilding a power net
(`PowerNetManager.UpdatePowerNetsAndConnections_First`), and who marked the net is not on the stack. Hidden conduits taken up and laid again as
Vehicles at Work starts and parks its vehicles would mark it. The recording after R5 will say.

### What one systems model would save

The planned [one systems model for vehicles and buildings](../machines-and-chemistry/machine-systems.md) can cut what both sides cost as the code moves, the vehicles first.
The vehicles' whole model takes about 0.2 ms a tick today, four times its 0.05 ms budget (that record's "Measured today").

| # | The saving | Why it saves |
| --- | --- | --- |
| **U1** | **A machine at rest costs one comparison**: nothing running, nothing flowing, nothing changed since its last look | Most of the 35 vehicles stand parked most of the time and still run the whole look, about 0.7 ms each. The integrator already catches up the hours missed (up to `maxCatchUpHours`, 24), so a resting machine needs its full look only when something changes, or a few times a day. The largest single saving in the vehicles' model [A] |
| **U2** | No new objects each look | Each system's context is made afresh for every system on every look today (`new SystemContext`, about twenty places); one kept for each system saves the garbage |
| **U3** | Each comp and Def extension a machine needs is found once, at spawn | Some are asked for on every use today: the submarine comp inside every input's reading (`Submersibles.CompOf`), the generator set and tank in each conduit update |
| **U4** | Inputs that read the world are read once a look | Room temperature or part health read by several flows is read once, not once for each |
| **U5** | One power-net ledger, summed once a net each look | Every machine on a net reads the sum instead of walking the net; it never changes what is joined, so it never causes a rebuild |
| **U6** | One event log and one history writer | One path to make cheap, instead of the vehicles' and the plants' two |
| **U7** | Every machine on the game's rare-tick spread, each kind timed by its own `PhobosTiming` section | No map-wide sweep in one tick, and each kind's cost always visible in a recording |

**U1 and U2 belong in slice 1**, the core move, since that slice rewrites the look anyway; U3 to U5 come with the building comp (slice 2).

**Built in Framework 0.625.0** (12 Dec 2026), to be measured in the owner's next recording against `20261210-054831`:

- **U1, built narrower than listed** [A]: a vehicle at rest skips **up to three looks in four** of its model, not all but one comparison
  a few times a day. At rest means its last full look found it spawned, its engine off, not moving, no load drawing, no part condition and
  no stage with an effect in force, and every reading drifting less than 0.1% of its range an hour. It stays at rest while it keeps its cell,
  map and game hour, its fuel, and the air within 0.5 degrees; a quantity changed from outside, a fitting or a vehicle event ends it at once.
  Only the model's part of the look is skipped (`UpdateNow`); lamps, fire, pipes and the rest run as before. **What it costs in truth** [A]:
  a resting vehicle's readings may stand up to 750 ticks (about 12 seconds at normal speed) behind, and a load that switches itself on in
  that time is caught up as if it had run from the last full look. Three in four was chosen so that both stay small; once measured, it can
  go further.
- **U2, built**: each system keeps one context for reading and one for the per-look stage path (30 of the 34 places that made one); an
  event's and a condition's stage still make their own, as they give it a key. The flow samples and the integrator's working space are the
  system's own (the core move).

### What round two built (12 Dec 2026)

The owner's go of 12 Dec 2026: "Yes, let's proceed", to building R1 to R12 save R7. Each is its own commit; the owner's next recording on the
same save measures them, against `20261210-054831`.

| # | What became of it | Version |
| --- | --- | --- |
| R1 | **Built.** The walk between two tiles is kept for the game (`TileAir.KeptLeg`, at most 4,096 legs); each tile's hills are still read afresh, as another mod may change them in play | Framework 0.617.1, Radio Framework 0.402.1 |
| R2 | **Built.** `BeltGate` keeps the cells of the storage the pull's prefix acts on, by map and cell | Factory Additions 0.19.1 |
| R4 | **Built.** The state first, the item count only while Waiting | Factory Additions 0.19.1 |
| R6 | **Built.** An array by the Def's index; safe from any thread, as an answer is one byte written the same by whoever works it out | Framework 0.617.1 |
| R10 | **Built.** | Framework 0.617.1 |
| R11 | **Built otherwise than listed.** The time was in the cargo fridge's reader, which the game runs for every pawn's pack: it asked the vehicle for its systems by the game's search, and now through Vehicle Framework's kept comps (`GetCachedComp`, all of a vehicle's comps, the last found first). The registry's own lookup is left as it was | Framework 0.617.1 |
| R12 | **Built.** Through `DefComps`, with no lists made | Radio Framework 0.402.1 |
| R3 | **Not built: it needs a design first**, under the radio's rule that a design states its cost and what makes it run again. A kept link must know when walls, doors, the noise sources or either end's gear change; the noise snapshot already has a signature, the walls and doors have none | |
| R5 | **Built, on the owner's answer of 12 Dec 2026**: "Keep them down until it moves" (the other option offered: "As now: up when the engine starts"), replacing their rule of 13 Nov 2026. `UnderlayRule.Lays` no longer reads the engine; the ignition events no longer take pieces up or lay them. The grid still gives a running vehicle nothing, so nothing is charged twice | Framework 0.618.1 |
| R7 | **Built, on the owner's answer of 12 Dec 2026**: "Stay on briefly" (the others offered: "Stay on an in-game hour", "As now: off at once"). A light stays on 600 ticks after its room empties (`StandbyPowerRule.LightHoldTicks`), only if it was on | Framework 0.618.1 |
| R8 | **Not needed**: triage already asks once a recipe in each pass (`TriagePlanner.IngredientsPresent` keeps its answers for the pass); what is left is the game's own search for ingredients | |
| R9 | **Not built: nothing worth gaining.** An unextended comp already answers from one set lookup; only an extended one asks the runtime too | |

## Round three: the recording of 15 Dec 2026

The owner's recording `20261215-062932` ("2 x maps, many new features/changes/improvements/etc, much lower TPS/FPS though"), read the same day against
`20261212-232527`. **The two are not like for like**: save PG24 against PG21, 489 spawned pawns against 383, 402 mods against 405, 11 mods' settings changed.
Ticking rose from 21.3 to 36.3 ms a tick (31 to 18 ticks a second). **Most of that is the game's own** (RimWorld +8.5 ms a tick, Combat Extended +2.1 ms), which fits
the extra pawns.

**Signals and Society's ticking did not grow**: 1,264 ms in the 60 seconds against Radio Framework's 1,272 ms before. Its share a tick rose (0.67 to 1.19 ms) because the
game ticked fewer times. **Its main-thread total did grow**, from 1.4 s to 4.1 s, all of it in what draws while something is selected or a window is open:

| What | ms in 60 s | Why | What became of it |
| --- | --- | --- | --- |
| The station's "Unplug all" button | 565 | Asked every frame while a station is selected, it walked every building the colony owns | **S1, built**: a station joins its map's list as it spawns (`CompRadio.StationsOn`, through the Framework's `MapRegistry`); the button and `RadioNet.CollectStations` read that list. Buildings only, the player's only, as before |
| Opening the joint research window | one stall of 266 | The plan steps hour by hour and asked how long a round would be away each time one could set out, again every hour while the answer was "never" (up to 14,400 times); and the road to the town (107 ms of world pathing the first time, kept a day after) | **S2, built**: each round size's answer is kept for the plan. The first road look is left as it is: it is kept a day already |
| The mail window's list of kinds | one stall of 73, every 250 ticks while open | Each kind's time was worked out twice: once for its line, once inside its refusal | **S3, built**: `SatelliteMail.Refusal` takes the estimate the caller already has |
| The mail map's picture | 423 | Painted at most 2 ms a frame, only when the mail needs a new stretch of the planet | **Left alone**: as designed |
| The coverage overlay | 1,221 | At most 1.5 ms a frame while a station or antenna is selected, then 0.5 ms a frame to finish | **Left alone**: as designed, and the player's choice |
| The radio net's recompute | 932 (about 52 ms a run, the longest 83 ms) | See below | **N1 to N4, built** (Signals and Society 0.481.0), as below |

S1 to S3 are Signals and Society 0.480.1. The owner's next recording on the same save measures them.

### The radio net, kept and spread (design, 15 Dec 2026)

**What it does today.** Every 60 ticks, and at once when marked dirty, `RadioNet.Recompute` throws away every link and works them all out again in that one tick:
the noise snapshot, the stations, every worn and carried radio and base turret, then **one link budget for every radio against every antenna of every station**
(an obstruction walk and the link sums each). It grows with the radios and the antennas multiplied together, so a larger colony pays twice over. On the owner's
colony that is about 52 ms a run, once a second at normal speed: a small hitch the player can feel.

**The design (agent's proposal, for the owner to revise):**

| # | What | What it costs | What makes it run again |
| --- | --- | --- | --- |
| N1 | **Keep each link while its two ends and the map are unchanged.** A link is kept by its radio and its station antenna, with what it was worked out from: each end's cell, the radio's own gear (its kind, power and upgrades, as a version number), the map's change count (walls, doors, rock, roofs, coax, antenna ports, upgrades: `RadioCoverage.ChangeCount`, which the coverage picture already trusts), the noise snapshot's signature (machines and jammers) and the cell scale. Where all of these match, the kept link is used as it is | One small record a link, as `pairs` holds now; a comparison of six numbers a link a run | Either end moving a cell, a gear change, a change on the map, the noise changing |
| N2 | **Spread what is left over the 60 ticks.** The links to work out again are worked through a few a tick, at most a time budget a tick (an authored 0.5 ms in `RadioRulesDef`), and the new set takes the old one's place only when the round is done, so everything that reads the net sees one whole set | At most the budget a tick, whatever the colony's size | As now: the 60-tick round |
| N3 | **A change at a station works out only that station's links at once.** A station built, switched off, unplugged or broken (the cases that mark the net dirty today) has its own links done in the tick it happens; the rest keep theirs | That station's links only | The events that mark the net dirty today |
| N4 | **Timed under its own section**, `PhobosTiming` "radio net", so its cost is visible in every recording | None | |

**What it costs in truth** [A]: a link to a colonist who walked a cell may stand up to 60 ticks old (about a second at normal speed), as it can today. With N2, what changed
early in the round is seen when the round ends, not at its start, so at most two rounds (about two seconds) at worst. **A sitting, working or sleeping colony costs
almost nothing**; a colony where everybody walks costs what it does now, spread so no single tick carries it.

**What the build must check first**: everything `LinkBudgetService.Evaluate` reads for a map link joins the kept link's signature. Rain fade is read only for
microwave links between tiles, not on the map, but the build lists every input before it is relied on.

**The owner's answers** (15 Dec 2026: "Yes, build the radio net design with your leans"), each the agent's lean it took:

1. **Build N1 to N4**: yes.
2. **The budget a tick**: 0.5 ms (`netBudgetMsPerTick`).
3. **Exact cells**: a link is kept only while both ends stay in their cells. Near enough waits for a recording.

**How it was built** (Signals and Society 0.481.0), where it differs from the design above:

- **N1**: each kept link is held by its radio, its station and which of the station's antennas, with one number for what it was worked out from: both
  ends' `RadioEndpoint.Fingerprint` (cell, power, gain, height, amplifiers, noise figure and cuts, mode, kind, bands, coax, tuning, beam bearing and
  the like) and the map's (`RadioCoverage.ChangeCount`, the noise signature, the cell scale, the rules). **Added in the build** [A]: every kept link
  is worked out afresh at least every `netMostKeptRounds` rounds (10, about ten seconds at normal speed), whatever happens. The build found two inputs
  no map event counts: **a door that opens** (an open door does not block, `ObstructionService.Walk`) and **HF's skywave** ("open on this path
  today"). Both are caught by that limit, so a link may stand up to about ten seconds behind either. Rain fade is read only between tiles.
- **N2, built otherwise than listed**: the round still publishes one whole set of links in one tick. Within it, a changed link is worked out at once
  while the round's 0.5 ms lasts; past that it keeps its old value and is queued with its ends as they are now. The ticks between rounds work the
  queue, oldest first, 0.5 ms a tick; what they work out shows at the next round. What the queue has not reached by then is queued again with fresh
  ends. So a changed link is at most about two rounds behind, as stated.
- **N3 falls out of N1**: a station built or brought back has no kept links, and a link never worked out is done at once, outside the budget. A
  station switched off, unplugged or broken drops out of the round with its links. Nothing else is done again.
- **N4**: `PhobosTiming` "radio net", around the whole tick (the round and the queue).
- **Memory**: one small record a link met in the last round; links whose radio or antenna is gone are dropped at the round's end.

## Round four: the recording of 18 Dec 2026

The owner asked on 18 Dec 2026: "Is there any optimizations to be made?", and added "However small". **Listed here; only P3 is built** (Patches 0.64.1), and P2 is left alone on the owner's word.

**Read from** the owner's recording `20261218-043440` ("before the new vehicle systems"): save PG3, 409 mods, 317 pawns, one map, 31 ticks a second, 23.03 ms a tick.
Tools: `python scripts/perf.py report`, `savings` and `callers`.

**Ours is about 1.2 ms a tick, 5 to 6% of ticking.** The tool says 3.25 ms (14.1%), but 2.07 ms of that is our own game meter (`GameMeterMaps`), which runs only while a
recording listens. On 10 Dec ours was 2.60 ms, on two maps and another save, so the two are not like for like.

### Larger savings, in other mods' code

| # | What | ms a tick | Why | Whose, and how it stands |
| --- | --- | --- | --- | --- |
| P1 | **Combat Extended's loadout search** (`JobGiver_UpdateLoadout.FindPickup`) | 1.48 (6.4%) | It looks over the map for what a loadout lacks when a person's next job is chosen; 63% of it is asking whether a thing can be reached | Active. **Nothing to patch yet.** Worth trying first: loadouts that ask for things the colony does not have, inferred to repeat the search and not confirmed |
| P2 | **Weighing a vehicle while it is loaded** (`JobDriver_LoadVehicle.ShouldFailJob`, Vehicle Framework) | 1.34 (5.8%), only while loading | Each loader's job asks whether the vehicle is overweight every time the job checks itself, and each answer weighs the vehicle's cargo again | Updated 18 Nov 2026, marked for 1.7. **Left alone**: the owner's card `perf-vehicle-weighing`, 18 Dec 2026, "Leave it" (it costs nothing when no vehicle is being loaded) |
| P3 | **The close-in guns' power check** (`Building_CIWS.HasSufficientPower`, InterRim Ballistic Missile) | 0.60 (2.6%) | Every gun, every tick, goes through every powered thing on its grid to find the other guns, before it looks for anything to shoot at | Updated 30 June 2026, marked for 1.6 only; the uploader answers none of the newest 50 comments, several of which ask for 1.7 (read again 18 Dec 2026 with `workshop-research.py report`). **Built, Patches 0.64.1** (`CiwsPowerPatch`; the owner's card `perf-ciws-power`, 18 Dec 2026, "Patch it"; [temporary patches](../temporary-patches.md) row 32) |

- **How P2 would have been fixed** (not built: the owner chose to leave it): keep the answer for each vehicle about half a second. A loader might then carry on for that long after the vehicle fills. The build checks first what
  putting the load in does with a full vehicle.
- **How P3 is fixed** (Patches 0.64.1): a prefix on `HasSufficientPower` keeps what the guns on a grid need together for about half a second, and read the grid's stored power fresh each tick as now. A gun just built or cut off
  would be counted up to half a second late; a drained grid would still stop them at once.
- **Both figures are the most a fix could save**, not what it would. How many people were loading, and how many guns stand on the grid, was not counted.

### Small savings, in ours

| # | What | ms a tick, at most | What to do |
| --- | --- | --- | --- |
| P4 | Vehicles' regular look (`CompTickRare`) | 0.09 | Step 1 of [the machine model's finishing plan](../machines-and-chemistry/machine-systems.md#the-finishing-plan-18-dec-2026) |
| P5 | Belts finding the storage beside them (`BeltAccess.StorageAt`) | 0.04 | Keep the answer, as R2 does for the pull's prefix |
| P6 | The record of unfinished work (`GameComponent_PhobosResumableWork.Current`) | 0.03 | It is looked for among the game's components on every ask; remember it for the game in play. `GameComponent_PhobosCreditUnion.Current` is the same, and is asked every frame |

**Together about 0.16 ms, under 1% of a tick**: done when someone is in that code already, not for their own sake.

**Looked at again and left alone:** triage (0.06 ms, R8) and the comp lookups' shortcut (0.05 ms, R9), both settled in round two; waking stuck belts (0.03 ms), already cut by R4;
the radio net (0.25 ms), part of which is the budget it was given.

### Two things the recording does not mean

- **The game's health tick (14% of ticking) is not a fault to fix.** 99.7% of its samples land on copying the list of a pawn's conditions, which would fit a pawn with thousands
  of them. A save from the same day (`Autosave-9`) has none: 315 pawns on maps hold 923 conditions, about three each. The samples most likely land beside the real work, not on it [A].
- **The meter makes our share look worse than it is in play.** A lighter meter would give truer recordings, not a faster game.

## Round five: the recording of 22 Dec 2026

The owner asked on 22 Dec 2026 why the meter's own methods stood at the top of the busiest methods, then: "let's do that, and I also want to see
where else you can do optimizations from the latest recording ... many small optimizations can add up into a huge one".

- **The recording**: `20261222-101555` ("Weirdly poor performance #1"), 60 seconds, save PG5, one map, 341 pawns, 411 mods, 28 ticks a second,
  23.34 ms a tick, 10 frames a second.
- **Ours in all** (`perf.py savings`): 15.9% of ticking, 3.71 ms a tick, and 6.9% of the main thread outside ticking, in 296 pieces of work.
- **The meter is 2.19 ms of the 3.71**: `GameMeterMaps.ThingEnd` 1.708, `ThingStart` 0.448, `Start` 0.037. Everything else of ours is about 1.5 ms a
  tick, the largest piece `RadioNet.MapComponentTick` at 0.212.

### The meter, cut (Framework 0.848.1)

| | Before | Now |
| --- | --- | --- |
| One map | A call before and after every thing's tick, on every tick; two timestamps a thing on one tick in 4 | **Nothing on a thing's tick.** The game's three tick lists (`TickList.Tick`) are timed whole: six timestamps a tick, every tick, no scaling |
| Two maps or more | The same | The same calls, with timestamps on one tick in 7 with two maps, 13 with three, 19 with four and 31 from five (Framework 0.848.3). **Thinning with more maps up to a limit is the owner's answer** to card `meter-thing-sample` (22 Dec 2026), **and so are the odd figures**, chosen over 8, 16, 24 and 32 the same day; the steps and the limit of 31 are [A]. It was one in 16 in 0.848.1 alone |

- **Why the lists with one map**: timing thing by thing is only for sharing the time between maps. The "things" figure stays in the report.
  With one map it now also holds the little time the lists spend between things, and things on no map.
- **Not explained** [A]: a timestamp costs about 25 ns on the owner's PC (measured outside the game), which does not add up to 2.19 ms a tick
  unless far more things tick than expected or the sampler over-counts where it can stop a thread. The next recording will say which.
- **A long memory watch (`perf.py watch`) listens to the same meter**, so until the kit asks only for the counters a watch reads, a watch has these
  patches in for as long as it runs. That is the one way this cost reached ordinary play.
- **Comparing across this version**: a recording from Framework 0.725.0 to 0.848.0 shows about 2 ms a tick of ours that a later one does not.
  That is the meter leaving, not a saving in play (`config/performance-notes.json`).
- **For a next game**: the meter patches RimWorld's own methods and stays here. What carries over is in the kit: a recording's own cost shown
  apart, and a watch that asks only for what it reads.

### Small savings, built (Framework 0.848.2, Signals and Society 0.538.1)

| What | In the recording | The change |
| --- | --- | --- |
| The credit union, the sea's letters, the sea's traffic, unfinished work and identity cards, each found by `Game.GetComponent` at every ask | 38 ms of the minute, 20 of it the credit union's (asked every frame by the Ledger's arcs on the world map) | `RememberedPart.Of`, the keep the Framework has had since 0.455.1 |
| The mail's map (`MailMap.Places`) | 141 ms of its own with the mail open | The tiles on the shown way are gathered once a draw; each place asked every leg, twice a frame |

### Looked at and left alone (22 Dec 2026)

- **Every other `GetComponent` of ours** (about 110 asks in 79 files): the keep is right for all of them, but none shows in the recording, and
  a sweep would cut across files other work is in. Each takes `RememberedPart.Of` when its file is next touched, as the rule for shared helpers says.
- **The radio's budget loops** (`RadioNet.Refresh`, `RadioCoverage.Work`; 159 ms shown in `Stopwatch.Elapsed`): one clock read for each link or
  each handful of cells is cheap beside the work it guards. The time most likely lands there because reading the clock is a place the
  sampler can stop a thread [A].
- **Belts finding the storage beside them** (P5 of round four, 0.019 ms a tick now): VFE Factory's kept neighbour is the building on the cell,
  which need not be the storage our own search finds there, so using it could make a belt read the wrong store.
- **Triage** (0.076 ms a tick): nearly half is the game ending a job, and the rest was settled in round two (R8).
- **The cover picture** (`RadioCoverage`, 1.4% of the main thread): the player's picture being painted, held to its budget a frame.
- **Buttons and windows that translate their words every frame** (the radar site's and vehicles' caravan buttons, the mail window): each is
  under 0.4% of the main thread and only while its thing is selected or its window open. Keeping words needs a sure signal that they
  changed, which these do not have; not worth a wrong label.
- **`RelayNodes.BestChain`** (338 ms from four callers): each caller asks for its own pair of ends, so one kept answer would not serve
  another. Left for a recording where it stands higher.

**What round five saved in ordinary play** [A, from the recording, not measured again]: about 0.02 ms a tick, and about 0.2% of the main
thread with the mail open. The large change is to recordings themselves: about 2 ms a tick.

### The owner's two answers (22 Dec 2026)

- **`meter-thing-sample`**: "One tick in 8, but divide further as there are further maps open, up to a limit? Would that be better, maybe?" Built as
  asked in Framework 0.848.3 (`GameMeterRule.ThingSampleFor`). **My view, asked for** [A]: yes, it is better than one fixed figure. What a
  recording pays grows with how many things tick, and each further map brings more of them, so thinning keeps the cost about level. Its price is
  that a small map's figure gets rougher as maps are added: at five maps and 28 ticks a second a minute holds about 50 timed ticks. A count of
  ticking things would follow the cost more closely than a count of maps, but it would change tick by tick; maps are steady and simple.
  **Why 7 and not 8**: the game ticks rare things once in 250 ticks and long things once in 2,000, each in its own fixed turn. Every 8th tick
  always lands on the same turns, so half the rare things and seven eighths of the long ones would never be timed themselves (fair on average,
  since the timed ones are scaled up, but which are timed would hang on their IDs). A figure that is no multiple of 2 or 5 reaches every turn.
  The old one in 4 had the same flaw. Asked by card in the session; the owner chose 7, 13, 19, 31.
- **`measure-own-cost-rule`**: "Yes, a shared rule". It is phobos-modkit's `rules/measuring.md` (kit 1.304.0), read here from the pin of the same day, before building or changing anything that measures the game.

### The owner's recordings after the cut (22 Dec 2026)

Two recordings of the same save (PG7, one map), read with `perf.py report`, `savings` and `compare`. A recording measures; it is no test.

| | Before the cut (10:15) | After (11:44) | After (14:14) |
| --- | --- | --- | --- |
| Ticks a second | 28 | 31 | 15 |
| Ticking, a tick | 23.34 ms | 23.32 ms | 39.87 ms |
| Our mods, of ticking | 15.9% | 8.0% | 6.6% |
| Our mods, a tick | 3.71 ms | 1.86 ms | 2.63 ms |
| D'thorga Framework, of ticking | 11.5% | 3.0% | 2.4% |
| The meter, a tick | 2.19 ms | about 0.10 ms | about 0.13 ms |

- **The meter's cost fell from 2.19 ms a tick to about 0.1**, and `ThingStart` and `ThingEnd` are gone from the tables, as the one-map path
  intends. What is left is `Add` and `Start`, about eight calls a tick. That is some 10 microseconds a call against a clock read of about
  25 nanoseconds, so the sampler most likely still over-counts clock reads [A]; the true cost is probably smaller than shown.
- **The 14:14 recording is slow for reasons that are not ours**: the game's own code went from 12.07 to 22.55 ms a tick, with 360 pawns
  against 320. `HealthTick` rose from about 3.3 to about 5.6 ms a tick, far more than 12% more pawns explains; nothing in the recording
  says why (more wounds to copy, or a slower processor; the owner's CPU runs near its heat limit). Its worst hitch, 1,436 ms, was job
  searches led by Combat Extended and Fortified Features Framework.
- Our own largest pieces in it: `LinkBudgetService.EvaluateWorld` 0.35 ms a tick, `RadioNet.MapComponentTick` 0.22, `CompLookupLock.NothingBuiltOn` 0.11.
- The two-map path (one tick in 7) has no recording yet: the Osprey's cabin recording (CB0) will be its first.

## Round six: the recording of 28 Dec 2026

The owner called an audit of the last few days' changes on 28 Dec 2026, added "If you see any way to make performance optimizations while you're at it, then
absolutely take that advantage", and made a recording for it.

- **The recording**: `20261228-225318` ("Performance rec. after Framework code decoupling"), 60 seconds, save PG12, one map, 290 pawns, 415 mods,
  30 ticks a second at the fastest speed, 22.72 ms a tick, 12 frames a second.
- **Ours in all** (`perf.py savings`): 7.5% of ticking, 1.70 ms a tick, and 3.6% of the main thread outside ticking, in 259 pieces of work. About
  0.16 ms of that is the recording's own (`GameMeterMaps.Add` and `Start`, `PhobosTiming.Measure`).
- **Moving code out of the Framework's core changed no cost** [A]: the split of 28 Dec 2026 moved files between assemblies and left what they do alone,
  and ours came to 1.70 ms a tick in this recording and in the one made before the split, at 02:55 the same day (`20261228-025510`).

### Our own hitches

A steady cost of a millisecond matters less than one tick that takes a quarter of a second. The report's "longest unbroken stretches" names two of ours:

| What | How long | How often | Why | What became of it |
| --- | --- | --- | --- | --- |
| The hourly search for open orbit bounces (`RadioEme.Work`) | **233 ms in one tick** | Once a game hour for each home with a station that can bounce, asked by a powered sky mount's regular look | Every object in orbit, against every settlement of a faction that talks (twice where the town turns a beam up), against each of our ends: one whole link sum for each. It grows with the world's settlements | **Built, Signals and Society 0.579.0**, below |
| One faction's reach worked out afresh (`FactionDoctors.WorkOut`) | 74 ms at the longest, 243 ms over the minute in nine runs | One faction every 200 ticks (`factionReachStepTicks`), since Radio 0.137.0 | An HF link sum for each of the faction's settlements with each of our ends, and the repeater chain to the nearest | Left alone by the audit; **built in the follow-ups, Signals and Society 0.580.0**, below |

**How the bounce search is spread** (Signals and Society 0.579.0; the agent's choices, for the owner to revise):

- A home's **first** search is still done at once, so nothing reads "none open" wrongly after a load. That is one hitch a session, at its start.
- Every later hour's search gathers our ends, the far ends and what is in orbit as it begins, then works through them **at most 0.5 ms a tick**
  (`RadioRulesDef.bounceBudgetMsPerTick`, an agent default: the radio net's own most a tick), one home at a time, from the radio's game component.
- **The hour before's answer stands until the new one is done.** At 233 ms of work that is about 470 ticks, a fifth of the hour the answer is kept for.
- With no search under way, which is nearly always, a tick costs one comparison.
- **What it costs in truth** [A]: a bounce that opened or closed on the hour shows up to about eight seconds late at normal speed. The total work is
  the same; no single tick carries it.
- **Not measured yet**: the next recording across an hour's turn shows it, as `RadioEme.Step` in `perf.py savings` and as a missing 233 ms row in the
  report's longest stretches.

### The rest of the link sums

`LinkBudgetService.EvaluateWorld` is our largest method, 0.220 ms a tick (639 ms of the minute). `perf.py callers` says who asks:

| Who asks | ms in the minute | |
| --- | --- | --- |
| The bounce search | 229 | Spread, above |
| Factions' reach by HF and repeaters | 243 | Left alone, above |
| Urgent calls' look for who is in touch (`RadioUrgent.Look`, through convoys' gateways home) | 66 | Kept by `TickCache` already; left alone |
| Everything else | about 100 | Data ways, satellites, traders' calls |

The sum itself (one pass over the bands two ends share) was not made cheaper: every contact goes through it, and a change there is a change to physics.

### Small savings, built with the audit's fixes (28 Dec 2026)

Found by reading the code of 23 to 28 Dec beside the recording. Each is small; together they are for the owner's "a fraction of a millisecond per tick matters". **None is measured yet**: the
next recording shows them through `perf.py savings` and `compare`.

| What | Before | Now | Where |
| --- | --- | --- | --- |
| The radio net's round | Read a stopwatch's elapsed time at every step | Reads the clock once at the start, and again only after a link was worked | `RadioNet.Refresh`, `LinkOf` (Signals and Society 0.579.1) |
| A feedline's loss and length | `foreach` over a read-only list, which makes a new reader each time | A loop by index | `RadioEndpoint.FeedLossDb`, `FeedlineMetres` |
| Ground-wave ground by tile | Worked out from the biome at every ask | Kept by biome | `HfService.GroundAt` |
| Line hum | A closure made for every ask, and asked on a world with no lines | No closure; nothing at all with no lines; room for 8,192 kept answers | `LineHum.YearsAt` |
| A whip antenna's note | Built its text before asking whether notes were wanted | Asks first | `LinkBudgetService.NoteWhip` |
| A colonist carrying upgrade materials | Its `FailOn` worked out everything the building lacked, every tick | Once a second | `UpgradeJobs` (Framework 0.958.3) |
| A colonist fitting an upgrade | Worked out the order several times a tick | Once a tick | `UpgradeJobs` |
| A data cable's picture | `Map.GetComponent<T>()` for every neighbour drawn | The net kept on the cable when it is placed | `DataNet` |
| A call into another mod's code, timed | Built its label even with nothing measuring | Returns at once unless a meter, a capture or dev mode is on | `OthersCode`, `PhobosTiming.Measuring` |
| Path finding near protected zones | Every cell asked whether this colonist was lately turned back | Asked only while a turning back is in force for anyone | `ProtectionLine.AllowsCell` (Medical 0.57.2) |
| A belt looking for storage beside it | The game's generic search by kind | A plain look through the cell's things | `BeltAccess.StorageAt` (Factory Additions 0.23.3) |

### Seen by the audit and left for sessions of their own (28 Dec 2026)

Each needs a design choice or a recording of its own, so none was built in passing:

- **A faction's reach worked out afresh** (`FactionDoctors.WorkOut`, 74 ms hitches): spread within a faction, as the bounce search now is.
- **Local noise at an antenna** (`RadioNet.NoisePrint`, `LocalNoiseAtAntenna`): summed again every round, about 140 ms of the minute; keep it by cell until a machine changes.
- **Counting noisy machines** (`NoiseService.Count`): a checked store into a list for every building, a `ToString` for each machine, a list for each power net.
- **Smaller ones in the radio**: `RadioUpgrades.BandsOf` built again at every read, `RelayRule.Best` making its tables at every call, `HfStorms` asked afresh each time, the cable part of
  `WireWays.AnyHomeSends` outside its kept answer, and three screens that build a note before asking whether notes are wanted.
- **An attack run's weapon looked up from nothing each tick** (`AttackRunWeapons.Find`), and its buttons and pilot's view worked out every frame.
- **Belts**: the gate's table from cell to comp, and the prefix that wakes a stuck belt, which is the owner's design to change.
- **First sightings at a load**: 1,052 seen-in-play lines were held back in one start, 45 of them one note for 45 different drones.

### The follow-ups: what was built and what was left (29 Dec 2026)

The owner asked for the list above as one session (little CPU to spare on their PC, a failing cooler, so one run of the checks and one commit for all of it), with no new recording: every
figure below is from `20261228-225318`, read with `perf.py callers`. **None of what was built is measured yet.** The next recording shows each through `perf.py savings` and `compare`. Every
choice here is the agent's, for the owner to revise.

**Built** (Signals and Society 0.580.0, Framework 0.959.0):

| What | In the recording | What was built | What it costs in truth |
| --- | --- | --- | --- |
| A faction's reach worked out afresh (`FactionDoctors.WorkOut`) | 299 ms of the minute in nine runs, 74 ms the longest: 265 ms the radio net's own round asked for at once, 34 ms the search over the planet by HF (`HfReach.Best`, 224 ms in all its callers) | The round only starts a faction's reach; `FactionDoctors.Step` works through it from the radio's game component, at most 0.5 ms a tick (`RadioRulesDef.factionReachBudgetMsPerTick`, the bounce search's own figure), one home at a time. The search over the planet can stop between any two towns (`HfSearchRule.Walk`, `HfReach.Hunt`) | **The hitch moves, not the work**: the same sums, over about 150 ticks for the longest. The search near home through the repeaters is still one piece (about 8 ms a run). The answer before stands until the new one is done; a reach nobody holds is still worked out at once |
| Local noise at an antenna (`LocalNoiseAtAntenna`, `NoisePrint`) | 148 ms of the minute; a snapshot every round (100 ms) threw every kept sum away | `KeptNoise` keeps each cell's sum from one snapshot to the next, and throws away only the cells a changed source can reach | **How much it keeps is not known**: a source whose power moves each round (a wind turbine, a solar panel at dusk) counts as changed, and takes the cells in its reach with it. A kept sum is a fresh one but for the last bit of a double, from the order sources are added in (`KeptNoiseTests`) |
| Counting noisy machines (`NoiseService.Count`) | 67 ms of the minute, 39 ms of it a checked store into a list of the game's base type | The list holds a small struct, so no store is checked; a rest state's name is a constant, not a `ToString`; nothing is put together for notes with them off | None |
| The bands a station can use (`RadioUpgrades.BandsOf`) | 31 ms | Kept on the antenna and the radio until an upgrade is fitted or taken off | None |
| The best chain of repeaters (`RelayRule.Best`) | About 25 ms of its own | Each hop's sum is asked once a search (`Once`), up to 4,096 pairs | None |
| Three screens' testing notes | Not in the recording (none was open) | A town's radio tab, line hum and the mail map put a note together at one frame in fifteen (`Seen.OnThisFrame`) | A note may come fourteen frames late |
| First sightings at a load | 1,452 and 1,497 notes in the first ten minutes of two starts | Ten more keys sampled (`SeenSampleRule.Keys`): 1,131 and 1,179 left | **Not enough**: each mod's log allows 400 Info lines in ten minutes, and with every key sampled about 1,050 would remain. Card `seen-log-lines` |

**Looked at and left alone**, each with its reason:

| What | Why it was left |
| --- | --- |
| HF storms asked afresh (`HfStorms`) | 2 ms of the minute, and no storm ran: the recording shows no cost to cut |
| The cable part of `WireWays.AnyHomeSends` | No stack in the recording leads there |
| "A list for each power net" in the count | Not found in our code: there is one list for a map |
| An attack run's weapon looked up each tick (`AttackRunWeapons.Find`), its buttons (`RunGizmos`), the pilot's view (`PilotView`), the emission button, a dry dock's lay-down buttons, the abandon-ship look for a shore | **None is in the recording, and none could be**: no aircraft flew or was selected, and no gate or foundering hull was selected. The handoff's rule was to change only what the recording shows. What reading found, for a session with such a recording: find the weapon once in `RunStep` and hand it on; work the pilot's view out once an inspect pane; let `HullLoss.Abandon` find the shore once. None changes an answer |
| Belts: the gate's table (`BeltGate`) | 18 ms of the minute in `PrefixActsAt`, 0.010 ms a tick. It is a set of numbers looked up, not a table built at each call, and round one's reason holds: the belts' own mod keeps each belt's neighbours |
| Belts: the look that wakes a stuck belt (`StuckBelts.WakeIfStuck`) | 58 ms of the minute, 0.034 ms a tick, about 29% of Factory Additions' 209 ms. **The owner's design (30 Oct 2026), so a card, not a change**: `belts-stuck-look`, answered 29 Dec 2026, "Leave it as it is" |
| D'thorga Industry: a trader with no faction, goods nobody can carry | Ruled out by reading: neither can happen as the code stands |

**Beside the savings**, the same commit put right what the audit's first piece asked about (what a vehicle's sling, tow bar, tanks and magazines do with their load when it ends) and six
leftovers; they are in Framework 0.959.0's changelog and [the mistakes page](../../modding/mistakes.md#what-a-comp-holds-goes-nowhere-by-itself). Two of its choices wait for the owner as cards:
whether a tank's load spills when its vehicle is taken apart, as built (`tank-taken-apart`), and what becomes of a vehicle carried in a hold when its carrier is lost away from any map, which
was left as it is (`hold-lost-off-map`). **Both were answered on 29 Dec 2026 and built in Framework 0.960.0**: a load is set down as its own item
where it has one, and spills only as the last resort (the owner: "If it's chemfuel, then it should 'spill out' as chemfuel itself, not the puddles"), and a carrier lost away from a map leaves
what she carried at a depot beneath her ("A wreck site on the world map"). **The belts' look stays as it is** (card `belts-stuck-look`, the same day: "Leave it as it is";
`config/performance-notes.json` says so). **The colony's noise sums did not move**: `python scripts/machine-noise.py colony`
was run on save PG11 (3,342 machines making noise, 816 sources once merged, 17 antennas and telescopes), and the same machines were handed to the build of `tools/NoiseReport` made on
28 Dec, before this work: the two answers are the same to the last digit. That holds for the physics the tool compiles. The tool never goes through `NoiseService`, so it cannot
prove the kept sums in the game; the game-free tests do.

## Round seven: the recordings of 29 Dec 2026

The owner's pair around the update that brought the C-27J's large bombs: `20261229-024356` (Framework 0.958.3, Signals and Society 0.579.1) and `20261229-034610` (0.965.0, 0.580.2). **Not
like for like**: save Autosave-8 at superfast against PG13 at normal speed, so a tick's 21.4 ms against 25.3 ms says nothing about the update.

**The bombs are not in it** ([ramp-bombs.md](../aircraft/ramp-bombs.md#its-cost)). Signals and Society went from 0.55 to 1.08 ms a tick, about 740 ms more in the minute, and two things account for it:

| What | Cost in the minute | Why it was not in the first recording | What became of it |
| --- | --- | --- | --- |
| The bounce search (`RadioEme.Search.Run`) | 497 ms: one run of 200 ms at 4.4 s, then about 297 ms in runs of 2 ms or less | It runs once a game hour. The first recording did not cross an hour's turn, or held no ask | **As designed** (round six): a home's first search after a load is done at once, the next is spread. This is its measurement |
| Research papers (`JointResearch.StartFor`) | 260 ms in 24 runs, 25 ms the longest | Nobody looked for a paper to read | **Built, Signals and Society 0.580.3**: the paper's field is looked at first, and the game's answer on the project in hand, which walks every colonist on every map, is kept for a second. A paper may be offered up to a second late |

**What round six's follow-ups saved**, read from the same pair, as milliseconds in the minute:

| What | Before | After |
| --- | --- | --- |
| The best chain of repeaters (`RelayRule.Best`) | 263, 18 the longest | 11, 5 the longest |
| Local noise at an antenna | 143 | 95 |
| Counting noisy machines | 64 | 49 |
| The bands a station can use | 27 | 0 |
| A faction's reach | 131 in ten runs, 30 the longest | 183 in 72 runs, 33 the longest |

The first recording ran about 1,940 ticks and the second about 1,510, so a fifth less is no saving by itself: the noise sums and the count are little changed, the first and fourth are real. **A
faction's reach is spread now but for one ask**: somebody's skill advice by radio (`RadioAdvice.SeekFaction`) still works a faction out at once when nothing is kept, 33 ms, once in the minute.
Left alone: it needs an answer there and then.

**The meter's own cost** (`GameMeterMaps`, with two maps) was 2,538 ms of the first minute and 1,929 ms of the second, inside the Framework's share. A player never pays it.

## Measuring it

Same save (PG11), same view, zoom and speed, 60 seconds each, in D'thorga Companion:

1. **With both updates and the setting on.** Against `20261204-191950` this shows everything together.
2. **The same with the setting off**, straight after. Against the first, this shows the lock alone; against the old recording, our own savings alone.

Then `python scripts/perf.py compare` on each pair.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (18 Dec 2026):** the first round (Framework 0.442.1, Radio 0.189.1) and the game's lock (Framework 0.442.2) are built and [measured in the owner's game](#what-the-recordings-after-say-5-dec-2026): **our own code fell from 11.9% of ticking to about 6%**, and the lock's setting gains something like a tenth of a tick. [The constant lag](#the-constant-lag-5-dec-2026) was read next: Framework 0.455.1 and Patches 0.57.0 are built for it, not measured on their own. [Round two](#round-two-the-recordings-of-10-dec-2026-11-dec-2026), read from the recording of 10 Dec when ours had risen to 2.60 ms a tick, is [built in part](#what-round-two-built-12-dec-2026) (Framework 0.617.1, Radio Framework 0.402.1, Factory Additions 0.19.1: R1, R2, R4, R6, R10, R11, R12; R5 and R7 in Framework 0.618.1, on the owner's answers of 12 Dec 2026), not yet measured; R3 waits on a design; U1 to U7 come with one systems model. [Round three](#round-three-the-recording-of-15-dec-2026), read from the recording of 15 Dec 2026, built S1 to S3 (Signals and Society 0.480.1), not yet measured; [the radio net kept and spread](#the-radio-net-kept-and-spread-design-15-dec-2026) (N1 to N4) is built on the owner's word (Signals and Society 0.481.0), not yet measured. [Round four](#round-four-the-recording-of-18-dec-2026), read from the recording of 18 Dec 2026, found ours at about 1.2 ms a tick and the larger savings in other mods: two cards wait for the owner, and its own savings are still to do.
