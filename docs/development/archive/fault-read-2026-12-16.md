# Fault-read of the work since 14 Dec (16 Dec 2026)

**Status (16 Dec 2026): fixed, all but two rows.** 93 faults and smaller points found by reading the code, in seven areas, and 2 more found
in the owner's `Player.log`. The owner's card `fr-1216-fixes` answered "All now, the serious ones first", and five agents fixed the areas in
worktrees on K: (the D: checkout's paths were too long for them), each folded into the D: checkout and committed on its own:

| Rows | Versions | Commit |
| --- | --- | --- |
| L1, L2 | Signals and Society 0.502.0 (first written as 0.501.1), Framework 0.735.0 | `7252c7f02` |
| C1 to C11, D1, D3 to D7, D9 | Framework 0.735.0, Signals and Society 0.502.0, Submarines 0.3.0, Vehicles 0.159.1 | `f131dbd41` |
| F1 to F14 | Signals and Society 0.502.0 | `d5935d67d` |
| A1 to A10, A12, A14 | Framework 0.735.0 | `9ebd2af70` |
| B1 to B15, A11 | Framework 0.735.0 | `1cbef3e31` |
| E1 to E15, G1 to G7, G9 to G15 | Signals and Society 0.502.0, Framework 0.735.0 | `b18478252` |

**Not fixed, or fixed only in part:** D8 (a frame's stall when the land changes) waits for a recording with the world map open; D2 and E7
(the land beneath a home, and the passage treaty) are built too, with no toll on top (card `passage-toll`); F8's real footprint waits on the paid pictures, whose request is rewritten for it. **The owner answered every card on 16 Dec 2026**: C1, C8, B15, A13, G5, G8, D2 and E7 are built (Framework 0.736.0, Signals and Society 0.503.0). Every
card is listed under [Cards the fixes raised](#cards-the-fixes-raised), and the answers under [The owner's answers](#the-owners-answers-16-dec-2026).

**What this is.** A read of the gameplay code built from 14 to 16 Dec 2026, in the manner of [the fault-read of 25 Nov](fault-read-2026-11-25.md).
The owner asked for it (16 Dec 2026). It covers 175 commits, from base `49f2e3470` (13 Dec) to `763ad9f51`. In that time D'thorga Framework went from
0.667 to 0.731, Signals and Society (the Radio Framework) from 0.458 to 0.499, and D'thorga Submarines 0.1.0 was made. The work read: rooms that
close, walk-in machines and generator halls, places that rest, the census and settling up, the depth ladder and vessel finding, VLF stations,
factions that plan attacks, territories, treaties and wars, carried RTGs, way-finding, the in-game guide and the colony set-up pages. That is
about 25,000 new lines in 362 files.

**How it was read.** Seven independent readers took one area each. None had seen the work before. Each read our code against the game's code,
Vehicle Framework's and other mods' decompiles (`scripts/query-code.py`), and against the owner's installed Defs (`scripts/query-defs.py`). The
session that ran the read also ran the four tools the owner named:

| Tool | What it found |
| --- | --- |
| `scripts/check-targets.py` | No Harmony target or by-name lookup that no longer matches. Its 4 notes and 47 "type not read" rows are older tie-ins. |
| `phobos_modkit rimworld-def-check` | No findings in 2,964 Defs. |
| `phobos_modkit code repeats` | 737 families in the whole repository. Thirteen drifted near-copies touch this work. Four of them hide real faults: A9, E8, F12 and F13. |
| `scripts/perf.py savings` | Read on the owner's recording of 16 Dec 2026 (`20261216-022713`). D'thorga's mods take 2.41 ms a tick, 10.4% of ticking. The rows for this work are under [What it costs](#what-it-costs). |

The owner's `Player.log` of 16 Dec 2026 (save PG2, 404 mods) was read with `scripts/triage-log.py`. Two of its errors are ours and new: L1 and
L2. Its other errors point at other mods (Enhanced Ideology, Vanilla Ideology Expanded, Vehicle Framework's faction relations, Search and
Destroy, Dubs Mint Menus' bill presets).

**How sure.** All of this is read from the code; **none of it was seen in the game.** "Checked" means the reader confirmed both sides: our code
and the game's or the other mod's code it relies on. "Likely" and "possible" are the readers' own confidence. **[confirmed]** means the session
that ran the read went back over our side of the finding itself. Paths are under `src/` unless they start with `mods/`. Line numbers are at
commit `763ad9f51`.

**Other sessions are building in these files** (the owner, 16 Dec 2026: "do not fix code yet"). Area A is close to the room-bridges work
(Framework 0.732 to 0.733), and area C is close to the submarine plant work (Framework 0.734, Submarines 0.2.0).

## Read this first

- **The colony newspaper's Defs are most likely all null, since 13 Dec (L1)** [confirmed]. The `[DefOf]` attribute sits on the wrong class.
  Printing a copy, filing old ones, stencils, the "in the paper" thoughts and the page-turn sound would each meet a null Def. The 26 start-up
  errors "System.String is not a Def" in today's log come from the same misplaced attribute.
- **The radio net costs 0.52 ms on every tick (F1)** [confirmed], 2.2% of all ticking, and more on every map with radios. Since Radio 0.481.0 its
  link cache almost never hits in a living colony, so its 0.5 ms budget has become a fixed cost. **Performance is the radio's first concern.**
- **Reopening a closed cabin can fail part-way (A1)** [confirmed]. After that the cabin can never be set down again, and its walls and goods
  later come back piled at the map's centre. It happens whenever anything in the cabin carried a designation (haul, deconstruct, uninstall and so on).
- **Game over while the whole crew sits in a closed cabin (A2).** The game does not count people held in our room ledger.
- **Two breaches of the rule that the storyteller's choices stand.** A planned raid's new lord drops the raid's sapper, breach and flee flags
  (E2) [confirmed]. A radio look-ahead marks a plan "struck" and is never undone (D1), so a raid can be named for the wrong faction's town.
- **Hunger "stops short of death" only on paper (B1)** [confirmed]. People wake at 0.99 malnutrition with an empty stomach and die about half an
  hour later.
- **A submarine can never sail into pack ice (C1).** Vehicle Framework treats sea ice as impassable, so "trapped under ice" can only happen on
  the first row of ice tiles.
- **A VLF letter is never heard at a home with its own VLF station (F4)**, and **an air zone cannot be lifted** once its station loses the
  guard band (F5).
- **Turning off "Walk-in cabins" traps everyone inside a closed cabin (A3).**
- **A stopped generator hall keeps heating its room at full (A4)**, so an overheated hall can never cool down.
- **The D'thorga Guide's F1 key clashes with the game's own Work tab (L2).**

## What it costs

The rows of the owner's recording that this work touches, largest first. Figures are milliseconds a tick on the owner's PC, a best case.

| Finding | Starts at | ms a tick | What it is |
| --- | --- | --- | --- |
| F1, F2, F3 | `RadioNet.MapComponentTick` and `RadioNet.Recompute` | 0.521 + 0.109 | The net works to its budget every tick; the fingerprints are worked out per pair |
| E1 | `ClientTakesBeatenTown.Prefix` | 0.065 | A game component looked up for every settlement's tick, before the cheap test |
| C2 | `CompPhobosVehicleSystems.CompTickRare` (10% in `Submersibles.CompOf`) | about 0.005 of 0.047 | Every vehicle looks for a submarine comp; a miss walks the whole list |
| G1 | `WorkGiver_PhobosStudyBooks.ShouldSkip` | 0.029 | Four whole-map scans to list the books on shelves |
| G13 | `JobDriver_PhobosStudyBook.Read` | 0.028 | The room's reading bonus, every tick for every reader |
| A7 | `CompPhobosVehicleCabin.GetChildHolders` | small | A string built every time the game counts a map's people |

Not costs after all: territory's `GameComponentUpdate` does two field checks a frame and works only once an hour (0.000 ms). The kit window's
cost is the radio's map painting, held to 2 ms a frame by design.

## A. Rooms that close, walk-in machines, generator halls

| # | What you'd see | Why | Where | The fix | How sure |
| --- | --- | --- | --- | --- | --- |
| A1 | Reopening a closed cabin throws: floors come back but no walls, fixtures or people. Afterwards "Open cabin" says it opened and sets nothing down. The next close of the empty cabin wipes the saved places, so the walls and goods come back piled at the map's centre | `WriteLayers` saves everything `AllDesignationsAt(cell)` returns as a cell mark. That list also includes designations on things standing in the cell. Setting one down as `new Designation(cell, def)` for a thing-type designation makes the game's `IndexDesignation` throw. `Open` has `try/finally` but no `catch`, and has already marked the cabin open | `PhobosFramework/Rooms/RoomLedgers.cs:181-182, 353-359`; `PhobosFramework.Vehicles/Cabins/VehicleCabins.cs:111, 127-128` | Save only designations whose `def.targetType` is `Cell`; skip any other when setting down. Set the ledger down inside a `catch` that closes the map again and leaves the ledger closed | checked [confirmed] |
| A2 | "Game over" while every colonist sits in a closed cabin and nobody is in a seat (the Osprey parked at home with all aboard its cabin) | `GameEnder.CheckOrUpdateGameOver` counts spawned colonists, eject-able pods, caravans and transporters. Vehicle Framework adds its seats. Nobody counts our ledger's people, so the changelog's "still count as aboard" fails | `PhobosFramework/Rooms/RoomLedgers.cs:99-143` (no patch exists) | A postfix on `CheckOrUpdateGameOver` that cancels the ending while a ledger holds a live free colonist, as Vehicle Framework does for seats | likely |
| A3 | With the "Walk-in cabins" setting off, people in a closed cabin are stuck until it is turned back on | The Open button and going in both sit behind `VehicleCabins.Enabled`. The older rule that carrying out still works with the setting off has no equivalent for a closed room | `PhobosFramework.Vehicles/Cabins/CabinRooms.cs:29, 168`; `VehicleCabins.cs:30` | Always offer Open for a closed ledger, whatever the setting; gate only going in | checked |
| A4 | A stopped generator hall (failed bearings, overheated, stalled) keeps heating its room at full while giving no power. An overheated hall never cools. A lightly loaded hall heats at full though it burns three tenths | The Defs use the game's `CompHeatPusherPowered`, which asks only for `PowerOn`, fuel, no breakdown and the switch. A `CompPowerPlant` keeps `PowerOn` at zero output | `mods/PhobosFramework/Common/Defs/Phobos/Framework/GeneratorHall.xml` (both halls' heat pushers); `PhobosFramework/Machines/CompPhobosMachine.Generator.cs:31, 96` | A heat pusher of our own that also needs the hall generating, and scales its heat by the output share | checked |
| A5 | While builders are locked out, the hall's power switch shows On though it is off. If the player clicks it to Off, the last builder out switches it on anyway | `SetSwitch` writes only `CompFlickable.SwitchIsOn`. The game's button shows, and the player's click changes, `wantSwitchOn` | `PhobosFramework/Insides/WalkIn.cs:100-103, 356-365`; `WalkInRule.ShouldSwitchBackOn` | Set `wantSwitchOn` with the switch, and skip switching back on when the player has since asked for off | checked |
| A6 | Goods "still held" after a cabin opened (those that did not fit) are lost if the vehicle is destroyed or abandoned while the cabin is open | Setting ashore and the orphan sweep act only on closed ledgers | `PhobosFramework.Vehicles/Cabins/CabinRooms.cs:119, 133`; `PhobosFramework/Rooms/GameComponent_PhobosRooms.cs:127, 135` | Set ashore any ledger that still holds something, open or closed; forget empty open ledgers | checked |
| A7 | A small cost each time the game counts a map's people, on any map with a closing cabin | The game visits our cabin comp as a thing holder on every `MapPawns.AllPawnsUnspawned` call. `AppendRooms` builds the host's load ID (a string) and an iterator each time. `Occupants` makes a new list from Vehicle Framework's seat check | `PhobosFramework/Rooms/GameComponent_PhobosRooms.cs:44-48, 83-87`; `CabinRooms.cs:35-46`; `VehicleCabins.cs:54-59` | Keep the host ID once (not saved), return at once when no ledger holds anything, and return a shared empty list | checked |
| A8 | A hall stays switched off and marked locked out after its team is evacuated (the hall moved, destroyed, or its inside swept) | `Evacuate` and the sweep never switch back on, and `LockedOut` is saved | `PhobosFramework/Insides/WalkIn.cs:382-387, 413-423` | Switch back on, or clear `LockedOut`, in both | checked |
| A9 | A full closed cabin opens for nothing: the colonist is refused, but the room was already set down | The cabin's job opens before it checks for room. The walk-in's job, a drifted copy, checks first | `PhobosFramework.Vehicles/Cabins/CabinJobs.cs:39-51` against `PhobosFramework/Insides/WalkInJobs.cs:40-46` | Check before opening, as the walk-in does | checked |
| A10 | When a close fails, a thing that could not go into the ledger vanishes | It is despawned before `TryAdd`. The failure path puts back only what the ledger holds | `PhobosFramework/Rooms/RoomLedgers.cs:115-118, 128-134` | Keep the despawned things in a list and put them back from it | checked; rare |
| A11 | Food in people's packs or in containers comes out of a closed cabin fresh. Nothing ages when a room is set ashore | Spoiling reads only the loose, spawned things; `SetAshore` never spoils | `PhobosFramework.Vehicles/Cabins/CabinRooms.cs:106`; `PhobosFramework/Settling/SettleUp.cs:66-77` | Spoil through everything held, people's packs included, and in `SetAshore` too | checked |
| A12 | Things built inside a walk-in machine (a shelf, a lamp) are lost when it empties; so is a leftover item with nowhere free beside the machine | `SetDownLeftovers` moves items only, and ignores a failed `TryPlaceThing` after `DeSpawn` | `PhobosFramework/Insides/InsidePassage.cs:55-62` | Minify buildings and set them down; on a failed placing try near, then keep it and tell the player | checked |
| A13 | Loose generators give a radiation dose to those seated, not to those in the cabin | `DoseAboard` loops over the seats only | `PhobosFramework.Vehicles/Service/CarriedGenerators.cs:76-83` | A design question: does "aboard" include the cabin here? | possible |
| A14 | A small cost every tick for each colonist working inside a hall | The repair job finds its machine through a LINQ search every tick; the work giver builds missing-part lists on every pass | `PhobosFramework/Insides/WalkInJobs.cs:102, 120, 130, 139, 182-193`; `WalkIn.cs:219-227` | Keep the machine on the job driver; a plain loop | checked; small |

## B. Places that rest, the census, settling up

The owner's two answered cards for this record wait for the places-that-sleep session (settle-hunger-kills: "Count foraging too";
settle-indoor-air: "Air holds now"). B1 bears on the first.

| # | What you'd see | Why | Where | The fix | How sure |
| --- | --- | --- | --- | --- | --- |
| B1 | A place wakes after its food ran out; the "went hungry" letter comes, then the people and animals it names die of malnutrition about half an hour later | The cap is lethal minus 0.01 (0.99), and the food need is left at 0. The game's malnutrition then rises about 0.001 every 150 ticks, so death follows within 1,100 to 1,650 ticks. Past 0.8 they cannot even walk to food | `PhobosFramework/Settling/SettleUp.cs:221, 226`; `PhobosFramework/Rules/SettleUpRule.cs:231-234` | Cap well short of death, at the start of the "extreme" stage or a day short at the pawn's own rate, and leave a little food in the need | checked [confirmed] |
| B2 | Kibble feeds people by the sums, and animals that live on it go hungry. Raw meat counts for people only, so carnivores starve beside a full freezer. Every animal is fed hay, whatever it eats | `Census.FoodKind` sorts by "humans can eat it and it is better than desperate". Kibble and raw meat pass. The animals' pool takes no notice of each animal's diet | `PhobosFramework/Settling/Census.cs:85-92`; `SettleUp.cs:248-283` | Sort food by who can eat it: match the food's type against each eater's `RaceProps.foodType`, with kibble as feed first | likely |
| B3 | Fertilised eggs rot while a place rests, though the game never lets them rot while they can hatch. Food in another mod's fridge spoils at the room's air | Rot is added to every `CompRottable` without asking `Active`, and at the room's temperature rather than the thing's own | `SettleUp.cs:66-77, 358-375` | Skip rot that is not active; use the thing's `AmbientTemperature` | checked |
| B4 | After a rest every tree, and every outdoor crop in a planter, has lost growth. Grazers never go short, because the forest counts as pasture | The pasture filter keeps every plant the game calls ingestible now, and the game says yes for every tree. Grazers cannot eat trees. The pictures are not redrawn | `SettleUp.cs:258-271` | Keep only plants in the grazers' diet, outside planters; mark the map's drawing changed | checked |
| B5 | Possible odd faults when something arrives at a resting place: food destroyed or a letter sent while a pawn is half spawned | Waking settles the sums from inside the game's `RegisterThing` (during `SpawnSetup`) and from inside an incident's start | `PhobosFramework/Places/PlaceRestPatches.cs:93-98, 106-110`; `PlaceRest.cs:211` | Put the things back at once, but settle at the next game-component tick | likely |
| B6 | With a Custom Base Framework build whose rest type is missing or renamed, our code rests its dungeon levels and skips their ticks | `OtherModsRest.Owns` treats "type not found" as "not that mod's map" | `PhobosFramework/Places/OtherModsRest.cs:25-50` | When the mod is active but its type is missing, leave all its pocket maps alone and warn once | checked (our side) |
| B7 | Under a world-wide condition (a scenario's toxic fallout), people outdoors at a resting place build up toxins that never wear off, and can die unseen | World conditions still act on every map through `AffectedMaps`, while the pawns' own ticks are frozen | `PhobosFramework/Places/PlaceRestPatches.cs` (no guard) | Wake a resting map when a harmful world condition begins, or skip resting maps in its map pass | likely |
| B8 | The rest order says "food for N days", but people go hungry sooner | The census counts forbidden stores; the sums leave them out | `PhobosFramework/Settling/Census.cs:35`; `SettleUp.cs:185-189` | One shared test of what is an edible store | checked |
| B9 | After a long rest, wild grass dies off together soon after waking, and nothing replaces it | Every plant ages by the whole rest; wild spreading is still waiting | `SettleUp.cs:162` | Age wild plants no further than their lifespan less a margin, until spreading exists | possible |
| B10 | A red error at every rest if one of the four optional tie-in targets has changed | A failed switched patch is tried, and logged, again at every rest | `PhobosFramework/Patching/SwitchedPatch.cs:65-69`; `PlaceRestPatches.cs:51-57` | Remember the failure and warn once | checked |
| B11 | Nothing visible: going to the main menu with places resting keeps the old maps in memory, and our patches in, until the next game | `WakeAll` is never called; clearing waits for a new or loaded game | `PhobosFramework/Places/PlaceRest.cs:264-267, 283-287` | Clear from a game-end hook, or remove `WakeAll` | checked |
| B12 | Selecting a place writes its "last visited" hour | The button's refusal reads `TicksUnvisited`, which stores a value: screen code changing the record | `PhobosFramework/Places/GameComponent_PhobosPlaces.cs:80-89`; `PlaceButtons.cs:58` | Make it read-only; note first sight in the hourly look | checked |
| B13 | Aircraft on their way do not stop a place resting, against the record's "no transport, pods or vehicle on their way" | Only transporters and moving caravans are counted | `PhobosFramework/Places/PlaceRest.cs:87-95` | Count Vehicle Framework's flights by name, or change the record's words | likely |
| B14 | PS7 says sleep is settled from the hours passed; nothing settles it (the changelog does not claim it) | No rest line in the sums | `PhobosFramework/Rules/SettleUpRule.cs:11-38`; `docs/development/places-that-sleep.md` PS7 | Add the line, or list sleep as waiting | checked |
| B15 | An empty vehicle cabin's pocket map may rest by itself while its vehicle carries on outside | The hourly look rests any map without the player's people; only Custom Base Framework levels are left out | `PhobosFramework/Places/GameComponent_PhobosPlaces.cs:115-126` | Let each pocket map's host say whether it may rest; then, on the owner's answer to `places-pocket-rest`, only the kinds on a list read and confirmed (`PocketRest.xml`; [places that sleep](../world/places-that-sleep.md#pocket-maps-that-rest-by-themselves)) | possible |

## C. The submarine and finding vessels at sea

| # | What you'd see | Why | Where | The fix | How sure |
| --- | --- | --- | --- | --- | --- |
| C1 | "Trapped under sea ice" can only happen on the first row of ice tiles beside open sea: a submarine caravan never sails into the pack | Vehicle Framework's world path grid gives sea ice 1000 (impassable), allowing it only beside an ocean tile. The owner's patched sea vehicles carry costs for ocean and lake only, and none of our mods adds sea ice | `PhobosFramework.Vehicles/Systems/CompPhobosSubmersible.cs:802, 808-813`; `mods/PhobosSubmarines/Common/Defs/Phobos/Submarines/MeasuringHull.xml:15` | Give diving hulls a sea-ice cost in `customBiomeCosts`; say in the record that Vehicle Framework plans a route without knowing a boat is dived | checked |
| C2 | Every vehicle in every game pays for the submarine lookup; since 0.731.0 every moving vehicle pays it each tick | `Submersibles.CompOf` uses Vehicle Framework's `GetCachedComp`, a list search that walks the whole list on a miss. Callers: every rare tick, the speed-cap postfix on each step, caravan speed, the storyteller's target tags (LINQ for every vehicle caravan), sea finding | `PhobosFramework.Vehicles/Service/Submersibles.cs:48, 68-73`; `Systems/CompPhobosVehicleSystems.cs:3157`; `Service/Patches.cs:175, 419`; `Service/SubmersiblePatches.cs:111`; `Service/SeaFindingHosts.cs:44, 61, 63` | Ask the hidden set at line 3157; a set of the Defs that carry the comp, checked first; a loop with no allocation in `CaravanHidden` | checked; measured |
| C3 | A coastal colony never sees a coaster by eye, only by radar, AIS, radio or sonar, though the changelog says "from your coast" | The eye's horizon from 10 m is about 25 km. A neighbouring tile is about 30 km away, and a ship at sea is never on a home's tile | `PhobosRadio/Services/LivingGround/GameComponent_PhobosSeaTraffic.cs:151-152`; `PhobosFramework/Sea/SeaFinding.cs:55, 86, 132`; `PhobosFramework/Rules/FindingRule.cs:266` | Measure from the coast's edge, or give the lookout a height; then reword the changelog | likely |
| C4 | A hull with a two-rung depth ladder has no Dive button on a map (it waits for the first hull with a ladder) | The dive toggle sits in the `else` of the speed button | `CompPhobosSubmersible.cs:874-880` | Yield each button under its own test | checked; latent |
| C5 | Sea finding keeps another game's ice, bearings and fixes in memory after a load | Three static caches are never reset per game | `PhobosFramework/Sea/SeaFinding.cs:75-77, 109-111, 122-123, 212-213, 278` | Reset them per game, as `ShipAis` does | checked |
| C6 | The hidden-hull set keeps the last game's map in memory after loading one with no submarine (from before 14 Dec) | Cleared only by `SetHidden` | `PhobosFramework.Vehicles/Service/Submersibles.cs:28-46` | Clear it per game | checked |
| C7 | With "Boats can be trapped under ice" off, a hull still reports "broke through the ice" and makes a loud moment | `Arrive` reads the ice directly instead of through the setting | `CompPhobosSubmersible.cs:624` against `:802` | Read `IceOverhead` there too | checked |
| C8 | A hull with a depth ladder can never dive on an inland map, perhaps not on a shallow coast either | A map's floor is its shallowest neighbouring sea, or 30 m; the first rung needs 38 m | `CompPhobosSubmersible.cs:201`; `PhobosFramework/Sea/PhobosDepthLadderDef.cs:81, 85-98` | Use the deepest neighbouring sea, or allow the shallow rungs; write the inland rule into the record | possible |
| C9 | Sonar bearing lines run past the round scope onto the window | Lines are drawn twice the radius long with no clipping | `PhobosRadio/UI/Dialog_RadarScope.cs:249` | Cut each line at the scope's circle | likely |
| C10 | Small costs for a large hull: each frame it is selected, each rare tick while dived, and each frame the speed slider is open | Up to 810 terrain reads through LINQ; the slider's text walks every world object | `CompPhobosSubmersible.cs:193-215, 274-281, 834-838`; `Submersibles.cs:179-181` | Keep "deep enough here" for a rare tick; keep the slider's figure per value | possible; low |
| C11 | A boat trapped under ice whose crew is overcome gets the once-only "lost with all hands" letter, then surfaces by itself when the ice thaws | "Lost" now counts being held under the ice | `CompPhobosSubmersible.cs:252, 560-572, 819` | Use stay-down alone for the letter, or give "trapped" its own words | possible |

## D. The Framework's factions and world

| # | What you'd see | Why | Where | The fix | How sure |
| --- | --- | --- | --- | --- | --- |
| D1 | A raid says it came from a town of another faction than the one attacking: wrong bearing, wrong town, losses booked to that town. Or a ripe plan is used up by a raid that never came, or came from someone else | The radio's look-ahead picks the raid's faction early, and asking for the raid's home marks a plan "struck" and links it to the raid. `RaidChoices.PutBack` puts the faction back but never the plan. Later `CallOn` hands back the linked plan with no faction check. **Breaks "a look ahead puts back what it chose"** | `PhobosFramework/Operations/AttackPlans.cs:207, 218-219`; `PhobosFramework/WorldMap/RaidHomes.cs:38-41, 59-62`; `PhobosFramework/Incidents/RaidChoices.cs:36-46`; caller `PhobosRadio/Services/RadarWarning.cs:45, 54, 61` | Mark a plan struck only when the raid really runs; check the faction in `CallOn`; the put-back forgets the link | checked |
| D2 | The "land" cause never names a home or an outpost, though the changelog promises "a home of yours on their land" | Every home is itself a territory seed, and a seed always holds its own tile | `PhobosFramework/Operations/FrameworkReasons.cs:84`; `WorldMap/Territory.cs:150, 158, 161-170`; `Rules/TerritoryRule.cs:231-236, 372-377` | Record, for each tile the colony holds, the best other faction that reached it, and ask that | checked |
| D3 | A pirate raid for a prize always ends "not known" on the town's pane and in the wars window | Groups join a raid's account only through `ColonyHarms.Made`, which first returns for factions with no goodwill | `PhobosFramework/WorldMap/ColonyHarms.cs:33-36`; `Operations/RaidAccounts.cs:208-216, 300-312, 342-351` | Join the account before the wrongs filter | checked |
| D4 | A planned raid held back by a warning, then saved and loaded, comes as an ordinary raid: no plan line, and Signals and Society's aim at the stores is lost | The plan's link is keyed by the raid's `IncidentParms` and never saved; a load makes new parms, and the release puts back only the home | `PhobosFramework/Operations/AttackPlans.cs:123, 251`; `Incidents/RaidHolds.cs:150-158, 170-175` | Save the plan's id on the held raid and put the link back on release | checked |
| D5 | Nothing visible: the previous world stays in memory through the next load | A static reference to the last `World` and `Game` | `PhobosFramework/WorldMap/Territory.cs:187, 191, 369-381` | Keep a stamp or a weak reference | likely |
| D6 | A won war whose held town was later destroyed is never forgotten | The prune keeps any war with a held town | `PhobosFramework/WorldMap/WorldWars.cs:492, 622-623`; `PhobosRadio/Services/WorldWar/WorldWarKeeper.cs:117-122, 355-363` | Drop held towns that no longer exist | likely |
| D7 | Nothing visible: what the colony knew of plans whose faction is gone stays in the save | Load removes those plans without telling the knowledge kit | `PhobosFramework/Operations/RaidAccounts.cs:186-188`; `PlanKnowledge.cs:46, 140` | Forget those facts at the first day's pass | checked; minor |
| D8 | With the world map open, a frame stalls whenever the land changes | The game builds a world layer's whole mesh in one frame | `PhobosFramework/WorldMap/TerritoryView.cs:93, 95-121, 183-207` | Record first; then build the mesh on the worker, or keep each tile's corners | possible |
| D9 | A small cost each frame a town is selected | The operations component is looked up on every call | `PhobosFramework/Operations/RaidAccounts.cs:159, 335, 403`; `AttackPlans.cs:206` | Keep it, as `GameComponent_PhobosWars.Current` does | checked; low |

## E. Signals and Society: wars, peace, diplomacy, client states

| # | What you'd see | Why | Where | The fix | How sure |
| --- | --- | --- | --- | --- | --- |
| E1 | A steady cost every tick in every save with client states on | The prefix runs for every settlement's defeat check. It looks up the clients component (a scan of every game component) before testing whether the town has a map, which almost none has | `PhobosRadio/Services/ClientStates/ClientStates.Service.cs:56, 597, 917`; `ClientStates/ClientStates.cs:307` | Test the town's map and faction first; keep the clients, war-engine and diplomacy components as `GameComponent_PhobosWars.Current` does | checked; measured |
| E2 | A sapper, breach or smart raid that is a planned raid for food or a prize walks to the stores and then fights as a plain assault: no sapping, no breaching, and it may flee or kidnap where it could not. **The raid's kind changes**, against the storyteller rule | `StoreAim.AfterRaid` replaces each assault lord with ours, whose fight is a `new LordJob_AssaultColony(faction)` with default arguments. The game's raid strategies set those arguments | `PhobosRadio/Services/RaidAims.cs:89-96, 132`; the same copy in `JammerHunters.cs:265` (8 Dec) | Copy the old lord's flags into ours, or leave sapper and breach lords alone | checked [confirmed] |
| E3 | The trade window costs a little more each frame | The price postfix walks the pacts for every row, several times a frame | `PhobosRadio/Services/Diplomacy/Treaties.cs:348-356, 363-368` | Keep the answer per trader | likely |
| E4 | A small cost every frame while the peace letter "towns that wait on your word" stands (it cannot be dismissed) | The letter stack asks whether it is still open every frame, and the answer walks every settlement with LINQ. The beaten-town letter scans a map's pawns every frame (from 12 Dec) | `PhobosRadio/Services/WorldWar/WorldWarKeeper.cs:354-363, 568`; `PhobosFramework/Kit/ChoiceLetter_PhobosOffer.cs:26, 52`; `ClientStates.Service.cs:627` | A cheap test that stops at the first town; or the answer kept per tick | checked |
| E5 | A client too disloyal to go to war shows "X will not go to war with X: they stand on your side" on its greyed button | The button passes the client itself as the foe, so the own-side test answers first | `PhobosRadio/UI/ClientStatesUI.cs:498-500`; `PhobosRadio/Services/WorldWar/ClientWars.cs:167-169` | Its own loyalty refusal | checked |
| E6 | A no-war treaty with a hostile faction whose goodwill a quest holds is signed, announced, then lapses within the hour | It is signed whether or not the goodwill change succeeded | `PhobosRadio/Services/Diplomacy/Treaties.cs:81-95, 225-227, 299-301` | Refuse when `CanChangeGoodwillFor` says no, with a reason | likely |
| E7 | The greyed Passage treaty says "Factions hold no land of their own yet"; since the territories they do | Text written before territories | `mods/PhobosRadioFramework/Common/Defs/Treaties.xml` (Passage) | New words, or build it: a question for the owner | checked |
| E8 | A town's net heard only faintly still tells who gathers and where | A drifted copy of `TownLossNews.Tell` that lost its "made out or faint" split | `PhobosRadio/Services/PlanSigns.cs:58-62` against `TownLossNews.cs:80-94` | Tell the sender only when made out, or record it as a choice | possible |
| E9 | Pressing Declare, Ask for peace or Propose twice before the colonist reaches the desk sends two errands | A word sent by desk is not in the list of words on the way | `PhobosRadio/Services/WorldWar/ColonyWars.cs:516-517, 536-537`; `Diplomacy/Treaties.cs:93, 165-167` | Keep desk words in the same list until delivered or interrupted | likely |
| E10 | The 0.475.3 entry promises war "on a faction already hostile to it, such as raiders", but pirates are refused | Permanent enemies are left out | `PhobosRadio/Services/WorldWar/ColonyWars.cs:79`; `mods/PhobosRadioFramework/CHANGELOG.md:457` | Reword after the entry's opening: "hostile to it but able to make peace" | possible |
| E11 | Nothing visible: a finished game's raid parameters, with its map, can stay in memory | A static `pending` cleared only by the same raid | `PhobosRadio/Services/RaidAims.cs:66, 78, 85-86` | Clear it at every `AfterRaid` and per game | likely |
| E12 | Removing Signals and Society during a raid for the stores leaves raiders with no lord and errors on load | Our lord class is saved with the map | `PhobosRadio/Services/RaidAims.cs:109-147` | Say so in the removal advice | likely |
| E13 | A summary says something the code does not do | Trust's summary says once a quadrum; it is daily | `PhobosRadio/Services/Diplomacy/Trust.cs:20, 73` | Fix the summary | checked |
| E14 | Ordering by caravan from a modded faction with no caravan trader kinds can make an order with no kind | A null hidden by `!` | `PhobosRadio/Services/TownGoods.cs:297-299` | Refuse that way, with a reason | possible |
| E15 | Winning a colony war makes stock appear at the foe's shop towns out of turn | Reading `StockListForReading` makes the stock | `PhobosRadio/Services/WorldWar/ColonyWars.cs:415-416, 429` | Read only stock that already exists | possible |

## F. The radio's own machinery: the net, VLF, air zones, masts

| # | What you'd see | Why | Where | The fix | How sure |
| --- | --- | --- | --- | --- | --- |
| F1 | **0.521 ms a tick** (2.2% of ticking) in `RadioNet.Refresh`, and 0.109 more in `Recompute`, wherever a colony has radios; more again for each map. About a third of D'thorga's ticking | Since Radio 0.481.0 a link is kept while its print is unchanged. The print holds the map's coverage change count and noise signature, which change with any wall, frame, roof or machine anywhere, and a colonist's cell, which changes as they walk. So almost every link is queued every round, and `Refresh` works until its 0.5 ms budget is spent, every tick. **The budget has become the cost** | `PhobosRadio/Services/RadioNet.cs:191-218, 225-249, 626`; `mods/PhobosRadioFramework/Common/Defs/Radio/Rules.xml:177-178` | Invalidate a link only by changes on its path (or by region), not the whole map; re-work a walker's link only after a few cells or near a band edge; make the budget a ceiling per second across all maps; count the queue left at a round's end so a recording shows the demand | checked [confirmed]; measured |
| F2 | Some radios' links, bars and "in touch" state stay wrong far longer than the promised couple of seconds | The queue is rebuilt in the same order each round and served from its head, so its tail is never reached while demand is over budget. Kept links are keyed by an antenna's index | `RadioNet.cs:225-249, 610-613, 663-664` | Serve the oldest first; key by the antenna thing | likely |
| F3 | Part of F1: fingerprints are a quarter of `Recompute` | Each end's fingerprint is worked out once per pair, and its loop over bands boxes an enumerator | `RadioNet.cs:228`; `PhobosRadio/Services/RadioEndpoint.cs:141-170` | Once per end per round; a loop by index | checked |
| F4 | A VLF letter to a home that has its own VLF station is never heard; all three sends go out | The timetable chooses the listener's own station (distance 0, the best margin); delivery refuses a listener on the sending station's map | `PhobosRadio/Services/Vlf/VlfTimetable.cs:182-185, 195-219` | One helper both use, leaving out the listener's own map | checked |
| F5 | Once declared, a home's air zone cannot be lifted if its station no longer works a guard band; the batteries keep firing at flights judged silent, neutrals included | The window and its button use the "may declare" test for lifting too | `PhobosRadio/UI/Window_PhobosAirZone.cs:57, 70`; `PhobosRadio/Services/AirZones.cs:156, 228` | Test only when declaring; optionally lapse a zone with no guard-band station, with a message | checked |
| F6 | A call from a networked desktop shows "busy, no channel" while another station on its network has room | The desktop's station is chosen during `Recompute`, just after the channel ledger was emptied, so every station seems to have room and the first is always taken | `RadioNet.cs:413-418, 1019-1024`; `PhobosRadio/Services/NetworkDesks.cs:49-58` | Choose after the channels are served, or read last round's ledger | checked |
| F7 | A Morse item keyed by hand can go out twice in an hour; with two Morse items due at one station, one keyer's call comes to nothing though the message says one was called | The late hand job does not check whether the tape already went; one keyer is called per item | `PhobosRadio/Services/Vlf/VlfTimetable.cs:141-150, 155-164`; `Vlf/VlfKey.cs:24-50`; `PhobosRadio/Work/VlfKeyJob.cs:41-46` | Deliver by hand only while the call is current; one keyer per station per hour | possible |
| F8 | The VLF station (2×2, drawn 8×16) and the great station (4×4, drawn 12×24) have aerials that take no cells: colonists walk through the towers and walls go up under them; a station built indoors still radiates in full; the rotate button changes nothing | Only the hut is the footprint, and nothing checks the aerial's cells or the sky | `mods/PhobosRadioFramework/Common/Defs/ThingDefs/Vlf.xml:96-111, 189-204`; `PhobosRadio/Comps/CompVlfStation.cs:63` | Give the aerial real cells, or an aerial field the comp checks is open and unbuilt, with an off-air reason; not rotatable until a turned picture exists | checked |
| F9 | The VLF send window says "Ready" with every station off the air, and its reach lines are this station's though another may send | The refusal never asks whether any station is on the air | `PhobosRadio/Services/Vlf/VlfTimetable.cs:90-98`; `PhobosRadio/UI/Dialog_VlfSend.cs:68-70, 84-107` | A caution line with the off-air reason; show the station and mode the timetable would choose | checked |
| F10 | A small cost on every radar look with a zone declared | The zone tests run before the "already handled" test | `PhobosRadio/Services/AirZones.cs:244-253, 270-275` | Test handled first; keep the lists per look | checked; small |
| F11 | A small cost each frame the air zone window is open | A translated tip built for every row every frame; lists rebuilt every frame | `PhobosRadio/UI/Window_PhobosAirZone.cs:73, 80, 136, 151, 171` | A `TipSignal` built when asked; rebuild on a version change | checked |
| F12 | Nothing yet; drift waiting to happen | Three copies of "fit X at a mast" (beacon, weather station, cavity combiner) and two of the best-of-ends loop | `RadioNet.cs:635-658`; `MastBeacons.cs:64-87`; `MastGenerators.cs:93-114`; `SecondRelayRadios.cs` | One helper for each | checked |
| F13 | For up to an hour after generators are left at or taken from a mast with a beacon, a caravan can be lost, or sure of its way, against the beacon's real state | The beacons' hour-long cache is emptied only when a beacon is fitted | `PhobosRadio/Services/MastBeacons.cs:29-37, 84`; `RelayNodes.cs` (`GeneratorsChanged`) | Empty it when generators change | checked; low |
| F14 | Text only | Comments say "at most four hops"; the code allows eight | `PhobosRadio/Physics/LinkDelay.cs:10`; `PhobosRadio/Services/RoundTrips.cs:16, 34` | Make them agree | checked |

## G. The guide, set-up, way-finding, carried RTGs, study, skies

| # | What you'd see | Why | Where | The fix | How sure |
| --- | --- | --- | --- | --- | --- |
| G1 | A slow tick in any colony with books: 0.029 ms in the study giver's `ShouldSkip`. Shelved books are tried four times over on each work scan | The list is rebuilt by asking for books once per studied Def; each ask scans the whole map for bookcases, and returns every shelf book unfiltered | `PhobosFramework/Items/StudyAtWork.cs:104-108, 179`; `PhobosFramework/Items/BookHolders.cs:190-191` | One scan per rebuild, of the bookcase Defs gathered at start-up; filter by the studied Defs and de-duplicate | checked; measured |
| G2 | A caravan on foot shows an arrival time without the night slow-down, then arrives late (the 0.715.0 entry says its arrival time counts it) | Only the overload the step uses is patched; the game's arrival estimate calls another overload | `PhobosFramework/WorldMap/WayFinding.cs:193-205` | Patch the other overload too, or correct the entry | checked |
| G3 | A convoy's "felt its way" logbook line is written only if someone has the convoy selected, dated when the pane was looked at | The saved logbook is written from an inspect-string postfix; a static per-convoy dictionary is never reset | `PhobosFramework.Vehicles/Camp/WayFindingConvoys.cs:42-64` | Write it from the step itself, once a night per convoy | checked |
| G4 | Answers picked on the new colony's D'thorga page stay in force after backing out to the main menu, and are written to disk by the next settings save | Answers apply live and are put back only when a colony starts or a save loads | `PhobosFramework/Setup/Page_PhobosColonySetup.cs:76-121`; `Setup/GameComponent_PhobosColonySetup.cs` | Put back when the page's steps are abandoned, or apply only when the colony starts | likely |
| G5 | Reading a lesson as Cooking or Doctor work trains Intellectual (about 400 a sitting); the "read up on" giver sits at the top of Doctor and Warden and a 4000-tick sitting is not cut short for a patient | The study toil copies bench research's skill and is used for every work type | `PhobosFramework/Items/StudyAtWork.cs:252, 265-266, 300-319` | Take the skill from the work type; ask the owner where these givers sit | likely |
| G6 | An RTG bought from a trader, or kept packed, gives full power and heat for ever and starts ageing only once installed | Its build time is set only in `PostSpawnSetup`, which a packed one never runs | `PhobosFramework/Power/CompPhobosRadioisotope.cs:53-55, 81-84` | Set it in `PostPostMake`, keeping the old fallback | checked |
| G7 | Hourly hitches that grow with vessels times listeners | Each note searches every fact and empties the index, which the next ask rebuilds whole | `PhobosFramework/Knowledge/GameComponent_PhobosKnowledge.cs:109-124, 189-199`; `PhobosFramework/Rules/KnowledgeRule.cs:106-128` | Keep the index up to date in place | likely |
| G8 | With "fire at friends by mistake" on and no Signals and Society, a neutral town fires every two hours, every time, at an aircraft coming in to land | With no guard source the friend cannot be called, so it is never identified | `PhobosFramework.Vehicles/Flight/EnemySkies.cs:130-160`; `PhobosFramework/Rules/IffRule.cs:70-77, 135-140` | A design question: hold fire when nobody can call, or say so in the setting | possible |
| G9 | A vehicle wrecked soon after a load can lose its carried generators' chance to crack | What it carries is read lazily, and the cargo is gone by `PostDestroy` | `PhobosFramework.Vehicles/Service/CarriedGenerators.cs:95-112` | Read the cargo at spawn, after load and on each cargo change | possible |
| G10 | A cradled RTG warms the cab and the night camp with the same heat | The camp sums every vehicle's cargo, cradled ones too | `PhobosFramework.Vehicles/Camp/CampGenerators.cs:47-58` | Count only generators not in a cradle | possible |
| G11 | After a language change the guide may keep the old pages until a restart | Pages are cached in statics keyed by Def objects | `PhobosFramework/Guide/ModGuide.cs:19-23, 28-43`; `StudyAtWork.cs:67-68, 83-91` | Drop the caches when Defs reload | possible |
| G12 | A small cost each frame the news window is open | Its views and two seen-in-play notes are built every frame, the notes with no `Seen.Wants` | `PhobosFramework/News/Window_PhobosNews.cs:81-89, 101-106` | Build once; note behind `Seen.Wants` | checked |
| G13 | 0.028 ms a tick while someone studies | The room's reading bonus and a lambda every tick for every reader | `PhobosFramework/Items/StudyAtWork.cs:247-256` | Keep the bonus for the sitting; a plain loop every 60 ticks | checked; measured |
| G14 | A fast convoy may still count ground it crossed at night as unknown | Only the tile it is on is marked, every 250 ticks | `PhobosFramework/WorldMap/WayFinding.cs:176-184` | Mark from the step | possible |
| G15 | A believed bluff, or a held fire, repeats its message every two hours while the aircraft stays near | Only the seen-in-play notes are once a contact | `PhobosFramework.Vehicles/Flight/EnemySkies.cs:131-154`; `Flight/GuardBluff.cs:64-71` | Message once a contact, with a flag | checked |

## L. Found in the owner's log of 16 Dec

| # | What you'd see | Why | Where | The fix | How sure |
| --- | --- | --- | --- | --- | --- |
| L1 | 26 red "System.String is not a Def" errors at every start-up. Most likely, every newspaper action that names one of its Defs fails: printing a copy or a stencil, filing old copies, the "in the paper" thoughts, the page-turn sound | `[DefOf]` sits on `WarStage`, a class of 13 text constants put in on 13 Dec between the attribute and `GazetteDefOf`. The game binds the class the attribute sits on: 13 constants, two binding passes, 26 errors. `GazetteDefOf` has no attribute, so its nine fields are never bound. Its own `EnsureInitializedInCtor` only checks; it binds nothing | `PhobosRadio/Services/Gazette/Gazette.cs:484-519`; uses at `Gazette.cs:390, 396, 413, 466, 469`, `PhobosRadio/Things/GazetteCopy.cs:34, 118, 205`, `GazetteDesk.cs:60`, `GazetteFile.cs:52`, `GazettePrinting.cs:37, 130-144, 233, 238` | Move `[DefOf]` to `GazetteDefOf` (and off `WarStage`); a gate test that every `[DefOf]` class holds only Def fields | checked [confirmed] (the error count matches; the null fields are what the game's binding does) |
| L2 | "Key binding conflict: MainTab_Work and PhobosGuide_Open are both bound to F1" in the log; F1 opens one of the two | The Def's comment says "F1, which the game itself leaves free". It does not: the Work tab's `MainButtonDef` has `defaultHotKey` F1, and the game makes main-tab keys from those, not from its key-bindings file | `mods/PhobosFramework/Common/Defs/Phobos/Framework/Guide.xml:3-13` | A free key, checked against every `MainButtonDef`'s hot key and the game's own bindings; correct the comment | checked [confirmed] (which of the two F1 then opens was not read) |

## Cards the fixes raised

Questions the fixes left for the owner, each a card in `config/decisions.json`. Every option offered is kept here; the agent's lean is
marked, for the owner to revise.

| Card | From | The question | Options (agent's lean first) |
| --- | --- | --- | --- |
| `sub-surfaced-over-ice` | C1 | A surfaced boat can be routed across the pack too: what should it do on thick ice? | **Refuse to sail onto ice thicker than she can break, surfaced** (lean: honest, the player's choice, one check a step); make her dive or hold her at the edge, with a message; leave it |
| `sub-inland-floor` | C8 | A ladder hull can never dive inland, perhaps not off a shallow coast: change the floor? | **A coast map takes its deepest neighbouring sea, inland stays 30 m** (lean); allow the rungs the water reaches, with a floor per map; keep the rule |
| `territory-land-cause` | D2 | "A home of yours on their land" never happens: how should it be decided? | **A second spread on the worker thread without the colony's homes** (lean: about twice the territory work, off the main thread, only when the land changes); count a home beside their land and reword; drop the cause |
| `vlf-aerial-footprint` | F8 | Should the VLF towers become a real footprint with their paid picture? | **Keep the open aerial field** (lean, now; forbidding building in it later); a real footprint (stations in saves may overlap); keep the field and forbid building in it |
| `rtg-dose-cabin` | A13 | Should people in a vehicle's walk-in cabin get the carried generators' dose too? | **Seats and cabin alike** (lean: they count as aboard everywhere else); seats only, the cabin shielded and the guide saying so; the cabin at an authored share, such as half |
| `places-pocket-rest` | B15 | Which pocket maps may rest by themselves after a day unvisited? | **Only those on a list we read and confirm** (lean); none, as now (the default until answered); every pocket map but our vehicle cabins. **Answered 16 Dec 2026: "Only those on a list we read and confirm"**; built, four kinds listed ([places that sleep](../world/places-that-sleep.md#pocket-maps-that-rest-by-themselves)) |
| `passage-treaty` | E7 | Should the passage treaty be built on the territories now? | **Keep it greyed until land has a crossing cost** (lean: TE14 gives it its own step); build it now with a toll or slower going that the treaty lifts; drop it |
| `study-giver-place` | G5 | Where should the study work sit in each work type? | **At the bottom of each type** (lean); at the top but ending a sitting when the reader's own work waits (costly); at the top but never in urgent types |
| `friendly-fire-no-radio` | G8 | What should "Fire at friends by mistake" do without Signals and Society? | **Hold fire when no radio is installed** (lean); keep it and say so in the setting; grey the setting out with a reason |
| `vlf-footprint-request` | F8 (answer) | Rewrite the paid VLF request for the towers' real footprint before it runs? | **Rewrite it now for 2 by 14 and 6 by 20** (lean: one try); run it as written and fit the footprint after; keep the open field |
| `passage-toll` | E7 (answer) | Should crossing without passage also cost a toll? | **No toll; the slower going is enough** (lean: it takes nothing from the player, so the risk stays low); a duty on the silver carried, at the border, in the Sound Dues' way, with its own setting; goodwill lost for each crossing without leave |

### The owner's answers (16 Dec 2026)

| Card | Row | The answer | What was done |
| --- | --- | --- | --- |
| `vlf-footprint-request` | F8 | **"Rewrite it now for 2 by 14 and 6 by 20"** (17 Dec 2026) | The paid request draws both new footprints, the first station the pilot ([the VLF record](../boats-and-submarines/submarine-signals.md), "The aerial's ground"); it waits for the owner to run it |
| `passage-toll` | E7 | **"No toll; the slower going is enough"** (17 Dec 2026) | As built: crossing takes only time ([territories](territories.md), PA11) |
| `territory-land-cause` | D2 | **"Work out who would hold each home's tile without it"** | `TerritoryRule.Beneath`, a second spread on the worker without the colony's seeds; the cause asks `Territory.HolderBesideColony` (Framework 0.736.0; about 140 ms more worker time when the land changes, on the owner's world) |
| `passage-treaty` | E7 | **"Build it now"** | Crossing others' land without passage or an alliance takes each step a fifth longer and 2 hours at each border ([territories](territories.md), "Passage", PA1 to PA12; Framework 0.736.0, Signals and Society 0.503.0); new card `passage-toll` |
| `sub-surfaced-over-ice` | C1 | **"Refuse to sail onto thick ice surfaced"** | A caravan with a surfaced boat stops before a sea-ice tile thicker than she can break, and says why (`SubmersibleStopsAtIce`; Framework 0.736.0, `e6e2b69e6`) |
| `sub-inland-floor` | C8 | **"A coast map takes its deepest neighbouring sea"** | `DepthLadderRule.CoastFloor`, read by `SeaFloor.AtTile`; inland stays 30 m (Framework 0.736.0, `e6e2b69e6`) |
| `places-pocket-rest` | B15 | **"Only those on a list we read and confirm"** | Four kinds listed in `PocketRest.xml`, every kind read recorded in `config/place-rest.json` ([places that sleep](../world/places-that-sleep.md); Framework 0.736.0, `4a50f05f5`) |
| `rtg-dose-cabin` | A13 | **"Seats and cabin alike"** | `DoseAboard` doses the walk-in cabin's people too, a closed cabin's held people included (`VehicleCabins.Occupants`); [RC7](rtg-carried.md) says so |
| `study-giver-place` | G5 | **"At the bottom of each type"** | The made "read up on" givers take one below the lowest `priorityInType` in their type (`WorkGiverOrderRule.Bottom`, tested); Research's XML giver is unchanged |
| `friendly-fire-no-radio` | G8 | **"Hold fire when no radio is installed"** | A site that is no enemy fires by mistake only while a guard source is registered (`EnemySkies.MistakesPossible`); the setting's description says so ([RD35](../signals-and-defence/radar-and-air-defence.md)) |
| `vlf-aerial-footprint` | F8 | **"Make the towers a real footprint"** (with the paid picture) | **Waits on the paid pictures**: nothing in code changed. The plan, and how the game treats a saved building whose size changed, are in [the VLF record](../boats-and-submarines/submarine-signals.md#the-aerials-ground-a-real-footprint-f8) |

## Read and found sound

Each reader also listed what it read and found sound. In short:

- **Rooms and walk-ins:** the ledger's saving, its references and its conversion; closing refusals; closed people not ticked; halls' footprints;
  generator fuel and catch-up; the chemistry plants' sizes.
- **Places that rest:** taking things off the tick lists and putting them back, load order, the patches that go in and out, save and removal,
  healing and spoiling rates, and no cost while nothing rests.
- **The submarine:** saving a dived hull, the measuring hull's footprint and hitboxes, D'thorga Submarines' About and LoadFolders, the cheap
  patches while nothing is dived, and the finding rules' guards.
- **Factions and world:** territory's hourly work and worker thread, the territory rule and its tests (facing has none), RimPacts' reads (all
  names exist in its 13 Dec build), the attack plans' use of the storyteller's choices, saving, the treaty and tension maths, and town shops.
- **Wars and diplomacy:** causes, refusals and terms; quadrum passes; treaties lapsing; client-state saving; every key present (437).
- **The radio's machinery:** VLF physics (field strength, the ring, ITU-R P.372 noise, skin depth), the mast amplifier, the timetable's
  bookkeeping, air zones' saving, mast generators and the beacon's correction.
- **The guide and the rest:** the guide window's caching, the main-menu queue, way-finding's saved ground, the bluff's claims, boil-off while
  carried, every key present (850), and a trade row for every new item.

## Kinds of fault added to the mistakes page

The kinds another modder could make too are written up in [docs/modding/mistakes.md](../../modding/mistakes.md) (the owner's rule of 15 Dec
2026), each as what you see, why and the fix: a `[DefOf]` on the wrong class (L1), a hot key the game already uses (L2), a time budget that
becomes a fixed cost (F1, F2), a static cache that outlives a game (C5, C6, D5, E11, B11), looking things up again on a hot path (C2, E1, G1),
work done every frame for a letter or a window (E4, F11, G12), a look ahead that leaves something behind (D1), a raid's lord rebuilt with
default arguments (E2), designations copied from `AllDesignationsAt` (A1), people in your own holder and the game's game-over check (A2), a way
out hidden behind the switch that turns a feature on (A3, F5), a generator's heat that ignores its output (A4), half of a power switch (A5),
capping a hediff just short of death (B1), food sorted without the eater's diet (B2, B4), writing rot directly (B3), patching one overload of
several (G2), saved state written from the screen (G3, B12), state set only at spawn (G6), a feature on ground the pather never enters (C1), a
distance limit finer than the world's tiles (C3), choosing a sender by other rules than delivery (F4), art bigger than its footprint (F8), and a
tie-in that treats "not found" as "not that mod's" (B6). Two known kinds gained cases: things lost when emptying a building (A10, A12), and
something forgotten after a load (D4).
