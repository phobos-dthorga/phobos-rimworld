# Dense Workshop pages: pictures that carry many features

**Status (14 Dec 2026):** the drawer is phobos-modkit's `workshop-cards draw` (kit 1.241.0; moved from `scripts/art/workshop_cards.py` on 14 Dec 2026, every picture redrawn the same, pixel for pixel), and `workshop-cards check` (kit 1.242.0) says which pictures are out of date; from kit 1.243.1 an upload freezes a page's pictures at the tag `<Mod>-v<version>`, made and pushed at upload, and the page budget is measured as sent, which `tests/test_workshop_page_size.py` holds every page to; Radio, Medical, Patches, Farming, Chemistry, Factory Additions, Weather and Water Tap have draft dense cards. Framework has three grids and a facts card; Vehicles has composed and tinted fleet pictures. The Companion Pictures tab is built (Companion 0.177.0 and 0.178.0). Every page was redrawn on 14 Dec 2026: 13 empty tiles were filled from shipped textures (Farming 5, Weather 3, Radio 5), and seven cards were added for features since 8 Dec (Radio: ships at sea, wars and client states, computers and orbit, paper and money; Chemistry: rocket fuel; Farming: wood and pulp; Vehicles: the harbour). The 27 tiles still empty, out of 154, wait on the local night request `assets/phobos-previews/requests/night-31-workshop.json` and the owner's picks.

The owner's request of 8 Dec 2026: "pretty up" the Steam Workshop descriptions with inline pictures that carry more, denser
information than words alone, "seeing as just how many features are within most of our RimWorld mods", queued for the GPU run, with
a script or Companion plugin first if achievable. This builds on the owner's choice of 30 Nov 2026 (pictures first, text behind;
hosted from the public repository) and its tool, `scripts/art/workshop_cards.py`.

## What was built first (8 Dec 2026)

`workshop_cards.py` had three layouts, each one picture with one line. Two dense layouts were added:

| Layout | What it holds | Pictures it needs |
| --- | --- | --- |
| `grid` | A headline, then tiles: an icon, a label and a short line each, `columns` across (default 3) | Icons: the mods' own shipped textures, or night-run icons |
| `facts` | Big figures with a label under each (counts, ranges, tie-ins), `columns` across (default 4) | None |

