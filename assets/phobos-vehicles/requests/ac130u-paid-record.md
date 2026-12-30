# The AC-130U Spooky II's pictures: the plan, her body and her small parts (29 Dec 2026)

**Status (30 Dec 2026):** every picture planned, made and picked. **Her body is picked: try 1** (the owner, 29 Dec 2026, on D'thorga Companion's Picks page: "I picked try 1"). **All six of her small parts are
picked too** ([the picks](#the-owners-picks-of-the-small-parts)), the 105 mm gun after a second asking in new words. Her propeller cost nothing. **All of it
is exported** ([what came out](#exported-and-staged)), and **her starting colour is the owner's pick: dark gunship grey**. **Her body, paint, icon, propellers and damage looks shipped with her Def** in
D'thorga Vehicles 0.193.0 (slice `gs-s2`); her guns and heat shields followed with their slices, and her small bomb
and her ramp missile as items (0.206.0 and 0.207.0, slice `gs-s6`).

**Spent so far: US$4.28 of the owner's US$5.00 cap** for the whole aircraft (card `gs-picture-cap`, 29 Dec 2026). Slice `gs-s1` of [her design](../../../docs/development/aircraft/vehicle-ac130u.md), rows GS2 and GS34.
Requests: [ac130u-paid.json](ac130u-paid.json) (the body), [ac130u-parts-paid.json](ac130u-parts-paid.json) (the small parts) and
[ac130u-gun-105-paid.json](ac130u-gun-105-paid.json) (the 105 mm gun again: tries 3 and 4). Made under [the paid rules](../../../docs/development/art-and-sound/paid-image-generation-rules.md#running-the-fal-engine).

## What was spent

Costs are the engine's table ceilings (US$0.30 at 4K, US$0.15 at 2K); fal's answers carry no price, so the true spend is on the owner's fal dashboard. **Add a row for every paid run.**

| Date | What | Tries | At most | Running total |
| --- | --- | --- | --- | --- |
| 29 Dec 2026 | Body, try 1 (4K) | 1 | US$0.30 | US$0.30 |
| 29 Dec 2026 | Body, tries 2 and 3 (4K) | 2 | US$0.60 | US$0.90 |
| 29 Dec 2026 | Try 1 of the 25 mm, 40 mm and 105 mm guns, the heat shield and the small bomb (2K) | 5 | US$0.75 | US$1.65 |
| 29 Dec 2026 | Try 2 of the same five | 5 | US$0.75 | US$2.40 |
| 29 Dec 2026 | The 30 mm gun, tries 1 and 2 (2K) | 2 | US$0.30 | US$2.70 |
| 29 Dec 2026 | The 105 mm gun again, tries 3 and 4 (2K), run by a session on the owner's word: "Yes to both, the engine kit icon and the gun" | 2 | US$0.30 | US$3.00 |
| 30 Dec 2026 | Seven icons ([ac130u-icons-paid.json](ac130u-icons-paid.json)), two tries each: fire control and strike radar by OpenAI (US$0.18), the other five by fal at 1K (US$0.80). OpenAI refused the guns ("illicit"), unbilled | 14 | US$0.98 | US$3.98 |
| 30 Dec 2026 | The ramp missile ([ac130u-ramp-missile-paid.json](ac130u-ramp-missile-paid.json)), tries 1 and 2 (2K), on the owner's card "Paid, two tries, US$0.30" | 2 | US$0.30 | **US$4.28** |

## The whole plan

Planned before the first picture was asked for [A, for the owner to revise]. The last column is the most it can cost.

| Picture | How | Tries | At most |
| --- | --- | --- | --- |
| **Her bare body, from above** | Paid, 4K at 4:3 | 3 | US$0.90 |
| 25 mm gun (GAU-12/U, five barrels) | Paid, 2K, drawn alone on white | 2 | US$0.30 |
| 40 mm gun (L/60 Bofors) | The same | 2 | US$0.30 |
| 105 mm gun (M102 howitzer) | The same | 2 | US$0.30 |
| 30 mm gun (GAU-23/A), the Ghostrider fit | The same | 2 | US$0.30 |
| Heat shield, one, laid on all four exhausts | The same. **Shared**: the Spartan's heat suppressors (GP1, slice `gp-s6`) wait for the same picture | 2 | US$0.30 |
| Small guided bomb, one, laid eight times | The same | 2 | US$0.30 |
| **First tries together** | | 15 | **US$2.70** |
| Kept back: two corrections of the body (US$0.60), one of each small part (US$0.90), two tries of a propeller if the free one looks wrong (US$0.30) | Paid, only if needed | | US$1.80 |
| **The most this plan can spend** | | | **US$4.50 of US$5.00** |
| Four propellers, still and spinning | **Free, by script**: from the Spartan's picked propeller, with four blades instead of six | | |
| East and south facings, paint masks, 64 px icon | Free, by script, from the picked body | | |
| 14 damage looks: cockpit; forward, middle and rear body; two wings; four nacelles; two gear fairings; tail; cracked glass | Free: Segment Anything on the processor, then the marks every vehicle of ours uses | | |
| Eleven icons: the four guns, the fire-control package, wing stores, ramp tubes, the strike radar, the television set, the heat shields, and her engine kit (added the same day) | **Local night run**, on the owner's go. The heat camera's icon is already picked (UA8) | | |

**No picture is needed for**: her ramp tubes (inside the closed ramp), her jammers and warning sets (factory fit, inside or under her), her magazines, armour and fire-control package (inside her). The
[vehicle standard](../../../docs/development/vehicles/vehicle-standard.md) asks for systems and fittings, never a picture on the body: its radios, lights and mounts use D'thorga Framework's own fitting pictures.

### What the check against our other aircraft changed

- **Her propellers were in no list.** GS34 names guns, wing stores, heat shields, damage and icons. The [C-27J](c27j-paid-record.md) has two propellers as pictures of their own; hers are four, on the same
  `CompPhobosPropellers`.
- **Her guns are drawn alone and laid on by script**, not as edits of the picked body as GS34 said. The owner's rule of 22 Nov 2026 ([art rules](../../AGENTS.md)): parts lifted out of an edited vehicle came
  out "scrubbed out". The C-27J's three overlays changed the same way.
- **Guns go through fal, not OpenAI**: OpenAI refused the C-27J's gun icon twice.
- **Her pylons and larger weapons are the F-35B's to draw** (pieces `f35-s3.4` and `f35-s10.2`), and are used here once they exist. The small guided bomb is not on that list, so it is on this one. Her wing is
  high, so from above only a store's nose shows ahead of it: it is drawn whole, and laid beneath.
- **The F-35B's pictures gave no example to follow**: they are planned, and none is made yet.
- **Damage looks are cut to their part, never drawn on the whole canvas.** The C-27J's 52 pictures come to about 800 MiB of graphics memory and hers would add about 740 MiB, nearly all of it empty. This is
  worked out from picture sizes at one byte a pixel with mipmaps, and is **not measured in the running game**. The bulk tanker's Def already places a smaller picture with `drawOffsetNorth` and its fellows;
  whether a damage look reads them the same way is to be checked in the export.

## Size, against the 1.5x rule

| | In game (drawn) | The 1.5x rule asks | Made | Against the drawn size |
| --- | --- | --- | --- | --- |
| Body | 47.5 x 35 cells at 1.175 cells a metre; 86 px a cell (the owner's card `gs-scale`): about 4,085 px across | 6,128 px | 4,800 x 3,584 px (4K at 4:3, the largest the model makes); she spans 4,444 to 4,582 px | **1.09x to 1.12x**: 94 to 96 px a cell |

**The body cannot meet the rule in one picture**, as the C-27J's could not. She ships without being scaled up, but **drawing her larger later would need her made again**. The biggest comparable vehicle is the C-27J
(34 x 27 cells at 120 px a cell).

## References (both our own art)

| Image | Role |
| --- | --- |
| 1. The C-27J's body, the owner's pick of 26 Nov 2026 (`c27j-body-1.png`, on `art-masters`) | Outline weight, shading, detail and finish only, so the two look like one maker's |
| 2. `references/ac130u-plan.png`, drawn by [draw_ac130u_plan.py](../draw_ac130u_plan.py) | Her layout and proportions |

**The plan drawing** is Pillow shapes. Published: length 97 ft 9 in and span 132 ft 7 in ([FAS](https://man.fas.org/dod-101/sys/ac/ac-130.htm) [S]); tailplane 52 ft 8 in across
([GlobalSecurity](https://www.globalsecurity.org/military/systems/aircraft/c-130-specs.htm) [S]); wing area 1,745 sq ft and four-blade propellers 13 ft 6 in across
([Wikipedia, C-130](https://en.wikipedia.org/wiki/Lockheed_C-130_Hercules) [S]). The drawn wing comes to 162.4 m² against the published 162.1. **Everything else is by eye, for layout only**, and the script says so:
the body's width, the wing's place, the engines' and tanks' places, the gear fairings and the guns' places. No published engine spacing was found (searched 29 Dec 2026). No photograph or other author's art
was used.

**Agent choices for the owner to revise**: her two under-wing fuel tanks are part of the body; a short exhaust shows behind the wing at each engine, where the heat shield will sit; she is drawn pale grey, as
the C-27J is, and her dark gunship grey comes from the game's paint.

## What each try made (agent's review at full size)

Checked on all three: straight overhead, nose up, white ground (nothing outside her below 248 of 255), no propellers, guns, markings or text.

| Try | Cost | Shape, measured | Good | Faults |
| --- | --- | --- | --- | --- |
| 1 | US$0.30 | Span to length 1.356 (real 1.356). Body about 5.1 m wide (plan 4.3); engines about 5.4 and 11.3 m out (plan 4.95 and 10.2) | The richest panel detail; a fine nose with separate panes | **No exhausts**; engines wider apart than the plan; wing set further back; a purple tint |
| 2 | US$0.30 | 1.383. Body 4.3 m; engines 4.9 and 10.0 m out | Closest to the plan; four exhausts; the cleanest lines | The nose and three large panes are the Spartan's look more than a Hercules's; the inner nacelles stop at the wing's edge while the outer two run onto it; the fin is a plain bar |
| 3 | US$0.30 | 1.364. Body 4.55 m; engines 4.9 and 10.1 m out | **Most like a Hercules**: many small panes, a tapered nose, all four nacelles alike, four exhausts, a shaped fin | **The wing's front edge is stepped like a staircase**, a few pixels a step, seen at the closest zoom. The exhausts are longer than the plan's |

**Try 1's prompt named the exhausts inside the engines' sentence and none was drawn.** Tries 2 and 3 changed that one thing: the exhausts became a numbered part of their own, and all four came both times. Each
try's own prompt is in its record beside it (`generated/ac130u-body/ac130u-body-N.json`).

**The owner picked try 1** (29 Dec 2026). The agent's lean had been try 3, with its stepped wing edge redrawn; that repair is no longer needed.

### What try 1 changes in the plan

Measured on the pick: 113.4 px a metre, her centre line at x 2400, mirror-symmetrical. **All places below are the agent's, for the owner to revise.**

| Thing | On the plan drawing | On the picked body |
| --- | --- | --- |
| Wing's front edge | 10.0 m behind the nose | 12.0 m, so what stands behind the wing moves back |
| Engines, out from her centre line | 4.95 and 10.2 m | 5.38 and 11.26 m |
| 25 mm gun | 5.6 m back | 6.6 m back, 1.1 m beyond her side |
| 40 mm gun | 16.9 m back | 18.9 m back, 1.7 m beyond |
| 105 mm gun | 18.7 m back | 20.4 m back, 2.2 m beyond |
| Small bombs | not placed | four a side, 13 to 16 m out, noses ahead of the wing |

**Her missing exhausts need no correction**: the heat shields are factory fit on all four engines (GS19), and they stand out behind the wing just where the exhausts would show.

## The small parts, and what each try made (agent's review at full size)

| Part | Try 1 | Try 2 |
| --- | --- | --- |
| 25 mm gun | **Wrong view**: standing up and seen at a slant, oval clamps, the bores showing | Flat and straight overhead: three barrels side by side, two clamps, the base |
| 40 mm gun | **Wrong view**, the same way; the finer spring | Flat; the flared tip, the slim barrel, the spring as slanting bands |
| 105 mm gun | **Wrong view**, the worst: the bore points at the camera; the cradle too wide | Flat: the barrel, the olive cradle with its bolts, the two polished recoil rods |
| 30 mm gun | Flat from the first try, made after the others: a slotted tip, a stepped sleeve, rounded corners | Flat; a slimmer barrel, squarer corners |
| Heat shield | Good: a riveted front, four slots, a browned mouth that opens upward, as a shield that hides heat from below does | Weaker: seen from behind and wider at the mouth, with a nick in its right outline |
| Small guided bomb | Good: flat, slim, its wings folded along its back, two square fins | Good too: a longer nose and a tapered tail, a little fatter |

All twelve exports show 0 loose specks by the edge check. The agent's leans were try 2 of the 25 mm, 40 mm and 105 mm guns, and try 1 of the 30 mm gun, the heat shield and the small bomb.

### The owner's picks of the small parts

On D'thorga Companion's Picks page, 29 Dec 2026:

| Part | The owner's pick | The agent's lean |
| --- | --- | --- |
| 25 mm gun | **Try 2** | Try 2 |
| 30 mm gun | **Try 1** | Try 1 |
| 40 mm gun | **Try 2** | Try 2 |
| Heat shield (the Spartan's too) | **Try 1** | Try 1 |
| Small guided bomb | **Try 2** | Try 1 |
| 105 mm gun | **Neither**: "Neither looks correct, they appear to be more like a pirate cannon from the 1800s x_x We'll have to do a redo with totally different wording." Asked again the same day: **try 3** ([below](#the-105-mm-gun-asked-for-again)) | Try 2, then try 3 |

The five picked originals are on `art-masters`; the seven others, with the four layout drawings they were made from, are on `art-references`.

### The 105 mm gun, asked for again

**What made it a pirate's cannon** (agent's reading, at full size): the barrel widened toward its base, as a cast iron gun's does, and it lay in an open box with a rod on each side, which reads as a ship's gun carriage.
Both came from the agent's own layout drawing and the word "cradle", drawn by eye.

**What the real one shows.** The War Zone's captions of US Air Force photographs say that an M102 on an AC-130 is "readily identifiable by the triangular section behind the flash hider", and that the one inside an
AC-130U has a "single recoil cylinder on top" ([The War Zone, Aug 2022](https://www.twz.com/our-first-look-at-an-ac-130j-ghostrider-gunships-new-105mm-gun) [S], its words read on 29 Dec 2026; no photograph was opened
or used). So from above there is no box at all: one even barrel, with a bright cylinder along its back.

| | Tries 1 and 2 | Tries 3 and 4, as asked for |
| --- | --- | --- |
| Shape | A barrel in an open olive box, a rod on each side | Parallel sides; a slotted flash hider, the triangular section, one bright recoil cylinder strapped on top; no box |
| Words | "Cannon", "heavy", "thick", "cradle" | None of those: a straight steel pipe, modern, precision machinery |
| Style taken from | The whole aircraft | **The picked 40 mm gun**, so that the two look like one maker's set |
| Layout | The first drawing | Drawn afresh by [draw_ac130u_guns.py](../draw_ac130u_guns.py) |

How long each part is, the cylinder's rod and its three straps are by eye [A]. **At most US$0.30, which would take the running total to US$3.00**: it was in the plan's "kept back" row. It waited in
`config/art.json` for the owner to run from the Companion; a session ran it on their word instead, and took it out of `waiting`.

**What tries 3 and 4 made** (agent's review at full size, and laid on her at 2.7 m). Both lie flat, both are straight with no box, and both cut out with 0 loose specks:

| Try | Good | Faults |
| --- | --- | --- |
| 3 | The bright recoil cylinder lies on top of the barrel, as The War Zone's caption says of the real one; bolted straps; the same finish as the 40 mm. It looks the heavier gun beside it | The wedge behind the flash hider is long and panelled, close to the 40 mm's cone |
| 4 | A slimmer barrel; rounded slots; two small fins behind the flash hider, nearer the caption's "triangular section" | **The cylinder lies beside the barrel, not on top**, and is dull on her; two hairlines of white were left between the two, now named under `holes` in the request. If it is picked, `cut_part` in the exporter needs the same two points |

**The owner picked try 3** (29 Dec 2026, in the session: "Yeah, Try #3 ^ ^"), the agent's lean. The near-copy check, run by hand against the game's pictures as every reference was ours, flagged neither.
Try 3 is on `art-masters`; try 4 and the layout drawing of both are on `art-references`.

**What was learnt: words alone did not keep a long round thing lying flat.** All three guns failed the same way, with the same camera wording that held for the body, the shield and the bomb. For try 2 two
things changed at once: each gun got a flat layout drawing of our own ([draw_ac130u_guns.py](../draw_ac130u_guns.py)), and the wording said that every end is one straight line and no opening can be seen,
where try 1's had asked for "a dark open end". All three came out flat. How much each change helped is not known.

**The propeller (free)**: [derive_ac130u_propeller.py](../derive_ac130u_propeller.py) keeps the long blade on each side of the Spartan's picked propeller, drops the shorter ones, and straightens the two
that stay, since a C-130H's blades do not sweep back as the Spartan's do. Four blades with two of them level show as two from above.

**The 30 mm gun was nearly free, and is not**: the Spartan's unused second barrel (`c27j-gun-barrel-2.png`) was to be laid on her, after the owner's November question about that pair, "Maybe both of
these can be used?". Seen at full size beside her other guns it has the same slant, as the Spartan's shipped one does, so hers was drawn flat, as first planned. **The Spartan's stays as the owner picked it.**

## Her parts as cut (for the damage looks)

Cut from the pick by Segment Anything on the processor ([ac130u-parts.json](ac130u-parts.json)), three times: the first left ragged wing roots, holes in the rear body and half the fuel tanks out; the second small gaps; the third
covers all of her. Cockpit, forward, middle and rear body, tail, two wings (each with its own tank's two ends), four engines, two gear fairings. **The owner accepted them** (29 Dec 2026, by picking the one
picture on the Picks page's card `ac130u-parts-cut`). The export cuts the wavy joins straight, where wing meets body and body meets tail.

The tool changed with it: `scripts/art/name_parts.py` fills holes no other part claims, can give leftover patches to the nearest part (`"share_gaps"`), and takes 25 seconds for her in place of 269, by a faster filter that gave
the old one's answer on every pixel of five masks.

## Exported and staged

By [export_ac130u.py](../export_ac130u.py), free, on the processor, 29 Dec 2026. 66 pictures in the art tools' working folder, `ac130u-export/textures`, with their layout and record.

| What | How it came out |
| --- | --- |
| Body | 47.45 x 35.0 cells at 86 px a cell, on a canvas of **4,096 x 3,072 px** (sides in steps of 256 px, so the Waylith engine keeps it packed). Def: `drawSize` (47.6279, 35.7209) |
| Paint | One paint, all of her but the glass, the outlines and the black spinners. **0 visible flecks** by `paint_check.py`, which read her named parts as its parts map |
| Her starting colour | **Dark gunship grey, RGB (96, 103, 109)**: the owner's pick, 29 Dec 2026 ("Dark Gunship Grey", over the pale grey of the picture). By eye from US Federal Standard 595's 36118 [A]. Her Def's `color` in `gs-s2`; `colorTwo` paints nothing, so it repeats it |
| Propellers | Four, 4.84 cells across, still and turning, on hubs at 13.21 and 6.31 cells out |
| Damage | 13 parts and the cracked glass, each cut to its own marks |
| Guns | 25 mm, 40 mm, 105 mm and 30 mm, each a picture of its own, its root hidden by her side. The 30 mm stands where the 25 mm does, and replaces both it and the 40 mm (GS22, the owner's card `gs-ghostrider-guns`); the 105 mm stays |
| Heat shields, small bombs | One picture for the four shields, one for the eight bombs |
| Graphics memory | About **130 MiB** in all, 96 of it the body: worked out at one byte a pixel with zoom levels, not measured |

- **They ship when something draws them, not before** [A]: the game loads every picture in a mod's folder whether or not anything draws it. So `gs-s2` shipped 51 (body, masks, icon, propellers, damage), about 128 MiB worked out the same way, and
  the exporter leaves the rest out, by `WAITS_FOR`, which names the slice each waits for: the 30 mm gun and the small bombs `gs-s6`. The heat shields ship since `gs-s5` (Vehicles 0.203.0). **Take a line out of
  `WAITS_FOR` in the slice that draws it**, then run `export_ac130u.py --out` on the mod's textures folder again.
- **Agent's figures, for the owner to revise**: where each gun stands is in the table [above](#what-try-1-changes-in-the-plan); the whole guns are 2.0, 2.4, 2.7 and 2.2 m long (25, 40, 105 and 30 mm), the part inside her unseen (at 2.7 m the 105 mm shows its bright cylinder with two whole straps); a shield is
  0.95 m wide and shows 1.0 m behind the wing; a bomb shows 0.85 m ahead of it.
- **Seen and put right before the owner's look**: the inner two shields had landed behind the tail; the right inner engine's damage was nearly blank; and the previews showed pale dots along every outline in a dark paint, which was the
  preview's fault (it painted a pixel wholly or not at all), not the pictures'.
- **What the exporters share now lives once**, in [aircraft_art.py](../../../scripts/art/aircraft_art.py), taken out of the C-27J's. Hers was exported again to check it: her body, masks, icon, propellers and gun are the same to the pixel, and so are
  her 14 looks where they are laid, facing north and east.
- **The menus**: she is wider than long, as the Spartan is, so her Def takes `displayRotation` North and `uiIconScale` 0.75 (3,072 / 4,096), which shows all of her, wing tips too. That is the owner's answer for the Spartan
  (`c27j-menu-wings`, "Yes, all of her", 29 Dec 2026), whose card said hers would take the same.
- **A gun that turns** would need a square picture centred on its pivot, as the Spartan's gun kit has. These are fixed, as GS34 asks; whether hers turn is for slice `gs-s3`.

## Her icons (the local night run)

Eleven, four tries each, on this PC, at no cost (`ac130u-icons.json`), queued for the night of 29 to 30 Dec 2026 (the owner: "Queue them for tonight, yes, please"). Each comes up on the Picks page as it is finished.
**The queue waits while a game is open**, and ends at 09:00 on 30 Dec whatever is left.

| Icon | How far (30 Dec 2026, 02:45) | The agent's lean |
| --- | --- | --- |
| 25 mm gun | Four tries made, on the Picks page | **Try 4102**: five barrels in two bands, on its turntable. The other three: a sixth, longer barrel out of the wrong end (4101); fat tubes, like a rocket launcher (4103); the barrels splay outwards, and a second muzzle points the other way (4104). None drew the curved chute |
| 30 mm gun | One try made in the first wording, then the game was opened | None: the barrel stood upright on a cube with shells for one wall (4111), kept for `art-references`. Asked for again in new words, seeds 4112 to 4115 |
| The other nine | Not begun | |

**Three gun icons were reworded before they were made** (30 Dec 2026), and nothing is known yet of how much it helps:

- **The 30 mm** had failed as the paid guns first did: a long round thing asked for in words alone came out standing up. It now says "lying at an angle", as the 25 mm's did, with the barrel pointing down to the right. The 40 mm's
  wording had the same gap and was changed the same way.
- **The 105 mm's icon still asked for "one very thick short grey cannon barrel"**: it was written about two hours before the owner refused the picture of that gun as "more like a pirate cannon from the 1800s", and only the picture was
  reworded. It now asks for what the picked picture shows: an even pipe with parallel sides, three slots, a bright cylinder on top. **When the owner refuses a look, search every other request of the same thing for its words.**
- The Spartan's fire tank left both guns' references, a big round tank being a shape neither has; the Osprey's ramp gun, which lies at an angle, took its place.

**Her engine kit's icon was moved up to be the next one made**: it is the only one of the eleven with something in the game to go on today. **The heat shields' comes after it**: the Spartan's heat suppressors (slice `gp-s6`)
use the same picture, and were begun that night. The others ship with the slice that makes each work.

## Her ramp missile

One missile for the item and the flight ([the design](../../../docs/development/aircraft/vehicle-ac130u.md), GS25), two tries. **The owner picked try 1** by card, 30 Dec 2026; the agent's lean was try 2.
Cut by [export_munitions.py](../export_munitions.py), which cuts the small bomb too. The near-copy check flagged neither.

## Owed

- **Nothing: her eleven icons are all picked** (the owner, 30 Dec 2026). From the night: engine kit 4201, 30 mm gun 4114, heat shields 4194, television 4181. The other seven were refused, every try: "None of these look
  appropriate so we'll have to go with a paid option." From the paid model ([ac130u-icons-paid.json](ac130u-icons-paid.json)): 25 mm gun try 2, 40 mm gun try 2, 105 mm gun try 1, fire control try 2, wing stores try 1, ramp tubes try 2,
  strike radar try 1. The engine kit's is in use since D'thorga Vehicles 0.198.1 and the heat shields' serves the Spartan's heat suppressors; the rest ship ahead of the slices that use them (0.198.1 and 0.199.1).
