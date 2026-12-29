# World industry, slice 4: places (18 Dec 2026)

**Status (27 Dec 2026):** building, on the owner's go of 23 Dec 2026 ("Go ahead with slice wi-s4, starting with the rules"). **Piece 1, the
rule, is built** (Framework 0.866.0; [what it settled](#what-piece-1-settled)), **and so is piece 2, the place kinds as Defs** (Industry 0.3.0,
Framework 0.867.0; [what it settled](#what-piece-2-settled)), without their pictures, **and piece 3, the place on the world map with the cap** (Industry
0.4.0, Framework 0.868.0; [what it settled](#what-piece-3-settled)), **and piece 4, towns found places** (Industry 0.5.0, Framework 0.875.0;
[what it settled](#what-piece-4-settled)), **and piece 5, what a place gives** (Industry 0.6.0, Framework 0.907.0, Signals and Society
0.560.0; [what it settled](#what-piece-5-settled)), **and piece 6, running down and abandoning** (Industry 0.7.0, Framework 0.909.0, Signals and Society
0.561.0; [what it settled](#what-piece-6-settled)), **and piece 7, surveys** (Industry 0.8.0, Framework 0.911.0, Signals and Society 0.562.0;
[what it settled](#what-piece-7-settled)), **and piece 8, smoke and the clean-up** (Industry 0.9.0, Framework 0.912.0;
[what it settled](#what-piece-8-settled)), **and piece 9, wasters and caravans** (Industry 0.10.0, Framework 0.913.0, Signals and Society 0.563.0;
[what it settled](#what-piece-9-settled)). **Every piece is built; only the pictures are left.** **Until a kind has its picture, a place's mark draws nothing.** It plans slice 4 of
[world industry](../world/world-industry.md#slices-proposed-a), **"Places"**: mines, farms, mills and salvage yards as places on the world map, and
smoke (IN24, IN28 to IN32, IN42 to IN45). Planned 18 Dec 2026, when [the owner answered its six cards](#the-owners-answers-18-dec-2026);
**checked against the built code on 23 Dec 2026**, which changed ten things
([what the check changed](#what-the-check-of-23-dec-2026-changed)). **What it waited on is now built**: slice 3 (Industry 0.2.0, Framework
0.860.0), slice 2's carried loads and trips (Framework 0.818.0 and 0.823.0), and territory filling in between towns (Framework 0.786.0
and 0.791.0). **The owner answered the two cards of 23 Dec 2026 the same day**
([the answers](#the-two-cards-of-23-dec-2026)): 10 of the 40 places are kept for towns near you, and soot fades while metals stay. No card is
open. Left are the owner's picks of the pictures, most of which are still to be drawn.

**The answer first.** Slice 4 is **nine pieces**, built in this order:

1. **The rule** (game-free, with tests): where a place may stand, what it gives, how it runs down, where its smoke goes.
2. **Place kinds as Defs**: mine, farm, mill, salvage yard, and the abandoned place.
3. **The place on the world map**: a world object with no map, no tick work, a cap of 40 (a setting, 0 to 100).
4. **Towns found places**: a choice in slice 3's kit, **only on the town's own land** [O, card `wi4-land`].
5. **What a place gives**: it moves part of its town's output into its family, never adds silver from nothing [O, card `wi4-output`].
6. **Running down and abandoning** (IN29, IN30, IN32): warned a year ahead; an abandoned place is worth salvaging for a year.
7. **What you know** (IN28): "metal country" at a glance; which ore and how much needs a survey.
8. **Smoke** (IN42, IN43, IN45): light, downwind, through the game's own world pollution, and a clean-up as a town's choice.
9. **Wasters' salvage** (IN44) and **what a caravan may do at a place**: see and trade [O, card `wi4-visit`].

Labels: **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read in the game's code
or ours on 18 or 23 Dec 2026; **[sum]** worked out by hand; **[I]** the agent's inference.

## Read this first

- **The rule, the kinds, the place itself and towns founding them are built** (pieces 1 to 4); a place gives nothing yet. A place is founded by a town's choice, through slice 3's kit (`PhobosInitiativeDef`, `InitiativeWorker`, in
  D'thorga Signals and Society's `Initiatives/` since Framework 0.950.0). Place kinds, their art and their marks on the map live in **D'thorga Industry** (`mods/PhobosIndustry`,
  `src/PhobosIndustry`), beside its halls.
- **Slice 2 is in, so a place's goods move prices, stock and trips from its first quadrum.** Slice 2 decides those from the town's
  sums; slice 4 never touches them itself (agreed with slice 2's session, 18 Dec 2026).
- **Places stand only on their faction's land** [the task, IN24]: `Territory.HolderAt(tile)` must be the town's faction. **With territory
  switched off or standing down for RimPacts** (`Territory.On` false), no place is founded at all [A]: there is no land to read, and a
  place on nobody's ground would be the very thing the rule forbids. The setting's text says so.
- **Gotcha: the game's world pollution call talks and spreads** [C, `WorldPollutionUtility.PolluteWorldAtTile`]. It posts a message for
  every tile without a map it dirties, floods outward when a tile is full, and dirties a loaded map's ground at once. A light figure
  each quadrum on 40 places would be 40 messages a quadrum. **So slice 4 writes the tile's figure itself**, clamped, and tells the game's
  world renderer, and calls the game's own function only for a tile that holds a map of the player's, after the warning (piece 8).
- **No maps in this slice.** A place is a mark on the world map, as Vanilla Outposts Expanded's outposts are: nothing rests or sleeps
  ([places that sleep](../world/places-that-sleep.md) has nothing to do yet). Walking a mine on a real map is slice 7; then it rests by PS3 and,
  emptied, sleeps by `ps-camps`.
- **It never sends a threat** (`src/AGENTS.md`, the storyteller rule; IN6). A place is never a raid's reason or target in this slice; wars
  aiming at places are IN50, slice 6.
- **Nothing from nothing** (IN11, IN38). A place is where a town's own people work; it changes **what** the town makes, by the ground
  it stands on, not **how much** silver the world holds [O, card `wi4-output`].

## What the check of 23 Dec 2026 changed

Read in the built code and the game's own [C], or worked out over the owner's newest save [sum]. Each is written into its piece below.

| What the plan of 18 Dec said | What is so | What the plan says now |
| --- | --- | --- |
| Places are saved as world objects; an uninstall step through the Framework's sweep removes them | The Framework's sweep (`CleanupService`) strips only health conditions and schedule hours; it touches no world object. The game leaves an object out of the save when its Def says `saved` is false (`WorldObjectsHolder.ExposeData`) | **Places are saved as lines** in Industry's own component, as halls are, and their marks on the map are made again after a load. Removing the mod needs no step (piece 3) |
| Land is checked at the quadrum's pass | After a load, territory is not worked out yet (`Territory.WorkedOutAt` is -1, `HolderAt` answers nobody) and no ground sheet is kept | **Nothing is shut, passed on or founded until territory has been worked out** (pieces 3 and 4) |
| Up to 12 sheeted tiles a look | Towns' own sheets are worked out 24 an hour, but 1 an hour with Realistic Ore Generation | Candidates are ranked by cheap facts first; **at most one new sheet a look** (piece 4) |
| Halls and places share the 25 in 100 cap | Halls add work; places only move output | Places have **their own share**, taken only from what a town can spare (piece 5) |
| No price named for a place | Halls cost 200, 500 and 1,000 silver; a middling town saves about 160 a quadrum | **600 silver** [A] (piece 4) |
| A row a kind in `config/trade-stock.json` | That table is a row an item | A trader of our own, as town shops are; no row there (piece 9) |
| "Halls pollute" is widened to places | It was never built | Slice 4 adds the setting, new (piece 8) |
| Without Biotech, to check | `Tile.pollution` is the base game's and is saved without Biotech | One figure, with or without Biotech (piece 8) |
| Smoke only adds up | The game takes world pollution away so slowly that any one tile's lasts about 10,000 days, 167 years | **Our own soot fades; the metals stay** [O, card `wi4-smoke-fades`] (piece 8) |
| Forty places, wherever they are worth most | On the owner's save 8 of the 469 other towns are within 50 tiles of the colony, so about 0.7 of the forty would be | **10 of the 40 are kept for towns near you** [O, card `wi4-near-share`] (piece 3) |

## What slice 4 builds on [C]

| Piece | Where | What slice 4 takes from it |
| --- | --- | --- |
| Territory | `WorldMap/Territory.cs`: `HolderAt`, `TownAt`, `Occupied`, `Version`, the `Changed` event | Whose land a tile is, and when land moves |
| The ground sheet | `WorldMap/GroundSheets.cs`, `Rules/GroundSheetRule.cs`, `OreFieldRule.cs` | What a tile can be dug, grown, powered or salvaged for; its leading ore; its wind |
| Prevailing wind | `Rules/PrevailingWindRule.cs` (`PrevailingFrom`, `Downwind`); Planetsmith's per tile through the sheet's `WindFrom` | "The best wind the world has" [O] |
| World industry's sums | `Rules/IndustryWorldRule.cs` (`IndustryTownFacts.Ground`, `IndustryTownSums.Makes`), `GoodsTownRule.Makes` with its `HallCap` | Where a place's output joins its town's |
| The living economy's harvest | `EconomyRule.HarvestShare`, fed by `Find.WorldGrid[tile].pollution` (`LivingEconomy.cs`) | A factory town starves itself (IN42) with no new code |
| Realistic Ore Generation | `WorldMap/RealisticOres.cs` | Its shares win; its own surveys and running-down, where present |
| Places in stages | `WorldMap/SiteBuild.cs` | **Not used** for a town's place: its stages are slice 3's, by dates. Kept for your own (slice 5) |
| A world object of ours with no map | `PowerLines/PowerStation.cs` (`WorldObject_PhobosPowerStation`) | The pattern: a Def's extension for the kind, a short saved state, nothing on the tick |
| Slice 3's kit (built) | `src/PhobosRadio/Initiatives/`: `InitiativeWorker` (`Ready`, `Cost`, `Subject`, `Level`, `Why`, `WhyNot`, `StillHolds`, `Begin`, `OnStage`, `End`) | Choices, scores, purses, stages, reasons kept and told; a choice's `End` makes the place |
| Halls (built) | `WorldMap/IndustryHalls.cs` (`IIndustryHallsKeeper`), `src/PhobosIndustry/Halls/` | The pattern to follow: Industry keeps the lines, the Framework reads them through a contract |
| Slice 2's goods on the move (built) | `GoodsManifestRule`, `TripDemandRule` | Deals carry a place's family onward; a lost shipment is an `IndustryShortfall` |

## The pieces, in build order

```mermaid
flowchart TD
  S3[Slice 3: kit, purses, D'thorga Industry] --> P1
  P1[1. IndustryPlaceRule: siting, yield, run-down, smoke sums, tests] --> P2[2. Place kinds as Defs]
  P2 --> P3[3. The place on the world map, the cap]
  P3 --> P4[4. Towns found places on their own land]
  P4 --> P5[5. What a place gives: its town's sums]
  S2[Slice 2: deals carried, prices, trips] -.-> P5b[5b. A place's family reaches other towns]
  P5 --> P5b
  P5 --> P6[6. Running down, abandoning, salvage]
  P3 --> P7[7. What you know: survey]
  P5 --> P8[8. Smoke downwind; clean-up]
  P6 --> P9[9. Wasters' yards; caravans at a place]
  P8 --> R[Replay, perf recording, test rows]
  P9 --> R
```

Each piece is its own commit, with its changelog entry, and the gate run before it. **Versions** [A]: pieces 1 and 3's Framework parts raise
D'thorga Framework's middle number; D'thorga Industry's pieces raise its middle number once per piece; one install for the owner at the end of
pieces 1 to 5, and one after 6 to 9, so there are two test lists, not nine.

### 1. The rule: `IndustryPlaceRule` (Framework, `Rules/`)

Game-free, with tests in `tests/PhobosIndustry.Rules.Tests/IndustryPlaceRuleTests.cs`. It answers:

| Question | Input | Answer |
| --- | --- | --- |
| **Where may this town put this kind?** | The town's land tiles (from territory), each tile's ground sheet, the kind's wanted yields, places already standing | The best tile and its score, or the first reason none will do ("no metal country within its land", "every good tile taken") |
| **What does it give?** | The tile's yield share, the kind's family, the town's output and people, the stage reached | A share of the town's output moved into the family (piece 5) |
| **How big is the deposit?** | Hills and ore richness (IN25), the kind's years (5 to 15, IN29) | Its size in quadrums of work, fixed at founding and saved by name (IN30) |
| **How deep is it now?** | Size, quadrums worked | Its output share falling as it goes deeper; the quadrum the warning is due, four before the end |
| **Where does its smoke go?** | Kind's smoke figure, the wind from, the tile's neighbours' bearings | The tile itself and its downwind neighbours, each with its share (piece 8) |

- **The score** [A]: the kind's yield on the tile times its ground sheet share, less a step for each tile of distance from the town, so a
  place stands near its town on good ground. A tie falls to the lower tile number, so nothing is rolled (IN3).
- **Every figure on a rules Def**, `PhobosIndustryPlaceRulesDef`, as territory's are, so a pack of Defs can tune them (the Def comes with
  piece 2; the figures are `IndustryPlaceFigures`). Tests hold the
  edges: no land, every tile taken, a deposit at its last quadrum, a calm wind.

#### What piece 1 settled

Built 23 Dec 2026, Framework 0.866.0. Each is the agent's [A], for the owner to revise.

| Question | What the rule does |
| --- | --- |
| **Metal or stone?** Every tile's rock gives a full share of stone [C], so read plainly almost every mine would be a quarry | A kind says how much each yield counts. A mine's stone counts half, so **flat land digs stone and small hills upwards dig metal**. Piece 2's Defs carry the figure |
| **Timber and grazing** have no yield on the ground sheet [C] | The kinds name yields of their own ("Forest", "Grassland"), which **piece 2's game side adds from the tile's biome** |
| **The score** | The ground (0 to 1), times how short the family is, less 0.02 for each tile from the town. Ground under 0.3 is never used |
| **No place, and why** | One of: no land within reach, some of it not known yet, all its good ground taken, no ground good enough, not worth it |
| **What the town can spare** | Past what its people need and what its deals promise, and **never from a family another of its places works for**, so two places never undo each other |
| **Going deeper** | A step down each year, evenly, to three quarters in the last year |
| **Where smoke falls** | Half on its own tile, half shared by the neighbours downwind. In a calm, or with nobody downwind, all of it stays. **Smoke blown out to sea is gone** |
| **Left for piece 3** | The cap: the weakest place making way, the quarter's margin, and the ten kept near you |

### 2. Place kinds as Defs (D'thorga Industry)

`PhobosPlaceKindDef` [A, slice 3's suggestion], one Def each, XML only (IN51):

| Kind | Family | Ground it wants (the sheet's yields) | Years | Smoke | Label |
| --- | --- | --- | --- | --- | --- |
| **Mine** | Metals; stone and brick where the rock is better than the ore | Dig: ore richness, mineral rich, quarry, obsidian | 5 to 15, by the deposit [O] | Light | [A] |
| **Farm** | Crops; animal goods on grassland | Grow: rain, warmth, fertile, headwater | Never runs out; a bad harvest is the economy's own | None | [A] |
| **Mill** | Timber where there is forest; fibre and leather by water | Grow and Carry: forest biome, river, flow | Never runs out | Light | [A] |
| **Salvage yard** | Salvage and waste; components from it | Salvage: junkyard, stockpile, warehouse, an abandoned place | 3 to 8, by what lies there | Light | [A] |
| **Abandoned place** | Salvage and waste | What it was | One year (IN32) | None | [A] |

- **A kind names its stages** (slice 3's stage list: survey, build, open, with days) and its **world icon**, one for each stage and one
  abandoned. **The art is requested, never stood in for** (the rules in `assets/AGENTS.md`, and the owner's "real art first"): five world
  icons and five expanding icons, each picked on its own card when drawn. Piece 3 cannot be tested on screen before the art is in.
- **Other modders add a kind in XML** (a sake brewery's rice farm, a waster's scrap yard): the Def, its family, its wanted yields and its
  icons. IN53's example mod is slice 6.
- **Names players read stay plain**: "Mine", "Farm", "Mill", "Salvage yard", "Abandoned mine". A place is named after its town and its
  ground, in the language file: "Bonna's iron mine", "Evene's salvage yard".

#### What piece 2 settled

Built 23 Dec 2026, Industry 0.3.0 and Framework 0.867.0: `PlaceKinds.xml`, `PhobosPlaceKindDef` and `PlaceGround` in Industry's `Places/`, with tests that put
the shipped Defs through piece 1's rule (`ShippedPlaceKindsTests`). Each is the agent's [A], for the owner to revise.

| Question | What the Defs say |
| --- | --- |
| **Forest** | A biome's trees, in the game's plant density, against 0.1: boreal forest and rainforest full, temperate forest two thirds, shrubland and grasslands almost none [sum, from the owner's patched Defs of 22 Dec 2026] |
| **Grassland** | The biome's other plants that animals eat, against 0.6, less where trees stand: grasslands full; temperate forest and arid shrubland just enough to graze; tundra and desert not. **Biomes are read by their plants, never by name**, so another mod's biome works |
| **Mine** | Ore in full for metals; stone at half and obsidian at three quarters for stone |
| **Farm** | Fields in full; good soil alone 0.6 and river water 0.8 of their share, since neither replaces the weather. Grassland for animal goods |
| **Mill** | Forest in full; a river's power at 0.6 for fibre and leather, so a river through a forest still saws timber |
| **Salvage yard** | Salvage in full; components at half, so it breaks for parts only where parts are what is short |
| **Stages** | Surveying 5 days, building 20, opening 5, the same for all four. The keys (`surveys`, `builds`, `opens`) are saved from piece 3 on |
| **Metals in smoke** | Kept on the family, not the kind: a mine that digs metal leaves a tenth, one that cuts stone none, as the owner's answer says |
| **Abandoned place** | A kind no town opens, which every other kind names as what it leaves. It gives its old town nothing |
| **One picture a kind** | Fields for a near and a far picture, empty until the owner picks. A picture for each stage can be added then |
| **Left for piece 3** | A place's own name ("Bonna's iron mine"), which needs its town and its ore; saying so where a kind has no picture |
| **Not read** | A tile's features that thicken or thin its plants: only the main biome counts |

### 3. The place on the world map (D'thorga Industry, with one Framework contract)

`WorldObject_PhobosIndustryPlace` [A], one `WorldObjectDef` in Industry, after `WorldObject_PhobosPowerStation`'s pattern.

- **Saved as a line, not as a world object** [C, after halls]: `GameComponent_PhobosPlaces` in Industry keeps one line a place: the kind, the
  tile, the owning town, the stage reached and when, the deposit's size and quadrums worked, **the ore by name** (IN30), why it was
  founded, and, once abandoned, the tick it was left. The world object's Def says `saved` is false, so the game never writes it; Industry makes
  the marks again once the world is loaded. Keys are pinned by a test, as slice 3 pins its own. About 200 bytes a place [sum].
- **What a save may still point at**: a caravan's order to visit a place, or a camera jump in a letter, refers to an object the save does
  not hold, and loads as nothing. The arrival action keeps the **tile**, finds the place again by it, and ends quietly when there is none.
- **A contract, `IndustryPlaces`** (Framework, `WorldMap/IndustryPlaces.cs`), beside `IndustryHalls`: what stands at a tile, a town's places
  and what each gives, and a line for the Ledger. The economy's pass and the Ledger ask it and never name Industry; with Industry
  absent it answers none.
- **No work on the tick.** The game calls every world object each tick [C: `WorldObjectsHolderTick`]; ours overrides nothing there and
  carries no ticking comp. Every change happens on the quadrum's pass (piece 5) or on an event (land changes, a caravan arrives).
- **What you see**: its icon, its name, its inspect text (kind, owner, stage, what it gives, how deep, the reason it was founded, kept
  from the kit: "Bonna opened an iron mine: metal country, and Bonna short of steel two quadrums", IN5), and the world map's tab with the
  same lines and the deposit's years left once surveyed. The inspect pane only reads (UI presents, services decide).
- **The cap** [O: about 40, a setting]: **Places on the world map**, 0 to 100, with buttons for 20, 40 and 80, default 40, in D'thorga
  Industry's settings. Every faction's places count against it, abandoned ones too (IN32: "within IN24's cap"). The cap is checked when
  a town would found one; places over a lowered cap stay until they close by themselves (the record's rule). **When it is full, the
  weakest place closes for the better one** [O, card `wi4-cap-full`, against the agent's lean of waiting]:
  - **Weakest** [A]: the lowest score by piece 1's own sum for a standing place (its yield on its tile, its depth left, and how short its
    town is of its family). **An abandoned place is weakest of all**, so it goes first and its salvage with it.
  - **Better by a clear margin** [A: a quarter more], so two places of nearly the same worth never swap back and forth.
  - **At most two closings of this kind a quadrum** [A], on the quadrum's pass, so the world's places change slowly.
  - **Told, with the reason**: "Evene closed its copper mine: Bonna's richer iron mine took its place in the world's forty." The closed
    place's town keeps the reason (IN5), and a town of yours or one you have heard from is told once in the radio log.
  - **Places over a lowered cap are not closed by this**: only a new place's founding closes one, one for one.
- **Near your home** [O, card `wi4-near-share`: "Keep 10 of the 40 for towns near you"]. The world is wide: of the owner's 469 other towns, 1 is within 20 tiles of the
  colony, 3 within 30, 8 within 50 and 14 within 75, the middle one 301 away [sum, distances measured straight and approximate]. Forty places spread evenly would
  put **about one within a caravan's reach**, so most of the slice would go unseen. So **a quarter of the cap (10 of 40) is
  kept for towns within 75 tiles of a colony of yours**, and far towns share the other thirty. They must still
  earn a place by the same rule; a kept spot nobody near can use stays empty. Weakest-makes-way then works within each
  part. A colony that moves (a gravship) moves the circle; a place already standing counts where it now falls, and none closes for it.
- **Saves and removal**: with no world object of ours in the save, **removing D'thorga Industry leaves nothing the game cannot load** but its
  component's own lines, which the game drops with one message, as it does halls today. The towns that had places are kept by the
  Framework as halls' towns are (`PhobosIndustry_HallTowns`). An older save of ours holds no places and loads unchanged.
- **The save check**: `config/checks.json` gains `industry-place-on-held-land` (a standing place's tile is held by its faction, or the place
  is shut, piece 4) and `industry-place-has-town` (its town still exists, or it is abandoned), read by `query-save.py checks`.

#### What piece 3 settled

Built 23 Dec 2026, Industry 0.4.0 and Framework 0.868.0: `GameComponent_PhobosIndustryPlaces`, `IndustryPlace`, `WorldObject_PhobosIndustryPlace` and
`PlaceWords` in Industry's `Places/`, `WorldObjects.xml`, the contract `IndustryPlaces`, and the cap in `IndustryPlaceRule.Room`, with tests
(`IndustryPlaceRuleTests`, `tests/test_place_save_keys.py`). Each is the agent's [A], for the owner to revise, where it differs from the plan above.

| Question | What was built |
| --- | --- |
| **The record's name** | `GameComponent_PhobosIndustryPlaces`, not `GameComponent_PhobosPlaces`: the Framework already has one of that name, for places that sleep |
| **A line, or keyed values?** | **One saved item a place, each value under its own key** (`PhobosIndustryPlace_Town` and thirteen more), not one text line as halls are. A save check cannot split a line, and could not have read a place's town. The keys are pinned by `tests/test_place_save_keys.py`. About 300 bytes a place [sum] |
| **One call founds a place** | `Open`, on the record. It refuses, in this order: a cap of 0; no land kept; **land not worked out since the load**; not the town's own land; land held until the peace; something on the tile; the cap. Piece 4's choice calls it, and the dev action does today |
| **Nothing is judged before the land is known** | `Open` refuses while `Territory.WorkedOutAt` is -1. Nothing else in piece 3 reads the land: no place is shut, passed on or closed for it. That is piece 4's |
| **The cap's two parts** | A quarter of the cap is kept for near towns, rounded (10 of 40, 5 of 20, none of 1). **Far towns share the rest; a near town may take any free spot**, so the kept spots are a least, not a most. At the cap, the part holding more than its share gives way, else the new place's own |
| **Over a lowered cap** | One closes for one: a clearly better place still takes the weakest's spot, so the number never grows and falls only as places close by themselves. The saves table's "nothing new opens" meant no added place |
| **A standing place's worth** | Its ground, by its depth, by how short its town is of its family (`IndustryPlaceRule.Standing`). Piece 3 has no reading of a town's lack, so every place counts in full; piece 4 gives it |
| **Two a quadrum** | Counted by the game's own quadrums and saved, so a load does not allow two more. Abandoned places making way count too |
| **Told** | The radio log, for a town the colony has heard from. An abandoned place goes without a word. **Not yet kept on the closed place's town** (IN5): the kit's book is piece 4's to write |
| **Near** | A town within 75 tiles of a map that is a colony home now. A home that moves, moves the circle |
| **A place's name** | "Bonna's steel mine": its town, what it digs and its kind. What it digs is the tile's leading ore where its ground is counted by the ore, its first rock where by the stone ("Bonna's granite mine"), and nothing for a farm, mill or yard ("Bonna's mill"). The game's own names are used, so its metal is steel, not iron. An abandoned place has no town's name ("Abandoned steel mine") |
| **No picture** | A clear material and a clear icon: nothing is drawn, and nothing stands in. The mark is still selected by its tile. The log says once a load which kinds stand unmarked, and the dev lines say so |
| **The Ledger** | A town's places are listed with its halls, through the halls' own lines (`IndustryHalls.Lines`), so Signals and Society needed no change. The contract has no line of its own |
| **The world map's tab** | Not built: it would repeat the mark's lines until a survey gives a deposit's years (piece 7), which is when it comes |
| **Years and depth** | Not shown to players (piece 7's survey); in dev mode the mark and the list give them |
| **Save checks** | `industry-place-has-town` (worth a look until piece 6 abandons a fallen town's places) and `industry-place-figures`. **`industry-place-on-held-land` is not built**: territory saves nothing, so a save cannot say who holds a tile. Piece 4, which shuts a place, can save that it is shut, and the check can read that |
| **Towns that had places** (`PhobosIndustry_HallTowns`' like) | Not built: a place gives nothing until piece 5, so removing the mod changes no town's sums yet. Piece 5's |
| **Dev actions** | "Open a place here" and "list places". "Age this place a year" waits for piece 6, which is what a worked-out place needs |
| **Test rows** | 3010 (a place stands), 3011 (the cap), 3012 (back after a load). The plan's rows A to H come with their pieces |

### 4. Towns found places (D'thorga Industry: a choice in slice 3's kit)

One `PhobosInitiativeDef` per kind, `OpenPlace` [A], with an `InitiativeWorker` that scores it from facts the kit already keeps:

- **The cause**: the town short of the kind's family against its usual (IN13) for two quadrums, or a partner short of it (slice 2), and
  its land holding ground for it (piece 1's siting). **Why not** is kept too: "would open a mine; 340 silver short", "no metal country on
  its land".
- **Where**: **only on land the town itself holds** (`Territory.TownAt(tile)` is the town) [O, card `wi4-land`], not occupied
  (`Territory.Occupied` false), not a tile with a settlement, site or place on it. **The search goes outward from the town**, at most 12
  tiles away [A], ranking its land by facts that cost nothing (hills, biome, river, features); the best tile with no sheet yet has its
  sheet asked for, **one a look**, and the choice waits for its next look and says so. So siting may take a few looks, and
  costs little even with Realistic Ore Generation, whose sheets are the dear ones.
- **What it costs**: **600 silver** [A], between a middling hall's 500 and a large one's 1,000. A middling town saves about 160 silver a
  quadrum and holds at most two years of it (about 1,280) [sum], so it could afford one after about four quadrums of saving.
- **Against its other choices**: a place is **one of a town's works, one at a time, at the same pace as halls** (`paced`). It is scored on the
  scale of building a hall (at most 1), below growing a hall (2) and closing one (3). The replay says how many towns pick places over
  halls, and the figure is set by that before anything ships.
- **Not before land is known**: the worker's `Ready` is false until territory has been worked out since the load.
- **When land moves** (`Territory.Changed`, or the version moving at the quadrum's pass): a place whose tile is no longer held by its
  faction **passes to the town that now holds the land**, as a town's capture does [O, card `wi4-land-lost`]; a tile held only until the
  peace shuts the place (it gives nothing) until the land returns or the peace settles it. Told once in the radio log, as broken deals are.
  **Never judged until territory has been worked out after a load**: before that, every tile answers "nobody's", and every place would shut.
- **Fallen town**: its places are abandoned at once (piece 6).

#### What piece 4 settled

Built 23 Dec 2026, Industry 0.5.0 and Framework 0.875.0: `OpenPlaceWorker` and `PlaceScores` in Industry's `Places/`, `PlaceChoices.xml`, `Territory.WorkedOut` and
`LandOf`, `GroundSheets.Quick`, and the replay's places (`tools/EconomyReplay/PlacesReplay.cs`). Each is the agent's [A], for the owner to revise, where it
differs from the plan above.

| Question | What was built |
| --- | --- |
| **The figures** | 600 silver, a line of 0.35, 30 days in the kind's own stages. **The score is the best tile's ground, by how short the town and the partners it reaches are of the family, less 0.02 a tile.** The replay bore them out ([below](#what-the-replay-showed-23-dec-2026)) |
| **No kind past its share** (new) | `kindShare`, 0.3 of the cap: 12 of 40. **Without it 35 of the 40 were farms and none was a mill**, as good fields are common and ore and rivers are not. Past its share a kind opens another only in place of the weakest of its own |
| **"Short for two quadrums"** | Not kept: the lack is the book of deals' own, worked out each quadrum, and a town looks once a quadrum and starts a work every two years at most, so a passing lack rarely opens anything |
| **What a town can spare counts** | Its lack is taken by how much of its other goods it has free, since a place moves output and adds none (piece 5). A town with nothing to spare opens none |
| **At most two places a town** | Two at their most already move the 15 in 100 a town's places may move together (`mostATown`), and never two for one family |
| **Its land, looked over cheaply** | `Territory.LandOf` gives the town's own tiles within 12 steps, about 260 on average, and `GroundSheets.Quick` reads each from what the game holds, with no sheet. **One new sheet a look**, for the best tile only, when the town can pay and the world has room. If the sheet falls more than 2 in 100 short of the quick reading, the town is still looking, and the next look knows that tile |
| **"Why not"** | The score sits just under the line where only the cap or an unknown sheet stands in the way, and at half the wish where no ground will do, so the kit's own rule for the reason kept picks among halls and places alike |
| **Land that moves** | Judged each time `Territory` is worked out, by `IndustryPlaceRule.LandUnder`. Another people's: passes to the town holding it. Held until the peace: shut. Nobody's: shut, **and not told**, as the edges of the land move with a town's people. The colony's own: shut. **Between two towns of one people nothing moves** |
| **A place still being opened** | Is given up if its land goes, and its silver is spent |
| **Saved** | Two more values a place, `PhobosIndustryPlace_Shut` (by `PlaceLand`'s names) and `PhobosIndustryPlace_Holder`, and the last place each town lost within a year (`PhobosIndustryPlaces_Closed`), for IN5 |
| **Save check** | `industry-place-on-held-land`, worth a look: a worked place that is not shut must have a holder still in the world |
| **A shut place under the cap** | Counts as worth nothing, so it is the first to make way; one still being opened counts in full |
| **A bug found on the way** | **No town could start a hall from Industry 0.2.0 on**: the question "is this town occupied?" was answered with the town's own people when nobody occupied it. Fixed in 0.4.1 |
| **Left for piece 5** | **Add a place's own gift back when working out its standing lack**, or a place that meets its town's want will look worthless and close. The line may need setting again then, as places give nothing in the replay yet |

##### What the replay showed (23 Dec 2026)

Over the save PG8, 84 quadrums (21 years), 469 towns, of which 14 are within 75 tiles of the colony. Halls are played beside places, from the same purses.

| | Without `kindShare` | As built (0.3) |
| --- | --- | --- |
| Standing at the end | 40: 35 farms, 5 mines | 38: 12 farms, 12 mines, 9 mills, 5 salvage yards |
| Opened over the whole past | 65 | 85 |
| Made way for a better one | 25, none within a year | 47, none within a year |
| Near the colony (75 tiles, 50 tiles) | 10, 6 | 8, 6 |
| Reaches 10, 28 and 36 standing after | about 2 years, 3 years, 6 years | about 2 years, 6 years, 10 years |

- **Places do not crowd halls out**: 781 halls stand at the end, against 788 with no places at all, and lacks met are the same (0.78).
- **The cost hardly matters** between 400 and 800 silver: 83 to 86 places opened. **The line matters at the near towns**: at 0.45 one place stands near the
  colony, at 0.35 eight, at 0.25 ten.
- **Not yet shown**: no silver from nothing, and no shortage made by a place. Both wait for piece 5, when a place first gives something. Neither does the
  replay move land: every town keeps its own through the whole past.

### 5. What a place gives (Framework sums; Signals and Society's pass)

- **Its town's output is not raised; part of it is moved** into the place's family [O, card `wi4-output`]. A mine of share 0.6 on a town
  of 8,000 silver moves up to the kind's figure (about 8 in 100 [A]) of that output into metals, at its stage's share and its depth. The
  town's total is the same, so the world holds no new silver (IN11, IN38). **The gain is the ground**: a town short of metal makes some of
  its own, and its lack (IN12) falls.
- **Taken only from what the town can spare** [A]: the families its people's own basket and its promised deals do not need. Otherwise a new
  mine would read as a new shortage of food, and the town would open a farm to answer it. A town with nothing to spare gives less,
  and its place says so.
- **Where**: `IndustryTownFacts` gains `Places`: each place's family and share, read through `IndustryPlaces` by the pass's first step
  (`SumTowns`), **after `GoodsTownRule.Makes` and before the halls run** (`HallRule.Run`), so a hall may use what a place gives the same quadrum.
  Halls keep their own 25 in 100, for work they add; places have a cap of their own on output moved, 15 in 100 of a town [A]. One sum a place.
- **5b, beyond its town** (slice 2's part is built): a place's family is in its town's `Makes`, so slice 2's deals carry it to other towns with
  no further code: its parties' manifests (`GoodsManifestRule`, `GoodsManifest`, slice 2's piece 4) and trips sent where deals are due
  (`TripDemandRule`, piece 5); a lost shipment is slice 2's `IndustryShortfall`. **Slice 4 adds no price, stock or trip of its own.**
- **So places move prices, stock and trips from the day they ship**, through slice 2's rules and only by them. The replay's checks below are run before the
  figures are settled, not after.

#### What piece 5 settled

Built 27 Dec 2026, Industry 0.6.0, Framework 0.907.0 and Signals and Society 0.560.0: `IndustryPlaceRule.Run`, called by `IndustryWorld.SumTowns`;
`IndustryPlaces.Figures` and `Ran`; and the replay's places, which now give. Each is the agent's [A], for the owner to revise.

| Question | What was built |
| --- | --- |
| **Where in the sums** | After what the town makes and before its halls. What its deals have promised is kept back first, then again for the halls with the place's goods in |
| **A place's own gift, given back** | A standing place is weighed as if it had given nothing last quadrum (`LackOf`'s `gave`). Only what its own people used is added: what was sold of it is its buyers' want already |
| **A shut place** | Asks for nothing, and does not keep its family's goods from being drawn on |
| **What is said** | One line: what it gave last quadrum, and what it could give where the town had too little to spare. Only for a town the colony has heard from |
| **Saved** | Two more values a place, `PhobosIndustryPlace_Gave` and `PhobosIndustryPlace_Could` |
| **Taking the mod out** | The towns kept as halls' are (`PhobosIndustry_HallTowns`) now include those with places, with the families they gave |
| **Seen in play** | `radio.place-sums`: each quadrum, no town with a place makes more or less in all than its output and its halls' goods |

##### What the replay showed (27 Dec 2026)

Over the newest save, 85 quadrums, 469 towns, 14 of them near a home; the figures unchanged from piece 4.

| | Places give nothing | Places give |
| --- | --- | --- |
| Standing at the end | 36: 12 farms, 12 mines, 7 mills, 5 yards | 38: 12 farms, 12 mines, 9 mills, 5 yards |
| Opened over the whole past | 72 | 83 |
| Made way for a better one | 36, none within a year | 45, none within a year |
| Near a home (75 tiles, 50 tiles) | 6, 5 | 8, 6 |
| Halls standing at the end | 783 | 782 |

- **No silver from nothing**: in no town and no quadrum was the sum of what it makes off by as much as a millionth of a silver.
- **No shortage made by a place**: no town's people ever had less of anything they need for one.
- **What they give is small beside the world**: about 25,000 silver a quadrum from 38 places. **The line stays at 0.35.**

### 6. Running down, abandoning, salvage (IN29, IN30, IN32)

- **A mine's deposit** is fixed at founding: 5 to 15 game years by hills and richness (IN25, IN29 [O]); its share falls a little each year
  as it goes deeper [A: to three quarters at its last year]. **Warned four quadrums ahead** [O: "a year ahead"]: in the inspect text, the
  Ledger, and once in the radio log for a town you have heard from.
- **With Realistic Ore Generation**, its own running-down is read where it has one, never a second set (the record's rule); if its answer
  is not to be had, ours stands.
- **At its end** the place becomes an **abandoned place** of the same tile for one year (IN32): salvage and waste, which a waster camp or a
  salvage yard may take (piece 9), and which your caravan may strip (card `wi4-visit`). Then it is removed, and its tile may hold another.
- **A town may close a place** that has lost money three quadrums (IN1's end), through the kit.

#### What piece 6 settled

Built 27 Dec 2026, Industry 0.7.0, Framework 0.909.0 and Signals and Society 0.561.0: `Work`, `Abandon` and `Weather` in the book of places,
`ClosePlaceWorker`, `IndustryPlaceRule.Idle`, and the replay's places, which now run down. Each is the agent's [A], for the owner to revise.

| Question | What was built |
| --- | --- |
| **What uses up the ground** | A quadrum at work. One shut, or whose town makes nothing, uses none |
| **"Lost money three quadrums"** | A place has no money of its own, so: **six** quadrums running in which it moved under a quarter of what it could, or under a quarter of what it gave was used or sold. At three, towns closed 34 of their places over the replay's 21 years; at six, 10. A new mine's neighbours may be bound by a year's deals before they can buy from it |
| **A town that closes one** | Leaves an abandoned place, as a worked-out one does. One that makes way for a better place leaves nothing, for the cap has no room |
| **A fallen town** | Its places pass to whoever holds the land, as before. Where nobody does, or it is the colony's, they are abandoned |
| **Realistic Ore Generation's running-down** | Read in its source: it counts the deep ore the player's own drills took from a tile, and marks tiles the player left. It knows nothing of a town's mine, so **ours stands** |
| **The save check** | `industry-place-has-town` is now a fault, not a look |
| **Dev action** | "Industry: age this place a year": four quadrums of work, or a year of standing abandoned |

**The replay** (27 Dec 2026, the same save): 37 stand at the end, 102 opened, 56 made way, 6 yards worked out, 10 closed as of no use; no mine reached its
end, since the weakest make way first. No silver from nothing and no shortage made, as before.

### 7. What you know (IN28, the owner's "roughly known; a survey gives figures")

- **Without a survey**: a tile's inspect line says what is plain to see, from the sheet: its rock and hills, and **"metal country"**,
  **"good farmland"**, **"timber"** or **"scrap lies here"** where its leading yield is high [A: the words]. A place's inspect text gives its
  kind and owner but not its years.
- **A survey gives figures**: the leading ore and its share, the deposit's years, the other yields. **Three ways** [O]: **on foot**, a
  caravan with someone of Mining 6 or more staying a day on the tile [A: the skill and the day]; **from the air**, an aircraft of
  ours or Vehicle Framework's passing over [A: read by name, optional]; **from a satellite picture**, where the satellites kit can take one
  (optional, through its own service). One button on the caravan, greyed with its reason (IN36).
- **Saved**: the surveyed tiles, a list of tile numbers in Industry's component. A survey of a tile never expires: the ground does
  not change (IN31 says the game decides it).
- **With Realistic Ore Generation**, its own surveys stand in for ours (the record's rule): our button says so and opens nothing.

#### What piece 7 settled

Built 27 Dec 2026, Industry 0.8.0, Framework 0.911.0 and Signals and Society 0.562.0: `GroundSurvey.cs`, and the Framework's `GroundSurveys` and
`TileLines`. Each is the agent's [A], for the owner to revise.

| Question | What was built |
| --- | --- |
| **What is plain to see** | A yield of 0.7 or more: ore ("metal country"), fields, grazing (added: farms want it), timber, scrap. The words are in the rules Def |
| **What a survey gives** | The three commonest ores with their shares, how long a mine or a yard would last, and how good the ground is for each family of goods a place may work for |
| **From the air** | By itself: every tile an aircraft of yours passes over, with somebody of Mining 6 aboard. Told once a flight. One with nobody aboard surveys nothing: reading its pictures is a later slice's |
| **By satellite** | A recon satellite's whole close look, by camera or radar, once read. Its wide looks are too coarse, and a quick look is a small copy |
| **On foot** | The caravan must stop and stay. Moving on gives the survey up, and says so |
| **Realistic Ore Generation** | Its scanned tiles count as surveyed. Ours are not made while it answers |
| **The world map's tab** | Still not built: a place's own lines say all a tab would |

### 8. Smoke (IN42, IN43, IN45)

- **Who smokes**: mines, mills and salvage yards, and slice 3's halls [O: "light"]. Farms do not. The setting **Halls and
  places pollute: off, light, as the game's machines** (light) is new with this slice: slice 3 shipped its halls without smoke, and the
  record's "Halls pollute" was never built. The owner is told of it with the build.
- **How much**: a mine, mill or yard at full work puts out **0.01 of a tile's pollution a quadrum** [A], shared between its own tile and those downwind. **A small hall
  0.0025, a medium 0.005, a large 0.01** [A]: at 0.01 for every hall, a town of two would be 0.80 polluted in ten years and lose 40 in
  100 of its harvest, and a city of three would be wholly polluted and lose half [sum, from the harvest rule's 1 - 0.5 x pollution]. **Downwind** [O]: the tile's
  downwind neighbours take a share by `PrevailingWindRule.Downwind` of their bearing, from the sheet's `WindFrom` (Planetsmith's where it
  has one, our latitude belts where not). A calm or a crosswind neighbour takes none.
- **The soot fades, the metals stay** [O, card `wi4-smoke-fades`; the agent had leaned to all of it fading]. The game takes away a
  ten-thousandth of the world's whole pollution each day, from a run of tiles starting at a random one [C,
  `TilePollutionComp.DoPollutionReduction`]. For any one tile that is about once in 10,000 days, or 167 years [sum], so within a game our
  smoke would only ever add up. So:
  - **Soot**: five parts in a hundred of it fade each quadrum [A].
  - **Metals**: a tenth of the smoke of **a mine that digs metal and of a foundry** never fades [O the tenth and "a mine's or metal hall's"; A
    that the foundry is the metal hall]. It is a figure on the kind's Def, 0 for every other, so a pack of Defs can give a smelter of its own one.
  - **A clean-up takes half of both** [A]: it is the only thing that shifts the metals, so old mining land stays a little poor until somebody pays.
  - *The chemistry* [A, a simplification]: soot and sulphur wash out within weeks to years, while lead, cadmium and arsenic stay in soil
    for centuries.

  With all of it on one tile, and nobody cleaning up [sum]:

  | What smokes | After 5 years | 10 | 15 | 50 | Harvest lost there at 15 |
  | --- | --- | --- | --- | --- | --- |
  | A metal mine | 0.14 | 0.20 | 0.23 | - (dug out by 15) | 12 in 100 |
  | That mine, dug out at 15 years, ten years later | - | - | - | - | 4 in 100 (0.08 left, 0.06 of it for good) |
  | A mill or yard | 0.13 | 0.17 | 0.19 | 0.20 | 10 in 100 |
  | A town with two small halls, one a foundry | 0.07 | 0.09 | 0.11 | 0.14 | 5 in 100 |
  | A city with three large halls, one a foundry | 0.39 | 0.55 | 0.61 | 0.78 | 31 in 100 |

  **Only our own smoke fades**: Industry keeps two figures for each tile it has smoked on, soot and metals, so the game's pollution, a
  crashed ship's or your own is never cleaned by it. When a tile holds less than we put there (you cleaned it), both drop in proportion.
- **How it is written** [C, the gotcha above]: only on ground whose biome allows pollution (`PrimaryBiome.allowPollution`), with our own clamp on `Tile.pollution` and the game's `Notify_TilePollutionChanged`, never its
  flood or its messages. **A tile with a map of the player's is warned first** (the record's "told first"): once, a quadrum ahead, a
  letter saying which place and from which way; only then does the game's own `PolluteWorldAtTile` dirty that map, so its ground shows it as
  the game would. **It must go on the map**: a tile with a map has its world figure written over by the map's own total [C, `PollutionTick`].
- **It can bring noxious haze to your home** [C]: with Biotech, the game counts pollution on the tiles **within 4 of a colony** and, from a small
  amount up, lets noxious haze come now and then. So a place within 4 tiles of your home is warned of when it is founded, not only when
  its smoke reaches your tile, and the setting's text says so. The game sends the haze, by its own rule; we send none.
- **What follows, with no new code**: the living economy's harvest falls by its tile's pollution (`EconomyRule.HarvestShare`), so **a
  factory town can starve itself** (IN42), and land quality reads pollution already (`LandQualityRule`).
- **Without Biotech** the figure is the same [C]: `Tile.pollution` is the base game's and is saved; only its drawing and the haze need
  Biotech. The harvest reads it either way.
- **A clean-up is a choice** (IN45): a town whose harvest has fallen by a tenth to its tile's pollution may choose `CleanUp` [A: the figure],
  paid from its purse, taking a year, lowering its tile's figure by half. Told as any choice is.

#### What piece 8 settled

Built 27 Dec 2026, Industry 0.9.0 and Framework 0.912.0: `Smoke.cs`, and the Framework's `SmokeBook`. Each is the agent's [A], for the owner to revise.

| Question | What was built |
| --- | --- |
| **How much smoke for how much work** | A place by what it gave of what it could; a hall by how its inputs were met. A place shut, or a hall with nothing to work with, is clean |
| **When** | Once a quadrum each, in the hour its number falls in, so the world's smoke is spread over the quadrum and nothing waits in a save |
| **As the game's machines** | Four times light: 80 wastepacks a quadrum from a mine at full work, where light is 20 (a wastepack is 0.0005 of a tile [C]) |
| **On your own map** | The game's `PolluteWorldAtTile` is **not** used after all: it dirties a map's whole figure again in new cells at each call [C, `PolluteMapToPercent`], so small smoke would have grown out of hand. Ours pollutes only what is added, inward from the edge facing the source, and keeps no figure of it: what is on your map is yours to clean |
| **Without Biotech** | Your tile is treated as any other, with no letter: no map shows pollution then |
| **The letters** | One for each source and home, a quadrum ahead. A second kind when a place that smokes is founded within 4 tiles. Both under one setting |
| **A clean-up** | 400 silver and a year, at a town's ordinary pace. It scores how many times over a tenth of the harvest is lost, so it goes before a new hall or place, and before enlarging one at twice that |
| **Ground that takes none** | Sea, and a biome that allows no pollution: what blows there is gone |

**The replay** (the owner's 21 years, 469 towns, a town's own halls on its own tile only; the harvest lost is reported, not taken from its output):

| Setting | Year | Half the towns lose at most | Nine in ten | The worst | Lose a tenth or more | Clean-ups by year 21 |
| --- | --- | --- | --- | --- | --- | --- |
| Light | 5 | 0.5 in 100 | 0.9 | 1.2 | 0 | |
| Light | 10 | 1.3 | 2.8 | 4.1 | 0 | |
| Light | 20 | 1.8 | 5.9 | 10.8 | 2 | 1 |
| As the game's machines | 10 | 5.1 | 10.6 | 16.5 | 59 | |
| As the game's machines | 20 | 6.9 | 12.1 | 27.1 | 111 | 395 |

So light is light, as the owner asked, and a clean-up is an old factory city's affair; the harsher setting makes it a regular part of the world. Metals are
under 1 in 100 of it: few towns run a foundry.

### 9. Wasters' salvage and caravans at a place (IN44)

- **Wasters' yards** [IN44]: a town of a waster faction (the game's pirate-kind factions that `TownKinds` gives people, read by their
  Def's categories, never by name) leans to salvage yards: its score for one is doubled [A]. **They take what lies on their own land**
  (junkyards, stockpiles, abandoned places) [O, card `wi4-wasters`]; taking other towns' waste across hostility waits for slice 6's dealings.
- **A caravan at a place** [O, card `wi4-visit`: "See and trade"]: **sees** it (survey, inspect), and **trades** with it as with a small settlement of its
  town's faction: the place's family only, at its town's price, from a stock by the place's output, through the game's own trade window
  and a trader of our own, as town shops have (`TownShopTrader`). It sells goods the game already has, so `config/trade-stock.json`,
  a row an item, needs none. Goodwill and hostility are the town's. An abandoned place may be
  stripped for a share of its salvage, once. **Attacking a place, or walking it on a map, is slice 7.**

#### What piece 9 settled

Built 27 Dec 2026, Industry 0.10.0, Framework 0.913.0 and Signals and Society 0.563.0: `PlaceTrade.cs`, and the Framework's `ITownPricedTrader`. Each is
the agent's [A], for the owner to revise.

| Question | What was built |
| --- | --- |
| **Who is a waster** | A faction at least half of whose people carry the gene for pollution stimulus, so another mod's wasters lean too. The game's own are 72 in 100. Their towns' land, prices and silver are as anybody's |
| **What leaning does** | Doubles what a yard is worth to the town, against its line and against its other choices. **The world's cap still goes by the place's own worth**, so a leaning town pushes no better place out |
| **Abandoned places** | Count as salvage for a leaning town, 0.6 on the day its people left, falling to nothing over the year: enough for a yard in the first half. The old place goes as the new one is founded. A stripped one is left alone |
| **How much a place sells** | Goods worth what it gave its town last quadrum, up to 2,000 silver: about 635 for the replay's average place. Two quadrums pass between stocks, so a caravan that always comes buys at most half of what it gives. The town's own sums do not notice |
| **Which goods** | A mine: what it digs, a quarry as blocks. **A salvage yard: steel and components, not its family's goods**, since that family is mostly relics and waste packs. A farm or mill: four of its family's goods that come by the heap, drawn by how common they are; never people's meat or leather |
| **Buying from you** | Nothing. A mine is no market, and what a caravan brings has the town itself to go to. The trade window's own list of what a trader takes still names the few goods the place has, since the game asks one question for both |
| **A silver mine** | Sells nothing: silver for silver is no trade. Its button says so |
| **Stripping** | At once, by anybody who can work: the travel is the price. 30 in 100 of what the place cost to open (180 silver of a 600 silver place), falling evenly to nothing over its year |
| **Prices** | The town's own, by family, through the one place a price is asked for. The negotiator counts as at a town |

## Settings

Told to the owner with the build, as every setting change is (`scripts/mod-settings.py changes`).

| Setting | Mod and section | Default | What it does | Label |
| --- | --- | --- | --- | --- |
| **Places on the world map** | D'thorga Industry, Places | 40 (0 to 100; buttons 20, 40, 80) | How many places every faction may have together. 0: none are founded | [O] |
| **Halls and places pollute** (new; the record's "Halls pollute" was never built) | D'thorga Industry, Smoke | Light (off, light, as the game's machines) | Whether, and how much, halls and places dirty their tile and downwind | [O] light; [A] one setting for both |
| **Smoke warns before reaching your home** | D'thorga Industry, Smoke | On | The letter a quadrum before smoke falls on a tile with your map | [A] |

No setting decides physics or identity; the cap is a player preference, the smoke a risk with its own switch, as the shared rule asks.

## Saves and removal

| Case | What happens |
| --- | --- |
| Added to a running game | No place exists until a town chooses one at its next look; the first quadrum only watches (IN13) |
| An older save of ours | Loads unchanged: no places, no surveys |
| Cap lowered while playing | Places over it stay until they close by themselves; nothing new opens |
| Territory switched off | Places stand but give nothing, shut, with the reason on their inspect text; none is founded |
| Removing D'thorga Industry | Its places go with it: no world object of ours is in the save. Prices and trips go back to what towns make by themselves at the next quadrum |
| Saved and loaded | The marks are made again from their lines; nothing is judged until territory is worked out |
| Removing the Framework | Industry needs it; removed together |

**Save growth** [sum]: 40 places at about 200 bytes, the surveyed tiles at 4 bytes each, and our own soot and metals on
each smoky tile (halls' towns and places, with their downwind neighbours: about 2,500 tiles at about 16 bytes): under 50 KB, in a save of 372 MB.

## Performance

`src/PhobosRadio/AGENTS.md`: performance first. **The cost is written before the build; every figure here is an estimate [sum] until
`perf.py` measures it on the owner's colony, after asking and with the game saved.**

| Work | When | How much |
| --- | --- | --- |
| Every tick, every frame, with the world map closed | Never | Nothing: no tick override, no ticking comp |
| The world map open | Each frame, by the game | 40 icons more beside the owner's 577 world objects: the game's own drawing |
| Siting a place | When a town's choice is scored: ordinary, every two years, so about 59 looks a quadrum, about one an in-game hour [sum: 469 towns / 8 quadrums] | Its land within 12 tiles ranked by facts already in memory (at most about 470 tiles, each a few reads); at most one new sheet a look [A] |
| What a place gives | The quadrum's pass, its first step | One sum a place: 40 |
| Running down | The same pass | One subtraction a place |
| Smoke | The same pass, spread over the hours after it [A] | Places: a tile and at most its six neighbours, 280 writes. **Halls: the larger part**, some 788 halls in the replay, so up to about 2,500 tiles. The renderer is told once a world layer, not once a tile, if the game allows it [to read at the build] |
| Land moving | `Territory.Changed`, at most once a game hour | One `HolderAt` a place: 40 array reads |
| A survey | On the player's order | One sheet, already kept |

- **The cap is the performance limit** [O: about 40, a setting]. At 100 every figure above is two and a half times larger and still small;
  the recording is taken at 40 and, on the owner's yes, at 100.
- **Before and after** with `perf.py` on the owner's colony, on their yes: world map closed, world map open, and across one quadrum's
  turn. The figures go into this record.

## Replay checks

`python scripts/economy-replay.py` already runs families and deals over a save's past (slice 1). Slice 4 adds places to it, through
the same rules (`IndustryPlaceRule`), before anything ships:

| Check | What must hold | How |
| --- | --- | --- |
| **Places founded** | By kind and faction, over the save's past; the cap reached or not, and when | `economy-replay.py totals`, a new places table |
| **Places closed for better ones** | How many a quadrum once the cap is reached, and that none swaps back within a few years | The same table, with `--sweep` on the margin |
| **No silver from nothing** | The world's total output with places equals it without, every quadrum | A replay check that fails the run |
| **Hard times unchanged** | The share of towns in hard times stays where slice 1's replay has it (48 of 469 when it was measured) within a few towns | `--sweep` on the place share figure |
| **Running down** | Over 15 years of past or a run forward, mines close and abandon as their deposits say, warned four quadrums ahead | A run forward, `--set` the years |
| **Smoke** | How much a town's harvest falls to its own and its neighbours' places and halls, by setting (off, light, as the game's machines), after 5, 10 and 20 years, and how much of it is metals that stay | `--sweep` on the smoke and fading figures |
| **Places near home** | How many stand within 50 and 75 tiles of the colony, with and without a kept share | The places table, a distance column |
| **Places against halls** | How many towns choose each, so that places do not crowd halls out, nor halls places | The works table, `--sweep` on the place's score and its 600 silver |
| **No shortage made by a place** | A town's lack of any other family does not rise in the quadrum its place opens | A replay check that fails the run |
| **Land moving** | `war-replay.py` counts how many places would have changed hands in the World War's replay | A column in its towns-changing-hands table |

**A replay shows what a rule does with a history, never that it works in play** (the war replay's own warning).

## Test rows

Proposed for `docs/development/in-game-test-pass.md`, numbered when built, each with its `Seen.Note` key in `config/test-evidence.json`
(`src/AGENTS.md`):

| Row | What it checks | Seen note [A] |
| --- | --- | --- |
| A | **A town opens a place on its own land**, and its reason is told: after a quadrum's turn, a mine, farm, mill or yard on the world map inside its faction's shading, with its inspect text and reason | `industry.place-founded` |
| B | **The cap holds, and the weakest place makes way**: with the setting at 20, no more than 20 places stand; a new one closes the weakest, and the radio log or its town's card says which and why | `industry.place-made-way` |
| C | **What a place gives** shows on the Ledger's Industry page: its town makes more of the family and lacks less; its total output is unchanged | `industry.place-sums` |
| D | **A place changes hands with its land**: a town taken in a war, its place's owner the new holder at the next working-out | `industry.place-land-moved` |
| E | **A mine runs down**: the warning four quadrums ahead, then an abandoned mine that is gone a year later (dev action to age it) | `industry.place-run-down` |
| F | **A survey**: a caravan with a miner stays a day; the tile shows its ore and years | `industry.place-surveyed` |
| G | **Smoke falls downwind**, and the letter comes before it reaches your home's tile | `industry.place-smoke` |
| H | **A caravan trades at a place**: only its family, at its town's price | `industry.place-trade` |
| I | **Saved and loaded**: every place is back with its town, stage and years, none shut or passed on by the load; a caravan on its way to one still arrives | `industry.place-reloaded` |

The owner's verdicts go in through `python scripts/test-pass.py apply`.

## Development actions

- **Industry: open a place here** (the selected tile, for its land's town), to test siting and art without waiting for a choice.
- **Industry: age this place a year**, for rows E and G.
- **Industry: list places**: every place, its kind, town, stage, depth and smoke, in the log.

## The owner's answers (18 Dec 2026)

The six cards, answered by card the same day [O]. The options not taken are kept, so a choice can be looked at again.

| Card | Question | Answer | Not taken |
| --- | --- | --- | --- |
| `wi4-land` | Which land may a town put a place on? | **Only the town's own land**, and "We need to fix the longstanding issue of borders/territory not filling out in-between the towns/cities/factions/etc, with some exceptions, of course." | Any of its faction's land; its faction's land within 10 tiles |
| `wi4-land-lost` | When the land under a place changes hands? | **It passes to the land's new holder** | Shut until the land returns; abandoned at once |
| `wi4-output` | How does a place add to its town's goods? | **It moves part of the town's output into its family** | Adds on top within the 25 in 100; both |
| `wi4-cap-full` | When the world's places are at the cap? | **The weakest place closes for the better one** (the agent leaned to waiting): [piece 3](#3-the-place-on-the-world-map-dthorga-industry-with-one-framework-contract) | It waits, with its reason kept; each faction its share |
| `wi4-visit` | What may your caravan do at a place in this slice? | **See and trade** | See only; see, trade and enter on a map now |
| `wi4-wasters` | What may a waster camp's salvage yard take? | **What lies on its own land** | Other towns' waste too, despite hostility |

**Territory filling in between towns** (the owner's words with `wi4-land`). This is territory's work, not slice 4's, and it comes
before slice 4's founding (piece 4): a town may found a place only on its own land, so the land that stays nobody's is the ground no
town can use. Since Framework 0.699.0 and 0.717.0, territory fills gaps up to about 6 tiles across, joins near towns of one faction
within 20 steps, and gives a faction pockets of 30 tiles or fewer ([TE5](territories.md#the-rows)). **The owner sees land still not
filling out between towns, factions and cities.** What "with some exceptions" means (impassable ground, the sea, the wild land between two
factions' borders, pirates' short reach) is the owner's to say. **Counted and designed the same day**, in [the territories
record](territories.md#filling-between-towns-and-factions-18-dec-2026): 86 land tiles in 100 are nobody's on the owner's newest save
(`war-replay.py land`), a wider join cannot fill between two factions, and TE18 (sharing each gap to the nearer town) and TE19 (enclosed
ground and water) are answered by the owner's four `te-fill-` cards and wait for their go.

## The two cards of 23 Dec 2026

Answered by the owner on D'thorga Companion's Decisions page the same day [O]. The options not taken are kept, so a choice can be looked at again.

| Card | Question | Answer | Not taken |
| --- | --- | --- | --- |
| `wi4-near-share` | Should some of the world's 40 places be kept for towns near your colony? | **Keep 10 of the 40 for towns near you** (a quarter of whatever the cap is) | The best places win, wherever they are; no kept share but 80 places |
| `wi4-smoke-fades` | Should the smoke that halls and places put on the land slowly fade again? | **The soot fades, the metals stay** (the agent leaned to all of it fading) | It all slowly fades; it stays until cleaned up; it stays, but only places smoke |

**The pictures** are not a card: they go to the owner's Picks page (requests in
`assets/phobos-framework/requests/night-42-icons.json` and `assets/phobos-sounds/requests/night-42-sounds.json`). **The run of 23 Dec 2026 stopped
early**: both wordings of the mine are drawn, and one of the farm's four. The other 31 wait for the graphics card to be free.

## What another game would need

The rule is game-free: places with a kind, a position, a size and an owner; a ground sheet; a land map; a wind. **A next game supplies**
its land (a region's holder), its ground (what a place can dig or grow), its wind or none, and a place to show. Project Zomboid's
farms and scrapyards around a survivor camp would fit it [A]; only the world object and the pollution writing are RimWorld's.

## What waits on what

| Piece | Waits on |
| --- | --- |
| 1, the rule | Built, Framework 0.866.0 |
| 2, the kinds | Built, Industry 0.3.0; their pictures wait for the owner's picks |
| 3, the place and the cap | Built, Industry 0.4.0 and Framework 0.868.0; shown on screen once the owner has picked the pictures |
| 4 | Built, Industry 0.5.0 and Framework 0.875.0 |
| 5 | Built, Industry 0.6.0, Framework 0.907.0 and Signals and Society 0.560.0 |
| 6 | Built, Industry 0.7.0, Framework 0.909.0 and Signals and Society 0.561.0 |
| 7 | Built, Industry 0.8.0, Framework 0.911.0 and Signals and Society 0.562.0 |
| 8 | Built, Industry 0.9.0 and Framework 0.912.0 |
| 9 | Built, Industry 0.10.0, Framework 0.913.0 and Signals and Society 0.563.0 |
| The recording | The owner's yes, the game saved first |
