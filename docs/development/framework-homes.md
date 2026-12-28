# A home for every piece of the Framework's code

**Status (28 Dec 2026):** the rule, the table of homes, the tool and the gate's check are in place, so nothing new can be put in
the core without two users. **Four moves are built**: `fh-s4`, protective-gear lines into D'thorga Medical (Framework 0.948.0,
Medical 0.57.0); `fh-s2.1`, bulk holds and pouring into the vehicle part (Framework 0.949.0, Farming 0.23.1); `fh-s3.1`, the
towns' initiative kit into Signals and Society (Framework 0.950.0, Signals and Society 0.574.0, Industry 0.11.1); and `fh-s5.1`,
73 rules only the vehicle part uses (Framework 0.951.0). **The core went from 1,110 files to 1,020**, about 7,000 lines fewer.
The other moves are the rest of `fh-s2`, `fh-s3` and `fh-s5`, and `fh-s6` to `fh-s8` in `config/designs/fh.json`; three have
the owner's go, and four wait for cards. **Six cards wait**; `fh-core-buildings` holds `Rooms`, `Insides`, `Bridges` and
`PowerLines`. The figures below are from before any move.

The owner, 28 Dec 2026: "The Framework mod has become the dumping ground for all new code in general and we need to change that.
We need to take advantage of the uniqueness of each individual mods' own traits and hone in on that when it comes to the code
especially, because tests have shown so far when end-users only use a small part of Framework, the entire library is loaded all
at once and the performance penalties with it."

## Read this first

- **The core is `src/PhobosFramework`: 1,110 files, 143,000 lines.** Every player of any mod of ours loads all of it. On 23 Nov
  2026 its `Rules/` held 90 files; it holds 409 now.
- **Most of it is not one mod's code put in the wrong place.** About 20,000 lines are (below). The largest share is code that
  **both** the vehicle part and Signals and Society use. Neither may reference the other, so everything they share has gone to
  the core. That is the real cause, and a plain move cannot fix it: it needs [parts](#the-three-homes).
- **A class may change assembly without breaking a save**, so long as its namespace and name stay. The game finds a saved class,
  and a class a Def names, by full name in every loaded assembly (`GenTypes.GetTypeInAnyAssembly`, read in the 1.7 decompile,
  `Verse.GenTypes.cs:272-402`). **Never rename a namespace to match a folder.**
- **What the time figures say, honestly.** The only measurements kept are those of
  [24 Dec 2026](framework-cost-when-unused.md): 3.7 s of a 176 s start, and at most 0.53 ms a tick in the owner's colony, which
  uses nearly everything. No start with the Framework and one small mod has been measured yet (`fwc-s4` is not built). So the
  gain in time is **not known**, and may be small. What is certain is what a small-mod player gets unasked: 34 game components,
  10 world components and 24 map components made for every game, 92 Harmony patches, about 80 settings, and changes to the
  world they never chose. Code that is not loaded cannot do any of that.

## What the code shows

From `python scripts/framework-homes.py list` and `rules` (28 Dec 2026, Framework 0.947.0). "Uses" is read from the source;
the tool's own text says how.

| What | Files | Lines | What it is |
| --- | ---: | ---: | --- |
| Folders one mod alone uses | 82 | 15,400 | Signals and Society's 8,600; the vehicle part's 6,000; Medical's 800 |
| Rules one mod alone uses | about 150 | 13,300 | The vehicle part's 7,300; Signals and Society's 5,500; Medical, Farming, Patches, Industry the rest |
| Shared by the vehicle part and Signals and Society, used by no small mod | about 170 | about 28,000 | Territory and the world map, world lines, launch, trade, dispatches, the sky, the sea, what each side knows, with their rules |
| Process plants | 30, with 21 rules | 10,000 | D'thorga Chemistry's Defs above all; four smaller users |
| Truly shared: plumbing, the machine model, the UI kit, upgrades, gases, health | the rest | about 75,000 | What several unrelated mods use |

- **A mod that needs another is not a second user.** D'thorga Industry needs Signals and Society, so what only those two use is
  Signals and Society's. Farming and Submarines need the vehicle part in the same way.
- **The core's folders also use each other**, which is what makes a move work: the core's `Plants` names two of `Computing`'s
  types, its `WorldMap` three of `Operations`'. Each such use is turned round first (the core declares an interface, the mod
  registers itself), as [the architecture page](architecture.md) already asks of tie-ins.

