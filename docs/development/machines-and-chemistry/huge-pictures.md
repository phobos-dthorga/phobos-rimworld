# Picturing gargantuan things: the design of slice hm-s15 (30 Dec 2026)

**Status (31 Dec 2026):** rows HM75 to HM96, slice hm-s15 in eight pieces. **Built:** the picture budget tool, hm-s15.1
(phobos-modkit 1.361.0), the run that takes the two measurements, hm-s15.2 (Framework 0.1016.0, phobos-modkit 1.362.0), parts
laid out by data, hm-s15.3 (Framework 0.1015.0), the three trials (hm-s15.4 to hm-s15.6), and the rule written from them,
hm-s15.7. **Waits on:** the measuring run's night, for its figures (hm-s15.8), and the furnace's parts seen in play.

## The owner's go and answers (30 Dec 2026)

Asked by card in the session that checked this plan; the plan itself was not changed.

| Asked | The owner's answer [O] | What it means |
| --- | --- | --- |
| Which pieces get the go to build | "The three free pieces" | hm-s15.1 (the budget tool), hm-s15.2 (the two measurements) and hm-s15.3 (the layout of parts) may be built. No trial is drawn and no money is spent on this go |
| The ceiling for the three paid trials, now or later | "US$5 in all" | One ceiling across hm-s15.4, hm-s15.5 and hm-s15.6 together, against the estimate of about US$3.25. Each trial still asks its own go, with its budget from HM75 in front of the owner (HM94) |
| The most that may be spent on every picture of the two waves, the trials among them (31 Dec 2026) | "Up to US$8, all at once" | In place of the US$5 above; hm-s15.4 and hm-s15.6 have their go. [The order](huge-machines-and-process-machinery.md#the-order-to-build-in-31-dec-2026) |
| When the two measurements may run | "In the night queue" | HM78 to HM80 run overnight with the other queued work, never while the owner plays |
| Whether they may be taken one night (card `hm-measure-night`, 31 Dec 2026) | "Yes, any night the game is closed" | Any session may start night 50 on a night with RimWorld closed; no further word is needed |

**What this is:** the full design of part one of [Huge machines and process machinery](huge-machines-and-process-machinery.md)
(rows HM1 to HM14 there, which stay as the survey). It comes first: the kiln, the crane, the open cut and the blast furnace all
wait on it.

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source; **[M]** read with a tool or from an installed file on 30 Dec 2026; **[code]** read in our code, Defs or records;
**[mine]** the agent's arithmetic from such a figure.

## Read this first

- **No rule for huge pictures is written yet, by the owner's choice** [O, card `hm-pixel-floor`: "Judge by trial first"]. One
  unit is drawn both ways and the owner picks with both in front of them; the rule is written from that (HM95).
- **The limit is by picture budget, not by cells** [O, card `hm-home-size`: "By picture budget, with about 625 cells as a
  guide"]. So the budget tool (HM75) is built before anything is paid for.
- **Two of our largest things already ship below the detail we thought was the floor** [M]: the great bowl at 72 pixels a cell
  and the dry dock's gate at 64, against the submarine's 83 and the AC-130U's 86. Nobody has called either poor. The trials ask
  the owner's eye, not these figures.
- **Nothing prints a set of sub-pictures for a plain building today** [code]. The nearest, upgrade looks, needs an upgrade fitted.
  HM82 is that mechanism.
- **A test picture never sits in a shipped mod's folder** [code: the game loads every picture in a mod's folder whether or not
  anything draws it].
- **The 3D method stays on paper** [O: "Research on paper first"]. Nothing here installs Blender or plans a trial of it.

## What was found while planning (30 Dec 2026)

Each corrects a sentence in the survey; the hub's own lines were mended in the same commit.

| Found | Where it was read |
| --- | --- |
| **Memory differs by format.** A picture with alpha is packed as BC7: 1.33 bytes a pixel with its zoom chain. An opaque paint mask is BC1: 0.67 | Installed `.dds` headers [M]. The kit's `rimworld-textures.md` gives the packing rule, not these rates |
| So the AC-130U's six body files come to about **72 MiB, not the 96** her record gives, which used one rate for all six | [mine], from the same headers |
| The loader for packed pictures has no size check at all, and the largest side the engine itself states is the card's own limit or 16,384, whichever is less; the game asks for it only for its atlases (put right on 30 Dec 2026: this row had said no constant of 16,384 was found) | The decompile, through `scripts/query-code.py` [M] |
| By the arithmetic, one square picture with alpha, packed and unpacked: 2,048 px 5.3 and 21 MiB; 4,096 px 21.3 and 85; 8,192 px 85.3 and 341; 16,384 px 341 and 1,365 | [mine]; the first is confirmed on the installed great bowl. **None is read from the card** |
| The paid service's current prices are far below the old table: a medium 3,840 x 1,280 picture has a ceiling of US$0.074 | `paid-image-generation-rules.md` [code] |
| The kit's patterns draw floors only: opaque, three kinds (`stripes`, `planks`, `tread`), 2,048 px at most | `external/phobos-modkit/docs/patterns.md` [code] |
| `game-runs` starts the real game with a data folder of its own, not a copy of the game, and loads only mods on our products list or the owner's whole list | `external/phobos-modkit/docs/game-runs.md` [code] |
| **No tool of ours read graphics memory** until phobos-modkit 1.362.0 (hm-s15.2). `perf.py watch` reads the game's private bytes, where pictures are only part of "outside .NET" | [code] |

## The picture budget tool (hm-s15.1; HM75 to HM77)

| Row | What | Detail |
| --- | --- | --- |
| HM75 | **`picture-budget`, a kit command with no game in it** | Given a list of pieces (pixels wide and high, alpha or not, how many facings, how many copies of the file), it says the megabytes each holds, packed and unpacked, and the total. The packing rule is data passed in: for RimWorld, the rates above and the rule that a zoom level four or more pixels tall must be a multiple of four high [code]. **A next game needs** its own rates and rule as a small file |
| HM76 | **It reads a plan before any art exists** | A design's layout file (HM82) or a plain list in JSON. It also says the canvas each piece should have, in steps of 256 px [code, `damage-marks.md`], and the pixels a cell that gives |
| HM77 | **Every design here states its budget from it** | The hub's rule ("every design states its picture budget before any art") is held by a line in each unit's record, written by the tool. It replaces sums by hand, which gave the 96 MiB above |

**Built on 30 Dec 2026 in phobos-modkit 1.361.0.** From `external/phobos-modkit/python`:
`python -m phobos_modkit picture-budget --file PLAN.json --game rimworld`. How a plan is written, and every figure of the rule, is in
the kit's `docs/picture-budget.md`.

- **It uses the sums the texture tools read real files with**, moved to the kit's `dds.py` so there is one copy. Held against every
  encoded texture of our mods installed that day, all 2,381, it gave each file's size to the byte [M].
- **It also says which pictures would not stay packed**, and so hold about four times as much or more, with the canvas that puts
  each right.
- **It prints the line HM77 asks for**, to paste into a unit's record.
- **It reads a plain list only; reading a layout file (HM76) is still to do.** A layout (HM82) gives its sheet's size in pixels, and for
  each part a region in pixels and a size in cells: the sheet is one piece, and each part gives its pixels a cell.
- **It is arithmetic.** What the card itself holds is hm-s15.2's to measure; a corrected rate goes in the kit's
  `games/rimworld/picture-budget.json`.

## Two measurements (hm-s15.2; HM78 to HM81)

Both are asked of the owner when the piece is planned, and **nothing attaches to their own game**: each runs through `game-runs`
on its own data folder, from the night queue or on the owner's word, with the game closed [code].

| Row | What | Detail |
| --- | --- | --- |
| HM78 | **The largest picture the game truly takes** | A small test mod, kept outside every shipped mod and never committed with pictures, holds one test picture at 4,096, 8,192 and 16,384 px, as PNG and as packed DDS, since the two load by different paths [M]. A new kind of run places a building that uses each and writes what the game holds: width, height, format, zoom levels, and the card's own stated limit |
| HM79 | **Graphics memory, read from the card** | The same run, with one huge picture packed and one not, and the card's memory read from outside before and after, by Windows' own counter for a process's graphics memory. **This needs nothing installed** if that counter serves; if it does not, the agent asks the owner for a tool, naming it and its licence |
| HM80 | **On both engines** | The owner plays on Waylith [code, `scripts/AGENTS.md`]; a result there may not hold on the ordinary engine, so the run says which it used, and both are run where both are installed |
| HM81 | **What changes after** | The "4,096 pixels at most" sentences in `vehicle-ac130u.md` and `vehicle-c27j.md` are put right with the measured figure, and the rates above gain "measured" or are corrected |

**Its cost, said as the measuring rules ask** (`rules/measuring.md`): the new kind of run only exists in a run started for it,
adds nothing to play, and its report states how long the run took apart from the figures.

### As built (30 Dec 2026; the run has not been taken yet, so there is no figure)

How it runs is in [the game running itself](../tools-and-code/game-runs.md#the-test-pictures-run-huge-pictures-hm78-to-hm81-30-dec-2026).
What differs from the rows above, and what was found while building:

- **No test mod is needed.** Each picture stands in a folder of its own in the tools' cache, laid out as a mod's, and the game reads it
  as it reads a mod's. So nothing goes in the game's Mods folder or its mod list.
- **Each size is held three ways, not two** [A]: the engine packs a plain PNG itself as it loads (BC7), whatever the game's own texture
  compression setting says, so a PNG and a packed DDS should come to the same. The third is a PNG the engine is told to leave
  unpacked, by a file name ending in `_Uncompressed`: that is HM79's "one not" [code, the decompile].
- **A picture reaches the card when it is first drawn, not when it loads** [code, the decompile], and may move to the computer's own
  memory when the card is full. So the run looks at the building before it reads, and reads both kinds of memory.
- **Windows' own counter serves**: it was read for running programs on 30 Dec 2026, in 0.3 ms a reading, so no tool is asked for.
- **HM80: only Waylith can be measured.** RimWorld 1.7 as installed here runs on Waylith alone; the ordinary engine is RimWorld
  1.6's, which our mods don't support. The run still names the engine it used.
- **HM81 is a piece of its own, hm-s15.8**, since it needs the figures. Its sentences are in `vehicle-ac130u.md`, `vehicle-c27j.md`
  (in the archive), and the hub's "The largest texture" row and HM12; the rates are in the table above and in the kit's `picture-budget.json`.

## Parts laid out by data (hm-s15.3; HM82 to HM86)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM82 | **A building's picture may be a layout of parts.** A Def extension lists pieces: which part, where on the footprint, how large, at what angle, in what order, and optionally a count and a step so one part repeats in a row. They are printed into the map mesh with the building, so they cost nothing a frame [code, as `CompPhobosBuildingUpgrades.PostPrintOnto` prints one] | **Lets** a unit far past the services' reach be drawn at full detail. **Stops** nothing: a single picture stays the ordinary way. **Changes** how a huge unit is made: many small pictures and a file, not one great one. **Noticed by** nothing in play: stated, not by accident | None |
| HM83 | **The model is the wire dipole's** | `DipolePiece(Part, X, Z, Width, Height, AngleDegrees, Order)` ships today, with its layout in code and game-free tests [code]. Here the layout is XML, so another modder can lay out a unit without C# | None |
| HM84 | **One sheet for a unit's parts** | Each distinct part picture would be its own draw call [code]: the game prints a building into the one map section that holds its middle, one draw for each picture and height. So a unit's parts ship as one sheet and each piece names a region of it; `cut_sheet.py` already cuts such sheets for input [code] | None |
| HM85 | **A piece may belong to a stage, a fitting or a state** | `stage` (it stands once that stage of a build in stages is done, which is HM14: no picture for each stage), `with` and `without` (as upgrade looks have), and `when` (lit, cold, working), so a furnace glows by swapping one piece | None |
| HM86 | **The same layout names the plant's vessels** [A] | A piece may carry the key of the vessel it is, so the works' flow sheet (HM21) and the picture agree by construction. Optional: a piece with no key is only a picture | None |

**Where it lives** [A]: beside the upgrade looks in the Framework's core, sharing their printer, because builds in stages (core)
and upgrade looks (core) both use it. `python scripts/framework-homes.py check` decides: if it refuses, the extension starts in
the plants' part and moves when its second user comes (`rules/libraries.md`).

**As built** (Framework 0.1015.0): `PhobosPictureLayoutExtension`, its comp and the shared printer are in
`src/PhobosFramework/Upgrades/PictureLayout.cs`, the arithmetic in `Rules/PictureLayoutRule.cs`, and the guide for modders in
[picture-layouts.md](../../modding/picture-layouts.md). `framework-homes.py check` accepts it in the core. What the design did not say [A]:

- **All the parts lie on one slope, as one picture would.** The game lifts the far edge of every picture it prints, so parts each on a slope of
  their own would cut through one another. A part rises over another only where the two overlap, by a hair, and never as high as an upgrade's look.
- **`drawSize` must cover the layout**: the game stops drawing a building once that size is off the screen. A layout that reaches past it is
  named at start-up.
- **A frame built in stages may show the layout of what it becomes** (`sameAs`), so the parts are written once.
- **Working and idle are known for any building**; a state of its own needs a small interface.
- **For the budget tool** (HM76): a layout holds `sheetSize`, each part's region in pixels and its size in cells, which is all a budget needs.

**What moves, and does not** [code]: a part printed into the mesh cannot slide or turn. A part that moves is drawn each frame
while on screen, as the great bowl's nine are. So a kiln's turning (HM88) is one moving strip, counted in its budget, and stops
being drawn when the kiln is off screen or the "drawn far out" rule of the bowl applies.

## The three trials (hm-s15.4 to hm-s15.6; HM87 to HM94)

Cheapest first, **each on the owner's go**, each paid run with `--dry-run` first and `--max-usd` on the real one, two tries a
picture, the owner picking by card [code, `assets/AGENTS.md`]. A paid-only run may go while the owner plays; anything on the
graphics card waits for the game to be closed.

| Row | Trial | How | What it answers | Paid, at most [mine, from the current table] |
| --- | --- | --- | --- | --- |
| HM87 | **The rotary kiln, 4 x 30** [A] | A shell section, a tyre with its rollers, the girth gear, the hot end's hood and the cold end's feed are each drawn once; the shell repeats by script along the length | Whether a section with structure reads as painted when it repeats (the hub's HM3) | Five parts, two tries each: about US$1 |
| HM88 | Its turning | One narrow strip of highlight that slides across the shell while it works | Whether one moving strip is enough to read as turning, and what it costs a frame | None |
| HM89 | **A new pattern kind in the kit for it** | The kit's patterns are opaque floors [code]. A shell needs a kind with an outline and alpha, or the kiln's sections are cut from a paid picture instead. **The trial tries the paid sections first**, and the kit gains a kind only if they show seams | Whether the kit needs a pattern kind with an outline | None |
| HM90 | **The cooling tower, 9 x 9** | One picture, the ordinary way: 1,152 px at 128 a cell, 1,728 px at one and a half times, inside every limit | The control: what "full detail" looks like at this size, to hold the other two against | One picture, two tries: about US$0.25 |
| HM91 | **The blast furnace, both ways** | The furnace, its three stoves, its skip and its cast house, about 16 x 12 in all [A]. **As parts** (HM82): each drawn alone on white at full detail, laid out by a file. **As one picture** at the most the service gives, about 3,840 px across, which is about 240 px a cell here, so "less detail" is tested by also showing it at half that | The owner's rule (HM95). And whether parts from different tries sit together as one painting, with light and shadow agreeing | Seven parts and one whole, two tries each: about US$2 |
| HM92 | **One plan that every part is drawn to** | A plan drawn by script, as the submarine's stage plans are, goes to the service with each part's request, with a named role [code] | Keeps the parts true to one whole | None |
| HM93 | **Shown fairly** | Both ways are put in the game on a copy of the owner's save by a `game-runs` screens run, at the same zoom, and shown side by side on cards drawn by `review_cards.py`: never a raw original beside a shipped size [code] | The owner judges what a player would see | None |
| HM94 | **Each trial states its budget first** | From HM75: megabytes as parts and as one picture, before the go is asked | Money and memory are both seen before any is spent | None |

**About US$3.25 for all three** [mine], against the US$5 ceilings the owner has given for a vehicle's pictures. The figure is an
estimate from the current price table; a real run's `--dry-run` gives the true one.

**Trial two is done** (31 Dec 2026): the owner gave its go by card, two tries were bought, and they picked **Try 2** as the tower's own picture. The near-copy check
had flagged both; the owner let Try 2 past it, and Try 1 stays off this repository. It ships at 1,280 x 1,280, since a canvas goes in steps of 256. **What it
showed:** one picture serves a round thing of 9 by 9 well. How the request was worded is in `assets/phobos-chemistry/requests/cooling-tower-paid.json`.
Picture budget (picture-budget, kit 1.375.0, RimWorld's rule): 1 piece, 1 file; 2.08 MiB packed, 8.33 MiB unpacked. Arithmetic, not read from a graphics card.

### Trials one and three (hm-s15.4 and hm-s15.6; 31 Dec 2026)

Both were shown on cards put together by script, not in the game: RimWorld was open, so HM93's run on a copy of a save was not taken. The cards are at
one zoom, whole, close and far.

- **The kiln (HM87): a painted section repeats without a seam.** Five parts, and the shell stands eight times. The owner picked **Try 2**. The end outlines of the
  shell are cut off, so one length meets the next. The kit needs no pattern kind for it (HM89).
- **The near-copy check marked both tries of the shell**, as like the game's nutrient paste dispenser. The owner: "it is absolutely a false alarm. No resemblance
  at all between the two. I believe colour and shading should play *a part* too". They are right that it reads no colour: it compares grey pictures only
  (`scripts/art/near_copy.py`), and a plain round tube has few marks to compare.
- **The furnace (HM91): the owner picked the parts**: "We'll trial #A and see how that goes". So the pick is on trial, and the one picture is kept on `art-masters` to go
  back to. Its hot air main had not been asked for as a part, and is cut from the one picture; the two sat together well, and so did parts from different tries.
- **Parts save memory only where something repeats.** The kiln's sheet holds a little over half of what one picture of it would at the
  same detail, which would be 5,760 pixels long, past what the service draws. The furnace's holds about
  what its one picture does, as only its stoves repeat. What the furnace gains is stages, a glow of its own, and no new picture for either (HM85).
- **As parts, sheet and whole together.** Kiln: Picture budget (picture-budget, kit 1.383.2, RimWorld's rule): 2 pieces, 2 files; 3.88 MiB packed, 15.5 MiB unpacked. Arithmetic, not read from a graphics card. Furnace:
  Picture budget (picture-budget, kit 1.383.2, RimWorld's rule): 2 pieces, 2 files; 8.09 MiB packed, 32.4 MiB unpacked. Arithmetic, not read from a graphics card.
- **The furnace as one picture**, at 160 pixels a cell: Picture budget (picture-budget, kit 1.383.2, RimWorld's rule): 1 piece, 1 file; 6.25 MiB packed, 25.0 MiB unpacked. Arithmetic, not read from a graphics card.
- **The furnace is at 185 pixels a cell, not 192**: its painted parts are no larger. The rule below came after they were bought.
- **Where they are:** `assets/phobos-chemistry/draw_huge_sheets.py` cuts the parts, lays out the sheets and writes each layout as XML in
  `assets/phobos-chemistry/layouts/`, ready for the session that builds the machine to add stages and states. `Things/TurningShine` is HM88's strip.

### Every other picture of the two waves (31 Dec 2026)

Bought on the one ceiling of US$8, two tries each, picked by the owner by card. They cost US$4.78 in all, both trials among them.

| For | Its budget |
| --- | --- |
| The yard: arc furnace, press, reheating furnace, stacks, bone works, heavy parts and goods | Picture budget (picture-budget, kit 1.383.2, RimWorld's rule): 11 pieces, 26 files; 18.0 MiB packed, 72.0 MiB unpacked. Arithmetic, not read from a graphics card. |
| The cell hall | Picture budget (picture-budget, kit 1.383.2, RimWorld's rule): 5 pieces, 14 files; 4.22 MiB packed, 16.9 MiB unpacked. Arithmetic, not read from a graphics card. |
| The retort, converter, hearth, their cutaways and goods | Picture budget (picture-budget, kit 1.383.2, RimWorld's rule): 5 pieces, 24 files; 13.7 MiB packed, 55.0 MiB unpacked. Arithmetic, not read from a graphics card. |
| The mill, and the kiln's cutaway | Picture budget (picture-budget, kit 1.383.2, RimWorld's rule): 2 pieces, 2 files; 2.84 MiB packed, 11.4 MiB unpacked. Arithmetic, not read from a graphics card. |

**A building on a pale slab is cut by colour alone** (`ai_off`, with `soft` at 80): the background AI took its dark outline for background, on every one of them.

## The rule, written from the trials (hm-s15.7; HM95, HM96)

**The rule stands in [assets/AGENTS.md](../../../assets/AGENTS.md)** since 31 Dec 2026, from the owner's three answers that day: parts for the furnace, on trial; the kiln
as parts; and "1.5 times, as vehicles", which is 192 pixels a cell.

| Row | What |
| --- | --- |
| HM95 | **The owner's pick becomes the rule**, in `assets/AGENTS.md`: when a thing is one whole picture at less detail, when it must be parts, and the floor of detail if there is one. Asked by card with both furnaces in front of them. The "one and a half times" rule is then said to be for vehicles, or widened, as the owner chooses |
| HM96 | **The 3D method is looked at again only then** [O]. Its facts are unchanged: Blender is free under the GNU GPL; pictures made with it would be ours; and **a modelling script of ours in this public repository would have to carry the GPL**, where our shared rule is that code is MIT (`rules/licences.md`, which names no copyleft). So a trial would need the owner's word on the licence first |

## The four questions

The behaviour here is for us who make the mods, not for a player. **Lets:** units of any size at full detail. **Stops:** paying
for a picture before its memory is known. **Changes:** a huge unit is designed as a layout first. **Who notices:** nobody in the
game, by choice; players notice only that huge things exist and the game still runs.

## Checked against the other designs

| Record or rule | How it meets this | What changed there |
| --- | --- | --- |
| `assets/AGENTS.md` | "A part that sits on a vehicle and stands alone is drawn alone on white and laid on by script" and the one and a half times rule both say "vehicle" | Nothing yet: HM95 writes the buildings' rule on the owner's pick |
| `archive/drawn-patterns.md` PT1 | A pattern has "no outline of its own" | Nothing: HM89 keeps a kiln's sections out of it unless the paid sections fail |
| `archive/strategic-submarine-yard.md`, `Building_PhobosStagedBuild` | Each stage has a whole picture today | Nothing: HM85 is offered to new builds in stages, and the submarine's three pictures stay |
| `vehicle-ac130u.md`, `ac130u-paid-record.md` | The body's 96 MiB | Left as written, with the correction recorded here: both are records of what was reckoned then |
| The hub, HM1 | Two sources were wrong | Mended in this commit |
| `config/designs/hm.json` | hm-s15 is firm, in seven pieces | hm-s15.5's picture is the cooling tower's own (hm-s1.5), and hm-s15.6's parts are the blast furnace's (hm-s14.4): a trial the owner likes is not drawn twice |

No saved handoff names these files [M, `design-progress queue-list --all`].

## Thought through ahead

- **Speed.** Printed parts cost nothing a frame; each moving part is counted. A unit with more than a handful of moving parts
  says so in its record.
- **Memory.** The budget tool before every picture. Parts shared by several units (a stair, a stack, a pipe run) are held once.
- **Other games.** The budget tool and the layout's arithmetic hold no game; a next game needs its packing rule and its own
  printer.
- **The game changing.** The printer uses the game's own plane printing, as five of our printers already do [code].
- **Strangers.** A layout is XML, so another author's unit may use it; the page in `docs/modding` is written when HM82 is built.

## Sources

The outside sources are the hub's, under [Pictures](huge-machines-and-process-machinery.md#sources): Wube Software's Friday
Facts 146 and 218 on rendering in layers, and the Blender Foundation's answers on its licence. Everything else here was read in
our own code, records and installed files. Neither source endorses our mods.
