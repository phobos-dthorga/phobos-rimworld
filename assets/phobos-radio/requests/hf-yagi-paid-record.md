# The Yagi beam's head, paid batch (30 Nov 2026)

The request is [hf-yagi-paid.json](hf-yagi-paid.json): the art for the HF station upgrades' slice F
([radio-hf-upgrades.md](../../../docs/development/archive/radio-hf-upgrades.md)), the third of the three pictures the owner's card of 30 Nov 2026
allowed ("Paid, 3 pictures"; the first two are [hf-antennas-paid-record.md](hf-antennas-paid-record.md)). OpenAI's image API,
gpt-image-2, medium quality; one reference, our own approved HF wire mast `hf-wire-mast-2`, for style only. No game or other author's art
was uploaded or used. The head is drawn straight from above, so the game turns it on top of the owner's picked lattice tower.

## Cost

| Run | Pictures | Spent |
| --- | --- | --- |
| The pilot, attempt 1 alone (dry run ceiling US$0.101, cap US$0.12) | 1 | US$0.067 |
| Attempt 2 (cap US$0.12) | 1 | US$0.067 |
| **In all** | 2 | **US$0.134** |

The three pictures of the owner's card cost US$0.390 across slices E and F (four for E, two for F).

## Review (by the agent, at native size, before the owner saw them)

- **hf-yagi-head-1 (the pilot)**: straight from above, no perspective; an aluminium boom with three elements, the longest (the reflector)
  at the left and the shortest (the director) at the right, so the beam points to the picture's right; two trap pods on each element; a
  bolted mounting plate with its coax, a little left of the middle element. Passed, so attempt 2 was paid for.
- **hf-yagi-head-2**: the same design, its plate nearer the boom's middle, its coax neater.
- **Cards** from the real export (`review_cards.py sprites`, after the background AI's masks on the processor): no loose specks on either.

## The owner's pick (30 Nov 2026, on D'thorga Companion's Picks page)

| Item | Picked | Not picked | The agent had leaned to |
| --- | --- | --- | --- |
| The Yagi's head | **Try 1** | Try 2 | Try 2 |

Shipped by `scripts/art/ship_picks.py` as the part `HfParts/HfYagiHead.png` (640 by 640, drawn 5 cells wide); its pivot, the mounting
plate, measured from the picture at (0.45, 0.505) of its width and height. Master on `art-masters` and the other try on `art-references`,
under `phobos-radio/hf-antennas/`.
