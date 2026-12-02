"""A build-menu icon for a building the game draws in two parts, a stand and a head that turns (3 Dec 2026: the microwave dishes, the tracking beams).

    python scripts/art/stack_icon.py STAND.png HEAD.png OUT.png --stand-cells 2 --head-cells 1.9 --offset 0,0.04 --angle 45 [--size 128]

The game's own icon for such a building is its stand alone. This lays the shipped head over the shipped stand as the Def has the game
draw them: the sizes and the offset are the Def's own, in cells (the offset's second number is north). Both parts are our shipped
pictures; nothing is generated. Writes a record under assets/records. Needs Pillow.
"""
import argparse
import hashlib
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
WORK = 512  # Pixels along the stand while it is put together, four times an ordinary icon, so the shrink at the end is clean.


def stack(stand, head, stand_cells, head_cells, offset, angle, size):
    """The head over the stand, turned clockwise by the angle, on a clear square that just holds what they show."""
    cell = WORK / stand_cells
    canvas = Image.new('RGBA', (2 * WORK, 2 * WORK), (0, 0, 0, 0))

    def put(picture, cells, east, north, turn):
        side = round(cells * cell)
        # Turned and scaled premultiplied, so a clear background's colour never bleeds into an edge (export_sprite.py);
        # the canvas grows as it turns, which keeps the corners of a head that fills its picture (the tracking beams).
        part = picture.convert('RGBa').resize((side, side), Image.LANCZOS).rotate(-turn, Image.BICUBIC, expand=True).convert('RGBA')
        canvas.alpha_composite(part, (round(WORK + east * cell - part.width / 2), round(WORK - north * cell - part.height / 2)))

    put(stand, stand_cells, 0, 0, 0)
    put(head, head_cells, offset[0], offset[1], angle)
    left, top, right, bottom = canvas.getchannel('A').getbbox()
    side = max(right - left, bottom - top)
    square = Image.new('RGBA', (side, side), (0, 0, 0, 0))
    square.paste(canvas.crop((left, top, right, bottom)), ((side - right + left) // 2, (side - bottom + top) // 2))
    return square.convert('RGBa').resize((size, size), Image.LANCZOS).convert('RGBA')


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('stand', type=Path)
    parser.add_argument('head', type=Path)
    parser.add_argument('out', type=Path)
    parser.add_argument('--stand-cells', type=float, required=True)
    parser.add_argument('--head-cells', type=float, required=True)
    parser.add_argument('--offset', default='0,0', metavar='EAST,NORTH')
    parser.add_argument('--angle', type=float, default=45, help='how far the head is turned, clockwise from north')
    parser.add_argument('--size', type=int, default=128)
    args = parser.parse_args(argv)
    east, north = (float(part) for part in args.offset.split(','))
    out = args.out.resolve()
    stack(Image.open(args.stand), Image.open(args.head), args.stand_cells, args.head_cells, (east, north), args.angle, args.size).save(out, optimize=True)
    sha = hashlib.sha256(out.read_bytes()).hexdigest()
    parts = ' and '.join(f'`{path.resolve().relative_to(ROOT).as_posix()}`' for path in (args.stand, args.head))
    record = art_paths.record_path(out.with_name(out.stem + '.record.md'))
    record.parent.mkdir(parents=True, exist_ok=True)
    record.write_text(
        f'# {out.stem}\n\nDrawn by script (`scripts/art/stack_icon.py`) from two shipped pictures of ours, {parts}, whose own records say how '
        f'they were made (**AI-generated**): the head, {args.head_cells:g} cells across and turned {args.angle:g} degrees, over the stand, '
        f'{args.stand_cells:g} cells, {east:g} east and {north:g} north of its middle.\n\n- `{out.name}`: SHA-256 `{sha}`\n', encoding='utf-8')
    print('wrote', out.relative_to(ROOT).as_posix())
    return 0


if __name__ == '__main__':
    sys.exit(main())
