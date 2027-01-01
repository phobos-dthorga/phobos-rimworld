"""Turn a painted machine, cut open and with its hollow spaces filled in flat magenta, into the picture a building's window shows.

    python scripts/art/painted_cutaway.py REQUEST.json NAME=TRY [--width 1536]

ship_picks.py and bench.py put call it for a request entry whose art_plan.cut is "painted_cutaway", at its art_plan.pixels (17 Dec 2026).

The magenta spaces become clear, so what is in them (fire, stones, levels, glow) is drawn live behind the picture and can never spill
over its walls (docs/development/building-systems.md, "How it should look"). The white outside becomes clear too, and white the machine
shuts in, such as between a pipe and a wall. It prints each space as a box, in shares of the picture from its top left, for the plant's
view in XML, and writes the picture where the request's art_plan.ships_as says, with its records. The master is never changed.
"""
import argparse
import datetime as _dt
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import ship_picks  # noqa: E402

# Every figure here is authored, from the kiln's three paintings (3 Dec 2026) and the other machines' four (4 Dec 2026).
KEY_FROM, KEY_FULL = 0.12, 0.72  # How magenta a pixel must be to begin clearing, and to be wholly clear.
WHITE_FROM = 238  # Background white, in every channel.
SHUT_IN_SHARE, SHUT_IN_WHITE = 0.00006, 249  # White the machine shuts in, as between a pump's feet, is background from this share of the picture and this pale; the rest is shine on paint.
# A gap is told from a shine by its edge (1 Jan 2027, the boron line's pale machines: brightness alone cut their shafts and domes open and left gaps white): the outline meets a gap
# at once, and a shine fades out through grey. Measured on twelve paintings: every true gap 0.98 or more, and everything else thinner than this or less.
OUTLINE_BELOW, OUTLINE_REACH, GAP_EDGE, GAP_THICK, GAP_FLAT, GAP_LEAST = 95, 3, 0.95, 2.5, 0.3, 100
# How far the outline's fade into the paper reaches, and how dark it is when it is all outline (1 Jan 2027: kept solid, that fade was a hair of white round every machine).
FADE_REACH, FADE_SOLID = 5, 70
SPACE_SHARE = 0.001  # A magenta patch this large is a space to draw in; less is a gap in a grate.
DEFAULT_WIDTH = 1536  # Pixels wide a picture ships when its request names no size: the machines' windows (3 and 4 Dec 2026).


def spaces_in(clear, least):
    """The boxes of the clear spaces, left to right, as (left, top, right, bottom) in pixels."""
    labels, _ = ndimage.label(clear > 0.9)
    boxes = []
    for number, (rows, columns) in enumerate(ndimage.find_objects(labels), 1):
        if (labels[rows, columns] == number).sum() >= least:
            boxes.append((columns.start, rows.start, columns.stop, rows.stop))
    return sorted(boxes)


def outlined(a, labels, number, box, paper):
    """Whether a white patch is a gap onto the background: the dark outline meets it nearly all round, it is more than a hairline, and it is the paper's own flat white."""
    reach = OUTLINE_REACH + 1
    rows, columns = (slice(max(0, side.start - reach), side.stop + reach) for side in box)
    patch, near = labels[rows, columns] == number, a[rows, columns]
    if ndimage.distance_transform_edt(np.pad(patch, 1)).max() < GAP_THICK or (np.abs(near[patch] - paper).max(axis=1) <= 4).mean() < GAP_FLAT:
        return False
    edge = patch & ~ndimage.binary_erosion(patch, border_value=1)
    return not edge.any() or (ndimage.minimum_filter(near.max(axis=2), 2 * OUTLINE_REACH + 1)[edge] < OUTLINE_BELOW).mean() >= GAP_EDGE


def faded(a, outside):
    """The alpha and the colour of the outline where it fades into the white outside: followed inward from the outside for as long as it darkens, so it ends on the outline and never
    reaches what lies within. Each of its pixels is so much paper and so much outline: the paper is taken out of its colour, and as much of it is clear."""
    light = a.min(axis=2)
    alpha, rgb = np.where(outside, 0.0, 1.0), a.copy()
    edge, before = outside, np.where(outside, 255.0, -1.0)
    cross = ndimage.generate_binary_structure(2, 1)
    for _ in range(FADE_REACH):
        reached = ndimage.maximum_filter(np.where(edge, before, -1.0), footprint=cross)
        following = (alpha == 1) & ~outside & ~edge & (reached >= 0) & (light < reached - 3) & (light > FADE_SOLID)
        if not following.any():
            break
        share = (WHITE_FROM - light[following]) / (WHITE_FROM - FADE_SOLID)
        alpha[following] = np.clip(share, 0, 0.999)
        rgb[following] = np.clip((a[following] - 255 * (1 - share[:, None])) / np.maximum(share[:, None], 0.05), 0, FADE_SOLID)
        edge, before = following, np.where(following, light, -1.0)
    return alpha, rgb


