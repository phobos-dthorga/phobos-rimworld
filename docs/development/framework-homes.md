# A home for every piece of the Framework's code

**Status (28 Dec 2026):** the rule, the table of homes, the tool and the gate's check are in place, so nothing new can be put in
the core without two users. **Nine moves are built**: `fh-s4`, protective-gear lines into D'thorga Medical (Framework 0.948.0,
Medical 0.57.0); `fh-s2.1`, bulk holds and pouring into the vehicle part (Framework 0.949.0, Farming 0.23.1); `fh-s3.1`, the
towns' initiative kit into Signals and Society (Framework 0.950.0, Signals and Society 0.574.0, Industry 0.11.1); `fh-s5.1`,
73 rules only the vehicle part uses (Framework 0.951.0); `fh-s5.3`, 33 rules only Signals and Society uses (Framework
0.952.0, Signals and Society 0.575.0, Industry 0.11.2); `fh-s3.2`, the tapes kit into Signals and Society (Framework
0.953.0, Signals and Society 0.576.0); `fh-s2.2`, rooms that close, walk-in insides and bridges into the vehicle part, with
the generator halls, the stores trunk and the fuel feeder (Framework 0.954.0, Submarines 0.35.1;
[as built](#rooms-insides-and-bridges-as-built-fh-s22)); `fh-s2.3`, the aircraft load screen into the vehicle part (Framework
0.955.0; [as built](#the-load-screen-as-built-fh-s23)), which ends `fh-s2`; and `fh-s3.3`, power lines into Signals and Society
(Framework 0.956.0, Signals and Society 0.577.0; [as built](#power-lines-as-built-fh-s33)). **The core went from 1,110 files to
937**, about 20,300 lines fewer. **`fh-s3.4` and `fh-s3.5` are not built, and each waits for a card**: read before moving, neither
`Operations` nor `Computing` turned out to be Signals and Society's alone ([what the read found](#operations-and-computing-read-before-moving)).
**Three cards wait**: `fh-operations-home`, `fh-computers-kit`, and `fh-line-settings` (where the power lines' four settings
live). The owner answered `fh-rooms-without-vf` the same day (whoever is held in a closed room is lost with the vehicles when
Vehicle Framework itself is removed).
The other moves are the rest of `fh-s2`, `fh-s3` and `fh-s5`, and `fh-s6` to `fh-s8` in `config/designs/fh.json`. **The owner
answered all six cards on 28 Dec 2026** ("The owner's choices", below): the buildings the core carries follow their code, the
shared world code and process plants each become a part of the Framework, the kits promised to other authors stay, and the
vehicle part is sorted in its own round, and **the rule is now a shared rule for every game** (card `fh-shared-rule`;
phobos-modkit 1.350.0, `external/phobos-modkit/rules/libraries.md`). The figures below are from before any move.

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

The rule is the shared one, `external/phobos-modkit/rules/libraries.md` (moved there on 28 Dec 2026, phobos-modkit 1.350.0, on the
owner's card `fh-shared-rule`); what is RimWorld's own is in [`src/AGENTS.md`](../../src/AGENTS.md), "A mod's own code lives in
that mod". It **replaces the owner's rule of 8 Nov 2026** ("Generic functions go to the Framework core ... When in doubt, put it
in the core"), on the owner's words above.

- `config/framework-homes.json` gives each of the core's folders (65 on 28 Dec 2026) a home and a reason, and lists every file the core held on
  28 Dec 2026 (the baseline, which only shrinks). **Every home is an agent default [A]**, for the owner to revise.
- The gate's "framework homes" step refuses a file new to the core that one mod alone uses, one in a folder bound for another
  mod, and a new component, start-up class or Harmony patch with no reason given. It names the mod the file belongs in.
- `python scripts/framework-homes.py list`, `folder NAME` and `rules` answer who uses what, before and after each move.

## The slices

| Slice | What | Waits for |
| --- | --- | --- |
| `fh-s2` | The vehicle part's own folders move into it. **`fh-s2.1`, `Bulk`, is built** (Framework 0.949.0, Farming 0.23.1); **`fh-s2.2`, `Rooms`, `Insides` and `Bridges`, is built** (Framework 0.954.0, Submarines 0.35.1; [as built](#rooms-insides-and-bridges-as-built-fh-s22)); **`fh-s2.3`, `Stores`, is built** (Framework 0.955.0; [as built](#the-load-screen-as-built-fh-s23)) | **Built**, all three pieces |
| `fh-s3` | Signals and Society's own folders move into it. **`fh-s3.1`, `Initiatives`, is built** (Framework 0.950.0, Signals and Society 0.574.0, Industry 0.11.1); **`fh-s3.2`, `Tapes`, is built** (Framework 0.953.0, Signals and Society 0.576.0; as built, below); **`fh-s3.3`, `PowerLines`, is built** (Framework 0.956.0, Signals and Society 0.577.0; [as built](#power-lines-as-built-fh-s33)); `fh-s3.4` `Operations` and `fh-s3.5` `Computing` each wait for a card ([what the read found](#operations-and-computing-read-before-moving)) | Cards `fh-operations-home` and `fh-computers-kit` |
| `fh-s4` | Medical's `Protection` moves into D'thorga Medical | **Built** (Framework 0.948.0, Medical 0.57.0) |
| `fh-s5` | Each rule one mod alone uses moves to that mod's own `Rules/`, its tests with it. **`fh-s5.1` is built**: 73 of the vehicle part's, with 69 test files (Framework 0.951.0). **`fh-s5.3` is built**: 33 of Signals and Society's, with 32 test files (Framework 0.952.0, Signals and Society 0.575.0, Industry 0.11.2). `fh-s5.2` is the 14 vehicle rules a core file that stays still uses; `fh-s5.5` the 11 of Signals and Society's still held back the same way (three by `Operations`; `PowerLineRule` and `PowerStationRule` went with `fh-s3.3`; originally five by `Operations` and `PowerLines`, which wait for `fh-s3.3` and `fh-s3.4`; eight by `HallRule` and other core rules; the four tape rules went with `fh-s3.2`); `fh-s5.4` the small mods' eight | The owner's go (given) |
| `fh-s6` | The world part: territory, launch, trade, dispatches, the sky, the sea and what each side knows, loaded only with a mod that uses them | Nothing (the owner: a part of the Framework); to be planned file by file first |
| `fh-s7` | Process plants as a part, loaded with D'thorga Chemistry and the others that use them | Nothing (the owner: a part of the Framework) |
| `fh-s8` | The vehicle part sorted the same way: 136,000 lines, some of them our own vehicles' and not every vehicle's | The core's moves first (the owner: stay, and sort in its own round) |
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
  runs the code files `config/screen-previews.json` lists: the core's and Signals and Society's then, and the vehicle part's too
  since `fh-s2.3`. A screen it draws moves only to a code file on that list. And the replay tools (`tools/*/*.csproj`) compile rules by their path: a rule that moves takes its line there with it.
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
- **What `fh-s5.3` taught**: three more users the plan must look for. **A doc comment's `<see cref>`**: the core named four moved
  rules that way, and a name it can no longer see fails the build, so each became plain words. **A Python test that builds a
  path from parts** (`ROOT / 'src' / 'PhobosFramework' / 'Rules' / ...`) is missed by a search for the full path. **The replay and
  report tools' project files** (`tools/EconomyReplay`, `GoodsReport`, `NoiseReport`, `WarReplay`) compile rules by path and moved
  theirs. The moved tests sit in `tests/PhobosRadio.Physics.Tests/Rules/` and keep the namespace `Phobos.Framework.Rules.Tests`:
  under `Phobos.Radio.Physics` a rule's name would find a physics type of the same name first (`TrackRule` is both). That project
  now takes the core's rules by glob, as the core's own rule tests do, in place of a line a rule. **A code guard that keeps a kind
  of code in one folder holds for moved code too**: `satellite-layer` refused `OrbitFilterRule` in `Rules/`, so it went to
  `src/PhobosRadio/Space/Rules/`; run the code guards straight after a move, before building.

## The tapes kit, sized (`fh-s3.2`)

**Built on 28 Dec 2026** (Framework 0.953.0, Signals and Society 0.576.0). The table is the sizing read before any of it moved;
the owner's go is "Go ahead with the tapes kit next but as a new session". [C] where it names a file, the agent's plan otherwise.
What was built differs from the plan in five places, each the agent's choice for the owner to revise:

- **The use was turned round by an interface the core keeps**, `IPhobosBookKeeper` in `Phobos.Framework.Items` (whether it takes
  one more, and "somebody brought this book"). The shelf fills it; `JobDriver_PhobosFileBook` asks it and names no tape class. The
  job's Def name and its driver stay, so a job saved half done loads as before.
- **The job and the work giver stayed in the core**, in a new `BookHolders.xml`: the core's own `BookHolderDefOf` and classes name
  them. Only the two items and the screens list moved, to Signals and Society's `Defs/Radio/TapeKit.xml`.
- **The two screens went to `src/PhobosRadio/UI/`**, where Signals and Society's code guards for screens cover them.
- **The pictures kept their folder names** under the new mod (`Textures/Phobos/Framework/Tapes/`), so no Def's texture path changed.
- **The tape-reading patch's Harmony ID changed** to `PhobosDthorga.RadioFramework.Tapes`: it was built from the core's package ID.
  Nothing saved holds it.

The four rules' tests were already in `tests/PhobosRadio.Physics.Tests/Rules/` (`fh-s5.3` took them), and no code guard, screen
preview scene or trade row named a moved path. **What `fh-s3.2` taught**: a Def that the core's own `[DefOf]` or classes name
stays with that code, even when the file it stands in is bound for another mod, so split the file; and look for an ID or a name
built from the core's package ID in moved code. **A later candidate**: by the tool's count the core's `Items/BookHolders.cs`,
`BookWords.cs` and `StudyAtWork.cs` are used by Signals and Society alone.

| What | Where it is | Note |
| --- | --- | --- |
| The kit: 7 files, about 1,080 lines | `src/PhobosFramework/Tapes/` | `PhobosTapes` and `TapeWear` run for every player today |
| Its two screens | `src/PhobosFramework/UI/ITab_PhobosTapeShelf.cs`, `Window_PhobosTapes.cs` | They move with it; `PhobosTapes.cs` opens the window |
| Four tape rules held back by `fh-s5.3` | `KinTapeRule`, `ScreenRule`, `TapeShelfRule`, `TapeWearRule` in `src/PhobosFramework/Rules/` | Their only users are the kit; `TapeRouteRule` is in Signals and Society already. Their tests move to `tests/PhobosRadio.Physics.Tests/Rules/` |
| **The one use to turn round** | `src/PhobosFramework/Items/BookHolders.cs`, `JobDriver_PhobosFileBook` | It names `Tapes.Building_PhobosTapeShelf` and `TapeArchive.PutIn`. The book holders stay in the core, so the job asks through an interface the core keeps and the shelf fills, or the shelf's branch becomes a job of the kit's own. The job's Def name stays |
| The core's own Defs | `mods/PhobosFramework/Common/Defs/Phobos/Framework/Tapes.xml` | Two items, a job, a work giver and the screens list; nothing on the build menu. They move to Signals and Society, Def names unchanged |
| Text | `mods/PhobosFramework/Common/Languages/English/Keyed/PhobosTapes.xml` | Moves; the keys stay as they are |
| Pictures | `mods/PhobosFramework/Common/Textures/Phobos/Framework/Tapes/` and the nine records under `assets/records/PhobosFramework/.../Framework/Tapes/` | Move together, texture paths in the Defs changed to match, or kept by keeping the folder names under the new mod |
| Tests and lists that name the paths | `tests/test_tapes.py`, `config/trade-stock.json`, `config/code-guards.json`, the screen preview's scenes | Look in each before moving; the preview runs the core's and Signals and Society's code, so a scene of the tapes window still draws |

Before it: `python scripts/framework-homes.py folder Tapes`, and the lessons under "The slices" above. After it: the homes table loses the `Tapes` row,
`framework-homes.py check --write`, and D'thorga Industry is built again only if it names a moved class.

## Rooms, Insides and Bridges, as built (`fh-s2.2`)

**Built on 28 Dec 2026** (Framework 0.954.0, Submarines 0.35.1), on the owner's go "Go ahead with fh-s2.2 as a new session" and
their card `fh-core-buildings`. **18 files, about 3,900 lines, left the core**: `Rooms` (10), `Insides` (4), `Bridges` (3) and
`Runs/RunTrips.cs`, into `src/PhobosFramework.Vehicles/` under the same folder names, every namespace and class name kept. With
them went five Def files (`Bridges.xml`, `GeneratorHall.xml`, `Hulls.xml`, `Insides.xml`, `WalkIns.xml`), twelve pictures with
their records, and their texts, all to `mods/PhobosFramework/Mods/VehicleFramework/Common/`; no Def name or picture path changed.

**What a game without Vehicle Framework no longer has**: the two generator halls, their two research projects and three spare
parts, the stores trunk and the fuel feeder; the rooms' record in every save (`GameComponent_PhobosRooms`), the walk-in sweep
(`WorldComponent_PhobosWalkInSweep`) and three Harmony patches.

**Seven uses inside the core were turned round** [A], each by something the core keeps in a file it already had (a new core
file used by one mod is refused by the gate), which the vehicle part fills or tells at start-up:

| The core's code | What it named | What it asks now |
| --- | --- | --- |
| Gases (`MapComponent_PhobosSealedHazards`, `MapComponent_PhobosRoomGases`) | `HullMaps.Sealed` | `Gases.SealedRooms`, a list of maps the hull code tells as a room opens and closes |
| Settling (`MindLines`, `HeldMemories`, `SettleUp`) | `PhobosRoomLedger` | `Settling.IPhobosHeldRoom`, which the ledger fills. `MindLines.RegisterRoomPlan` takes it now |
| Places that rest (`PlaceRest`) | `RoomLedgers.Facts` | `Places.CloseCounts`, the count itself, which the rooms now read from the core |
| Machines (`CompPhobosMachine`, `MachineService`) | `CompPhobosWalkIn` | `Machines.IPhobosMachineInside`, found once among the building's parts |
| Watches (`JobGiver_PhobosStandWatch`) | The job `PhobosHull_ThroughHatch` | `IPhobosPostHost.Through`, the job the host gives |
| The game meter (`GameMeterMaps`) | `WalkIns.InsideOf` | A holder the vehicle part adds with `AddHolder` |
| The run harness (`GameRuns`) | `RunTrips.Take` | `GameRuns.RoundTrips`, which the vehicle part sets; with none, the run says so in the log |

Other choices of the agent's [A], for the owner to revise:

- **`RunTrips` moved with `Rooms`**, as the homes table said its round trips would. `Runs` itself stays in the core.
- **One text stayed**: `PhobosRooms_OperationWaiting`, which the core's `Health/WorseningConditions.cs` reads. The walk-in texts
  were cut out of the core's `PhobosFramework.xml` into a new `PhobosWalkIns.xml`; `PhobosBridges.xml`, `PhobosHulls.xml` and
  `PhobosRooms.xml` moved whole.
- **The three patches' Harmony ID is now the vehicle part's.** Nothing saved holds it.
- **Nothing was changed in another mod's Defs.** D'thorga Chemistry's asphalt patch on the halls already stands down when they are
  not there, and Signals and Society pins the two research projects by name in a list of plain names, which a missing project
  does not trouble. The art requests that name `GeneratorHall/Hall.png` as a style reference are left as written, as records of
  their day.
- **D'thorga Submarines is built again** (0.35.1): its code names the moved classes.

**What rooms that close lost, and the owner's answer.** [RL10](rooms-that-close.md) promised that a host gone with its
mod leaves its people set down at home, because the ledgers were "saved in the core's own game component". That still holds
when a vehicle mod goes. **It no longer holds when Vehicle Framework itself goes**: the component is then not loaded, and whoever
is held in a closed room is lost with the vehicles. **The owner keeps it so** [O] (card `fh-rooms-without-vf`, 28 Dec 2026:
"Accept it for fh-rooms-without-vf: lost with the vehicles"), over putting the ledger and its keeper back in the core. The
player guide's removal steps say to open every closed cabin and room first.

**What `fh-s2.2` taught**: read the core for uses by *member*, not only by type. `Rooms.HullDefOf.PhobosHull_ThroughHatch` and
`RoomLedgers.Facts` were named from folders the tool lists (`Work`, `Places`), and each needed its own way round, planned before
any file moved. **A use is cheapest turned round by an interface or a list in a core file that already exists**; the part
fills it in its own start-up. **A design promise can rest on "the core always loads"**: search the records for that phrase and
for the moved classes before a move, and say in the changelog what the promise is now. And **a Def file that moves takes its
`PhobosFramework_` texts with it**: `PhobosFramework_HallBearingsFailed` is named only by `GeneratorHall.xml`.

## The load screen, as built (`fh-s2.3`)

**Built on 28 Dec 2026** (Framework 0.955.0), on the owner's word to go through `fh-s2` and then `fh-s3`. `Stores/IStoresDesk.cs`
and `Window_PhobosStores.cs` (516 lines) went to `src/PhobosFramework.Vehicles/Stores/`, namespace and names kept, and their
90 texts (`PhobosStoresScreen.xml`) to the vehicle part's own Keyed folder. Nothing in the core named them.

- **The wait was not needed** [observed]: with `PhobosFramework.Vehicles.dll` added to `config/screen-previews.json`, the preview
  builds, and draws the four `stores-` scenes from the vehicle code file. The window touches no type of Vehicle Framework's, and
  .NET loads a type only when code reaches it, so Vehicle Framework's own files are never asked for. **A scene that reaches a
  vehicle class would fail**, since the kit has no stand-in for Vehicle Framework: keep such a scene to screens that draw from an
  interface, as this one does.
- **`HungStoresRule` and `StoresFlightRule` stay in the core** [A]: Signals and Society, the aircraft tie-in of D'thorga Patches
  and the core's `SignatureRule` use their types too.
- **Found on the way, not of this move**: the preview's nine computer scenes (`parts-` and `machine-`) fail since Framework
  0.915.0 gave `MapComponent_PhobosDataNet.Add` a loop over a thing's cells. The kit's blank `CellRect.Enumerator` cannot be
  disposed, so the loop stops with "Entry point was not found". It is the kit's to fix.

## Power lines, as built (`fh-s3.3`)

**Built on 28 Dec 2026** (Framework 0.956.0, Signals and Society 0.577.0), on the owner's card `fh-core-buildings` ("each follows
its code") and their word to go through `fh-s2` and then `fh-s3`. The fourteen files of `PowerLines/`, the power lines' dev-mode
actions and the rules `PowerLineRule`, `PowerStationRule` and `PowerFlowRule` (about 4,100 lines) went to `src/PhobosRadio/`,
namespaces and names kept, with two test files, three Def files, three text files and 28 pictures with their records.

- **One use inside the core, turned round** [A]: a leaking fuel or water pipe angered the towns that `PowerTowns.Near` listed, at
  the power lines' distance. The list is now the core's `WorldLineHarm.TownsNear(tiles, within)`, and a pipe's Def has its own
  `townTiles` (3, the same figure). `PowerTowns.Near` calls it too, so the rule is still in one place.
- **Split, where the core still names a thing** [A]:
  - `PhobosFramework_WorldLineRules` stays, in a new `WorldLines.xml`.
  - The three dev-mode actions under "World lines" stay, in `WorldLineDebugActions`.
  - 18 texts the core reads stay, in a new `PhobosLineWork.xml`: the four settings' labels, and the line machines' words.
    `PhobosWorldLines.xml` was left alone: `tests/test_line_example.py` holds it to the kit's own line texts exactly.
  - The kit's default line pictures and tool buttons stay (`UI/PowerLines/PowerLines`, the six `...PowerLine` buttons,
    `LineMachines`, `LineFetch`, `World/PowerLine` and `PowerLinePlanned`): fuel and water lines draw with them.
- **Opened for the move**: `PowerLineWorks.DevFinish` and `WorldLineEnemies.Day` were `internal`, and are `public`.
- **The four settings stay in the Framework's window** [A]: lines wear and raiders cut lines are read by the core's fuel and
  water lines too; fires and tapping only by the moved code. Card `fh-line-settings` asks whether those two should follow.
- **The drawing scripts follow the pictures**: `draw_power_lines.py` writes each picture to the mod that ships it, and
  `draw_power_places.py` and the power cable half of `draw_sea_cables.py` write to Signals and Society.
- **Left as they were**: art requests of earlier nights that name the old picture paths as style references, as records of
  their day.

## Operations and Computing, read before moving

**Read on 28 Dec 2026, before `fh-s3.4` and `fh-s3.5`; nothing was moved.** The homes table gave both to Signals and Society
because no other mod's files name them. Reading the code showed more [observed], so each has a card and waits.

| Folder | What the table said | What the code shows | The card, and the agent's lean |
| --- | --- | --- | --- |
| `Operations` (7 files, 1,423 lines) | Only Signals and Society uses it; the core's `WorldMap` names three of its types | Its game component, `GameComponent_PhobosOperations`, saves **the towns' motor pools** as well as plans and accounts, and `MotorPools.Of` serves the vehicle part's road parties and raider aircraft from it. The core's raid code calls it in six files (`RaidHomes`, `RaidColumns`, `RaidHolds`, `ColonyHarms`, `RaidHomePatches`, `MotorPools`), and it calls back into `RaidHomes`, `TownLosses` and `MotorPools`. With the Framework alone, factions plan their raids and a raid letter says why they came | `fh-operations-home`: **with the world part, `fh-s6`** [A]. The other way is an interface of about twelve calls, the store cut in two and a save conversion |
| `Computing` (15 files, 3,216 lines) | Only Signals and Society uses it; the core's `Plants` names two of its types | **The owner asked for it as a kit for other modders** (10 Dec 2026: "a unified computers and servers kit/framework that other modders can benefit from too"; `computers-kit.md`, CK36), held apart from the radio by `tests/test_computing_kit_apart.py`. Card `fh-kits` kept the satellite kit and Correspondence in the Framework for that reason, and did not name this kit. The core's `Mail` fills its `IDataFile`, and a setting is of its `StoreFull` | `fh-computers-kit`: **stay, as the satellite kit does** [A]; a part of its own is the better end, after the world part |

- **Why the tool missed it**: `framework-homes.py` counts the mods whose files name a folder. A use that reaches a folder through
  another core file (the vehicle part through `MotorPools`) is not counted, and a promise to other authors is in no file it reads.
  **Read a folder's saved components and its design record before trusting "one mod alone uses it".**

## The owner's choices

**All six were answered on 28 Dec 2026**, each as the agent leaned. They are recorded here, in the list and in the homes
table, and their cards are gone from `config/decisions.json`. **A seventh, `fh-rooms-without-vf`, asked by `fh-s2.2`, was answered the same day**, as the agent leaned too.

| Card | The owner's answer |
| --- | --- |
| `fh-parts` | **A part of the Framework**: its own code file in the Framework's download, loaded only while Vehicle Framework, Signals and Society or D'thorga Industry is active. No new mod (`fh-s6`) |
| `fh-kits` | **Stay in the Framework**: the satellite kit and Correspondence, so another author can build on them with the Framework alone |
| `fh-plants` | **A part of the Framework**, loaded only while D'thorga Chemistry or another mod that uses plants is active (`fh-s7`) |
| `fh-vehicle-part` | **Stay, and sort them in their own round**: after the core, what only our own vehicles use moves to D'thorga Vehicles, Farming or Submarines (`fh-s8`) |
| `fh-shared-rule` | **Yes, every repository**: the rule is phobos-modkit's `rules/libraries.md` (kit 1.350.0), read before writing a mod's code, and `src/AGENTS.md` keeps only what is RimWorld's own |
| `fh-core-buildings` | **Each follows its code**: the generator halls, the stores trunk and the fuel feeder go with the rooms code into the vehicle part (`fh-s2.2`); the line transformer goes with the power lines into Signals and Society (`fh-s3.3`) |
| `fh-rooms-without-vf` | **Lost with the vehicles**: removing Vehicle Framework itself from a save loses whoever and whatever a closed room holds; nothing goes back into the core for it |

The questions as they were asked:

| Card | The question |
| --- | --- |
| `fh-parts` | Where the code the vehicle part and Signals and Society share should live: a part of the Framework (lean), the core as now with the wizard's questions, or Signals and Society with the vehicle side reaching it through the tie-in |
| `fh-kits` | Kits only Signals and Society uses but other authors are promised (the satellite kit, people who write to each other): stay in the core (lean), or go to Signals and Society |
| `fh-plants` | Process plants: a part loaded with its users (lean), the core as now, or a first assembly for D'thorga Chemistry |
| `fh-vehicle-part` | The vehicle part: stays in the Framework's download and is sorted in its own round (lean), or moves into D'thorga Vehicles |
| `fh-shared-rule` | Whether "a library takes only what two mods use" becomes a shared rule for every game: yes, every repository (lean), or RimWorld only for now |
| `fh-core-buildings` | The buildings the core itself puts on every player's build menu (two generator halls, a stores trunk, a fuel feeder, a line transformer): each follows its code into the vehicle part or Signals and Society (lean), they stay for every player, or they become a part loaded with the bigger mods |
| `fh-rooms-without-vf` | Closed rooms load only with Vehicle Framework since `fh-s2.2`, so removing Vehicle Framework itself loses the people and goods held in them, where before they were set down at home with a letter: keep it so, lost with the vehicles (lean), or keep the ledger in the core (about three of the eighteen moved files, loaded by every player again) |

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
  and Ostranauts' Framework have the same risk, and each needs its own reader of who uses a file, written when that game is
  next worked on. The shared rule says so, and that the table and the refusals move to the kit with the second game's reader.
- **The game changing.** The lookup by full name is the game's own and has been since before 1.6; `scripts/check-targets.py`
  does not watch it, and the test row above would show its loss at once.
- **Slipping back.** The gate's step is what holds it. `list` ends with each home's totals: the core's line count should only
  fall, and a session that sees it rise says so.

## How to repeat this

1. `python scripts/framework-homes.py list` for the folders, `rules` for the rules, `folder NAME` for one folder's files.
2. `python scripts/startup-impact.py` and `python scripts/perf.py trend` for time; ask before a new recording.
3. `python scripts/query-save.py components` on a save, before and after a move.
