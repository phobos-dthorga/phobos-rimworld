# Drawn patterns: surfaces that repeat, drawn by a script, coloured from AI (19 Dec 2026)

**Status (27 Dec 2026):** the drawer is built (`pt-s1`, phobos-modkit 1.329.0) and takes colours and grain from a picture (`pt-s2.1`,
1.329.0). **Her floors are in the mod** (`pt-s2.2` and `pt-s5`, D'thorga Submarines 0.28.0): every try the owner picked, and her plant
room's plating to match. What is left is a next game's floors (`pt-s4`, a sketch). Slices: `config/designs/pt.json`;
[as built](#as-built-24-dec-2026); [her floors in the mod](#her-floors-in-the-mod-27-dec-2026).

The owner's idea (19 Dec 2026, after her floors had to be trimmed and blended to lay without seams): "Maybe in the future, this is the
type of thing that would be more suited to a deterministic art-style? Or even a mix thereof involving both AI and deterministic?", and
the same day: "it could apply for anything like this, Rimworld in general and beyond". Rows PT1 to PT8. Tags: **[O]** the owner's;
**[A]** the agent's proposal, for the owner to revise; **[C]** read in this repository's code or files on 19 Dec 2026; **[I]** the
agent's inference.

## Read this first

- **What it is:** a surface that repeats (a floor, deck plate, matting, grating, a fence's mesh) is drawn by a script from a short
  description: what the pattern is and its spacing. It is seamless because it is built that way, not mended afterwards [A].
- **The mix** [O, card `pt-mix`, answered "The mix"]: the script draws the structure (ribs, planks, seams, the tread's diamonds) exactly; its colours and its
  grain come from an AI try of the same surface, so it keeps the hand-painted feel a script alone tends to lose.
- **What stays with the AI:** anything with an outline of its own (a hull, a machine, a hatch, an item). Seams never matter there, and
  a script cannot give it its character [A].
- **The first try is all three of her floors at once** [O, card `pt-first-try`, answered "All three of her floors at once"; the
  agent's lean was her deck plating alone, at three scales]: her deck plating, rubber mat and wood deck are drawn together, **at the
  scale used now**. So the three-scale try is not made, and how many pixels the game draws a cell of floor at stays the agent's
  reading [I]: 64, used by all three (`scripts/art/draw_patterns.py`, `TERRAIN_CELL`).
- **The tool is written for every game from the start** (the shared rule, `external/phobos-modkit/rules/every-session.md`, "Every game
  from the start"): the drawing goes in phobos-modkit, game-free, and what RimWorld needs is data (PT7).
- **The risk** [I]: RimWorld's own floors are hand-painted, so a drawn floor can look too clean beside them. The mix is the answer to
  that, and the owner's look in play is the test.

## What happened on 19 Dec 2026 [C]

Her two other floors came from the paid sheet `hull-floors`, the owner choosing the rubber mat of try 1 and the wood deck of try 2
(D'thorga Submarines 0.7.2). Laid four by four, each showed a grid: the generator had drawn a faint line round every tile, and its ribs
and planks did not repeat at an exact spacing. `scripts/art/hull_floors.py` (since removed) trimmed 3% off every edge and blends each tile across its
own edges with itself rolled half a tile. That removed the grid, and left a faint wobble in a few of the mat's ribs where the blend
doubled them. Her deck plating (`hull_structure.py`) was tiled the same way. Each fix was after the fact; a drawn pattern needs none.

## The design

| Row | What | Tag |
| --- | --- | --- |
| **PT1 What counts as a pattern** | A surface with no outline of its own that repeats edge to edge: floors, deck plate, mats, grating, wallpaper-like panels, a fence's mesh. In other games, the same: floor and wall tiles, roads, roofs. Not an item, a machine or a vehicle | [A] |
| **PT2 The pattern's description** | A few lines in the request's `art_plan` under `pattern`: its kind (`stripes`, `planks`, `tread`, `tiles`, `grating`), its spacing in pixels of the finished tile, its seams, its colours, and a seed. The drawn tile repeats exactly, so the tile is seamless by construction, at any size | [A] |
| **PT3 Colour and grain from an AI try** | With `pattern.from` naming a master of ours: its colours are sampled (a few tones per material, as the style asks), and for wood or worn metal, patches of its grain are cut and laid into each plank or plate. Patches are chosen by the seed, so the same description always draws the same picture | [O], card `pt-mix`: the mix |
| **PT4 Shipping** | Through the same route as any picture of ours: a record that opens with how it was made ("Drawn by script from a pattern description; colours and grain from MASTER"), its `.export.json`, the edge check, the art audit. The art audit classes a record by its first statement, so it learns one new kind (drawn, with or without an AI source) [I: read when built] | [A] |
| **PT5 Offered on the Picks page** | A drawn pattern's tries are drawings at different settings (a scale, a spacing, a source try), offered as any other pick's, with each laid four by four on the card, since seams are what this is for | [A] |
| **PT6 All three of her floors at once** | Her deck plating, rubber mat and wood deck drawn together at the scale used now (64 pixels a cell [I]), her mat and wood deck with colours and grain from the tries the owner chose (PT3), each offered on the Picks page beside the shipped one and judged on her in play. As first proposed it was her tread plate alone at 48, 64 and 96 pixels a cell, to settle the scale; the owner chose all three at the scale used now | [O], card `pt-first-try` |
| **PT7 Every game** | The drawer (`patterns` in phobos-modkit) knows no game. A game gives it data: pixels a cell, the texture sizes it wants (RimWorld: square, a power of two, or heights with many factors of two for the mip chains the owner's Waylith unpacks; `scripts/AGENTS.md`), whether a tile is opaque, and where its pictures ship | [A] |
| **PT8 What a next game needs** | Its row of data (PT7), and its own route to ship and record a picture, as `scripts/art/` is RimWorld's today. Phobos Ostranauts' floor and wall tiles, and any later game's floors, are the likely next users [I] | [A] |

## As built (24 Dec 2026)

- **The drawer is the kit's `patterns` command** (`external/phobos-modkit/docs/patterns.md`): `stripes`, `planks` and `tread`. It draws four
  times larger on a canvas that wraps round, then averages whole blocks. `tiles` and `grating` (PT2) wait for a surface that needs one [A].
- **Colour and grain (PT3)**: a colour may be a number, the source picture's tone so far up from its darkest. Grain is a patch of one of its
  boards or ribs, chosen by the seed. Tread takes colours only, since its source's bars are drawn into its steel [A].
- **RimWorld's half is `scripts/art/draw_patterns.py`** (PT4, PT5): it draws the tries a request describes, records each and offers them. A
  picked try goes in through `ship_picks.py` or the Companion's own press, only if its description still draws the very picture picked.
- **The floors' request is `assets/phobos-submarines/requests/floor-patterns.json`**. Each floor's tile is the whole 1,024 pixel picture (16
  cells), so its boards, plates and shades do not repeat cell by cell. The colours come from the masters of the pictures that ship now: try 1
  of `hull-structure` for the plating, try 1 of `hull-floors` for the mat, and try 2 for the wood.

| Floor | Try 1 | Try 2 | Try 3 |
| --- | --- | --- | --- |
| Deck plating | One plate to a cell, as now | Plates two cells by two | Plates two cells by one, laid like bricks |
| Rubber mat | 16 ribs to a cell | 12 | 8 |
| Wood deck | Boards 4 to a cell, two cells long | 8 to a cell, two cells long | 4 to a cell, four cells long |

### Her floors in the mod (27 Dec 2026)

**The owner's picks [O]: every one ships, in this order.** Plating 1, 2, 3; mat 1, 3; wood deck 1, 3. What was made of the order is the agent's [A]:

- **The first of each is the floor she had**, with its new picture, so laid floors change by themselves. The deck under everything is plating try 1.
- **Each other try is a floor of its own**, laid by the player: `PhobosSubmarines_DeckPlatingLarge`, `DeckPlatingLong`, `RubberMatBroad` and
  `WoodDeckLong`. A mat or deck costs what its first layout does; the platings cost 2 steel and change nothing but the look.
- **All six share one button** in the Floors menu, and one can be laid straight over another [C, `GenConstruct.CanBuildOnTerrain`]: each gives the deck's affordance.
- **PT9, her plant room's plating** [O, card `pt-plant-room`: "Yes, matching the main deck"]: try 1's layout, its colours from the painted
  sheet her plant room was made from. It wanted no pick, so its request says who chose it (`chosen_by`), and so does its record. Her broad mat may be laid there too.
- `hull_floors.py` is gone and `hull_structure.py` no longer makes a deck: nothing they made of floors ships now.

## Slices of this design

| Slice | What | Waits on |
| --- | --- | --- |
| `pt-s1` | The drawer in phobos-modkit: `stripes`, `planks` and `tread`, seamless by construction, with tests on drawn tiles (PT1, PT2, PT7) | Built, phobos-modkit 1.329.0 |
| `pt-s2` | All three of her floors drawn together at the scale used now, her mat and wood deck with colour and grain from an AI try, offered on the Picks page beside the shipped ones and judged in play (PT3, PT4, PT5, PT6). Two pieces: `pt-s2.1`, the kit's colour and grain; `pt-s2.2`, her floors | `pt-s2.1` built, phobos-modkit 1.329.0; `pt-s2.2`: built, D'thorga Submarines 0.28.0 |
| `pt-s3` | Merged into `pt-s2` on the owner's answers of 20 Dec 2026: with all three floors drawn at once, colour and grain from an AI try is part of the first try | Merged |
| `pt-s4` | A next game's floors (PT8) | A sketch |
| `pt-s5` | Her plant room's plating drawn to match her main deck's (PT9) | Built, D'thorga Submarines 0.28.0 |

## The cards

The first two were answered by the owner on the Decisions page, and acted on here on 20 Dec 2026; `pt-plant-room` was answered and acted on on 27 Dec 2026.

| Card | Question | Options | The agent's lean [A] | The owner's answer [O] |
| --- | --- | --- | --- | --- |
| `pt-first-try` | Try drawn patterns first on her deck plating? | Her deck plating at three scales; all three of her floors at once; not now | Her deck plating: pure geometry, and it settles the scale for every floor | **All three of her floors at once** |
| `pt-mix` | Should a drawn pattern take its colours and grain from an AI try? | The mix: colours and grain from a try; drawn alone, colours from the style's palette; decide per surface | The mix: it keeps the hand-painted look RimWorld's own floors have | **The mix** |
| `pt-plant-room` | Her plant room has deck plating of its own, still an AI picture trimmed to lay without seams. Draw it as a pattern too? | Yes, matching the main deck; decide after seeing the first floors in play; no, leave it | Yes, matching: the two platings meet at the plant room's door | **Yes, matching the main deck** |

## Who chose what

- **The owner (19 Dec 2026):** the idea, deterministic or a mix of AI and deterministic, for surfaces like her floors, and for RimWorld in
  general and beyond.
- **The owner (by card, acted on 20 Dec 2026):** all three of her floors at once, at the scale used now; the mix.
- **The agent's, for the owner to revise:** every row's detail; the drawer in phobos-modkit; the kinds of pattern; merging `pt-s3` into
  `pt-s2`, which follows from the two answers. Not taken up: her deck plating alone first, and three scales of 48, 64 and 96.

- **The agent's (24 Dec 2026), for the owner to revise:** the three tries of each floor, and splitting `pt-s2` in two pieces.

## Limits and unknowns

- **How many pixels the game draws a cell of floor at is not read in code** [I]: terrain has no UVs in code (its scale is the shader's
  world tiling), so 64 is an inference. The three-scale try that would have answered it by eye was not chosen, so it stays one;
  a floor that looks too coarse or too fine in play is the sign to try another scale.
- **Whether a drawn floor sits well beside the game's hand-painted ones** is a judgement for the owner in play.
- **The techniques are long known**: seamless tiling, and laying patches of a sample to grow a surface ("texture synthesis",
  as in Alexei Efros and William Freeman's image quilting, SIGGRAPH 2001; cited from memory, not opened in this session). PT3 uses
  the simplest form, patches inside planks, with no learning.