def cut(master, shut_in=True, holes=(), spaces=True, keeps=()):
    """The picture with its spaces and its outside clear, and the spaces' boxes. With shut_in False, white the thing shuts in is its own.
    `holes` are points of the master in white it shuts in that is background all the same, though too grey or too small to tell.
    With shut_in 'outlined', white is background only where the outline meets it (see `outlined`), whether it is shut in or runs off the picture's edge as a pipe's shine does.
    With shut_in 'outer' it is the same, and all white the thing shuts in is its own but `holes`: for paper, enamel or a dish, ringed by an outline as a gap is.
    With spaces False nothing magenta is cut, for a thing with no hollow in it and red or pink paint of its own.
    `keeps` are boxes (left, top, right, bottom) whose white is the thing's own though it joins the outside, as the shine of a pipe that ends in the open does."""
    a = np.asarray(master.convert('RGB')).astype(np.float32)
    count = a.shape[0] * a.shape[1]
    magenta = np.clip((np.minimum(a[..., 0], a[..., 2]) - a[..., 1]) / 235, 0, 1)
    space = np.clip((magenta - KEY_FROM) / (KEY_FULL - KEY_FROM), 0, 1) * bool(spaces)
    white = a.min(axis=2) > WHITE_FROM
    for left, top, right, bottom in keeps:
        white[top:bottom, left:right] = False
    labels, patches = ndimage.label(white)
    edge = set(np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]]))) - {0}
    sizes = ndimage.sum_labels(white, labels, range(patches + 1))
    pale = ndimage.mean(a.mean(axis=2), labels, range(patches + 1))
    named = {labels[y, x] for x, y in holes}
    if shut_in in ('outlined', 'outer'):
        paper = np.median(a[np.isin(labels, list(edge))], axis=0)
        boxes = ndimage.find_objects(labels)
        outer = max(edge, key=lambda n: sizes[n], default=0)
        background = [n for n in range(1, patches + 1) if n == outer or n in named or ((shut_in == 'outlined' or n in edge) and sizes[n] >= GAP_LEAST and outlined(a, labels, n, boxes[n - 1], paper))]
    else:
        background = [n for n in range(1, patches + 1) if n in edge or n in named or (shut_in and sizes[n] >= SHUT_IN_SHARE * count and pale[n] >= SHUT_IN_WHITE)]
    outside = np.isin(labels, background)
    if shut_in in ('outlined', 'outer'):
        alpha, rgb = faded(a, outside)
        soft = space > 0
        rgb[soft] = np.minimum(a[soft], a[soft][:, 1:2] * 1.02 + 2)
        picture = Image.fromarray(np.dstack([rgb, alpha * (1 - space) * 255]).round().astype(np.uint8), 'RGBA')
        return picture, spaces_in(space, SPACE_SHARE * count)
    # The rim beside white is the dark outline mixed with white: clear by how light it is, with the white taken out of what stays.
    rim = ndimage.binary_dilation(outside, iterations=2) & ~outside
    alpha = (1 - space) * np.where(outside, 0, np.where(rim, 1 - a.min(axis=2) / 255, 1))
    soft = (space > 0) | rim
    grey = np.minimum(a[soft], a[soft][:, 1:2] * 1.02 + 2)  # Outlines are near black, so a mixed pixel is grey at most.
    rgb = a.copy()
    rgb[soft] = grey
    picture = Image.fromarray(np.dstack([rgb, alpha * 255]).round().astype(np.uint8), 'RGBA')
    return picture, spaces_in(space, SPACE_SHARE * count)


def shares(box, size):
    """A box as shares of the picture: x, y, width and height from the top left."""
    left, top, right, bottom = box
    return [round(left / size[0], 4), round(top / size[1], 4), round((right - left) / size[0], 4), round((bottom - top) / size[1], 4)]


