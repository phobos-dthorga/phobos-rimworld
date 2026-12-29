"""Export the AC-130U Spooky II's art at the game's scale: body, paint masks, icon, her propeller still and turning, her damage looks, and
what stands on her: the side guns, the heat shields and the small bombs. Free, processor only, Pillow and numpy; never changes a master.
The third aircraft after export_osprey.py and export_c27j.py; what they share is scripts/art/aircraft_art.py and vehicle_looks.py.

    python assets/phobos-vehicles/export_ac130u.py                 stage into the art tools' working folder (K: on the owner's PC), with cards
    python assets/phobos-vehicles/export_ac130u.py --looks         her looks, guns and stores again, on the body already staged
    python assets/phobos-vehicles/export_ac130u.py --out mods/PhobosVehicles/Textures/Phobos/Vehicles/AC130U      ship what her Def draws

**Only what she draws is shipped**: the game loads every picture in a mod's folder, drawn or not. Her body, propellers and damage looks came with her Def (slice gs-s2).
Her guns, heat shields and small bombs stay staged until the slice that fits each (WAITS_FOR): take a name out of WAITS_FOR in the change that draws it, and ship again.

What it makes, from the design (docs/development/vehicle-ac130u.md, GS2 and GS34) and the owner's picks of 29 Dec 2026 (requests/ac130u-paid-record.md):

  AC130U_north/east/south (+m)  the body, 29.79 m nose to tail [S] at 1.175 cells a metre and 86 px a cell (the owner's card gs-scale), on a
                                canvas of 4,096 x 3,072 px, which Waylith keeps packed (vehicle-c27j.md); east and south are the north turned
  AC130U_Propeller, _PropellerSpin   one of her four, 4.11 m across [S], and its blur; CompPhobosPropellers draws them on the hubs
  AC130U_Damage<Part>           thirteen parts' marks, clipped to the parts the owner accepted (card ac130u-parts-cut), each cut to its own marks
  AC130U_DamageGlass            cracks over the cockpit's glass, as every vehicle's
  AC130U_Gun25, _Gun40, _Gun105, _Gun30  each gun through her left side, its root hidden by her body
  AC130U_HeatShields            four, one behind the wing at each engine
  AC130U_SmallBombs             eight, four under each outer wing, their noses showing ahead of it
  AC130U.layout.json            hubs, draw sizes and offsets in cells from the body's centre (x right, y forward): `vehicle_looks.py xml` prints
                                the Def's lines

The wavy joins Segment Anything left between wing and body, and body and tail, are cut straight here. Where each thing stands and how long
each gun is are the agent's figures [A], for the owner to revise.
"""
import argparse
import hashlib
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import aircraft_art as art  # noqa: E402
import art_paths  # noqa: E402
import export_vehicle as ev  # noqa: E402
import paint_check  # noqa: E402
import vehicle_looks  # noqa: E402

