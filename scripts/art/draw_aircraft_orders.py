"""Draw the aircraft orders' pictures by script: the aircraft stand's painted marks and the Come home button.

    python scripts/art/draw_aircraft_orders.py             draw them to the art working folder
    python scripts/art/draw_aircraft_orders.py --ship      write the shipped pictures into the mod and their records beside the mirror

Why by script (agent's choice, 24 Dec 2026, for the owner to revise; docs/development/aircraft-orders.md, slice ao-s1): paint on the ground is
flat marks that must take any paint colour, and the button follows the other flight buttons drawn so. No graphics card, the same files every
time. The button's shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402
from draw_attack_run_icons import PATH, aircraft  # noqa: E402

PAINT = (226, 186, 72)    # a muted road-paint yellow, as the stand's own marks
TEXTURES = 'mods/PhobosFramework/Mods/VehicleFramework/Common/Textures/Phobos/VehicleSystems'

RECORD = """# {name}

**Drawn by script, no image generator** (24 Dec 2026), by `scripts/art/draw_aircraft_orders.py`: {what}, drawn at eight times and shrunk
with Lanczos. Drawn by script as the agent's choice, for the owner to revise. No game or other author's art was used; running the script
again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""


def worn(mask: Image.Image, seed: int, wear: float) -> Image.Image:
    """White paint of this mask's shape, thinned in soft patches as paint on a floor wears."""
    rng = random.Random(seed)
    w, h = mask.size
    small = Image.new('L', (max(1, w // 48), max(1, h // 48)))
    small.putdata([rng.randint(int(255 * (1 - wear)), 255) for _ in range(small.width * small.height)])
    patches = small.resize(mask.size, Image.BICUBIC).filter(ImageFilter.GaussianBlur(10))
    alpha = Image.composite(patches, Image.new('L', mask.size, 0), mask)
    out = Image.new('RGBA', mask.size, (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


def stand_mark() -> Image.Image:
    """The stand's mark: a T bar where the nose wheel stops and an arrow through it, pointing the way the aircraft faces (up is north)."""
    s = shapes.SCALE
    mask = Image.new('L', (128 * s, 128 * s), 0)
    d = ImageDraw.Draw(mask)
    d.rectangle((56 * s, 40 * s, 72 * s, 118 * s), fill=255)
    d.polygon([(64 * s, 8 * s), (92 * s, 46 * s), (36 * s, 46 * s)], fill=255)
    d.rectangle((24 * s, 66 * s, 104 * s, 80 * s), fill=255)
    return worn(mask, 31, 0.35)


def stand_line() -> Image.Image:
    """A cell's length of the painted outline."""
    s = shapes.SCALE
    return worn(Image.new('L', (128 * s, 32 * s), 255), 47, 0.35)


def come_home() -> Image.Image:
    big, d = shapes.canvas()
    # The stand at home, a painted bracket on the ground, and the way down to it.
    shapes.pipe(d, [(12, 76), (12, 116), (66, 116), (66, 76)], PAINT, width=8)
    shapes.pipe(d, [(39, 52), (39, 74)], PATH, width=8)
    shapes.arrowhead(d, (39, 98), (0, 1), 20, PATH)
    # The aircraft comes in from the upper right, nose down the way: drawn pointing up and right, then turned about.
    plane, p = shapes.canvas()
    aircraft(p, (66, 86), size=0.75)
    big.alpha_composite(plane.rotate(180))
    return big


PICTURES = {
    'AircraftStand': (stand_mark, (128, 128), 'Stations', "the aircraft stand's painted mark, a bar and an arrow pointing the way the aircraft faces, "
                      'in white so the game can lay any paint colour on it'),
    'AircraftStandLine': (stand_line, (128, 32), 'Stations', "a cell of the aircraft stand's painted outline, in white so the game can lay any paint colour on it"),
    'ComeHome': (come_home, (128, 128), 'Flight', 'the Come home button, an aircraft seen from above with a path curving down to a painted stand'),
}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', action='store_true', help='write the pictures into the mod, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, (draw, size, folder, what) in PICTURES.items():
        big = draw()
        target = str(Path(__file__).resolve().parents[2] / TEXTURES / folder) if args.ship else None
        shapes.ship(big, art_paths.work('aircraft-orders'), name, art_paths, RECORD.format(name=name, what=what), target, size)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
