"""Draw the buttons for a place that rests by script: a house asleep under a crescent moon, and the same house with a sun rising behind it.

    python scripts/art/draw_place_rest_icons.py                  draw them to the art working folder
    python scripts/art/draw_place_rest_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 16 Dec 2026, for the owner to revise; docs/development/places-that-sleep.md, PS14): buttons only, drawn as the
sea rescue's and the Scout order's are, with no graphics card, the same files every time. Shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402
from PIL import Image, ImageChops, ImageDraw  # noqa: E402

WALL = (196, 170, 132)      # a plain timber wall
ROOF = (140, 84, 64)        # a dark red roof
DARK_WINDOW = (52, 62, 84)  # a window with no light behind it
LIT_WINDOW = (240, 200, 96)  # a window lit from inside
MOON = (226, 226, 210)
SKY_NIGHT = (58, 70, 108)   # a night sky, cut out round the moon
SUN = (240, 176, 72)
GROUND = (106, 132, 84)     # grass at the house's foot

RECORD = """# {name}

**Drawn by script, no image generator** (16 Dec 2026), by `scripts/art/draw_place_rest_icons.py`: {what} (places that sleep, PS14), drawn at
eight times and shrunk to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the sea rescue's
buttons. The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No game or other author's art was
used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""


def polygon(d, points, fill):
    """A flat shape with the game's thick dark outline."""
    s = shapes.SCALE
    d.polygon([(x * s, y * s) for x, y in points], fill=shapes.shade(fill, 0), outline=shapes.OUTLINE, width=shapes.OUTLINE_PX * s)


def house(d, window):
    """A small house seen from the front: a wall, a pitched roof over it, a door and one window, standing on a strip of grass."""
    shapes.pipe(d, [(8, 112), (120, 112)], GROUND, width=8)
    polygon(d, [(30, 108), (30, 70), (98, 70), (98, 108)], WALL)
    polygon(d, [(20, 74), (64, 38), (108, 74)], ROOF)
    polygon(d, [(42, 108), (42, 86), (56, 86), (56, 108)], ROOF)
    polygon(d, [(68, 80), (68, 96), (86, 96), (86, 80)], window)


def crescent(big, centre, radius):
    """A crescent moon: the moon's disc less a bite out of its upper right, outlined all round as the game's icons are. The outline is the
    crescent's own mask grown by the outline's width (laid over itself at 32 offsets round a circle), so it follows the shape and nothing else."""
    s = shapes.SCALE
    cx, cy = centre
    bite = radius * 0.78
    bx, by = cx + radius * 0.5, cy - radius * 0.32
    shape = Image.new("L", big.size, 0)
    m = ImageDraw.Draw(shape)
    m.ellipse(((cx - radius) * s, (cy - radius) * s, (cx + radius) * s, (cy + radius) * s), fill=255)
    m.ellipse(((bx - bite) * s, (by - bite) * s, (bx + bite) * s, (by + bite) * s), fill=0)
    grown = shape.copy()
    reach = shapes.OUTLINE_PX * s
    for i in range(32):
        a = 2 * math.pi * i / 32
        grown = ImageChops.lighter(grown, ImageChops.offset(shape, round(reach * math.cos(a)), round(reach * math.sin(a))))
    big.paste(Image.new("RGBA", big.size, shapes.OUTLINE), (0, 0), grown)
    big.paste(Image.new("RGBA", big.size, shapes.shade(MOON, 0)), (0, 0), shape)


def rest():
    """The house asleep: its window dark, a crescent moon above its roof."""
    big, d = shapes.canvas()
    crescent(big, (96, 28), 18)
    house(d, DARK_WINDOW)
    return big


def wake():
    """The house waking: a sun rising behind its roof with short rays, its window lit."""
    big, d = shapes.canvas()
    centre = (64, 56)
    for degrees in range(-170, 1, 34):
        a = math.radians(degrees)
        start = (centre[0] + 36 * math.cos(a), centre[1] + 36 * math.sin(a))
        end = (centre[0] + 48 * math.cos(a), centre[1] + 48 * math.sin(a))
        shapes.pipe(d, [start, end], SUN, width=6)
    shapes.disc(d, centre, 28, SUN)
    house(d, LIT_WINDOW)
    return big


PICTURES = {"PlaceRest": (rest, "the Let this place rest button, a small house with a dark window under a crescent moon"),
            "PlaceWake": (wake, "the Wake button, the same small house with its window lit and a sun rising behind its roof")}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, (draw, what) in PICTURES.items():
        shapes.ship(draw(), art_paths.work('place-rest-icons'), name, art_paths, RECORD.format(name=name, what=what), args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
