"""Cut a shipped picture out of its painting again by the dark outline round it, at the size and place it already has, and do the same again from its record.

    python scripts/art/recut.py check [--only WORDS]   every recut picture made again from its record and compared with the shipped one; writes nothing

On 1 Jan 2027 the owner said yes to 157 older pictures cut again this way. The first cutters told background from shine by brightness, which left a pale line round
the outline, holes in polished metal and white in gaps (docs/modding/mistakes.md, "Polished metal cut away with its white background"). A recut picture's export.json
holds all it takes to make it again, under "recut":

    gaps    "outlined": white is background where the outline meets it. "outer": only the white outside is, as the thing has white of its own (paper, enamel, a dish).
            "own": the sheet has its own transparency, and only its faint glow goes.
    holes   points of the painting in white it shuts in that is background all the same
    frame   the box of the painting the picture shows (left, top, width, height), so nothing drawn on it moves; none for a machine's inside view, which is the whole painting
    sheet, square, canvas, slice   what a sheet of objects or a picture sliced from a taller one also needs
    was     the SHA-256 of the picture it replaced
"""
import argparse
import hashlib
import json
import subprocess
import sys
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from io import BytesIO
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import cut_sheet  # noqa: E402
import painted_cutaway  # noqa: E402

CLOSE = 0.01  # Mean difference, 0 to 255, under which two pictures are the same: another Pillow or SciPy may round a pixel otherwise (authored).


def framed(cut, frame, size):
    """The box of a cut painting that a picture shows, shrunk premultiplied to its size. The box may reach past the painting."""
    left, top, width, height = frame
    canvas = Image.new('RGBA', (width, height), (0, 0, 0, 0))
    canvas.paste(cut, (-left, -top))
    return canvas.convert('RGBa').resize(tuple(size), Image.LANCZOS).convert('RGBA')


def object_of(picture, grid, square, box):
    """One object of a sheet, with its neighbours clear, in the box it was cut in before. A shape belongs to the square its middle is in, as in cut_sheet.objects."""
    columns, rows = grid
    own = np.asarray(picture).copy()
    labels, _ = ndimage.label(ndimage.binary_dilation(own[..., 3] >= cut_sheet.FAINT, iterations=cut_sheet.CRUMBS))
    numbers = []
    for number, (down, across) in enumerate(ndimage.find_objects(labels), 1):
        column = min(columns - 1, (across.start + across.stop) * columns // (2 * picture.width))
        row = min(rows - 1, (down.start + down.stop) * rows // (2 * picture.height))
        if row * columns + column == square - 1:
            numbers.append(number)
    own[..., 3] = np.where(np.isin(labels, numbers), own[..., 3], 0)
    return Image.fromarray(own).crop(tuple(box))


def redo(record, master):
    """The picture a record's "recut" describes, from its opened painting."""
    how, size = record['recut'], record['size']
    gaps, holes = how['gaps'], [tuple(point) for point in how.get('holes', ())]
    if 'sheet' in how:
        cut = cut_sheet.solid_edged(master) if gaps == 'own' else painted_cutaway.cut(master, gaps, holes, spaces=how.get('spaces', False))[0]
        if how.get('frame'):
            cut = framed(cut, how['frame'], how['canvas'])
            cut = cut if cut.size == master.size else cut.resize(master.size, Image.LANCZOS)
        piece = how['sheet']
        part = object_of(cut, piece['grid'], record['square'], piece['box'])
        if piece.get('clear'):
            part = cut_sheet.without(part, piece['clear'])
        if piece.get('turn'):
            part = part.rotate(-piece['turn'], expand=True)
        return cut_sheet.sized(part, piece['size'], piece.get('square', False), piece.get('middle', 0.5))
    if not how.get('frame'):
        return painted_cutaway.picture_of(master, size[0], gaps, holes, [tuple(box) for box in how.get('keeps', ())])[0]
    picture = framed(painted_cutaway.cut(master, gaps, holes, spaces=False)[0], how['frame'], how.get('canvas', size))
    if how.get('slice'):
        first, top, bottom = how['slice']  # Rows above the first hold another part of the same painting; the picture is the rows from top to bottom.
        rows = np.asarray(picture).copy()
        rows[:first] = 0
        picture = Image.fromarray(rows).crop((0, top, picture.width, bottom))
    return picture


@lru_cache(maxsize=1)
def _archived():
    """Every painting on the art-masters branch, by file name."""
    found = {}
    listing = subprocess.run(['git', 'ls-tree', '-r', 'origin/art-masters'], cwd=ROOT, capture_output=True, text=True).stdout
    for line in listing.splitlines():
        about, path = line.split('\t', 1)
        found.setdefault(Path(path).name, []).append(about.split()[2])
    return found


def painting(record):
    """The record's painting, opened: from this PC, else from the art-masters branch; None when neither has it as it was."""
    from clean_backgrounds import resolve
    here = resolve(record['source'])
    if here and hashlib.sha256(here.read_bytes()).hexdigest() == record['source_sha256']:
        return Image.open(here)
    for blob in _archived().get(Path(record['source']).name, ()):
        data = subprocess.run(['git', 'cat-file', 'blob', blob], cwd=ROOT, capture_output=True).stdout
        if hashlib.sha256(data).hexdigest() == record['source_sha256']:
            return Image.open(BytesIO(data))
    return None


def _compared(path):
    record = json.loads(Path(path).read_text(encoding='utf-8'))
    master = painting(record)
    if master is None:
        return record['target'], None
    made = redo(record, master)
    with Image.open(ROOT / record['target']) as shipped:
        if made.size != shipped.size:
            return record['target'], 255.0
        return record['target'], float(np.abs(np.asarray(made.convert('RGBa')).astype(float) - np.asarray(shipped.convert('RGBA').convert('RGBa'))).mean())


def check(only=''):
    """Each recut picture that its record no longer makes, with how far off it is; and how many were compared, and how many have no painting here."""
    paths = [str(p) for p in art_paths.shipped_records('*.export.json') if '"recut"' in p.read_text(encoding='utf-8') and only in p.as_posix()]
    with ProcessPoolExecutor(8) as pool:
        found = list(pool.map(_compared, paths))
    return [(t, off) for t, off in found if off is not None and off > CLOSE], sum(off is not None for _, off in found), sum(off is None for _, off in found)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    commands = parser.add_subparsers(dest='command', required=True)
    checking = commands.add_parser('check', help='make every recut picture again from its record and compare it with the shipped one')
    checking.add_argument('--only', default='', help='only records whose path holds these words')
    args = parser.parse_args(argv)
    wrong, compared, missing = check(args.only)
    for target, off in wrong:
        print(f'differs: {target} (by {off:.2f} of 255 on average)')
    print(f'{compared} recut pictures made again, {len(wrong)} differ, {missing} have no painting here')
    return 1 if wrong else 0


if __name__ == '__main__':
    sys.exit(main())
