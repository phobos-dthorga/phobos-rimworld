# Hand-off: the strategic submarine's first slice, rooms that close (15 Dec 2026)

**The owner asked for this** (15 Dec 2026): "Create a handoff for another session to continue with the start of the implementation.
This session has already grown quite large. In the meantime, I'll measure the performance impact of the Osprey's cabin." The session
"Nuclear submarine mod design for Rimworld" wrote the design; this hand-off is for the session that starts building it.

**Status (27 Dec 2026):** done: every step is built. As it was kept while building: steps 1 and 2 built (D'thorga Framework 0.706.0): the game-free rules with their tests, and the ledger
service in the core, with the part's own record, [rooms that close](rooms-that-close.md) (RL1 to RL11), which settles the points
below. **No host uses it yet, so nothing a player sees has changed.** **Step 3 is built** (Framework 0.713.0: the Osprey's cabin closes and opens), with the owner's go without the recording
(CB0) (card `rooms-step3-without-cb0`, 15 Dec 2026: "Build it now"). **On 23 Dec 2026 the owner dropped both checks the slice still waited for**, the recording and the
round-trip run, and the slice is built ([why](rooms-that-close.md#two-checks-dropped-23-dec-2026)). **Step 6 is built** (kit 1.264.0) and **step 4's rule** (Framework 0.711.0); step 3's reading of the pocket map's source and of
who counts as aboard is done ([read before step 3](rooms-that-close.md#read-before-step-3-15-dec-2026)). Step 5 and step 4's settling
come after step 3. The design is whole ([strategic-submarine.md](../boats-and-submarines/strategic-submarine.md), rows SB1 to
SB74, every card answered). **The owner gave the go for the first slice** with the words above, and chose it by card: "Rooms that
close, on the workboat". The owner answered card `sb-first-host` the same day: **the Osprey's cabin first**
([below](#the-first-host-the-ospreys-cabin)).
**Check first** for another session already at it: `python -m phobos_modkit claims list` (from `external/phobos-modkit/python`),
`git log --oneline -20`, and the hub record's status line.

## Read this first (gotchas)

- **The large workboat does not exist.** She is slice 3 of [working boats](../boats-and-submarines/working-boats.md#an-order-of-slices-agents-default), with two measurements
  of her own first, and her rooms are slice 4. So "rooms that close, on the workboat" cannot start on her. **The only rooms we have
  are the Osprey's walk-in cabin and the deck tents.** **The rooms are proved first on the Osprey's cabin** (the owner, card
  `sb-first-host`, 15 Dec 2026). Steps 1 and 2 below need no host, so start there.
- **The owner recorded the Osprey's cabin on 16 Dec 2026** (row CB0 of [outstanding work](../outstanding-work.md)): open, one person in it,
  27 and 31 ticks a second, but the cabin's own share cannot be told from the colony's yet
  ([what was found](rooms-that-close.md#the-first-recording-cb0-16-dec-2026); the owner closed CB0 on 23 Dec 2026). To read a recording: `python scripts/perf.py report` and `costs`, and point the owner to the Companion's Performance page instead of pasting tables.
  **Never record their game yourself without asking, and asking them to save first.**
- **Only this slice has the go.** No mod folder for D'thorga Submarines, no hull, no reactor, no VLF, no missile. Rooms that close live
  in **D'thorga Framework's core** (`src/PhobosFramework`), for any host, and nothing in them names a submarine.
- **Removing a pocket map reports the player's people still on it as lost** [C: `PocketMapUtility.DestroyPocketMap`,
  `MapDeiniter.PassPawnsToWorld`]. Everyone and everything comes off first, is written into the ledger and **checked**, and only then
  does the map go. Nothing is ever in neither place.
- **A map holds more than things**: roofs, floors and their colours, zones, areas, room temperatures, gases, designations, blueprints
  and frames, storage groups, bills that point at stockpiles (row SB5 lists them). The game's gravship carries all of these; read it
  as the model with `python scripts/query-code.py` (`RimWorld.Planet.Gravship`, `GravshipUtility.GenerateGravship`,
  `Thing.PreSwapMap` and `PostSwapMap`, `GravshipUtility.UpdateBillDestinations`). **It is in the `full` decompile corpus, not
  `RimWorld-1.7`.** Write our own code: whether the game's own calls work without Odyssey is not checked.
- **Today's cabin opens only while its vehicle stands on a map** [C: `VehicleCabins.Open` returns nothing when the vehicle is not
  spawned, and passes `vehicle.Map` as the pocket map's source]. A cabin already open stays open in flight. So "open under way" (SB74)
  needs a pocket map made with no map beneath it, or with another source: **read `PocketMapUtility.GeneratePocketMap` and every use
  of `sourceMap` before promising it.**
- **Every map of ours runs every map component**: 43 files in `src/` declare one. List which run on a pocket map and make each stand
  down there (the hub's "cost to run"). Other mods' cannot be stopped, only measured.
- **Never write "untested"**, anywhere. **Never invent a figure for what an open room costs**: use the owner's recording.

## Read first

1. **The hub record**, [strategic-submarine.md](../boats-and-submarines/strategic-submarine.md): "Read this first", [Part A](../boats-and-submarines/strategic-submarine.md#part-a-closed-first-sb1-to-sb8-and-sb74)
   (the ledger, census, sums, settling up, the round trip), [the order of slices](../boats-and-submarines/strategic-submarine.md#the-order-of-slices),
   "Cost to run" and "Saves and removal". It is the design; this file says only where to begin.
2. **Working boats, [rooms that close (WB35)](../boats-and-submarines/working-boats.md#rooms-that-close-wb35)**: the owner's rules for them (they open only
   when the player opens them, what makes closing wait, one plan one map). The hub changes one thing: things are lifted off and held
   as the gravship does, never packed, so any building may stand on the free floor.
3. **The cabins as built**: [camping and life aboard](../systems/camping-and-life-aboard.md#walk-in-cabins), then the code below.
4. **The rules**: [`src/AGENTS.md`](../../../src/AGENTS.md), [`src/PhobosFramework.Vehicles/AGENTS.md`](../../../src/PhobosFramework.Vehicles/AGENTS.md),
   and the shared `external/phobos-modkit/rules/designs.md` (the four questions, the risk grade and its setting) and `words.md`.

## The owner's answers that bind this slice

| From | The owner's words | What it means here |
| --- | --- | --- |
| Card, first slice | "Rooms that close, on the workboat" | This slice. She is not built, so the first host is the Osprey's cabin (card `sb-first-host`) |
| Card `sb-first-host` | "The Osprey's cabin first" | Step 3's host. The workboat's rooms take the same service once she is built |
| Card, when open (SB74) | "Always, under way too" | Against the agent's lean. Closing is the player's order, never forced by sailing. An open room may run for weeks |
| Card, how many rooms (SB17) | "Main deck and a plant room, with the option to add further ones in the future as need be." | **A host holds a list of rooms from its first save**, never one room and never a fixed two |
| Card, fitting out | "Fixed hull, free decks" | Fixed pieces come from the plan; the free floor takes any building, the game's or another mod's |
| The first request | "the pocket room will be minimized/closed and certain assumptions about the vehicle itself and the pawns inside will be made instead" | The census (SB2): the assumptions are counted from what the player built, by effect, never by a thing's name |
| Working boats, 3 Dec 2026 | Rooms "collapsed at any time"; they open only when the player opens them | Nobody opens a room by wanting a bed. What makes closing wait is listed in WB35 |

## The first host: the Osprey's cabin

**The owner's answer to card `sb-first-host`, 15 Dec 2026: "The Osprey's cabin first"**, the agent's lean. Every option offered:

| Option | Gives | Costs |
| --- | --- | --- |
| **The Osprey's cabin first** (the agent's lean [A]; **chosen** [O]) | The room that exists and that the owner is measuring gains a memory: what is left in it stays there, and it can be closed by order. The ledger and the round trip are proved in a real game at once | It changes a built feature; a cabin of a few cells proves little about a room of 1,500 |
| **The workboat's hull first, then her rooms** | The card's own words, kept exactly | Rooms wait for working boats' slice 3 and its two measurements |
| **A test room in dev mode only** | The service whole and the hundred-times check, with nothing changed for players until the workboat exists | Players gain nothing from the slice by itself |

## The steps [A: the agent's proposal, for you and the owner to revise]

**Write the part's own record first** (`rooms-that-close.md`, with its line in the index): the hub is at overview depth and says each
part gets a record when it is taken up. Give its rows the four questions and settle the open points below in it.

| Step | What | Needs |
| --- | --- | --- |
| 1 | **The rules, game-free**: what a ledger entry is, the census counted by effect (berths, meals a day, stores, benches, watts, noise, weight), and the comparison the round trip uses. In `src/PhobosFramework/Rules/`, tests in `tests/PhobosFramework.Rules.Tests` | Nothing. No host, no measurement, no card |
| 2 | **The ledger service**, in the Framework's core: lift everything off a pocket map and hold it (things, people, and SB5's list), write and check, remove the map; later set it all down again. A version number and conversions from its first save. **A host is any thing with a list of rooms**, a vehicle or a building | Step 1. Built against a host interface, so the card does not block it |
| 3 | **The first host, the Osprey's walk-in cabin** (the owner's card), with an order to open and an order to close, each a visible button with its own icon, and every refusal saying why | The owner's recording of the cabin read |
| 4 | **Settling up**, the least that keeps closing honest: food spoils by the hours closed, so a closed room is never a free freezer (SB4). The stated list of what is frozen, shown to the player | Step 3 |
| 5 | **The round trip** (SB6): a full room closed and opened a hundred times on a copy of the owner's save and compared thing by thing, run by `scripts/game-runs.py`. No release waits for it (the owner, 23 Dec 2026). A change to the shared tool goes to phobos-modkit first | Step 3. Starting the game is asked for first |
| 6 | **The ledger read by `python scripts/query-save.py`**, and a check that nothing is in neither place (`query-save.py checks`) | Step 2 |

Her sums while closed (SB3) and her window (SB8) come after this slice, with the workboat or the boat herself.

## Points the part's record must settle

- **Where people are held while a room is closed.** WB35 says "at their posts and berths, as any vehicle's riders"; a building host has
  no riders, and a vehicle may have fewer seats than its room has berths. The agent's lean [A]: the ledger holds them itself, as the
  gravship holds its people, and a vehicle host counts them as aboard for [life aboard](../systems/camping-and-life-aboard.md). How those
  rules read who is aboard is **not read yet**: read it before choosing.
- **What may not stand on a free floor.** The hub proposes refusing, with the reason, any thing whose Def is not brought along on a
  gravship (`bringAlongOnGravship`) [A].
- **The names.** A namespace, the comp, the Def fields and the saved keys are frozen once a save holds them: `Phobos` prefix, and a
  row on [the stability page](../../modding/stability.md) only when the owner promises them.
- **Settings.** WB35 offers closing after some minutes unwatched, and SB74 a standing order to close when the last viewer leaves, off
  unless chosen. **Tell the owner each setting added**: its label, what it does, its default and where it is.
- **The vehicle rule.** Every vehicle mechanic says what it does on another faction's vehicle. Here that is SB7: the other side's
  room is only ever a ledger.

## What is built that this stands on

| Need | Where it is |
| --- | --- |
| Opening and removing a pocket map, the orphan sweep, keeping the world view when a map goes | `src/PhobosFramework.Vehicles/Cabins/VehicleCabins.cs`: `Open`, `Close`, `CloseMap`, `Evacuate`, `SweepOrphans` |
| The cabin's comp; it saves only its map | `CompPhobosVehicleCabin.cs` (saved key `PhobosVehicleCabin_Map`) |
| Laying a room out from a plan in XML | The core's `src/PhobosFramework/Insides/InsideLayout.cs` (`GenStep_PhobosInsideLayout`) and `src/PhobosFramework/Rules/CabinLayoutRule.cs` since Framework 0.721.0; the cabin's fittings in `CabinGeneration.cs` (`GenStep_PhobosVehicleCabin.FittingFor`) |
| Walking in and out, carrying a patient in | `CabinJobs.cs`, `VehicleCabins.Move` |
| The room's map and biome Defs, its fixtures | The map, biome, layout step and wall in the core's `mods/PhobosFramework/Common/Defs/Phobos/Framework/Insides.xml` since Framework 0.721.0; the fittings in `mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/Cabins.xml` |
| The Osprey's layouts | `mods/PhobosVehicles/Defs/Phobos/Vehicles/Osprey/Vehicle_Osprey.xml` (`CompProperties_PhobosVehicleCabin`) |
| Meals, water, bunks and watches without a map | [Camping and life aboard](../systems/camping-and-life-aboard.md) |
| Seen-in-play notes the cabin makes today | `vehicles.cabin-opened`, `vehicles.cabin-closed`, `vehicles.cabin-ate`, `vehicles.cabin-left-idle` |

**The cabins' code is in the Vehicle Framework tie-in** (`src/PhobosFramework.Vehicles`, loaded only with that mod). The ledger goes in
the core, which must work without it; the cabin then becomes one host of it.

## What the owner's recording decides

| If an open cabin is | Then |
| --- | --- |
| Small beside an ordinary map in the same recording | Go on to step 3, then ask to measure a room near her real size (about 23 by 64 cells with its wall) before anything promises a whole patrol open |
| Dear | Say so plainly, with the figure and which mods' map parts carry it. WB35's own words then hold: she is complete with her rooms closed, and the open plan is a treat at the mooring. **Whether "open under way" stands is the owner's to weigh, never ours to withdraw** |
| Either | Steps 1 and 2 go ahead: they are the closed side, which costs nothing while closed. Write the figure into the hub's "Cost to run" and close row CB0 |

## Practical notes (from the session of 15 Dec 2026)

- **Work in the owner's D: checkout**, never a worktree unless the work truly needs one, and then say so.
- **Several sessions share the tree.** Commit explicit paths: `python scripts/check-all.py && git commit -F msg -- path1 path2`; a new
  file needs `git add -- path` first. Never `git add -A`, never stage another session's files, never add `config/workshop-publishing.json`.
- **Shared files tangle commits**: the changelogs, `config/test-evidence.json`, `docs/development/in-game-test-pass.md` and this
  folder's `README.md`. Message the session whose lines share your file and agree an order.
- **Never break the shared build**: other sessions' gates build the whole tree. Build `src/PhobosFramework` and
  `src/PhobosFramework.Vehicles` after each step.
- **A new untracked record fails everyone's gate** until its line is in `docs/development/README.md`: add the line with the file.
- **Versions move fast** (D'thorga Framework was 0.697.0 when this was written). Take the next free one with a claim, test rows too,
  set it with `python scripts/release.py constants`, and release the claim once pushed.
- **Seen notes need evidence rows**: every `Seen.Wants` and `Seen.Note` key needs its row in `config/test-evidence.json` in the same
  change, or every session's gate fails.
- **Python from script files only**: the owner's guard blocks `python -`. Write a script with the Write tool into the scratchpad and
  run `python script.py ARGS </dev/null`, with absolute paths.
- **When something is built**, update in that commit: the hub's status line, the two dated lines in
  `src/PhobosFramework.Vehicles/AGENTS.md` that say nothing of it is built, WB35's note in working boats, and rows SB-A and SB-B of
  outstanding work.
- **The owner compiles and installs in the Companion**: end with what is committed and pushed, its version, and that it is ready there.
