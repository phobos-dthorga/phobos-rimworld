"""The strategic submarine's outside, the owner's pick of 19 Dec 2026 (hull-outside, try 1), as Vehicle Framework's facings for her measuring
hull: 45 cells long on a 10 by 46 canvas, in its own colours with no paint mask.

    python scripts/art/ship_submarine_hull.py

The try was drawn lying across with her bow at the right (the image service draws 3 to 1 at most); a bow-up copy is made beside it, never
replacing it, with the background AI's mask turned to match and filed under the copy's own SHA-256, so the exporter clears what the AI called
background. scripts/art/export_vehicle.py's body export then fits her and keeps the transform (under the generated folder, for overlays
later), and its 'natural' repaint writes the shipped facings with no mask: her casing is near black, which the exporter never takes for paint,
and a paint mask for her rust-red band waits for her own vehicle (docs/development/strategic-submarine-hull.md, SH5).
"""
import hashlib
import json
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import export_vehicle  # noqa: E402
import ship_picks  # noqa: E402

REQUEST = ROOT / 'assets/phobos-submarines/requests/hull-paid.json'
GENERATED = ROOT / 'assets/phobos-submarines/generated/hull-outside'
PICK = '1'
NAME = 'Hull'
OUT = ROOT / 'mods/PhobosSubmarines/Common/Textures/Phobos/Submarines/Hull'
STAGE = GENERATED / 'export'
CELLS_LONG = 45  # Her footprint's length; the canvas is the measuring hull's drawSize.
DRAW = (10, 46)


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def bow_up(source):
    """The try turned bow up, beside it, with the background AI's mask turned to match."""
    out = GENERATED / 'north' / f'{source.stem}-north.png'
    out.parent.mkdir(exist_ok=True)
    Image.open(source).transpose(Image.ROTATE_90).save(out)
    mask = art_paths.find('bgmasks', f'{sha(source)}.png')
    if mask:
        Image.open(mask).transpose(Image.ROTATE_90).save(Path(mask).with_name(f'{sha(out)}.png'))
    return out


def main():
    source = GENERATED / f'hull-outside-{PICK}.png'
    north = bow_up(source)
    made = export_vehicle.export_body(north, STAGE, NAME, CELLS_LONG, DRAW, (0, 0), (0, 0))
    OUT.mkdir(parents=True, exist_ok=True)
    shipped = export_vehicle.repaint_body(north, STAGE / f'{NAME}.transform.json', OUT, NAME, None, None, paint='natural')
    icon = OUT / f'{NAME}_icon.png'
    icon.write_bytes((STAGE / f'{NAME}_icon.png').read_bytes())
    files = shipped['files'] + [icon]
    for gone in OUT.glob(f'{NAME}_*m.png'):
        gone.unlink()
    entry = next(e for e in json.loads(REQUEST.read_text(encoding='utf-8')) if e['name'] == 'hull-outside')
    try_record = json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
    for path in files:
        base = path.with_suffix('')
        text = (f'# {path.stem}\n\n{ship_picks.made_with(try_record)} {entry["title"]}. Picked by the owner on the Picks page (try {PICK}). '
                f'The request is `{REQUEST.relative_to(ROOT).as_posix()}`. Its references were our own approved art, for style only; no game or '
                "other author's art was uploaded or used. Turned bow up and exported by `scripts/art/export_vehicle.py` (body, then its "
                f"'natural' repaint: her own colours, no paint mask) at {CELLS_LONG} cells long on a {DRAW[0]} by {DRAW[1]} canvas, "
                '128 px a cell, by `scripts/art/ship_submarine_hull.py`, after the background AI had looked at the master. '
                'The master and its record go to the `art-masters` branch, the other try with it.\n\n'
                f'- Master: `{source.stem}`, SHA-256 `{sha(source)}`\n- `{path.name}`: SHA-256 `{sha(path)}` (see {NAME}.export.json)\n')
        art_paths.record_path(base.with_name(base.name + '.record.md')).write_bytes(text.encode('utf-8'))
        print('wrote', path.relative_to(ROOT).as_posix())
    print(f"width {made['width_cells']:.2f} cells")
    return 0


if __name__ == '__main__':
    sys.exit(main())
