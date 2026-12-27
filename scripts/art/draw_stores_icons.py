"""Draw the buttons of an aircraft's stores by script: the load screen's, and dropping what hangs outside.

    python scripts/art/draw_stores_icons.py                  draw them to the art working folder
    python scripts/art/draw_stores_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 28 Dec 2026, for the owner to revise; docs/development/vehicle-f35b-stores.md, slice f35-s3.2): buttons only,
drawn as the attack runs' own are, with no graphics card, the same files every time. The bomb is theirs (draw_attack_run_icons.py) and the
other shapes come from icon_shapes.py, so the aircraft's buttons read as one set.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402
from draw_attack_run_icons import PATH, STEEL, STRIKE, bomb  # noqa: E402

RECORD = """# {name}

**Drawn by script, no image generator** (28 Dec 2026), by `scripts/art/draw_stores_icons.py`: {what}, drawn at eight times and shrunk to
{size} x {size} px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the attack runs' buttons. The look
follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No game or other author's art was used; running
the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""

WHAT = {
    'Stores': "the button that opens an aircraft's load screen (JW7), a wing seen from the front with a bomb hung on a pylon under each side",
    'DropStores': "the button that drops what hangs outside an aircraft (JW14), the same wing with its bombs falling away and a red arrow down",
}


def wing(d, y):
    """A wing and the body between, seen from the front."""
    shapes.pipe(d, [(10, y + 6), (118, y + 6)], STEEL, width=11)
    shapes.disc(d, (64, y + 4), 17, STEEL)


def stores():
    big, d = shapes.canvas()
    wing(d, 26)
    for x in (30, 98):
        shapes.pipe(d, [(x, 40), (x, 54)], PATH, width=9)    # its pylon
        bomb(d, (x, 118), 180, length=62, width=22)
    shapes.pipe(d, [(64, 48), (64, 58)], PATH, width=9)
    bomb(d, (64, 122), 180, length=62, width=22)
    return big


def drop_stores():
    big, d = shapes.canvas()
    wing(d, 14)
    bomb(d, (28, 108), 180, length=58, width=20)
    bomb(d, (100, 108), 180, length=58, width=20)
    shapes.pipe(d, [(64, 46), (64, 92)], STRIKE, width=9)
    shapes.arrowhead(d, (64, 118), (0, 1), 20, STRIKE)
    return big


ICONS = {'Stores': stores, 'DropStores': drop_stores}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, draw in ICONS.items():
        record = RECORD.format(name=name, what=WHAT[name], size=shapes.SIZE)
        shapes.ship(draw(), art_paths.work('stores-icons'), name, art_paths, record, args.ship, size=(shapes.SIZE, shapes.SIZE))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
