"""The strategic submarine's two other floors, from the owner's paid sheet hull-floors (19 Dec 2026): the rubber mat from try 1 and the wood
deck from try 2 (the owner's choice in session the same day: "Use Try 2's Wooden Deck and Try 1's Rubber Mat").

    python scripts/art/hull_floors.py            builds both floors, with their records
    python scripts/art/hull_floors.py --to DIR   the same pictures in DIR, each also laid 4 by 4, to look at, with no records

Each try's sheet is cut as cut_sheet.py cuts it (art_plan.cut "ai": through the background AI's masks), at full size. Then each floor is
trimmed by TRIM of its side, which takes off the faint edge line the generator drew round each tile (seen as a grid when laid side by side),
blended across its own edges so a floor laid beside itself shows no seam (each edge band fades into the floor's middle, rolled half a tile),
and laid as her deck plating is (hull_structure.py): 64 px a cell, 16 by 16 on one 1,024 px picture, fully opaque.
"""
import argparse
import datetime as dt
import hashlib
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import cut_sheet  # noqa: E402
import hull_structure  # noqa: E402
import ship_picks  # noqa: E402

REQUEST = ROOT / 'assets/phobos-submarines/requests/hull-paid.json'
NAME = 'hull-floors'
OUT = 'mods/PhobosSubmarines/Common/Textures/Phobos/Submarines/Structure'
TRIM = 0.03  # Of each side, off every edge: the generator's edge line is about 1% of a tile wide.
BLEND = 0.12  # Of each side, the band at every edge that fades into the rolled floor.
# Which try each floor comes from: the owner's choice.
FLOORS = {'RubberMat': '1', 'WoodDeck': '2'}


def piece(pick, name):
    """One floor of a try, cut at full size."""
    entry = next(e for e in json.loads(REQUEST.read_text(encoding='utf-8')) if e['name'] == NAME)
    plan = entry['art_plan']
    source = REQUEST.parent.parent / 'generated' / NAME / f'{NAME}-{pick}.png'
    picture = cut_sheet.transparent(source) or cut_sheet.ai_cut(source)
    parts = cut_sheet.objects(picture, *plan['sheet'])
    part = dict(zip((p['name'] for p in plan['pieces']), parts))[name]
    return entry, source, part


def trimmed(part):
    """The floor's opaque box, less TRIM of its side off every edge, made square."""
    a = np.asarray(part.convert('RGBA'))
    ys, xs = np.where(a[:, :, 3] > 250)
    box = [xs.min(), ys.min(), xs.max() + 1, ys.max() + 1]
    side = min(box[2] - box[0], box[3] - box[1])
    cut = int(round(side * TRIM))
    side -= 2 * cut
    x0, y0 = box[0] + cut, box[1] + cut
    return part.convert('RGB').crop((x0, y0, x0 + side, y0 + side))


def seamless(tile):
    """The tile blended with itself rolled half a tile at every edge, so copies laid side by side meet without a seam."""
    a = np.asarray(tile).astype(float)
    n = a.shape[0]
    rolled = np.roll(a, (n // 2, n // 2), axis=(0, 1))
    band = max(1, int(n * BLEND))
    ramp = np.clip(np.minimum(np.arange(n), np.arange(n)[::-1]) / band, 0, 1)
    weight = np.minimum.outer(ramp, ramp)[:, :, None]
    return Image.fromarray(np.round(a * weight + rolled * (1 - weight)).astype(np.uint8))


def floor(part):
    """The floor as a terrain: seamless, at hull_structure's terrain scale."""
    tile = seamless(trimmed(part)).convert('RGBA')
    return hull_structure.terrain(tile)


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--to', type=Path, help='write the pictures here to look at, with no records')
    args = parser.parse_args(argv)
    request = REQUEST.relative_to(ROOT).as_posix()
    for name, pick in FLOORS.items():
        entry, source, part = piece(pick, name)
        picture = floor(part)
        rel = f'{OUT}/{name}.png'
        if args.to:
            args.to.mkdir(parents=True, exist_ok=True)
            picture.save(args.to / f'{name}.png')
            cell = picture.crop((0, 0, hull_structure.TERRAIN_CELL * 4, hull_structure.TERRAIN_CELL * 4))
            cell.resize((cell.width * 2, cell.height * 2), Image.NEAREST).save(args.to / f'{name}-4x4.png')
            print('wrote', args.to / f'{name}.png')
            continue
        target = ROOT / rel
        landed = art_paths.landing(target)
        landed.parent.mkdir(parents=True, exist_ok=True)
        picture.save(landed, optimize=True)
        how = (f'trimmed by {TRIM:.0%} of its side at every edge, blended across its edges, and laid at {hull_structure.TERRAIN_CELL} px a cell, '
               f'{hull_structure.TERRAIN_CELLS} by {hull_structure.TERRAIN_CELLS}')
        export = {'target': rel, 'source': source.relative_to(ROOT).as_posix(), 'source_sha256': sha(source),
                  'target_sha256': sha(landed), 'size': list(picture.size), 'date': dt.datetime.now().isoformat(timespec='seconds'),
                  'tool': f'hull_floors.py: {how}'}
        art_paths.record_path(target.with_suffix('.export.json')).write_bytes((json.dumps(export, indent=2) + '\n').encode('utf-8'))
        try_record = json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
        text = (f'# {target.stem}\n\n{ship_picks.made_with(try_record)} {entry["title"]}: the {name} piece of try {pick}, the owner\'s choice '
                f'of 19 Dec 2026 (the rubber mat from try 1, the wood deck from try 2). The request is `{request}`. Its references were our own '
                "approved art, for style only; no game or other author's art was uploaded or used. Cut by `scripts/art/cut_sheet.py` through "
                f'the background AI\'s masks, then {how} by `scripts/art/hull_floors.py`. The master and its record go to the `art-masters` '
                f'branch.\n\n- Master: `{source.stem}`, SHA-256 `{sha(source)}`\n- `{target.name}`: SHA-256 `{sha(landed)}` (see its export.json)\n')
        art_paths.record_path(target.with_name(target.stem + '.record.md')).write_bytes(text.encode('utf-8'))
        print('wrote', rel, picture.size)
    return 0


if __name__ == '__main__':
    sys.exit(main())
