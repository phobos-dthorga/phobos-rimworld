# Gate and CI improvements (13 Dec 2026)

**Status (13 Dec 2026):** the first batch is built: the satellite mail fault and its code guard (Framework 0.659.1, Radio Framework
0.450.1), the CI timing test made fair, a ruff step in the gate, and the kit's attribution fix (phobos-modkit 1.233.1, item 11).
Item 6 is built in a narrower form: the gate's "words" step (phobos-modkit 1.234.0). Item 3 is built: the commit guard checks
what is staged when a commit leaves files out (phobos-modkit 1.235.0). Item 4 is built, not yet run: the game runs' `colony` kind
(Framework 0.660.0). Item 5 is built in the owner's chosen form (phobos-modkit 1.236.0): a night run's finding holds commits to
the mod it names. Items 7 to 10 are not built yet.

The owner, 13 Dec 2026: **"Is there anything more we can do to improve our gate process, our CI/CD, etc.? I wish to potentially catch
more bugs"**, then **"Wouldn't it be prudent to do all of these changes, eventually?"** and **"Yes, write the record and start the Now
batch"** [O]. While this was being looked at, the owner reported that PhobosVehicles had been refused on the Publish page "for some
time" (screen note 20261213-113017); item 11 is why.

## Read this first

- **What blocks PhobosVehicles' upload** is the satellite mail fault below, not Vehicles. The night's screens run of 12 Dec found it, and
  a second line of the same error, written by D'thorga Framework's error notes, carried no mod; a finding with no mod refuses every mod
  the run loaded (the owner's choice of 6 Dec 2026), and Vehicles 0.156.1 was the one still installed at that run's version. **It clears
  once Radio Framework 0.450.1 is installed in Companion and a screens run comes back clean** (the night queue takes it, or the
  owner's word). Item 11 (kit 1.233.1) stops the next one landing on the wrong mod; a result already written keeps its old reading
  until that next run.
- **About 60% of the faults fixed since 22 Nov need play** to be seen (jobs, AI, vehicles, caravans). No check would catch them, and none
  is proposed for them.
- **Each check we added stopped its class of fault** once it existed (the ticking-comps test, the upgrade-tree icon check, the picture
  edges, the bindings report). The cheapest wins left are checks we already have but run as advice only.

## What was looked at

| Evidence | What it showed |
| --- | --- |
| The 15 failed Checks runs on GitHub, 7 to 12 Dec 2026 | Every one had passed the gate on the owner's PC first (the commit guard). Two causes, below. |
| The 441 Fixed entries in the mods' changelogs, 22 Nov to 13 Dec 2026 | Sorted into 14 classes by what could have caught each (an agent read, counts approximate). |
| The night game runs (`python scripts/game-runs.py list`) | A live fault in the Radio Framework, found on 12 Dec and not yet fixed. |
| `ruff check` with its bug-finding rules over `scripts/` and `tests/` | One warning, in `scripts/radio/hf_tables.py`. Our Python is clean. |

### Why CI failed after the PC's gate had passed

| Cause | Failures | What happens |
| --- | --- | --- |
| The gate checks the working tree, the commit is less | 9 | Several sessions share one tree. A file only on disk (another session's new doc, a `Seen.Note` key in its unsaved C#) makes the PC's run pass, and the commit alone fails on CI: doc links, and `test_every_mapped_key_is_noted_somewhere`. |
| One timing test | 6 | `DrivetrainTests.FiveHundredSamplesStayCheap` allowed 50 ms and took 51 to 63 ms on GitHub's machine, its first calls included. |

### The fault the gate could not see

`DataChannels.Begin` (Radio Framework, from 0.398.0) read `Find.TickManager?.TicksGame`. RimWorld's `Find.TickManager` is
`Current.Game.tickManager` with no null check, so it throws before the `?.` is reached when there is no game. That is the case while
`Page_SelectScenario.BeginScenarioConfiguration` makes a new colony's `Game`, whose constructor builds every game component: the satellite
mail component failed, and nothing builds it again for a new game (`Game.InitNewGame` does not refill components; only loading a save
does). So a new colony went its first session without it, and saved none of its state; a loaded save only logged the error. Code read
from RimWorld 1.7's decompile with `query-code.py`; the failure itself is in the screens run's log.

Eleven more places in the Framework used the same `?.` after an unguarded `Find` getter; none was known to fail, as each runs with a game.
23 of `Find`'s getters have no null check of their own (read from `Verse.Find`): the code guard lists them all.

## The improvements

Ordered by value for the effort; **agent proposals**, accepted in full by the owner on 13 Dec 2026 ("Wouldn't it be prudent to do all
of these changes, eventually?"). The "would have caught" column is the agent's estimate from the changelog read.

| # | Change | Would have caught | Where | Status |
| --- | --- | --- | --- | --- |
| 1 | The satellite mail fix, a shared safe clock (`GameNow`) and the code guard "game-clock-while-no-game" | This fault and every copy of it | here | **Built**: Framework 0.659.1, Radio Framework 0.450.1 |
| 2 | The timing test warmed up and timed at its best of several rounds | 6 of the 15 CI failures | here | **Built** |
| 3 | Checks that ask whether a file exists read what git will commit, or the commit guard runs the quick Python steps on a copy of what is staged | 9 of the 15 CI failures | kit first | Built (1.235.0): see As built |
| 4 | The start-up run for our mods alone also starts a game (a new colony, or the standard save), not only the main menu ([smoke run design](smoke-run-design.md)) | This fault; faults on load, about 15 | kit first | Built (Framework 0.660.0): see As built |
| 5 | A night run's finding in a mod of ours refuses commits that touch that mod, until it is fixed or accepted with a reason (agent's narrow form: never every commit) | This fault; Defs dropped at load, about 12 | kit first | **Built** (1.236.0), the owner's choice "Block commits to that mod only": see As built |
| 6 | The words check fails the gate for its sure patterns ("(authored)", version numbers), and each English Keyed text is rendered with sample values to catch doubled words, empty brackets and keys nothing uses | About 10 | kit first | Built, narrower (1.234.0): see As built |
| 7 | Every field of something that saves is saved, or marked as not saved | About 4, more over time | here (`scripts/_csharp.py`) | Not built; noisy at first, an allow-list settles it |
| 8 | XML read against the classes it fills: each element a real field, each class, worker and defName found | About 5 | kit (it is any game's Defs) | Not built |
| 9 | Small data checks: every tab of ours listed in a Def, a building with an interaction cell rotatable, no kit offered twice | About 5 | here | Not built |
| 10 | Sessions told when Checks on `main` goes red (Companion's Home, or a step after each push) | Shortens every red spell; one lasted three commits | Companion or kit | Not built |
| 11 | A game-run finding pinned on the mod it names: the Framework's "passed through D'thorga code: Method (Mod name)" line gets that mod, not none | The PhobosVehicles hold | kit (`game_runs.py`) | **Built**: phobos-modkit 1.233.1 |
| 12 | ruff's bug-finding rules as a gate step, on the PC and on CI | Future slips in our Python; none today | here | **Built** |

Left out on purpose (agent's choice, for the owner to revise): building every mod on GitHub's machine. It would need other authors'
assemblies there, which `THIRD_PARTY_NOTICES.md` rules out, and the PC's gate builds them all anyway.

## As built

- **Item 1.** `GameNow.Ticks`, `GameNow.TicksAbs` and `GameNow.Letters` in `src/PhobosFramework/GameNow.cs`; the thirteen reads moved to
  them; the guard in `config/code-guards.json` refuses `Find.<getter>?` and `Find.<getter> ??` for all 23 getters.
- **Item 2.** `DrivetrainTests.FiveHundredSamplesStayCheap` runs one round to warm up, then keeps the best of five; the limit stays
  50 ms, so a real slowdown still fails.
- **Item 11.** `game_runs.findings` reads every name a product has had (`config/products.json`) as a whole phrase in the message,
  longest first, so "D'thorga Framework" never claims "D'thorga Radio Framework"; the kit's `docs/game-runs.md` says so.
- **Item 12.** The "python lint" step in `config/gate.json` runs `ruff check scripts tests assets --no-cache` with the rules in
  `ruff.toml`: a file that does not parse, an undefined name, a name defined twice, a repeated dictionary key, a comparison that is
  always the same, and pylint's errors. All 290 files passed on the first run, in a tenth of a second. CI installs ruff 0.16.0.

- **Item 3.** The second of the two ways: the commit guard runs a few marked steps again on what is staged, and only when the
  commit is not the tree the passing run saw (it leaves out a file the run saw, or HEAD moved since). The steps marked `atCommit`
  in `config/gate.json` are the doc links (`scripts/check-doc-links.py`, the whole check, about a second) and the test-evidence keys
  (`tests/test_test_evidence.py`, about four seconds, run on its own in place of the whole Python suite). Both read through the kit's
  new `phobos_modkit.gate.tree`, which gives either the working tree or git's index. A planted doc linking to a picture nobody staged
  passed on the working tree and was refused on what was staged. **Not covered yet:** the evidence test's two checks that go through
  other kit readers (products, repeated rows) still read the working tree, and every other step reads the working tree as before; a
  check that fails on CI for the same reason gets `atCommit` and the tree when it is next met.
- **Item 4.** A kind of its own, `colony`, rather than a longer start-up run (agent's choice: the start-up check stays quick, and
  each says what it found). With our mods alone it starts a new colony as the game's dev quick test does, which builds the game
  while no game exists, the very case satellite mail failed in; runs it half a day; saves, loads and runs an hour more
  (`src/PhobosFramework/Runs/RunColony.cs`; [game runs](game-runs.md#the-colony-run-gate-review-item-4-13-dec-2026)). The kit
  needed no change: a kind is a row of `config/game-runs.json`, and an error our code logs is a finding. **Its first run waits for
  the owner to install Framework 0.660.0 and a night plan to name it** (the night step is in the game-runs record), or the
  owner's word. Loading the standard save is the screens run's already, with the whole list.
- **Item 5.** The owner chose "Block commits to that mod only" (13 Dec 2026, on the Decisions page). The commit guard refuses a
  commit that changes a mod's files (its folder, and the source projects now listed as its `paths` in `config/products.json`) while
  the last run that loaded the version its changelog still names found a problem naming it. **The way through is the fix itself**:
  the commit that raises the mod's version goes in, and the upload still waits for a clean run of the new version (agent's design:
  the fixing commit cannot wait for a run that has not happened). A finding that names no mod holds no commit, as the decision card
  said. A finding that is right anyway goes in `config/game-runs.json`'s `accepted`, with its id, the mod and why, and then holds
  neither commits nor uploads. Today nothing is held: the satellite mail finding was on Radio 0.427.0, and Radio is 0.450.1.
- **Item 6.** The gate's "words" step runs `words check` (phobos-modkit 1.234.0). It fails on three findings that are wrong whatever a
  text means: words `config/words.json` says to avoid (its patterns hold "(authored)", version numbers and modder words), a text nothing
  asks for, and the new `repeated`, a word twice in a row in the same case, never across a placeholder. A text that is right anyway is
  accepted in `config/words.json`'s `accept`, with why; an accept that excuses nothing is named. On its first run over 17,726 texts it
  failed on one: "goes in in better condition" in the bay trips setting, reworded in Framework 0.659.2. **Narrower than planned,
  agent's choice:** rendering each text with sample values was tried on the doubled words and dropped. Matching a text's opening against
  another text's words gave 293 false alarms, and the real case ("Year of the Year of", made by the code joining two texts that are
  right alone) needs the code that joins them, not the texts. Empty brackets (`bracket-hole`, 118 today) stay a report in `words list`,
  too many to fail on until they are worked through.

## What a next game would need

Items 3, 5, 6, 10 and 11 are kit work and game-free. Item 4 needs each game's adapter to say how to start a game, and item 8 each
game's Def reader; the guard of item 1 is RimWorld's alone (`Find` is its).
