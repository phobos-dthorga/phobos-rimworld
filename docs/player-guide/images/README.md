# The player guide's figures

Every figure here is drawn by `scripts/art/guide_figures.py` from textures the mods already ship. **No figure has art of its own**,
so nothing here is generated, and nothing is copied from the game or another author. (The scenes at the top of some chapters are
generated, and kept apart in [`../banners/`](../banners/README.md).) Each texture's own record, beside
it in its mod's `Textures` folder, says how it was made: most are generative AI, picked by the owner; a few are drawn in code
(stand-ins such as the triage tags, the hitch buttons and the Crawler's laboratory and scrubber icons). Vehicles are shown untinted:
the game tints their painted parts.

## How they are made

- **`chemistry-converter-inside.png`** is the one not in `figures.json`: the ammonia converter's live window, drawn by `scripts/art/draw_plant_view.py` with `--state working`
  from the pieces the game itself draws. Its figures carry the parts' short keys; in the game they are full words.
- [figures.json](figures.json) lists each figure: its kind, its labels, and the textures it uses (paths under the repository,
  shortened by the `roots` table at its top).
- **Layers** figures lay a vehicle's or building's pictures on top of each other (a vehicle and its upgrades) and scale each to the
  same number of pixels per game cell, taken from the Def's drawn size, so sizes compare truly.
- **Icons** figures put buttons and items on cards with a label under each. Icons the game tints at run time (the dashboard lamps,
  the triage tags) are tinted here: amber for a lamp, the field triage colours for a tag. Those colours are the guide's choice.
- The panel colours are close to the game's own windows, and dark, so the white button icons show.

```text
python scripts/art/guide_figures.py                  draw every figure
python scripts/art/guide_figures.py --only crawler   draw the figures whose name contains "crawler"
python scripts/art/guide_figures.py --check          check every source exists and every figure is drawn (part of check-all)
```

**Run it again whenever a texture it uses changes**, and commit the redrawn figures with that change.

## Limits

- **A layered vehicle is the guide's view.** Upgrades are drawn where their texture places them; in the game a part may move (the
  survey truck's boom swings out to the clear side when it sets up) or sit slightly differently once seen in play.
- Vehicles are tinted by their paint in the game; the figures show the unpainted texture.
