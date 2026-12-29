"""Export the F-35B Lightning II's art at the game's scale: body, paint masks, icon and her damage looks. Free, processor only, Pillow and
numpy; never changes a master. The fourth aircraft after export_osprey.py, export_c27j.py and export_ac130u.py; what they share is
scripts/art/aircraft_art.py and vehicle_looks.py.

    python assets/phobos-vehicles/export_f35b.py --try 2                 stage into the art tools' working folder (K: on the owner's PC), with cards
    python assets/phobos-vehicles/export_f35b.py --try 2 --out mods/PhobosVehicles/Textures/Phobos/Vehicles/F35B      ship what her Def draws

--try is the owner's pick of the paid tries (card f35b-body). **Either fits**: both follow our plan drawing to the pixel (15.6 m and 10.7 m at 284 px a
metre, 30 Dec 2026), so her scale, her parts and her stations are the plan's own figures (draw_f35b_plan.py) and nothing is measured again.

What it makes, from the design (docs/development/vehicle-f35b.md, "Art"):

  F35B_north/east/south (+m)   the body, 15.6 m nose to tail [P] at 1.175 cells a metre and 120 px a cell, on a canvas of 1,792 x 2,304 px, which
                               Waylith keeps packed (vehicle-c27j.md); east and south are the north turned
  F35B_Damage<Part>            nine parts' marks, clipped to the plan's own parts, each cut to its marks
  F35B_DamageGlass             cracks over the canopy, as every vehicle's
  F35B.layout.json             draw sizes and offsets in cells from the body's centre: `vehicle_looks.py xml` prints the Def's lines

Her doors, her nozzle turned down and what hangs on her are pictures of their own, not yet made.
"""
import argparse
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
sys.path.insert(0, str(HERE))
import aircraft_art as art  # noqa: E402
import art_paths  # noqa: E402
import draw_f35b_plan as plan  # noqa: E402
import export_vehicle as ev  # noqa: E402
import paint_check  # noqa: E402
import vehicle_looks  # noqa: E402
from export_sprite import file_sha256  # noqa: E402

G = HERE / 'generated'
NAME = 'F35B'
PIXELS_PER_CELL = 120             # As the Osprey and the C-27J; the pick has twice as many
CELLS_LONG = plan.LENGTH * plan.CELLS_A_METRE
CANVAS = (1792, 2304)             # Sides in steps of 256 px; she is about 1,510 x 2,200 px on it
DRAW = tuple(round(side / PIXELS_PER_CELL, 4) for side in CANVAS)
# Measured on both tries, 30 Dec 2026: her greys at hue 213-257, saturation 0.02-0.11, the nose cap and the fins the same grey, darker; the canopy's
# gold at hue 40 and the nozzle's brown stay as drawn. No second colour, so no accent range (an empty one).
PAINT = {'main_hue': (195, 300), 'accent_hue': (999, 999), 'min_saturation': 0.0, 'main_max_saturation': 0.17}
LINES = (0.45, 9)                 # As the C-27J's: seams and rivets taken whole with the paint around them
# Her parts, in metres behind the nose and out from the centre line, by the plan. Where one part of the body ends and the next begins is the
# agent's [A], by her Def's cells: cockpit, forward fuselage with the lift fan, centre with the bays, aft with the engine.
COCKPIT_END, FORWARD_END, CENTRE_END, WING_END, TAIL_IN = 5.2, 7.7, 10.7, 12.2, 1.33
MARKS = {'body': G / 'bulk-tanker-damage-body/bulk-tanker-damage-body-1.png',
         'tank': G / 'bulk-tanker-damage-tank/bulk-tanker-damage-tank-1.png'}
# (part, marks master, turned for a wide part, where in the marks to start): agent placements, each starting somewhere of its own
DAMAGE_PARTS = [('Nose', 'body', False, (0, 0)), ('Cockpit', 'tank', False, (200, 300)), ('ForwardFuselage', 'body', True, (300, 100)),
                ('CentreFuselage', 'tank', True, (500, 0)), ('AftFuselage', 'body', False, (200, 700)),
                ('LeftWing', 'tank', True, (0, 200)), ('RightWing', 'body', True, (600, 200)),
                ('LeftTail', 'body', False, (100, 500)), ('RightTail', 'tank', False, (300, 800))]
