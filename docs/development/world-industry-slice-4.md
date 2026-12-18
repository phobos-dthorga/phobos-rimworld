# World industry, slice 4: places (18 Dec 2026)

**Status (18 Dec 2026):** a plan only; nothing of it is built (the owner, 18 Dec 2026: "Plan only, no building"). It plans slice 4 of
[world industry](world-industry.md#slices-proposed-a), **"Places"**: mines, farms, mills and salvage yards as places on the world map, and
smoke (IN24, IN28 to IN32, IN42 to IN45). **It waits on slice 3** (the initiative kit and D'thorga Industry, [its plan](world-industry-slice-3.md))
for everything, and **on slice 2** ([its plan](world-industry-slice-2.md)) for a place's goods to reach other towns. **The owner answered
its six cards the same day** ([the owner's answers](#the-owners-answers-18-dec-2026)): five as the agent leaned, and one not: **at the cap,
the weakest place closes for the better one**. With the first answer the owner asked for territory to fill in between towns.

**The answer first.** Slice 4 is **nine pieces**, built in this order, after slice 3:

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
or ours on 18 Dec 2026; **[sum]** worked out by hand; **[I]** the agent's inference.

## Read this first

- **Nothing here is built, and it cannot start before slice 3.** A place is founded by a town's choice, and choices are slice 3's kit
  (`PhobosInitiativeDef`, `InitiativeWorker`, `GameComponent_PhobosInitiatives`, in D'thorga Framework's `Initiatives/`, as slice 3's plan
  names them [A, that plan's]). Place kinds, their art and the world object live in **D'thorga Industry** (`mods/PhobosIndustry`,
  `src/PhobosIndustry`), which slice 3 starts.
- **A place's goods reach other towns only once slice 2 is in.** Until then a place feeds its own town's sums (watch only, as slice 1 is),
  and nothing moves a price, stock or trip. Slice 2 decides those from the town's sums; slice 4 never touches them (agreed with slice 2's
  session, 18 Dec 2026).
- **Places stand only on their faction's land** [the task, IN24]: `Territory.HolderAt(tile)` must be the town's faction. **With territory
  switched off or standing down for RimPacts** (`Territory.On` false), no place is founded at all [A]: there is no land to read, and a
  place on nobody's ground would be the very thing the rule forbids. The setting's text says so.
- **Gotcha: the game's world pollution call talks and spreads** [C, `WorldPollutionUtility.PolluteWorldAtTile`]. It posts a message for
  every tile without a map it dirties, floods outward when a tile is full, and dirties a loaded map's ground at once. A light figure
  each quadrum on 40 places would be 40 messages a quadrum. **So slice 4 writes the tile's figure itself**, clamped, and tells the game's
  world renderer, and calls the game's own function only for a tile that holds a map of the player's, after the warning (piece 8).
- **No maps in this slice.** A place is a mark on the world map, as Vanilla Outposts Expanded's outposts are: nothing rests or sleeps
  ([places that sleep](places-that-sleep.md) has nothing to do yet). Walking a mine on a real map is slice 7; then it rests by PS3 and,
  emptied, sleeps by `ps-camps`.
- **It never sends a threat** (`src/AGENTS.md`, the storyteller rule; IN6). A place is never a raid's reason or target in this slice; wars
  aiming at places are IN50, slice 6.
- **Nothing from nothing** (IN11, IN38). A place is where a town's own people work; it changes **what** the town makes, by the ground
  it stands on, not **how much** silver the world holds [O, card `wi4-output`].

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
| Slice 3's kit | `world-industry-slice-3.md` [A, not built] | Choices, scores, purses, stages, reasons kept and told; a choice's end hands over to us |
| Slice 2's goods on the move | `world-industry-slice-2.md` [A, not built] | Deals carry a place's family onward; a lost shipment is an `IndustryShortfall` |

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

Game-free, with tests in `tests/PhobosFramework.Rules.Tests/IndustryPlaceRuleTests.cs`. It answers:

| Question | Input | Answer |
| --- | --- | --- |
| **Where may this town put this kind?** | The town's land tiles (from territory), each tile's ground sheet, the kind's wanted yields, places already standing | The best tile and its score, or the first reason none will do ("no metal country within its land", "every good tile taken") |
| **What does it give?** | The tile's yield share, the kind's family, the town's output and people, the stage reached | A share of the town's output moved into the family (piece 5) |
| **How big is the deposit?** | Hills and ore richness (IN25), the kind's years (5 to 15, IN29) | Its size in quadrums of work, fixed at founding and saved by name (IN30) |
| **How deep is it now?** | Size, quadrums worked | Its output share falling as it goes deeper; the quadrum the warning is due, four before the end |
| **Where does its smoke go?** | Kind's smoke figure, the wind from, the tile's neighbours' bearings | The tile itself and its downwind neighbours, each with its share (piece 8) |

- **The score** [A]: the kind's yield on the tile times its ground sheet share, less a step for each tile of distance from the town, so a
  place stands near its town on good ground. A tie falls to the lower tile number, so nothing is rolled (IN3).
- **Every figure on a rules Def**, `PhobosIndustryPlaceRulesDef`, as territory's are, so a pack of Defs can tune them. Tests hold the
  edges: no land, every tile taken, a deposit at its last quadrum, a calm wind, a place on the colony's border.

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

### 3. The place on the world map (D'thorga Industry, with one Framework contract)

`WorldObject_PhobosIndustryPlace` [A], one `WorldObjectDef` in Industry, after `WorldObject_PhobosPowerStation`'s pattern.

- **Saved** (Scribe keys prefixed `PhobosIndustryPlace_`, pinned by a test as slice 3 pins its own): the kind, the owning town (its world
  object), its faction, the stage reached and when, the deposit's size and quadrums worked, **the ore by name** (IN30), the tile's survey
  state, and, once abandoned, the tick it was left. About 200 bytes a place [sum].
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
- **Saves and removal**: the place is a world object of Industry's own Def, so **removing D'thorga Industry with places standing leaves
  the game an object it cannot load**. Industry's uninstall step, through the Framework's uninstall sweep, removes every place first and
  says how many; the README says to run it first. An older save of ours holds no places and loads unchanged.
- **The save check**: `config/checks.json` gains `industry-place-on-held-land` (a standing place's tile is held by its faction, or the place
  is shut, piece 4) and `industry-place-has-town` (its town still exists, or it is abandoned), read by `query-save.py checks`.

### 4. Towns found places (D'thorga Industry: a choice in slice 3's kit)

One `PhobosInitiativeDef` per kind, `OpenPlace` [A], with an `InitiativeWorker` that scores it from facts the kit already keeps:

- **The cause**: the town short of the kind's family against its usual (IN13) for two quadrums, or a partner short of it (slice 2), and
  its land holding ground for it (piece 1's siting). **Why not** is kept too: "would open a mine; 340 silver short", "no metal country on
  its land".
- **Where**: **only on land the town itself holds** (`Territory.TownAt(tile)` is the town) [O, card `wi4-land`], not occupied
  (`Territory.Occupied` false), not a tile with a settlement, site or place on it. Ground sheets are asked a few an hour, by the budget
  the sheet already keeps (one an hour with Realistic Ore Generation); a choice whose sheets are not ready waits a quadrum and says so.
- **Paid** from the town's purse (slice 3's `TownPurses`), one piece of work at a time (IN4). **Its stages are slice 3's**, by dates;
  **its end spawns the place** (slice 3's suggestion: "the kit never needs to know about world objects"). Given up when its cause goes,
  a war reaches it or its land is lost, with the reason told (IN1).
- **When land moves** (`Territory.Changed`, or the version moving at the quadrum's pass): a place whose tile is no longer held by its
  faction **passes to the town that now holds the land**, as a town's capture does [O, card `wi4-land-lost`]; a tile held only until the
  peace shuts the place (it gives nothing) until the land returns or the peace settles it. Told once in the radio log, as broken deals are.
- **Fallen town**: its places are abandoned at once (piece 6).

### 5. What a place gives (Framework sums; Signals and Society's pass)

- **Its town's output is not raised; part of it is moved** into the place's family [O, card `wi4-output`]. A mine of share 0.6 on a town
  of 8,000 silver moves up to the kind's figure (about 8 in 100 [A]) of that output into metals, at its stage's share and its depth. The
  town's total is the same, so the world holds no new silver (IN11, IN38). **The gain is the ground**: a town short of metal makes some of
  its own, and its lack (IN12) falls.
- **Where**: `IndustryTownFacts` gains `Places`: each place's family and share, added by the pass's first step (`IndustryWorld.SumTowns`).
  `GoodsTownRule.Makes` moves the share before the halls' cap is applied, so halls and places together stay within the 25 in 100 [A]. One sum
  a place a quadrum.
- **5b, beyond its town (waits on slice 2)**: a place's family is in its town's `Makes`, so slice 2's deals carry it to other towns with
  no further code: its parties' manifests (`GoodsManifestRule`, `GoodsManifest`, slice 2's piece 4) and trips sent where deals are due
  (`TripDemandRule`, piece 5); a lost shipment is slice 2's `IndustryShortfall`. **Slice 4 adds no price, stock or trip of its own.**
- **Watch only until slice 2**: before slice 2 is in, the place's share changes only the Ledger's Industry page and the replay.
  `tests/test_world_industry_watch_only.py` stays true for slice 4's own code.

### 6. Running down, abandoning, salvage (IN29, IN30, IN32)

- **A mine's deposit** is fixed at founding: 5 to 15 game years by hills and richness (IN25, IN29 [O]); its share falls a little each year
  as it goes deeper [A: to three quarters at its last year]. **Warned four quadrums ahead** [O: "a year ahead"]: in the inspect text, the
  Ledger, and once in the radio log for a town you have heard from.
- **With Realistic Ore Generation**, its own running-down is read where it has one, never a second set (the record's rule); if its answer
  is not to be had, ours stands.
- **At its end** the place becomes an **abandoned place** of the same tile for one year (IN32): salvage and waste, which a waster camp or a
  salvage yard may take (piece 9), and which your caravan may strip (card `wi4-visit`). Then it is removed, and its tile may hold another.
- **A town may close a place** that has lost money three quadrums (IN1's end), through the kit.

### 7. What you know (IN28, the owner's "roughly known; a survey gives figures")

- **Without a survey**: a tile's inspect line says what is plain to see, from the sheet: its rock and hills, and **"metal country"**,
  **"good farmland"**, **"timber"** or **"scrap lies here"** where its leading yield is high [A: the words]. A place's inspect text gives its
  kind and owner but not its years.
- **A survey gives figures**: the leading ore and its share, the deposit's years, the other yields. **Three ways** [O]: **on foot**, a
  caravan with someone of Mining 6 or more staying a day on the tile [A: the skill and the day]; **from the air**, an aircraft of
  ours or Vehicle Framework's passing over [A: read by name, optional]; **from a satellite picture**, where the satellites kit can take one
  (optional, through its own service). One button on the caravan, greyed with its reason (IN36).
- **Saved**: the surveyed tiles, a list of tile numbers in Industry's game component. A survey of a tile never expires: the ground does
  not change (IN31 says the game decides it).
- **With Realistic Ore Generation**, its own surveys stand in for ours (the record's rule): our button says so and opens nothing.

### 8. Smoke (IN42, IN43, IN45)

- **Who smokes**: mines, mills and salvage yards, and slice 3's halls [O: "light"]. Farms do not. The setting **Halls pollute: off, light,
  as the game's machines** (light) covers places too [A: one setting, renamed **Halls and places pollute**]; it is the record's, so the
  owner is told of it with the build.
- **How much**: light is a small figure on the place's tile each quadrum [A: 0.01 a quadrum at full work], so a mine dirties its own tile
  over years, not quadrums. **Downwind** [O]: the tile's downwind neighbours take a share by `PrevailingWindRule.Downwind` of their bearing,
  from the sheet's `WindFrom` (Planetsmith's where it has one, our latitude belts where not). A calm or a crosswind neighbour takes none.
- **How it is written** [C, the gotcha above]: our own clamp on `Tile.pollution` and the game's `Notify_TilePollutionChanged`, never its
  flood or its messages. **A tile with a map of the player's is warned first** (the record's "told first"): once, a quadrum ahead, a
  letter saying which place and from which way; only then does the game's own `PolluteWorldAtTile` dirty that map, so its ground shows it as
  the game would.
- **What follows, with no new code**: the living economy's harvest falls by its tile's pollution (`EconomyRule.HarvestShare`), so **a
  factory town can starve itself** (IN42), and land quality reads pollution already (`LandQualityRule`).
- **Without Biotech** [the record: pollution needs Biotech to show]: the tile figure is still written and still read by the harvest, but
  nothing is drawn. To check at the build whether the game keeps `Tile.pollution` without Biotech [I: the field is base-game, the drawing
  Biotech's]; if not, Industry keeps its own figure per tile for the harvest alone.
- **A clean-up is a choice** (IN45): a town whose harvest has fallen by a tenth to its tile's pollution may choose `CleanUp` [A: the figure],
  paid from its purse, taking a year, lowering its tile's figure by half. Told as any choice is.

### 9. Wasters' salvage and caravans at a place (IN44)

- **Wasters' yards** [IN44]: a town of a waster faction (the game's pirate-kind factions that `TownKinds` gives people, read by their
  Def's categories, never by name) leans to salvage yards: its score for one is doubled [A]. **They take what lies on their own land**
  (junkyards, stockpiles, abandoned places) [O, card `wi4-wasters`]; taking other towns' waste across hostility waits for slice 6's dealings.
- **A caravan at a place** [O, card `wi4-visit`: "See and trade"]: **sees** it (survey, inspect), and **trades** with it as with a small settlement of its
  town's faction: the place's family only, at its town's price, from a stock by the place's output, through the game's own trade window
  and our trade-stock rows (`config/trade-stock.json`, one row a kind). Goodwill and hostility are the town's. An abandoned place may be
  stripped for a share of its salvage, once. **Attacking a place, or walking it on a map, is slice 7.**

## Settings

Told to the owner with the build, as every setting change is (`scripts/mod-settings.py changes`).

| Setting | Mod and section | Default | What it does | Label |
| --- | --- | --- | --- | --- |
| **Places on the world map** | D'thorga Industry, Places | 40 (0 to 100; buttons 20, 40, 80) | How many places every faction may have together. 0: none are founded | [O] |
| **Halls and places pollute** (the record's "Halls pollute", widened) | D'thorga Industry, Smoke | Light (off, light, as the game's machines) | Whether, and how much, halls and places dirty their tile and downwind | [O] light; [A] one setting for both |
| **Smoke warns before reaching your home** | D'thorga Industry, Smoke | On | The letter a quadrum before smoke falls on a tile with your map | [A] |

No setting decides physics or identity; the cap is a player preference, the smoke a risk with its own switch, as the shared rule asks.

## Saves and removal

| Case | What happens |
| --- | --- |
| Added to a running game | No place exists until a town chooses one at its next look; the first quadrum only watches (IN13) |
| An older save of ours | Loads unchanged: no places, no surveys |
| Cap lowered while playing | Places over it stay until they close by themselves; nothing new opens |
| Territory switched off | Places stand but give nothing, shut, with the reason on their inspect text; none is founded |
| Removing D'thorga Industry | **Run its uninstall step first**: it removes every place and says how many. Without it, the save names a world object Def that is gone |
| Removing the Framework | Industry needs it; removed together |

**Save growth** [sum]: 40 places at about 200 bytes, the surveyed tiles at 4 bytes each, and our own pollution figures without Biotech
at most for the places' tiles and their downwind neighbours: under 20 KB, in a save of 372 MB.

## Performance

`src/PhobosRadio/AGENTS.md`: performance first. **The cost is written before the build; every figure here is an estimate [sum] until
`perf.py` measures it on the owner's colony, after asking and with the game saved.**

| Work | When | How much |
| --- | --- | --- |
| Every tick, every frame, with the world map closed | Never | Nothing: no tick override, no ticking comp |
| The world map open | Each frame, by the game | 40 icons more beside the owner's 577 world objects: the game's own drawing |
| Siting a place | When a town's choice is scored: ordinary, every two years, so about 59 looks a quadrum, about one an in-game hour [sum: 469 towns / 8 quadrums] | Its land's tiles already sheeted, the rest asked a few an hour at the sheet's budget; at most 12 candidate tiles a look [A] |
| What a place gives | The quadrum's pass, its first step | One sum a place: 40 |
| Running down | The same pass | One subtraction a place |
| Smoke | The same pass | A place's tile and at most its six neighbours: 280 tile writes at most, a quadrum |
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
| **Hard times unchanged** | The share of towns in hard times stays where slice 1's replay has it (48 of 469 on the newest save) within a few towns | `--sweep` on the place share figure |
| **Running down** | Over 15 years of past or a run forward, mines close and abandon as their deposits say, warned four quadrums ahead | A run forward, `--set` the years |
| **Smoke** | How much a town's harvest falls to its own and its neighbours' places, by setting (off, light, as the game's machines) | `--sweep` on the smoke figure |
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

## What another game would need

The rule is game-free: places with a kind, a position, a size and an owner; a ground sheet; a land map; a wind. **A next game supplies**
its land (a region's holder), its ground (what a place can dig or grow), its wind or none, and a place to show. Project Zomboid's
farms and scrapyards around a survivor camp would fit it [A]; only the world object and the pollution writing are RimWorld's.

## What waits on what

| Piece | Waits on |
| --- | --- |
| 1, the rule | Nothing: can be built and tested first, after slice 3's go |
| 2, 3, 4 | **Slice 3**: D'thorga Industry, the kit, purses, stages. Piece 4 also waits on **territory filling in between towns** (the owner's note with `wi4-land`) |
| 5, its town's sums | Slice 3's pass; slice 1 (built) |
| 5b, other towns | **Slice 2**'s pieces 4 and 5: `GoodsManifestRule` and `TripDemandRule` (the owner answered its six cards on 18 Dec 2026) |
| 6 to 9 | Pieces 3 to 5 |
| Art for 2 and 3 | The owner's go for the graphics card, then a card per picture |
| The recording | The owner's yes, the game saved first |
