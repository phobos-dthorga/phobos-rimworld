"""The strategic submarine's build stages 1 to 3, the owner's picks of 28 Dec 2026 (assets/phobos-submarines/requests/hull-stages-paid.json), as
the pictures her frame draws in place of the game's own frame look once each stage stands (HerStages.xml, PhobosMapStage.graphicData).

    python scripts/art/ship_submarine_stages.py                # all three, as Phobos/Submarines/Stages/*.png, with their records
    python scripts/art/ship_submarine_stages.py --to FOLDER    # only to look at: no records, nothing shipped

Each was asked for on the very canvas of her finished hull (hull-outside, try 1), so each is laid by that hull's own transform
(generated/hull-outside/export/Hull.transform.json), never cropped to its content: a stage lies where the next one will, and the last where her
vehicle will. One picture each, bow up: the game turns a Graphic_Single with its building, which is all her hull's four facings are too.

Stage 1 came back with its blocks larger than the plan's and all of it about a cell too near her stern. Its pieces stand apart on the white, so each
is brought down to fit inside her and stood on its own place of the plan (draw_stage_plans.py), and nothing is redrawn. The barrel keeps its
length, so the two blocks under it stay on the plan's stations; it is only brought in across her, to the width of stage 2's tanks.

A stage whose picture sticks out of her finished shape by more than an eighth of a cell is refused: the next stage must cover it.
"""
import argparse
import hashlib
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(ROOT / 'assets/phobos-submarines'))
import art_paths  # noqa: E402
import draw_stage_plans as plans  # noqa: E402
import export_vehicle  # noqa: E402
import ship_picks  # noqa: E402

REQUEST = ROOT / 'assets/phobos-submarines/requests/hull-stages-paid.json'
GENERATED = ROOT / 'assets/phobos-submarines/generated'
LIKE = GENERATED / 'hull-outside/export/Hull.transform.json'
SHIPPED_HULL = ROOT / 'mods/PhobosSubmarines/Common/Textures/Phobos/Submarines/Hull/Hull_north.png'
OUT = ROOT / 'mods/PhobosSubmarines/Common/Textures/Phobos/Submarines/Stages'
STAGES = {'hull-stage-1': ('LaidDown', '1'), 'hull-stage-2': ('PressureHulls', '1'), 'hull-stage-3': ('OuterHull', '1')}  # The owner's picks.

FITTED = 0.86      # How far stage 1's pieces are brought in [A]: their blocks then end where stage 2's do, just inside her casing.
UNDER_BARREL = 2   # The blocks in the upper row that the barrel lies on, as one piece with it.
PIECE = 5000       # Fewer pixels than this is a crumb, not one of stage 1's pieces.
SOLID, SOFT = 96, 2  # As scripts/art/edge_check.py reads a picture: solid from this alpha, with this many pixels of soft edge round it.
OUTSIDE = 16       # Shipped pixels, an eighth of a cell: how far a stage may stick out of her finished shape.


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def on_the_plan(cut):
    """Stage 1's pieces, each brought in by FITTED and stood on its own station of the plan. The barrel keeps its length."""
    labels, count = ndimage.label(np.asarray(cut)[..., 3] >= 24)
    boxes = [(number, where) for number, where in enumerate(ndimage.find_objects(labels), 1) if (labels[where] == number).sum() >= PIECE]
    middle = cut.height / 2
    port, _, starboard = plans.lanes()
    laid = Image.new('RGBA', cut.size, (0, 0, 0, 0))
    for lane, upper in ((port, True), (starboard, False)):
        row = sorted((b for b in boxes if ((b[1][0].start + b[1][0].stop) / 2 < middle) == upper), key=lambda b: b[1][1].start)
        if len(row) != plans.STATIONS - (UNDER_BARREL - 1 if upper else 0):
            raise SystemExit(f'stage 1 has {len(row)} pieces in its {"upper" if upper else "lower"} row, not what its plan has')
        station = 0
        for number, (down, across) in row:
            barrel = across.stop - across.start > 2 * plans.BLOCK[0] * 1.5
            stations = [station + n for n in range(UNDER_BARREL if barrel else 1)]
            station += len(stations)
            pixels = np.asarray(cut)[down, across].copy()
            pixels[..., 3] = np.where(labels[down, across] == number, pixels[..., 3], 0)
            piece = Image.fromarray(pixels)
            size = (round(piece.width * (1 if barrel else FITTED)), round(piece.height * FITTED))
            piece = piece.convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')
            along = plans.FLAT[0] + (sum(stations) / len(stations) + 0.5) * (plans.FLAT[1] - plans.FLAT[0]) / plans.STATIONS
            laid.alpha_composite(piece, (round(along - piece.width / 2), round(sum(lane) / 2 - piece.height / 2)))
    return laid


