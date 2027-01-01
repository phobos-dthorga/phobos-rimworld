"""Draws the three heaps of the leaching tank on the map: the ore in its hopper, and the limestone and the boric acid in their bins.

    python scripts/art/draw_leaching_heaps.py

By script, as the urea works' heap is (draw_urea_heap.py), with the thick dark edge and the one light of the painted machine they lie in: broken stone for the ore, slabs for the
limestone, and small flakes for the acid, each at full height in its box. Each picture is as large as the building's own, so the game cuts a heap's height out of it by the box
the plant names (PlantMapSpec, Heap).
"""
import hashlib
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402

THINGS = HERE.parents[1] / 'mods' / 'PhobosChemistry' / 'Common' / 'Textures' / 'Phobos' / 'Chemistry' / 'Things'
SCALE = 4
EDGE = (52, 52, 56, 255)
# For each heap of the leaching tank, whose picture is 512 by 512: its box in the building's picture, its piece's radius and corners, and its colours, each a shade and a face.
HEAPS = {
    'Ore': ((368, 62, 475, 172), 8.5, (5, 7), (((84, 78, 72), (112, 104, 96)), ((176, 134, 78), (222, 186, 122)), ((84, 78, 72), (104, 97, 90))), 'the borate ore in the hopper'),
    'Lime': ((293, 372, 373, 454), 7.5, (4, 5), (((178, 172, 156), (216, 211, 196)), ((168, 162, 148), (206, 200, 186))), 'the limestone in its bin'),
    'Acid': ((397, 372, 477, 454), 3.4, (6, 8), (((204, 210, 214), (244, 246, 246)), ((196, 203, 209), (236, 239, 240))), 'the boric acid in its bin'),
}


def piece(draw, rng, x, y, radius, corners, shade, face):
    """One lump: an uneven outline, its dark edge, its shade and its lit face."""
    count = rng.randint(*corners)
    turn = rng.uniform(0, math.tau)
    reach = [rng.uniform(0.82, 1.12) for _ in range(count)]

    def outline(grow, dx=0.0, dy=0.0):
        return [((x + dx + math.cos(turn + math.tau * i / count) * radius * reach[i] * grow) * SCALE,
                 (y + dy + math.sin(turn + math.tau * i / count) * radius * reach[i] * grow) * SCALE) for i in range(count)]

    draw.polygon(outline(1.0), fill=EDGE)
    draw.polygon(outline(0.8), fill=shade + (255,))
    draw.polygon(outline(0.55, -radius * 0.14, -radius * 0.16), fill=face + (255,))


def heap(name, spec, size=(512, 512)):
    """One heap at its full height in its box, on a picture as large as its building's. Its name settles where each lump lies."""
    (left, top, right, foot), radius, corners, colours, _ = spec
    rng = random.Random(name)
    big = Image.new('RGBA', (size[0] * SCALE, size[1] * SCALE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(big)
    rough = radius * 2.2
    draw.rectangle([v * SCALE for v in (left + 2, top + rough, right - 2, foot)], fill=EDGE)
    step = radius * 1.35
    y = top + radius
    row = 0
    while y < foot + radius:
        x = left + radius + (step / 2 if row % 2 else 0)
        while x < right - radius + 1:
            # The top row is ragged: the higher, the fewer.
            if y > top + rough or rng.random() < 0.35 + 0.5 * (y - top) / rough:
                shade, face = rng.choice(colours)
                piece(draw, rng, min(max(x + rng.uniform(-0.25, 0.25) * radius, left + radius), right - radius), y + rng.uniform(-0.25, 0.25) * radius, radius, corners, shade, face)
            x += step
        y += step * 0.86
        row += 1
    # The bin's walls shade what lies against them.
    for inset, dark in ((0, 80), (2, 50), (4, 28)):
        shade = Image.new('RGBA', big.size, (0, 0, 0, 0))
        ImageDraw.Draw(shade).rectangle([v * SCALE for v in (left + inset, top - 20, right - inset, foot - inset)], outline=(20, 24, 30, dark), width=2 * SCALE)
        shade.putalpha(ImageChops.multiply(shade.getchannel('A'), big.getchannel('A')))
        big.alpha_composite(shade)
    big.paste((0, 0, 0, 0), (0, foot * SCALE, big.width, big.height))
    return big.convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')


def main():
    for name, spec in HEAPS.items():
        out = THINGS / f'LeachingTank_{name}.png'
        heap(name, spec).save(out, optimize=True)
        art_paths.record_path(out.with_name(f'LeachingTank_{name}.record.md')).write_text(
            f'# LeachingTank_{name}\n\nDrawn by `scripts/art/draw_leaching_heaps.py`, every shape from that script: no AI and no other picture. It is {spec[-1]} of the leaching tank, on the map.\n\n'
            f'- `{out.name}`: SHA-256 `{hashlib.sha256(out.read_bytes()).hexdigest()}`\n', encoding='utf-8')
        print('drew', out)
    return 0


if __name__ == '__main__':
    sys.exit(main())