## The three homes

| Home | What goes there | How it loads |
| --- | --- | --- |
| **The mod it is for** | Code one mod alone uses | With that mod, and never without it |
| **A part of the Framework** (proposed, card `fh-parts`) | Code two or more of our mods share and small mods never use | An assembly in a folder of the Framework that `LoadFolders.xml` loads only while one of the mods that use it is active, as the vehicle part loads only with Vehicle Framework. `IfModActive` takes a list and loads for any of them (read in the decompile) |
| **The core** | Plumbing, and what unrelated mods share | Always |

A part is not another mod: nothing new to download or to order in a mod list. It may use the core, and the mods that load it may
use it; the core never names it.

## The rule, and what holds it

The rule is in [`src/AGENTS.md`](../../src/AGENTS.md), "A mod's own code lives in that mod". It **replaces the owner's rule of
8 Nov 2026** ("Generic functions go to the Framework core ... When in doubt, put it in the core"), on the owner's words above.

- `config/framework-homes.json` gives each of the core's folders (65 on 28 Dec 2026) a home and a reason, and lists every file the core held on
  28 Dec 2026 (the baseline, which only shrinks). **Every home is an agent default [A]**, for the owner to revise.
- The gate's "framework homes" step refuses a file new to the core that one mod alone uses, one in a folder bound for another
  mod, and a new component, start-up class or Harmony patch with no reason given. It names the mod the file belongs in.
- `python scripts/framework-homes.py list`, `folder NAME` and `rules` answer who uses what, before and after each move.

## The slices

| Slice | What | Waits for |
| --- | --- | --- |
| `fh-s2` | The vehicle part's own folders move into it. **`fh-s2.1`, `Bulk`, is built** (Framework 0.949.0, Farming 0.23.1); `fh-s2.2` is `Rooms`, `Insides` and `Bridges`; `fh-s2.3` is `Stores`, once the screen preview can run the vehicle part | `fh-s2.2`: card `fh-core-buildings` |
| `fh-s3` | Signals and Society's own folders move into it. **`fh-s3.1`, `Initiatives`, is built** (Framework 0.950.0, Signals and Society 0.574.0, Industry 0.11.1); `fh-s3.2` is `Tapes`, `Operations` and `Computing`, each use inside the core turned round first; `fh-s3.3` is `PowerLines` | The owner's go (given); `fh-s3.3`: card `fh-core-buildings` |
| `fh-s4` | Medical's `Protection` moves into D'thorga Medical | **Built** (Framework 0.948.0, Medical 0.57.0) |
| `fh-s5` | Each rule one mod alone uses moves to that mod's own `Rules/`, its tests with it. **`fh-s5.1` is built**: 73 of the vehicle part's, with 69 test files (Framework 0.951.0). `fh-s5.2` is the 14 vehicle rules a core file that stays still uses; `fh-s5.3` Signals and Society's 50; `fh-s5.4` the small mods' eight | The owner's go (given) |
| `fh-s6` | The world part: territory, launch, trade, dispatches, the sky, the sea and what each side knows, loaded only with a mod that uses them | Card `fh-parts` |
| `fh-s7` | Process plants as a part, loaded with D'thorga Chemistry and the others that use them | Card `fh-plants` |
| `fh-s8` | The vehicle part sorted the same way: 136,000 lines, some of them our own vehicles' and not every vehicle's | Card `fh-vehicle-part`; its own round |
| `fh-s9` | Measured: the three starts of `fwc-s4` before the moves, and again after | The night queue |

