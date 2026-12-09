"""Draw the quiet switch's icon by script: a radar dish whose waves are struck through.

    python scripts/art/draw_emission_control_icon.py                  draw it to the art working folder
    python scripts/art/draw_emission_control_icon.py --ship FOLDER    write the shipped icon into FOLDER and its record beside the mirror

Why by script (agent's choice, 10 Dec 2026, for the owner to revise; docs/development/autonomous-aircraft.md, UA9): a button only, drawn
the same way as the systems schematic's and the intake separator's, with no graphics card, the same file every time. Shapes come from
icon_shapes.py.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

STEEL = (150, 156, 162)   # the dish and its stand
WAVE = (120, 196, 220)    # a muted sky blue: the waves it would send
STRIKE = (204, 72, 60)    # a muted red: the stroke through them

RECORD = """# EmissionControl

**Drawn by script, no image generator** (10 Dec 2026), by `scripts/art/draw_emission_control_icon.py`: the quiet switch on a vehicle that
carries a radar (UA9, emission control), a radar dish on its stand whose waves are struck through in red, drawn at eight times and shrunk to
128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the systems schematic's button. The look
follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No game or other author's art was used; running
the script again draws the same file.

- `EmissionControl.png`: SHA-256 `{sha}`
"""


def arc(d, box, start, end, fill, width):
    """An arc with its outline: drawn wide in the outline's colour, then the fill inside it."""
    s = shapes.SCALE
    outer = tuple(v * s for v in box)
    # PIL draws an arc's width inwards from its box: widen the box by half the outline, so the fill sits in the outline's middle.
    edge = 3 * s
    d.arc((outer[0] - edge, outer[1] - edge, outer[2] + edge, outer[3] + edge), start, end, fill=shapes.OUTLINE, width=width * s + 2 * edge)
    d.arc(outer, start, end, fill=shapes.shade(fill, 0), width=width * s)


def draw():
    big, d = shapes.canvas()
    # The stand and its foot.
    shapes.block(d, (30, 100, 70, 118), STEEL)
    shapes.pipe(d, [(50, 100), (50, 74)], STEEL, width=8)
    # The dish, a half disc facing up and right, and its feed.
    s = shapes.SCALE
    box = tuple(v * s for v in (14, 34, 78, 98))
    d.pieslice(box, 135, 315, fill=shapes.OUTLINE)
    inner = tuple(v * s for v in (20, 40, 72, 92))
    d.pieslice(inner, 135, 315, fill=shapes.shade(STEEL, 0))
    d.pieslice(inner, 180, 250, fill=shapes.shade(STEEL, 30))
    shapes.disc(d, (66, 52), 7, STEEL)
    # The waves it would send, up and to the right.
    for r in (20, 32, 44):
        arc(d, (66 - r, 52 - r, 66 + r, 52 + r), 285, 345, WAVE, 4)
    # Struck through, across every wave.
    shapes.pipe(d, [(76, 46), (116, 10)], STRIKE, width=5)
    return big


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icon into this folder, and its record beside the mirror')
    args = parser.parse_args(argv)
    shapes.ship(draw(), art_paths.work('emission-control-icon'), 'EmissionControl', art_paths, RECORD, args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