G = HERE / 'generated'
PICK = G / 'ac130u-body/ac130u-body-1.png'
PROPELLER = G / 'ac130u-propeller/ac130u-propeller-1.png'
NAME = 'AC130U'
PIXELS_PER_CELL = 86              # The owner's card gs-scale: one picture, 47.5 cells across, at the most a 4,096 px texture holds
CELLS_A_METRE = 1.175             # The Osprey's and the C-27J's scale
LENGTH_M, PROPELLER_M = 29.79, 4.115   # [S] FAS, 97 ft 9 in; [S] 13 ft 6 in (requests/ac130u-paid-record.md)
CELLS_LONG = LENGTH_M * CELLS_A_METRE
CANVAS = (4096, 3072)             # Sides in steps of 256 px, so Waylith keeps it packed; she is about 4,080 x 3,010 px on it
DRAW = tuple(round(side / PIXELS_PER_CELL, 4) for side in CANVAS)
# Measured on the pick, 29 Dec 2026: her grey at hue 240-290, saturation 0.02-0.12; the nose cap the same grey, darker; the glass bluer, at
# saturation 0.09-0.29. No second colour, so no accent range (an empty one).
PAINT = {'main_hue': (200, 330), 'accent_hue': (999, 999), 'min_saturation': 0.0, 'main_max_saturation': 0.15}
LINES = (0.45, 9)                 # As the C-27J's: seams and rivets taken whole with the paint around them
# The pick's own pixels: her centre line, her nose, her scale, and her two sides behind the wing.
CENTRE_X, NOSE_Y, PX_A_METRE = 2400.0, 102, 113.4
SIDE_X = 2112
# Her four spinners, measured: centre x, tip y, and the middle of the line at the base. Each is 98 px across there.
SPINNERS = {'LeftOuter': (1124.0, 1121, 1227), 'LeftInner': (1791.0, 1113, 1218), 'RightInner': (3009.0, 1113, 1218), 'RightOuter': (3675.0, 1121, 1227)}
SPINNER_HALF_WIDTH = 60
PROPELLER_BASE_Y, PROPELLER_PLANE_Y = 942, 878   # The spinner's flat base, and the blades' middle (ac130u-propeller-1.json)
PROPELLER_DRAW = (512 / PIXELS_PER_CELL, 256 / PIXELS_PER_CELL)   # Powers of two, so Waylith keeps them packed; the blades span 4.84 cells
# Damage: the masters and marks every vehicle of ours uses. (part, its masks, marks master, turned for a wide part, where in the marks to
# start): agent placements, each starting somewhere of its own, so neighbours never repeat the same marks. A wing takes its tank's two ends.
MARKS = {'body': G / 'bulk-tanker-damage-body/bulk-tanker-damage-body-1.png',
         'tank': G / 'bulk-tanker-damage-tank/bulk-tanker-damage-tank-1.png'}
DAMAGE_PARTS = [('Cockpit', ['Cockpit'], 'body', True, (0, 0)),
                ('ForwardBody', ['ForwardBody'], 'tank', True, (300, 0)),
                ('MiddleBody', ['MiddleBody'], 'body', True, (600, 0)),
                ('RearBody', ['RearBody'], 'tank', False, (0, 0)),
                ('LeftWing', ['LeftWing', 'LeftTankFront', 'LeftTankRear'], 'tank', True, (0, 0)),
                ('RightWing', ['RightWing', 'RightTankFront', 'RightTankRear'], 'body', True, (200, 0)),
                ('LeftOuterNacelle', ['LeftOuterNacelle'], 'body', False, (100, 300)),
                ('LeftInnerNacelle', ['LeftInnerNacelle'], 'tank', False, (300, 500)),
                ('RightInnerNacelle', ['RightInnerNacelle'], 'body', False, (200, 600)),
                ('RightOuterNacelle', ['RightOuterNacelle'], 'tank', False, (100, 100)),
                ('LeftMainGear', ['LeftMainGear'], 'tank', False, (200, 700)),
                ('RightMainGear', ['RightMainGear'], 'body', False, (100, 900)),
                ('Tail', ['Tail'], 'body', True, (400, 300))]
WING_JOINS, WING_ROWS, TAIL_JOIN_Y = (2117, 2683), (1441, 2030), 2878   # Where the straight joins run, in the pick's pixels
# Her side guns: the pick, metres behind her nose, metres of it beyond her left side, and its whole length (the rest is inside her).
GUNS = {'Gun25': (G / 'ac130u-gun-25/ac130u-gun-25-2.png', 6.6, 1.1, 2.0),
        'Gun40': (G / 'ac130u-gun-40/ac130u-gun-40-2.png', 18.9, 1.7, 2.4),
        'Gun105': (G / 'ac130u-gun-105/ac130u-gun-105-3.png', 20.4, 2.2, 2.7),
        'Gun30': (G / 'ac130u-gun-30/ac130u-gun-30-1.png', 6.6, 1.6, 2.2)}
