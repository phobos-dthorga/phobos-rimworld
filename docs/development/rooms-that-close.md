# Rooms that close (15 Dec 2026)

**Status (15 Dec 2026):** steps 1 and 2 of [the hand-off](strategic-submarine-handoff.md#the-steps-a-the-agents-proposal-for-you-and-the-owner-to-revise)
built in D'thorga Framework 0.706.0 (the game-free rules with their tests, and the ledger service in the core), the first slice of
[the strategic submarine](strategic-submarine.md#part-a-closed-first-sb1-to-sb8-and-sb74), with the owner's go of 15 Dec 2026
("continue with the start of the implementation"); see [as built](#as-built).
**Step 3 is built (Framework 0.713.0): the Osprey's cabin is the first host**, with **Close cabin** and **Open
cabin** on the Osprey, built with the owner's go without the recording (card `rooms-step3-without-cb0`, 15 Dec 2026: "Build it now";
[as built](#as-built)), so **a player can now close a room**; the recording (row CB0 of [outstanding work](outstanding-work.md)) still
comes before anything promises a room open for weeks (SB74). Steps 4 and 5 come after step 3. **Step 6 is built** (15 Dec 2026,
phobos-modkit 1.264.0): `query-save.py checks` reads every ledger, and finds none until a host closes a room. **Step 4's rule is
built** (Framework 0.711.0, [below](#step-4s-rule-food-spoils-by-the-hours-closed-15-dec-2026)), its two figures kept by the owner's
card ("As built"); its settling at opening comes with step 3. What step 3 must do about the map beneath an open room and who counts
as aboard is [read and written down](#read-before-step-3-15-dec-2026), with the owner's answer: **no map beneath, with guards**.
**Goods reach a room four ways** (RL12 to RL15, the owner's choice of all four, 15 Dec 2026), the hatch first.
**The census at closing (RL4) and settling up are one shared service since Framework 0.728.0** (`src/PhobosFramework/Settling/`, with
[places that sleep](places-that-sleep.md#what-slice-2-built)): the ledger's census now counts food, feed and animals by effect too, and
the cabin's food spoils through it. A closed room settles its food's spoiling only (`SettleLines.Room`): its held people still wait,
as settled below, until her sums (SB3) feed them from the ledger.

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
- **The cost of an open room is still not known.** The owner recorded the Osprey's cabin open with someone in it on 16 Dec 2026
  (CB0), but the recordings cannot tell the cabin's share from the colony's ([the first recording](#the-first-recording-cb0-16-dec-2026)).
  Nothing here states a figure for an open room yet.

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
| RL12 | **Loading through the hatch** [O for all four ways in; A the rest] | The room's way in takes the game's own loading: an order to load, a list of goods picked as for a transport pod, and haulers carrying them to the hatch [C: `MapPortal.leftToLoad`, `AddToTheToLoadList`, the pit gate's and the game's pocket maps' way]. **Loaded into a closed room, goods go straight into its ledger** and are set down in its stores at opening [A], so no map is made for a delivery. First of the four [A]: the least code, and it carries any mod's goods | **Lets** fuel, food and parts reach a room by order. **Stops** nothing. **Changes** a supply run into a list. **Noticed by** haulers | None |
| RL13 | **A stores trunk** [O; A the rest] | A pair of shelves, one on each side of the hatch, linked: haulers fill the near one as any stockpile, by its storage settings, and what is put in comes out on the far shelf. Each move is an ordinary lift and set-down, held by the ledger while the far side is closed and checked as RL7 checks closing | **Lets** a plant room stay fed without orders. **Noticed by** haulers, the storage settings | Low |
| RL14 | **Pipes through the bulkhead** [O; A the rest] | A tie-in for each pipe mod installed (Vanilla Expanded's pipe system, Rimefeller and others, each read before its tie-in): a joint on each side of the wall joins the two networks while the room is open; **closed, the flow is counted by the plant's sums** (SB3) and settled at opening | **Lets** fuel flow as on a real boat, where nobody carries diesel. **Noticed by** the pipe networks | Low: each pipe mod's own rules |
| RL15 | **Fed from the host's own tanks** [O; A the rest] | A feeder of ours in the room fills **any refuelable building beside it** (`CompRefuelable`, the game's and other mods') from the host's own cargo and fuel, loaded at port in the ordinary way [I: a feeder can call a building's refuel as a hauler does] | **Lets** a boat's generators run on what she carries. **Noticed by** the host's cargo, the generators | Low |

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
| An open room | A whole pocket map, every installed mod's map parts with it: **not yet told apart** from the colony's own cost ([CB0's recordings](#the-first-recording-cb0-16-dec-2026)) |

## The first recording, CB0 (16 Dec 2026)

**What the owner recorded** [measured]: two 60-second recordings with `perf.py`, labelled "Made within the V-22 Osprey's cabin
(requested by Claude)", on the owner's save PG1 with 403 mods, at superfast speed. The game's seen-in-play notes show the cabin
**open, with one person in it, through both**: it opened at 02:24:23 (local time), Barrera ate there at 02:25:39, they left at
02:32:03 and the room closed at 02:32:06 with 61 things held and nobody in it (`vehicles.cabin-opened`, `cabin-ate`, `cabin-left`,
`cabin-room-closed`). The cabin is 3 by 13 cells.

| Recording (local time) | Ticks a second | Ticking, a tick | Frames a second | Pawns | Maps |
| --- | --- | --- | --- | --- | --- |
| 02:24:31 | 27 | 29.95 ms | 15 | 273 | 2 |
| 02:27:13 | 31 | 23.15 ms | 19 | 274 | 2 |

**What it shows:** the game held two maps, the colony's and the cabin's. **Nothing of the cabin's is among the busiest work** in
either recording: the largest shares belong to the colony's own buildings (InterRim's CIWS 5.8% of ticking, Combat Extended's turrets,
Vanilla Furniture Expanded's conveyors) and to D'thorga Signals and Society's radio net (3.8%), which runs once on each map.

**What it cannot show** [C, our tools]: **the cabin's own share.** A recording samples stacks from every map together, and the
Framework's game meter counts maps without timing each (`GameMeter`: `rimworld.maps` is a count). So the hand-off's question,
"small beside an ordinary map in the same recording", has no answer yet, and **CB0 stays open**. **Next, by the owner's answer to card `cb0-next` (16 Dec 2026): "Both: the closed recording now, the meter after"**:
**first a second recording with the cabin closed**, made minutes after on the same save, which `perf.py compare` sets beside these;
**then the game meter times each map's tick**, which the larger rooms of SB-B and [places that sleep](places-that-sleep.md) need too.
**The meter's half is built** (Framework 0.725.0): `rimworld.map.ms` gives each map's own milliseconds while a recording listens, and
`perf.py report` shows them in its section "Each map's own cost" (kit 1.273.0), the cabin named by its vehicle ("cabin of Osprey",
Framework 0.727.0).
The closed recording is the owner's to make, saved first.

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
| 3 | The Osprey's cabin as the first host, orders to open and close | `src/PhobosFramework.Vehicles/Cabins/CabinRooms.cs`, `CompPhobosVehicleCabin.cs` (`closes`), `VehicleCabins.cs`; the guard `src/PhobosFramework/Rooms/PocketSourceGuard.cs`; test row 2574 | **Built, Framework 0.713.0** (below) |
| 4 | Settling up: food spoils by the hours closed (through the shared service since 0.728.0) | The rule: `src/PhobosFramework/Rules/RoomSpoilRule.cs` ([below](#step-4s-rule-food-spoils-by-the-hours-closed-15-dec-2026)); the cabin's settling in `CabinRooms.SetDown` | **Food built** (rule 0.711.0, settling 0.713.0); fuel, charge and stores wait for her sums (SB3) |
| 5 | The round trip, a hundred times, on a copy of the owner's save | `scripts/game-runs.py` | After step 3; starting the game is asked first |
| 6 | The ledger read by `query-save.py checks` | `config/checks.json`: `room-held-count`, `room-closed-no-map` | **Built** (kit 1.264.0, 15 Dec 2026): both rules run, and read no ledger until a host closes a room |

**How step 6 was built** (15 Dec 2026): a check's `select` took only things, and a ledger is saved in `GameComponent_PhobosRooms`.
phobos-modkit 1.264.0 gave `select` a `component` and a `list` (one row for each item of the list, read from inside it, held things
keeping their def, id and stack), and the pin moved here. The two rules: **a closed room holds as many things as `PhobosRoom_HeldCount`
says** it wrote when it closed (RL7), and **a closed room names no `PhobosRoom_OpenMap`** (RL9). Run on the owner's newest save (PG1)
the same day, both found nothing, as they must: no host closes a room yet, so no save holds a ledger. **Their first real reading comes
with step 3.**

**How step 3 was built** (15 Dec 2026, Framework 0.713.0) [A unless marked]:

- **A cabin closes when its Def says `closes`** (the Osprey's does; a deck tent never). Its comp is the host: its one room's key is
  `cabin`, and it lists the ledger among its child holders, so the game counts the people held as the colony's.
- **Close cabin** and **Open cabin** are the Osprey's buttons, each with its own icon (drawn by script,
  `scripts/art/draw_cabin_room_icons.py`). Close cabin is greyed with the first reason closing waits (RL5). **Going in opens a closed
  cabin too**, so the map is only ever a view.
- **An empty cabin on the ground closes into its ledger by itself**, keeping what was left in it, where before it set it down beside
  the aircraft and removed the map.
- **Who counts as aboard**: `VehicleCabins.Occupants` reads the held people while the cabin is closed, so weight, the oxygen line
  and the seats' shared limit follow; the drinking look skips anyone not on a map, so held people stay unchanged.
- **The map beneath** [O: "No map, with guards"]: a cabin's source is cleared when its vehicle leaves a map, and set again where it
  lands. The guard on the storyteller's threat points is `PocketSourceGuard`. **Other mods' reads of the source are not yet read**:
  `query-patches.py` and the code index over the owner's list, before the first release.
- **Food at opening**: each rotting thing is aged by `RoomSpoilRule.RotTicks`, with no hours of power (a cabin has no cooler) and
  the default drift from the cabin's air at closing to the air outside now.
- **The vehicle gone, or no longer the player's**: a closed cabin is emptied where it was, or at home, with a letter (RL10's way),
  from the vehicle's destruction or the cabins' hourly sweep.
- **Seen in play**: `vehicles.cabin-room-closed` (by order, or empty) and `vehicles.cabin-room-opened`, against test row 2574.

## Read before step 3 (15 Dec 2026)

Read with `scripts/query-code.py` in the game's 1.7 build (the `full` corpus) and our `src/`, for SB74's "open under way" and for
who counts as aboard. **Nothing here is seen in play**: [C] is what the code says, [I] what follows from it.

### A pocket map with no map beneath it

- **Making one needs no map beneath** [C: `PocketMapUtility.GeneratePocketMap`]: it only stores the source on the pocket map's world
  object (`PocketMapParent.sourceMap`) and never reads it while the map is made. So SB74's "open under way" can make a room's map in
  flight; the question is what the game does later with the source.
- **The 22 uses of `sourceMap`, by what they mean for us** [C]:

| Use | What it does | For rooms that close |
| --- | --- | --- |
| `StorytellerUtility.DefaultThreatPointsNow` | Puts the source in place of a pocket map, **with no check for none** | **A null source throws here.** The storyteller's own events never aim at a pocket map (its world object has no incident tags: `WorldObject.IncidentTargetTags` is empty and the game's `PocketMap` Def names none), so only a direct call reaches it: another mod's, or one of ours handed a cabin's map |
| `Site.ShouldRemoveMapNow`, `SpaceMapParent.ShouldRemoveMapNow` | A site's map is not removed while anyone on a pocket map whose source it is blocks removal | **Today, an Osprey leaving a site with someone in its open cabin keeps the site's whole map loaded and ticking** until the cabin empties or the Osprey lands elsewhere [I] |
| `Game.DeinitAndRemoveMap` | Destroys a pocket map with its source only where `destroyOnParentMapAbandoned` | Ours is false (`Insides.xml`, the core's since Framework 0.721.0), so a cabin outlives the map it left, **its source pointing at a removed map** until the vehicle lands (`CompPhobosVehicleCabin.PostSpawnSetup`). A save made then holds a reference to a map that is gone, which reads back as none [I], and then the first row applies |
| `WealthWatcher.ForceRecount` | A pocket map's wealth counts to its source's | The cabin's goods count to whichever map it last stood on; with no source, to none [I] |
| `Map.ChildPocketMaps`, `ShipJob_Arrive`, `ShipJob_Wait`, `QuestGen_TransportShip` | Lists, or shuttles' jobs, each checking for none | Nothing |
| The labyrinth, the undercave, the insect lair | Anomaly's and the game's own pocket maps | Nothing |
| Ours: `DispatchTarget.cs:92`, `VehicleCabins.cs:389` | Fall back when there is none | Nothing |

- **The owner's answer, card `rooms-source-under-way` (15 Dec 2026): "No map, with guards"** [O], against the agent's lean of the
  home map. So step 3 **clears a room's source when its vehicle leaves a map**, not only when it lands, and sets it to the map it
  lands on. Nothing beneath is truer, and it keeps no site loaded and no save pointing at a removed map. The guards it needs [A]:
  - **The storyteller's threat points**: a patch on `StorytellerUtility.DefaultThreatPointsNow` that, for a pocket map with no
    source, reads the player's richest home in its place (the colony's wealth is what threat points are for), so a call from any mod
    no longer throws. It is the one use of the source with no check.
  - **Wealth** (`WealthWatcher.ForceRecount`): a room under way counts to no map, so its goods weigh on no home's raids while she
    is away [I: the game's own check for none]. A stated effect, not a guard.
  - **Our own reads** (`DispatchTarget`, `VehicleCabins`): already fall back when there is none.
  - **Other mods' code** may read the source without a check: `scripts/query-patches.py` and the code index are read for every use
    in the owner's list before step 3 ships, and each found is guarded or reported.

### Who counts as aboard

- **Life aboard reads two lists** [C]: Vehicle Framework's seated riders (`vehicle.AllPawnsAboard`: the stereo, reading, treats,
  the chat aboard, weight, the oxygen line), and **the cabin's people, `VehicleCabins.Occupants`**, the people standing on the cabin's
  map. That one list is read in five places: drinking (`LifeAboard.Look`), eating (`VehicleCabins.Feed`), the shared limit of seats
  and cabin (`CabinSharedSeats`), the oxygen line in flight (`CruiseHeight`), and weight (`Powertrain`).
- **A closed room has no map, so that list is empty**: held people would weigh nothing, free their share of the seats and need no
  oxygen [I]. **Step 3 makes `Occupants` read the ledger's held people while the room is closed** [A], in that one place, so all
  five follow. Eating and drinking then find nobody to feed, which is right: held people do not tick, so their hunger and thirst
  wait (settled above). The point settled earlier stands: a vehicle host counts them as aboard, through `Occupants`, with no change
  to Vehicle Framework's riders.

## Step 4's rule: food spoils by the hours closed (15 Dec 2026)

`RoomSpoilRule` (`src/PhobosFramework/Rules/RoomSpoilRule.cs`, tests beside the others), game-free, for settling up at opening:

- **The rate is the game's own** [C: `GenTemperature.RotRateAtTemperature`]: nothing below 0 °C, full speed from 10 °C, a straight
  line between. The game counts rot in ticks at full speed (`CompRottable`), so the rule answers in those: `RotTicks(spell)` is
  added to each rotting thing in the room at opening.
- **While the room's coolers had power, it stayed at the temperature it closed at** [A]. **The powered hours come first**, as power
  fails late rather than early [A, card `rooms-spoil-figures`]. Until her sums (SB3) say how long a plant ran, a host gives what it
  knows: a vehicle's battery and fuel at opening, or nothing [A].
- **Without power, the room drifts to the temperature outside as a first-order lag** (Newton's law of cooling: the gap shrinks by
  the same share each hour), **eight hours to close two thirds of the gap** [A, authored; card `rooms-spoil-figures`]. A real room's
  drift depends on its walls, its contents and the weather's swings, none of which a closed room keeps: a stated simplification.
- **Examples from its tests**: a freezer at −10 °C with power throughout keeps everything; a warm room spoils at full speed, power or
  not; a freezer that lost power after a day of three, in 25 °C weather, spends between 30 and 47 of its 48 unpowered hours rotting
  (it takes hours to pass 0 °C and then 10 °C); a frozen room in frozen weather keeps everything without power.
- **Built in D'thorga Framework 0.711.0; nothing calls it yet.** The host's settling at opening comes after step 3.
