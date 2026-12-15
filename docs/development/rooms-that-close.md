# Rooms that close (15 Dec 2026)

**Status (15 Dec 2026):** steps 1 and 2 of [the hand-off](strategic-submarine-handoff.md#the-steps-a-the-agents-proposal-for-you-and-the-owner-to-revise)
built in D'thorga Framework 0.706.0 (the game-free rules with their tests, and the ledger service in the core), the first slice of
[the strategic submarine](strategic-submarine.md#part-a-closed-first-sb1-to-sb8-and-sb74), with the owner's go of 15 Dec 2026
("continue with the start of the implementation"); see [as built](#as-built). **No host uses the service yet, so nothing a player sees
has changed.** **Step 3 (the Osprey's cabin as the first host) waits for the owner's recording of the cabin** (row CB0 of
[outstanding work](outstanding-work.md)), not among the recordings at 12:25 or again in the afternoon of 15 Dec. Steps 4 and 5 come
after step 3, and so does step 6: a save cannot hold a ledger until a host closes a room, and the kit's save checks select only
things, not a game component (a kit change, below).

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today
(with `scripts/query-code.py`, the game's 1.7 build, the `full` corpus), **[I]** the agent's inference.

**This is the part's own record.** The hub, [the strategic submarine](strategic-submarine.md), keeps the overview (SB1 to SB8, SB74);
[working boats, WB35](working-boats.md#rooms-that-close-wb35), keeps the owner's rules for rooms that close. This record settles what
the hand-off left open and says what is built.

## Read this first

- **A place is a ledger; a map is a view of it** [A, the hub's one picture]. Closed, a room is a saved list: every thing and person
  with its place, and what the map held that is no thing. Open, it is a pocket map. Nothing of a closed room ticks.
- **Nothing in it names a submarine, a vehicle or a cabin.** It lives in D'thorga Framework's core (`src/PhobosFramework/Rooms`),
  which loads without Vehicle Framework. **A host is anything with a list of rooms**: a vehicle, a building, later a far camp.
- **Removing a pocket map reports the player's people still on it as lost** [C: `PocketMapUtility.DestroyPocketMap`,
  `MapDeiniter.PassPawnsToWorld`]. So closing lifts everything off, writes it, **checks it**, and only then removes the map. If the
  check finds anything in neither place, everything is set down again where it was and the room stays open, with the reason shown.
- **Things are lifted off and held as the game's gravship does it**, never packed: `PreSwapMap`, then `DeSpawn(DestroyMode.WillReplace)`;
  set down with `GenSpawn.Spawn`, then `PostSwapMap` [C: `GravshipUtility.GenerateGravship`, `GravshipPlacementUtility.PlaceGravshipInMap`].
  The code is our own: the game's gravship calls return early without Odyssey [C: `ModsConfig.OdysseyActive` at their start].
- **The cost of an open room is not measured.** The owner's recording of the Osprey's cabin (CB0) is the first figure; nothing here
  states one.

## The rows

Each row answers the four questions: what it lets the player do, what it stops them doing, how it changes the way they play, and who
else notices.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| RL1 | **The ledger** (SB1) [A] | One room's saved state while closed: the things and people held, each with its cell, its turn and (for people) whether they were drafted; and SB5's list (RL3). A version number from its first save, with conversions | **Lets** a closed room cost nothing while closed. **Stops** nothing. **Changes** where a room's state lives: off any map. **Noticed by** saves, and `query-save.py` (RL9) | None |
| RL2 | **Lifting and setting down** [A] | What is lifted, as the gravship decides it [C: `Gravship.ShouldBringOnGravship`, `AddThing`]: motes and skyfallers are left to vanish with the map; other ethereal things too, except blueprints and frames; a thing is lifted from the cell it stands on, with what is attached to it; a person carrying something drops it first and both are lifted. **A thing whose Def says it is not brought along on a gravship (`bringAlongOnGravship`) makes closing wait, naming it** (RL5). Set down in the gravship's order: buildings first, then attachments, then beds and items [C: `GravshipUtility.ThingSpawnPriority`], then people | **Lets** any building stand on the free floor, the game's or another mod's (the owner's "fixed hull, free decks"). **Stops** a room losing a thing silently. **Noticed by** other mods' buildings, through the game's own swap calls | Low: a mod that never met a gravship may misbehave (RL8 finds it) |
| RL3 | **Everything a map holds** (SB5) [C for the game's list] | Besides things and people: floors and their colours, roofs, gases, each closed room's temperature, power switches, stockpiles and growing zones with their settings, the home, roof, no-roof, snow-clear and pollution-clear areas, allowed areas by name, storage groups, floor designations, designations on held things, and bills that store to one of the room's stockpiles (matched by the stockpile's name again on opening, as the gravship does [C: `GravshipUtility.UpdateBillDestinations`]) | **Lets** a layout come back exactly. **Stops** a silent loss of zones and areas. **Noticed by** nobody, if it works | Low |
| RL4 | **The census** (SB2) [A] | What a room holds, counted by what each thing does, never by its name: berths (a bed's sleeping places), benches, cooking benches, stores (cells that hold goods), watts made and used, weight, people, and things with no figure. **Counted at closing and kept in the ledger**, so a closed room's figures need no map | **Lets** the closed room's assumptions come from what the player built. **Stops** a room counted by a thing's name missing another mod's bed. **Changes** what is worth building aboard, once her sums (SB3) read it. **Noticed by** the room's window (later) | None |
| RL5 | **What makes closing wait** (WB35) [O for the list's first five, A for the rest] | A fire, a fight (a hostile who can still fight), a mental break, an operation under way, a birth, and a thing that may not be lifted (RL2). The first reason found is shown. **Abandoning waits for nothing** [O: WB35] | **Lets** the player see why. **Stops** closing pulling a patient off the table. **Noticed by** the order's button, greyed with its reason (step 3) | None |
| RL6 | **The plan key** [A] | A room laid out from a plan (the cabin's rows) keeps a short key of the plan it was closed under. **Opened under the same plan, the map is made bare and everything is set down from the ledger**, the plan's own fixtures among them, so their state (a bed's owner, a door's hold-open) comes back too. **Under a changed plan** (a fitting added since), the plan is laid out afresh and only the free things and the people are set down; the old plan's own fixtures are not set down, since the new plan makes its own | **Lets** a fitting change the room without a lost thing. **Stops** two copies of a fixture. **Noticed by** the player, once fittings change rooms | Low: a free building in the way of a new fixture is set down nearby, packed if it can be, else held and named (RL7) |
| RL7 | **Nothing is ever in neither place** (WB35) [O] | Written and checked before the map goes: every id lifted must be held, and nothing that should have been lifted may still stand on the map. On opening, **a building that no longer fits is packed (minified) and set down nearby if it can be; if not, it stays held and is named in a message**, never destroyed | **Lets** the owner trust closing. **Stops** the game reporting colonists lost with a map. **Noticed by** the player, by a message when something stayed held | None |
| RL8 | **The round trip** (SB6) [A] | A room's print (each thing's def, id, cell, turn, stack, hit points and quality) before closing and after opening, compared thing by thing. The comparison is a game-free rule now; **the hundred-times run on a copy of the owner's save is step 5**, run by `scripts/game-runs.py`, and no release of rooms that close goes without it | **Lets** a fault be found before players find it. **Noticed by** the gate, once step 5 exists | None |
| RL9 | **The ledger in a save** (step 6) [A] | `python scripts/query-save.py checks` reads every ledger: the number held must match the number the ledger wrote when it closed, and a closed room must not also name an open map | **Lets** a lost thing be found from a save, without the game. **Noticed by** the Companion's Reports page | None |
| RL10 | **A host gone with its mod** (the hub's "saves and removal") [A] | Ledgers are saved in the core's own game component, never on the host, so a save whose host mod has gone still loads them. At a game's start, a ledger whose host is not in the game is emptied onto the player's home: people and goods set down, buildings packed where they can be, the rest (walls of a fixed hull) named in a letter | **Lets** the host mod be removed without losing people. **Stops** a silent loss. **Noticed by** the player, by the letter | Low |
| RL11 | **Another faction's room** (SB7, the vehicle rule) [A] | Only ever a ledger. The service needs no map to hold a room; a host of another faction never offers the order to open. Boarding one (SB59) is a later slice | **Lets** several hostile rooms cost almost nothing. **Stops** the player seeing inside a room their people have not entered | None |

## Points the hand-off left open, settled here

| Point | Settled [A unless marked] | Why |
| --- | --- | --- |
| **Where people are held while a room is closed** | **The ledger holds them itself**, in a holder of things the game reaches through the host: the host's comp lists its rooms as holders, so the game counts held colonists as the colony's (no early game over, no "lost" report), as it does people in a cryptosleep casket [C: `ThingOwnerUtility.AppendThingHoldersFromThings` reads a comp that holds things]. Held people do not tick: their hunger, rest and age wait, as a gravship's do in flight [C: `Gravship.TickInterval`] | WB35's "at their posts and berths, as any vehicle's riders" needs seats, and a building host has none; a vehicle may have fewer seats than its room has berths. **How life aboard reads who is aboard is read before step 3**, which makes a vehicle host count them for meals, water and watches |
| **Where the ledger is saved** | In the core's game component (`GameComponent_PhobosRooms`), keyed by the host's load ID and the room's key | So a save whose host mod has gone keeps its people (RL10); the core always loads |
| **What may not stand on a free floor** | A thing whose Def is not brought along on a gravship. For now closing waits and names it (RL5); refusing it at placement on a free floor comes with the first host whose floor is free | The gravship's own rule [C], so another mod's author has already said what their building does |
| **The names** | Namespace `Phobos.Framework.Rooms`; `GameComponent_PhobosRooms`, `PhobosRoomLedger`, `PhobosRoomList`; saved keys prefixed `PhobosRooms_` and `PhobosRoom_`. **Not promised to modders yet**: no row on [the stability page](../modding/stability.md) until the owner promises them | The `Phobos` prefix rule; frozen once a save holds them |
| **Settings** | **None added by steps 1, 2 and 6.** WB35's "close after some minutes unwatched" and SB74's standing order to close when the last viewer leaves come with step 3 or later, **off unless chosen**, and the owner is told of each when it is added | Nothing a player sees yet |
| **The vehicle rule** | RL11 | The owner's rule of 11 Nov 2026 |
| **A room of 1,500 cells** | The ledger keeps cell layers as plain lists of numbers, a cell's place packed in one number, so a big room saves in a few lists, not 1,500 small records [A] | A save's size and its load time |

## What is settled and what is frozen

The hub's table, carried here to be completed with step 4 [A]. **While closed, nothing changes**: steps 1 and 2 freeze everything;
settling up (step 4) is what makes food spoil by the hours closed, so a closed room is never a free freezer.

| Settled at opening (step 4) | Frozen while closed (a stated limit) |
| --- | --- |
| Food: spoiling, from the hours closed and whether the cold room had power | Another mod's machine with its own inner state |
| Fuel and battery charge, from the plant's sums (SB3, later) | Plants, unless a sunlamp room was counted |
| Stores used by posts that work closed | Art, books and other slow things with no census figure |
| Dirt, wear, people's needs | **Who is restricted to which allowed area in the room**: the areas come back by name; a person's restriction to one does not (the gravship keeps it [C]; ours does not yet) |

## What it costs to run [A]

| Work | How often |
| --- | --- |
| A closed room | **Nothing at all**: no tick. A game's start looks once for ledgers whose host is gone |
| Closing | Once: every thing on the room's map lifted, then a check of two lists of numbers |
| Opening | Once: the map made, then everything set down in one go |
| The census | Once at closing, one pass over what was lifted |
| An open room | A whole pocket map, every installed mod's map parts with it: **unmeasured** (CB0) |

## Saves and removal

- **Safe to add**: nothing exists until a host closes a room.
- **The ledger has a version number** (1 from its first save); a ledger saved before a version gains one through the conversion step.
- **Removing D'thorga Framework with a room closed loses what it holds**: its people and goods are in the Framework's own save data.
  The uninstall sweep is to open every closed room first (with step 3, when the first host exists); the README will say so then.
- **Removing a host's mod** keeps everything: RL10.

## As built

| Step | What | Where | State |
| --- | --- | --- | --- |
| 1 | The rules, game-free: the ledger's version and its checks, what is lifted, what makes closing wait, the plan key, the census by effect, the round trip's comparison | `src/PhobosFramework/Rules/RoomLedgerRule.cs`, `RoomCensusRule.cs`, `RoomRoundTripRule.cs`; tests beside them in `tests/PhobosFramework.Rules.Tests` | Built, Framework 0.706.0 |
| 2 | The ledger service in the core: lift, write, check, remove the map; set it all down again; the census read by effect; the print; orphans at a game's start | `src/PhobosFramework/Rooms/` (`RoomLedgers`, `PhobosRoomLedger`, `GameComponent_PhobosRooms`, `IPhobosRoomHost`, `RoomHosts`) | Built, Framework 0.706.0. No host calls it yet |
| 3 | The Osprey's cabin as the first host, orders to open and close | `src/PhobosFramework.Vehicles/Cabins/` | **Waits for the owner's recording (CB0)** |
| 4 | Settling up: food spoils by the hours closed | | After step 3 |
| 5 | The round trip, a hundred times, on a copy of the owner's save | `scripts/game-runs.py` | After step 3; starting the game is asked first |
| 6 | The ledger read by `query-save.py checks` | `config/checks.json`, after a kit change | **With step 3**: see below |

**What step 6 needs** [C: phobos-modkit's `games/rimworld/save_checks.py`, `select_things`]: a check's `select` takes a thing's def,
class, place or map, and a ledger is no thing: it is saved in `GameComponent_PhobosRooms`. So the kit first needs a select for a game
component's saved list (for example `{"component": "Phobos.Framework.Rooms.GameComponent_PhobosRooms", "list": "PhobosRooms_Ledgers"}`),
built in phobos-modkit under its own rules, the pin moved here, then two rules in `config/checks.json`: the held list's count equals
`PhobosRoom_HeldCount`, and a ledger with `PhobosRoom_Closed` names no `PhobosRoom_OpenMap`. It goes with step 3, when the first save
can hold a ledger to check it against.

**The seen-in-play notes and the test row come with step 3** [A]: no player can close a room before a host offers the order, so a note
in the service now would stand for a row nobody can run.

**Before step 3, read**: `PocketMapUtility.GeneratePocketMap` and every use of `sourceMap` (for SB74's "open under way" with no map
beneath), and how [life aboard](systems/camping-and-life-aboard.md) reads who is aboard.
