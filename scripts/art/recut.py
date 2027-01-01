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

A vehicle's picture ("kind": "vehicle") was drawn in its own greys and paint, or recoloured, after it was cut, so only its edge is taken from the painting: its colours and its
paint mask stay as the picture it replaced had them. Its east and south are its north turned. Beside gaps, holes and was it holds:

    place   the scale, offset and canvas that set the painting down on the vehicle's picture
    fit     for a part moved into a place of its own: the box of the painting, and the box it goes into
    over    the picture it replaced, and its paint mask, as git keeps them (blob IDs)
    reach   how many pixels the new edge may pass the old one
    painted that the rule for a picture with a paint mask made it, though it has none (only its dark outline comes from the painting)
    joint   rows at the top, of an articulated half, that stay as they were split
    icon    that its small icon is made from it too
    (gaps "own": the part has its own transparency, and only the holes named change)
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
import export_vehicle  # noqa: E402
import painted_cutaway  # noqa: E402

CLOSE = 0.01  # Mean difference, 0 to 255, under which two pictures are the same: another Pillow or SciPy may round a pixel otherwise (authored).
# A vehicle's new edge laid on its shipped picture, in pixels and brightness (authored, 1 Jan 2027, from 28 pictures looked at before and after).
REACH, KEPT_FROM_EDGE, RING = 2, 3, 2.3  # How far past the old outline; paint farther than this from an edge stays; the outermost ring of a picture with no paint mask.
PALER, WARM = 30, 90  # In that ring the painting's pixel replaces one this much paler, unless the painting is this orange: the farm machines were recoloured after cutting.
ICON = 64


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


