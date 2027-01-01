"""Cut a picture that holds several separate objects in a grid into one picture each, as the request's art_plan.pieces says.

    python scripts/art/cut_sheet.py REQUEST.json NAME=TRY [--only PIECE] [--to FOLDER] [--chosen "HOW."]

art_plan.sheet is [columns, rows] and art_plan.pieces lists the objects left to right, top to bottom: each {"name", "ships_as", "size"} with its longer side in
pixels, or null for one nobody wants. Colours are cut as painted_cutaway.py cuts them: white outside, and flat magenta spaces, become clear. White shut in by an object
(a ring's hole) goes too, unless art_plan.white_goods is true, as for things that are white themselves. With "square": true a piece is centred in a square, as the
game's items are, or in a larger one of that many pixels; with "canvas": [width, height] it is centred in that instead, as a long bridge is; "middle" is how far down the piece, as a share, the square's middle falls (a valve's pipe, not its lever); "clear" is a box, in shares of the piece, to leave out, where something of the machine lies over it; "turn" turns the piece that many degrees clockwise (90, 180
or 270), where it lies on its machine another way than it was drawn. With art_plan.cut "ai" the sheet is cut as the sprite exporter cuts a master, through the
background AI's masks, for a sheet whose background came out dark rather than white (run clean_backgrounds.py masks first). A sheet the generator made
transparent itself (13 Dec 2026: gpt-image-2 chose it for the rocket fuel goods) is cut by its own alpha, whatever art_plan.cut says. --to writes them all in a folder for looking at, with no records. --chosen says how the try was chosen where the owner did not pick it on the Picks page,
in place of the record's words that they did. The master is never changed.
"""
import argparse
import datetime as _dt
import json
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import painted_cutaway  # noqa: E402
import ship_picks  # noqa: E402

FAINT = 24  # Alpha under this is dust left by the cut, and no part of an object's edge.
GLOW_BELOW, SOLID_FROM = 40, 250  # Of a sheet with its own transparency: alpha under the first is a glow round the thing, and from the second is the thing itself.
CRUMBS = 5  # Shapes this many pixels apart, twice over, are one object.


