"""Draw the attack run buttons' icons by script: the gun line, break off, the run's choices and the map view switch.

    python scripts/art/draw_attack_run_icons.py                  draw them to the art working folder
    python scripts/art/draw_attack_run_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 23 Dec 2026, for the owner to revise; docs/development/aircraft-attack-runs.md, slice ar-s1): buttons only,
drawn the same way as the quiet switch's and the systems schematic's, with no graphics card, the same files every time. Shapes come from
icon_shapes.py.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

STEEL = (150, 156, 162)   # the aircraft
ROUND = (226, 170, 64)    # a muted amber: where rounds land
PATH = (120, 196, 220)    # a muted sky blue: the way she flies
STRIKE = (204, 72, 60)    # a muted red: stopped

RECORD = """# {name}

**Drawn by script, no image generator** (23 Dec 2026), by `scripts/art/draw_attack_run_icons.py`: {what}, drawn at eight times and shrunk
to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the other flight buttons drawn so
(the quiet switch, the systems schematic). The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded
corners). No game or other author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""

WHAT = {
    'GunLine': "an attack run's button for a gun line (AR1, AR19), an aircraft seen from above at the lower left with a row of three amber "
               "shell strikes walking away from its nose",
    'BreakOff': "the Break off button of an attack run (AR12), the row of shell strikes struck through in red and the aircraft's path "
                "turning away from it",
    'RunSettings': "the button for an attack run's choices (AR11, AR19), a short dense row of shell strikes above a long thin one, and "
                   "an arrow coming round again",
    'RunLines': "the map view switch that shows attack runs under way (AR5), a run's line with the bar where the guns open and the "
                "cells its rounds land on",
}


def aircraft(d, nose, size=1.0):
    """An aircraft seen from above, pointing up and right, its nose at <nose>: a body, swept wings and a tail."""
    nx, ny = nose

    def p(along, aside):
        # along: back from the nose down the body; aside: to its right. The body runs down and left at 45 degrees.
        k = 0.7071 * size
        return (nx - along * k + aside * k, ny + along * k + aside * k)

    shapes.pipe(d, [p(44, -26), p(22, 0), p(44, 26)], STEEL, width=int(9 * size))     # the wings
    shapes.pipe(d, [p(62, -11), p(56, 0), p(62, 11)], STEEL, width=int(6 * size))     # the tail
    shapes.pipe(d, [p(6, 0), p(60, 0)], STEEL, width=int(12 * size))                  # the body


def strikes(d, points, radius=9):
    for point in points:
        shapes.disc(d, point, radius, ROUND)


def gun_line():
    big, d = shapes.canvas()
    strikes(d, [(76, 52), (94, 34), (112, 16)])
    aircraft(d, (66, 62), size=0.85)
    return big


def break_off():
    big, d = shapes.canvas()
    strikes(d, [(78, 50), (94, 34), (110, 18)])
    shapes.pipe(d, [(70, 20), (118, 62)], STRIKE, width=6)
    # Her path: in from the lower left, then turning away to the upper left.
    shapes.pipe(d, [(14, 114), (44, 84), (44, 44), (30, 26)], PATH, width=7)
    shapes.arrowhead(d, (22, 14), (-8, -12), 16, PATH)
    return big


def run_settings():
    big, d = shapes.canvas()
    strikes(d, [(18, 26), (38, 26), (58, 26), (78, 26)], radius=9)           # short and dense
    strikes(d, [(18, 62), (58, 62), (98, 62)], radius=9)                      # long and thin
    # Round again: a turn back on itself.
    shapes.pipe(d, [(22, 106), (92, 106), (106, 96), (106, 94)], PATH, width=7)
    shapes.arrowhead(d, (106, 78), (0, -1), 16, PATH)
    return big


def run_lines():
    big, d = shapes.canvas()
    # The cells the rounds land on, along the line.
    for x, y in ((62, 38), (82, 18)):
        shapes.block(d, (x, y, x + 26, y + 26), ROUND)
    # The line she flies, and the bar across it where the guns open.
    shapes.pipe(d, [(12, 116), (58, 70)], PATH, width=7)
    shapes.pipe(d, [(30, 62), (66, 98)], PATH, width=7)
    return big


ICONS = {'GunLine': gun_line, 'BreakOff': break_off, 'RunSettings': run_settings, 'RunLines': run_lines}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, draw in ICONS.items():
        record = RECORD.format(name=name, what=WHAT[name])
        shapes.ship(draw(), art_paths.work('attack-run-icons'), name, art_paths, record, args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
