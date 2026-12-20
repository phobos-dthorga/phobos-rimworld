"""Draw the buttons for lying at anchor off a coast by script: an anchor going down on its chain, and an anchor coming up.

    python scripts/art/draw_anchor_icons.py                  draw them to the art working folder
    python scripts/art/draw_anchor_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 20 Dec 2026, for the owner to revise; docs/development/strategic-submarine-hull.md, SB11): buttons only, drawn
the same way as the sea rescue buttons, with no graphics card, the same files every time. Shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

IRON = (120, 128, 136)     # a dark painted iron anchor
CHAIN = (168, 172, 176)    # galvanised chain
SEA = (84, 128, 160)       # a muted sea blue, as the sea rescue buttons'
ARROW = (236, 234, 228)    # a white arrow, as the game's own

RECORD = """# {name}

**Drawn by script, no image generator** (20 Dec 2026), by `scripts/art/draw_anchor_icons.py`: {what} (the strategic submarine's SB11, lying at
anchor off a coast), drawn at eight times and shrunk to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to
revise, to match the sea rescue buttons. The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No
game or other author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""


def sea(d, y):
    """A line of sea across the button."""
    shapes.pipe(d, [(x, y + 4 * math.sin(x / 8.0)) for x in range(10, 119, 4)], SEA, width=5)


def chain(d, x, top, bottom):
    """A run of chain links down from the top, alternately seen flat and edge on."""
    y, flat = top, True
    while y < bottom:
        if flat:
            shapes.disc(d, (x, y + 5), 6, CHAIN, lit=False)
        else:
            shapes.pipe(d, [(x, y), (x, y + 10)], CHAIN, width=3)
        y += 10
        flat = not flat


def anchor(d, cx, top):
    """A plain admiralty anchor: a ring at the top, a stock across, a shank down and two curved arms with flukes."""
    shank_bottom = top + 52
    shapes.disc(d, (cx, top), 7, IRON, lit=False)
    shapes.pipe(d, [(cx - 20, top + 12), (cx + 20, top + 12)], IRON, width=6)
    shapes.pipe(d, [(cx, top + 6), (cx, shank_bottom)], IRON, width=7)
    arc = [(cx + 30 * math.sin(math.radians(a)), shank_bottom - 24 + 24 * math.cos(math.radians(a))) for a in range(-80, 81, 10)]
    shapes.pipe(d, arc, IRON, width=7)
    for side in (-1, 1):
        end = arc[0] if side < 0 else arc[-1]
        shapes.arrowhead(d, (end[0] + side * 2, end[1] - 12), (0, -1), 11, IRON)


def let_go():
    """An anchor down below the sea, its chain running from above the water: lying at anchor."""
    big, d = shapes.canvas()
    sea(d, 26)
    chain(d, 64, 8, 50)
    anchor(d, 64, 54)
    return big


def weigh():
    """An anchor rising, with a white arrow up beside its chain: weighing anchor."""
    big, d = shapes.canvas()
    sea(d, 96)
    chain(d, 54, 4, 28)
    anchor(d, 54, 30)
    shapes.pipe(d, [(104, 104), (104, 40)], ARROW, width=6)
    shapes.arrowhead(d, (104, 18), (0, -1), 18, ARROW)
    return big


PICTURES = {"LieAtAnchor": (let_go, "the Lie at anchor button, an iron anchor below a line of sea on a chain running down from above it"),
            "WeighAnchor": (weigh, "the Weigh anchor button, an iron anchor on its chain above a line of sea, with a white arrow pointing up")}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, (draw, what) in PICTURES.items():
        shapes.ship(draw(), art_paths.work('anchor-icons'), name, art_paths, RECORD.format(name=name, what=what), args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