def objects(picture, columns, rows):
    """What is in each square of the grid, left to right, top to bottom; None for an empty one. A shape belongs to the square its middle is in, as a painter keeps no
    exact lines, and its crumbs go with it."""
    alpha = np.asarray(picture)[..., 3]
    labels, count = ndimage.label(ndimage.binary_dilation(alpha >= FAINT, iterations=CRUMBS))
    squares = [[] for _ in range(columns * rows)]
    for number, (down, across) in enumerate(ndimage.find_objects(labels), 1):
        column = min(columns - 1, (across.start + across.stop) * columns // (2 * picture.width))
        row = min(rows - 1, (down.start + down.stop) * rows // (2 * picture.height))
        squares[row * columns + column].append(number)
    found = []
    for numbers in squares:
        own = np.asarray(picture).copy()
        own[..., 3] = np.where(np.isin(labels, numbers), alpha, 0)
        bounds = Image.fromarray((own[..., 3] >= FAINT).astype(np.uint8) * 255).getbbox()
        found.append(Image.fromarray(own).crop(bounds) if bounds else None)
    return found


def transparent(source):
    """The sheet itself, where the generator gave it a real transparent background: more than a fifth of it fully clear."""
    picture = Image.open(source)
    if picture.mode != 'RGBA':
        return None
    alpha = np.asarray(picture)[..., 3]
    return solid_edged(picture) if (alpha == 0).mean() > 0.2 else None


def solid_edged(picture):
    """The picture without the faint glow a generator leaves round a thing, and with its soft edge in the colour of the solid edge beside it: both showed as a pale rim on dark
    ground (1 Jan 2027)."""
    a = np.asarray(picture).astype(np.float32)
    alpha = np.clip((a[..., 3] - GLOW_BELOW) / (SOLID_FROM - GLOW_BELOW), 0, 1)
    nearest = ndimage.distance_transform_edt(a[..., 3] < SOLID_FROM, return_distances=False, return_indices=True)
    return Image.fromarray(np.dstack([a[..., :3][tuple(nearest)], alpha * 255]).round().astype(np.uint8), 'RGBA')


def ai_cut(source):
    """The whole sheet as the sprite exporter cuts a master, at its own size: through the background AI's masks, so a dark background goes as a white one does."""
    with Image.open(source) as master:
        width, height = master.size
    with tempfile.TemporaryDirectory() as folder:
        out = Path(folder) / 'sheet.png'
        subprocess.run([sys.executable, str(HERE / 'export_sprite.py'), str(source), str(out), '--size', str(min(width, height)),
                        '--aspect', f'{width}:{height}'], check=True, stdout=subprocess.DEVNULL)
        with Image.open(out) as cut:
            return cut.convert('RGBA').resize((width, height), Image.LANCZOS) if cut.size != (width, height) else cut.convert('RGBA')


def without(part, box):
    """The piece with a box of it, in shares of its width and height, made clear."""
    x, y, w, h = box
    part = part.copy()
    part.paste((0, 0, 0, 0), (round(x * part.width), round(y * part.height), round((x + w) * part.width), round((y + h) * part.height)))
    return part


def sized(part, size, square, middle=0.5, canvas=None):
    """Shrunk premultiplied to its longer side, so no white bleeds into an edge; in a square of that size, or of `square` pixels, or on `canvas`, if it wants one."""
    scale = min(1, size / max(part.size))
    part = part.convert('RGBa').resize([max(1, round(side * scale)) for side in part.size], Image.LANCZOS).convert('RGBA')
    if canvas:
        sheet = Image.new('RGBA', tuple(canvas), (0, 0, 0, 0))
        sheet.paste(part, ((sheet.width - part.width) // 2, (sheet.height - part.height) // 2))
        return sheet
    if not square:
        return part
    side = size if square is True else square
    canvas = Image.new('RGBA', (side, side), (0, 0, 0, 0))
    top = (side - part.height) // 2 if middle == 0.5 else round(side / 2 - part.height * middle)
    if top < 0 or top + part.height > side:
        raise SystemExit(f'a piece {part.height} high does not fit a square of {side} with its middle at {middle}')
    canvas.paste(part, ((side - part.width) // 2, top))
    return canvas


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('request')
    parser.add_argument('pick', metavar='NAME=TRY')
    parser.add_argument('--only')
    parser.add_argument('--to', type=Path)
    parser.add_argument('--chosen', metavar='SENTENCE', help="how the try was chosen, where the owner did not pick it on the Picks page")
    args = parser.parse_args(argv)
    request_file = Path(args.request).resolve()
    name, pick = args.pick.split('=', 1)
    entry = next(e for e in json.loads(request_file.read_text(encoding='utf-8')) if e['name'] == name)
    plan = entry['art_plan']
    source = request_file.parent.parent / 'generated' / name / f'{name}-{pick}.png'
    own = transparent(source)
    picture = own if own is not None else ai_cut(source) if plan.get('cut') == 'ai' else painted_cutaway.cut(Image.open(source), shut_in=painted_cutaway.shut_in_of(entry), spaces=plan.get('spaces', True))[0]
    parts = objects(picture, *plan['sheet'])
    if len(plan['pieces']) != len(parts):
        raise SystemExit(f'{name} has {len(parts)} squares and art_plan.pieces names {len(plan["pieces"])}')
    made = json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
    how = 'by its own transparency' if own is not None else "through the background AI's masks" if plan.get('cut') == 'ai' else 'by colour alone'
    for number, (piece, part) in enumerate(zip(plan['pieces'], parts), 1):
        if piece is None or (args.only and args.only != piece['name']):
            continue
        if part is None:
            raise SystemExit(f'square {number} is empty, and should hold {piece["name"]}')
        if piece.get('clear'):
            part = without(part, piece['clear'])
        if piece.get('turn'):
            part = part.rotate(-piece['turn'], expand=True)
        picture = sized(part, piece['size'], piece.get('square', False), piece.get('middle', 0.5), piece.get('canvas'))
        if args.to:
            args.to.mkdir(parents=True, exist_ok=True)
            picture.save(args.to / (piece['name'] + '.png'))
            continue
        target = ROOT / piece['ships_as']
        target.parent.mkdir(parents=True, exist_ok=True)
        picture.save(target, optimize=True)
        record = {
            'target': piece['ships_as'], 'source': source.relative_to(ROOT).as_posix(), 'source_sha256': ship_picks.sha(source), 'target_sha256': ship_picks.sha(target),
            'size': list(picture.size), 'square': number, 'date': _dt.datetime.now().isoformat(timespec='seconds'), 'tool': f'cut_sheet.py: one object of a sheet, {how}',
        }
        art_paths.record_path(target.with_suffix('.export.json')).write_text(json.dumps(record, indent=2) + '\n', encoding='utf-8')
        text = ship_picks.record_text(name, pick, entry, request_file.relative_to(ROOT).as_posix(), made, source, target, piece['size'])
        text = text.replace('Exported by `scripts/art/export_sprite.py`', f'Object {number} of its sheet, cut by `scripts/art/cut_sheet.py`').replace(
            ' after the background AI had looked at the master, by `scripts/art/ship_picks.py`.', f' on its longer side, {how}.')
        if args.chosen:
            text = text.replace(f'Picked by the owner on the Picks page (try {pick}).', args.chosen)
        if piece.get('turn'):
            text += f"\nTurned {piece['turn']} degrees clockwise after cutting: {piece.get('turn_why', 'it lies that way on its machine')}.\n"
        base = target.with_suffix('')
        art_paths.record_path(base.with_name(base.name + '.record.md')).write_text(text, encoding='utf-8')
        print('wrote', piece['ships_as'], picture.size)
    return 0


if __name__ == '__main__':
    sys.exit(main())