# What the preview cards show her with, and with the Ghostrider's fits: the 30 mm replaces both smaller guns, never the 105 mm (card gs-ghostrider-guns)
FITTED, GHOSTRIDER = ('Gun25', 'Gun40', 'Gun105', 'HeatShields'), ('Gun30', 'Gun105', 'SmallBombs', 'HeatShields')
SHIELD = G / 'ac130u-heat-shield/ac130u-heat-shield-1.png'
SHIELD_WIDTH_M, SHIELD_BEYOND_M = 0.95, 1.0   # Its width, and how far its mouth stands behind the wing
BEHIND_WING_Y = 2400              # The pick's row between the wing's back edge and the tailplane
BOMB = G / 'ac130u-small-bomb/ac130u-small-bomb-2.png'
BOMB_LENGTH_M, BOMB_AHEAD_M = 1.8, 0.85       # Its length [S, GBU-39], and how far its nose stands ahead of the wing
BOMBS_AT_M = (13.0, 14.0, 15.0, 16.0)         # Metres out from her centre line, each side
# What no Def draws yet, and the slice of docs/development/vehicle-ac130u.md that will: staged with the rest, never shipped
WAITS_FOR = {'Gun25': 'her three guns (slice gs-s3)', 'Gun40': 'her three guns (slice gs-s3)', 'Gun105': 'her three guns (slice gs-s3)',
             'HeatShields': 'her factory protection (slice gs-s5)', 'Gun30': "the Ghostrider's fits (slice gs-s6)", 'SmallBombs': "the Ghostrider's fits (slice gs-s6)"}