def tidy(picture):
    """The picture without what lies loose beside it: slivers of the master's soft outline, and haze in the paper."""
    pixels = np.asarray(picture).copy()
    labels, count = ndimage.label(pixels[..., 3] >= SOLID, structure=np.ones((3, 3)))
    sizes = np.bincount(labels.ravel(), minlength=count + 1)
    kept = np.isin(labels, [number for number in range(1, count + 1) if sizes[number] >= PIECE])
    pixels[~ndimage.binary_dilation(kept, structure=np.ones((3, 3)), iterations=SOFT)] = 0
    return Image.fromarray(pixels)


def picture_of(name, source):
    """A try cut from its white through the background AI's mask, laid on her shipped canvas by her own hull's transform, bow up."""
    transform = json.loads(LIKE.read_text(encoding='utf-8'))
    cut = export_vehicle.white_to_alpha(Image.open(source), background=export_vehicle.ai_background(source))
    if name == 'hull-stage-1':
        cut = on_the_plan(cut)
    turned = cut.transpose(Image.ROTATE_90)
    if list(turned.size) != transform['master_size']:
        raise SystemExit(f'{source.name} is {turned.size}, but her hull was laid from {transform["master_size"]}')
    return tidy(export_vehicle.place(turned, transform['scale'], tuple(transform['offset']), tuple(transform['canvas'])))


def outside(picture):
    """How many of its solid pixels lie more than OUTSIDE pixels out of her finished shape."""
    hers = Image.open(SHIPPED_HULL).getchannel('A').point(lambda a: 255 if a > 127 else 0)
    small = hers.resize((hers.width // 4, hers.height // 4), Image.BOX).point(lambda a: 255 if a else 0)
    grown = small.filter(ImageFilter.MaxFilter(2 * (OUTSIDE // 4) + 1)).resize(hers.size)
    return int(((np.asarray(picture)[..., 3] > 127) & (np.asarray(grown) == 0)).sum())


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--to', type=Path, help='write the pictures here to look at, with no records')
    parser.add_argument('--only', choices=[ships_as for ships_as, _ in STAGES.values()], help='one stage')
    args = parser.parse_args(argv)
    entries = {e['name']: e for e in json.loads(REQUEST.read_text(encoding='utf-8'))}
    made = {}
    for name, (ships_as, pick) in STAGES.items():
        if args.only not in (None, ships_as):
            continue
        source = GENERATED / name / f'{name}-{pick}.png'
        picture = picture_of(name, source)
        out = outside(picture)
        print(f'{ships_as}: {out} px outside her finished shape')
        if out:
            raise SystemExit(f'{source.name} sticks out of her finished hull: the next stage would not cover it')
        made[name] = (ships_as, pick, source, picture)
    folder = args.to or OUT
    folder.mkdir(parents=True, exist_ok=True)
    for name, (ships_as, pick, source, picture) in made.items():
        path = folder / f'{ships_as}.png'
        picture.save(path, optimize=True)
        if args.to:
            continue
        entry, try_record = entries[name], json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
        fitted = ({'fitted': FITTED, 'plan': 'assets/phobos-submarines/draw_stage_plans.py'} if name == 'hull-stage-1' else {})
        export_vehicle.record(folder, ships_as, source, [path], {'kind': 'build stage', 'like': LIKE.name, 'turned': 'bow up', **fitted})
        moved = (f' Its pieces came larger than the plan and about a cell too near her stern, so the script brought each in to {FITTED:.0%} (the barrel only '
                 'across her) and stood it on its place in the plan; nothing was redrawn.' if fitted else '')
        text = (f'# {path.stem}\n\n{ship_picks.made_with(try_record)} {entry["title"]}. Picked by the owner on the Picks page (try {pick}). The request is '
                f"`{REQUEST.relative_to(ROOT).as_posix()}`. Its references were our own approved art; no game or other author's art was uploaded or used. "
                "Cut after the background AI had looked at the master, turned bow up and laid by her finished hull's own transform, 128 px a cell on a canvas "
                f'of 10 by 46, by `scripts/art/ship_submarine_stages.py`.{moved} The master and its record go to the `art-masters` branch.\n\n'
                f'- Master: `{source.stem}`, SHA-256 `{sha(source)}`\n- `{path.name}`: SHA-256 `{sha(path)}` (see its export.json)\n')
        art_paths.record_path(path.with_name(path.stem + '.record.md')).write_bytes(text.encode('utf-8'))
        print('wrote', path.relative_to(ROOT).as_posix())
    return 0


if __name__ == '__main__':
    sys.exit(main())
