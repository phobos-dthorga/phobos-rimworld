# Cut-outs and paint masks: a clean edge, and where the paint goes

**Status (30 Dec 2026):** built, and followed for every picture. **Built:** the background AI that clears white left in and round
a cut-out, its review page, paint masks made by region and repaired by parts, and the checker that counts stray flecks. **Not
built:** the overlay fit, an experiment for later. The field kitchen, the flatbed trailer and the farming machines are not offered
paint.

This page holds the two steps between a picked picture and a texture that can be painted. The first part is the background
clean-up: why white was left inside and round our pictures, the AI that finds it, and how its results are looked at before they
are used. The second part is the paint masks: the files that tell the game where a vehicle takes its colour, how they are made and
repaired, and how stray flecks are counted. The rules to follow are in the art and sound rules; this page says how the tools work
and why.

**Parts of this page:**

- [Background clean-up: white left where background should be (12 Nov 2026)](#background-clean-up-white-left-where-background-should-be-12-nov-2026)
- [Vehicle paint masks: by region, repaired by parts (16 Nov 2026)](#vehicle-paint-masks-by-region-repaired-by-parts-16-nov-2026)

## Background clean-up: white left where background should be (12 Nov 2026)

**Owner's report (12 Nov 2026):** "a lot of literal white-space in our assets, where instead there should be transparency, especially all
of the ones that were just generated through the ChatGPT pipeline ... It's usually either on the borders, or inside the picture, like
with the hook lift. The Pintle trailer is another one." The owner asked for an AI tool, having had poor results from non-AI methods, and
gave the go for a processor run first and the graphics card overnight if still needed.

### Read this first

- **Nothing in the mods changes until the owner has looked.** The tool re-exports into `.local/art/clean-stage`, writes a dark review
  page to `.local/art/clean-review/index.html`, and only `apply` copies textures into the mods.
- **To review:** open `.local/art/clean-review/index.html`. Before is on the left, after on the right, both on dark ground. Flagged
  textures are first and are never applied unless the owner says so.
- **To apply:** `python scripts/art/clean_backgrounds.py apply` (add `--skip CargoHook.png` for each one to leave as it is). It updates
  the hashes in the texture records itself. Then the gate, a version and a changelog entry, as for any change.
- **The AI never runs on the graphics card while the game is open**, and its processor runs hide the card (the guard is tested).
- **Paint masks for vehicles** are in [vehicle paint masks](#vehicle-paint-masks-by-region-repaired-by-parts-16-nov-2026) (moved 17 Nov 2026).

### What was wrong: three causes

| Where it shows | Cause | Fix |
| --- | --- | --- |
| **Inside the picture** (the cargo hook's opening, the sling set's triangle and ring, the trailer's drawbar) | Our cut-out cleared only white it could reach from the picture's edge. White the object encloses looks the same as white paint (a bed sheet) to any rule | **AI**: BiRefNet marks what is background; enclosed white is cleared where it is sure, spreading only through white it does not take for the object |
| **On the borders, icons and items** | `export_sprite.py` shrank the cut-out without premultiplying, so the clear background's white could bleed into edge pixels (measured small: see below) | Shrink premultiplied, as the vehicle exporter already did |
| **On the borders, everything** | Soft edge pixels kept the white they were blended with | Take the white back out of each soft edge pixel: it showed alpha times the object plus the rest white, so the object's colour comes back exactly (`unmixed`) |

**A fourth, 23 Nov 2026 (the owner: "white dithering around all of these", the berths icons from the house model):** the house model
draws a soft outline that fades from black to white over about six pixels of a 1024 master. Only the near-white end of that fade was
cleared; its grey middle stayed solid and the shrink to 128 px turned it into a pale ring outside the outline. The AI's mask fades in step
with it (pixels 218, 194, 164, 131 against mask 10, 32, 87, 165), so `_soft_rim` in `export_sprite.py` lowers alpha to the mask's within
about 10 pixels of cleared background, where the AI leans to background, and unmixes the white; near-white kept solid on purpose is never
touched. On the eleven berths icons the pale half-see-through edge pixels fell from 29 to 705 each to none above 6% opacity. Shipped sprites change only when
re-exported.

The second and third need no AI: the background was pure white, so the white is subtracted, not guessed. That is why they are safe where
"magic wand" tools are not, which guess where the background is.

### The AI

- **BiRefNet** (Zheng Peng and colleagues), MIT licence, through ComfyUI's own support (ComfyUI ships the code; we fetched only the
  weights, Comfy-Org's single file, 444 MB, SHA-256 checked by `scripts/art/fetch_models.py`). BRIA's RMBG-2.0 was set aside: its weights
  are for non-commercial use only. Sources: [ComfyUI's guide](https://docs.comfy.org/tutorials/utility/remove-background-birefnet),
  [Comfy's model page](https://comfy.org/p/supported-models/birefnet), [RMBG-2.0's card](https://huggingface.co/briaai/rmbg-2.0).
- **It looks at the full-size original, never the shipped texture.** Measured 12 Nov 2026: on 128 px icons it called the sling set's
  triangle part of the object; on the 1024 px originals every leftover white patch scored 0.00 to 0.06 (background) and the hook's white
  metal highlight 1.00 (object).
- **It can be wrong about white paint shaped like a hole.** It took the gas alarm's white ring (paint between two dark outlines) for
  background, and the first staging cleared 26% of that picture. So **a texture that loses more than 12% of its picture is flagged and
  held back**; `apply --include NAME` applies one after the owner has looked. Real openings (the sling set's triangle) may trip the same
  flag, which is the price of never clearing paint unseen.
- **A patch is cleared whole or not at all.** Where the AI is right (a hook's opening, gear holes, the sling set's triangle) it clears
  the whole white patch; where it is wrong (the Diagnose clipboard's paper, gauge faces, the survey dish, a thermometer's tube) it is
  unsure and clears blotches. So an enclosed patch of near-pure white is cleared only if the AI would clear 90% of it or more, and a
  patch put back takes its soft rim with it (authored, with tests). One wrong clear still passed: a small wedge of the stock engine
  gauge's face, which the dial's arc cuts off as a patch of its own; it was skipped by hand.
- **Measured before tuning:** on dark ground the edges of our icons and vehicles were already clean (the edge changes touched 38 pixels
  of the cargo hook and a few hundred of a truck). What the owner saw is enclosed white, which is the AI's part.
- **Its answers are kept** in `.local/art/bgmasks`, one mask per original, named by the original's SHA-256. The exporters read them
  (`export_sprite.ai_background`), so every export from then on clears what the AI calls background; a new original needs `masks` first.
- **Speed:** about 15 s a picture on 8 processor threads beside the game; the 305 originals behind our textures took about 76 minutes.

### Paint masks

*Moved on 17 Nov 2026 to [vehicle paint masks](#vehicle-paint-masks-by-region-repaired-by-parts-16-nov-2026): paint by region, the repair with Segment Anything's parts map, the fleck checker and the overlay fit experiment.*

### The commands

```text
python scripts/art/clean_backgrounds.py plan                          which originals, and how many the AI has not seen
python scripts/art/clean_backgrounds.py masks --cpu --stop-at 02:00  the AI on the processor, below-normal priority, away from the game
python scripts/art/clean_backgrounds.py masks --gpu --stop-at 07:00  the same on the graphics card: refused while the game runs
python scripts/art/clean_backgrounds.py stage                         re-export everything into staging and write the review page
python scripts/art/clean_backgrounds.py apply [--skip NAME ...]       copy the reviewed, unflagged textures into the mods
```

### What it can and cannot rebuild

- **Icons and items:** from their 141 export records, which hold every setting.
- **Vehicle overlays:** from their export records and the two placement scripts (`export_batch_b.py`, `export_round_three.py`).
- **Vehicle bodies:** from their records, or for the tipper, drill rig and generator set (whose records were not kept) from their
  transforms. Their paint hue settings were not always recorded, so **any body whose paint mask moves is flagged and not applied**: its
  settings were guessed, and the paint would change.
- **Not rebuilt:** the damage pictures (cut by darkness, not by white), Pillow-drawn icons (no white background), and any texture whose
  original is not on this PC; `stage` lists them.

### Safeguards found and fixed on the way

- **The first processor trial loaded the model on the graphics card** while the owner played (about 20 seconds, 0.4 GB), because an
  empty `CUDA_VISIBLE_DEVICES` does not hide the card on Windows. **The art runner's processor mode had the same fault** since it was built;
  only ComfyUI's own `--cpu` had kept those runs off the card. Both now use `-1`, which hides it, and the worker refuses to start if a card
  is still visible (`tests/test_art_run_rehearsal.py`).

### Who chose what

- **Owner:** the AI route, processor first, the graphics card overnight if needed, and the go for everything it takes (12 Nov 2026).
- **Agent:** BiRefNet over RMBG-2.0 (licence); the hybrid rule (the AI decides which white is background, our cut-out keeps the outline);
  the thresholds (seed below 64, never into 192 or more, of 255), authored; staging and review before any change to the mods.

### The first run (12 to 13 Nov 2026)

- **The AI:** 66 originals on the processor beside the game (about 15 s each), then, with the game closed at the owner's word, the
  other 239 on the graphics card in 3.7 minutes (0.3 s each).
- **The review:** 64 textures changed; 3 were flagged (the gas alarm's ring, wrong; the sling set's triangle, right; the hyperbaric
  chamber's south view, whose export record no longer matches how it was made).
- **Applied (owner, 13 Nov 2026, as the agent recommended):** 61 textures in D'thorga Framework 0.105.1, Vehicles 0.49.1, Medical
  0.15.1 and the radio framework 0.1.8, leaving out the stock engine gauge and including the sling set. The gas alarm and the chamber's
  south view stay as they were.

## Vehicle paint masks: by region, repaired by parts (16 Nov 2026)

**Status (17 Nov 2026):** built: every vehicle body's paint mask is made by region and repaired with Segment Anything's parts map (`repaired`, Vehicles 0.56.1, 16 Nov 2026), and the fleck checker counts what is left; the overlay fit is an experiment, not built.

How our vehicles' paint masks (the `m` files, which tell the game where to tint) are made and checked. The rules are in [the art and sound rules](../../../assets/AGENTS.md); the background AI, which looks at every picture before this step, is in [background clean-up](#background-clean-up-white-left-where-background-should-be-12-nov-2026), and the whole pipeline in the [art pipeline](art-pipeline.md).

*Moved here on 17 Nov 2026 from `background-cleanup.md`; kept as written.*

**The paint's own lines join it (23 Nov 2026, D'thorga Vehicles 0.106.1):** the owner's review found repainted trucks looked "rusty":
regions leave a panel's thin lines and rims out of the paint, so they kept the master's olive under any colour. `absorb_paint_coloured_edges`
(in `scripts/art/export_vehicle.py`) grows each paint outward, a touching pixel at a time and three master pixels at most, into pixels of
its own hue that are darker than the paint (value 0.12 to 0.55) and at least half its saturation floor, inside a Segment Anything part that
mostly carries that paint; a small gap left in a joined line (40 pixels or fewer, ringed by that paint) fills. A cream roof of the same
hue is lighter and stays, the outline stays, and nothing joins across an outline (each tried and seen: smeared roofs, then loose islands,
then dotted lines, before these limits; all figures authored). Then `repaint_vehicles.py stage --paint repaired` mends the flecks
`paint_check.py` still finds at game size with its `fill_flecks` (`mend_flecks`), so a staged body reaches the owner at 0. Shipped for the
tipper, bulk tanker, drill rig, generator set and survey truck; **the owner held back the Pintle bowser, field kitchen and flatbed
trailer** (23 Nov 2026), and said that if they cannot be put right they become non-recolourable. **The Pintle bowser followed in D'thorga Vehicles 0.106.2**
(the owner's pick, 23 Nov 2026, after a second try): its red dashes along the tank had two causes. Its stripe is drawn a strong orange
(the Def tints it blue) at hues up to 42, where the dull olive body starts, so `repaint_vehicles.py` gives it the hues 8 to 42 for the
second paint and `MAIN_CEILING` 0.35 (no main paint more saturated). And the tank's warm shaded edge (saturation 0.11 to 0.13) sat just
above its floor of 0.12; no single floor parts it from the walkway's pale rails, so `settle_faint` (`SETTLE_FAINT`, per body) drops paint
within `PAINT_DOUBT` (0.03) of the floor inside a Segment Anything part carrying under `PAINT_DOUBT_SHARE` (12 %) of that paint: the
tank's sections carry 0 to 2 % and the slivers of its edge 6 to 10 %, the hoops with the walkway plates crossing them 16 to 25 %. A
small dropped patch ringed by one paint keeps it. Tried and set aside: floors of 0.14 (patchy walkway rails) and 0.16 (a broken walkway),
a pixel-by-pixel part rule (a speckled crossing plate) and a 5 % line (red specks the owner found on the tank's right side). Per body
because on the generator set it broke up a painted rim that was right as shipped; **on the survey truck it clears the red dashes from its
cream panel, on since Vehicles 0.107.2** (the owner's card of 23 Nov 2026). **The field kitchen and flatbed trailer are not offered paint** (the owner's choice of
23 Nov 2026, D'thorga Vehicles 0.106.3): `repaint_vehicles.UNPAINTED` stages them in their own colours with no mask (`repaint_body`'s
`natural`), `apply` removes their masks, and their Defs use plain Cutout, so Vehicle Framework shows no paint button
(`VehiclePawn.DoInspectPaneButtons` asks whether the shader takes a colour mask). Tried first, and set aside with the paint: the
kitchen's khaki shutter frames (saturation 0.17 to 0.25 about its 0.21 floor) settled by part with a 0.05 band, which left dashes where
Segment Anything gave a frame's edge to the body; the flatbed's rails, whose lighter edge (0.15 to 0.17 about a 0.16 floor) and outer line
were joined to the paint inside a mostly painted part (counted without its outline: 43 % with it), which left pale dots at its edge. D'thorga
Farming's bodies use the same exporter and are checked next.

**D'thorga Farming's machines are not offered paint either** (the owner's choice of 23 Nov 2026,
Farming 0.7.7), after its bodies were checked: repainted red, the combine showed green lines round its panels and the T60 green blotches
in its recesses, as the trucks had. A re-export was set aside: the exporter has moved on since Farming was made (new transforms, new
outlines), so it would have shifted every picture and its fitted parts. Laying only the line rule's additions over the shipped pictures
cured the lines, but the owner chose no paint. `scripts/art/bake_paint.py` makes a painted picture unpainted from the shipped files alone:
the grey texture times its vehicle's Def colours under the mask (what the game drew), the mask removed, and the pale rim cleaned (below),
so nothing moves; `assets/phobos-vehicles/farming-unpainted.json` names every picture and its colours, and `export_farming.py` bakes after
every export. **The rim** (the owner's "white dithering" at every border): exports before the soft-rim fix (5c6d04e8) left a half-transparent
pale grey pixel outside each outline; every partly transparent outer pixel paler than the pixel inside it (by 24) now takes that pixel's
colour, keeping its transparency. **White left inside** (the owner's card of 23 Nov 2026, Farming 0.7.8):
every white patch on Farming's bodies and the T400's halves (registered against their whole by alpha overlap) was mapped to its master and
read against the background AI. It called background only the cultivator's roller gaps and the gap beside a tine (median 0 to 3 of 255);
everything else it calls the object (115 to 255): the plough's shares, the combine's cab roof, the T400B's lower-link eyes, the thin lines
on the light cultivator's and seed drill's rollers. `bake_paint.clear_ai_holes` cleared the cultivator's (`"ai_holes"` in the plan),
fading the edge as the exporters do; a tube's drawn highlight along a gap, the AI's object, stays.

**A paint drawn darker than the outline floor at its ends grows by its hue (20 Dec 2026, D'thorga Submarines 0.10.0):** the strategic
submarine's only paint is her rust-red waterline band on a near-black casing (card `sh-her-paint`, "Paint the band only"). Where the band
tapers out at bow and stern, and where panel lines cross it, it is drawn darker than `OUTLINE_VALUE` (0.24), so regions left those pixels
out: 775 stayed red under a navy tint, which the fleck checker cannot see, since they sit at a part's edge, not inside it.
`grow_paint_by_colour` (in `scripts/art/export_vehicle.py`, asked for by `repaint_body`'s `grow`) grows one paint through touching opaque
pixels of its hue and saturation down to a lower value (hers: hues 0 to 20, saturation 0.25, value 0.08; authored), with no parts map
limiting it, so it suits only a body where nothing else has the paint's hue; it left 6. `scripts/art/ship_submarine_hull.py` asks for it;
no other body does. **Check a thin painted line under a far-off colour (navy for a red one) as well as by the fleck count.**

**For a new body:** run `scripts/art/paint_segments.py` on its master, then `python scripts/art/repaint_vehicles.py stage --paint repaired`, `review` and `apply --paint repaired`, and `python scripts/art/paint_check.py` before the owner sees it.

### Paint masks, by region (16 Nov 2026)

**Owner's report (16 Nov 2026):** the Pintle bowser's texture and paint mask "look atrocious", and the owner asked that the AI be used for
everything. The background AI had been used (its answers match every shipped texture but the three held back on 12 Nov); what looked bad
was the **paint mask**, made a pixel at a time by hue and saturation, so texture noise and soft edges flipped single pixels: orange flecks
along the stripe, half-painted hoops. BiRefNet knows object from background, not one panel from another, so it cannot make a paint mask.

- **Two methods, compared side by side on all ten bodies (owner's choice):** by **regions** (`region_kinds`: alike neighbours with the same
  paint grow into a region inside the outlines, never across a change of paint; a region of fewer than 24 pixels takes the paint of the
  large region it touches most) and by **Segment Anything 2.1's parts** (Meta, Apache 2.0, `scripts/art/paint_segments.py` on the
  graphics card: 2 min 14 s for all ten masters, about 1,000 to 2,400 prompt points each). Segment Anything cut panels well but swallowed
  thin details (the bowser's stripe) and left flecks on the Crawler. **The owner picked regions for all ten.** **Later the same day the
  `repaired` paint replaced them** (regions repaired with the parts map, Vehicles 0.56.1; see the fleck checker below), and it is the
  one to use now. The parts maps stay in
  `.local/art/segments` for any later comparison.
- **Never judge a vehicle texture raw:** painted parts are stored grey for the game to tint. The review page tints them roughly as the game
  does (the texture multiplied by the Def's colours under the mask) on dark ground.
- The commands as first written: `python scripts/art/repaint_vehicles.py stage --paint regions`, `review`, `apply --paint regions`.
  **Use `--paint repaired` now** (16 Nov 2026), after `paint_segments.py` on each master; `parts` needs
  `paint_segments.py` first (`masters` lists them). Each body reuses its own saved transform, so overlays still register.

### The fleck checker (16 Nov 2026)

The owner's go ("Absolutely") for an automatic inspector after the bowser's mask reached them speckled. `python scripts/art/paint_check.py`
reads each shipped body's north mask, maps it onto Segment Anything's parts map of its master, and counts **flecks**: an island of one
paint, 12 texture pixels or fewer, **inside** a part that is at least 80 % another paint, ringed on every side by that paint (so a bolt
head in its own outline, a seam at a part's edge and a long thin stripe are never flecks), **and visible**: painting it like its panel
would move its drawn colour by 24 or more in some channel, with the vehicle's own Def colours (so near-dark weathering, which looks the
same painted or not, is left out). All figures authored. It draws each body's flecks in `.local/art/paint-check`, prints a count, and
exits 1 past `--allow`; the review page shows each version's count. **It is a fair judge of the region masks, not of the parts masks**: those were painted by the same parts the checker judges by, so they score better partly by construction (on the review page, the bowser 15 by regions, 1 by parts). Its core (`find_flecks`) is tested on made-up pictures
(`tests/test_paint_check.py`). It needs the parts maps, which live only on the owner's PC, so it is an art step, not a gate step.

**What it found, 16 Nov 2026** (north facings; old per-pixel masks, then today's region masks): tanker 63 then 18, survey truck 76 then 5,
drill rig 23 then 6, generator set 57 then 29, tipper 0 then 0, flatbed 25 then 3, bowser 86 then 15, Crawler 108 then 87, its research
refit 425 then 36, its sensor refit 294 then 272. **The region masks are much cleaner but not clean.** The Crawler's dark blue-grey hull
shows the weathering specks drawn into its art that the regions leave unpainted (chains of them grow past the 24-pixel small-region
limit). **Repaired and shipped the same day (Vehicles 0.56.1; owner: "Yes, repair and show me", then "Yes, all ten").** The `repaired` paint
(`region_kinds` with the parts map) repaints two kinds of island inside a part that is at least 80 % one paint, each ringed on every side
by that paint: a region of up to 400 master pixels, and a **dark speck** of up to 40, weathering drawn darker than the outline threshold
and so never painted, which shrinking blended into half-painted pixels. The first kind alone barely helped; the dark specks were the
cause. After: tanker 0, survey truck 1, drill rig 5, generator set 15, tipper 0, flatbed 2, bowser 9, Crawler 22, research refit 3,
sensor refit 24, mostly blends at seams. **For a new body: run `paint_segments.py` on its master, then repaint with `repaired`.**

### Experiment for later: overlay fit (owner, 16 Nov 2026: "documenting the overlay fit as an experiment for later")

Not built. The idea: Segment Anything's parts map of a body says where each of its parts sits; an upgrade overlay drawn for one of them
(the bowser's lagged jacket over its tank, a tanker's liquid tank on its deck) should cover that part and little else. For each overlay
with a named target part (picked by a point in the body master, beside its `--fit` box), measure on the north facing: the share of the
target part the overlay covers (a jacket that leaves the tank's ends bare), the overlay's pixels beyond the part (an overhang onto the
mudguards), and the gap between the overlay's outline and the part's (a reel floating clear of its bracket). Report each, with a picture
of the three in colour, and flag past authored limits (agent's first guess: under 95 % covered, over 3 % overhang). What it would catch:
a `--fit` box read off by eye a few pixels wrong, or an overlay drawn a little narrower than its part (the bowser's jacket is about 6 %
narrower than its tank). What it would not: whether an overlay looks right, which stays the owner's eye. Cost: processor only, once the
body's parts map exists (about 10 s on the graphics card per body).
