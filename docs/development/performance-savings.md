# Performance savings, December 2026

**Status (4 Dec 2026):** the first round (Framework 0.442.1, Radio 0.189.1) and the game's lock (Framework 0.442.2) are built; no "after" recording yet.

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

## Measuring it

Same save (PG11), same view, zoom and speed, 60 seconds each, in D'thorga Companion:

1. **With both updates and the setting on.** Against `20261204-191950` this shows everything together.
2. **The same with the setting off**, straight after. Against the first, this shows the lock alone; against the old recording, our own savings alone.

Then `python scripts/perf.py compare` on each pair.