GLASS = (0.12, 0.36, 'gold')      # Where her canopy is, in shares of her length, for the tool that lays the cracks
GREYS = {'01-f35b-as-painted': None, '02-f35b-her-greys': (142, 146, 150)}
SOIL, STONE = (92, 76, 58), (48, 48, 52)


def pick_path(number):
    return G / f'f35b-body/f35b-body-{number}.png'


def pick_scale(picture):
    """(pixels a metre, the centre line's x, the nose's y) of a try, and a refusal of one that is not the plan's shape."""
    box = art.ImageChops.invert(art.white_mask(picture)).getbbox()
    long, across = (box[3] - box[1]) / plan.LENGTH, (box[2] - box[0]) / plan.SPAN
    if abs(across / long - 1) > 0.01:
        raise SystemExit(f'this body is {across / long:.3f} times as wide as the plan: measure its parts before exporting it')
    return long, (box[0] + box[2]) / 2, box[1]


def body_half(back):
    """How far out her body reaches this far behind the nose, in metres: the plan's outline."""
    outline = plan.FOREBODY + plan.BODY[1:]
    return float(np.interp(back, [b for b, _ in outline], [h for _, h in outline]))


def part_masks(number, folder):
    """The nine parts her damage is drawn on, by the plan's geometry, clipped to the body itself: {name: path}."""
    picture = Image.open(pick_path(number)).convert('RGB')
    metre, centre, nose = pick_scale(picture)
    size = picture.size
    inside = np.asarray(art.white_mask(picture)) == 0
    back = (np.arange(size[1]) - nose) / metre
    out = (np.arange(size[0]) - centre) / metre
    away = np.abs(out)[None, :]
    rows = back[:, None]
    half = np.interp(back, [b for b, _ in plan.FOREBODY + plan.BODY[1:]], [h for _, h in plan.FOREBODY + plan.BODY[1:]])[:, None]
    fins = Image.new('1', size, 0)
    for side in (-1, 1):
        ImageDraw.Draw(fins).polygon([(centre + side * h * metre, nose + b * metre) for b, h in plan.FIN], fill=1)
    tail = np.asarray(fins) | ((rows >= plan.TAIL_LE) & (away >= TAIL_IN))
    wing = ~tail & (away > half) & (rows >= plan.WING_ROOT_LE) & (rows < WING_END)
    body = ~tail & ~wing
    cockpit = body & (rows >= plan.RADOME) & (rows < COCKPIT_END) & (away <= 1.08)
    left = out[None, :] < 0
    parts = {'Nose': body & (rows < plan.RADOME), 'Cockpit': cockpit, 'ForwardFuselage': body & ~cockpit & (rows >= plan.RADOME) & (rows < FORWARD_END),
             'CentreFuselage': body & (rows >= FORWARD_END) & (rows < CENTRE_END), 'AftFuselage': body & (rows >= CENTRE_END),
             'LeftWing': wing & left, 'RightWing': wing & ~left, 'LeftTail': tail & left, 'RightTail': tail & ~left}
    folder.mkdir(parents=True, exist_ok=True)
    paths = {}
    for name, mask in parts.items():
        paths[name] = folder / f'{name}.png'
        Image.fromarray(((mask & inside) * 255).astype(np.uint8)).save(paths[name])
    return paths


def damage_looks(mapping, masks, size, out):
    files, looks = [], {}
    for name, source, rotate, start in DAMAGE_PARTS:
        marks = vehicle_looks.part_marks([masks[name]], size, MARKS[source], mapping, PIXELS_PER_CELL, rotate, start)
        cut, looks[f'{NAME}_Damage{name}'] = vehicle_looks.write_look(marks, out, f'{NAME}_Damage{name}', PIXELS_PER_CELL)
        files += cut
    cut, looks[f'{NAME}_DamageGlass'] = vehicle_looks.cracked_glass(out / f'{NAME}_north.png', out, f'{NAME}_DamageGlass', PIXELS_PER_CELL,
                                                                        GLASS)
    return files + cut, looks


