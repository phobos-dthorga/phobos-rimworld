# The catalogue of fittings, tunes and upgrades

**Status (30 Dec 2026):** built but for 71 pictures. **Built:** every fitting, tune, grade and upgrade in the guide and the game's
own guide, made from the Defs by one command, with grids and links on the Workshop pages. **Not built:** icons for the 71 that
have none (fg-s7.2). **Waits on:** the owner's picks.

The owner chose this on 27 Dec 2026 ("the full catalogue in the guide would be better") over putting every fitting on the Workshop
pages, which have 7,500 bytes each.

Labels: **[O]** the owner's word, **[A]** an agent's default, for the owner to revise.

## Read this first

- **One command makes it**: `python scripts/doc-tables.py --write`. The gate fails while a page is out of date.
- **Nothing in a row is typed.** The name and picture are the Def's own; the line is a sentence of the Def's own description, picked by its number.
  To change a line, change the description, or pick another sentence in `config/doc-tables.json`.
- **A new fitting fails the gate until it is put in a group** there, so none can be missed.
- **There are 400 things, not about 270**: `effects depth` leaves out the building upgrades.

| Mod | Fittings | Tunes | Vehicle upgrades | Building upgrades |
| --- | --- | --- | --- | --- |
| Framework | 66 | 9 | | 5 |
| Vehicles | 6 | | 144 | 5 |
| Signals and Society | 20 | | | 106 |
| Farming | | | 21 | 3 |
| Chemistry | | | | 8 |
| Submarines | | | 6 | |
| Weather | 1 | | | |

## The owner's cards of 27 Dec 2026

| Question | Offered | Answer |
| --- | --- | --- |
| How should each fitting look? | An icon in each row (recommended); drawn grids, then a table; both | **An icon in each row** |
| How should it be grouped? | By what it goes on (recommended); by purpose throughout; A to Z for each mod | **By what it goes on**: fittings by the guide's own groups, upgrades by the vehicle or building, armour shared by five trucks once |
| Where should the pages sit? | One page for each mod (recommended); inside today's chapters; one big page | **One page for each mod**, linked from today's chapters |
| Should each Workshop page get a small grid? | Just a link (recommended); a six-tile grid where it fits; leave them alone | **A six-tile grid where it fits**, with the link. The Framework's and the radio's pages have room for the link only |

## The rows

| ID | What | Detail |
| --- | --- | --- |
| FG1 | **One table for each group** [O] | Picture, name, one plain line. The picture is the file the mod ships, linked at 48 pixels, so nothing is drawn again |
| FG2 | **The line is picked, never typed** [A] | Usually a description's second sentence, which says what the thing does; its first says what it is. A long one may stop at a colon or semicolon |
| FG3 | **Nothing is missed** [A] | A thing in no group, or in two, fails the gate. One left out on purpose is named with the reason |
| FG4 | **Tie-ins say so** [A] | "(with Biotech)" after a name that needs another mod |
| FG5 | **Shared upgrades once** [O] | The armour kits on five trucks are one row, naming the trucks: a group with `fits` joins rows with the same name, picture and line (kit 1.345.0) |
| FG6 | **Building upgrades show their look** [A] | Most have no icon. A picture the building wears while it is fitted (its looks or overlay) stands in, where one exists. Built 28 Dec 2026: see [below](#the-radio-page-built-28-dec-2026) |
| FG7 | **Icons in the game's guide** [A] | Each row of a table draws its picture from the loaded mod, with no copies shipped. Built 29 Dec 2026: see [below](#pictures-in-the-games-guide-built-29-dec-2026) |
| FG8 | **Six-tile Workshop grids** [O] | Drawn by the kit's `workshop-cards`, on the pages with room: Vehicles, Farming, Chemistry. The others get the link ([as built](#the-workshop-pages-built-29-dec-2026)) |
| FG9 | **Icons for those with none** [A] | The navigation set, autopilot, night sight, radar and weather radar have none in the game either, nor do the Pegasus 11-61, the R-195, the extra flare dispensers and the A-10's uprated engines, the direction-finding set, 65 of the radio's building upgrades and five of the yard's, halls' and dock's; the owner gave the graphics card for the night of 29 Dec 2026, and picks each. An upgrade that never shows on its building has its picture on its card in the Upgrades window (Framework 0.972.0) |

## The vehicles' page, as built (28 Dec 2026)

- **181 upgrades and fittings in 104 rows.** The table above counts 144 upgrades, as `effects depth` does; the page also has those a
  tie-in patches into our trees (the spall liners, the gas vessels, the extra ring guns).
- **The Fathom's eight are left out** [A]: she is set aside and on no build menu. Taking her line out of `leave` in
  `config/doc-tables.json` makes the check ask for a group for her.
- **The body plates' line stops at its comma** [A]: the rest differs on each truck (tank, deck or tipping body), which would make three rows.
- **The lagged tank keeps three rows** [A]: fuel, paste and water each gain something different from it.
- **Fourteen rows have no picture**: eight extra guns, the third shower and the wash-up basin show another mod's picture in the game, and
  four aircraft fittings have no icon there either (FG9).

## The radio page, built 28 Dec 2026

[Radio, radar and satellite upgrades](../../player-guide/signals-upgrades.md) (slice fg-s3): 105 building upgrades and 20 vehicle radio fittings.
Every choice here is an agent's, for the owner to revise.

- **105, not 106**: the 160 m dipole's fan wires are no longer offered, so they are left out, with that reason in the config.
- **Grouped by exactly what they fit**, so a group's title answers "does it go on mine?". Most groups also have a **Fits** column, read from
  the upgrade's own `<buildings>`.
- **Pictures come from the building's looks** where the Defs give one (31). For nine more only our C# ties the picture to the upgrade (a dipole's
  masts, the link beam, the laser head), so the config names the file.
