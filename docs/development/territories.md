# Territories of ours (15 Dec 2026)

**Status (18 Dec 2026):** part (a) is built (Framework 0.695.0, Signals and Society 0.482.0): TE1 to TE16, the land, its picture and
button, the inspect line, the news and the service, [as built](#as-built-framework-06950). The gaps between a faction's own land are
filled since Framework 0.699.0 ([TE5](#the-rows), the owner's go of 15 Dec 2026; [the replay's figures](#filling-the-gaps-framework-06990)), and near towns of one faction are joined since 0.717.0 ([the owner's card](#joining-near-towns-framework-07170)). Part (b), fronts and tension on land (TE17), is built
too: [the war replay](#the-war-replay-15-dec-2026) came first (Framework 0.698.0, with TE17's rules) and moved TE17's wild land from 6 steps to
20, and since Framework 0.718.0 the working-out says which towns' land faces which, read in the game by Signals and Society's `WarFronts`,
`WorldWarKeeper` and `WarTensions` through `Territory.Faces` and `Territory.SharedBorder` (carried into main with Framework 0.721.0 and Signals
and Society 0.495.0, 16 Dec 2026). Designed with the owner's seven answers by card (T1 to T7, [below](#the-cards));
**the owner gave the go to build** (15 Dec 2026), and [the hand-off](territories-handoff.md) says where things are. **Passage** (slice 7 of [client states, wars and diplomacy](client-states-wars-diplomacy.md)) is
built on it since 16 Dec 2026 (the owner's card passage-treaty, "Build it now"): [PA1 to PA12](#passage-16-dec-2026). **A home on another's land** is worked
out since the same day (the owner's card territory-land-cause): [below](#whose-land-a-home-is-on-16-dec-2026). **Filling between towns and
factions** (the owner's words with card `wi4-land`, 18 Dec 2026) is designed with the owner's four answers, and **the owner gave the go to build
it** (18 Dec 2026, after [the second look](#a-second-look-18-dec-2026)): **TE18, sharing the gap, is built** (Framework 0.786.0), replayed on
the owner's save before shipping ([as built](#te18-as-built-framework-07860)); **TE19, enclosed ground and water, is built** (Framework
0.791.0), counted and replayed before shipping ([as built](#te19-as-built-framework-07910)).

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code or a save.

## Where it came from

The owner, while answering diplomacy step 1's cards (15 Dec 2026) [O]: "We really do need to introduce land/territory as a feature and it's
something I was going to bring-up. Within RimPacts, you had the territory of each faction as a shaded, semi-transparent, area on the World
Atlas you could visibly see and monitor, and I would like to introduce this to our own mod(s) too. Additionally, it would grow/contract as
towns/colonies were captured/lost, as well." On card S5 they chose **"Own slice, passage waits"** [O]: territory gets this record of its
own, and the passage treaty is built on it.

## Gotchas first

- **The owner's world is large** [C, `query-save.py terrain` and `world` on PG24]: **590,492 surface tiles, 372,113 of them land**, and **466
  towns of 14 factions**, so about 800 land tiles for each town. Anything done for every tile is costly, and a picture of every land tile
  is over two million mesh points. **The cost section below decides most of this design.**
- **Territory is worked out, never saved** (TE10) [A]. It follows the towns that exist and who holds them, so a save holds nothing new,
  adding it mid-game is safe and removing it loses nothing.
- **It never moves a town, and never decides who owns one** [A]. Wars, our client states and the game decide that; territory only
  follows.
- **It adds no threats** [A, the storyteller rule in `src/AGENTS.md`]. Entering someone's land never brings a raid or an ambush on its own;
  what passage may do there is passage's design, under the same rule.
- **With RimPacts installed, ours stands down** [A], as our world war does: RimPacts draws its own territory, and two shadings of one
  world would disagree.
- **The picture is on from the start** [O, card T4], past the radio's rule that a costly picture starts off: the owner's call. It is
  drawn only while the world map is open, and its button hides it (TE8).
- **Fronts and tension read land** [O, card T5]: a balance change to every war of ours, so its figures (TE17) are the agent's to tune
  in play.

## What RimPacts does, in our words

Read in the decompiled copy kept in `.local/` (RimPacts 1.7, 13 Dec 2026), and described here in our own words [C]:

- **Every town is a seed** of its faction's land. From all of them at once, the claim spreads outward over the world's tiles, the
  **cheapest ground first**, as a shortest-path search does: each tile goes to the faction whose town reaches it at the least movement cost,
  using the game's own movement difficulty, and impassable ground stops it.
- **Its first 8 steps cost the same over any ground**, so a town in the mountains still holds the land around it.
- **A faction with more towns spreads more cheaply**: its cost is divided by its number of towns raised to a tuned power, held steady
  until the count changes by a set factor.
- **Pirates spread only 5 steps.** Everything else spreads until it meets a neighbour, so **the whole reachable world is someone's**.
- **Gaps are filled**: thin slivers of 3 tiles or fewer left between claims, and holes, are painted to a neighbour, and pieces cut off from
  their town are joined back.
- It keeps the **runner-up** for each tile (who would own it next), which its war paths use.
- **It is worked out away from the game's main thread**, in time slices, and drawn as two meshes for each faction: a shaded fill and a
  border line. A mesh is rebuilt only for the factions whose land changed.

## The rows

| Row | What | Label |
| --- | --- | --- |
| TE1 | **Who holds land.** Every settlement of a faction the game shows, that has towns and can treat with anyone (the factions of `Treaties.MayTreatWith`, plus pirates and other sworn enemies, who hold land but never treat), is a seed. **Your colony's homes and outposts hold land too** [O, card T7] (Vanilla Outposts Expanded's and ours, a village's reach), and so does every client state, in its own faction's colour. Sites, camps and caravans hold none. | [A]; homes and outposts [O] |
| TE2 | **The spread.** One search from every seed at once, cheapest ground first, over the surface's land tiles: each tile goes to the town that reaches it at the least cost, by the game's own movement difficulty without the season (so land does not shift each winter). Its **first 3 steps cost the same** over any ground (RimPacts uses 8; ours is smaller because reach is bounded, TE3). Impassable ground is never claimed. **Coastal water is** [O, card T6]: the sea within 2 tiles of a coastal town's land goes to that land's holder, for passage at sea later; open sea beyond is nobody's. | [A]; coastal water [O] |
| TE3 | **How far a town reaches** [O, cards T1 and T2]. A town claims land only within its **reach**, a cost budget in steps of flat ground, scored from **its size and its people** together (the owner: "a mix of its size AND people [...] a sort of score given the two"). **The score [A]**: a base by size (a village 4 steps, a town 6, a city 8, from `TownKinds`; a client state's town by its tier as a town of that size; a home or outpost of yours 4), then one step more or less for each doubling or halving of its people against that size's usual head count (the living economy's figure), at most 2 either way. So a crowded town reaches further and a dwindling one shrinks, and the figure stays one number a player can read. Beyond every reach, land is **nobody's**: wild land between nations. A reach of 6 steps covers about 127 tiles, so on the owner's world the land held is about 40,000 to 60,000 tiles, one land tile in seven or so (fewer where reaches overlap), to be counted on a copy of the save before building. | [O]; the score [A] |
| TE4 | **Where two claims meet**, the cheaper wins. A tie goes to the older town (its world object's ID), so the answer never wavers and nothing is rolled. | [A] |
| TE5 | **Gaps** [O, 15 Dec 2026: "Go ahead with filling the gaps"; the figures A]. **Nobody's land between pieces of one faction's land is theirs**: each faction's land (a holder and an owner together) is grown **3 steps** over nobody's land and shrunk back 3 (a closing), so a gap up to about 6 tiles across is filled and open wild land is not. Ground two factions' growth both reach stays nobody's, a border, as does the ground near it once shrunk; impassable ground and the sea are never filled; a town held until the peace is never joined to its holder's own land. A filled tile goes to the town whose land reached it first, the older on a tie. **Before the closing, near towns are joined** (0.717.0, the owner's card of 15 Dec 2026, "Join near towns"): two towns of one land group within **20 steps** of each other, over land no one else holds, take the lens of nobody's land between them, as wide as their distance and 0.3 of it again; towns whose land already meets, and towns held until the peace, are never joined (the owner: "Keep them apart"). Then **a pocket of nobody's land of 30 tiles or fewer** touching only one faction's land is theirs (2 until 0.699.0); a sliver between two factions is left as it is. Pieces cut off from their own town stay their town's. | [O]; the figures [A] |
| TE6 | **Captures grow and shrink it** [O]. Land follows its town's **holder**: a town taken for good, held until the peace (card T3), given to a client, founded or razed changes the land around it at the next working-out. Nothing else moves land. | [O]; how held towns look [A] |
| TE7 | **The picture** [O]. A draw layer on the surface, as the radio cover picture is (`WorldDrawLayer_PhobosRadioCover`): each faction's land shaded in its own colour (`Faction.Color`), semi-transparent, with a brighter line along every border between two holders, and nobody's land left clear. **A town held until the peace** [O, card T3]: its land in the holder's colour, paler, **faintly cross-hatched**, with the owner's border line kept, so who has it now and whose it was are both seen. The hatching is a second, textured material of ours over those tiles only, a few dozen towns at most. | [O]; the look [A] |
| TE8 | **Switching the picture** [O, card T4]. **On from the start.** A button on the world map's bottom-right row, as the game's own overlays have, with an icon of ours, hides and shows it; the choice is kept in the mod's settings, so hiding it once stays hidden. Its opacity is a setting, **Territory shading** (0.3). The button's tip says how much land is shown and when it was last worked out. | [O]; the button [A] |
| TE9 | **What a tile says.** A world tile's inspect text gains one line: "Land of {FACTION}, from {TOWN}" or "Nobody's land". Where the hook is the game's tile inspect string, to be checked with `query-code.py` before building. | [A] |
| TE10 | **When it is worked out.** Never on a timer. Marked stale when a town is founded, destroyed or changes holder (the game's world object add and remove, our war store's held towns, a client founded or taken), and at load; worked out **at most once a game hour** after that, so a war's quadrum turn that moves forty towns costs one working-out, not forty. Not saved. | [A] |
| TE11 | **Off the main thread.** The world's neighbours and movement costs are baked into plain arrays once a game (and again only if the world changes, which it does not in play); the seeds and their reaches are copied on the main thread; the search runs on a worker thread over the arrays alone, touching no game object; the result swaps in on the main thread and the picture is marked to redraw. | [A] |
| TE12 | **The service, for every mod** [A, "generic functions go to the Framework core"]. The game-free rule (the search over a graph of nodes and costs, the reach, the tie, the gap fill) in the Framework's `Rules/`, with tests; the world's side in the Framework's `WorldMap/`: `Territory.HolderAt(tile)`, `TownAt(tile)`, `Area(faction)`, `Border(a, b)` (shared edge in tiles) and `Version`. Read by anyone, decided by no one but TE6. | [A] |
| TE13 | **The gazette and the radio** [A]. A faction's land that grows or shrinks by a tenth in one working-out is world news, once: "The land of {FACTION} grows" / "shrinks", with the town that did it. Small changes are not told. | [A] |
| TE14 | **What reads it in this slice** [O, card T5]: the picture, the inspect line, the news and the service, and **fronts and tension too** (TE17). Passage keeps waiting for its own step. | [O] |
| TE15 | **RimPacts.** With RimPacts active, nothing is worked out and the button is not shown; its own overlay is the player's. Moving off RimPacts carries nothing (territory is worked out, TE10), and ours starts at the next load. | [A] |
| TE16 | **For other games** [the shared rule "build for every game from the start"]. The rule is a graph's: nodes, neighbours, a cost per node and seeds with a budget. A next game supplies its own graph (a region map, a sector grid) and seeds; only the draw layer and the hooks of TE10 are RimWorld's. | [A] |
| TE17 | **Fronts and tension on land** [O, card T5; the figures A]. **Fronts:** two towns of a war's two sides face each other when their land touches, **or across 20 steps or fewer of nobody's land** (6 in the first design; [the war replay](#the-war-replay-15-dec-2026) moved it), so wars still find each other across wild land (with bounded reach, land touches only where towns stand within about 8 to 16 steps, far fewer than today's 40 tiles). A town's strength still reaches its side's fronts by distance, as now. **Tension's Border part** counts the length of the two factions' shared border (touching edges, and edges across the same 6 steps of wild land) in place of facing towns, full at 60 edges, still worth up to 0.3. Every figure is in `WarFigures`, for tuning in play; `sea-replay.py`-style replays of a save's past wars are the way to see what the change does before it ships. | [O]; the figures [A] |

## Cost [A]

Estimated, **to be measured with `perf.py` on the owner's colony, after asking them**, before and after, and written here. **One
recording for all of territory, later** (the owner's card te-recording-te19, 19 Dec 2026): a single sitting covers fronts on land (TE17),
filling (TE18), enclosed ground and water (TE19) and the picture, with the world map open, then closed, the owner saving first; TE19 gets
no recording of its own, its share read from this one.

- **Baking (once a game):** the surface's 590,492 tiles' neighbours (up to 6 each) and movement costs into arrays: about 17 MB of memory
  held while the game runs, and one pass of the world grid at load, spread over the first frames. A world with less coverage costs
  proportionally less.
- **Working-out:** one bounded search, touching only tiles inside some town's reach (TE3): on the owner's world about 40,000 to 60,000
  tiles, each pushed onto a heap a few times. **Tens of milliseconds on a worker thread**, none of it on the game's main thread; the main
  thread's share is copying 466 seeds and swapping one array. At most once a game hour, and in practice a few times a quadrum.
- **Every tick: nothing.** Every frame with the picture off: nothing (the layer is not visible, so the game neither rebuilds nor draws it).
- **The picture on:** the mesh is rebuilt only when the land changes, about six points for each claimed tile, so 240,000 to 360,000
  points on the owner's world: within what the game's own layers draw, but **the biggest cost in this design**. It is on from the start
  [O, card T4], so the recording before and after matters most here; the game draws it only while the world map is open. With the whole world filled (card T1's second option) it would be over two million.
- **The inspect line:** one array read.
- **Fronts and tension (TE17):** a quadrum's turn reads borders from the last working-out: one pass over the border edges, counted per
  pair as the land is worked out, so no extra search.
- **Coastal water (TE2):** the sea tiles within 2 of held coasts join the search, a few thousand more on the owner's world.

## Settings, with their risk [A]

- **Show territory on the world map** (on, card T4): the same switch as the world map's button. Presentation only; no risk.
- **Territory shading** (0.3, from 0.1 to 0.6): how see-through the picture is. Presentation only; no risk.
- **Factions hold land** (on): switched off, nothing is worked out or drawn, and the service answers "nobody's" everywhere. No risk to a
  save, since nothing is saved. To be reported to the owner with the build, as every setting is.

## The cards

Seven questions, each with the agent's lean first, put by card on 15 Dec 2026 and answered the same day.

- **T1, how far land reaches** (TE3).
  - *Bounded by each town's size* (the lean): wild land between nations; about one land tile in seven held; the picture affordable;
    passage then means something only where land is held.
  - **The owner: "Bounded by town size"** [O].
  - *The whole world, as RimPacts*: every reachable tile is someone's; borders everywhere; six to nine times the picture's cost.
  - *Bounded, and the whole world as a setting*: the lean by default, RimPacts' look for those who want it.
- **T2, what sets a town's reach** (TE3).
  - *Its size* (the lean): village, town, city, from `TownKinds`; a client by its tier.
  - *Its people*: from the living economy's head count, so a town growing claims more over time.
  - *The same for every town*: simplest; land differs only by ground.
  - **The owner: "Perhaps a mix of its size AND people, even? A sort of score given the two? Or would that be unnecessarily
    complicated?"** [O]. Not too complicated [A]: both figures already exist, so it costs nothing to run; the work is in tuning. TE3 gives
    the score.
- **T3, a town held until the peace** (TE6).
  - *The holder's colour, paler, with the owner's border line kept* (the lean): you see who has it now and whose it was.
  - *The holder's, plainly*: as a town taken for good.
  - *The owner's still*: land changes only at the peace.
  - **The owner: "Holder's colour, paler, and maybe even faintly cross-thatched or similar."** [O]. TE7.
- **T4, the picture** (TE8).
  - *A button on the world map, starting off* (the lean; the radio's performance rule).
  - *On from the start*: always shown on the world map.
  - *A coarser picture as well*: border lines only, without the fill, much cheaper, offered beside the full one.
  - **The owner: "On from the start"** [O]. TE8.
- **T5, what reads territory in this slice** (TE14).
  - *The picture, the inspect line, the news and the service only* (the lean): nothing in wars or tension changes yet.
  - *Fronts too*: two towns face each other when their land touches, in place of the 40 tiles of today.
  - *Fronts and tension's border part too*: tension's border counts shared border length instead of facing towns.
  - **The owner: "Fronts and tension too"** [O]. TE17.
- **T6, the sea** (TE2).
  - *Land only* (the lean): coasters and the sea replay keep their present rules.
  - *Coastal water too*: 2 tiles of sea off a coastal town's land, for passage at sea later.
  - **The owner: "Coastal water too"** [O]. TE2.
- **T7, your colony's land** (TE1).
  - *Your homes hold land, a village's reach* (the lean): your colony is shown as a nation among nations.
  - *Your homes and outposts*: outposts (Vanilla Outposts Expanded's and ours) hold a village's reach too.
  - *No land of your own*: only factions' towns.
  - **The owner: "Homes and outposts"** [O]. TE1.

## As built (Framework 0.695.0)

Part (a), 15 Dec 2026. What differs from the rows above, and the choices the build made, each labelled.

| Where | As built | Label |
| --- | --- | --- |
| The rule | `Rules/TerritoryRule.cs`, game-free, with 29 tests (`TerritoryRuleTests`): a graph of packed neighbour arrays (`TerritoryGraph`), seeds with holder, owner, age and reach, and one map out (`TerritoryMap`: each node's seed, areas, borders) | [A] |
| The service | `WorldMap/Territory.cs`: `Territory.HolderAt`, `OwnerAt`, `TownAt`, `Occupied`, `Area`, `Border`, `Version`, `MarkStale`, and the event `Changed`. The working state is `GameComponent_PhobosTerritory`, which saves nothing | [A] |
| A large town's reach (TE3) | **7 steps**, between a town's 6 and a city's 8: `TownSize` has four sizes, the record named three | [A] |
| Reach by people (TE3) | The usual head count is the town's own kind's (`PhobosTownKindDef.people`). Whole doublings only: twice the people is a step, 1.9 times none. A reach is never below one step | [A] |
| A client's town (TE3) | Sized by its tier through `Territory.SizeOf`, which Signals and Society fills: a tribe a village, a realm and a state a town, a commonwealth a large town, a federation a city | [A] |
| People now (TE3) | `Territory.PeopleNow`, filled by Signals and Society with the living economy's count; without it, the founding people from `TownKinds` | [A] |
| Who holds land (TE1) | Every settlement of a shown, undefeated faction that `TownKinds` gives a kind (humanlike, with people), so pirates hold land; the colony's settlements; and every world object of Vanilla Outposts Expanded's `Outposts.Outpost` type (read by name) that is the colony's, our garage among them. Rather than `Treaties.MayTreatWith`, which lives in Signals and Society | [A] |
| Ground cost (TE2) | The biome's movement difficulty plus the game's hill figures (0.5, 1.5, 3), without winter: the game's own `CalculatedMovementDifficultyAt` always adds winter, so the bake adds the two itself. A step never costs less than 1 (`leastStep`) | [A] |
| When it is worked out (TE10) | Once a game hour the seeds are gathered and fingerprinted (place, holder, owner, reach); only a changed fingerprint starts a working-out, so the events of TE10 need no hooks of their own and a war's turn that moves forty towns costs one. At load it starts once the world is baked. `MarkStale` asks for one sooner | [A] |
| The bake (TE11) | 50,000 tiles a frame on the main thread (about 12 frames on the owner's 590,492), kept while the world is the same one; the search on a worker thread (`Task.Run`) over the arrays and copied seeds alone | [A] |
| The picture (TE7) | One vertex-coloured fill per held tile; the border a strip just inside each edge whose neighbour is held by another, or by another's held town, or by nobody, in the **owner's** colour, a fifth of the way to white and 2.6 times as opaque as the fill; a held town's land in its holder's colour, 45% of the way to white, with hatching | [A] |
| The hatching (TE7) | Drawn in code at start-up (two sets of diagonal lines on a 64-pixel texture), so no picture file ships for it; laid on by box projection so it runs on between tiles | [A] |
| The button (TE8) | Among the world map's own buttons. Its icon borrows the game's world features icon until ours is drawn: the request is `assets/phobos-framework/requests/territory-toggle-icon.json`, waiting for the owner's next go for the graphics card | [A] |
| The inspect line (TE9) | A postfix on the game's `WorldInspectPane.TileInspectString` getter: "Land of", "Waters of", each with "held by ... until the peace" for a held town, or "Nobody's land"; open sea that nobody holds gains no line | [A] |
| The news (TE13) | A faction told once a working-out, with the town that changed hands where one did (a town now its, or no longer); never for the first working-out after a load. The gazette's stages `landGrew` and `landShrank`, and the radio log's world news | [A] |
| Settings | **Factions hold land** (on), **Show territory on the world map** (on), **Territory shading** (30%, presets 10% to 60%), in D'thorga Framework's settings under Territory | [A]; on from the start [O] |
| Figures | On `PhobosTerritoryRulesDef` (`Defs/Phobos/Framework/Territory.xml`), so a pack of Defs can tune them | [A] |

**Still owed:** the count of held tiles on the owner's world (the record's estimate is 40,000 to 60,000; the seen note `world.territory-worked-out`
gives it in play), and the recording before and after with `perf.py`, on the owner's word.

## The war replay (15 Dec 2026)

`python scripts/war-replay.py` (tools/WarReplay, phobos-modkit's `replay`) fights the owner's World War again from its start, through the
real rules: each quadrum the land is worked out (`TerritoryRule.Spread`), the fronts weighed (`WorldWarRule.Fronts`, by distance or by land
through `TerritoryRule.Facing`), the falls made, and the war's end judged, as `WorldWarKeeper.Turn` does. `tension` gives each pair's border
part now, both ways. Built in Framework 0.698.0 with TE17's rules, which the game reads since (the status line above). **A replay shows what a rule does with a
history, never that it works in play.**

**Read this first.**

- **It fights the war again; it does not retell it.** The save (PG1) keeps each bloc's starting towns, the tick the war began (Jugust 5513)
  and who holds what now (156 towns held by the enemy), but not the 27 quadrums between: RimPacts fought nearly all of them, and the losses
  it carried over all bear one tick. So both runs start from every town held by its owner and fight 27 quadrums, and the war as it stands
  is only a rough guide.
- **Left out**: towns founded or razed since the war began, booms and hard times (every town is neither), winter, client states' own head
  counts, other mods' town plans and the land's lean on sizes (each town's kind is drawn by `TownKindRule` from its own number), and the
  colony, whose homes hold land but are never fronts. In the tension report, a pair is any two factions of people that are not permanent
  enemies, each counted by its owner's towns, not its holder's; the game also leaves out a client with its patron.
- **Both runs settle after three quadrums and never move again**: with nothing changing between quadrums, a front that holds once holds for
  good. In the game the economy's verdicts (a boom at 1.15, hard times at 0.8) and winter are what move a still front.

**The fronts** (469 towns of the two blocs; the figure swept is `frontWildSteps`):

| Fronts | Towns on a front, first quadrum | Once settled | Towns changing hands in 27 quadrums | Pairs of towns facing |
| --- | --- | --- | --- | --- |
| By distance, 40 tiles (now) | 121 | 80 | 23 | |
| By land, touching only | 5 | 0 | 3 | 115 |
| By land, across 3 steps of wild land | 15 | 2 | 7 | 168 |
| By land, across 6 (the first design) | 27 | 6 | 12 | 240 |
| By land, across 9 | 33 | 7 | 17 | 320 |
| By land, across 12 | 34 | 7 | 17 | 406 |
| **By land, across 20 (chosen)** | **57** | **26** | **22** | 725 |
| By land, across 30 | 99 | 63 | 22 | 1,182 |

**The border part of tension** (28 pairs meet either way; out of 0.3):

| Border by | Pairs meeting | Border parts summed |
| --- | --- | --- |
| Facing towns, full at 12 (now) | 27 | 5.75 |
| Shared edges across 6 steps, full at 60 (the first design) | 12 | 1.97 |
| Shared edges across 12 steps, full at 30 | 17 | 4.57 |
| **Shared edges across 20 steps, full at 60 (chosen)** | **23** | **6.13** |
| Shared edges across 20 steps, full at 30 | 23 | 6.58 |

**What it says** [A]:

- **The first design's 6 steps nearly stops the wars.** With bounded reach a town's land ends 4 to 8 steps out, and the median town stands
  83 tiles from the nearest enemy town (13 Dec 2026), so at 6 steps a quarter of today's towns face an enemy at the start and the war
  takes half as many towns; border tension falls to a third, and 15 pairs that quarrel over their border today would not.
- **20 steps keeps the wars' pace and border tension**: 22 towns taken against 23 by distance, from half as many towns on a front, and
  border tension summed about as now (6.13 against 5.75), still full at 60 edges. So **`frontWildSteps` is 20** and `borderEdgesFull` stays
  60 (agent's choice, owner to revise). What changes is where fronts are: along land, not across open sea or impassable mountains, which
  distance alone crossed.
- **Neither rule comes near the war as it stands** (156 held by the enemy, against 22 and 23): RimPacts' war moved far faster than ours
  ever did, as the World War record already found (half its pace at 40 tiles, 13 Dec 2026).
- **Cost of the facing at 20 steps**: each seed searches the nobody's land within 20 steps of its edge, a few thousand tiles each, so
  about one to two million steps a working-out on the owner's world, on the worker thread with the rest. To be measured in the recording
  this record already waits for.

## Filling the gaps (Framework 0.699.0)

The owner, 15 Dec 2026, on a screenshot of the colony's homes as separate blobs: should a faction's land "fill-out in-between the gaps",
"given perhaps some exceptions?" The agent's lean, a closing that keeps clear of other factions, got the go ("Go ahead with filling the
gaps"). Built in `TerritoryRule.CloseGaps`, before the pockets of TE5; the figures `closeSteps` (3) and `gapMost` (30) are on
`PhobosTerritoryRulesDef` [A].

**On the owner's world** (`war-replay.py tension --set closeSteps=N`, newest save, 357,725 land tiles) [C]:

| closeSteps | Land held | Filled by the closing and the pockets | Border parts summed |
| --- | --- | --- | --- |
| 0 (pockets of 30 only) | 33,796 | 211 | 6.14 |
| 2 | 35,434 | 1,849 | 6.12 |
| **3 (chosen)** | **36,463** | **2,878** | **6.12** |
| 4 | 37,580 | 3,995 | 6.12 |
| 5 | 39,035 | 5,450 | 6.12 |
| 6 | 40,768 | 7,183 | 6.12 |

Without any filling (pockets of 2, as before) the land is 33,585 tiles. **The World War fought again is unchanged** by it (`totals`, fronts by
land): 27.4 towns on a front a quadrum, 22 changing hands, against the same with `closeSteps=0, gapMost=2`, since the filling keeps clear of
other factions' land. 3 steps adds about a twelfth to the land held, about 2,900 more tiles to draw (some 17,000 mesh points); the cost of the
working-out is two short searches from the edges of held land, on the worker thread with the rest [A].

**What it does not do** [A]: two towns whose land meets only corner to corner get little filling between them, since a closing needs room
for its steps on both sides. A wider figure fills more but reaches further into a faction's open bays; 3 is the agent's choice, the owner's
to revise in play.

**Found on the way** [C]: a pocket look that gave up as too big left the ground it had seen marked, and a later look from another side saw
only the rest and could take it for a pocket. At 2 tiles it hardly ever mattered; at 30 it would have. Fixed in the same version; the test
`TheRestOfAStretchTooBigForAPocketIsNeverTakenForOne` holds it.

## Joining near towns (Framework 0.717.0)

The owner, 15 Dec 2026, on a screenshot of the Ryūmon Protectorate's land still in separate blobs after 0.699.0: "Why does it still look like this then?" [C] The closing at 3 steps fills a gap up to about 6 tiles across, but a town's nearest town of the same faction stands a median 13.7 tiles away on the owner's world (quartiles 9.3 and 19.9; the Protectorate's own five towns 12 to 16 apart), and each reaches about 6 tiles, less over forest and hills. The owner's two cards, both as leaned [O]:

| Card | Options offered | The owner's answer |
| --- | --- | --- |
| How a faction's land fills the space between its towns | Join near towns (a lens between two towns within 20 tiles); a wider closing (6 steps); both | **Join near towns** |
| Whether a town held until the peace joins its holder's land | Keep them apart; join them too | **Keep them apart** |

Built in `TerritoryRule.JoinTowns`, before the closing; the figures `joinSteps` (20) and `joinWiden` (0.3) are on `PhobosTerritoryRulesDef` [A]. Steps are counted over land that is nobody's or the group's own, so a join never crosses another's land, the sea or impassable ground; a tile two factions' joins both reach stays nobody's, a border. Two towns whose land already meets are not joined again, so a joined piece never swells out into the wild (found by the closing's own test of two bands).

**On the owner's world** (`war-replay.py tension --set joinSteps=N`, newest save; the report now counts separate pieces of land) [C]:

| joinSteps | Land held | Filled by the join, the closing and the pockets | Separate pieces of land | Border parts summed |
| --- | --- | --- | --- | --- |
| 0 (0.699.0) | 36,463 | 2,878 | 329 | 6.12 |
| 12 | 36,780 | 3,195 | 326 | 6.12 |
| 16 | 40,707 | 7,122 | 301 | 6.18 |
| **20 (chosen)** | **50,661** | **17,076** | **251** | **6.26** |
| 25 | 73,659 | 40,074 | 179 | 6.48 |

With no filling at all the land is 33,585 tiles in 379 pieces. Of the 251 left, 156 are towns held until the peace, kept apart by the owner's card. **The World War fought again hardly moves** (`totals`, fronts by land): 30.4 towns on a front a quadrum against 27.4, and the same 22 towns changing hands. 20 steps holds about two fifths more land than before, some 14,000 more tiles to draw (about 84,000 mesh points), and the working-out adds a search of 20 steps from each town, on the worker thread with the rest [A]; to be measured in the recording this record already waits for.

## Whose land a home is on (16 Dec 2026)

**The fault** (the fault-read of 16 Dec 2026, D2) [C]: the attack cause "a home of yours on their land" (`AttackReasonWorker_Land`) asked whose land each
home stood on, but every home and outpost of the colony's is itself a seed (TE1), and a seed always holds its own tile, so the answer was always
the colony and the cause never fired. **The owner's card territory-land-cause: "Work out who would hold each home's tile without it"** [O].

**As built** [A]: `TerritoryRule.Beneath`, game-free, with five tests: the whole spread again (joins, closing, pockets and sea) with every seed the
colony both holds and owns left out, read back only on the tiles of the colony's own land. Towns the colony holds until the peace stay in, so a
home on land the colony has taken reads as that town's owner's. It runs on the territory's worker thread after the first spread and the facing,
only when the land is worked out again (TE10: a changed fingerprint, at most once a game hour), and nothing at all when the colony has no land.
`Territory.HolderBesideColony(tile)` answers it: the holder elsewhere, the owner on land the colony holds until the peace, and on the colony's own
land the faction beneath, or nobody. The cause asks that. It holds only the colony's own tiles (a dictionary of a few hundred), and nothing new
is saved.

**Measured** [C], with `python scripts/war-replay.py tension` on the owner's newest world (357,725 land tiles, 4 homes of the colony's), each step
timed on its second run, one thread of this PC, outside the game:

| On the worker thread | Time |
| --- | --- |
| The spread | 122 ms |
| The facing (TE17, 20 steps) | 56 ms |
| **The spread without the colony's homes** | **143 ms** (241 tiles of the colony's own land read back) |

So a working-out's worker time goes from about 180 ms to about 320 ms, all off the main thread; the main thread's share is unchanged (copying the
seeds, swapping the answer in). **One of the four homes stands on another's land, the Ryūmon Protectorate's**, so the cause now has something to say
on the owner's world. A recording in the game, on the owner's word, is still owed for the whole of territory ([Cost](#cost-a)).

## Passage (16 Dec 2026)

**The owner's card passage-treaty: "Build it now"** [O] (the fault-read of 16 Dec 2026, E7; the agent had leaned to keep it greyed). Passage was greyed
since step 1 because crossing a faction's land cost nothing (slice 7's card S1: only the storyteller's ambushes harm caravans, so passage could not
honestly mean "unharmed on their roads"). Now crossing land without it costs time, read from the land, and the treaty lifts the cost.

**Gotchas first.**

- **Only the colony's own caravans, convoys and boats pay** [A]. Treaties are the colony's alone so far (slice 7's card 2), so no other faction's
  traveller has one to show.
- **It slows; it never harms.** No raid, ambush or toll comes of crossing without leave: the storyteller rule (`src/AGENTS.md`) stands, and the
  record grades the risk low (PA9).
- **Routes are not planned round it** [C]: the game's world route-finder reads its own path grid, not a step's cost, so a caravan still takes the
  shortest way and simply takes longer over land it pays on. Its arrival time does count the cost, as way-finding's does.
- **Aircraft are left out** [A]: a flight takes no steps on the world map. Overflight is a right of its own (the Chicago Convention's), for a
  later card if wanted.

**History** [the source's findings; our inference marked]. Rights of transit were long bought or treated for: the Danish crown's **Sound Dues** at the
Øresund, from 1429 until their redemption in 1857, charged every ship passing; and the **freedom of transit** of the League of Nations' Barcelona
Convention (1921) and of **GATT 1947, Article V** ([WTO legal text](https://www.wto.org/english/docs_e/legal_e/gatt47_01_e.htm)) binds a state to let
goods through without unnecessary delays or restrictions and free of customs duties on goods in transit. So what a treaty of passage lifts is, above
all, **the wait at the border and the slower going** of travellers without leave; our reading [A]; no toll comes on top (PA11, the owner's answer).

| Row | What | Label |
| --- | --- | --- |
| PA1 | **The four questions** (`external/phobos-modkit/rules/designs.md`). **Lets** the player buy faster, more certain travel through a neighbour's land by a treaty, and gives the treaty a real use. **Stops** free crossing of every nation's land. **Changes** the way the player plans a long caravan: round a faction's land, or by treaty through it. **Who notices**: the caravan's pane says it (PA10), its arrival time counts it, the Diplomacy page offers the treaty, and a partner's trust follows the treaty kept or broken (DS6, DS7) | [A] |
| PA2 | **Slower going.** Each step onto another faction's land, or its coastal water (TE2), takes **a fifth longer** (`crossingSlower` 0.2): keeping off their roads and round their posts. RimPacts' passage zone sped a caravan by the same 1.2 within 7 tiles of the partner's towns; ours charges the crossing instead and lifts it with the treaty, so land without a treaty is where the difference is | [A] |
| PA3 | **A wait at the border.** Each step that enters their land from land that is not theirs (nobody's, the colony's, a third faction's) waits **2 hours** more (`borderWaitHours`), the frontier's inspection. A caravan that walks out and back in waits again | [A] |
| PA4 | **Whose land charges.** The tile's holder now (TE6): a town held until the peace charges by its holder; the colony's own land and nobody's land charge nothing; open sea is nobody's (TE2), so a boat at sea pays only within 2 tiles of a held coast | [A]; coastal water [O, card T6] |
| PA5 | **What lifts it.** A treaty binding passage with the holder: **the passage treaty**, and **an alliance** (the owner's card S7: "an alliance also binds trade, and passage once built") [O]. **A client state's land** is free to the colony with no treaty, as its own (`Crossing.AddFreeLand`, from Signals and Society) [A] | [O]; clients [A] |
| PA6 | **Who pays.** The colony's travellers only (gotchas) | [A] |
| PA7 | **What crosses.** Caravans on foot (the game's step, patched with way-finding's), Vehicle Framework's convoys and its boats (its two step costs, in D'thorga Vehicles' tie-in), and with them every estimate built on those steps (arrival times, a convoy's reach on its fuel, the night-driving arrival). **Not** the skipper's voyage of "Book passage" (the skipper is a local, on his own boat) nor aircraft | [A] |
| PA8 | **Cost to run.** Each step: one array read for the tile's holder; on another's land, one dictionary read for whether it grants passage, worked out again only when a treaty is signed or ends, or once a game hour (a client founded or lost), held by a weak reference to the game's war store (D5's lesson). No allocation. Off the main thread (none is known to call it there) it asks the treaties directly | [A] |
| PA9 | **The setting, and its risk.** **Crossing others' land is slower** (on), in D'thorga Framework's settings under Territory, beneath **Factions hold land**. Risk **low**: only hours are lost, the arrival time shows them before setting out, and nothing is taken or hurt. Off, crossing costs nothing and the treaty grants nothing more | [A]; the grade is the agent's proposal |
| PA10 | **What the player sees.** A moving caravan's or convoy's pane: "On the land of (faction) with no passage treaty: 20% slower", and on the step that enters, "Entering the land of (faction) with no passage treaty: 2 hours at the border, then 20% slower". The treaty's button on the Diplomacy page is no longer greyed; its words say what it grants | [A] |
| PA11 | **No toll: the slower going is enough** (the owner's answer to `passage-toll`, 17 Dec 2026) [O]. A duty on the goods carried (the Sound Dues' way), or goodwill lost for crossing without leave, was offered as a cost the treaty would also lift; neither is built, so crossing takes only time from the player | card `passage-toll`, answered |
| PA12 | **For other games** (the shared rule). `CrossingRule` is game-free: a step's ticks, whether its land is charged, whether the step crosses a border. A next game supplies its holders (its own territory) and its step hook; the figures live on the territory's rules Def | [A] |

## Filling between towns and factions (18 Dec 2026)

**Designed, with the owner's four answers (18 Dec 2026); the owner gave the go the same day.** TE18 is built (Framework 0.786.0,
[as built](#te18-as-built-framework-07860)); TE19 is built (Framework 0.791.0, [as built](#te19-as-built-framework-07910)).

The owner, answering world industry's card `wi4-land` (18 Dec 2026) [O]: "We need to fix the longstanding issue of borders/territory not
filling out in-between the towns/cities/factions/etc, with some exceptions, of course." It matters beyond the look: a town of
[world industry, slice 4](world-industry-slice-4.md) may found a mine or a farm **only on its own land**, so land that stays nobody's is
ground no town can use.

**Read this first.**

- **Today 86 tiles in 100 of the owner's land are nobody's.** Held: 50,661 of 357,725 land tiles (14.2%) [C].
- **A wider join cannot fix it** [C]. Joins (`joinSteps`) only fill gaps *inside one faction's land*. The land *between two factions*
  stays nobody's whatever the figure is, because the rule keeps a join off ground two factions' joins both reach (TE5). Filling between
  factions needs a new step in the rule, not a new figure.
- **Fronts and tension read the land** (TE17). Land that fills to a shared line changes how far apart two factions are, so the war
  replay (`totals`, `tension`) is run on the chosen design **before** anything ships, as it was for TE17 and TE5.
- **The owner's answers [O]**: gaps up to **30 tiles** fill; between two factions the gap is **shared to a line halfway**; pirates and
  other sworn enemies are **never grown by the fill**; impassable ground, **lakes and narrow sea enclosed by one faction's land are
  theirs**. What "enclosed" and "narrow" mean, and every other figure, is the agent's [A]; the counts are read from the owner's newest
  save [C].

### The count (newest save, 18 Dec 2026)

Made with **`python scripts/war-replay.py land`**, new in this change: from every separate piece of held land at once, a search over
nobody's land only (never over water, impassable ground or anyone's land), keeping each unheld tile's two nearest pieces. A tile with two
pieces near it lies in a **gap**: as wide as its two distances added, less one, counted in tiles. Both pieces held by one faction (towns it
holds until the peace included) is a gap **inside one faction's land**; pieces of two factions is a gap **between two factions**. A tile
near only one piece is that piece's **fringe**; one far from all is **deep wild**. It counts in plain tiles, not ground cost: a measure of
shape, not of the rule [A].

| Gap up to (tiles across) | Inside one faction's land | Between two factions' | With pirates or another sworn enemy on one side | Land held if all were filled |
| --- | --- | --- | --- | --- |
| 6 | 10 | 779 | 92 | 51,450 (14.4%) |
| 10 | 1,411 | 2,302 | 224 | 54,374 (15.2%) |
| 20 | 33,235 | 16,206 | 1,162 | 100,102 (28.0%) |
| 30 | 82,947 | 42,892 | 2,657 | 176,500 (49.3%) |
| 40 | 133,715 | 64,675 | 3,401 | 249,051 (69.6%) |

Each row includes the narrower ones. Beyond a 40-tile gap: **12,869** tiles within 10 tiles of one piece only (fringe), **90,381** deep
wild, and **5,424** on ground no held land reaches (islands and cut-off valleys with no town). **Impassable ground**, never anyone's land
today: **14,388** tiles more [C].

**Gaps up to 30 tiles, inside one faction's land** (the largest; `land` lists all 14): Esdio 15,125 nobody's tiles in its gaps (its land
now 8,667), Mil'Tannek Coalition 13,519 (6,348), The Cannibal Lineup 11,958 (8,288), The Fallen Empire 9,020 (4,960), Anlium 5,823
(4,111), Moinmoil 5,659 (5,036). For most factions the gaps inside their own land are **larger than the land they hold**.

**Gaps up to 30 tiles, between two factions** (30 pairs; the largest): Moinmoil and the 688th Logistic Division 4,092, Hinistia and The
Cannibal Lineup 3,248, Hinistia and Anlium 2,539, Mil'Tannek Coalition and Thobel Nation 2,442, The Cannibal Lineup and the Western
Republic 2,348.

**Why the joins leave so much** [C, `TerritoryRule.JoinTowns`]: a join counts tiles from one town's own tile to the other's, so towns more
than 20 tiles apart are never joined (a quarter of same-faction neighbours stand further than 19.9 tiles, 15 Dec 2026), and it takes only a
narrow lens between the two (each tile whose distances to both add to no more than 1.3 times theirs), so three towns in a triangle leave
the middle open, and the wide land beside a lens stays nobody's. The 6- and 10-tile rows show what the closing and the pockets
already do: gaps that narrow are nearly all filled.

**The same count with a wider join** (`land --set joinSteps=N`) [C]:

| joinSteps | Land held | Gaps up to 30 inside one faction | Gaps up to 30 between two | Fringe | Worker time of the spread |
| --- | --- | --- | --- | --- | --- |
| **20 (now)** | **50,661 (14.2%)** | **82,947** | **42,892** | **12,869** | **130 ms** |
| 30 | 98,276 (27.5%) | 31,038 | 47,349 | 28,688 | 244 ms |
| 40 | 155,309 (43.4%) | 13,421 | 44,030 | 31,383 | (not timed) |

Wider joins fill a faction's own gaps, but **the gap between factions does not shrink** (42,892 to 47,349 to 44,030), and the fringe more
than doubles: lenses between far towns bulge out into open wild land, which is not "in between" anything. So the agent does not propose a
wider join [A].

### A second look (18 Dec 2026)

The owner asked for the question to be looked at again from the start, the code reassessed and the open sessions asked, before any build
[O]. **Nothing in territory, its figures or the replay had changed** since the count (none of the commits after it touch them [C]), the
owner's game runs Framework 0.784.0, which has the joins and the closing, the newest save is still PG4, and the four other open sessions
(Outstanding Companion decisions, Strategic submarine hull build, Part K, the kit's gate fixes) said none of their work reads or touches
territory or held waters. Two things the first look never measured:

**The owner's words as they stand: towns whose land does not meet.** `land` now counts every pair of towns within 30 tiles of each other
(the game's distance between tile centres), whether their land meets (one piece, or two pieces that touch), and, where it does not, whether
any way over land joins them within half as far again (none means sea or impassable ground between) [C]:

| Towns apart (tiles) | One faction: meet | One faction: apart (no way over land) | Two factions: meet | Two factions: apart (no way over land) |
| --- | --- | --- | --- | --- |
| up to 10 | 100 | 0 | 6 | 0 |
| 10 to 20 | 215 | **52** (15) | 12 | **25** (2) |
| 20 to 30 | 128 | **244** (25) | 15 | **75** (3) |

Pairs with a pirate or another sworn enemy are 6 in all, so few they hardly count. **Towns 10 tiles apart always meet; towns 20 to 30 apart
mostly do not, two in three of one faction's and five in six of two factions'.** And **the sea and impassable ground explain little**: 45 of
the 396 pairs apart have no way over land between them. The rest stand apart over open land, which is what the owner sees.

**The simplest lever, a bigger reach for every town (TE3), measured** [C] (`land --set villageReach=... cityReach=... homeReach=...`):

| Every reach | Land held | Deep wild | Pairs 20 to 30 apart, one faction: apart | Two factions: apart |
| --- | --- | --- | --- | --- |
| **as now (village 4 to city 8)** | **50,661 (14.2%)** | **90,381** | **244** | **75** |
| 1.5 times | 72,627 (20.3%) | 70,814 | 234 | 73 |
| 2 times | 105,165 (29.4%) | 58,102 | 136 | 65 |
| 2.5 times | 139,910 (39.1%) | 46,396 | 96 | 43 |

**A bigger reach is the wrong lever** [A]: it spends the wild on every side alike, halving deep wild at 2.5 times (against card T1's
"Bounded by town size"), yet still leaves 40 pairs of two factions apart over open land. Reach is a budget of ground cost, so it stalls
over forest and hills, where towns stand furthest apart in effect. TE18 counts tiles across, whatever the ground, and only between two pieces,
so it fills exactly the pairs above and leaves the outer wild alone. **The second look keeps TE18 and TE19 as the owner answered them**; what it
adds is the measure the build is judged by: after TE18, every pair of towns within 30 tiles with a way over land between them should meet,
and the outer wild (fringe and deep) should be about what it is now.

### The rule (TE18), with the owner's answers

**TE18, sharing the gap.** After the joins, the closing and the pockets (TE5), every tile of nobody's land that lies in a gap **up to 30
tiles across** [O, card `te-fill-width`] goes to the **nearer** of its two pieces of land, the older town on a tie, so nothing is rolled.
Counted in tiles over nobody's land only, as the `land` report counts, so a fill never crosses the sea, impassable ground or another's land.
A tile goes to the town whose piece reached it, so `Territory.TownAt` names a town for every filled tile and world industry can found a
place there. The width is a figure on `PhobosTerritoryRulesDef`, `fillWidth` (30) [A: the name].

- **Inside one faction's land** the gap closes: the faction's towns become one land.
- **Between two factions** the gap is **shared out to a line halfway** [O, card `te-fill-between`], so the two meet and a border is drawn
  between them, as RimPacts' claims do. A tile exactly halfway goes to the older town.
- **A town held until the peace** stays its own piece (the owner's card of 15 Dec 2026: "Keep them apart"): a gap between it and its
  holder's land is shared to a line, as between two factions, never closed [A].
- **Pirates and other sworn enemies are never grown by the fill** [O, card `te-fill-sworn`]: a faction whose Def is a permanent enemy of
  all keeps only the land its towns' reach gives it (TE3). **In a gap between such a faction and another, the other takes the whole gap**,
  up to the pirates' own land [A, the card's option as offered: "a neighbour's fill reaches right up to them"]; a gap between two sworn
  enemies stays nobody's.
- **Fringe and deep wild stay nobody's**: land beyond the 30 tiles, and land no second piece is near, is the wild between nations the owner
  chose with card T1 ("Bounded by town size").

**TE19, enclosed ground and water** [O, card `te-fill-ground`: "That, and lakes and narrow sea enclosed by one faction's land"; what each
word means is the agent's, A]. Worked out after TE18, on its land:

- **Impassable ground enclosed**: a connected stretch of impassable ground whose every neighbouring land tile is held by one land group (a
  holder and an owner) is theirs, each tile going to the nearest of the group's towns. A mountain range that touches nobody's land, the
  sea or a second faction stays nobody's. **It gives the look and the inspect line only**: no place may stand on it (world industry's
  places need land), and no caravan crosses it.
- **A lake**: a connected stretch of water touching no open sea, whose every shore tile is held by one land group, is theirs.
- **Narrow sea**: water in a gap **up to 6 tiles across between two shores of one land group** (`narrowSeaWidth`, 6 [A]), found by the same
  gap search run over water, is theirs: a strait or a bay between two coasts of one nation. Wider water keeps TE2's 2 tiles off a held coast
  and is nobody's beyond.
- **Held water is the group's waters**, as TE2's coastal water is: the inspect line says "Waters of", and passage at sea charges a boat
  there without a treaty (PA4).
- **Never for a sworn enemy** (TE18's exception): enclosed ground inside pirate land stays nobody's.
- **Counted at the build** on TE18's land, with the `land` report: [TE19 as built](#te19-as-built-framework-07910).

**What it costs** [A, to be measured]: one search from the edges of held land, at most half the fill width deep, over the same arrays on the
worker thread; the `land` report does the same search, unbounded, in well under a second outside the game. The picture draws about six
mesh points a held tile, so at a fill width of 30 about 176,000 held tiles is about a million points, against 300,000 today and two million
for the whole world (TE1's note). **A recording before and after**, on the owner's word, as the rest of territory still waits for.

**What it changes elsewhere** [A]: fronts by land already reach across 20 steps of nobody's land (TE17), so most pairs that meet over a
shared gap already face each other; their shared-edge counts rise where they now touch. Passage (PA2, PA3) charges more of a caravan's way,
since more land is someone's. World industry gains ground for places. Each is replayed (`war-replay.py totals`, `tension`) before the build
ships.

### TE18 as built (Framework 0.786.0)

The owner's go (18 Dec 2026), after the second look [O]. Built in `TerritoryRule.ShareGaps`, after the joins, the closing and the pockets and
before the sea; the width is `fillWidth` (30) on `PhobosTerritoryRulesDef`. Tests in `TerritoryRuleTests` (the "TE18" block); the tests of
the earlier steps run with `fillWidth = 0`, so each step is still checked alone.

- **How** [A]: the held land is cut into pieces (one land group's land joined through itself, as the `land` report counts them); one search goes
  out from every piece's edge at once over nobody's land, the older seeds first, and each tile keeps its two nearest pieces, the steps to each
  and the seed each came from. A tile whose two steps add to no more than the width and one goes to the nearer, the older seed on a tie, so
  `Territory.TownAt` names a town for every filled tile. No wave goes further than the width, and a second piece is not carried past a tile
  where the gap is already too wide (every tile beyond would be wider still), so the search is exact and bounded.
- **Sworn enemies** [O, card `te-fill-sworn`]: a seed carries `Sworn`, set from its **holder's** Def (`permanentEnemy`), so a pirate town taken by
  another faction grows with its new holder. Their pieces still bound a gap (so the gap is the same gap the report counts) but never take a
  tile; a gap between two of them stays nobody's.
- **Exactly the tiles the count named** [C]: the fill takes the tiles that were in gaps up to 30 across as the land stood after the joins, so
  the land held, **176,500 tiles (49.3%)**, is the figure the count gave for "if all were filled" at 30.

**The replay before shipping** (`war-replay.py land`, `totals`, `tension`, newest save PG4, each run with and without, `--set fillWidth=0`) [C]:

| Measure | Before (fillWidth 0) | After (fillWidth 30) |
| --- | --- | --- |
| Land held | 50,661 (14.2%) | **176,500 (49.3%)** |
| Separate pieces of land | 251 | **89** |
| Pairs within 30 tiles apart, one faction (all / with no way over land) | 296 / 40 | **16 / 16** |
| Pairs within 30 tiles apart, two factions (all / with no way over land) | 100 / 5 | **2 / 2** |
| Pairs within 30 tiles apart, a sworn enemy on one side (all / no way) | 6 / 0 | 3 / 0 |
| The outer wild of before, still nobody's: fringe | 12,869 | **12,869 of 12,869** |
| The same: deep wild | 90,381 | **90,381 of 90,381** |
| World War fought again, fronts by land: towns on a front a quadrum | 30.3 | **68.6** (by distance: 82.2) |
| The same: towns changing hands; held by the enemy at the end | 22; 22 | **22; 22** |
| Tension: pairs meeting by land; border parts summed (each out of 0.3) | 23; 6.26 | **26; 7.72** |
| Worker time of one spread (this PC, one thread) | 130 ms | **242 ms** |

**Judged by the second look's measure, it passes** [C]: every pair of towns within 30 tiles with a way over land between them now meets, save
three with a sworn enemy on one side (kept small by the owner's card, so their land need not reach); the 18 pairs still apart all have sea
or impassable ground between them, which is TE19's ground. And **not one tile of the outer wild was taken**: all of the fringe and deep wild
as they lay before are still nobody's. The `land` report's own fringe and deep rows read 34,150 and 58,773 after, since they are measured
from the land as it now stands, whose edges lie nearer the wild; the report now prints the before-and-after line too, so the two are not
confused.

**What it changes in play** [C]: fronts and tension read the land in the game (Signals and Society's `WarFronts`, `WorldWarKeeper` and
`WarTensions` through `Territory.Faces` and `Territory.SharedBorder`). In the World War fought again, more than twice as many towns stand on a
front, still fewer than by distance, and the same 22 towns change hands, so the war's course hardly moves. Border tension rises for pairs whose
land now touches: Hinistia and Thobel Nation from 0 to the full 0.300, The Fallen Empire and Anlium from 0.085 to 0.300, Hinistia and The
Fallen Empire and The Cannibal Lineup and Anlium from 0 to 0.300; it falls for one, The Cannibal Lineup and House D'thorga, from 0.300 to
0.295, its shared edges falling from 172 to 59 as the gaps round it were shared (why that pair lost edges is not looked into yet). 26 pairs now meet by land against 23, and three pairs that met only by facing towns (Hinistia and The Red Expanse Pact, The Cannibal Lineup and the 688th Logistic Division,
Thobel Nation and The Fallen Empire) still do not meet by land. **Passage** charges more of a caravan's way, since about half the land is now
someone's; **world industry** gains ground for places. The picture draws about 3.5 times the tiles (some 1.06 million mesh points against
300,000; vanilla's `WorldDrawLayer.GetSubMesh` starts a new sub-mesh as one fills), and the working-out takes about 110 ms more on the worker
thread. **A recording before and after**, on the owner's word, as the rest of territory still waits for.

**Not news on the first look** [C]: the first working-out after a load has nothing to compare against (`GameComponent_PhobosTerritory.Swap`),
so the update's larger land does not set off a gazette item for every faction.

### TE19 as built (Framework 0.791.0)

The owner's go (18 Dec 2026) and card `te-fill-ground` [O]. Built in `TerritoryRule.EncloseGround` and `TerritoryRule.NarrowSea`, after TE18's
sharing and before TE2's coastal sea; two figures on `PhobosTerritoryRulesDef`, `encloseGround` (true) and `narrowSeaWidth` (6) [A: the names
and the 6]. Tests in `TerritoryRuleTests` (the "TE19" block); the tests of the earlier steps, TE18's included, run with both off.

- **Enclosed ground** [A, how "enclosed" is read]: impassable ground and water are taken **as one stretch**, so a lake ringed by mountains inside
  one nation is theirs, and a mountain range on a coast joins the open sea, which touches many nations and the wild, so it stays nobody's: the
  record's "touches the sea stays nobody's" falls out of the rule rather than being a test of its own. A stretch is theirs when every land tile
  beside it is held by one land group, not a sworn enemy of all; each tile goes to the seed of the nearest held shore, counted in steps through
  the stretch, the older seed on a tie, so `Territory.TownAt` names a town for it.
- **Narrow sea** [A, how "narrow" is found]: not the gap search between two pieces the rule first named, since a bay has **one** coast on both
  sides, and after TE18 most of a nation is one piece. Instead TE5's closing over water: each group's coast grown 3 steps over unheld water
  (`narrowSeaWidth` halved, rounded up), then shrunk back 3 from open water, water two groups both reach, a wild coast or anyone else's land.
  What is left is straits and bays up to about 6 across between the group's own shores; the shrinking also trims a strait near where its held
  coast ends, so a strait must have a held shore for a few tiles along it to be held. Sworn enemies grow none.
- **The coastal sea runs on past held water** [A]: TE2's coastal tiles now grow from water TE19 gave as well as from land. The first count
  found the narrow sea holding 5 tiles **fewer** than none at all, because where it took the first ring of coastal water the second ring beyond
  was never reached; with no TE19 water held, TE2 is exactly as it was.
- **What the game does with it** [C]: the inspect line already says "Waters of" on any held water tile (`TerritoryView.Line` reads the tile's
  water), and passage charges a boat on held water without a treaty (PA4) through the tile's holder, so neither needed a change. Impassable
  ground held reads "Land of" there and is shaded on the picture; **no caravan steps on it** (the game's own path grid) and **no code founds a
  place yet**: world industry slice 4's founding (its piece 4) must refuse a tile whose ground is not land, as places need land.

**The count, on TE18's land** (`war-replay.py land`, newest save PG4) [C]: of the world's 14,388 impassable tiles and 218,379 of water:

| Worked out | Impassable ground held | Water held |
| --- | --- | --- |
| Without TE19 (TE2's coastal tiles) | 0 | 5,017 |
| With enclosed ground | **865** | 5,017 |
| With narrow sea too | 865 | **5,062** |

All tiles held, land and water: 181,517 without TE19, **182,427** with it (0.5% more). **Why the rest stays nobody's**, each stretch of
impassable ground and water together, by the land beside it, on the land without TE19:

| The land beside it | Stretches | Impassable tiles | Water tiles |
| --- | --- | --- | --- |
| The open sea (the largest stretch) | 1 | 1,895 | 105,654 |
| **One faction's land alone: held by TE19** | **140** | **865** | **157** |
| A sworn enemy's alone | 0 | 0 | 0 |
| Some nobody's land | 324 | 11,486 | 112,542 |
| Two or more factions' land | 9 | 142 | 26 |

What it says [A]:

- **TE19 is small on this world.** 865 tiles of impassable ground (6% of it) in 140 stretches become someone's, Esdio the most (229), then
  Anlium (138) and The Cannibal Lineup (126). Four in five impassable tiles touch nobody's land somewhere, the half of the world TE18 left as
  the wild (card T1, "Bounded by town size"), so they stay holes in the wild, not in a nation.
- **No lake was left to take**: the 157 tiles of water in stretches one faction encloses were all already its coastal water, every such lake
  lying within TE2's 2 tiles of a shore. So "lakes" adds nothing here; on a world with larger lakes it would.
- **The narrow sea adds 45 tiles** of water: on a world of 590,492 tiles, straits and bays under 6 tiles across between two shores of one
  nation are few, and most of their water was coastal already.
- **The 18 pairs of towns still apart** after TE18 (sea or impassable ground between) are not joined by TE19: their land is counted as land
  only, and enclosed ground touches its own faction's land alone, so no pair meets that did not.

**The replay before shipping** (`war-replay.py totals` and `tension`, each run with and without, `--set encloseGround=0 --set
narrowSeaWidth=0`) [C]: **nothing in the wars moves**. Fronts by land 68.6 towns a quadrum, 22 towns changing hands, 22 held by the enemy at the
end, with TE19 and without; tension 26 pairs meeting by land, their border parts summed 7.72, every pair's shared edges the same. Enclosed
ground touches one faction's land only, so it adds no edge between two factions, and facing searches cross nobody's land, never held water.
**Worker time** of one spread [C, noisy]: about 320 ms without TE19 and a median of 365 ms with it, three runs each, on this PC while other
sessions were building (TE18's 242 ms was measured on a quieter machine); some tens of milliseconds more, within the noise. **No recording
of TE19 alone** (the owner's card te-recording-te19, "One recording for all of territory, later"): its share is read from the one recording
the [Cost](#cost-a) section waits for.

### The filling cards

Four, put in `config/decisions.json` on 18 Dec 2026 (from this record) and answered by the owner the same day, with no words added:

| Card | The owner's answer | The agent's lean |
| --- | --- | --- |
| `te-fill-width` | **Gaps up to 30 tiles across** | the same |
| `te-fill-between` | **Shared to a line halfway, so they meet** | the same |
| `te-fill-sworn` | **Never grown by the fill** | the same |
| `te-fill-ground` | **That, and lakes and narrow sea enclosed by one faction's land** | never anyone's, as now |

The options as they were offered, the lean first:

- **`te-fill-width`, how wide a gap fills.**
  - *Up to 30 tiles across* (the lean): about half the land held (49%); nearly every pair of neighbouring towns is joined, and the wild
    stays wild between distant ones.
  - *Up to 20 tiles*: 28% held; a faction's close towns become one land, but many still stand apart.
  - *Up to 40 tiles*: 70% held; little wild land is left between nations.
  - *The whole reachable world, as RimPacts*: every tile a town can reach is someone's (98%); goes back on card T1's "bounded" answer,
    and doubles the picture's cost again.
- **`te-fill-between`, where two factions' gaps meet.**
  - *Shared to a line halfway, so they meet* (the lean): the look the owner asked for; a border drawn between them.
  - *Shared, keeping a strip of nobody's land 2 tiles wide along the line*: a visible no man's land between nations.
  - *Not filled between factions*: only each faction's own gaps close; about 43,000 tiles stay nobody's between them.
- **`te-fill-sworn`, pirates and other sworn enemies.**
  - *Their land is never grown by the fill* (the lean): pirate holds stay small strongholds, not nations, as RimPacts' 5 steps keep
    them; a neighbour's fill reaches up to their land. 2,657 tiles of gaps up to 30 have one on a side.
  - *Filled like anyone else's*.
- **`te-fill-ground`, impassable ground and the sea.**
  - *Never anyone's, as now* (the lean): no town can use either, and a caravan never crosses impassable ground, so the picture's holes
    are honest. The sea keeps TE2's 2 tiles off a held coast.
  - *Impassable ground surrounded by one faction's land is shaded as theirs*: the picture without holes; it gives nothing else, since no
    place may stand there. Not counted yet; the build would count it first.
  - *That, and lakes and narrow sea surrounded by one faction's land too*.

## What comes next

1. **The build, on the owner's go**, in two parts: (a) the rule and its tests, the service, the working-out, the picture and its button,
   the inspect line, the news; (b) fronts and tension on land (TE17), its own commit, since it changes every war. **Both built** (the
   status line).
2. **A recording** before and after with `perf.py`, on the owner's word, its figures written into the cost section: **one, later, for all of
   territory** (TE17, TE18, TE19 and the picture; the owner's card te-recording-te19, 19 Dec 2026), world map open then closed, the owner
   saving first.
3. **Passage** (slice 7, DS9's last treaty), on this land: built, [PA1 to PA12](#passage-16-dec-2026). No toll comes on top of the
   slower going (PA11, the owner's answer of 17 Dec 2026).
4. **A replay of past wars on land** before (b) ships: built ([above](#the-war-replay-15-dec-2026), Framework 0.698.0). Part (b) now
   reads `TerritoryRule.Facing` from the working-out on its worker thread, passes `faces` to the World War's and the ordinary wars' fronts,
   and counts tension's Border part by `WarTensionRule.BorderByLand`.
5. **Filling between towns and factions** (TE18 and TE19, [above](#filling-between-towns-and-factions-18-dec-2026)): answered by the
   owner's four cards and the owner's go of 18 Dec 2026. **TE18 is built** (Framework 0.786.0, [as built](#te18-as-built-framework-07860)),
   replayed before it shipped; **TE19 is built** (Framework 0.791.0, [as built](#te19-as-built-framework-07910)), counted and replayed
   before it shipped. TE18 comes before world industry slice 4's founding (its piece 4), which may put a place only on a town's own land,
   and only on land: TE19's impassable ground is held for the look alone.