def cards(out, layout, folder):
    """Her in the picture's own grey and in her Def's, and every damage look at once (in the game each shows only as its own part wears)."""
    folder.mkdir(parents=True, exist_ok=True)
    paths, body, mask = [], Image.open(out / f'{NAME}_north.png').convert('RGBA'), Image.open(out / f'{NAME}_northm.png')
    for name, colour in GREYS.items():
        paths.append(folder / f'{name}.png')
        on_ground(art.tinted(body, mask, colour or tuple(layout['body']['colours']['color'])), SOIL).save(paths[-1])
    hurt = art.tinted(body, mask, tuple(layout['body']['colours']['color']))
    for name, place in layout['damage_looks'].items():
        hurt.alpha_composite(vehicle_looks.laid(Image.open(out / f'{name}_north.png').convert('RGBA'), place, body.size, PIXELS_PER_CELL))
    paths.append(folder / '03-f35b-damage.png')
    on_ground(hurt, STONE).save(paths[-1])
    return paths


def on_ground(picture, ground):
    canvas = Image.new('RGBA', picture.size, ground + (255,))
    canvas.alpha_composite(picture)
    return canvas.convert('RGB')


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--try', dest='number', type=int, choices=(1, 2), required=True, help="the owner's pick of the paid tries")
    parser.add_argument('--out', type=Path, help='where to write the textures (default: the art working folder, staged)')
    args = parser.parse_args(argv)
    ev.PIXELS_PER_CELL = PIXELS_PER_CELL       # export_body reads it at call time
    pick = pick_path(args.number)
    work = art_paths.work('f35b-export', f'try-{args.number}')
    out = (ROOT / args.out) if args.out and not args.out.is_absolute() else (args.out or work / 'textures')
    out.mkdir(parents=True, exist_ok=True)

    picture = Image.open(pick).convert('RGB')
    metre, centre, nose = pick_scale(picture)
    masks = part_masks(args.number, work / 'parts')
    body_master = work / 'f35b-body-at-scale.png'
    prescale = art.prepare_body(pick, picture, body_master, CELLS_LONG, PIXELS_PER_CELL)
    art.file_parts_map(masks, body_master, 'assets/phobos-vehicles/export_f35b.py')
    result = ev.export_body(body_master, out, NAME, CELLS_LONG, DRAW, PAINT['main_hue'], PAINT['accent_hue'], PAINT['min_saturation'],
                            main_max_saturation=PAINT['main_max_saturation'], trim=1, paint='repaired', line=LINES)
    mapping = art.Mapping(prescale, result['transform'], PIXELS_PER_CELL)
    print(f'body: {result["width_cells"]:.2f} cells wide; Def colours {result["colours"]}', flush=True)
    flecks, problem = paint_check.check(NAME, None, body_master, out, result['colours']['color'], transform_path=out / f'{NAME}.transform.json')
    if problem:
        raise SystemExit(problem)
    print(f'{len(flecks)} visible flecks in the paint mask', flush=True)
    files, looks = damage_looks(mapping, masks, picture.size, out)
    files = list(result['files']) + files
    layout = {'body': {'cells_long': round(CELLS_LONG, 3), 'draw_size': list(DRAW), 'pixels_a_cell': PIXELS_PER_CELL,
                       'width_cells': round(result['width_cells'], 2), 'colours': result['colours'], 'pick_to_texture': mapping.total,
                       'nose_at_cells': mapping.cells(centre, nose)[1], 'ui_icon_scale': round(CANVAS[0] / CANVAS[1], 4)},
              'damage_looks': looks, 'overlays': {}}
    (out / f'{NAME}.layout.json').write_text(json.dumps(layout, indent=2), encoding='utf-8')
    record = {'tool': 'assets/phobos-vehicles/export_f35b.py',
              'made': 'Made with generative AI (Google Nano Banana Pro through fal.ai, the owner\'s pick), then exported by script: cut out, '
                      'paint by region and part, damage looks by the plan\'s parts',
              'picks': {'body': {'path': pick.relative_to(ROOT).as_posix(), 'sha256': file_sha256(pick)}},
              'prescale': prescale, 'paint': PAINT, 'pixels_a_cell': PIXELS_PER_CELL, 'flecks': len(flecks), 'files': {p.name: file_sha256(p) for p in files}}
    art_paths.record_path(out / f'{NAME}.f35b-export.json').write_text(json.dumps(record, indent=2), encoding='utf-8')
    print(f'{len(files)} textures in {out}; cards:')
    print('\n'.join(str(path) for path in cards(out, layout, art_paths.work('cards', 'f35b-export', f'try-{args.number}'))))
    return 0


if __name__ == '__main__':
    sys.exit(main())
