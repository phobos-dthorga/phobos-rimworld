"""Draw the afterburner's two buttons by script: its switch, and a dash between tiles.

    python scripts/art/draw_afterburner_icons.py                  draw them to the art working folder
    python scripts/art/draw_afterburner_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 28 Dec 2026, for the owner to revise; docs/development/vehicle-f35b.md, JT10): buttons only, drawn as the attack
run's are, with no graphics card, the same files every time. Shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

STEEL = (150, 156, 162)   # the engine and the aircraft
FLAME = (226, 128, 48)    # a muted orange: the flame's outside
CORE = (244, 206, 112)    # a pale amber: its middle
PATH = (120, 196, 220)    # a muted sky blue: speed

RECORD = """# {name}

**Drawn by script, no image generator** (28 Dec 2026), by `scripts/art/draw_afterburner_icons.py`: {what}, drawn at eight times and shrunk
to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the other flight buttons drawn so
(the attack run's). The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No game or other
author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""

WHAT = {
    'Afterburner': "the switch for an aircraft's afterburner (JT10), a steel engine nozzle seen from the side at the left with a long flame, "
                   "orange outside and pale amber within, streaming out of it to the right",
    'Dash': "the button for a dash between tiles (JT10), a swept-wing aircraft seen from above flying to the right with a flame behind it and "
            "two streaks of speed beside it",
}


def flame(d, points, fill):
    """A filled flame with its outline, its outline drawn first as a wide line round it."""
    s = shapes.SCALE
    scaled = [(x * s, y * s) for x, y in points]
    d.line(scaled + scaled[:2], fill=shapes.OUTLINE, width=2 * shapes.OUTLINE_PX * s, joint='curve')
    for x, y in scaled:
        r = shapes.OUTLINE_PX * s
        d.ellipse((x - r, y - r, x + r, y + r), fill=shapes.OUTLINE)
    d.polygon(scaled, fill=shapes.shade(fill, 0))


def inner(d, points, fill):
    s = shapes.SCALE
    d.polygon([(x * s, y * s) for x, y in points], fill=shapes.shade(fill, 0))


def afterburner():
    big, d = shapes.canvas()
    flame(d, [(50, 44), (72, 36), (94, 46), (120, 64), (94, 82), (72, 92), (50, 84)], FLAME)
    inner(d, [(50, 54), (72, 50), (100, 64), (72, 78), (50, 74)], CORE)
    shapes.block(d, (8, 28, 42, 100), STEEL)     # the engine's casing
    shapes.block(d, (34, 36, 58, 92), (112, 118, 126))    # the nozzle
    return big


def dash():
    big, d = shapes.canvas()
    shapes.pipe(d, [(12, 28), (44, 28)], PATH, width=7)
    shapes.pipe(d, [(12, 100), (44, 100)], PATH, width=7)
    flame(d, [(40, 54), (22, 57), (8, 64), (22, 71), (40, 74)], FLAME)
    shapes.pipe(d, [(56, 26), (84, 64), (56, 102)], STEEL, width=12)     # the wings
    shapes.pipe(d, [(36, 46), (48, 64), (36, 82)], STEEL, width=8)       # the tail
    shapes.pipe(d, [(46, 64), (114, 64)], STEEL, width=15)               # the body
    return big


ICONS = {'Afterburner': afterburner, 'Dash': dash}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, draw in ICONS.items():
        record = RECORD.format(name=name, what=WHAT[name])
        shapes.ship(draw(), art_paths.work('afterburner-icons'), name, art_paths, record, args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
