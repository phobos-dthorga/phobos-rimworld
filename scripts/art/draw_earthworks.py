"""Draws the earth bank's and the bund's linked atlases, their blueprints and menu icons, and the Dig in button (docs/development/vehicle-excavator.md, F4).

    python scripts/art/draw_earthworks.py [--out FOLDER]

By script, as the pipes are: the sixteen tiles of a linked atlas must meet exactly at their edges, which no image model can promise. A bank is a
ridge of earth seen from above: a rounded heap at a lone cell, running on to the tile's edge on each side a neighbour joins. Its crest is lit from
the north and its south face shaded, as the game's own walls and sandbags cast their shadows south; the earth is flecked with darker clods, pale
stones and a few tufts of grass, placed from a fixed seed so every run draws the same picture. The bund is the same ridge, lower and narrower. Every
shape is ours; no AI and no other picture is used.
"""
import argparse
import hashlib
import random
import sys
from dataclasses import dataclass
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402

OUT = ROOT / 'mods' / 'PhobosFramework' / 'Common' / 'Textures' / 'Phobos' / 'Framework' / 'Earthworks'
TILE, S = 128, 4
UP, RIGHT, DOWN, LEFT = 1, 2, 4, 8
OUTLINE = (52, 38, 26, 255)
PLAN = (255, 255, 255, 255)


@dataclass(frozen=True)
class Ridge:
    """One ridge's shapes, in a tile's pixels: its half width, its outline, and its earth's colours (crest, body, south face)."""
    name: str
    label: str
    half: int
    line: int
    crest: tuple
    body: tuple
    face: tuple
    seed: int


BANK = Ridge('EarthBank', 'earth bank', 46, 4, (156, 128, 96, 255), (126, 100, 72, 255), (88, 68, 48, 255), 4417)
BUND = Ridge('Bund', 'bund', 30, 3, (150, 124, 94, 255), (122, 98, 72, 255), (90, 70, 50, 255), 9203)


def shape(ridge, bits, grow=0, wide=False):
    """The ridge's footprint as a mask, at S times the tile: a rounded heap in the middle and an arm to each joined edge. Wide, it is drawn on a
    canvas three tiles across with each arm carried on past the edge, so shading worked out on it has no false rim where a tile ends."""
    size = TILE * S
    span = size * 3 if wide else size
    mask = Image.new('L', (span, span), 0)
    d = ImageDraw.Draw(mask)
    c = span // 2
    h = (ridge.half + grow) * S
    d.ellipse((c - h, c - h, c + h, c + h), fill=255)
    if bits & RIGHT:
        d.rectangle((c, c - h, span, c + h), fill=255)
    if bits & LEFT:
        d.rectangle((0, c - h, c, c + h), fill=255)
    if bits & UP:
        d.rectangle((c - h, 0, c + h, c), fill=255)
    if bits & DOWN:
        d.rectangle((c - h, c, c + h, span), fill=255)
    return mask


def middle(image):
    """The middle tile of a wide canvas."""
    size = TILE * S
    return image.crop((size, size, size * 2, size * 2))


def shaded(ridge, mask):
    """The earth inside a mask: lit towards its north edge, shaded towards its south, a band at a time, so it reads as a heap."""
    size = mask.size[0]
    earth = Image.new('RGBA', (size, size), ridge.body)
    # Distance from the mask's north and south edges, by shifting the mask: north of a cell is up in the picture.
    for step, colour in ((10, ridge.crest), (22, ridge.crest)):
        north = Image.new('L', (size, size), 0)
        north.paste(mask, (0, step * S))
        lit = Image.composite(Image.new('L', (size, size), 0), mask, north)  # in the mask, but not in the mask moved down: its north rim
        earth.paste(colour, (0, 0), lit.filter(ImageFilter.GaussianBlur(3 * S)))
    south = Image.new('L', (size, size), 0)
    south.paste(mask, (0, -14 * S))
    face = Image.composite(Image.new('L', (size, size), 0), mask, south)
    earth.paste(ridge.face, (0, 0), face.filter(ImageFilter.GaussianBlur(4 * S)))
    return earth


def flecks(ridge, bits, earth, mask):
    """Clods, stones and grass at fixed places from the ridge's seed, so tiles that join show earth that runs on; only inside the mask."""
    rng = random.Random(ridge.seed * 31 + bits)
    d = ImageDraw.Draw(earth)
    size = earth.size[0]
    pixels = mask.load()
    for _ in range(170):
        x, y = rng.randrange(size), rng.randrange(size)
        if pixels[x, y] < 255:
            continue
        kind = rng.random()
        r = rng.randint(2, 5) * S // 2
        if kind < 0.55:
            shade = tuple(max(0, v - rng.randint(14, 30)) for v in ridge.body[:3]) + (255,)
            d.ellipse((x - r, y - r, x + r, y + r), fill=shade)
        elif kind < 0.8:
            stone = (rng.randint(150, 176),) * 3 + (255,)
            d.ellipse((x - r * 0.7, y - r * 0.6, x + r * 0.7, y + r * 0.6), fill=stone)
        else:
            green = (rng.randint(80, 98), rng.randint(104, 122), rng.randint(52, 64), 255)
            for blade in range(3):
                dx = rng.randint(-3, 3) * S
                d.line((x, y, x + dx, y - rng.randint(3, 6) * S), fill=green, width=S)
    return earth