- **Each move is one commit**: the files, the uses turned round, the Defs that go with them, both mods' versions and changelogs
  (a "For modders" line: the class now ships in another assembly), the table's baseline, and the `touches` of every waiting
  slice that names a moved folder.
- **Order within a slice is cleanest first** [A]: `Protection` and `Bulk` have no user inside the core, so they prove the
  way before `Rooms` or `Computing`.
- **A move changes nothing a player sees, so it adds no test row.** The rows that already cover the moved feature keep
  watching it, since the moved code writes their notes (rows 32, 96 and 606 for protective-gear lines). What a move could break
  is a save's loading: `python scripts/query-save.py components` before and after, and the log's first load, show it.
- **Two users the tool does not see, found on 28 Dec 2026 while preparing `fh-s2`.** The screen preview (`tools/Previews/`)
  runs the core's code file and Signals and Society's, never the vehicle part's, which needs Vehicle Framework's own files. So
  `Stores`, the aircraft load screen, **stays in the core until the preview can run the vehicle part**; its home in the table
  says so. And the replay tools (`tools/*/*.csproj`) compile rules by their path: a rule that moves takes its line there with it.
  **Look for both before any move.**
- **The core's own Defs are a user too, and the tool now shows them** (found 28 Dec 2026, preparing `fh-s2.2`). `Rooms`,
  `Insides` and `Bridges` looked like the vehicle part's alone, and are not: the core's own Defs build **two generator halls, a
  stores trunk and a fuel feeder** on them, on every player's build menu, and `PowerLines` has a line transformer there. Moving
  that code takes those buildings with it, which is the owner's choice (card `fh-core-buildings`), never a plain move. The
  tool's lists carry a "Core's own Defs" column, and its check refuses a folder bound for a mod whose row does not say what
  becomes of them (`coreDefs`). The same reading corrected one home: `Runs` is the run harness the tools start the game
  through, so it stays in the core.
- **What `fh-s4` taught**: the core's own `Seen` is not open to other mods, so moved code notes through its new mod's `Seen`
  with the same keys; text keys move to the new mod's own Keyed file; a rule's test moves to the new mod's rule tests.
