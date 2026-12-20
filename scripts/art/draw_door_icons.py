"""Draw the button for a submarine's watertight doors by script: a ship's round-cornered door with its clamping wheel, water at its foot.

    python scripts/art/draw_door_icons.py                  draw it to the art working folder
    python scripts/art/draw_door_icons.py --ship FOLDER    write the shipped icon into FOLDER and its record beside the mirror

Why by script (agent's choice, 20 Dec 2026, for the owner to revise; docs/development/submarine-finding-and-depth.md, SF20): a button only,
drawn the same way as the anchor and sea rescue buttons, with no graphics card, the same file every time. Shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

STEEL = (132, 140, 148)    # a grey painted steel door
FRAME = (96, 102, 110)     # its darker frame
WHEEL = (196, 64, 52)      # a red clamping wheel, as such wheels are often painted
SEA = (84, 128, 160)       # a muted sea blue, as the anchor buttons'

RECORD = """# {name}

**Drawn by script, no image generator** (20 Dec 2026), by `scripts/art/draw_door_icons.py`: {what} (the strategic submarine's SF20, her
watertight doors), drawn at eight times and shrunk to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise,
to match the anchor and sea rescue buttons. The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners).
No game or other author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""


def doors():
    """A watertight door in its frame, its red wheel in the middle, a line of sea water across its foot."""
    big, d = shapes.canvas()
    shapes.block(d, (24, 10, 104, 118), FRAME)
    shapes.block(d, (34, 20, 94, 108), STEEL)
    centre, radius = (64, 62), 18
    rim = [(centre[0] + radius * math.cos(math.radians(a)), centre[1] + radius * math.sin(math.radians(a))) for a in range(0, 361, 15)]
    shapes.pipe(d, rim, WHEEL, width=6)
    for a in (0, 60, 120):
        dx, dy = radius * math.cos(math.radians(a)), radius * math.sin(math.radians(a))
        shapes.pipe(d, [(centre[0] - dx, centre[1] - dy), (centre[0] + dx, centre[1] + dy)], WHEEL, width=4)
    shapes.disc(d, centre, 5, WHEEL, lit=False)
    shapes.pipe(d, [(x, 104 + 3 * math.sin(x / 7.0)) for x in range(8, 121, 4)], SEA, width=6)
    return big


PICTURES = {"WatertightDoors": (doors, "the Watertight doors button, a grey steel ship's door in its frame with a red clamping wheel, sea water at its foot")}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icon into this folder, and its record beside the mirror')
    args = parser.parse_args(argv)
    for name, (draw, what) in PICTURES.items():
        shapes.ship(draw(), art_paths.work('door-icons'), name, art_paths, RECORD.format(name=name, what=what), args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
