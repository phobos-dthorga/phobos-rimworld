"""Lift something lying in a picture onto a layer of its own, so the game can show the picture with it or without it.

    python scripts/art/lift_layer.py MASTER EMPTY.png LAYER.png --box 650,785,772,946 --under 664,640,764,770 [--lighter-than 130]

Written for the lime in the kiln's chute (3 Dec 2026): the painting shows it always, and the game should show it only when there is some.
Inside --box, what is lighter than --lighter-than, with its dark joints and outline, goes to LAYER on clear, the same size as the master;
EMPTY is the master with the box's inside painted over from --under, an empty stretch of the same surface beside it. Both are new files
for the exporter; the master is never changed. Laid over EMPTY, LAYER gives the master back.

    python scripts/art/lift_layer.py MASTER EMPTY.png LAYER.png --ship BASE_TARGET LAYER_TARGET --size 512 --made TEXT

With --ship it exports both instead of lifting: EMPTY through export_sprite.py, and LAYER cropped and shrunk exactly as EMPTY was, so the
game can draw one over the other at the same size and place. --made opens both records.
"""
import argparse
import datetime as _dt
import hashlib
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import export_sprite  # noqa: E402


def box(text):
    left, top, right, bottom = (int(part) for part in text.split(','))
    return left, top, right, bottom


def lift(master, where, under, lighter=130, joints=9):
    """(empty, layer): the picture without what lies in the box, and that alone on clear."""
    rgb = np.asarray(master.convert('RGB'))
    left, top, right, bottom = where
    part = rgb[top:bottom, left:right]
    light = part.min(axis=2) > lighter
    # The joints between lumps and the line round them are dark: close over them, and fill what is shut in.
    solid = ndimage.binary_fill_holes(ndimage.binary_closing(np.pad(light, joints), iterations=joints // 2))
    solid = ndimage.binary_dilation(solid, iterations=2)[joints:-joints, joints:-joints]
    labels, count = ndimage.label(solid)
    if count:
        solid = labels == 1 + int(np.argmax(ndimage.sum_labels(solid, labels, range(1, count + 1))))
    soft = np.clip(ndimage.gaussian_filter(solid.astype(np.float32), 0.8), 0, 1)
    ground = np.asarray(master.convert('RGB').crop(under).resize((right - left, bottom - top), Image.LANCZOS)).astype(np.float32)
    empty = rgb.copy()
    spread = np.clip(ndimage.gaussian_filter(ndimage.binary_dilation(solid, iterations=3).astype(np.float32), 1.2), 0, 1)[..., None]
    empty[top:bottom, left:right] = (part * (1 - spread) + ground * spread).round().astype(np.uint8)
    layer = np.zeros((*rgb.shape[:2], 4), np.uint8)
    layer[top:bottom, left:right, :3] = part
    layer[top:bottom, left:right, 3] = (soft * 255).round().astype(np.uint8)
    return Image.fromarray(empty, 'RGB'), Image.fromarray(layer, 'RGBA')


def ship(master, empty, layer, base_target, layer_target, size, made):
    """Exports the two so they lie exactly over each other, each with its records."""
    export_sprite.export(empty, base_target, size, '1:1', 235, 30)
    cut = export_sprite.white_to_alpha(Image.open(empty), 235, 30, False, (), background=export_sprite.ai_background(Path(empty)))
    # The layer takes the base's crop: its own outline is far smaller, and cropping to that would move it.
    alone = Image.open(layer).convert('RGBA')
    frame = Image.new('RGBA', cut.size, (0, 0, 0, 0))
    frame.putalpha(cut.getchannel('A'))
    left, top, right, bottom = frame.getchannel('A').getbbox()
    margin = int(max(right - left, bottom - top) * 0.06)
    crop = (max(left - margin, 0), max(top - margin, 0), min(right + margin, cut.width), min(bottom + margin, cut.height))
    sprite = export_sprite.pad_to_aspect(alone.crop(crop), 1, 1).convert('RGBa').resize((size, size), Image.LANCZOS).convert('RGBA')
    layer_target = Path(layer_target)
    sprite.save(layer_target, optimize=True)
    record = {
        'target': export_sprite.repo_path(layer_target), 'source': export_sprite.repo_path(layer), 'source_sha256': export_sprite.file_sha256(Path(layer)),
        'target_sha256': hashlib.sha256(layer_target.read_bytes()).hexdigest(), 'lifted_from_sha256': export_sprite.file_sha256(Path(master)),
        'size': list(sprite.size), 'date': _dt.datetime.now().isoformat(timespec='seconds'), 'tool': 'lift_layer.py: lifted, cropped as its base, Lanczos downscale',
    }
    art_paths.record_path(layer_target.with_suffix('.export.json')).write_text(json.dumps(record, indent=2) + '\n', encoding='utf-8')
    for target, what in ((Path(base_target), 'the picture without it'), (layer_target, 'the layer alone')):
        text = (f'# {target.stem}\n\n{made} Parted by `scripts/art/lift_layer.py`, this being {what}. The master is untouched, on the `art-masters` branch.\n\n'
                f'- Master: `{Path(master).stem}`, SHA-256 `{export_sprite.file_sha256(Path(master))}`\n'
                f'- `{target.name}`: SHA-256 `{hashlib.sha256(target.read_bytes()).hexdigest()}` (see its export.json)\n')
        base = target.with_suffix('')
        art_paths.record_path(base.with_name(base.name + '.record.md')).write_text(text, encoding='utf-8')


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('master')
    parser.add_argument('empty')
    parser.add_argument('layer')
    parser.add_argument('--box', type=box)
    parser.add_argument('--under', type=box)
    parser.add_argument('--ship', nargs=2, metavar=('BASE_TARGET', 'LAYER_TARGET'))
    parser.add_argument('--size', type=int, default=512)
    parser.add_argument('--made', default='')
    parser.add_argument('--lighter-than', type=int, default=130)
    args = parser.parse_args(argv)
    if Path(args.master).resolve() in (Path(args.empty).resolve(), Path(args.layer).resolve()):
        parser.error('the master is never written over')
    if args.ship:
        if not args.made:
            parser.error('--ship needs --made, how the picture was made')
        Path(args.ship[0]).parent.mkdir(parents=True, exist_ok=True)
        ship(args.master, args.empty, args.layer, *args.ship, args.size, args.made)
        return 0
    if not args.box or not args.under:
        parser.error('lifting needs --box and --under')
    empty, layer = lift(Image.open(args.master), args.box, args.under, args.lighter_than)
    empty.save(args.empty)
    layer.save(args.layer)
    return 0


if __name__ == '__main__':
    sys.exit(main())
