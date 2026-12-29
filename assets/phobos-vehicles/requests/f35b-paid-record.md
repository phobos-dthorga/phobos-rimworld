# The F-35B Lightning II's pictures: the plan and her body (30 Dec 2026)

**Status (30 Dec 2026):** two tries of her bare body are made, measured and exported. **The owner picked try 2** (card `f35b-body`, 30 Dec 2026). Nothing of hers is
in the game yet: she waits for her engine sounds (card `f35-sound-first`).

**Spent so far: US$0.60 of the owner's US$5.00 cap** (card `f35-picture-cap`, 28 Dec 2026: "Up to US$5: her body and doors first"). Piece `f35-s10.1` of [her design](../../../docs/development/aircraft/vehicle-f35b.md).
Request: [f35b-paid.json](f35b-paid.json). Made under [the paid rules](../../../docs/development/art-and-sound/paid-image-generation-rules.md#running-the-fal-engine).

## What was spent

Costs are the engine's table ceilings (US$0.30 at 4K, US$0.15 at 2K). **Add a row for every paid run.**

| Date | What | Tries | At most | Running total |
| --- | --- | --- | --- | --- |
| 30 Dec 2026 | Body, tries 1 and 2 (4K) | 2 | US$0.60 | **US$0.60** |

## The two tries

Both follow the plan ([draw_f35b_plan.py](../draw_f35b_plan.py), our own drawing from published dimensions) so closely that one export fits either: the same scale both ways, the same centre line and
nose, and halves that mirror each other to within 0.3%. The near-copy check flagged nothing, against 312 pictures. Neither has a word, a mark or a weapon on it.

| Try | What it looks like |
| --- | --- |
| 1 | Plainer. Zigzag seams on the panels, and a soft dark smudge behind each air intake |
| **2 (the owner's pick)** | Cleaner air intakes, a better canopy, nozzle petals that read as metal, and more small panels |

## Exported and staged

Both are exported by [export_f35b.py](../export_f35b.py) (`--try 1` or `--try 2`), 37 pictures each: three facings, paint masks, a 64 px icon, nine damage looks and the cracked canopy. Free, by script.

| Figure | Value |
| --- | --- |
| Pixels a cell | 120, as the C-27J: the canvas is 1,792 x 2,304 |
| `drawSize` | 14.9333 x 19.2 cells, for an aeroplane of 12.6 x 18.3 |
| Loose specks of paint | 0 on both |
| Her colour | (142, 146, 150), her greys (card `f35-colours`): looked at on both |

- **Her canopy is gold, so the cracked-glass tool learned to find gold glass.** It looked for blue.
- **The plan's 128 px a cell became 120**, so that the canvas falls on whole blocks of 256 px.

## The rest of the plan

| Picture | How | Tries | At most | Waits for |
| --- | --- | --- | --- | --- |
| Weapon bay doors open, both sides | Paid: an edit of the picked body, cut out as a piece laid on her | 2 | US$0.60 | nothing: she is picked |
| The lift fan's door and the small doors open | The same | 2 | US$0.60 | nothing: she is picked |
| The nozzle turned down | The same | 2 | US$0.60 | nothing: she is picked |
| The canopy open; the probe out; the reflector mounts | The same | 2 each | US$1.80 | nothing; the probe for slice `f35-s11` |
| **Her body and doors together** | | | **US$4.20 of US$5.00** | |
| Pylon, missile rail, gun pod, Mk 82, GBU-12, GBU-32, GBU-31 | Paid, 2K, each drawn alone on white, nose up | 2 each | US$2.10 | Nothing: **up to US$2.50 for the seven**, a cap of their own beside the US$5 [O, card `f35-weapon-pictures`, 30 Dec 2026] |
| Three bomb cases, two guidance kits | Free: the pictures D'thorga Patches already has, under new names | | | |
| Icons | Local, in the night queue | | | what each stands for |

**One picture serves each store twice**: as it lies on the ground and, drawn at its real length, as it hangs and falls. So a weapon is drawn nose up on a square canvas, filling its height.
Her bays' open doors are beneath her and are drawn only where they stick out past the body.

**Vehicle lights, damage and paint** follow [the art rules](../../AGENTS.md); the full-size tries go to the art branches with the pick.