def _placed(cut, how):
    """A cut painting set down on the vehicle's picture, as export_vehicle set it."""
    if how.get('fit'):
        box, (left, top, right, bottom) = how['fit']['box'], how['fit']['into']
        part, width, height = cut.crop(tuple(box)), right - left, bottom - top
        scale = min(width / part.width, height / part.height)
        part = part.convert('RGBa').resize((round(part.width * scale), round(part.height * scale)), Image.LANCZOS).convert('RGBA')
        cut = Image.new('RGBA', cut.size, (0, 0, 0, 0))
        cut.alpha_composite(part, (left + (width - part.width) // 2, top + (height - part.height) // 2))
    place = how['place']
    return export_vehicle.place(cut, place['scale'], tuple(place['offset']), tuple(place['canvas']))


def edged(old, new, mask=None, reach=REACH, painted=False):
    """The old picture with the new one's edge, and its paint mask to match. Two cuts of one painting can lie half a pixel apart, so they are never mixed pixel by pixel across
    the picture (a thin bar came out speckled): the old pixels stay but for the edge."""
    distance = ndimage.distance_transform_edt
    was, now = np.asarray(old).astype(float), np.asarray(new).astype(float)
    solid, alpha = was[..., 3], now[..., 3].copy()
    alpha[distance(solid < 8) > reach] = 0
    alpha = np.where((now[..., :3].min(2) > 150) & (solid < 200) & (alpha > solid), solid, alpha)  # White the old cut had opened as a gap stays open.
    edge = np.minimum(distance(np.pad(alpha >= 250, 1))[1:-1, 1:-1], distance(np.pad(solid >= 250, 1))[1:-1, 1:-1])
    light = now[..., :3].max(2)
    inside = (edge > KEPT_FROM_EDGE) & (solid >= 250) & (alpha >= 250)
    if mask is None and not painted:
        ring = distance(np.pad((solid >= 128) & (alpha >= 128), 1))[1:-1, 1:-1] <= RING
        kept = (solid >= 250) & ~(ring & (was[..., :3].max(2) - light > PALER)) | (now[..., 0] - now[..., 2] > WARM) & (solid >= 128)
    else:
        kept = inside | (solid >= 230) & (light > 110) & (alpha >= 230)
    rgb, alpha = np.where(kept[..., None], was[..., :3], now[..., :3]), np.where(inside, solid, alpha)
    rgb[alpha == 0] = 0
    if mask is not None:
        paint = np.asarray(mask).copy()
        paint[~kept] = 0  # A new outline takes no paint.
        mask = Image.fromarray(paint, mask.mode)
    return Image.fromarray(np.dstack([rgb, alpha]).round().astype(np.uint8), 'RGBA'), mask


def icon_of(picture):
    """The small icon export_vehicle makes of a body."""
    small = picture.crop(picture.getbbox())
    longest = max(small.size)
    small = small.convert('RGBa').resize((round(small.width * ICON / longest), round(small.height * ICON / longest)), Image.LANCZOS).convert('RGBA')
    icon = Image.new('RGBA', (ICON, ICON), (0, 0, 0, 0))
    icon.alpha_composite(small, ((ICON - small.width) // 2, (ICON - small.height) // 2))
    return icon


def redo_vehicle(record, master, old, mask=None):
    """The north picture, its paint mask (None without one) and its icon (None unless the record asks), from the opened painting and the picture to mend."""
    how = record['recut']
    holes = [tuple(point) for point in how.get('holes', ())]
    if how['gaps'] == 'own':
        rgba = np.asarray(cut_sheet.solid_edged(master)).astype(np.float32)
        colours = np.asarray(master.convert('RGB')).astype(np.float32)
        labels, _ = ndimage.label(colours.min(axis=2) > painted_cutaway.WHITE_FROM)
        alpha, rgb = painted_cutaway.faded(colours, np.isin(labels, [labels[y, x] for x, y in holes]))
        rgba[alpha < 1, :3] = rgb[alpha < 1]
        rgba[..., 3] *= alpha
        gaps = np.dstack([rgba[..., :3], 255 * (alpha < 1)])
        new, gaps = (_placed(Image.fromarray(a.round().astype(np.uint8), 'RGBA'), how) for a in (rgba, gaps))
        pixels, opened = np.asarray(old).copy(), np.asarray(gaps)[..., 3] > 6
        pixels[opened] = np.asarray(new)[opened]
        return Image.fromarray(pixels, 'RGBA'), mask, None
    new = _placed(painted_cutaway.cut(master, how['gaps'], holes, spaces=False)[0], how)
    north, mask = edged(old, new, mask, how.get('reach', REACH), how.get('painted', False))
    if how.get('joint'):
        pixels, before = np.asarray(north).copy(), np.asarray(old)
        rows = int(np.nonzero(before[..., 3] > 8)[0].min()) + how['joint']
        pixels[:rows] = before[:rows]
        north = Image.fromarray(pixels, 'RGBA')
    if not how.get('icon'):
        return north, mask, None
    own = np.asarray(new).copy()
    own[..., 3] = np.asarray(north)[..., 3]
    own[own[..., 3] == 0] = 0
    return north, mask, icon_of(Image.fromarray(own, 'RGBA'))


def vehicle_records():
    """The shipped north picture of every vehicle picture cut again, with its record."""
    for path in art_paths.shipped_records('*.export.json'):
        text = path.read_text(encoding='utf-8')
        if '"recut"' in text:
            record = json.loads(text)
            if record['recut'].get('kind') == 'vehicle':
                yield record['recut']['target'], record


def mend_staged(folder):
    """Every vehicle picture under a folder of fresh exports whose shipped one was cut again, mended the same way, so a later export keeps its clean edge. Returns their names."""
    staged, mended = {path.name: path for path in Path(folder).rglob('*_north.png')}, []
    for target, record in vehicle_records():
        north = staged.get(Path(target).name)
        master = painting(record) if north else None
        if master is None:
            continue
        name, paint = north.name[:-len('_north.png')], north.with_name(north.stem + 'm.png')
        with Image.open(north) as old, Image.open(paint if paint.is_file() else north) as mask:
            picture, mask, icon = redo_vehicle(record, master, old.convert('RGBA'), mask.copy() if paint.is_file() else None)
        export_vehicle.write_facings(picture, north.parent, name)
        if mask is not None:
            export_vehicle.write_facings(mask, north.parent, name, 'm')
        if icon is not None:
            icon.save(north.with_name(f'{name}_icon.png'), optimize=True)
        mended.append(name)
    return mended


def _blob(number):
    """A file as git keeps it, opened; None when this copy of the repository has no such file."""
    done = subprocess.run(['git', 'cat-file', 'blob', number], cwd=ROOT, capture_output=True)
    return Image.open(BytesIO(done.stdout)) if done.returncode == 0 else None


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
    source, known = (record.get(key) or record[other] for key, other in (('source', 'master'), ('source_sha256', 'master_sha256')))
    here = resolve(source)
    if here and hashlib.sha256(here.read_bytes()).hexdigest() == known:
        return Image.open(here)
    for blob in _archived().get(Path(source).name, ()):
        data = subprocess.run(['git', 'cat-file', 'blob', blob], cwd=ROOT, capture_output=True).stdout
        if hashlib.sha256(data).hexdigest() == known:
            return Image.open(BytesIO(data))
    return None


def _apart(made, path):
    """How far a picture is from a shipped one: the mean difference, 0 to 255."""
    with Image.open(path) as shipped:
        if made.size != shipped.size:
            return 255.0
        return float(np.abs(np.asarray(made.convert('RGBA').convert('RGBa')).astype(float) - np.asarray(shipped.convert('RGBA').convert('RGBa'))).mean())


def _vehicle_apart(record, master):
    """The farthest any of a vehicle's shipped pictures is from what its record makes: each facing, its paint mask and its icon. None when git here lacks the old picture."""
    how = record['recut']
    north = ROOT / how['target']
    old, mask = _blob(how['over']['picture']), _blob(how['over']['mask']) if how['over'].get('mask') else None
    if old is None or (how['over'].get('mask') and mask is None):
        return None
    picture, mask, icon = redo_vehicle(record, master, old.convert('RGBA'), mask)
    stem = north.name[:-len('_north.png')]
    apart = [_apart(icon, north.with_name(f'{stem}_icon.png'))] if icon is not None else []
    for made, suffix in ((picture, ''), (mask, 'm')):
        for facing, turn in export_vehicle.FACINGS.items():
            if made is not None:
                apart.append(_apart(made if turn is None else made.transpose(turn), north.with_name(f'{stem}_{facing}{suffix}.png')))
    return max(apart)


def _compared(path):
    record = json.loads(Path(path).read_text(encoding='utf-8'))
    vehicle = record['recut'].get('kind') == 'vehicle'
    target, master = record['recut']['target'] if vehicle else record['target'], painting(record)
    if master is None:
        return target, None
    return target, _vehicle_apart(record, master) if vehicle else _apart(redo(record, master), ROOT / target)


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