Both are drawn as PNG at 1270 px wide (twice Steam's ~635 px), words laid on by script, with a record beside each picture. A grid
of six tiles is 616 px high; nine tiles 866 px.

**Words in a picture cannot be searched or translated** (agent default, the reason behind "text behind" on 30 Nov): each grid's and
facts card's words are also written as text under it on the page.

## Finding: most pictures need no GPU at all

About 1,100 textures already ship in our mods (Radio alone 340; every vehicle has dozens; fittings 49, camp 38, airdrop 25). A grid
built from them costs nothing and is true to the game, since it shows what players will see. **The GPU queue is only for the gaps**:
features drawn as nothing but a button, or with no picture yet, and for scenes.

## The queue, page by page

Order is by how many features a page hides behind words (README rows) and how soon it is likely to be published. Framework's page
was first on 30 Nov and keeps its three cards.

| # | Page | Features (README rows) | Grids to draw | Facts card | GPU gaps (local icons) | Paid scenes |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Radio | ~200 | Four grids drawn: on the air, further afield, radar and defence, people and mail | drawn | seven icon gaps below | header, 1 section |
| 2 | Framework | ~210 | Three grids drawn: vehicle systems, camp and air drops | drawn | none | has 3 |
| 3 | Vehicles | ~76 | Two fleet grids drawn from bodies and parts | drawn | none | header |
| 4 | Medical | ~109 | two grids drawn | drawn | one gap below | header |
| 5 | Patches | ~87 | one grid drawn | drawn | eight gaps below | none |
| 6 | Farming | ~46 | two grids drawn | drawn | five gaps below | header |
| 7 | Chemistry | ~37 | two grids drawn | drawn | none | hero exists (night 24) |
| 8 | Factory Additions | ~28 | one grid drawn | drawn | six gaps below | header |
| 9 | Weather | ~24 | one grid drawn | drawn | three gaps below | hero exists (night 24) |
| 10 | Water Tap | ~24 | one grid drawn | no | five gaps below | header |

**Never other authors' art on our pages** (the art rules): a tie-in tile uses our own picture or a plain symbol.

## How each page goes (one session per page)

1. Draft the page's `workshop/<Mod>/cards.json` tiles from the README and the shipped textures (no GPU).
2. Draw it into a scratch folder and show the owner (Picks page or a card).
3. Gaps go into the next night request (`assets/phobos-previews/requests/night-NN-workshop.json`, local icons; `.local/art/night-NN.json`
   step), scenes to the paid route under its rules (dry run, cap, two tries, owner picks). **Since 15 Dec 2026 the Companion's
   Pictures tab writes these entries** (Companion 0.180.0, phobos-modkit 1.253.0 `workshop-cards request`), from the owner's typed
   subject and `config/workshop-night.json`, which holds night 31's engine, seeds, house model and prompt wording; each entry carries
   `art_plan.tile` and `art_plan.ships_as`, so `ship_picks.py` ships a pick into `workshop/<Mod>/pictures/` and `workshop-cards fill`
   names it as the tile's icon. Writing a request never starts a run. A better prompt wording or style reference goes into that file.
4. After picks: draw into `workshop/<Mod>/images`, add the `[img]` lines and their text twins to `page.bbcode`.

**Night 31's picks (owner, 15 Dec 2026, on the Picks page): 19 of its 27 tiles picked**, shipped by `ship_picks.py` into the five
mods' `pictures/` folders, named in their tiles by `workshop-cards fill`, and the pages drawn again. Masters went to `art-masters`, the
other tries to `art-references`. **Eight tiles had no try good enough**, and wait for a new attempt. For Ships on a chart, the
owner's note is "this can be done better with the use of actual, charting tools in the mix", so its next wording takes in
dividers, a parallel rule and a compass rose. For Radio friends, Save bridge, Water quality, InterRim, Vehicle Framework, Dead
Man's Switch and Biotech, the note is "we might need a paid version", as four local tries each were not right: they go to the
paid route under its rules once the owner wants them made.

## Next: a Companion Pictures tab (owner's yes, 14 Dec 2026)

**The owner chose the full tab** on 14 Dec 2026 ("REALLY need updating… why not make this a functional part of Companion?"), with
page pictures loaded from the release tag once public, and the 35 empty tiles filled from shipped textures first. The plan, in order
(the drawer to phobos-modkit, a stale check, tag addresses, the Companion tab, then these cards made current), is in D'thorga
Companion's `docs/handoff-2026-12-14-workshop-picture-cards.md`.

## Gaps for the night run

Radio feature tiles without a suitable icon:

- Radio watch: a small dark headset with a curved band and two padded earpieces.
- Coverage: a pale map with concentric green arcs spreading from a small mast.
- Horizon radar: a low dark tower with horizontal wires and a curved horizon behind it.
- Jamming: a dark antenna sending jagged red waves across green waves.
- Passive radar: a small receiver with a green screen and faint reflected arcs.
- Care letters: a folded cream letter with a small red cross.
- Radio friends: two small hand-held radios with a curved line of signal between them.

Medical: save bridge — a paper folder with a red cross and two curved arrows.

Farming: paddocks — a green field divided by pale boundary lines; tractors — a small green tractor; combine — a broad green harvester with a front; test soil — a brown soil sample beside a small gauge; lime and feed — two open sacks, one white and one brown.

Weather: forecast card — a small calendar with a cloud and raindrops; frost warning — a white snowflake above a leaf; station page — a dark chart with a line and small sun and cloud symbols.

Water Tap: water quality — a clear bottle with a label and blue drop; colony limit — a row of bottles beside a marked gauge; caravans — a tied pack beside a water bottle; factory belts — a bottle on a short dark conveyor; tap controls — two small round plus and minus buttons.

Patches: Harrier — a plain jet silhouette; Close Air Support — two different jet silhouettes; InterRim — a missile over a spreading ring; Vehicle Framework — a wheel beside a small flame; Dead Man’s Switch — a small four-rotor craft over a box; Biotech — a mechanical hand beside a lightning bolt; Visit Settlements — a doorway beside a map marker; Nice Research Tab — an open book with a small tick.

Factory Additions: storage belts — boxes on a conveyor; output guard — a box before a closed gate; fabrication bay — a workbench with a robotic arm; deep hopper — four stacked boxes; piped water — a blue drop above a pipe; extra bills — a stack of paper with a small gear.

Vehicles: the ten fleet tiles are composed from the shipped south-facing bodies, paint masks and relevant parts. The Osprey rotors and Spartan propellers are placed from their shipped layout records. Colours are recorded in the card list; card records hash every texture, mask and placement source. The RimWorld-specific adapter reuses the paint renderer in `scripts/art/review_cards.py`; another game would supply its own paint-mask adapter and attachment coordinates.

## How the figures were counted

- Radio: two hand-held bands, four feedlines and three display modes are listed in its README; the mail guide lists four urgency grades.
- Chemistry: the five working machines, two field products, six upgrade rows and two pipe placements are listed in its README and chemistry guide.
- Medical: the dosing guide lists four vaccine kinds; the radiation guide lists three medicines; the medical guide names toxic and radiation areas and the five predecessor mods.
- Farming: the README lists three tractor sizes, three grain storage kinds, three combine fronts and two cultivator models.
- Patches: the README names two predecessor mods, the Harrier, A-10 and Su-25; its description names the extinction warhead's three zones and bomb cases, fills and missile seeker heads as three kinds of munitions parts.
- Factory: its guide lists four stacks, three input cells and four fabrication bill sources; its README lists two water settings.
- Weather: the README names two buildings, three forecast days and one vehicle mast; its guide gives three morning readings for the screen's best reach.
- Vehicles: the README lists five service trucks, three bowser variants, two transport aircraft and one flatbed trailer.
- Framework preview: the air-drops guide lists three parachute load kinds and food, medicine and materials; the camping guide lists two house batteries, and the vehicle systems guide names the Dashboard, Health and Systems views.
