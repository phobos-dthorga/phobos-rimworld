"""Draws the gas, liquid and heated pipes' linked atlases, their blueprints, buttons and legs (docs/development/chemistry.md, CH2; tank-farm.md, TF3, TF8).

    python scripts/art/draw_gas_pipe.py [--out FOLDER] [--only gas|liquid|heated]

By script, as the coax is: the arms of sixteen tiles must meet exactly, which no image model can promise. Each pipe is drawn in greys, with its dark
outline in it, for the game to tint with the run's good. The game shows only the middle three quarters of each tile, so every arm runs on to the
tile's edge and the joint's collar stands where the shown part ends: two halves meet as one. The liquid pipe (the owner's card of 17 Dec 2026, "A
liquid pipe of its own") is thicker, with heavier collars, and its steel darker, so the two can be told apart where they cross. The heated pipe (the owner's
card asphalt-tank-piped of 17 Dec 2026) is as thick as the liquid pipe, in pale lagging held by straps, with its heating cable running along it, as the
asphalt tank's own lagged nozzles are painted. Every shape is ours.
"""
import argparse
import hashlib
import sys
from dataclasses import dataclass
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402

OUT = ROOT / 'mods' / 'PhobosChemistry' / 'Common' / 'Textures' / 'Phobos' / 'Chemistry'
PIECES = ROOT / 'mods' / 'PhobosFramework' / 'Common' / 'Textures' / 'Phobos' / 'Plants'
TILE, S = 128, 4
EDGE = TILE // 8  # The game shows a tile from an eighth to seven eighths.
DARK = (24, 24, 26, 255)
UP, RIGHT, DOWN, LEFT = 1, 2, 4, 8
PLAN = (None, (255, 255, 255, 255), None)


@dataclass(frozen=True)
class Pipe:
    """One pipe's shapes, in the atlas's pixels: half its width, its outline, the collar's half width and length, the joint's extra at an end and at a
    corner, and its body, light and shade. PipeMarks in the Framework draws the legs at the widths these give (2 * (half + line), 2 * (half + end))."""
    name: str
    half: int
    line: int
    collar: int
    collar_long: int
    end: int
    corner: int
    fills: tuple
    leg_size: tuple
    straps: int = 0


GAS = Pipe('Gas', 10, 4, 15, 7, 7, 4, ((206, 206, 206, 255), (246, 246, 246, 255), (160, 160, 160, 255)), (64, 56))
LIQUID = Pipe('Liquid', 14, 5, 20, 9, 9, 5, ((150, 152, 156, 255), (196, 198, 202, 255), (104, 106, 110, 255)), (64, 76))
# Pale so the run's good tints it plainly; a strap every 16 pixels of an arm, and the cable along its lower side.
HEATED = Pipe('Heated', 14, 5, 20, 9, 9, 5, ((200, 196, 188, 255), (236, 232, 224, 255), (152, 148, 142, 255)), (64, 76), straps=16)