def tile(ridge, bits, plan=False):
    size = TILE * S
    inner = shape(ridge, bits)
    outer = shape(ridge, bits, grow=ridge.line)
    earth = middle(shaded(ridge, shape(ridge, bits, wide=True)))
    image = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    if plan:
        image.paste(PLAN, (0, 0), inner)
    else:
        image.paste(OUTLINE, (0, 0), outer)
        image.paste(flecks(ridge, bits, earth, inner), (0, 0), inner)
    return image.convert('RGBa').resize((TILE, TILE), Image.LANCZOS).convert('RGBA')


def atlas(ridge, plan=False):
    """Tile i is in column i % 4 and row i // 4 counted from the bottom, as the game reads it."""
    sheet = Image.new('RGBA', (TILE * 4, TILE * 4), (0, 0, 0, 0))
    for bits in range(16):
        sheet.paste(tile(ridge, bits, plan), ((bits % 4) * TILE, (3 - bits // 4) * TILE))
    return sheet


def dig_in():
    """The Dig in button: a vehicle seen from above in its pit, a bank along both sides and across its front, the back open."""
    size = TILE * S
    image = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(image)
    m = 14 * S
    d.rectangle((m + 22 * S, m + 22 * S, size - m - 22 * S, size - m), fill=(110, 92, 72, 255))
    bank = Image.new('L', (size, size), 0)
    b = ImageDraw.Draw(bank)
    w = 20 * S
    b.rounded_rectangle((m, m, m + w, size - m), radius=w // 2, fill=255)
    b.rounded_rectangle((size - m - w, m, size - m, size - m), radius=w // 2, fill=255)
    b.rounded_rectangle((m, m, size - m, m + w), radius=w // 2, fill=255)
    outline = bank.filter(ImageFilter.MaxFilter(2 * S + 1))
    image.paste(OUTLINE, (0, 0), outline)
    image.paste(shaded(BANK, bank), (0, 0), bank)
    # The vehicle: a dark hull with a turret, its front towards the bank.
    d.rounded_rectangle((size // 2 - 22 * S, m + 30 * S, size // 2 + 22 * S, size - m - 6 * S), radius=5 * S, fill=(58, 62, 56, 255), outline=(24, 26, 24, 255), width=2 * S)
    d.ellipse((size // 2 - 13 * S, size // 2 - 13 * S, size // 2 + 13 * S, size // 2 + 13 * S), fill=(78, 84, 74, 255), outline=(24, 26, 24, 255), width=2 * S)
    d.rectangle((size // 2 - 3 * S, m + 22 * S, size // 2 + 3 * S, size // 2), fill=(40, 44, 40, 255))
    return image.convert('RGBa').resize((TILE, TILE), Image.LANCZOS).convert('RGBA')


def pictures(ridge, out):
    icon = tile(ridge, LEFT | RIGHT)
    return ((out, f'{ridge.name}_Atlas', atlas(ridge), f'The {ridge.label}, sixteen tiles for the game to join.'),
            (out, f'{ridge.name}_Blueprint_Atlas', atlas(ridge, plan=True), f'The {ridge.label} as planned.'),
            (out, f'{ridge.name}_MenuIcon', icon, f"The {ridge.label}'s icon in the build menu."))


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--out', type=Path, default=OUT)
    args = parser.parse_args(argv)
    drawn = [p for ridge in (BANK, BUND) for p in pictures(ridge, args.out)]
    drawn.append((args.out, 'DigIn', dig_in(), "The Dig in button: a vehicle in its firing position."))
    for out, name, picture, what in drawn:
        path = out / (name + '.png')
        path.parent.mkdir(parents=True, exist_ok=True)
        picture.save(path, optimize=True)
        art_paths.record_path(path.with_name(path.stem + '.record.md')).write_text(
            f'# {path.stem}\n\nDrawn by `scripts/art/draw_earthworks.py`, every shape from that script: no AI and no other picture. {what}\n\n'
            f'- `{path.name}`: SHA-256 `{hashlib.sha256(path.read_bytes()).hexdigest()}`\n', encoding='utf-8', newline='\n')
        print('drew', path)
    return 0


if __name__ == '__main__':
    sys.exit(main())
