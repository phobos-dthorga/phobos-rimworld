"""Draw the scout order's icon by script: a search ring with an aircraft on it, and two bearings crossing on what it found.

    python scripts/art/draw_scout_icon.py                  draw it to the art working folder
    python scripts/art/draw_scout_icon.py --ship FOLDER    write the shipped icon into FOLDER and its record beside the mirror

Why by script (agent's choice, 10 Dec 2026, for the owner to revise; docs/development/autonomous-aircraft.md, UA15): a button only, drawn
the same way as the quiet switch's and the systems schematic's, with no graphics card, the same file every time. Shapes come from
icon_shapes.py.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

RING = (120, 196, 220)    # a muted sky blue: the search ring
CRAFT = (150, 156, 162)   # the aircraft, steel
BEARING = (226, 182, 80)  # a muted amber: the two bearings
FOUND = (204, 72, 60)     # a muted red: the site they fix

RECORD = """# Scout

**Drawn by script, no image generator** (10 Dec 2026), by `scripts/art/draw_scout_icon.py`: the Scout order on an aircraft in flight
(UA15, scouting the world map), a dashed search ring with a small aircraft on it and two amber bearings crossing on a red site, drawn at
eight times and shrunk to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the quiet
switch's button. The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No game or other
author's art was used; running the script again draws the same file.

- `Scout.png`: SHA-256 `{sha}`
"""

CENTRE = (60, 66)
RADIUS = 44


def on_ring(degrees):
    a = math.radians(degrees)
    return (CENTRE[0] + RADIUS * math.cos(a), CENTRE[1] + RADIUS * math.sin(a))


def draw():
    big, d = shapes.canvas()
    s = shapes.SCALE
    # The ring, in dashes: the outline under each dash, then its fill.
    for start in range(0, 360, 30):
        box = tuple(v * s for v in (CENTRE[0] - RADIUS, CENTRE[1] - RADIUS, CENTRE[0] + RADIUS, CENTRE[1] + RADIUS))
        edge = 3 * s
        d.arc((box[0] - edge, box[1] - edge, box[2] + edge, box[3] + edge), start, start + 18, fill=shapes.OUTLINE, width=4 * s + 2 * edge)
        d.arc(box, start, start + 18, fill=shapes.shade(RING, 0), width=4 * s)
    # Two bearings, taken from two places on the ring, crossing on the site.
    site = (74, 54)
    for degrees in (200, 120):
        shapes.pipe(d, [on_ring(degrees), site], BEARING, width=4)
    shapes.disc(d, site, 9, FOUND)
    # The aircraft on the ring, heading round it: a body and swept wings.
    x, y = on_ring(300)
    shapes.pipe(d, [(x - 12, y + 6), (x + 12, y - 6)], CRAFT, width=7)
    shapes.pipe(d, [(x - 2, y + 1), (x - 10, y - 12)], CRAFT, width=6)
    shapes.pipe(d, [(x - 2, y + 1), (x + 6, y + 13)], CRAFT, width=6)
    return big


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icon into this folder, and its record beside the mirror')
    args = parser.parse_args(argv)
    shapes.ship(draw(), art_paths.work('scout-icon'), 'Scout', art_paths, RECORD, args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
