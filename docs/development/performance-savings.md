# Performance savings, December 2026

**Status (5 Dec 2026):** the first round (Framework 0.442.1, Radio 0.189.1) and the game's lock (Framework 0.442.2) are built and [measured in the owner's game](#what-the-recordings-after-say-5-dec-2026): **our own code fell from 11.9% of ticking to about 6%**, and the lock's setting gains something like a tenth of a tick.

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

## Measuring it

Same save (PG11), same view, zoom and speed, 60 seconds each, in D'thorga Companion:

1. **With both updates and the setting on.** Against `20261204-191950` this shows everything together.
2. **The same with the setting off**, straight after. Against the first, this shows the lock alone; against the old recording, our own savings alone.

Then `python scripts/perf.py compare` on each pair.
