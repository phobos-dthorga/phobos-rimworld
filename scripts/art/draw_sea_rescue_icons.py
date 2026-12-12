"""Draw the buttons for a coaster in trouble at sea by script: a lifebuoy for taking off her crew, and two hulls on a towline for taking her in tow.

    python scripts/art/draw_sea_rescue_icons.py                  draw them to the art working folder
    python scripts/art/draw_sea_rescue_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 13 Dec 2026, for the owner to revise; docs/development/living-region.md, LR46): buttons only, drawn the same way
as the Scout order's and the quiet switch's, with no graphics card, the same files every time. Shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

BUOY_RED = (206, 70, 58)   # a muted signal red: the lifebuoy's quarters
BUOY_WHITE = (236, 234, 228)
ROPE = (214, 184, 120)     # a hemp line
HULL = (150, 156, 162)     # a steel hull
HOUSE = (220, 222, 224)    # a white wheelhouse
SEA = (84, 128, 160)       # a muted sea blue

RECORD = """# {name}

**Drawn by script, no image generator** (13 Dec 2026), by `scripts/art/draw_sea_rescue_icons.py`: {what} (living region LR46, a coaster in
trouble at sea), drawn at eight times and shrunk to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to
match the Scout order's button. The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No game or
other author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""


def sea(d, y):
    """A line of sea across the foot of the button."""
    shapes.pipe(d, [(x, y + 4 * math.sin(x / 8.0)) for x in range(10, 119, 4)], SEA, width=5)


def lifebuoy():
    """A ring buoy in four quarters, red and white, with a line round it, riding on the sea."""
    big, d = shapes.canvas()
    s = shapes.SCALE
    cx, cy, outer, inner = 64, 56, 40, 20
    d.ellipse(((cx - outer - 5) * s, (cy - outer - 5) * s, (cx + outer + 5) * s, (cy + outer + 5) * s), fill=shapes.OUTLINE)
    for i, colour in enumerate((BUOY_RED, BUOY_WHITE, BUOY_RED, BUOY_WHITE)):
        d.pieslice(((cx - outer) * s, (cy - outer) * s, (cx + outer) * s, (cy + outer) * s), i * 90 - 45, i * 90 + 45, fill=shapes.shade(colour, 0))
    d.ellipse(((cx - inner - 5) * s, (cy - inner - 5) * s, (cx + inner + 5) * s, (cy + inner + 5) * s), fill=shapes.OUTLINE)
    d.ellipse(((cx - inner) * s, (cy - inner) * s, (cx + inner) * s, (cy + inner) * s), fill=(0, 0, 0, 0))
    # The grab line, looped between the quarters.
    for degrees in (45, 135, 225, 315):
        a = math.radians(degrees)
        x, y = cx + (outer + 2) * math.cos(a), cy + (outer + 2) * math.sin(a)
        shapes.disc(d, (x, y), 6, ROPE, lit=False)
    sea(d, 108)
    return big


def polygon(d, points, fill):
    """A flat shape with the game's thick dark outline."""
    s = shapes.SCALE
    big = [(x * s, y * s) for x, y in points]
    d.polygon(big, fill=shapes.shade(fill, 0), outline=shapes.OUTLINE, width=shapes.OUTLINE_PX * s)


def hull(d, x, y, length):
    """A small coaster seen from the side, bow to the right: a hull with a raised, raked bow and a wheelhouse aft."""
    polygon(d, [(x + 4, y + 22), (x + length - 10, y + 22), (x + length + 6, y - 4), (x + length - 4, y - 4), (x + length - 12, y + 2),
                (x, y + 2)], HULL)
    polygon(d, [(x + 4, y + 2), (x + 4, y - 18), (x + 4 + length * 0.4, y - 18), (x + 4 + length * 0.4, y + 2)], HOUSE)
    polygon(d, [(x + 9, y - 12), (x + 9, y - 6), (x + 4 + length * 0.4 - 5, y - 6), (x + 4 + length * 0.4 - 5, y - 12)], SEA)


def tow():
    """Two hulls, the one ahead towing the one astern on a line that sags between them."""
    big, d = shapes.canvas()
    # The line first, from the stern ahead to the bow astern, sagging towards the sea, so both hulls lie over its ends.
    line = [(48 + 2.6 * t, 86 - 10 * t / 10 + 7 * math.sin(math.pi * t / 10)) for t in range(0, 11)]
    shapes.pipe(d, line, ROPE, width=4)
    hull(d, 72, 62, 40)
    hull(d, 6, 72, 40)
    sea(d, 104)
    return big


PICTURES = {"TakeOffCrew": (lifebuoy, "the Take off her crew button, a red and white lifebuoy riding on the sea"),
            "TakeInTow": (tow, "the Take her in tow button, two small hulls on a sea, the one ahead towing the one astern on a sagging line")}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, (draw, what) in PICTURES.items():
        shapes.ship(draw(), art_paths.work('sea-rescue-icons'), name, art_paths, RECORD.format(name=name, what=what), args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
