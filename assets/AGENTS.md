# Art and sound rules

Moved from the repository's `AGENTS.md` on 18 Nov 2026 (owner's go-ahead), text unchanged; that file points here. These are
standing rules for every picture and sound the mods ship or the tools generate. The pipeline itself is in
`docs/development/art-and-sound/art-pipeline.md`.

- Match RimWorld's look. Record how each texture or sound was made (tool, prompt, date, source hashes) in
  an asset record (and an exporter's `.export.json`): beside it, or for a file the mods ship under `assets/records/`, in the same place as under `mods/`, so deploy
  never copies records into the game (the owner's choice of 23 Nov 2026; write it at `art_paths.record_path(...)`, which the art
  audit reads too); disclose AI assistance; never ship the game's or another mod's art. Check
  generator allowance and cost first; never silently buy credit or switch to a costlier generator.
- **Every generated image is saved on an art branch unless it is truly fugly** (owner, 8 Nov 2026), exactly as it was generated: the original file byte for byte with its record, the pick on `art-masters` and the rest on `art-references`. Crops, cut-outs and resizes are new files and never replace an original. A truly fugly image is left out with a one-line reason in its batch record; when in doubt, keep it. An image the near-copy check flags against the game's or another author's art stays local, off these public branches.
- **No white where background should be** (owner, 12 Nov 2026: white "on the borders, or inside the picture"): before exporting a new
  original, let the background AI look at it (`python scripts/art/clean_backgrounds.py masks --cpu --stop-at HH:MM`); the exporters then
  clear white the object encloses where the AI is sure it is background, and take the white out of soft edges. Re-exports go through
  `stage`, a review page and `apply`. The AI runs on the graphics card only with the game closed (`docs/development/art-and-sound/cut-outs-and-paint-masks.md`).
- **Look at every cut picture at its full size, on a strong colour that is not in it, before the owner sees it** (1 Jan 2027: pale machines went to
  them with holes in the metal and a white line round the edge). Anything pale or polished is asked for with `art_plan.gaps` `outlined`.
- **The AI looks at every picture we ship, at every export, not only new ones** (owner, 16 Nov 2026: "so cheap to run that we may as well use
  it for everything"): run `masks` before any export, re-export, crop or overlay, and **never judge a texture from the raw file alone**: a
  vehicle's painted parts are stored grey for the game to tint, so look at it tinted on dark ground before showing it to the owner. A paint
  mask (the `m` files) is never shipped speckled: any pixel left unpainted inside a painted part, or painted outside it, is a fault to fix
  before the owner sees it (the Pintle bowser's, 16 Nov 2026). **Paint is decided by region, then flecks repaired by Segment Anything's parts
  map** (the owner's picks of 16 Nov 2026: regions over parts alone, then the repair): run `scripts/art/paint_segments.py` on a new master and
  repaint with `repaired`; `python scripts/art/repaint_vehicles.py` stages, reviews and applies
  every body's masks again, and **`python scripts/art/paint_check.py` counts the visible flecks** left before the owner sees them
  (`docs/development/art-and-sound/cut-outs-and-paint-masks.md`).
- **Cut every vehicle master into its named parts with Segment Anything wherever a part earns it** (owner, 18 Nov 2026: "if we
  can extract some kind of benefit like that"): a damage look on the part its design's parts table names, the anchor of anything
  that turns or sits on the body (a rotor hub, a turret ring, a hook), a paint region, or the part as its own overlay. Prompt each
  part at the place the design or its plan drawing gives, show the owner the parts before anything is exported, and use the
  graphics card only with the game closed and on the owner's go.
- **Ask for the graphics card readily when a job is short** (owner, 18 Nov 2026: "I genuinely don't mind handing over the GPU where
  the time quota is at, around, or under several minutes, ESPECIALLY where the gains from such are so much greater"). A local job
  of several minutes or less (Segment Anything, the background AI, a few pictures or sounds) is asked for in the moment, with its
  expected time and what it gains. Never put it off to a later night, fold it into a bigger batch or take a weaker or paid route
  just to avoid asking. The go is still the owner's, the game still closed, and the models are unloaded afterwards; longer runs
  stay overnight.
- **Art the mods don't ship stays off `main`** (owner, 7 Nov 2026): full-size masters of shipped and picked art on the `art-masters`
  branch, reference drawings and superseded or comparison picks on `art-references`, each with its sidecar or record. Add to them only
  with `scripts/art/archive_branch.py`, which adds commits on top, never rewrites, and refuses game art, the private style model and
  its dataset, and model files. `assets/*/references/` is ignored on `main`; the scripts that draw references draw them again.
- **What appears in the game world is made paid; icons and buttons are made locally** (owner, 22 Nov 2026: "The art still waits for
  later tonight though unless it appears in the game-world itself, then it uses a paid service"; the same day, by card, kit items
  lying in stockpiles count as in the world, and on 22 Nov again, by card, that this rule is written here for every session).
  Buildings, set-out pieces, beds, furniture, items, kits, medicine, resources and anything drawn on a vehicle go to the paid route
  below, two tries each, the owner picking one card each; gizmo buttons, fitting icons and other pictures that are only icons go in
  the local night run. **A part that sits on a vehicle and stands alone is drawn alone on white and laid on by script** (owner's
  review, 22 Nov 2026: parts lifted out of an edited vehicle came out "scrubbed out" and dithered): the sprite exporter then gives
  clean edges.
- **Word a local picture by its plain shapes, not the machine's name** (owner, 4 Dec 2026, asking that this be kept for every later
  session). Say what is seen: outline, material, parts, colours, what is open or lit. "Locomotive's firebox door" gave a grey box with a
  flame on top three times; "a wide black cast iron oven front with a tall arched opening, a heap of glowing coals, a heavy iron door
  swung open on hinges" gave a firebox every time.
- **Choose reference pictures for their style, never with a strong shape the subject does not have** (the same day): the failed tries
  copied the round hitch and cab heater icons they were given. Both changes were made together, on one icon, so how much each helped is
  not known. **When every try of a subject fails the same way, change the wording and the references, not only the seeds**; if that
  fails too, it goes to the paid route.
- **A floor, deck plate, mat or other surface that repeats is drawn by script, never asked of an image model** (owner, by cards of 20 Dec
  2026: "All three of her floors at once" and "The mix"; `docs/development/archive/drawn-patterns.md`): a request entry with `"cut": "pattern"`
  gives its spacing, its colours and grain come from a generated picture of ours, and `python scripts/art/draw_patterns.py REQUEST.json`
  draws the tries and offers them. It meets itself at every edge with nothing trimmed or blended. `python -m phobos_modkit patterns
  seams PICTURE --tile 64x64` (from `external/phobos-modkit/python`) says whether any picture does.
- **Draw the owner's picture cards with `python scripts/art/review_cards.py`** (owner's yes, 22 Nov 2026, after cards drawn by hand
  hid ragged edges): `sprites REQUEST.json` exports every attempt as it would ship and shows it at three times without smoothing and at
  actual size, on soil and stone; `overlays --vehicle Folder/Name --candidate LABEL=PATH` lays exported gear on the vehicle, tinted in
  its own colours and repainted. Never show the owner a card from a raw original or a smoothed enlargement alone. **Its tries are
  offered on D'thorga Companion's Picks page too** (the owner's choice of 23 Nov 2026), as are a listening page's sounds with
  `sound_review.py --offer`: the owner picks there, and a session applies the pick and settles it (`docs/development/art-and-sound/art-pipeline.md`).
- **The owner can have art made and put in without a session** (owner, 4 Dec 2026: D'thorga Companion's plugin, "Let's go ahead with Steps
  #1 through #3"). `config/art.json` says how, and `scripts/art/bench.py` is the program the plugin asks
  (`docs/development/art-and-sound/art-pipeline.md`, "Asked for from the Companion"). So:
  - **Leave a paid request or a sound for the owner to run by adding its request file to `waiting` in `config/art.json`**, in the commit
    that writes it; give each entry a `title`, and `art_plan.item`, `ships_as` and, for a sound, `export` (its whole line for
    `exports.json`) or `replaces`, so their pick can go in by a press. Take the file out of `waiting` once its tries are made.
  - **Look for what the owner made before making art**: uncommitted files under `assets/*/generated`, `assets/*/requests/own-*.json` and
    the mods' `Textures/.../Own` folders are theirs. Commit them, take the originals to the art branches, and wire up a new picture they
    put in.
  - **A style's wording or reference learnt to be better goes into `config/art.json`** in the same change, as into these rules.
- **`python scripts/art/edge_check.py check` finds loose specks, loose strokes and pale fringes round shipped pictures** (part of the
  gate; `scan PATH` for any picture): crumbs, ghost outlines and white background left on by a cut-out. A flagged picture is fixed,
  or, when its marks are drawn on purpose (damage marks, frost, spilled seeds, a white icon), listed under `accepted` in
  `config/edge-check.json` with why; a real fault waiting to be fixed goes under `known`. It cannot see a fringe in another colour or
  a part scrubbed away: the cards are for those.
- **Paid generation follows `docs/development/art-and-sound/paid-image-generation-rules.md`** (owner, 8 Nov 2026: the OpenAI image API
  for vehicle bodies, with the rules learnt in Phobos Ostranauts; 18 Nov 2026: other services through fal.ai where the owner
  prefers their look, under the same rules). **Only our own art is ever uploaded** to a provider: the
  game's textures, other authors' art and screenshots stay on this PC, and the engine refuses them as references. Every
  paid run has `--dry-run` first and `--max-usd` on the real run; agents never buy credit, raise the owner's account limit
  or move to a dearer quality unasked. **Before the first picture of a vehicle, measure its planned size against the biggest comparable vehicle on the owner's list, and generate at 1.5 times its in-game drawn size or more** (owner, 9 Nov 2026), so a later change of size never scales art up. One pilot picture, inspected at native size, before a family or a facing set; the
  camera instruction first in every prompt; each reference with a named role; bodies drawn empty (no cargo, crew, gear,
  damage or text: those are overlays or nothing); one correction per defect, then a change of approach; rejects archived
  with their reason; approved picks stay unless the owner reopens them.
- **A huge building is drawn at 192 pixels a cell or more, as parts or as one picture** (owner, by cards of 31 Dec 2026, from two trials;
  `docs/development/machines-and-chemistry/huge-pictures.md`):
  - **192 pixels a cell is one and a half times the size it is drawn at up close**, as for vehicles ("1.5 times, as vehicles"). Ask for the original at that size
    or larger; never scale it up.
  - **Parts on one sheet, laid out by data** (`docs/modding/picture-layouts.md`), when something in it repeats, when it stands in stages or one part glows or
    changes, or when it is longer than one picture holds at that size, about 20 cells. The parts of one machine may come from different tries.
  - **One ordinary picture otherwise**, as for the cooling tower.
  - **The parts are on trial with the blast furnace** ("We'll trial #A and see how that goes"): after the owner has seen it in play, ask whether this stands.
- **A building on a pale slab is cut by colour alone** (`"ai_off": [1, 2], "soft": 80` in its `art_plan`): the background AI took the dark outline off every one of
  the huge machines' slabs (31 Dec 2026). Zoom in on the edge of an export before showing the card.
- Sounds are quiet, never alarming, and under the one volume setting. **Our vehicles get a full set** (owner, 10 Nov 2026: as rich as
  GTek's Oshkosh L-ATV, doors and all), and **every vehicle and machine of ours sounds like itself**: a sample is shared only where the same
  physical thing makes it (a switch, a fuel nozzle, a kit, a regulator, the dashboard). Engines, doors, brakes and working machinery are never
  shared, and other mods' vehicles keep their authors' sounds. The plan and every sound's ID are in `docs/development/art-and-sound/sound-catalogue.md`.
- **Every thing of ours gets a sound where one fits** (owner, 1 Jan 2027: "I want SFX to be incorporated into everything where appropriate ^ ^"). A new
  machine, vehicle, job or event plans its sound in its own design, or says why it is silent, with that reason in `config/sound-audit.json`. **A sound is
  never the only sign of something**: the owner is hearing impaired, so each has a partner on screen. Look for a sound already made, and one of the
  game's that serves, before asking for a new one. Making sounds waits for the owner's go; picks go on the Companion's Picks page.
  - **Answer what has no sound with `python scripts/sound-audit.py`**, before reading Defs by hand: `list --state silent` or `borrowed`, `waiting`
    (made, and in no mod), `screens` (buttons and letters). The plan is in the sound catalogue, "Sounds everywhere they fit".
- **Sounds are made locally and judged by more than the ear** (owner, 10 Nov 2026; `docs/development/art-and-sound/sound-generation.md`): Stable Audio 3
  through `scripts/art-run.py`, under the same safeguards as images, and **ffmpeg for every audio job** (owner: "a much finer tool"), never
  Python audio libraries. A pick is made from the listening page `scripts/art/sound_review.py` writes, with its spectrograms, measured flags
  and lowered copy; masters stay byte for byte. `art-run.py --cpu` runs small sound models on the processor beside the game (owner's request).
  **A listening report from the owner is evidence**: their ears caught a loop seam every flag missed, so turn each such report into a check.
- **A real, named machine may sound like itself from real recordings** (owner, 19 Nov 2026: the V-22 Osprey first): where a recording of
  that machine is public domain (a US federal work, such as DVIDS's, with its credit and the no-endorsement line) or CC0, or CC BY with its
  credit, it may be the master in place of a generated sound. Never a non-commercial, no-derivatives or subscription licence. Our own
  house designs (the trucks, the Crawler) stay generated. A recording is judged on the same listening page as the generated candidates,
  goes out through the same export, and its record names the source, its URL, its licence and the credit.
- **Answer how loud or how made a game sound is with `python scripts/art/game_sounds.py`** (owner's request for toolkits, 10 Nov 2026): `find`,
  `measure` and `sounddef` read RimWorld's own sounds inside its `Assets.zip` archives and its SoundDefs, keeping no game file. A SoundDef
  plays at `volumeRange / 100`, so compare sounds by effective loudness, never by the file alone.
- **Answer what art is still a stand-in, borrowed or unrecorded with `python scripts/art-audit.py`** (owner, 17 Nov 2026), before reading
  texture records or Defs by hand: every shipped texture paired with its record and classed by the record's first statement of how it was
  made, and every picture a Def uses that belongs to another thing or is not ours (`--all` adds the accepted ones, `--mod`, `--kind`;
  `check`, part of the gate, fails on a texture with no record). **A record opens with how its picture was made**, and a borrowing the
  owner keeps goes in `config/art-audit.json` with its reason.
- **Ship a sound only through `python scripts/art/export_sound.py assets/phobos-sounds/exports.json`**: it levels the pick against a named game
  sound, mixes to mono at 44.1 kHz as the game's are, refuses a clip, whine, seam dip or gap, and writes its record under `assets/records/`; `--check`
  verifies them, and a test runs it. Never copy a sound into a mod by hand. Every SoundDef of ours carries
  `Phobos.Framework.Sounds.PhobosSoundVolumeExtension`, so D'thorga Framework's one volume setting scales it.
