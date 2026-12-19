# Drawn patterns: surfaces that repeat, drawn by a script, coloured from AI (19 Dec 2026)

**Status (19 Dec 2026):** design only; nothing is built. Its slices are listed in `config/designs/pt.json` (`pt-s1` to `pt-s4`); two cards
on the Decisions page (`pt-first-try`, `pt-mix`) wait for the owner, and every slice waits for a go.

The owner's idea (19 Dec 2026, after her floors had to be trimmed and blended to lay without seams): "Maybe in the future, this is the
type of thing that would be more suited to a deterministic art-style? Or even a mix thereof involving both AI and deterministic?", and
the same day: "it could apply for anything like this, Rimworld in general and beyond". Rows PT1 to PT8. Tags: **[O]** the owner's;
**[A]** the agent's proposal, for the owner to revise; **[C]** read in this repository's code or files on 19 Dec 2026; **[I]** the
agent's inference.

## Read this first

- **What it is:** a surface that repeats (a floor, deck plate, matting, grating, a fence's mesh) is drawn by a script from a short
  description: what the pattern is and its spacing. It is seamless because it is built that way, not mended afterwards [A].
- **The mix** [A, card `pt-mix`]: the script draws the structure (ribs, planks, seams, the tread's diamonds) exactly; its colours and its
  grain come from an AI try of the same surface, so it keeps the hand-painted feel a script alone tends to lose.
- **What stays with the AI:** anything with an outline of its own (a hull, a machine, a hatch, an item). Seams never matter there, and
  a script cannot give it its character [A].
- **The first try is her deck plating** [A, card `pt-first-try`]: it is pure geometry, and it can be drawn at three scales for the owner
  to pick in play, which answers the one figure no code gave: how many pixels the game draws a cell of floor at. Today 64 is the
  agent's reading [I], used by her deck plating, mat and wood deck alike (`scripts/art/hull_structure.py`, `TERRAIN_CELL`).
- **The tool is written for every game from the start** (the shared rule, `external/phobos-modkit/rules/every-session.md`, "Every game
  from the start"): the drawing goes in phobos-modkit, game-free, and what RimWorld needs is data (PT7).
- **The risk** [I]: RimWorld's own floors are hand-painted, so a drawn floor can look too clean beside them. The mix is the answer to
  that, and the owner's look in play is the test.

## What happened on 19 Dec 2026 [C]

Her two other floors came from the paid sheet `hull-floors`, the owner choosing the rubber mat of try 1 and the wood deck of try 2
(D'thorga Submarines 0.7.2). Laid four by four, each showed a grid: the generator had drawn a faint line round every tile, and its ribs
and planks did not repeat at an exact spacing. `scripts/art/hull_floors.py` trims 3% off every edge and blends each tile across its
own edges with itself rolled half a tile. That removed the grid, and left a faint wobble in a few of the mat's ribs where the blend
doubled them. Her deck plating (`hull_structure.py`) was tiled the same way. Each fix was after the fact; a drawn pattern needs none.

## The design

| Row | What | Tag |
| --- | --- | --- |
| **PT1 What counts as a pattern** | A surface with no outline of its own that repeats edge to edge: floors, deck plate, mats, grating, wallpaper-like panels, a fence's mesh. In other games, the same: floor and wall tiles, roads, roofs. Not an item, a machine or a vehicle | [A] |
| **PT2 The pattern's description** | A few lines in the request's `art_plan` under `pattern`: its kind (`stripes`, `planks`, `tread`, `tiles`, `grating`), its spacing in pixels of the finished tile, its seams, its colours, and a seed. The drawn tile repeats exactly, so the tile is seamless by construction, at any size | [A] |
| **PT3 Colour and grain from an AI try** | With `pattern.from` naming a master of ours: its colours are sampled (a few tones per material, as the style asks), and for wood or worn metal, patches of its grain are cut and laid into each plank or plate. Patches are chosen by the seed, so the same description always draws the same picture | [A], card `pt-mix` |
| **PT4 Shipping** | Through the same route as any picture of ours: a record that opens with how it was made ("Drawn by script from a pattern description; colours and grain from MASTER"), its `.export.json`, the edge check, the art audit. The art audit classes a record by its first statement, so it learns one new kind (drawn, with or without an AI source) [I: read when built] | [A] |
| **PT5 Offered on the Picks page** | A drawn pattern's tries are drawings at different settings (a scale, a spacing, a source try), offered as any other pick's, with each laid four by four on the card, since seams are what this is for | [A] |
| **PT6 Her deck plating first** | Her tread plate drawn at 48, 64 and 96 pixels a cell, laid on her deck in the game, so the owner judges the scale in play. The scale picked becomes the terrain figure for every floor of ours, and her mat and wood deck are redrawn to it | [A], card `pt-first-try` |
| **PT7 Every game** | The drawer (`patterns` in phobos-modkit) knows no game. A game gives it data: pixels a cell, the texture sizes it wants (RimWorld: square, a power of two, or heights with many factors of two for the mip chains the owner's Waylith unpacks; `scripts/AGENTS.md`), whether a tile is opaque, and where its pictures ship | [A] |
| **PT8 What a next game needs** | Its row of data (PT7), and its own route to ship and record a picture, as `scripts/art/` is RimWorld's today. Phobos Ostranauts' floor and wall tiles, and any later game's floors, are the likely next users [I] | [A] |

## Slices of this design

| Slice | What | Waits on |
| --- | --- | --- |
| `pt-s1` | The drawer in phobos-modkit: `stripes`, `planks` and `tread`, seamless by construction, with tests on drawn tiles (PT1, PT2, PT7) | A go |
| `pt-s2` | Her deck plating drawn at three scales, offered on the Picks page and judged in play; the scale picked becomes the terrain figure (PT4, PT5, PT6) | A go; `pt-s1` |
| `pt-s3` | Colour and grain from an AI try (PT3), then her mat and wood deck redrawn with it at the scale picked, offered beside the shipped ones | A go; `pt-s2`; card `pt-mix` |
| `pt-s4` | A next game's floors (PT8) | A sketch |

## The cards

| Card | Question | Options | The agent's lean [A] |
| --- | --- | --- | --- |
| `pt-first-try` | Try drawn patterns first on her deck plating? | Her deck plating at three scales; all three of her floors at once; not now | Her deck plating: pure geometry, and it settles the scale for every floor |
| `pt-mix` | Should a drawn pattern take its colours and grain from an AI try? | The mix: colours and grain from a try; drawn alone, colours from the style's palette; decide per surface | The mix: it keeps the hand-painted look RimWorld's own floors have |

## Who chose what

- **The owner (19 Dec 2026):** the idea, deterministic or a mix of AI and deterministic, for surfaces like her floors, and for RimWorld in
  general and beyond.
- **The agent's, for the owner to revise:** every row's detail; the mix as the lean; her deck plating first; three scales of 48, 64 and 96;
  the drawer in phobos-modkit; the kinds of pattern.

## Limits and unknowns

- **How many pixels the game draws a cell of floor at is not read in code** [I]: terrain has no UVs in code (its scale is the shader's
  world tiling), so 64 is an inference; PT6 answers it by eye.
- **Whether a drawn floor sits well beside the game's hand-painted ones** is a judgement for the owner in play.
- **The techniques are long known**: seamless tiling, and laying patches of a sample to grow a surface ("texture synthesis",
  as in Alexei Efros and William Freeman's image quilting, SIGGRAPH 2001; cited from memory, not opened in this session). PT3 uses
  the simplest form, patches inside planks, with no learning.