- **19 are cut out of a larger picture** into `docs/player-guide/images/signals-upgrades/`: an antenna drawn on a mast's canvas was a speck at
  48 pixels. `doc-tables.py --write` cuts them again when the art changes. Never edit one by hand.
- **65 upgrades and one fitting have no picture**, as in the game: a card inside a case, a wire, a cable in a trench. New art is FG9's question.
- **The three `RadioFittingDef`s are not shown**: they are the figures behind the aviation, marine and remote control fittings, never a choice.

## The last pages, built 29 Dec 2026

Slice fg-s4, on the owner's go of 29 Dec 2026 ("go through, `fg-s4`, towards, `fg-s7`, sequentially"). Every choice here is an agent's.

- **Two new pages**: [farm machine upgrades](../../player-guide/farming-upgrades.md) (24 upgrades in 16 rows) and
  [chemistry upgrades](../../player-guide/chemistry-upgrades.md) (8).
- **The submarines and the weather have no page of their own**: three rows and one row sit in their chapters instead. The owner's card
  of 27 Dec 2026 said a page for each mod, so card `fg-small-tables` asked, and **the owner keeps them in the chapters** (29 Dec 2026:
  "Keep them in the chapters"; the other option was a page for each, as first chosen). A mod gets a page of its own once it has more
  than a handful [A].
- **The sister boat's three are left out**: they are the strategic submarine's own, and the words above the table say so.
- **The harbour's five were in no slice** (the mooring post's, the harbour board's, the dock pumps): they are at the foot of the
  vehicles' page. The yard's three and the generator halls' two are at the foot of the Framework's.
- **A tree two models share names both** (the Thane T60 and its F, the two Tillman cultivators): `holders` takes a list (kit 1.351.0).
- **A tractor's gain in weight is not in the row**: it differs on each, and would have made five rows of one.
- **Five have no picture in the game either**: the faster pump, the second roller set, the two radiator fans and the dock pumps (FG9).

## Pictures in the game's guide, built 29 Dec 2026