def arm(pipe, size, fills):
    """One arm, from the middle of a tile to its right edge, as three passes of fills: outline, body, light."""
    image = Image.new('RGBA', (size * S, size * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(image)
    c = size * S // 2
    half, line, collar, long_ = pipe.half, pipe.line, pipe.collar, pipe.collar_long
    body, light, shade = fills
    if body is None:
        d.rectangle((c, c - half * S, size * S, c + half * S - 1), fill=light)
        return image
    d.rectangle((c, c - (half + line) * S, size * S, c + (half + line) * S - 1), fill=DARK)
    d.rectangle((c, c - half * S, size * S, c + half * S - 1), fill=body)
    d.rectangle((c, c - (half - 3) * S, size * S, c - (half - 8) * S), fill=light)
    d.rectangle((c, c + (half - 5) * S, size * S, c + half * S - 1), fill=shade)
    if pipe.straps:
        straps(d, pipe, c, size * S)
    x = (size - EDGE) * S
    d.rectangle((x - long_ * S, c - (collar + line) * S, size * S, c + (collar + line) * S - 1), fill=DARK)
    d.rectangle((x - (long_ - line) * S, c - collar * S, size * S, c + collar * S - 1), fill=body)
    d.rectangle((x - (long_ - line) * S, c - (collar - 4) * S, size * S, c - (collar - 9) * S), fill=light)
    d.rectangle((x - (long_ - line) * S, c + (collar - 6) * S, size * S, c + collar * S - 1), fill=shade)
    return image


def straps(d, pipe, c, end):
    """The heated pipe's lagging straps across an arm, and its heating cable along its lower side, from the tile's middle c (across and along) to the end."""
    half = pipe.half
    d.rectangle((c, c + (half - 9) * S, end, c + (half - 7) * S - 1), fill=DARK)
    x = c + pipe.straps * S // 2
    while x + 2 * S <= end:
        d.rectangle((x, c - half * S, x + 2 * S - 1, c + half * S - 1), fill=DARK)
        x += pipe.straps * S


def tile(pipe, bits, fills, size=TILE):
    image = Image.new('RGBA', (size * S, size * S), (0, 0, 0, 0))
    right = arm(pipe, size, fills)
    up = right.rotate(90)
    # Mirrored, not turned, so the light falls on the same side all along a pipe.
    for bit, one in ((RIGHT, right), (UP, up), (LEFT, right.transpose(Image.FLIP_LEFT_RIGHT)), (DOWN, up.transpose(Image.FLIP_TOP_BOTTOM))):
        if bits & bit:
            image.alpha_composite(one)
    d = ImageDraw.Draw(image)
    c = size * S // 2
    half = pipe.half
    straight = bits in (UP | DOWN, LEFT | RIGHT)
    if fills[0] is None:
        d.rectangle((c - half * S, c - half * S, c + half * S - 1, c + half * S - 1), fill=fills[1])
    elif not straight:
        # A corner, a branch or an end: a round joint over the arms' raw ends.
        r = (half + (pipe.end if bits in (0, UP, RIGHT, DOWN, LEFT) or bits.bit_count() > 2 else pipe.corner)) * S
        d.ellipse((c - r, c - r, c + r, c + r), fill=DARK)
        r -= pipe.line * S
        d.ellipse((c - r, c - r, c + r, c + r), fill=fills[0])
        d.ellipse((c - r * 0.62, c - r * 0.68, c + r * 0.1, c - r * 0.02), fill=fills[1])
    return image.convert('RGBa').resize((size, size), Image.LANCZOS).convert('RGBA')


def atlas(pipe, fills):
    """Tile i is in column i % 4 and row i // 4 counted from the bottom, as the game reads it."""
    sheet = Image.new('RGBA', (TILE * 4, TILE * 4), (0, 0, 0, 0))
    for bits in range(16):
        sheet.paste(tile(pipe, bits, fills), ((bits % 4) * TILE, (3 - bits // 4) * TILE))
    return sheet


def leg(pipe):
    """A bare length of pipe, to be drawn as long as it must be, and the joint at its corner: from a machine's painted flange to the pipe."""
    half, line = pipe.half, pipe.line
    plain = Image.new('RGBA', (32 * S, 2 * (half + line) * S), DARK)
    d = ImageDraw.Draw(plain)
    for low, high, fill in ((-half, half, pipe.fills[0]), (-(half - 3), -(half - 8), pipe.fills[1]), (half - 5, half, pipe.fills[2])):
        d.rectangle((0, (half + line + low) * S, plain.width, (half + line + high) * S - 1), fill=fill)
    if pipe.straps:
        mid = (half + line) * S
        d.rectangle((0, mid + (half - 9) * S, plain.width, mid + (half - 7) * S - 1), fill=DARK)
        for x in range(pipe.straps * S // 2, plain.width - 2 * S, pipe.straps * S):
            d.rectangle((x, mid - half * S, x + 2 * S - 1, mid + half * S - 1), fill=DARK)
    joint = tile(pipe, 0, pipe.fills)
    box = joint.getbbox()
    return plain.resize(pipe.leg_size, Image.LANCZOS), joint.crop((box[0] - 1, box[1] - 1, box[2] + 1, box[3] + 1)).resize((64, 64), Image.LANCZOS)


def pictures(pipe, out):
    """Every picture of one pipe: where it goes, its name and what it is."""
    icon = tile(pipe, RIGHT | DOWN, pipe.fills).crop((EDGE, EDGE, TILE, TILE)).resize((128, 128), Image.LANCZOS)
    plain, joint = leg(pipe)
    what = pipe.name.lower() + ' pipe'
    prefix = '' if pipe is GAS else pipe.name
    return ((PIECES, prefix + 'PipeLeg', plain, f"A length of {what}, drawn from a machine's flange to the pipe beside it."),
            (PIECES, prefix + 'PipeJoint', joint, 'The joint at the corner of such a length.'),
            (out, f'Linked/{pipe.name}Pipe_Atlas', atlas(pipe, pipe.fills), f'The {what}, sixteen tiles for the game to join and to tint with its good.'),
            (out, f'Linked/{pipe.name}Pipe_Blueprint_Atlas', atlas(pipe, PLAN), f'The {what} as planned.'),
            (out, f'UI/{pipe.name}Pipe', icon, f"The {what}'s button."))


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--out', type=Path, default=OUT)
    parser.add_argument('--only', choices=('gas', 'liquid', 'heated'))
    args = parser.parse_args(argv)
    for pipe in (GAS, LIQUID, HEATED):
        if args.only and args.only != pipe.name.lower():
            continue
        for out, name, picture, what in pictures(pipe, args.out):
            path = out / (name + '.png')
            path.parent.mkdir(parents=True, exist_ok=True)
            picture.save(path, optimize=True)
            art_paths.record_path(path.with_name(path.stem + '.record.md')).write_text(
                f'# {path.stem}\n\nDrawn by `scripts/art/draw_gas_pipe.py`, every shape from that script: no AI and no other picture. {what}\n\n'
                f'- `{path.name}`: SHA-256 `{hashlib.sha256(path.read_bytes()).hexdigest()}`\n', encoding='utf-8', newline='\n')
            print('drew', path)
    return 0


if __name__ == '__main__':
    sys.exit(main())
