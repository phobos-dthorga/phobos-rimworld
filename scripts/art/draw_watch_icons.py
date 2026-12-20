"""Draw the watch bill's two icons by script: Fill the watches (a clock in three sections) and Name a captain (a peaked cap).

    python scripts/art/draw_watch_icons.py                  draw them to the art working folder
    python scripts/art/draw_watch_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 20 Dec 2026, for the owner to revise; docs/development/strategic-submarine-people.md, slice sub-pe-s2):
buttons only, drawn the same way as the quiet switch's and the systems schematic's, with no graphics card, the same files every time.
Shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

FACE = (226, 220, 200)    # the clock's face, a warm off-white
TEAL = (46, 110, 104)     # the watch hour's colour on the Schedule tab
STEEL = (150, 156, 162)   # the hands
NAVY = (44, 58, 96)       # the cap's crown
GOLD = (214, 172, 64)     # the badge and the peak's braid
PEAK = (36, 36, 40)       # the peak

RECORD = """# {name}

**Drawn by script, no image generator** (20 Dec 2026), by `scripts/art/draw_watch_icons.py`: {what}, drawn at eight times and shrunk
to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the quiet switch's button. The look
follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No game or other author's art was used;
running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""


def fill_watches():
    """A clock face cut into three watch sections, one of them in the watch hour's teal, with its hands."""
    big, d = shapes.canvas()
    s = shapes.SCALE
    shapes.disc(d, (64, 64), 54, FACE)
    inner = tuple(v * s for v in (16, 16, 112, 112))
    d.pieslice(inner, -90, 30, fill=shapes.shade(TEAL, 0))
    d.pieslice(inner, -90, -40, fill=shapes.shade(TEAL, 30))
    # The section lines, every eight hours.
    for end in ((64, 12), (109, 90), (19, 90)):
        shapes.pipe(d, [(64, 64), end], shapes.OUTLINE[:3], width=3)
    shapes.pipe(d, [(64, 64), (64, 30)], STEEL, width=6)
    shapes.pipe(d, [(64, 64), (88, 76)], STEEL, width=6)
    shapes.disc(d, (64, 64), 7, STEEL)
    return big


def captain():
    """A peaked officer's cap: a navy crown, a gold badge, a black peak with gold braid."""
    big, d = shapes.canvas()
    s = shapes.SCALE
    crown = tuple(v * s for v in (10, 22, 118, 86))
    d.ellipse(tuple(v - 3 * s if i < 2 else v + 3 * s for i, v in enumerate(crown)), fill=shapes.OUTLINE)
    d.ellipse(crown, fill=shapes.shade(NAVY, 0))
    d.ellipse(tuple(v * s for v in (18, 26, 90, 60)), fill=shapes.shade(NAVY, 30))
    shapes.block(d, (16, 60, 112, 90), NAVY)
    shapes.pipe(d, [(20, 76), (108, 76)], GOLD, width=4)
    shapes.disc(d, (64, 52), 12, GOLD)
    peak = [(v[0] * s, v[1] * s) for v in ((20, 84), (108, 84), (96, 108), (32, 108))]
    d.polygon([(x, y) for x, y in peak], fill=shapes.OUTLINE)
    inner = [(v[0] * s, v[1] * s) for v in ((27, 88), (101, 88), (92, 103), (36, 103))]
    d.polygon(inner, fill=shapes.shade(PEAK, 0))
    shapes.pipe(d, [(34, 92), (94, 92)], GOLD, width=3)
    return big


ICONS = (
    ('FillWatches', fill_watches, 'the Fill the watches button on a strategic submarine (slice sub-pe-s2), a clock face in three '
     'eight-hour sections, one in the watch hour\'s teal, with its hands'),
    ('Captain', captain, 'the Name a captain button on a strategic submarine (slice sub-pe-s2), a navy peaked cap with a gold badge '
     'and a black peak with gold braid'),
)


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, draw, what in ICONS:
        shapes.ship(draw(), art_paths.work('watch-icons'), name, art_paths, RECORD.format(name=name, what=what), args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
