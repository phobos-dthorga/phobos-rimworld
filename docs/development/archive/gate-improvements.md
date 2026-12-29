# Gate and CI improvements (13 Dec 2026)

**Status (13 Dec 2026):** the first batch is built: the satellite mail fault and its code guard (Framework 0.659.1, Radio Framework
0.450.1), the CI timing test made fair, a ruff step in the gate, and the kit's attribution fix (phobos-modkit 1.233.1, item 11).
Item 6 is built in a narrower form: the gate's "words" step (phobos-modkit 1.234.0). Item 3 is built: the commit guard checks
what is staged when a commit leaves files out (phobos-modkit 1.235.0). Item 4 is built, not yet run: the game runs' `colony` kind
(Framework 0.660.0). Item 5 is built in the owner's chosen form (phobos-modkit 1.236.0): a night run's finding holds commits to
the mod it names. Item 9 is built: `tests/test_def_checks.py`, with one question for the owner
(`buildings-that-cannot-turn`). Item 7 is built: `tests/test_saved_fields.py`, which found 12 fields a load lost, fixed in
Framework 0.661.1, Radio Framework 0.452.1 and Farming 0.16.1, and one question for the owner (`machine-graphs-after-load`). Item 10
is built: the gate's advisory "GitHub checks" step (phobos-modkit 1.238.0). Item 8 is built: the gate's "Def check" step
(phobos-modkit 1.239.0), which found nothing to fix today. **Every item is built.**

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
| 7 | Every field of something that saves is saved, or marked as not saved | About 4, more over time | here (`scripts/_csharp.py`) | **Built**: see As built |
| 8 | XML read against the classes it fills: each element a real field, each class, worker and defName found | About 5 | kit (it is any game's Defs) | **Built**: phobos-modkit 1.239.0, none found today; see As built |
| 9 | Small data checks: every tab of ours listed in a Def, a building with an interaction cell rotatable, no kit offered twice | About 5 | here | **Built**: see As built |
| 10 | Sessions told when Checks on `main` goes red (Companion's Home, or a step after each push) | Shortens every red spell; one lasted three commits | Companion or kit | **Built**: phobos-modkit 1.238.0 |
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
  (`src/PhobosFramework/Runs/RunColony.cs`; [game runs](../tools-and-code/game-runs.md#the-colony-run-gate-review-item-4-13-dec-2026)). The kit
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
- **Item 9.** `tests/test_def_checks.py` reads our Defs for 1.7 with our patches applied and inheritance resolved (the kit's
  RimWorld XML readers), in the Python tests (about 11 seconds). Three checks, each from a fault that reached the owner:
  - **Every inspect tab of ours is listed or added.** All 15 are today; 8 of them are added by code, which the check reads.
  - **A building that is not square, or has an interaction cell, can be turned.** 15 cannot: the owner's card
    `buildings-that-cannot-turn` asks what to do, and `config/def-checks.json` lists them until then.
  - **Nothing is offered both as a fitting and an upgrade.** No fitting's `replacesUpgradeNodes` is still offered. Two fittings
    share a name with an upgrade node, engine and crew fire suppression, and are right: `FireFighting.cs` gives our trucks the
    node's part and never the fitting's mount, so they never meet on one vehicle; their reason is in `config/def-checks.json`.
    A name is only a hint, so a new pair needs a written reason rather than failing outright on a real duplicate.
- **Item 7.** `tests/test_saved_fields.py` reads every class of ours that saves (it has ExposeData, PostExposeData or
  CompExposeData) with the kit's C# declaration scanner, in the Python tests (about 7 seconds). A field counts as saved when the save,
  or a method or property of the same type that it reaches, passes it by `ref` (every `Scribe_*.Look`) or calls its own save
  (`ExposeData`, `Expose`), or copies it into a local it saves. Static and const fields, `[Unsaved]` fields and fields whose comment
  says so ("not saved", "a cache", "worked out again") are left alone; a comment covers the fields straight under it.
  - **On its first run it found 361 fields**, judged one by one by reading each (three agents, then two). **12 were really lost
    at a load**, all small: a plant's care work in progress; message and letter cooldowns on vehicles and on building machines;
    a standby battery's three warnings and a crew water tank's; a bulk store's warning; a drill rig's work toward its next piped
    unit; the stretch an aircraft flew over enemy skies just before a save; a radio telescope stowed for wind; a seed drill short
    of seed, and the crop of its row. All are saved now (Framework 0.661.1, Radio Framework 0.452.1, Farming 0.16.1).
  - **One is the owner's call**: a building machine's graphs empty at each load, an agent's choice when the machine model was
    built, while vehicles and plants keep theirs. The card `machine-graphs-after-load` asked; **the owner answered "Save them" (14 Dec 2026), built in Framework 0.674.0**.
  - **The other 318 need no saving**, each with its reason in `config/saved-fields.json`: caches, sibling comps found again in
    PostSpawnSetup, drawing objects, throttles, and fields saved another way (a town's text line, a gazette's lines). Five are
    lost on purpose by earlier, written choices (a loaded aircraft's rotors start from rest; a game loaded mid-start finds its
    engines lit; a searchlight's aim is dropped; a delivery's end message falls back to the general line; stood-down repairs try
    again), and their reasons say so. **A new field that needs no saving says so in its comment or is marked `[Unsaved]`**, rather
    than joining the list.
  - **The check found a fault in the kit's scanner too**: a lambda passed to a call, inside an expression-bodied property, was cut
    short at its first `;`, so its locals were read as fields (fixed in phobos-modkit 1.238.0).
  - Not checked: a subclass that adds fields with no save of its own, and a field saved under another name by another type.
- **Item 10.** The gate's advisory "GitHub checks" step runs the kit's `repos red` (phobos-modkit 1.238.0): a note in every gate
  report, never a failed commit, when GitHub's checks failed for the last push to `main`, or a workflow's last finished run failed
  while the newest push's is still going. It asks GitHub as D'thorga Companion's gate lights do (keyless, one call at most, only
  when the push moved, a run was going or a day has passed), counts an unknown light as not red, and is skipped on CI. **Advisory,
  agent's choice**: a session cannot always put right what another session's push broke, and a failed step would hold its own
  unrelated commit.
- **Item 8, built (13 Dec 2026; the owner's "Build item 8 in the kit").** The gate's "Def check" step runs the kit's new
  `rimworld-def-check` over all our mods, in the build lane after the builds, so it reads the assemblies just built. With the game
  installed it reads the game's own assembly and Defs and the installed mods our files name (83 today), applies our 592 patch
  operations, follows inheritance through the game's parents, and checks each element of ours: a real field, a value the field can
  take, every class found (short names looked up in the game's namespaces as the game does), every Def a field names defined (the
  game's blueprints, frames and the like, made in code, included), and `costList`, `statBases` and skill items by their tags. What
  loads only with a mod that is not installed is not judged (five today). Without the game, as on CI, it checks our own classes
  only. **On its first run over our 2,819 Defs it found nothing**; a made-up mod with ten planted faults gave all ten, each at its
  line. Findings that are right anyway go in `config/def-check.json`'s `accept`, with why (none today). It runs in under 10 s once
  the assemblies are in the kit's cache (34 s at first: the kit's patcher now keeps its parent map and a defName index as it goes).
  The field checker the vehicle schema script carried moved into the kit (`def_fields.py`), so both read Def XML one way, held there
  by the code guard "def-field-checker".
- **Item 8, measured first (13 Dec 2026).** Every element of our 2,615 Defs of known types (1.7, patched, resolved) was read against the
  fields of the classes they fill, from our assemblies and, on the owner's PC, the game's own (`Assembly-CSharp.dll`, which the
  game's Waylith build keeps in its own folder): **none names a field that does not exist**, and no class or type named in a value
  is missing. The game logs both at start-up, which the start-up game run reads. Of 84 Def references (a defName in a field of a Def
  type) not found among our Defs and the game's, every one is another mod's Def named from a folder loaded only with that mod,
  or a blueprint the game makes in code. **So there is nothing to fix today**, and the check's worth is the next fault, before it is
  committed. Its plan: the kit's field checker (today run only on other authors' mods by `check-vehicle-schemas.py --mod`) run on
  our own Defs as a gate step, with the game's types where the game is installed (short type names resolved as the game does);
  unknown short `Class` names; and Def references checked against our Defs, the game's and those of the mods a load folder needs,
  with the game's made-in-code Defs (blueprints, frames) known: built so, above.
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
