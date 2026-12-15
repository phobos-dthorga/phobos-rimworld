"""Draw the walk-in cabin's Close cabin and Open cabin buttons by script: a cabin's doorway with its door shut and arrows in, or swung
open with an arrow out.

    python scripts/art/draw_cabin_room_icons.py                  draw them to the art working folder
    python scripts/art/draw_cabin_room_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 15 Dec 2026, for the owner to revise; docs/development/rooms-that-close.md, step 3): the owner asked for
no graphics card work that night, every new button needs its own icon, and the shapes match the other script-drawn buttons
(icon_shapes.py). Running it again draws the same files.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

HULL = (118, 128, 96)     # a muted olive: the cabin's side
DOOR = (150, 156, 160)    # steel: the door
DARK = (40, 44, 48)       # the open doorway
ARROW = (226, 196, 92)    # a warm yellow: which way it goes

RECORD = """# {name}

**Drawn by script, no image generator** (15 Dec 2026), by `scripts/art/draw_cabin_room_icons.py`: the walk-in cabin's {what} button,
{shapes}, drawn at eight times and shrunk to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise
(docs/development/rooms-that-close.md, step 3). The look follows vanilla's icons (thick near-black outline, flat two-tone shading,
rounded corners). No game or other author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""


def draw_close():
    big, d = shapes.canvas()
    shapes.block(d, (30, 18, 98, 112), HULL)
    # The door, shut in its frame.
    shapes.block(d, (46, 34, 82, 104), DOOR)
    # Arrows from both sides, pointing in at the door.
    shapes.pipe(d, [(4, 64), (20, 64)], ARROW, width=8)
    shapes.arrowhead(d, (34, 64), (1, 0), 12, ARROW)
    shapes.pipe(d, [(124, 64), (108, 64)], ARROW, width=8)
    shapes.arrowhead(d, (94, 64), (-1, 0), 12, ARROW)
    return big


def draw_open():
    big, d = shapes.canvas()
    shapes.block(d, (22, 18, 90, 112), HULL)
    # The doorway, dark, with the door swung out to the right.
    shapes.block(d, (38, 34, 74, 104), DARK)
    shapes.block(d, (76, 30, 96, 108), DOOR)
    # An arrow coming out of the doorway.
    shapes.pipe(d, [(56, 70), (100, 70)], ARROW, width=8)
    shapes.arrowhead(d, (122, 70), (1, 0), 12, ARROW)
    return big


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, what, words, draw in (
            ('CloseCabin', 'Close cabin', 'a cabin side with its door shut and two arrows pointing in at it', draw_close),
            ('OpenCabin', 'Open cabin', 'a cabin side with its door swung open and an arrow coming out', draw_open)):
        record = RECORD.format(name=name, what=what, shapes=words)
        shapes.ship(draw(), art_paths.work('cabin-room-icons'), name, art_paths, record, args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