PREVIEW = {'soil': (92, 76, 58), 'stone': (48, 48, 52)}
GUNSHIP_GREY = (96, 103, 109)     # The owner's pick (card ac130u-grey, 29 Dec 2026), for her Def's colour in gs-s2; by eye from US Federal Standard 595's 36118 [A]


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def part_masks(work):
    """The owner's accepted parts with their wavy joins cut straight: wing to body along two lines, body to tail along one. {name: path}"""
    source, folder = art_paths.find('parts', sha(PICK)), work / 'parts-straight'
    if source is None:
        raise SystemExit('no parts of the pick: run scripts/art/name_parts.py with requests/ac130u-parts.json first')
    folder.mkdir(parents=True, exist_ok=True)
    names = sorted({mask for _, masks, *_ in DAMAGE_PARTS for mask in masks})
    parts = {name: np.asarray(Image.open(source / f'{name}.png').convert('L')).copy() for name in names}

    def move(give, take, rows, columns):
        block = (slice(*rows), slice(*columns))
        parts[take][block] = np.maximum(parts[take][block], parts[give][block])
        parts[give][block] = 0

    width = parts['Tail'].shape[1]
    for wing, outside, inside in (('LeftWing', (0, WING_JOINS[0]), (WING_JOINS[0], width // 2)),
                                  ('RightWing', (WING_JOINS[1], width), (width // 2, WING_JOINS[1]))):
        move('MiddleBody', wing, WING_ROWS, outside)
        move(wing, 'MiddleBody', WING_ROWS, inside)
    move('Tail', 'RearBody', (0, TAIL_JOIN_Y), (0, width))
    move('RearBody', 'Tail', (TAIL_JOIN_Y, None), (0, width))
    paths = {}
    for name, mask in parts.items():
        paths[name] = folder / f'{name}.png'
        Image.fromarray(mask).save(paths[name])
    return paths


def file_parts_map(masks, body_master):
    """Her named parts as the parts map the paint's repair and the fleck check read (paint_segments.py's place, under the shrunk body's own
    hash): every pixel's part by number, 0 for none."""
    size = Image.open(body_master).size
    labels = np.zeros(size[::-1], np.uint8)
    for number, name in enumerate(sorted(masks), 1):
        labels[np.asarray(Image.open(masks[name]).resize(size, Image.NEAREST)) >= 128] = number
    target = art_paths.work('segments', f'{sha(body_master)}.png')
    target.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(labels).save(target)
    target.with_suffix('.json').write_text(json.dumps({'made_by': 'assets/phobos-vehicles/export_ac130u.py, from her named parts',
                                                       'parts': sorted(masks)}, indent=2), encoding='utf-8')


def clear_of_body(picture, body):
    """What her body hides taken away: a gun's root inside her, a shield's front and a bomb's tail under the wing."""
    hidden = body.getchannel('A').point(lambda alpha: 0 if alpha >= 128 else 255)
    picture.putalpha(ImageChops.multiply(picture.getchannel('A'), hidden))
    return picture


def laid(canvas, picture, left, top):
    canvas.alpha_composite(picture, (max(0, round(left)), max(0, round(top))), (max(0, -round(left)), max(0, -round(top))))


def gun_overlay(mapping, body, path, back_m, beyond_m, length_m):
    """A gun drawn muzzle up, turned to point left, its muzzle beyond_m from her side."""
    part, _ = art.cut_part(path)
    small = art.premultiplied(part.transpose(Image.ROTATE_90), length_m * CELLS_A_METRE * PIXELS_PER_CELL / part.height)
    x, y = mapping.pixels(SIDE_X - beyond_m * PX_A_METRE, NOSE_Y + back_m * PX_A_METRE)
    canvas = Image.new('RGBA', body.size, (0, 0, 0, 0))
    laid(canvas, small, x, y - small.height / 2)
    return clear_of_body(canvas, body)


def shields_overlay(mapping, body):
    part, _ = art.cut_part(SHIELD)
    small = art.premultiplied(part, SHIELD_WIDTH_M * CELLS_A_METRE * PIXELS_PER_CELL / part.width)
    solid = (np.asarray(body.getchannel('A')) >= 128)[:round(mapping.pixels(0, BEHIND_WING_Y)[1])]   # Not as far back as the tailplane, behind the inner two
    canvas = Image.new('RGBA', body.size, (0, 0, 0, 0))
    for x, *_ in SPINNERS.values():
        tx = round(mapping.pixels(x, 0)[0])
        behind = np.nonzero(solid[:, tx])[0].max()
        laid(canvas, small, tx - small.width / 2, behind + SHIELD_BEYOND_M * CELLS_A_METRE * PIXELS_PER_CELL - small.height)
    return clear_of_body(canvas, body)


def bombs_overlay(mapping, body):
    part, _ = art.cut_part(BOMB)
    small = art.premultiplied(part, BOMB_LENGTH_M * CELLS_A_METRE * PIXELS_PER_CELL / part.height)
    solid = np.asarray(body.getchannel('A')) >= 128
    canvas = Image.new('RGBA', body.size, (0, 0, 0, 0))
    for out_m in BOMBS_AT_M:
        for side, picture in ((-1, small), (1, small.transpose(Image.FLIP_LEFT_RIGHT))):
            tx = round(mapping.pixels(CENTRE_X + side * out_m * PX_A_METRE, 0)[0])
            front = np.nonzero(solid[:, tx])[0].min()
            laid(canvas, picture, tx - picture.width / 2, front - BOMB_AHEAD_M * CELLS_A_METRE * PIXELS_PER_CELL)
    return clear_of_body(canvas, body)


def overlays(mapping, out, shipping=False):
    """What stands on her, each cut to what it shows: the files, and where each goes. Shipping, only what a Def draws."""
    body = Image.open(out / f'{NAME}_north.png').convert('RGBA')
    pictures = {name: gun_overlay(mapping, body, *gun) for name, gun in GUNS.items()}
    pictures |= {'HeatShields': shields_overlay(mapping, body), 'SmallBombs': bombs_overlay(mapping, body)}
    files, places = [], {}
    for name, picture in pictures.items():
        if shipping and name in WAITS_FOR:
            continue
        cut, place = vehicle_looks.write_look(picture, out, f'{NAME}_{name}', PIXELS_PER_CELL)
        places[f'{NAME}_{name}'] = place | ({'waits_for': WAITS_FOR[name]} if name in WAITS_FOR else {})
        files += cut
    return files, places


def damage_looks(mapping, masks, out):
    """Each part's marks and the cockpit's cracked glass, cut to their own marks: the files, and where each goes."""
    size, files, looks = Image.open(PICK).size, [], {}
    for name, part, source, rotate, start in DAMAGE_PARTS:
        marks = vehicle_looks.part_marks([masks[mask] for mask in part], size, MARKS[source], mapping, PIXELS_PER_CELL, rotate, start)
        cut, looks[f'{NAME}_Damage{name}'] = vehicle_looks.write_look(marks, out, f'{NAME}_Damage{name}', PIXELS_PER_CELL)
        files += cut
    cut, looks[f'{NAME}_DamageGlass'] = vehicle_looks.cracked_glass(out / f'{NAME}_north.png', out, f'{NAME}_DamageGlass', PIXELS_PER_CELL)
    return files + cut, looks


def dressed(out, layout, colour, extras, propeller, looks=False):
    """Her as the game would draw her in this paint, on clear ground: the body, what is fitted, her propellers, and any damage."""
    whole = art.tinted(Image.open(out / f'{NAME}_north.png').convert('RGBA'), Image.open(out / f'{NAME}_northm.png'), colour)
    size = whole.size
    names = list(layout['damage_looks']) if looks else []
    for name in [f'{NAME}_{extra}' for extra in extras] + names:
        place = layout['overlays'].get(name) or layout['damage_looks'][name]
        whole.alpha_composite(vehicle_looks.laid(Image.open(out / f'{name}_north.png').convert('RGBA'), place, size, PIXELS_PER_CELL))
    if propeller:
        blades = Image.open(out / f'{NAME}_{propeller}.png').convert('RGBA')
        for hx, hy in layout['propellers']['hubs']:
            whole.alpha_composite(blades, (round(size[0] / 2 + hx * PIXELS_PER_CELL - blades.width / 2),
                                           round(size[1] / 2 - hy * PIXELS_PER_CELL - blades.height / 2)))
    return whole


def on_ground(picture, ground):
    canvas = Image.new('RGBA', picture.size, PREVIEW[ground] + (255,))
    canvas.alpha_composite(picture)
    return canvas.convert('RGB')


def look_card(out, layout, colour, path):
    """Her whole in one paint, over six places near, twice enlarged without smoothing."""
    armed = on_ground(dressed(out, layout, colour, FITTED, 'Propeller'), 'soil')
    other = on_ground(dressed(out, layout, colour, GHOSTRIDER, 'PropellerSpin'), 'soil')
    # The 25 mm gun, the 30 mm where it will stand, the 40 mm and the 105 mm; an engine with its blades turning, its shield behind the wing, the small bombs
    views = [(armed, 2060, 800), (other, 2060, 850), (armed, 2000, 2330), (other, 1791, 1230), (other, 1791, 2060), (other, 755, 1480)]
    place, (wide, high), gap = Mapping(out), (440, 320), 20
    width = (wide * 2 + gap) * 3 + gap
    whole = armed.resize((width, round(width * CANVAS[1] / CANVAS[0])), Image.LANCZOS)
    card = Image.new('RGB', (width, whole.height + (high * 2 + gap) * 2 + gap), (30, 30, 32))
    card.paste(whole, (0, 0))
    for i, (picture, x, y) in enumerate(views):
        cx, cy = (round(v) for v in place.pixels(x, y))
        near = picture.crop((cx - wide // 2, cy - high // 2, cx + wide // 2, cy + high // 2)).resize((wide * 2, high * 2), Image.NEAREST)
        card.paste(near, (gap + (i % 3) * (wide * 2 + gap), whole.height + gap + (i // 3) * (high * 2 + gap)))
    card.save(path)
    return path


def cards(out, layout, folder):
    """The owner's cards, from the exported files alone: her in the dark grey and in the picture's own pale one, and every damage look at once
    (in the game each shows only as its own part wears)."""
    folder.mkdir(parents=True, exist_ok=True)
    pale = tuple(layout['body']['colours']['color'])
    paths = [look_card(out, layout, GUNSHIP_GREY, folder / '01-ac130u-dark-grey.png'), look_card(out, layout, pale, folder / '02-ac130u-pale-grey.png'),
             folder / '03-ac130u-damage.png']
    battered = on_ground(dressed(out, layout, pale, FITTED, 'Propeller', looks=True), 'stone')
    battered.resize((CANVAS[0] // 2, CANVAS[1] // 2), Image.LANCZOS).save(paths[2])
    return paths


def Mapping(out):
    """The pick to the body already exported in out."""
    record = json.loads(record_path(out).read_text(encoding='utf-8'))
    return art.Mapping(record['prescale'], json.loads((out / f'{NAME}.transform.json').read_text(encoding='utf-8')), PIXELS_PER_CELL)


def record_path(out):
    return art_paths.record_path(out / f'{NAME}.ac130u-export.json')


def picked():
    """The originals everything of hers is made from, for the export record."""
    sources = {'body': PICK, 'propeller': PROPELLER, 'heat_shield': SHIELD, 'small_bomb': BOMB} | {name: gun[0] for name, gun in GUNS.items()}
    return {name: {'path': path.relative_to(ROOT).as_posix(), 'sha256': sha(path)} for name, path in sources.items()}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--out', type=Path, help='where to write the textures (default: the art working folder, staged)')
    parser.add_argument('--looks', action='store_true', help='the damage looks, guns, shields and bombs alone, on the body already there')
    args = parser.parse_args(argv)
    ev.PIXELS_PER_CELL = PIXELS_PER_CELL       # export_body reads it at call time
    work = art_paths.work('ac130u-export')
    out = (ROOT / args.out) if args.out and not args.out.is_absolute() else (args.out or work / 'textures')
    work.mkdir(parents=True, exist_ok=True)
    out.mkdir(parents=True, exist_ok=True)
    shipping = out != work / 'textures'
    masks = part_masks(work)
    layout_path = out / f'{NAME}.layout.json'
    if args.looks:
        mapping = Mapping(out)
        overlay_files, places = overlays(mapping, out, shipping)
        files, looks = damage_looks(mapping, masks, out)
        vehicle_looks.replace_looks(layout_path, record_path(out), overlay_files + files, looks, places)
        record = json.loads(record_path(out).read_text(encoding='utf-8')) | {'picks': picked()}   # A gun laid on since the body was exported
        record_path(out).write_text(json.dumps(record, indent=2), encoding='utf-8')
        if shipping:
            print('shipped; the cards are drawn from the staged pictures, which have her guns and stores too')
            return 0
        print('\n'.join(str(path) for path in cards(out, json.loads(layout_path.read_text(encoding='utf-8')), art_paths.work('cards', 'ac130u-export'))))
        return 0

    pick = art.darken_spinners(Image.open(PICK).convert('RGB'), SPINNERS.values(), SPINNER_HALF_WIDTH)
    body_master = work / 'ac130u-body-at-scale.png'
    prescale = art.prepare_body(PICK, pick, body_master, CELLS_LONG, PIXELS_PER_CELL)
    file_parts_map(masks, body_master)
    result = ev.export_body(body_master, out, NAME, CELLS_LONG, DRAW, PAINT['main_hue'], PAINT['accent_hue'], PAINT['min_saturation'],
                            main_max_saturation=PAINT['main_max_saturation'], trim=1, paint='repaired', line=LINES)
    files = list(result['files'])
    mapping = art.Mapping(prescale, result['transform'], PIXELS_PER_CELL)
    print(f'body: {result["width_cells"]:.2f} cells wide; Def colours {result["colours"]}', flush=True)
    flecks, problem = paint_check.check(NAME, None, body_master, out, result['colours']['color'], transform_path=out / f'{NAME}.transform.json')
    if problem:
        raise SystemExit(problem)
    print(f'{len(flecks)} visible flecks in the paint mask', flush=True)

    cut, spinner, measured = art.propeller_cut(PROPELLER, PROPELLER_BASE_Y)
    factor = PROPELLER_M * CELLS_A_METRE * PIXELS_PER_CELL / measured['span_px']
    for name, picture in (('Propeller', cut), ('PropellerSpin', art.propeller_spin(cut, spinner, measured['centre_x']))):
        path = out / f'{NAME}_{name}.png'
        art.propeller_picture(picture, measured['centre_x'], PROPELLER_PLANE_Y, factor, PROPELLER_DRAW, PIXELS_PER_CELL).save(path, optimize=True)
        files.append(path)
    # The spinner's flat base sits on the line the body draws at its own spinner's base, so the hub, the blades' plane, is a little ahead of it.
    ahead = (PROPELLER_BASE_Y - PROPELLER_PLANE_Y) * factor / mapping.total
    hubs = {name: mapping.cells(x, base - ahead) for name, (x, _, base) in SPINNERS.items()}
    paired = []
    for left, right in (('LeftOuter', 'RightOuter'), ('LeftInner', 'RightInner')):
        across, forward = round((hubs[right][0] - hubs[left][0]) / 2, 2), round((hubs[left][1] + hubs[right][1]) / 2, 2)
        paired += [[-across, forward], [across, forward]]

    overlay_files, places = overlays(mapping, out, shipping)
    look_files, looks = damage_looks(mapping, masks, out)
    files += overlay_files + look_files
    layout = {'body': {'cells_long': round(CELLS_LONG, 3), 'draw_size': list(DRAW), 'pixels_a_cell': PIXELS_PER_CELL,
                       'width_cells': round(result['width_cells'], 2), 'colours': result['colours'], 'pick_to_texture': mapping.total,
                       'nose_at_cells': mapping.cells(CENTRE_X, NOSE_Y)[1], 'fuselage_half_width_cells': round(-mapping.cells(SIDE_X, 0)[0], 2),
                       'ui_icon_scale': round(CANVAS[1] / CANVAS[0], 4)},
              'propellers': {'draw_size': [round(side, 4) for side in PROPELLER_DRAW], 'hubs': paired, 'hubs_as_measured': hubs,
                             'hub_is': "the blades' plane, a little ahead of the line at the spinner's base, on the engine's centre line", 'picture': measured},
              'damage_looks': looks, 'overlays': places}
    layout_path.write_text(json.dumps(layout, indent=2), encoding='utf-8')
    record = {'tool': 'assets/phobos-vehicles/export_ac130u.py',
              'made': 'Made with generative AI (Google Nano Banana Pro through fal.ai, the owner\'s picks of 29 Dec 2026), then exported by '
                      'script: cut out, black spinners, paint by region and part, the propeller and its blur by script',
              'picks': picked(),
              'prescale': prescale, 'paint': PAINT, 'pixels_a_cell': PIXELS_PER_CELL, 'flecks': len(flecks), 'files': {p.name: sha(p) for p in files}}
    record_path(out).write_text(json.dumps(record, indent=2), encoding='utf-8')
    print(f'hubs {paired}; propeller drawSize {layout["propellers"]["draw_size"]}')
    if shipping:
        print(f'{len(files)} textures shipped to {out}; not drawn yet, so staged only: {", ".join(WAITS_FOR)}')
        return 0
    print(f'{len(files)} textures in {out}; cards:')
    print('\n'.join(str(path) for path in cards(out, layout, art_paths.work('cards', 'ac130u-export'))))
    return 0


if __name__ == '__main__':
    sys.exit(main())