def picture_of(master, width=None, shut_in=True, holes=(), keeps=()):
    """The cut picture shrunk to `width` (none: as drawn), and its spaces' boxes in shares of the master. Shrunk premultiplied, so no
    magenta or white bleeds into an edge. The Picks page's card and the shipped picture are both made here, so they are one picture."""
    picture, boxes = cut(master, shut_in, holes, keeps=keeps)
    if width and width < picture.width:
        height = round(picture.height * width / picture.width)
        picture = picture.convert('RGBa').resize((width, height), Image.LANCZOS).convert('RGBA')
    return picture, [shares(box, master.size) for box in boxes]


def width_for(entry, master_size, size=None):
    """How wide a picture ships: `size`, else its entry's art_plan.pixels, counted along the shorter side as export_sprite.py counts it,
    turned into a width; DEFAULT_WIDTH when neither is given (the machines' windows of 3 and 4 Dec 2026 shipped at it)."""
    size = size or (entry.get('art_plan') or {}).get('pixels')
    return round(int(size) * master_size[0] / min(master_size)) if size else DEFAULT_WIDTH


def shut_in_of(entry):
    """Whether white the thing shuts in is background (art_plan.white_goods says it is the thing's own, as cut_sheet.py reads it;
    art_plan.gaps 'outlined', that it is where the outline meets it: for pale or polished things)."""
    plan = entry.get('art_plan') or {}
    return plan.get('gaps') or not plan.get('white_goods')


def named_in(entry, pick):
    """What a request names by hand for one try: its holes and its keeps, as picture_of takes them."""
    return {key: entry.get(key, {}).get(str(pick), ()) for key in ('holes', 'keeps')}


def ship(entry, pick, request, source, size=None, width=None):
    """Cuts one picked try and writes it where it ships, at art_paths.landing (under D'thorga Companion's out folder while bench.py
    puts a pick in), with its export.json and record. `request` is the request file's place in the repository. Returns the place it
    ships and the spaces found."""
    target = ROOT / ship_picks.target_of(entry, pick)
    landed = art_paths.landing(target)
    with Image.open(source) as master:
        width = width or width_for(entry, master.size, size)
        picture, found = picture_of(master, width, shut_in_of(entry), **named_in(entry, pick))
    landed.parent.mkdir(parents=True, exist_ok=True)
    picture.save(landed, optimize=True)
    record = {
        'target': target.relative_to(ROOT).as_posix(), 'source': Path(source).resolve().relative_to(ROOT).as_posix(),
        'source_sha256': ship_picks.sha(source), 'target_sha256': ship_picks.sha(landed), 'size': list(picture.size),
        'spaces': found, 'date': _dt.datetime.now().isoformat(timespec='seconds'),
        'tool': 'painted_cutaway.py: magenta spaces and background white to alpha',
    }
    art_paths.record_path(target.with_suffix('.export.json')).write_text(json.dumps(record, indent=2) + '\n', encoding='utf-8')
    made = json.loads(Path(source).with_suffix('.json').read_text(encoding='utf-8'))
    text = ship_picks.record_text(entry['name'], pick, entry, request, made, Path(source), landed, width)
    text = text.replace('Exported by `scripts/art/export_sprite.py`', 'Cut by `scripts/art/painted_cutaway.py`').replace(
        ' after the background AI had looked at the master, by `scripts/art/ship_picks.py`.',
        ' wide: its magenta spaces and the white outside are clear, by colour alone.')
    base = target.with_suffix('')
    art_paths.record_path(base.with_name(base.name + '.record.md')).write_text(text, encoding='utf-8')
    return target, found


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('request')
    parser.add_argument('pick', metavar='NAME=TRY')
    parser.add_argument('--width', type=int, help=f"pixels wide; by default from the entry's art_plan.pixels, else {DEFAULT_WIDTH}")
    args = parser.parse_args(argv)
    request_file = Path(args.request).resolve()
    name, pick = args.pick.split('=', 1)
    entry = next(e for e in json.loads(request_file.read_text(encoding='utf-8')) if e['name'] == name)
    source = request_file.parent.parent / 'generated' / name / f'{name}-{pick}.png'
    target, found = ship(entry, pick, request_file.relative_to(ROOT).as_posix(), source, width=args.width)
    with Image.open(art_paths.landing(target)) as shipped:
        print('wrote', target.relative_to(ROOT).as_posix(), shipped.size)
    for space in found:
        print('space', *space)
    return 0


if __name__ == '__main__':
    sys.exit(main())
