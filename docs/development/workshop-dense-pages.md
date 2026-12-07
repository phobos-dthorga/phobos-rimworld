# Dense Workshop pages: pictures that carry many features

**Status (8 Dec 2026):** the grid and facts layouts are built in `scripts/art/workshop_cards.py`; no page has its dense cards yet, and the Companion button is not built.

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
| 1 | Radio | ~200 | On the air (sets, masts), Far reach (HF, moonbounce, satellites), Radar and air defence, Mail and people | yes | mail kinds already shipped; a few call-screen icons | header, 1 section |
| 2 | Framework | ~210 | Vehicle systems (fittings), Camp and stations, Airdrops | yes | few | has 3 |
| 3 | Vehicles | ~76 | The fleet (one tile per truck and aircraft, from their bodies), Upgrades | yes | none: bodies ship | header |
| 4 | Medical | ~109 | Care and equipment, Triage | yes | some (procedures are buttons) | header |
| 5 | Patches | ~87 | What it fixes, by mod | yes | mod-free symbols (no other authors' art) | none |
| 6 | Farming | ~46 | Field care, Plough and machines | small | a few | header |
| 7 | Chemistry | ~37 | The chain, as a flow of items | small | few | hero exists (night 24) |
| 8 | Factory Additions | ~28 | One grid | small | few | header |
| 9 | Weather | ~24 | One grid | small | few | hero exists (night 24) |
| 10 | Water Tap | ~24 | One grid | no | none | header |

**Never other authors' art on our pages** (the art rules): a tie-in tile uses our own picture or a plain symbol.

## How each page goes (one session per page)

1. Draft the page's `workshop/<Mod>/cards.json` tiles from the README and the shipped textures (no GPU).
2. Draw it into a scratch folder and show the owner (Picks page or a card).
3. Gaps go into the next night request (`assets/phobos-previews/requests/night-NN-workshop.json`, local icons; `.local/art/night-NN.json`
   step), scenes to the paid route under its rules (dry run, cap, two tries, owner picks).
4. After picks: draw into `workshop/<Mod>/images`, add the `[img]` lines and their text twins to `page.bbcode`.

## Next, if wanted: a Companion button

The drawer is already a plain script, so it is usable now. A Companion form (`Draw pictures` beside each page on the Publish page,
showing the cards before anything is committed) would join the art and sound plugin. Per the shared rule "every game from the start",
the drawer would move to phobos-modkit first. Not built: the owner's call.
