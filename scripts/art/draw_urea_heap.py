"""Draws the heap of white urea pellets that rises in the urea works' bin on the map.

    python scripts/art/draw_urea_heap.py

By script: round pellets with the thick dark edge and the one light of the painted machine they lie in, with a rough top, at full height in the bin's box. The picture is as
large as the building's own, so the game cuts the heap's height out of it by the box the plant names (PlantMapSpec, Heap).
"""
import hashlib
import random
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402

OUT = HERE.parents[1] / 'mods-in-progress' / 'PhobosChemistry' / 'Common' / 'Textures' / 'Phobos' / 'Chemistry' / 'Things' / 'UreaWorks_Urea.png'
SIZE, SCALE = 512, 4
BOX = (306, 394, 374, 468)  # The bin's floor and walls, in the building's picture.
PELLET, STEP, ROUGH = 4.7, 6.0, 9
EDGE, SHADE, WHITE, LIGHT = (70, 74, 80, 255), (196, 202, 208, 255), (236, 238, 236, 255), (255, 255, 255, 255)


def heap():
    rng = random.Random(46)
    big = Image.new('RGBA', (SIZE * SCALE, SIZE * SCALE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(big)
    left, top, right, foot = BOX
    draw.rectangle([v * SCALE for v in (left + 1, top + ROUGH + 5, right - 1, foot)], fill=EDGE)

    def disc(x, y, r, fill):
        draw.ellipse([v * SCALE for v in (x - r, y - r, x + r, y + r)], fill=fill)

    y = top + PELLET
    row = 0
    while y < foot - 1:
        x = left + PELLET + (STEP / 2 if row % 2 else 0)
        while x < right - PELLET + 1:
            # The top row is ragged: the higher, the fewer.
            if y > top + ROUGH + 4 or rng.random() < 0.3 + 0.5 * (y - top) / ROUGH:
                px, py = x + rng.uniform(-1.8, 1.8), y + rng.uniform(-1.6, 1.6)
                px = min(max(px, left + PELLET), right - PELLET)
                disc(px, py, PELLET, EDGE)
                disc(px, py, PELLET - 1.1, SHADE)
                disc(px - 0.5, py - 0.6, PELLET - 1.9, WHITE)
                disc(px - 1.1, py - 1.2, 0.9, LIGHT)
            x += STEP
        y += STEP * 0.86
        row += 1
    # The bin's walls shade what lies against them.
    for inset, dark in ((0, 70), (2, 45), (4, 25)):
        shade = Image.new('RGBA', big.size, (0, 0, 0, 0))
        ImageDraw.Draw(shade).rectangle([v * SCALE for v in (left + inset, top - 20, right - inset, foot - inset)], outline=(20, 24, 30, dark), width=2 * SCALE)
        shade.putalpha(ImageChops.multiply(shade.getchannel('A'), big.getchannel('A')))
        big.alpha_composite(shade)
    big.paste((0, 0, 0, 0), (0, foot * SCALE, big.width, big.height))
    return big.convert('RGBa').resize((SIZE, SIZE), Image.LANCZOS).convert('RGBA')


def main():
    heap().save(OUT, optimize=True)
    art_paths.record_path(OUT.with_name('UreaWorks_Urea.record.md')).write_text(
        '# UreaWorks_Urea\n\nDrawn by `scripts/art/draw_urea_heap.py`, every shape from that script: no AI and no other picture. The urea in the bin of the urea works, on the map.\n\n'
        f'- `{OUT.name}`: SHA-256 `{hashlib.sha256(OUT.read_bytes()).hexdigest()}`\n', encoding='utf-8')
    print('drew', OUT)
    return 0


if __name__ == '__main__':
    sys.exit(main())
