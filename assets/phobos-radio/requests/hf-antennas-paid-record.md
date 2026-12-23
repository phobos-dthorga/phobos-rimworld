# HF antennas, paid batch: the trap vertical and the long wire's tuner (30 Nov 2026)

The request is [hf-antennas-paid.json](hf-antennas-paid.json): the art for the HF station upgrades' slice E
([radio-hf-upgrades.md](../../../docs/development/archive/radio-hf-upgrades.md)), the owner's card of 30 Nov 2026 ("Paid, 3 pictures"; the
third, the Yagi's head, belongs to slice F). OpenAI's image API, gpt-image-2, medium quality; every reference our own approved art
(the VHF mast `Mast.png` and the owner's picked HF wire mast `hf-wire-mast-2`), for style only. No game or other author's art was
uploaded or used.

## Cost

| Run | Pictures | Spent |
| --- | --- | --- |
| The pilot, `hf-vertical` attempt 1 alone (dry run ceiling US$0.149, cap US$0.15) | 1 | US$0.061 |
| `hf-vertical` attempt 2 and `hf-autotuner` attempts 1 and 2 (dry run ceiling US$0.35, cap US$0.36) | 3 | US$0.195 |
| **In all** | 4 | **US$0.256** |

## Review (by the agent, at native size, before the owner saw them)

- **hf-vertical-1 (the pilot)**: the camera right (foot at the bottom, the tube foreshortened up the canvas, as the game draws masts);
  the tube in tapering sections with two copper trap coils on white formers; a concrete footing with its coax; eight copper radials to
  ground stakes; plain white ground, no text. One small fault: the coax runs beside the front radial. Passed, so the rest was paid for.
- **hf-vertical-2**: the same design, a bolted base plate, the coax clear of the radials.
- **hf-autotuner-1 and 2**: a grey sealed box on a steel post over a concrete footing, a white feed-through insulator with a copper
  stub on top, coax and a green earth wire down to a copper ground rod. Try 2 with a screwed lid and the rod standing clearer.
- **Cards** drawn from the real export (`review_cards.py sprites`, after the background AI's masks on the processor): 1 loose speck on
  vertical 1 (cleared by the export), none on the others. At actual size the radials go faint, true to buried radials.

## The owner's picks (30 Nov 2026, on D'thorga Companion's Picks page)

| Item | Picked | Not picked | The agent had leaned to |
| --- | --- | --- | --- |
| Trap vertical | **Try 1** | Try 2 | Try 2 |
| The long wire's tuner | **Try 2** | Try 1 | Try 2 |

Shipped: `HfVertical.png` by `scripts/art/ship_picks.py` (384 by 576, drawn (2.4, 3.6)); the tuner as the part
`HfParts/HfAutoTuner.png` and the long wire's placement pictures `HfLongWire_*.png` by `assets/phobos-radio/compose_dipoles.py --mast 2
--parts 2 --tuner 2`. Masters on `art-masters` and the unpicked tries on `art-references`, under `phobos-radio/hf-antennas/`.
