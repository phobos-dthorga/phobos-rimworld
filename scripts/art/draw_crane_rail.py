"""Draws the gantry crane's rail: its linked atlas, its blueprint and its button (docs/development/machines-and-chemistry/heavy-lifts.md, HM233).

    python scripts/art/draw_crane_rail.py [--out FOLDER]

By script, as the pipes are (draw_gas_pipe.py, whose way of laying out sixteen tiles this follows): the rail must meet itself exactly from cell to cell. One heavy
steel rail lies on a steel sole, held by a bolted clamp plate every half cell, in a strip that people and vehicles cross. Every shape is ours.
"""
import argparse
import hashlib
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402

OUT = ROOT / 'mods' / 'PhobosChemistry' / 'Common' / 'Textures' / 'Phobos' / 'Chemistry'
TILE, S = 256, 2
EDGE = TILE // 8  # The game shows a tile from an eighth to seven eighths.
SHOWN = TILE - 2 * EDGE
UP, RIGHT, DOWN, LEFT = 1, 2, 4, 8
DARK, SOLE, SOLE_LIT = (24, 24, 26, 255), (92, 92, 96, 255), (122, 122, 126, 255)
CLAMP, CLAMP_LIT = (74, 74, 78, 255), (104, 104, 108, 255)
RAIL, HEAD, RAIL_SHADE = (138, 140, 144, 255), (214, 217, 222, 255), (96, 98, 102, 255)
BOLT = (168, 170, 174, 255)
WHITE = (255, 255, 255, 255)


def arm():
    """The rail from the middle of a tile to its right edge."""
    image = Image.new('RGBA', (TILE * S, TILE * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(image)
    c = TILE // 2

    def bar(x0, x1, half_up, half_down, fill):
        d.rectangle((x0 * S, (c - half_up) * S, x1 * S - 1, (c + half_down) * S - 1), fill=fill)

    bar(c, TILE, 38, 38, DARK)
    bar(c, TILE, 34, 34, SOLE)
    bar(c, TILE, 34, -28, SOLE_LIT)
    # Clamp plates at a quarter and three quarters of each cell, so they stand evenly along a run.
    at = c + SHOWN // 4
    bar(at - 14, at + 14, 46, 46, DARK)
    bar(at - 10, at + 10, 42, 42, CLAMP)
    bar(at - 10, at + 10, 42, -36, CLAMP_LIT)
    for y in (c - 30, c + 30):
        d.ellipse(((at - 6) * S, (y - 6) * S, (at + 6) * S, (y + 6) * S), fill=DARK)
        d.ellipse(((at - 4) * S, (y - 4) * S, (at + 4) * S, (y + 4) * S), fill=BOLT)
    bar(c, TILE, 17, 17, DARK)
    bar(c, TILE, 13, 13, RAIL)
    bar(c, TILE, -6, 13, RAIL_SHADE)
    bar(c, TILE, 8, 3, HEAD)
    return image


def tile(bits, plan=False):
    image = Image.new('RGBA', (TILE * S, TILE * S), (0, 0, 0, 0))
    right = arm()
    up = right.rotate(90)
    c = TILE // 2
    for bit, one in ((RIGHT, right), (UP, up), (LEFT, right.transpose(Image.FLIP_LEFT_RIGHT)), (DOWN, up.transpose(Image.FLIP_TOP_BOTTOM))):
        if bits & bit:
            image.alpha_composite(one)
    d = ImageDraw.Draw(image)
    if bits not in (UP | DOWN, LEFT | RIGHT):
        # An end, a corner or a crossing: a square plate over the raw ends, with a buffer's worth of steel on it.
        for half, fill in ((42, DARK), (38, SOLE), (24, DARK), (20, RAIL), (9, HEAD)):
            d.rectangle(((c - half) * S, (c - half) * S, (c + half) * S - 1, (c + half) * S - 1), fill=fill)
    image = image.convert('RGBa').resize((TILE, TILE), Image.LANCZOS).convert('RGBA')
    if plan:
        # A plan is its shape alone in white, for the game to tint.
        image = Image.merge('RGBA', (*Image.new('RGB', image.size, WHITE[:3]).split(), image.getchannel('A')))
    return image


def atlas(plan=False):
    """Tile i is in column i % 4 and row i // 4 counted from the bottom, as the game reads it."""
    sheet = Image.new('RGBA', (TILE * 4, TILE * 4), (0, 0, 0, 0))
    for bits in range(16):
        sheet.paste(tile(bits, plan), ((bits % 4) * TILE, (3 - bits // 4) * TILE))
    return sheet


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--out', type=Path, default=OUT)
    args = parser.parse_args(argv)
    icon = tile(LEFT | RIGHT).crop((EDGE, EDGE, TILE - EDGE, TILE - EDGE)).resize((128, 128), Image.LANCZOS)
    for name, picture, what in (('Linked/CraneRail_Atlas', atlas(), "The gantry crane's rail, sixteen tiles for the game to join."),
                                ('Linked/CraneRail_Blueprint_Atlas', atlas(plan=True), 'The rail as planned.'),
                                ('UI/CraneRail', icon, "The rail's button.")):
        path = args.out / (name + '.png')
        path.parent.mkdir(parents=True, exist_ok=True)
        picture.save(path, optimize=True)
        record = art_paths.record_path(path.with_name(path.stem + '.record.md'))
        record.parent.mkdir(parents=True, exist_ok=True)
        record.write_text(
            f'# {path.stem}\n\nDrawn by `scripts/art/draw_crane_rail.py`, every shape from that script: no AI and no other picture. {what}\n\n'
            f'- `{path.name}`: SHA-256 `{hashlib.sha256(path.read_bytes()).hexdigest()}`\n', encoding='utf-8', newline='\n')
        print('drew', path)
    return 0


if __name__ == '__main__':
    sys.exit(main())
