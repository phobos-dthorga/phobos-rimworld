# Hand-off: the rest of slice 3 of factions that plan their attacks (15 Dec 2026)

**The owner asked for this** (15 Dec 2026): "I want you to create a new session where you work on the next several slices, as far as you
can go, without my input until I wakeup next". The session "faction attacks overnight slices" built slice 2's second half and slice 3's
first step, then stopped and wrote this hand-off for the session that takes slice 3 on.

**Status (15 Dec 2026):** step 1 is built (D'thorga Framework 0.710.0; [as built](../world/faction-attacks.md#slice-3-first-step-as-built-15-dec-2026)).
Steps 2 to 5 are built too, as far as the owner's cards allow (D'thorga Framework 0.714.0, Signals and Society 0.492.0;
[as built](../world/faction-attacks.md#slice-3-steps-2-to-5-as-built-15-dec-2026)). FA18's aim is built (card `fa-plan-aim`, owner's choice "Go for the stores, then assault"; D'thorga Framework 0.716.0, Signals and
Society 0.494.0; [as built](../world/faction-attacks.md#fa18s-aim-as-built-15-dec-2026)). **Left**: step 5's means
lost, waiting for slice 4; the listening post at a repeater mast (RC11), became slice `fa-s9` and was [built on 23 Dec 2026 in Signals and Society 0.545.0](rtg-carried.md#as-built-the-listening-post-rc11-rc17-to-rc24);
and the perf recording, waiting for the owner's word.

## Read this first (gotchas)

- **The storyteller keeps the clock.** A plan never makes, moves, resizes or cancels a raid. It only gives the storyteller's raid a home,
  and later an aim and a way in. `RaidChoices` puts back whatever a look ahead chose (src/AGENTS.md).
- **Every saved key is pinned**: `tests/test_attack_plan_save_keys.py` (plans) and `tests/test_attack_reason_save_keys.py` (accounts). A new
  field gets its key there in the same commit. The plan already keeps an empty campaign and commander: never repurpose them.
- **Nothing of a plan is shown yet.** The colony must learn a plan before any text names it (FA32, FA33). A gather seen is never a raid
  letter.
- **One aiming step** (FA119): two patches re-aim a raid's people today, ordered by patch priority (`JammerHunters.AfterRaid` first,
  `WatcherSightings` standing aside when it has claimed the raid). A third aim must not become a third patch: gather all three into one step
  with a stated order first, changing nothing in play, then add the plan's aim (FA18's "food where they know it is kept" waits here).
- **Settings**: everything below sits under **Enemies plan their raids** (`factionsPlanAttacks`), on. Tell the owner of any new one.
- **The day's pass** is `GameComponent_PhobosOperations.GameComponentTick`, once a day at `AttackPlans.PassOffset`. Keep new work on it, or
  on events; nothing new per tick.

## The steps left

| Step | Rows | What it builds | Leans on |
| --- | --- | --- | --- |
| 2 | FA32, FA33, FA26 | **The colony learns of a plan**: a stage seen by something the colony has (a recon picture of the sending town in Gather, the town's radio heard, a fix on their scout) notes a fact in the knowledge kit with the colony as knower (`Knower.Colony`) and the plan as subject. Only what that sensor could tell: sender and rough size from a gather; the target from a net overheard | The knowledge kit; `ReconPictures`, `TownRadios`, `RadioOverheardRaiders` in Signals and Society |
| 3 | FA35, FA84 | **Threats we know of**: one list of the plans the colony has learned of, with stage and how it learned; a plan it knew of that stood down is told once ("The column that gathered at Red Brook has dispersed") through the notice layer. Where the list lives is card `fa-threats-list` | Step 2 |
| 4 | FA119, FA18's aim | **One aiming step**, then the plan's aim: a prize aims at the stores they saw, hunger at food and fuel they know of | Step 1; the knowledge kit |
| 5 | FA29, FA36 | **Spoiling a plan**: means lost at the sending town (a raid on it, its vehicles destroyed, fuel bought up) shrink, slip or stand the plan down. Needs slice 4's motor pool for "means"; until then, a town attacked or razed by the colony stands its plans down (FA5 already does for razed) | Slice 4 |

**One more sensor, built on 23 Dec 2026 in Signals and Society 0.545.0, waited for step 2** (the owner's card `rc-listening-post`, 15 Dec 2026, "Wait for slice 3 of faction attacks"): a **listening post at a relay mast**
(RC11 of [rtg-carried.md](rtg-carried.md)), run by a radioisotope generator left there. Once a stage can be heard, a mast with a post and a working generator, within
reach of the sending town, hears its stages as `TownRadios` does, and notes the fact for the colony. Build it with step 2 or just after; it is a small reader of the stages,
not a warning system of its own.

## What done looks like

- Each step its own version, changelog entry (for players first, codes only in the opening paragraph), test rows claimed first, seen notes
  mapped in `config/test-evidence.json`, and the record's status line and as-built section updated.
- The gate passed before each commit; named paths only; pushed.
- Once step 3 is in, a `scripts/perf.py` recording on the owner's world with plans afoot, **asked for first**, with the slice 1 recording
  that still waits.
