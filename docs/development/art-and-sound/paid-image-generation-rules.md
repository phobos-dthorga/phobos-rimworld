# Paid image generation: rules and lessons from Phobos Ostranauts (8 Nov 2026)

**Status (30 Dec 2026):** kept current. The rules to follow before every picture bought from a paid service, and how to run the
two engines. **In use:** OpenAI's image service, with the GPT Image 2.6 Sunburst model, and Google's Nano Banana models through
fal, for aircraft bodies, parts and icons. Every run needs a dry run first and a spending cap, and only our own art is ever sent.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- "No picture has been made with" the fal engine: many have; the request files that use it are in `assets/`.

The rules for every picture we buy from the OpenAI image API (the owner's choice for vehicle bodies, 8 Nov 2026), and
where each rule comes from. The lessons are taken from the Phobos Ostranauts repository
([phobos-dthorga/phobos-ostranauts](https://github.com/phobos-dthorga/phobos-ostranauts)), whose art was made between
25 September and 7 October 2026 with ChatGPT's built-in image generation, one gpt-image-2 API call and about a hundred
PixelLab generations, all recorded request by request. That is our most recent experience of paid generation, and most
of its mistakes were made once and written down. This record carries them over so we do not make them again.

**Scope.** Paid generation only: the `openai` engine of `scripts/generate-art.py` and `scripts/art-run.py`
([how to run it](#running-the-openai-engine)) and, from 18 Nov 2026, the `fal` engine beside it
([how to run it](#running-the-fal-engine)); every rule here holds for both. The local ComfyUI routes keep their own records
([artwork direction](../archive/image-routes-research.md#artwork-direction), [art backlog](../archive/art-backlog.md)). Where a lesson is PixelLab-specific it is
marked and left behind. When this record was written no paid picture had been made for this project; since then the bulk
tanker's body and overlays, the survey truck's body, the inspection pit and a set of icons have been bought under these rules
(their records sit beside the textures and in `assets/phobos-vehicles/`), and the Seabed Crawler's is planned in
[its art record](../archive/vehicle-seabed-crawler.md#the-seabed-crawlers-picture-research-and-art-record-11-nov-2026). The rules stand as written.

## Read this first (the rules)

1. **Only our own art is ever uploaded.** References sent to a provider come from `assets/`, `mods/<Mod>/Textures` or
   the owner's picks in `.local/art/`. The game's extracted textures (`.local/references/`), other authors' sprites,
   screenshots and web photographs stay on this PC. **The engine refuses any other reference before sending anything.**
   (Ostranauts: every record states "no game texture or screenshot was supplied"; the local model here has used vanilla
   textures as references, which is fine locally and forbidden for a provider.)
2. **One pilot before a family.** Make one picture, inspect it at native size and at an integer enlargement, and only
   then ask for the rest of the set (the other facings, the other vehicles, the overlays). A family is derived from the
   pilot by script or by reference edits; it is never generated independently.
3. **Every paid run has a cap and a dry run.** `--dry-run` first (free: it prints the cost ceiling and anything the API
   would refuse), then `--max-usd` on the real run. **Agents never buy credit, raise the owner's account limit or move to
   a dearer quality without being asked.** The owner's account limit is the second guard.
4. **The camera goes first in the prompt**, as an instruction, before the object: Vehicle Framework bodies are seen from
   directly above, so the Ostranauts overhead prefix applies to them word for word. Prompt words are guidance, not a
   guarantee: inspect the output for a tilted footprint, a visible side face or a diamond silhouette and reject it
   however good its paint is.
5. **Every reference has a named role**, in the request (`{"image": ..., "role": ...}`) and in the prompt ("Image 1 is
   our approved truck: match its finish only; Image 2 is this vehicle turned a quarter: keep its layout"). The record
   carries the roles.
6. **Draw the empty vehicle.** No cargo, crew, turrets, raised gear, mud, damage, dust, text, logos, numbers, dials,
   screens or lamps in a body. Those are the framework's overlays and the game's own effects, or they are not drawn at all.
   (Ostranauts' ruling of 29 Sep 2026 against painted live-state instruments, and its rule that connections are separate
   objects.)
7. **Correct one defect once, then change approach.** A defect gets one targeted correction (a changed sentence, a
   reference edit). If it survives, change the route (a reference instead of words, a sketch, a different quality), rather
   than rerolling the same request. Never reroll merely to change a crop, a margin or a palette: scripts do those for free.
8. **Record everything the day it is made**: prompt, references with roles and hashes, requested and returned size,
   quality, token counts, cost, date, the provider's terms as read that day, and the review (what was checked at native
   size and what was decided). The engine writes most of this per image; the review and the decision are written by hand
   in the batch's request record. A deviation from the plan is written down with its reason.
9. **Every generated picture is saved on an art branch unless it is truly fugly, exactly as generated** (owner, 8 Nov 2026): the original file byte for byte with its record; crops, cut-outs and resizes are new files and never replace it; when in doubt, keep it. **Rejected and unselected pictures leave `main` with their reason.** They go to the `art-references` branch through
   `scripts/art/archive_branch.py` (never deleted, never silently kept). Inputs of a selected picture (its sketch, the pick
   it was edited from) stay on `main`; a master shipped or picked goes to `art-masters`.
10. **Approved picks stay.** An approved picture is not regenerated for a hypothetical improvement or to match a newer
    sibling; a family is restyled only when the owner reopens it, and then as a repaint pass over the kept layout.
11. **Prefer a free derivation to a paid generation**: a turned copy, a recolour, a crop, a downscale, a mask drawn from
    the panel zones, an icon from the body. Pay only for what a script cannot produce.
12. **A timed-out call is never retried blindly**: the provider may have made and billed the picture. The engine counts
    the estimate against the cap and moves on; the owner's usage page shows whether it was charged.
13. **An overlay is drawn on a piece of the body, never the whole body** (the Osprey's overlays, 18 Nov 2026,
    `assets/phobos-vehicles/requests/osprey-overlays-record.md`). With the whole vehicle in its references, an editing model
    redraws the whole vehicle, and lifting a part back out of that redraw mangles it: anything the body's colour comes out
    see-through, and a part drawn a little off doubles its outline. Given only a crop of the body around the part's place, it
    adds the part to that piece, and `scripts/art/sam_lift.py` lifts it out (the difference finds *where*; Segment Anything
    outlines it) and lays it back at the crop's place. A part that only changes the body's own shape (a nose cap) is made from
    the body by script, so it lines up exactly. Inspect every lifted part laid on the body at native size before the owner sees it.

## Where the lessons come from

| Ostranauts record | What it holds |
| --- | --- |
| `docs/development/asset-generation-policy.md` | The owner's memoranda of 25 and 27 Sep 2026: layered bases, the overhead-first rule, the small cost-conscious workflow, the rejected-art archive |
| `docs/development/artwork-resolution-policy.md` | Masters at 2x the display size (4x when the short side is 32 px or less), integer nearest-neighbour exports |
| `docs/development/ship-equipment-art-study.md` | The study of 22 vanilla sprites and six owner screenshots that set the style brief; v1 to v2 of the Shipbreaker fixture (owner: "This looks GOOD.") |
| `docs/development/medical-art-handoff.md`, `assets/phobos-medical/requests.json` | The Ward-3 bed and Vigil-2 monitor: exact prompts, a direction change mid-task, a size revision, registration trials |
| `docs/development/oxsmith-art-handoff.md` | Two machines of one family from a pilot and a family reference; the review checklist |
| `assets/phobos-manufacturing/README.md` and its three `*-requests.json` | Seven reactors restyled to one approved finish, three support machines, six tanks: the restyle prompts with two referenced images each |
| `assets/workshop/README.md`, `prompts.json`, `composed.json` | Ten Workshop covers: a series layout held across generations by prompt and by reference; the one gpt-image-2 API call |
| `assets/rejected-artwork-archive.md` | About fifty rejected pictures with one-line reasons: projection, transparency, noise, indicators, near-copies, misrepresentation |
| `AGENTS.md`, section Artwork | The standing rules those records produced |

## The lessons, and the rule each one gives us

### Camera and projection

- **What happened.** The first Agriculture rack and cooker pilots came back in the wrong projection; coolant and reservoir
  work failed the same way; ingots and salt cake came back "with a darker lower band that reads as a side face" or as "an
  isometric slab". The fix that worked was an explicit camera instruction placed before the object description, repeated
  verbatim on every request, plus a reviewed overhead reference for later variants. Even so, the policy records that tool
  camera settings are "weak guidance, not a guarantee".
- **Rule for us.** Vehicle Framework draws bodies straight down, so the prefix carries over unchanged: *"ORTHOGRAPHIC
  VERTICAL OVERHEAD PLAN VIEW. Camera directly above, looking straight down at the object's TOP SURFACE ONLY. Rectangular
  edges run horizontally and vertically on the canvas. Show no vertical front or side faces."* Then say which edge is the
  front (north facing: the bonnet at the top). Reject a tilted footprint or a visible side face on sight. Our local
  models had the same trouble ([view-angle models](../archive/image-routes-research.md#view-angle-models-research-record-7-nov-2026)); a paid model is not exempt.

### A pilot before a family

- **What happened.** Oxsmith's EC-4 was generated and inspected before the CR-4 was requested with the EC-4 as its family
  reference; both passed first time. The tank restyle inspected one 32 px pilot of each family and derived the larger
  sizes from the same source with no further generation. Where a family was generated all at once (the Agriculture
  stages), five of five were rejected together.
- **Rule for us.** The first paid run is **one vehicle's north body, a few attempts, under a small cap**. The owner picks
  one. East and south are derived from that pick (turned by script, then one reference edit each); the other vehicles
  take the pick as their family reference. `--only <request>` runs one request from a file.

### References and their roles

- **What happened.** The restyle prompts named each image's job: "Reference Image 1 is approved original Phobos artwork:
  use its coherent mechanical detail ... and strictly vertical overhead camera. Reference Image 2 is the old original
  Phobos sprite of THIS machine: retain its maker's colours and useful functional landmarks, but improve the design." The
  covers did the same ("Image 1: STYLE AND SERIES LAYOUT reference only. Do not draw its processing equipment or reuse its
  title."). Records kept the role beside each reference's hash. Where a role was not stated, the generator copied the
  wrong thing (a near copy of a flat start drawing; a logo added from nowhere).
- **Rule for us.** Each reference entry carries a `role`, and the prompt repeats it. Typical roles: *style only*, *this
  vehicle turned a quarter: keep its layout, fix the light*, *family reference: same maker, different vehicle*. The record
  shows the role beside the hash.

### Prompt discipline

- **What happened.** The prompts that passed first time shared a shape: camera first; "Create an ORIGINAL ..." with the
  object's job in one sentence; the canvas and what fills it ("fills the whole canvas edge to edge, no margin"); the
  orientation ("back edge at the TOP, crew service edge at the BOTTOM"); the maker's palette named as materials, not hex
  codes; the parts, placed ("UPPER LEFT ... LOWER RIGHT"); the style in the game's terms; then a long exclusion list. Small
  objects were told to keep "THREE dominant assemblies" so they stayed legible at their native size. Family prompts said
  "made by the same maker as ... and matching it exactly in style", and when a sibling started to look like the first
  machine, the next prompt said so ("Do not repeat reactor lids when this equipment needs different working shapes").
- **Rule for us.** Use the skeleton below. Name the vehicle's job, its facing, its maker palette and the three or four
  shapes that must read at the zoomed-out size. Put the exclusions at the end, and add to them whatever the last attempt
  got wrong. Keep the whole prompt in the request file, never only in a chat.

### A part drawn alone: the Fossor's house (18 Dec 2026)

The owner asked for these notes (18 Dec 2026: "Make notes on why the new wording worked and why the previous did not"). Three tries of
one picture, the excavator's turning house, which must be drawn alone because it turns on the tracks below it. The request is
`assets/phobos-vehicles/requests/fossor-house-retry-paid.json`, and the tries are in `assets/phobos-vehicles/generated/fossor-house/`.

| Try | What the prompt said | What came back | Why, as far as can be told |
| --- | --- | --- | --- |
| 1 | "the TOP HALF ONLY of a large tracked digging machine, the body that turns", with parts listed in one long sentence and the white background as a line at the very top | A good body, **with tracks drawn down both sides** | Naming the whole machine ("a tracked digging machine") asked for what such machines have. "Top half only" was not enough to hold it off: the model drew the machine and kept the tracks |
| 2 | Try 1's wording, plus "NO TRACKS ... nothing beside or below the body", and **a second reference: the undercarriage picture itself**, with the role "match its scale and finish; draw none of it" | No tracks, but **on a black background with a yellow glow**, which cannot be cut out | Two changes at once, so not proven. The likelier cause is the new reference: a picture mostly of near-black tracks, given with a role that said both "match it" and "draw none of it". The model seems to have taken its darkness as the backdrop |
| 3 | **Rewritten from the start**, with only the approved truck as a reference (it sits on white) | **Right first time**: the body alone, on plain white | See below |

What try 3 did differently, each a rule for later requests:

1. **The part is described as a thing of its own**, never as a half of something bigger: "one game sprite of a single flat-topped machine
   body, alone", with its outline in plain shapes ("a broad rectangle ... a wide smooth round curve for its whole back edge"). This is the
   same lesson as "word a local picture by its plain shapes" in `assets/AGENTS.md`, and it holds for paid pictures too.
2. **What must be absent goes in the subject's own paragraph**, straight after the subject: "Nothing else is in the picture: no tracks,
   no wheels, no ground, no base, no frame below it". An exclusion kept to the end of a long prompt was not kept to.
3. **The background is its own block, second after the camera**, and names the faults it guards against: "No black, no dark backdrop, no
   vignette, no gradient, no glow, no halo and no rim light anywhere. The white must touch the object's black outline directly on every
   side."
4. **The parts are a numbered list, front to back**, each placed ("Top left ... Top middle ... The back"), not one run-on sentence.
5. **A reference is for style only, and on white.** Never give a neighbouring part as a reference "to match its scale": the scale is set
   at export, by the cell sizes in `art_plan`, not by the generator.
6. **One change per try, or say which one is unproven** (rule 7 of this record). Try 2 broke it, so its cause stays a likely one.

### A long round thing lying down: the Spooky II's guns (29 Dec 2026)

**Give a gun barrel, pipe or tank a flat layout drawing of our own from its first try.** Asked for in words alone, with the overhead wording that
held for the aircraft's body, her 25 mm, 40 mm and 105 mm guns all came back standing up and seen at a slant: oval rings, and the bore looking at
the camera. The C-27J's 30 mm barrels of November have the same slant. With two changes at once, four guns out of four came back flat, so which one
did it is not known:

1. **A layout drawing as the second reference**, of plain Pillow shapes on white, with the role "follow its outline, proportions and straight
   ends exactly; its finish comes from image 1" (`assets/phobos-vehicles/draw_ac130u_guns.py`).
2. **Wording that leaves no opening to look into**: "Every end of every tube, ring, band and cylinder is ONE STRAIGHT HORIZONTAL LINE. There are
   no ovals, no circles and no curved ends anywhere, and no opening, hole or inside of a tube can be seen." The first tries had asked for "a small
   dark open end", which can only be seen from an angle.

The small bomb, long and round but with a pointed nose, came out flat in words alone both times. The requests are in
`assets/phobos-vehicles/requests/ac130u-parts-paid.json`; each try's own prompt is in its record beside it.

### What the provider does and does not honour

- **What happened.** The built-in tool returned 1254 x 1254 for 2048 x 2048 requests, and 971 x 1619 for a 3:5 request;
  the records kept the returned size and never upscaled. Painted indicators appeared "despite an explicit exclusion".
  Connection stubs asked for in a prompt "came out grey or vanished". Rivet and chipped-paint wording "scattered speckle
  noise over the lid". A correction pass sometimes "preserved the disliked old design almost unchanged". The gpt-image-2
  API call through a CLI exposed no seed or request id.
- **Rule for us.** The engine records the size that came back and says when it differs from the size asked. Do not ask
  for detail that will not survive the downscale (rivets, weld seams, small text), and do not ask the body to carry what
  the framework draws separately. Expect exclusions to be ignored sometimes; the review catches it, not the prompt. The
  API has no seed, so `seeds` are only attempt numbers; a rerun of the same attempt is a different picture.

### Working at the size the game shows

- **What happened.** Ostranauts' sprites are 16 px a tile, so every record carried a native-size preview beside a 4x or
  8x enlargement, and most decisions were made at native size: "narrower beds looked thin on their tiles, wider ones
  flattened the cartridges, and smaller palettes lost the teal" (Ward-3); every nearest-neighbour sample phase of the
  Vigil-2 master was compared and one chosen because it "keeps the vent dark". A generated master is a source, "not
  permission to ship a larger native footprint".
- **Rule for us.** RimWorld is not pixel art, so the palette and nearest-neighbour steps do not carry over; the habit does.
  Vehicle Framework wants 128 px per `drawSize` unit, drawn at the vehicle's cell footprint, so a 2 by 4 truck drawn at
  (3, 5) is 384 x 640 px north. Generate at 1024 x 1536 (the cheapest portrait size), downscale by script with area
  resampling and alpha clean-up, and **review at native size and at half size** (the zoomed-out view players use most).
  The master stays on `art-masters`; the mod ships only the native sizes.

### Records and provenance

- **What happened.** Every batch had a JSON record: date, owner direction quoted, scope, input provenance, usage (calls,
  cost or "not disclosed", allowance before and after), the provider's terms link, then one entry per request with the
  prompt, references, returned size, native and master sizes, the review and the decision. A superseded selection kept its
  entry with the archive commit. The Banking record quotes OpenAI's Services Agreement, sections 4.1 and 4.4: API customers
  own Output, OpenAI assigns any rights it has, and Output may not be unique.
- **Rule for us.** Each paid request file gets a sibling `<name>-record.md` or JSON with the owner's direction, the
  review of each attempt at native size, the pick, the deviations and the archive commits. The engine's per-image record
  supplies the mechanical half. The terms note in each record names the Services Agreement as read on the day; agents
  re-read it when it changes rather than copy an old summary.

### Cost discipline

- **What happened.** The owner "watches ChatGPT costs"; the rules were to read the allowance first, keep retries
  proportional to a specific defect, never silently buy credit or switch provider, and to "poll the original job after an
  uncertain response instead of submitting a duplicate charged request". Free derivations replaced generations wherever a
  script could do the job: the steel ingot is a recorded recolour of the aluminium one, the CO stores recolours of the
  dome stores, a propellant line a recolour of the water line, the Ward-3's damaged forms the game's own damage tint.
  Ten PixelLab submissions once hit a queue limit and were not retried; a 40-generation storyboard was rejected and not
  retried either.
- **Rule for us.** Script first: east and south from the north by rotation, paint masks by region repaired with Segment Anything's
  parts map (`repaired`, since 16 Nov 2026, replacing the earlier rule of posterising panel zones; see [vehicle paint masks](cut-outs-and-paint-masks.md#paint-masks-by-region-16-nov-2026)),
  the icon by downscale, damage by the framework. Pay for the north body, the reference edits that fix the turned facings, and
  overlays. The cap, the dry run and the estimate are in the engine; the discipline is ours.

### Keeping the record honest

- **What happened.** Records separated "observed source evidence", "design inference" and "owner screenshot evidence"; a
  fictional machine was "not validated reactor engineering"; a cover was "an illustration, not a gameplay screenshot";
  approval of a picture was never claimed as approval in game ("owner in-game review pending" on every one).
- **Rule for us.** "Picked" means the owner chose it from the review page; "shipped" means it is in the mod; "tested in
  game" is said only when the owner says so, as everywhere in this repository.

## What is different for RimWorld vehicles

| | Phobos Ostranauts | Our vehicle bodies |
| --- | --- | --- |
| Look | Coarse pixel art, 16 px a tile, 96-colour palettes, nearest-neighbour exports | RimWorld's clean cel look: thick near-black outline, soft flat shading, pale panels, rounded corners; area resampling |
| Camera | Straight overhead for world sprites | The same: Vehicle Framework bodies are straight top-down |
| Facings | One sprite, the game rotates it | Three bodies (north, east, south; west mirrored), derived from one design |
| State | Colour, normal and damage maps, loose forms | Colour masks for the pattern shader; overlays for raised gear and damage; no normal maps |
| Upgrades | None | **The body is the bare platform, and every upgrade node that changes the look is its own overlay set** on the body's canvas (owner, 8 Nov 2026: every vehicle is upgradeable, and the art follows the tree). The request record lists the nodes before the first picture, so a later node never redraws the body |
| Background | Mostly opaque full-footprint squares (transparency kept failing) | Transparent bodies with a margin: generate on plain white and cut out by script: the exporters clear what BiRefNet calls background, enclosed white included, and take the white out of soft edges (since 12 Nov 2026, replacing Ostranauts' edge flood fill; [background clean-up](cut-outs-and-paint-masks.md#background-clean-up-white-left-where-background-should-be-12-nov-2026)). The API's transparent background is in preview on gpt-image-2 |
| Portrait | The world sprite served as the portrait | A 64 px icon, by downscale of the north body |
| Provider | ChatGPT's built-in tool (no cost or seed disclosed) | The gpt-image-2 API: token usage returned, cost recorded per picture, no seed |

## The prompt skeleton for a vehicle body

The pieces, in this order. Replace the bracketed parts; keep the camera prefix verbatim.

```text
ORTHOGRAPHIC VERTICAL OVERHEAD PLAN VIEW. Camera directly above, looking straight down at the
object's TOP SURFACE ONLY. Rectangular edges run horizontally and vertically on the canvas. Show
no vertical front or side faces.

Create an ORIGINAL game vehicle sprite for [the D'thorga survey truck]: [one sentence on what it
is and does, in the world of a hard-scrabble frontier colony]. Draw the BARE PLATFORM only: the
chassis, cab and empty deck. [The mast / tank / boom] is drawn separately as an overlay.

[If references: Image 1 is our approved [vehicle]: match its outline weight, shading and finish
only; do not copy its shape. Image 2 is this vehicle turned a quarter: keep its layout exactly,
correct the light to come from the top of the canvas, and redraw only the parts that differ end
to end.]

Portrait canvas. The vehicle fills the canvas with a small even margin on a plain pure white
background. North facing: the bonnet and cab at the TOP edge, the load bed at the BOTTOM edge.
[Maker palette as materials: dusty olive panels, dark rubber tyres, a pale grey cab roof, one
muted orange accent.]

Its roof plan is [three or four shapes placed: a short cab roof at the top with a windscreen
strip; a long open load bed with low sides; two wheel arches each side; a spare wheel on the
tailgate].

Style: a top-down sprite for the game RimWorld: a thick near-black outline around every shape,
soft flat cel shading with two or three tones per material, pale panels, rounded corners, a few
small clean details, no texture noise. Not a photograph, not a 3D render, not pixel art.

No cargo, people, animals, turrets, raised masts, dust, mud, damage, text, letters, numbers,
logos, dials, screens or lamps. No floor, ground, road, shadow outside the vehicle, perspective,
tilt or visible side faces. Top surfaces only.
```

The maker palette, the parts and the exclusions change per vehicle; after each attempt, add what went wrong to the
exclusions and change nothing else (rule 7). **An overlay request** uses the same skeleton with the approved body as Image 1
("match its outline weight, shading and finish; draw only the [tank] in its place on the deck; everything else pure white"), on
the body's canvas size, so the cut-out registers over the body without scaling.

## The pilot flow

1. **Size it first** (owner, 9 Nov 2026, after the tanker was picked at 2 x 6 and had to become 3 x 10). Measure the planned footprint against the biggest comparable vehicle on the owner's list, by what its art covers in cells, not only its footprint. Then choose a canvas whose long edge is **at least 1.5 times the in-game drawn length** at 128 px a cell: a 10-cell truck is 1,280 px in game, so at least 1,920 px, which is `1024 x 2048`. Overlays use the same canvas as their body. Cost rises more slowly than the pixels, and a long picture costs less than a square one ([the figures](#the-model)), so read the dry run.
2. Write the request file in `assets/phobos-vehicles/requests/`, one request for the north body of one vehicle,
   `"engine": "openai"`, `"quality": "medium"`, the canvas from step 1, three or four attempt numbers, no references for a
   first design (or a `style only` reference to an approved pick, if one exists).
3. `python scripts/art-run.py generate <file> --dry-run`: read the cost ceiling and any refusal. Nothing is sent.
4. Tell the owner the ceiling and get the go.
5. `python scripts/art-run.py generate <file> --stop-at HH:MM --max-usd 0.50` (the game may be running: a paid-only run
   needs no graphics card).
6. Read the run report and the review page; check the near-copy result; write the review of each attempt into the
   batch record at native size and half size.
7. The owner picks, or asks for one correction. One correction, then a change of approach.
8. From the pick: turn by script for east and south (`scripts/art/export_vehicle.py`), and pay for a reference edit only if the owner sees the lighting is wrong, since an edit redraws the picture and can drift from the pick and from its overlays (8 Nov 2026); masks and icon
   by script; archive the unpicked attempts with their reasons; master to `art-masters`.

## Review checklist (every attempt, before the owner sees it)

- Straight overhead: no visible side faces, no tilt, no diamond footprint, bonnet at the top edge.
- The silhouette is complete and inside the canvas; the background cuts out cleanly (no holes in pale panels).
- Reads at native size and at half size beside an approved vehicle: the same outline weight and shading.
- Nothing painted that the framework draws: no cargo, crew, turret, mast, damage, text, lamps.
- Not a near copy of a reference (the near-copy check ran and did not flag it).
- Returned size equals the requested size, or the record says otherwise.
- The record has the prompt, roles, hashes, cost, date and this review.

## What the engine enforces, and what stays a human rule

| Enforced by `scripts/art/openai_images.py` and the runner | A rule people keep |
| --- | --- |
| References outside our own art are refused before sending | Naming each reference's role in the prompt |
| Sizes, quality, background and moderation values the API would refuse | The camera prefix and the exclusion list |
| `--max-usd` required; a look-ahead estimate stops the run before the cap; the account limit is untouched | Starting with one pilot and a small cap; asking before raising a cap |
| Cost from returned token counts, written per image | Writing the review and the decision into the batch record |
| Returned size recorded; a mismatch noted | Reviewing at native and half size |
| Fatal refusals (no credit, bad key, account check) end the run at once | One correction per defect, then a change of approach |
| No retry of a timed-out call | Checking the usage page after a timeout |
| Key read from the environment only, blanked from errors | Never pasting a key into a file, chat or record |
| The near-copy check in `art-run.py` | Archiving rejects with reasons; keeping approved picks |

## Running the OpenAI engine

*Moved here on 17 Nov 2026 from `vehicle-art-services.md` (now part of the [image routes research](../archive/image-routes-research.md#art-services-for-vehicle-sprites-research-8-nov-2026)); kept as written.*

**The owner's pick (8 Nov 2026): the OpenAI image API for vehicle bodies, local generation for icons.** The engine was built
on 8 Nov 2026 (`scripts/art/openai_images.py`, used by `scripts/generate-art.py` and `scripts/art-run.py`); offline tests in
`tests/test_openai_images.py`. **First real images: the tanker pilot, 8 Nov 2026, four at US$0.0295 each** ([record](../../../assets/phobos-vehicles/README.md)). The rules for using it, learnt in Phobos
Ostranauts, are in [paid image generation rules](paid-image-generation-rules.md): read them before writing a request.

### The model

**GPT Image 2.6 Sunburst (`gpt-image-2.6-sunburst`) since 4 Dec 2026**: the owner left the choice to the agent ("Whichever one you suggest we
should migrate towards, after deducing that it's a good fit, of course"). It has made 100 pictures for us since (to 28 Dec
2026), and the owner has picked from them for the mods.

- OpenAI ends gpt-image-2 on 10 February 2027 and names two replacements at the same prices, Sunburst and Flare; Sunburst "where editing precision
  matters most". Ours are nearly always drawn after references.
- Sizes, qualities and references are asked for in the same way, so our wording carries over. A request may name
  `gpt-image-2.6-flare` or `gpt-image-2` as its `"model"`.
- **The look-ahead ceiling comes from what our own pictures cost, with half as much again on top** (28 Dec 2026; before that, US$0.415
  or more a picture at every quality). It counts the tokens the picture is written in, which follow from its quality and size, 1,536
  tokens for each reference, and the prompt. Of 100 pictures, none cost more than about two thirds of its ceiling:

  | Sunburst, with one reference and a prompt of 2,000 characters | Ceiling | Dearest so far |
  | --- | --- | --- |
  | High, 1024 x 1024 | US$0.101 | US$0.067 |
  | High, 1536 x 1024 | US$0.084 | US$0.052 |
  | Medium, 1024 x 1024 | US$0.089 | US$0.051 |
  | Medium, 1024 x 1536 or 1536 x 1024 | US$0.073 | US$0.041 |
  | Medium, 1536 x 1536 | US$0.117 | US$0.069 |
  | Medium, 1536 x 2048 | US$0.106 | US$0.062 |
  | Medium, 3840 x 1280 | US$0.074 | US$0.043 |

- **Pixels are a poor guide to the price.** A long, narrow picture is written in fewer tokens than a square one: 3840 x 1280 costs less than
  1024 x 1024 at the same quality, with nearly five times the pixels. Read the dry run.
- **Not measured yet:** low quality (counted as medium), high at any other size (worked out the same way) and all of Flare (counted at the
  most `gpt-image-2` ever wrote). `gpt-image-2` keeps its own table. **Put new figures in `GRIDS` in `openai_images.py`**, and the dearest of
  each kind in its test, once there are records.

### How it runs

- **The key** is read from the `OPENAI_API_KEY` environment variable only (the owner's user variable). It is never written to
  a file, record or report, and key-shaped text in an error is blanked. The owner's key is a restricted key: it may make
  images but not list models, which the engine never needs. On 8 Nov 2026 a deliberately invalid request (a 7 by 7 size)
  showed the key and `gpt-image-2` are accepted; an invalid request makes no image and costs nothing.
- **A request** uses `"engine": "openai"`, a prompt, a width and height (each divisible by 16, shape between 1:3 and 3:1,
  at most 3840 by 2160), optional `"quality"` (`low`, `medium` the default, `high`), `"background"`, `"moderation"`, and
  up to 16 `"references"` (PNG, JPEG or WebP), which turn the call into an edit. A reference is a path or
  `{"image": path, "role": "what it is for"}`; the role is recorded and belongs in the prompt too. **A reference must be our
  own art** (under `assets/`, `mods/` or `.local/art/`): the engine refuses the game's extracted textures and other authors'
  art before anything is sent. `"seeds"` are attempt numbers that name the
  files; the API has no seed, so a rerun differs. Local settings (`init`, `lora`, `steps`, `cfg`) are refused.
- **The cap:** `--max-usd` is required for any paid request (`"max_usd"` in a night step). Before each image the run checks
  that what is spent plus that image's highest estimate stays within the cap, and stops otherwise. The cost recorded is worked
  out from the token counts OpenAI returns, at the pricing page's rates; a call with no answer counts its estimate, because it
  may still have been billed. The account's own spending limit, which the owner has set, is the second guard.
- **Stops at once** on no credit, a bad key or an account check (organisation verification); a refused prompt fails that image
  only. Rate limits and server errors are retried twice; a timeout is never retried.
- **No graphics card:** a run with only paid requests never starts ComfyUI and does not stop for the game. The stop time and
  the disk floor still apply.
- **Each record** adds the quality, the endpoint, the token counts, the cost, the size that came back (and a note when it
  differs from the size asked), each reference's role, an AI disclosure and the terms note as read on the day, beside the
  usual prompt, size, date and SHA-256.

```text
python scripts/art-run.py generate <requests.json> --dry-run
python scripts/art-run.py generate <requests.json> --stop-at 23:00 --max-usd 0.50
```

The dry run sends nothing and prints the most the missing images could cost and anything the API would refuse.

## Running the fal engine

**The owner's pick (18 Nov 2026): another service for the V-22 Osprey's body**, through an aggregator: "We could always use
another service for image generation, if the outlay is not much. I don't think ChatGPT would be a good fit visually for this".
The reason is the look, not the size: the OpenAI engine also makes a picture large enough
([the Osprey's size](../archive/vehicle-osprey.md#size)). **fal.ai** sells several makers' models through one prepaid key, paid per
picture, with no subscription, so the same brief can be tried on each and the owner can pick. Every rule above applies unchanged; "the provider" now means whichever service a request names.
The engine is `scripts/art/fal_images.py`, with offline tests in `tests/test_fal_images.py`. **No picture has been made with it.**

- **The key** is read from the `FAL_KEY` environment variable only (the owner's user variable). It is never written to a file,
  record or report, and it is blanked out of any error.
- **A request** uses `"engine": "fal"` and a `"model"` the engine knows, a prompt, a width and height, `"seeds"` and
  `"references"` as for OpenAI. **A reference must be our own art**, checked before anything is sent.

| Model | Largest picture | References | The most a picture should cost (the engine's table) |
| --- | --- | --- | --- |
| `fal-ai/nano-banana-pro/edit` (Google) | 4K, in the shapes it offers | 1 to 14 | US$0.15 at 1K and 2K, US$0.30 at 4K |
| `fal-ai/nano-banana-pro` (Google, no references) | 4K | none | the same |
| `fal-ai/nano-banana-2/edit` (Google) | 4K | 1 to 14 | US$0.08 at 1K; larger sizes are authored ceilings (US$0.16, US$0.24) |
| `fal-ai/bytedance/seedream/v4.5/edit` (ByteDance) | 4,096 px a side, any size within its limits | 1 to 10 | US$0.04 |
| `blackforestlabs/flux-3/edit-image` (Black Forest Labs) | 4K | 1 to 10 | US$0.048 a megapixel, counted on a square of the size and on every reference |

- **Sizes.** Google's and Black Forest Labs' models take a size class and a shape, not pixels. The engine picks the smallest
  class that holds the request and the model's nearest shape; **a shape the model does not offer is refused, never bent**. Ask
  for an offered shape and crop by script. The record keeps the size that came back.
- **Cost is an estimate.** fal's answers carry no price, so each picture is recorded at the table's figure, set at or above
  the price as read, and marked as an estimate. Where the key may read the account's balance, the run prints how far it fell,
  which is the true spend; otherwise fal's dashboard has it. **The prepaid balance is the hard ceiling**: automatic top-up
  stays off.
- **The cap** works as for OpenAI. A request that never answers, or that fal accepted and then failed, counts its estimate:
  fal's FAQ says an input refused after a runner started "may still be charged". A request fal has not finished in 15 minutes
  is asked to cancel and never retried.
- **Stops at once** on a bad key (401) or on no credit, a locked account or a key not allowed the model (403). A refused
  prompt fails that image only. A busy service is retried twice at submission, before anything has run.
- **No graphics card**, as for OpenAI.
- **Each record** adds the model, the size asked of it, the size that came back, fal's request ID, whether the attempt number
  was sent as a seed, and the terms note.

**Terms, as read on 18 Nov 2026 (the owner confirms the current text).** fal's Terms of Service (last updated 8 Sep 2026) say
the customer keeps its inputs. **The part read has no sentence saying the customer owns outputs**; it says fal does not warrant
that outputs are original, and that access is "for your own personal or internal business use". fal's FAQ says "Most models on
fal are available for commercial use and are marked with a `Commercial use` badge on the model page"; the Nano Banana Pro page
carries that badge. Its API Services Terms say fal "will not use Client Content to create, train, develop" its products.
Inputs and outputs are kept on the platform for 90 days by default, and bought credit expires after 365 days. Each model also
falls under its maker's own terms, which were not read.

**Not confirmed:** fal's smallest credit purchase; whether automatic top-up exists and how it starts; what a cancelled request
costs; Nano Banana Pro's price by size on fal's own pricing page (the 4K doubling is from a search summary of its model page).

## Sources

- Phobos Ostranauts repository, the files named in the table above, read on 8 Nov 2026 from the owner's local clone
  (public at [phobos-dthorga/phobos-ostranauts](https://github.com/phobos-dthorga/phobos-ostranauts)). Owner directions
  quoted there are the owner's; the prompts are agent-written; the rules here are our adaptation and say so.
- OpenAI Services Agreement, sections 4.1 and 4.4 (ownership and non-uniqueness of Output), as recorded in Ostranauts'
  `assets/workshop/README.md` on 7 Oct 2026 ([page](https://openai.com/policies/services-agreement/); it refuses
  automated reads, so this is a dated secondary record until the owner confirms it).
- OpenAI image API reference and pricing, read 8 Nov 2026 ([art services research](../archive/image-routes-research.md#art-services-for-vehicle-sprites-research-8-nov-2026)).
- Vehicle Framework sprite requirements: [utility vehicles design](../vehicles/utility-vehicles-design.md) and
  [art services research](../archive/image-routes-research.md#what-the-sprites-need).
