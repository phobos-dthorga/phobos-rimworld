"""Draws the data cable's linked atlas, its blueprint and its button, and the waterproof cable's atlas and button (docs/development/computers-kit.md, CK20).

    python scripts/art/draw_data_cable.py [--out FOLDER]

By script, as the coax and the gas pipe are: the arms of sixteen tiles must meet exactly, which no image model can promise. A thin blue network
cable with a dark outline, held down by a grey clip where each tile's shown part ends, so two halves meet as one. The game shows only the middle
three quarters of each tile, so every arm runs on to the tile's edge. Every shape is ours.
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

OUT = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Textures' / 'Phobos' / 'Radio'
TILE, S = 128, 4
EDGE = TILE // 8  # The game shows a tile from an eighth to seven eighths.
HALF, LINE = 5, 3  # Half the cable's width and its outline, in the atlas's pixels: thinner than the gas pipe, as a network cable is.
CLIP, CLIP_LONG = 7, 5
DARK = (20, 24, 32, 255)
UP, RIGHT, DOWN, LEFT = 1, 2, 4, 8

# The blue of a common network cable, with a light along its top and a shade along its foot; the clip in steel grey.
BLUE = ((58, 112, 190, 255), (128, 176, 236, 255), (36, 74, 130, 255))
# The waterproof cable's sealed jacket: a dark sea green.
SEALED = ((44, 104, 96, 255), (112, 176, 164, 255), (26, 66, 62, 255))
CLIP_GREY = ((150, 152, 156, 255), (214, 216, 220, 255), (104, 106, 110, 255))
PLAN = (None, (255, 255, 255, 255), None)


def arm(size, fills):
    """One arm, from the middle of a tile to its right edge: outline, body, light and shade, then the clip where the shown part ends."""
    image = Image.new('RGBA', (size * S, size * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(image)
    c = size * S // 2
    body, light, shade = fills
    if body is None:
        d.rectangle((c, c - HALF * S, size * S, c + HALF * S - 1), fill=light)
        return image
    d.rectangle((c, c - (HALF + LINE) * S, size * S, c + (HALF + LINE) * S - 1), fill=DARK)
    d.rectangle((c, c - HALF * S, size * S, c + HALF * S - 1), fill=body)
    d.rectangle((c, c - (HALF - 1) * S, size * S, c - (HALF - 3) * S), fill=light)
    d.rectangle((c, c + (HALF - 2) * S, size * S, c + HALF * S - 1), fill=shade)
    x = (size - EDGE) * S
    grey, pale, deep = CLIP_GREY
    d.rectangle((x - CLIP_LONG * S, c - (CLIP + LINE) * S, size * S, c + (CLIP + LINE) * S - 1), fill=DARK)
    d.rectangle((x - (CLIP_LONG - LINE) * S, c - CLIP * S, size * S, c + CLIP * S - 1), fill=grey)
    d.rectangle((x - (CLIP_LONG - LINE) * S, c - (CLIP - 2) * S, size * S, c - (CLIP - 4) * S), fill=pale)
    d.rectangle((x - (CLIP_LONG - LINE) * S, c + (CLIP - 3) * S, size * S, c + CLIP * S - 1), fill=deep)
    return image


def tile(bits, fills, size=TILE):
    image = Image.new('RGBA', (size * S, size * S), (0, 0, 0, 0))
    right = arm(size, fills)
    up = right.rotate(90)
    # Mirrored, not turned, so the light falls on the same side all along a cable.
    for bit, one in ((RIGHT, right), (UP, up), (LEFT, right.transpose(Image.FLIP_LEFT_RIGHT)), (DOWN, up.transpose(Image.FLIP_TOP_BOTTOM))):
        if bits & bit:
            image.alpha_composite(one)
    d = ImageDraw.Draw(image)
    c = size * S // 2
    straight = bits in (UP | DOWN, LEFT | RIGHT)
    if fills[0] is None:
        d.rectangle((c - HALF * S, c - HALF * S, c + HALF * S - 1, c + HALF * S - 1), fill=fills[1])
    elif not straight:
        # A bend, a branch or an end: a round knot of cable over the arms' raw ends, a little larger where three or four meet.
        r = (HALF + (5 if bits in (0, UP, RIGHT, DOWN, LEFT) or bits.bit_count() > 2 else 2)) * S
        d.ellipse((c - r, c - r, c + r, c + r), fill=DARK)
        r -= LINE * S
        d.ellipse((c - r, c - r, c + r, c + r), fill=fills[0])
        d.ellipse((c - r * 0.6, c - r * 0.66, c + r * 0.1, c - r * 0.04), fill=fills[1])
    return image.convert('RGBa').resize((size, size), Image.LANCZOS).convert('RGBA')


def atlas(fills):
    """Tile i is in column i % 4 and row i // 4 counted from the bottom, as the game reads it."""
    sheet = Image.new('RGBA', (TILE * 4, TILE * 4), (0, 0, 0, 0))
    for bits in range(16):
        sheet.paste(tile(bits, fills), ((bits % 4) * TILE, (3 - bits // 4) * TILE))
    return sheet


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--out', type=Path, default=OUT)
    args = parser.parse_args(argv)
    def icon(fills):
        return tile(RIGHT | DOWN, fills).crop((EDGE, EDGE, TILE, TILE)).resize((128, 128), Image.LANCZOS)

    for name, picture, what in (('Linked/DataCable_Atlas', atlas(BLUE), 'The data cable, sixteen tiles for the game to join.'),
                                ('Linked/DataCable_Blueprint_Atlas', atlas(PLAN), 'The data cable as planned.'),
                                ('UI/DataCable', icon(BLUE), "The data cable's button."),
                                ('Linked/DataCableWaterproof_Atlas', atlas(SEALED), 'The waterproof data cable, sixteen tiles for the game to join.'),
                                ('UI/DataCableWaterproof', icon(SEALED), "The waterproof data cable's button.")):
        path = args.out / (name + '.png')
        path.parent.mkdir(parents=True, exist_ok=True)
        picture.save(path, optimize=True)
        art_paths.record_path(path.with_name(path.stem + '.record.md')).write_text(
            f'# {path.stem}\n\nDrawn by `scripts/art/draw_data_cable.py`, every shape from that script: no AI and no other picture. {what}\n\n'
            f'- `{path.name}`: SHA-256 `{hashlib.sha256(path.read_bytes()).hexdigest()}`\n', encoding='utf-8')
        print('drew', path)
    return 0


if __name__ == '__main__':
    sys.exit(main())
