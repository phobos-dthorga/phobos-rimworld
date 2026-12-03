"""Draws the gas pipe's linked atlas, its blueprint and its button (docs/development/chemistry.md, CH2).

    python scripts/art/draw_gas_pipe.py [--out FOLDER]

By script, as the coax is: the arms of sixteen tiles must meet exactly, which no image model can promise. The pipe is drawn in greys, with its dark
outline in it, for the game to tint with the run's gas. The game shows only the middle three quarters of each tile, so every arm runs on to the
tile's edge and the joint's collar stands where the shown part ends: two halves meet as one. Every shape is ours.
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

OUT = ROOT / 'mods-in-progress' / 'PhobosChemistry' / 'Common' / 'Textures' / 'Phobos' / 'Chemistry'
PIECES = ROOT / 'mods' / 'PhobosFramework' / 'Common' / 'Textures' / 'Phobos' / 'Plants'
TILE, S = 128, 4
EDGE = TILE // 8  # The game shows a tile from an eighth to seven eighths.
HALF, LINE = 10, 4  # Half the pipe's width and its outline, in the atlas's pixels.
COLLAR, COLLAR_LONG = 15, 7
DARK = (24, 24, 26, 255)
UP, RIGHT, DOWN, LEFT = 1, 2, 4, 8


def arm(size, fills):
    """One arm, from the middle of a tile to its right edge, as three passes of fills: outline, body, light."""
    image = Image.new('RGBA', (size * S, size * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(image)
    c = size * S // 2
    body, light, shade = fills
    if body is None:
        d.rectangle((c, c - HALF * S, size * S, c + HALF * S - 1), fill=light)
        return image
    d.rectangle((c, c - (HALF + LINE) * S, size * S, c + (HALF + LINE) * S - 1), fill=DARK)
    d.rectangle((c, c - HALF * S, size * S, c + HALF * S - 1), fill=body)
    d.rectangle((c, c - (HALF - 3) * S, size * S, c - (HALF - 8) * S), fill=light)
    d.rectangle((c, c + (HALF - 5) * S, size * S, c + HALF * S - 1), fill=shade)
    x = (size - EDGE) * S
    d.rectangle((x - COLLAR_LONG * S, c - (COLLAR + LINE) * S, size * S, c + (COLLAR + LINE) * S - 1), fill=DARK)
    d.rectangle((x - (COLLAR_LONG - LINE) * S, c - COLLAR * S, size * S, c + COLLAR * S - 1), fill=body)
    d.rectangle((x - (COLLAR_LONG - LINE) * S, c - (COLLAR - 4) * S, size * S, c - (COLLAR - 9) * S), fill=light)
    d.rectangle((x - (COLLAR_LONG - LINE) * S, c + (COLLAR - 6) * S, size * S, c + COLLAR * S - 1), fill=shade)
    return image


GREY = ((206, 206, 206, 255), (246, 246, 246, 255), (160, 160, 160, 255))
PLAN = (None, (255, 255, 255, 255), None)


def tile(bits, fills, size=TILE):
    image = Image.new('RGBA', (size * S, size * S), (0, 0, 0, 0))
    right = arm(size, fills)
    up = right.rotate(90)
    # Mirrored, not turned, so the light falls on the same side all along a pipe.
    for bit, one in ((RIGHT, right), (UP, up), (LEFT, right.transpose(Image.FLIP_LEFT_RIGHT)), (DOWN, up.transpose(Image.FLIP_TOP_BOTTOM))):
        if bits & bit:
            image.alpha_composite(one)
    d = ImageDraw.Draw(image)
    c = size * S // 2
    straight = bits in (UP | DOWN, LEFT | RIGHT)
    if fills[0] is None:
        d.rectangle((c - HALF * S, c - HALF * S, c + HALF * S - 1, c + HALF * S - 1), fill=fills[1])
    elif not straight:
        # A corner, a branch or an end: a round joint over the arms' raw ends.
        r = (HALF + (7 if bits in (0, UP, RIGHT, DOWN, LEFT) or bits.bit_count() > 2 else 4)) * S
        d.ellipse((c - r, c - r, c + r, c + r), fill=DARK)
        r -= LINE * S
        d.ellipse((c - r, c - r, c + r, c + r), fill=fills[0])
        d.ellipse((c - r * 0.62, c - r * 0.68, c + r * 0.1, c - r * 0.02), fill=fills[1])
    return image.convert('RGBa').resize((size, size), Image.LANCZOS).convert('RGBA')


def atlas(fills):
    """Tile i is in column i % 4 and row i // 4 counted from the bottom, as the game reads it."""
    sheet = Image.new('RGBA', (TILE * 4, TILE * 4), (0, 0, 0, 0))
    for bits in range(16):
        sheet.paste(tile(bits, fills), ((bits % 4) * TILE, (3 - bits // 4) * TILE))
    return sheet


def leg():
    """A bare length of pipe, to be drawn as long as it must be, and the joint at its corner: from a machine's painted flange to the pipe."""
    plain = Image.new('RGBA', (32 * S, 2 * (HALF + LINE) * S), DARK)
    d = ImageDraw.Draw(plain)
    for low, high, fill in ((-HALF, HALF, GREY[0]), (-(HALF - 3), -(HALF - 8), GREY[1]), (HALF - 5, HALF, GREY[2])):
        d.rectangle((0, (HALF + LINE + low) * S, plain.width, (HALF + LINE + high) * S - 1), fill=fill)
    joint = tile(0, GREY)
    return plain.resize((64, 56), Image.LANCZOS), joint.crop((joint.getbbox()[0] - 1, joint.getbbox()[1] - 1, joint.getbbox()[2] + 1, joint.getbbox()[3] + 1)).resize((64, 64), Image.LANCZOS)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--out', type=Path, default=OUT)
    args = parser.parse_args(argv)
    icon = tile(RIGHT | DOWN, GREY).crop((EDGE, EDGE, TILE, TILE)).resize((128, 128), Image.LANCZOS)
    plain, joint = leg()
    for out, name, picture, what in ((PIECES, 'PipeLeg', plain, "A length of gas pipe, drawn from a machine's flange to the pipe beside it."),
                                     (PIECES, 'PipeJoint', joint, 'The joint at the corner of such a length.'),
                                     *((args.out, *one) for one in (('Linked/GasPipe_Atlas', atlas(GREY), 'The gas pipe, sixteen tiles for the game to join and to tint with its gas.'),
                                ('Linked/GasPipe_Blueprint_Atlas', atlas(PLAN), 'The gas pipe as planned.'), ('UI/GasPipe', icon, "The gas pipe's button.")))):
        path = out / (name + '.png')
        path.parent.mkdir(parents=True, exist_ok=True)
        picture.save(path, optimize=True)
        art_paths.record_path(path.with_name(path.stem + '.record.md')).write_text(
            f'# {path.stem}\n\nDrawn by `scripts/art/draw_gas_pipe.py`, every shape from that script: no AI and no other picture. {what}\n\n'
            f'- `{path.name}`: SHA-256 `{hashlib.sha256(path.read_bytes()).hexdigest()}`\n', encoding='utf-8')
        print('drew', path)
    return 0


if __name__ == '__main__':
    sys.exit(main())
