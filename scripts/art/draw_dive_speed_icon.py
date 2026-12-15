"""Draw the submarine speed button's icon by script: a round brass dial with ticks and a pointer, like a ship's engine-order telegraph.

    python scripts/art/draw_dive_speed_icon.py                  draw it to the art working folder
    python scripts/art/draw_dive_speed_icon.py --ship FOLDER    write the shipped icon into FOLDER and its record beside the mirror

Why by script (agent's choice, 16 Dec 2026, for the owner to revise; docs/development/submarine-finding-and-depth.md, SF5's slider): a
button only, drawn the same way as the quiet switch's and the systems schematic's, with no graphics card, the same file every time. Shapes
come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

BRASS = (196, 160, 82)    # the dial's rim
FACE = (226, 222, 204)    # a pale cream face
TICK = (60, 60, 64)       # the marks round the face
SLOW = (120, 196, 220)    # a muted sky blue: the slow end of the scale
FAST = (204, 72, 60)      # a muted red: the fast end
POINTER = (40, 40, 44)    # the pointer

RECORD = """# DiveSpeed

**Drawn by script, no image generator** (16 Dec 2026), by `scripts/art/draw_dive_speed_icon.py`: the submarine speed button (SF5's slider), a
round brass dial with a cream face, a scale from blue at the slow end to red at the fast end, ticks round it and a dark pointer a little
past the middle, like a ship's engine-order telegraph, drawn at eight times and shrunk to 128 x 128 px with Lanczos. Drawn by script as the
agent's choice, for the owner to revise, to match the quiet switch's button. The look follows vanilla's icons (thick near-black outline,
flat two-tone shading, rounded corners). No game or other author's art was used; running the script again draws the same file.

- `DiveSpeed.png`: SHA-256 `{sha}`
"""

CENTRE = (64, 70)
RIM = 56
FACE_R = 44


def at(angle_deg, radius):
    """A point on the dial, in shipped pixels: 0 degrees points right, angles grow clockwise as PIL draws them."""
    a = math.radians(angle_deg)
    return CENTRE[0] + radius * math.cos(a), CENTRE[1] + radius * math.sin(a)


def draw():
    big, d = shapes.canvas()
    s = shapes.SCALE
    shapes.disc(d, CENTRE, RIM, BRASS)
    cx, cy = CENTRE[0] * s, CENTRE[1] * s
    # The face, inside its own thin outline.
    r = (FACE_R + 2) * s
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=shapes.OUTLINE)
    r = FACE_R * s
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=shapes.shade(FACE, 0))
    # The scale: an arc across the top, blue at the slow end (left), red at the fast end (right).
    band = (cx - 36 * s, cy - 36 * s, cx + 36 * s, cy + 36 * s)
    d.arc(band, 160, 270, fill=shapes.shade(SLOW, 0), width=8 * s)
    d.arc(band, 270, 380, fill=shapes.shade(FAST, 0), width=8 * s)
    # Ticks round the scale.
    for step in range(7):
        angle = 160 + step * (220 / 6)
        inner, outer = at(angle, 26), at(angle, 38)
        d.line([(inner[0] * s, inner[1] * s), (outer[0] * s, outer[1] * s)], fill=shapes.shade(TICK, 0), width=3 * s)
    # The pointer, a little past the middle, with its hub.
    tip = at(300, 34)
    shapes.pipe(d, [CENTRE, (tip[0], tip[1])], POINTER, width=5)
    shapes.disc(d, CENTRE, 9, BRASS)
    return big


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icon into this folder, and its record beside the mirror')
    args = parser.parse_args(argv)
    shapes.ship(draw(), art_paths.work('dive-speed-icon'), 'DiveSpeed', art_paths, RECORD, args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
