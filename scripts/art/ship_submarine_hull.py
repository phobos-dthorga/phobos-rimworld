"""The strategic submarine's outside, the owner's pick of 19 Dec 2026 (hull-outside, try 1), as Vehicle Framework's facings for her measuring
hull and her own vehicle, and her sister boat's from try 2 (the owner's card sh-hull-variant, 19 Dec 2026: a sister boat's look, another
hull of her class): 45 cells long on a 10 by 46 canvas. Hers carries a paint mask for her rust-red waterline band alone (the owner's
answer to card sh-her-paint, 20 Dec 2026: "Paint the band only"), her sister's is in its own colours with no paint mask.

    python scripts/art/ship_submarine_hull.py        # hers, try 1, as Phobos/Submarines/Hull/Hull_*
    python scripts/art/ship_submarine_hull.py 2      # her sister's, try 2, as Phobos/Submarines/Sister/Sister_*

The try was drawn lying across with her bow at the right (the image service draws 3 to 1 at most); a bow-up copy is made beside it, never
replacing it, with the background AI's mask turned to match and filed under the copy's own SHA-256, so the exporter clears what the AI called
background. scripts/art/export_vehicle.py's body export then fits her and keeps the transform (under the generated folder, for overlays
later), and a repaint writes the shipped facings. Hers is 'repaired' (regions, then flecks repaired by Segment Anything's parts map, so run
scripts/art/paint_segments.py on her bow-up copy first) with the band as the first colour and nothing as the second: her casing is near
black, never paint, as anechoic tiles are. The band is drawn darker than the outline floor where it tapers out at bow and stern, so the
band's paint is grown through its own hue there (export_vehicle.grow_paint_by_colour), and any fleck paint_check.py still finds at game size
is mended. Her sister's is 'natural', with no mask (docs/development/strategic-submarine-hull.md, SH5).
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
TEXTURES = ROOT / 'mods/PhobosSubmarines/Common/Textures/Phobos/Submarines'
# Each try of hull-outside the mods ship: the name its folder and files take, and why it was chosen, for its records.
LOOKS = {
    '1': ('Hull', 'Picked by the owner on the Picks page (try 1), as her own look.'),
    '2': ('Sister', "Chosen by the owner by card sh-hull-variant (19 Dec 2026) as a sister boat's look (try 2): another hull of her class, "
                    "such as another faction's, so the two read as sisters, not the same boat."),
}
# A look shipped with a paint mask: its paint's hue range (degrees) and saturation floor, and how the paint grows past the outline floor
# (export_vehicle.grow_paint_by_colour: hue range, saturation floor, darkest value). Hers, 20 Dec 2026: the band is at hues 0 to 14 and
# saturation 0.31 to 0.79, every other pixel of her is under 0.16; its dark ends reach value 0.08 (all figures authored, read off her master).
PAINTED = {
    '1': {'hues': (0, 15), 'saturation': 0.16, 'grow': ('main', (0, 20), 0.25, 0.08)},
}
NO_PAINT = (-1, -1)  # a hue range nothing has: no second colour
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


def mend_flecks(name, master, out, colour, like):
    """The flecks paint_check.py finds at game size, mended with its fill_flecks, east and south written again from the mended north, as
    repaint_vehicles.mend_flecks does for the trucks. Returns how many it mended."""
    import paint_check  # noqa: PLC0415
    flecks, problem = paint_check.check(name, name, master, out, colour, (255, 255, 255), transform_path=like)
    if problem:
        raise SystemExit(problem)
    if not flecks:
        return 0
    north_mask = Image.open(out / f'{name}_northm.png').convert('RGBA')
    paint_check.fill_flecks(north_mask, flecks)
    for facing, turn in export_vehicle.FACINGS.items():
        (north_mask if turn is None else north_mask.transpose(turn)).save(out / f'{name}_{facing}m.png', optimize=True)
    return len(flecks)


def main(argv):
    pick = argv[0] if argv else '1'
    if pick not in LOOKS:
        print(f'no such try: {pick} (tries shipped: {", ".join(LOOKS)})')
        return 2
    name, why = LOOKS[pick]
    out_dir = TEXTURES / name
    # Try 1 keeps the stage folder it was first exported to, so its transform stays where overlays look for it.
    stage = GENERATED / ('export' if pick == '1' else f'export-{pick}')
    source = GENERATED / f'hull-outside-{pick}.png'
    north = bow_up(source)
    made = export_vehicle.export_body(north, stage, name, CELLS_LONG, DRAW, (0, 0), (0, 0))
    out_dir.mkdir(parents=True, exist_ok=True)
    like = stage / f'{name}.transform.json'
    paint = PAINTED.get(pick)
    if paint:
        shipped = export_vehicle.repaint_body(north, like, out_dir, name, paint['hues'], NO_PAINT, paint['saturation'], paint='repaired',
                                              grow=paint['grow'])
        mended = mend_flecks(name, north, out_dir, tuple(shipped['colours']['color']), like)
        how = (f"'repaired' repaint: her rust-red band alone as the first colour, hues {paint['hues'][0]} to {paint['hues'][1]}, grown "
               f"through its own hue down to value {paint['grow'][3]}, flecks mended: {mended}")
    else:
        shipped = export_vehicle.repaint_body(north, like, out_dir, name, None, None, paint='natural')
        for gone in out_dir.glob(f'{name}_*m.png'):
            gone.unlink()
        how = "'natural' repaint: her own colours, no paint mask"
    icon = out_dir / f'{name}_icon.png'
    icon.write_bytes((stage / f'{name}_icon.png').read_bytes())
    files = shipped['files'] + [icon]
    entry = next(e for e in json.loads(REQUEST.read_text(encoding='utf-8')) if e['name'] == 'hull-outside')
    try_record = json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
    for path in files:
        base = path.with_suffix('')
        text = (f'# {path.stem}\n\n{ship_picks.made_with(try_record)} {entry["title"]}. {why} '
                f'The request is `{REQUEST.relative_to(ROOT).as_posix()}`. Its references were our own approved art, for style only; no game or '
                "other author's art was uploaded or used. Turned bow up and exported by `scripts/art/export_vehicle.py` (body, then its "
                f"{how}) at {CELLS_LONG} cells long on a {DRAW[0]} by {DRAW[1]} canvas, "
                '128 px a cell, by `scripts/art/ship_submarine_hull.py`, after the background AI had looked at the master'
                + (" and Segment Anything 2.1 (Meta, Apache 2.0) had cut it into parts. " if paint else '. ') +
                'The master and its record go to the `art-masters` branch, the other try with it.\n\n'
                f'- Master: `{source.stem}`, SHA-256 `{sha(source)}`\n- `{path.name}`: SHA-256 `{sha(path)}` (see {name}.export.json)\n')
        art_paths.record_path(base.with_name(base.name + '.record.md')).write_bytes(text.encode('utf-8'))
        print('wrote', path.relative_to(ROOT).as_posix())
    print(f"width {made['width_cells']:.2f} cells")
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
