# Performance savings, December 2026

**Status (4 Dec 2026):** the first round is built (Framework 0.442.1, Radio 0.189.1); the "after" recording is not made yet.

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
- **The owner's own Crisis Prayer fix** (0.383): not a mod of ours that ships, so it is the owner's to decide.

## The game's lock

RimWorld 1.7's `ThingWithComps.GetComp` asks `GenTypes.IsSealedWithCache` whenever a thing with three or more comps has not got the one asked for. That
method takes a lock and looks in a dictionary, to learn something the runtime answers at once (`Type.IsSealed`). In this recording it was 15% of our own
time, through 43 of our methods, and up to about 40% of all ticking, the game's and every mod's together. **That second figure is an upper limit.**