Slice fg-s5, on the same go (kit 1.352.0, D'thorga Framework 0.971.0). Every choice here is an agent's.

- **The first column of pictures alone becomes each row's picture**, on every page of the guide, not only the catalogue's: 255 rows on
  seven pages on the day it was built.
- **A mod's own texture is named, never copied**, so the download grows only by the pictures cut out for the guide (20 small files).
- **A row whose picture belongs to a mod that is not loaded shows none**, and its words stay in line with the others. A table where not one picture is found has no
  picture column.
- **Pictures are 44 pixels**, near the 48 of the web page, and a row's words sit level with the picture's middle.
- **A long table is measured once**, when its page opens, and only the rows in view are drawn. Before, every row was measured on every frame.
- **The Framework goes to the Workshop first**: an older one does not know a row's picture, and would log an error for each. The kit's
  `batch-plan` holds a mod back while its library on Steam is older.

## The Workshop pages, built 29 Dec 2026

| Page | Its grid | Its link goes to |
| --- | --- | --- |
| Vehicles | **An upgrade for every job**: long-range array, diamond core bit, loading grab, electric pump, second cargo hook, fire-fighting tank | Vehicle upgrades |
| Farming | **Upgrades for the machines**: wide grain front, corn header, tank extension, dual rear wheels, wing extension, fast auger | Farm machine upgrades |
| Chemistry | **Upgrades for the works**, in place of "Run and refine the works": the six every colony can fit | Chemistry upgrades |
| Framework | none, for want of room | Fittings and tunes |
| Signals and Society | none, for want of room | Radio, radar and satellite upgrades |
| Submarines | none: three upgrades are not a grid | her chapter's table |
| Weather | none: one fitting | the weather mast |

- **The tiles are the agent's pick** [A]: one per kind of vehicle or machine, each doing something a player would want it for.
- **Farming's grain card gained a seed grain tile** where "Machine upgrades" was, and Chemistry's pipes and valves moved into words under its bulk stores.
- **Medical, Patches, Factory Additions, Industry and Water Tap have no link**: the catalogue has nothing of theirs.
- **The Framework's and the radio's pages are nearly full**: about 30 bytes left of 7,500 as sent, so the next line there needs one taken out.
- **No version was raised for them**: a page can be sent by itself (kit 1.344.0). The owner sends them from D'thorga Companion.

## Icons for those with none, begun 29 Dec 2026

Slice fg-s7, on the same go, in two pieces. Every choice here is an agent's.

- **fg-s7.1, built** (D'thorga Framework 0.972.0, D'thorga Signals and Society 0.585.0): `PhobosBuildingUpgradeDef` has an `iconPath`. The Upgrades window draws
  it 48 pixels wide at the left of the card, and both guides show it. A card with none keeps its words' full width.
- **The window has a preview now** (`tools/Previews/UpgradeScenes.cs`, kit 1.352.1). Its first drawing showed "In place of: none." on every card: the game's `ToCommaList` says
  "none" for an empty list. Mended there and in one message of the radio's; [mistakes](../../modding/mistakes.md#an-empty-list-that-says-none) has it.
- **The repeater and the VLF receiver show the pictures their vehicle fittings had**. The two files moved from the Vehicle Framework folder to the
  mod's common one, so they load without that mod; their texture paths are the same.
- **fg-s7.2, the 71 pictures**: made on the owner's own graphics card with our own icons as the only references, two tries each, one card each on the
  Picks page. Nothing is named in a Def until the owner has picked it.
- **71, not one for each**: the same thing on two stations has one picture (the HF modem, the digital interface, the halls' radiator fans), and so do
  seven dipoles' fan wires, and frequency hopping with the radars' frequency agility.
- **Three vehicle fittings that borrow the repeater kit's picture** (the Morse key, the aviation radio and the marine radio) take the new ones too.
- **An upgrade that shows on its building has no small icon**: its card already draws the building with it fitted. Card
  `fg-icons-for-shown-upgrades` asked, and **the owner agreed** (29 Dec 2026: "Only those you cannot see"; the other option was an icon
  for every upgrade, about 40 more). So the 71 are the whole of fg-s7.2, and no more are made.

## Checked against the other designs

- **[The in-game guide](in-game-guide.md)**: a page ships with one mod, which is why there is a page for each. Its coverage report (IG11) is not built;
  FG3 does that job for fittings and upgrades.
- **[Upgrade queues](../archive/upgrade-queues.md)** and the fittings window are untouched: this only reads their Defs.
- **The F-35B and attack runs** (`f35`, `ar`) will add fittings and upgrades. FG3 makes their commits place each one.
- **The Workshop pages** were rewritten on 27 Dec 2026; FG8 adds to their card lists and keeps to their size budget.

## What stays as it was

- **`truck-upgrades.png` and `fittings-and-tunes.png` are gone**: the two pages replaced them.
- **`vehicle-parts-and-kits.png`** stays: it shows items made at the bench, not fittings, so no catalogue page covers it.
- **The workshop chapter's own tables stay** [A]: they hold what no Def says (which row to look for, 750 W while a block heater heats, links onward).

**What a next game needs**: a reader for its own data files (`def_facts`, with a label, a description and a picture); the rest is the kit's.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (29 Dec 2026):** slices fg-s1 to fg-s6 and piece fg-s7.1 are built, so every upgrade, fitting, tune and grade of ours is in the guide: the
Framework's page, [Fittings and tunes](../../player-guide/fittings-and-tunes.md), the vehicles', [Vehicle upgrades](../../player-guide/vehicle-upgrades.md),
the radio's, [Radio, radar and satellite upgrades](../../player-guide/signals-upgrades.md), the [farm machines'](../../player-guide/farming-upgrades.md),
[chemistry's](../../player-guide/chemistry-upgrades.md), and a table each in the [strategic submarine](../../player-guide/strategic-submarine.md#her-upgrades)
and [weather](../../player-guide/weather.md#away-from-home-the-weather-mast) chapters, all made by one command. The game's own guide shows
the same pictures, and each mod's Workshop page links to its own. Icons for those that have none are piece fg-s7.2, and wait for the owner's picks.