- **What `fh-s2.1` taught**: a picture moves with its code, and its record under `assets/records/` moves to the same place as
  under `mods/`, with the `target` in its `.export.json` changed; the path the code asks the game for stays the same. A mod
  whose code names a moved class is built again and takes a fix number (D'thorga Farming 0.23.1), since its old code file would
  look for the class in the core. **A building-only bulk store of another modder's now needs Vehicle Framework** [A]: nobody
  but D'thorga Farming builds one, and nothing is published yet.
- **What `fh-s3.1` taught**: a folder's game-free rules need not move with it. `InitiativeRule` and `PurseRule` stay in the
  core for `fh-s5`, since a core rule (`HallRule`) uses one of them; the moved code reads them as any mod reads a core rule.
  Moved code logs through its new mod's log, and a Python test or a code guard that names the folder's path moves its path in
  the same commit (`tests/test_initiative_save_keys.py`, `config/code-guards.json`).
- **What `fh-s5.1` taught**: the tool's `rules` report counts a rule as one mod's when no other *folder* of the core uses it,
  but another rule beside it may. So a move is planned file by file: a rule moves only when no core file that stays names its
  types, which held 14 of 87 back. The rule tests split cleanly (6,031 tests before and after, none lost): each test file that
  names a moved rule moves too, and the vehicle rule tests' project lists by path the core rules those lean on. Records that
  name a moved rule by its full path were changed; a table that names it only as `Rules/Name.cs` under a "all in
  `src/PhobosFramework/`" heading was not, and reads as of its day.

## The owner's choices to make

In `config/decisions.json`, each with the agent's lean:

| Card | The question |
| --- | --- |
| `fh-parts` | Where the code the vehicle part and Signals and Society share should live: a part of the Framework (lean), the core as now with the wizard's questions, or Signals and Society with the vehicle side reaching it through the tie-in |
| `fh-kits` | Kits only Signals and Society uses but other authors are promised (the satellite kit, people who write to each other): stay in the core (lean), or go to Signals and Society |
| `fh-plants` | Process plants: a part loaded with its users (lean), the core as now, or a first assembly for D'thorga Chemistry |
| `fh-vehicle-part` | The vehicle part: stays in the Framework's download and is sorted in its own round (lean), or moves into D'thorga Vehicles |
| `fh-shared-rule` | Whether "a library takes only what two mods use" becomes a shared rule for every game |
| `fh-core-buildings` | The buildings the core itself puts on every player's build menu (two generator halls, a stores trunk, a fuel feeder, a line transformer): each follows its code into the vehicle part or Signals and Society (lean), they stay for every player, or they become a part loaded with the bigger mods |

## What changes in other designs

- **[What the Framework costs when unused](framework-cost-when-unused.md)** weighed "splitting the Framework" and did not
  propose it, on two grounds. One was wrong: it said a save names a class by where it lives, and a save names its namespace,
  never its assembly. The other was another download for players, which a part is not. Its `fwc-s2` (the wizard asks once about
  the D'thorga world) **waits for card `fh-parts`**: with a world part, a small-mod player never has the world to be asked
  about, and the question is left for a player with Vehicle Framework and no Signals and Society. `fwc-s3` is unchanged.
  `fwc-s4`'s three starts become the "before" of `fh-s9`.
- **Slices waiting to be built that name a folder bound to move**: `f35-s3` (`Stores`), `sv-s7` (`Computing`), `fwc-s2`
  (`Operations`). Their `touches` change in the commit that moves the folder. Twenty-six more name folders that stay.
- **[Fewer, broader mods](archive/mod-consolidation.md)** (owner, 7 Nov 2026) is kept: no new mod is made. Its line that the
  Framework "must stay free of content" is what this work returns to.
- **[The architecture page](architecture.md)** and the generated tables in [building.md](building.md) change with the first
  move, and with the first part.
- **The modders' reference and the example mods**: a moved class keeps its name, but an author's C# that references
  `PhobosFramework.dll` for it must reference the other assembly. Nothing of ours is public yet (every Workshop upload so far
  is private), so this costs nobody today; each move's changelog says it under "For modders".

## Thought through ahead

- **A save.** The owner runs every mod of ours, so every class is still found. A player who has the Framework and not the mod a
  class moved to would see one error at the next load and lose what that class kept: the same as removing a mod. There is no
  such player yet.
- **A part that stops loading** because its last user was removed costs the same single error. The architecture page's rule
  holds: what must outlive that goes in the core's part store.
- **Other sessions.** The check reads what is staged, so one session's unfinished files never fail another's commit. A session
  mid-work on a new core file meets the refusal at its next commit, with the mod named and the way out.
- **Other games.** The rule and the table are game-free; the reading is of C# and RimWorld's XML. Project Zomboid's PhobosLib
  has the same risk and would need its own reader of who uses a file (card `fh-shared-rule`).
- **The game changing.** The lookup by full name is the game's own and has been since before 1.6; `scripts/check-targets.py`
  does not watch it, and the test row above would show its loss at once.
- **Slipping back.** The gate's step is what holds it. `list` ends with each home's totals: the core's line count should only
  fall, and a session that sees it rise says so.

## How to repeat this

1. `python scripts/framework-homes.py list` for the folders, `rules` for the rules, `folder NAME` for one folder's files.
2. `python scripts/startup-impact.py` and `python scripts/perf.py trend` for time; ask before a new recording.
3. `python scripts/query-save.py components` on a save, before and after a move.
