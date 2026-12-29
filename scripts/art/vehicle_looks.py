"""A vehicle's damage looks and its fittings' and upgrades' overlays, each cut to what it shows instead of drawn on the whole vehicle's canvas
(29 Dec 2026). Free, Pillow only; the one code behind the C-27J's, the Osprey's and every later aircraft's.

    python scripts/art/vehicle_looks.py xml mods/PhobosVehicles/Textures/Phobos/Vehicles/C27J/C27J.layout.json    the Def's lines
    python scripts/art/vehicle_looks.py check                                                                    every Def against its layout

An exporter makes a look on the body's canvas as before, then `write_look` cuts it and gives where it goes; the exporter puts that under
`damage_looks` or `overlays` in the vehicle's .layout.json, and `xml` prints the drawSize and offsets the Def or patch takes from it. An
exporter's `--looks` makes the looks alone again, on the body already shipped (`replace_looks`). An overlay no Def draws yet says so in its
layout, as `waits_for`.
tests/test_vehicle_looks.py holds each Def to its layout, and each layout to its pictures.

Why the cut has the shape it has, from Vehicle Framework's code (1.7, read 29 Dec 2026):

- **In the world** (`Graphic_Rgb.ParallelGetPreRenderResults`) a Graphic_Vehicle look is drawn at its facing's own offset, turned by the
  same angle as the picture, so a cut look stays in its place on diagonals and in a bank. drawSize is given for north and turned a quarter
  for east and west, so one drawSize serves every facing, as our east and south pictures are the north turned. West is the east mirrored,
  so its offset is the east's mirrored too, never the north turned the other way.
- **In a portrait** (`VehicleDef.ScaleDrawRatio`) a look is scaled by its width or by its height, whichever is the smaller share of the
  vehicle's. A long thin cut on a vehicle of another shape would take the other one, and be drawn at another scale than the whole canvas
  was. So a cut is widened until it is scaled as the whole canvas is (`cut_size`).
- **On the Waylith engine** a compressed picture is unpacked to four times the memory when a level of it four or more pixels tall has a
  height that is not a multiple of four (phobos-modkit's docs/rimworld-textures.md). Sides in steps of 64 px keep five levels or more
  compressed once the installer has shortened the chain.
"""
import argparse
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET

from PIL import Image, ImageChops

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import export_vehicle as ev  # noqa: E402

STEP = 64      # A cut's sides are multiples of this many pixels (above, Waylith)
GRID = 8       # A cut starts on this grid, in every facing: the same 4 px compression blocks and the same first smaller levels as the whole canvas
MARGIN = 12    # Clear pixels round the marks, at least 8 after the grid: nothing bleeds in from the far edge when the picture is smoothed
CRACKS = ROOT / 'assets/vehicle-systems/generated/cracked-windscreen/cracked-windscreen-1.png'   # One master for every vehicle's glass
GLASS_TOOL = ROOT / 'assets/vehicle-systems/lay_cracked_glass.py'
KINDS = ('damage_looks', 'overlays')   # Where a layout keeps them: a part's marks, and what a fitting or an upgrade adds
OFFSET_FIELDS = {'north': 'drawOffsetNorth', 'east': 'drawOffsetEast', 'south': 'drawOffsetSouth', 'west': 'drawOffsetWest'}


def up(value, step):
    return -(-value // step) * step


def cut_size(width, height, canvas):
    """The cut's size for marks this large on this canvas (pixels, facing north): in steps, and of a shape a portrait scales as it scales
    the whole canvas, in every facing."""
    across, along = canvas
    w, h = up(width + 2 * MARGIN, STEP), up(height + 2 * MARGIN, STEP)
    while h * across > w * along:          # North and south: scaled by its height, as the canvas is
        w += STEP
    if along >= across:                    # East and west of a vehicle longer than wide: by its height again
        while h * along < w * across:
            h += STEP
    return w, h


def cut_box(marks_box, canvas):
    """Where to cut: the marks' box in the middle, on the grid. It may reach past the canvas, where there is nothing."""
    if canvas[0] % GRID or canvas[1] % GRID:
        raise ValueError(f'the canvas {canvas} is not in steps of {GRID} px, so a turned look would lose its grid')
    left, top, right, bottom = marks_box
    w, h = cut_size(right - left, bottom - top, canvas)
    x = round(((left + right) / 2 - w / 2) / GRID) * GRID
    y = round(((top + bottom) / 2 - h / 2) / GRID) * GRID
    return x, y, x + w, y + h


def placement(box, canvas, pixels_per_cell):
    """drawSize and each facing's offset in cells from the vehicle's middle (x right, z up the screen), for a cut out of its canvas."""
    x = ((box[0] + box[2]) / 2 - canvas[0] / 2) / pixels_per_cell
    z = -((box[1] + box[3]) / 2 - canvas[1] / 2) / pixels_per_cell
    places = {'north': (x, z), 'east': (z, -x), 'south': (-x, -z), 'west': (-z, -x)}
    return {'draw_size': [round((box[2] - box[0]) / pixels_per_cell, 4), round((box[3] - box[1]) / pixels_per_cell, 4)],
            'offsets': {facing: [round(a, 4) + 0.0, round(b, 4) + 0.0] for facing, (a, b) in places.items()}}


def write_look(picture, out, name, pixels_per_cell):
    """A look on the body's canvas, facing north, cut to its marks and written in the three facings. Returns the files and the placement."""
    marks = picture.getchannel('A').getbbox()
    if marks is None:
        raise ValueError(f'{name} has no marks at all')
    box = cut_box(marks, picture.size)
    return ev.write_facings(picture.crop(box), out, name), placement(box, picture.size, pixels_per_cell)


def laid(cut, place, canvas, pixels_per_cell, facing='north'):
    """A cut look back on an empty canvas, where the game draws it in this facing: canvas is the facing's own size in pixels."""
    across, up_the_screen = place['offsets'][facing]
    x = canvas[0] / 2 + across * pixels_per_cell - cut.width / 2
    y = canvas[1] / 2 - up_the_screen * pixels_per_cell - cut.height / 2
    if abs(x - round(x)) > 0.05 or abs(y - round(y)) > 0.05:
        raise ValueError(f'the look would lie between pixels, at {x}, {y}')
    whole = Image.new('RGBA', canvas, (0, 0, 0, 0))
    whole.paste(cut, (round(x), round(y)))
    return whole


def part_marks(masks, picture_size, marks_master, mapping, pixels_per_cell, rotate, start):
    """A part's damage on the body's canvas: a marks master's marks clipped to the part's masks on the body's picture (each an L picture of
    that size), shrunk premultiplied by the body's own mapping (its total scale, offset and canvas), so a hole is the tanker's size in cells."""
    mask = Image.new('L', picture_size, 0)
    for path in masks:
        mask = ImageChops.lighter(mask, Image.open(path).convert('L'))
    box = mask.getbbox()
    marks = ev.clip_marks(ev.damage_marks(marks_master, mapping.total, pixels_per_cell, rotate), mask, box, start)
    size = (max(1, round(marks.width * mapping.total)), max(1, round(marks.height * mapping.total)))
    small = marks.convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')
    canvas = Image.new('RGBA', tuple(mapping.canvas), (0, 0, 0, 0))
    tx, ty = box[0] * mapping.total + mapping.offset[0], box[1] * mapping.total + mapping.offset[1]
    canvas.alpha_composite(small, (max(0, round(tx)), max(0, round(ty))), (max(0, -round(tx)), max(0, -round(ty))))
    return canvas


def cracked_glass(body_north, out, name, pixels_per_cell, where=()):
    """Cracks over a vehicle's own glass, by the one tool every vehicle's glass uses, from its exported north; then cut as any look. where: that
    tool's own arguments for glass that is not at the front, or is gold."""
    with tempfile.TemporaryDirectory() as folder:
        whole = Path(folder) / 'glass'
        subprocess.run([sys.executable, str(GLASS_TOOL), str(CRACKS), str(body_north), str(whole), *map(str, where)], check=True, stdin=subprocess.DEVNULL)
        with Image.open(f'{whole}_north.png') as picture:
            north = picture.convert('RGBA')
    return write_look(north, out, name, pixels_per_cell)


def replace_looks(layout_path, record_path, files, looks, overlays):
    """The looks and overlays made again on a body already shipped: their placements in its layout and their hashes in its export record, and
    nothing else of either touched."""
    layout = json.loads(layout_path.read_text(encoding='utf-8'))
    layout['damage_looks'], layout['overlays'] = looks, overlays
    layout_path.write_text(json.dumps(layout, indent=2), encoding='utf-8')
    record = json.loads(record_path.read_text(encoding='utf-8'))
    record['files'].update({path.name: ev.sha(path) for path in files})
    record['looks_cut_by'] = 'scripts/art/vehicle_looks.py: each look and overlay cut to what it shows, not a pixel of it changed (29 Dec 2026)'
    record_path.write_text(json.dumps(record, indent=2), encoding='utf-8')


def number(value):
    return f'{value:.4f}'.rstrip('0').rstrip('.')


def fields(place):
    """The graphicData fields a placement fills, by name."""
    size = place['draw_size']
    return {'drawSize': f'({number(size[0])}, {number(size[1])})',
            **{field: f'({number(place["offsets"][facing][0])}, 0, {number(place["offsets"][facing][1])})'
               for facing, field in OFFSET_FIELDS.items()}}


def placed(layout):
    """Every look and overlay a layout places, by texture name."""
    return {name: place for kind in KINDS for name, place in layout.get(kind, {}).items()}


def comp(layout, textures):
    """The whole CompProperties_PhobosDamageLooks a Def carries, from a layout and its texture folder (Phobos/Vehicles/F35B): each picture is named
    for its part, and the glass lies over the rest and shows at 70% health."""
    lines = ['<li Class="Phobos.VehicleSystems.CompProperties_PhobosDamageLooks">', '  <looks>']
    for name, place in sorted(layout['damage_looks'].items(), key=lambda look: not look[0].endswith('_DamageGlass')):
        part = name.split('_Damage', 1)[1]
        glass = part == 'Glass'
        lines += ['    <li>', f'      <part>{"PhobosGlass" if glass else part}</part>']
        lines += ['      <belowHealth>0.7</belowHealth>'] if glass else []
        lines += ['      <overlay>', '        <graphicData>', f'          <texPath>{textures}/{name}</texPath>',
                  '          <graphicClass>Vehicles.Graphic_Vehicle</graphicClass>', '          <shaderType>Cutout</shaderType>']
        lines += [f'          <{field}>{value}</{field}>' for field, value in fields(place).items()]
        lines += [f'          <layer>{3 if glass else 2}</layer>', '        </graphicData>', '      </overlay>', '    </li>']
    return '\n'.join(lines + ['  </looks>', '</li>'])


def layouts(root=ROOT):
    """Every shipped layout with looks or overlays: (its path, them by texture name)."""
    for path in sorted(Path(root).glob('mods/*/**/Textures/**/*.layout.json')):
        looks = placed(json.loads(path.read_text(encoding='utf-8')))
        if looks:
            yield path, looks


def drawings(root, wanted):
    """The graphicData in every Def and patch that draws one of these texture paths: {path: [(file, element)]}."""
    drawn = {}
    for kind in ('Defs', 'Patches'):
        for file in Path(root).glob(f'mods/*/**/{kind}/**/*.xml'):
            text = file.read_text(encoding='utf-8-sig')
            if any(path in text for path in wanted):
                for data in ET.fromstring(text).iter('graphicData'):
                    texture = (data.findtext('texPath') or '').strip()
                    if texture in wanted:
                        drawn.setdefault(texture, []).append((file, data))
    return drawn


def faults(root=ROOT):
    """Where a Def places a look elsewhere than its layout says, a look no Def draws, or a picture of another size than its layout's."""
    shipped = [(path, path.parent.as_posix().split('/Textures/', 1)[1], looks) for path, looks in layouts(root)]
    drawn = drawings(root, {f'{folder}/{name}' for _, folder, looks in shipped for name in looks})
    found = []
    for path, folder, looks in shipped:
        pixels = json.loads(path.read_text(encoding='utf-8'))['body'].get('pixels_a_cell', ev.PIXELS_PER_CELL)
        for name, place in looks.items():
            uses = drawn.get(f'{folder}/{name}', [])
            if not uses and 'waits_for' not in place:
                found.append(f'{name}: no Def draws it')
            if uses and 'waits_for' in place:
                found.append(f'{name}: {uses[0][0].name} draws it now, so its exporter must no longer say it waits for {place["waits_for"]}')
            for def_file, data in uses:
                for field, wanted in fields(place).items():
                    written = (data.findtext(field) or 'nothing').strip()
                    if written != wanted:
                        found.append(f'{def_file.name}: {name} has {field} {written}, its layout says {wanted}')
            for facing in ev.FACINGS:
                size = [round(side * pixels) for side in place['draw_size']]
                if facing == 'east':
                    size.reverse()
                with Image.open(path.parent / f'{name}_{facing}.png') as picture:
                    if list(picture.size) != size:
                        found.append(f'{name}_{facing}.png is {picture.size}, its layout says {size}')
    return found


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    commands = parser.add_subparsers(dest='command', required=True)
    xml = commands.add_parser('xml', help="the Def's drawSize and offsets for each look of a layout")
    xml.add_argument('layout', type=Path)
    whole = commands.add_parser('comp', help="the whole damage-looks comp a new vehicle's Def carries")
    whole.add_argument('layout', type=Path)
    whole.add_argument('textures', help='the texture folder the Def names, as Phobos/Vehicles/F35B')
    commands.add_parser('check', help='every Def against its layout, and every layout against its pictures')
    args = parser.parse_args(argv)
    if args.command == 'check':
        found = faults()
        print('\n'.join(found) if found else f'{sum(len(looks) for _, looks in layouts())} looks and overlays lie where their layouts say')
        return 1 if found else 0
    if args.command == 'comp':
        print(comp(json.loads(args.layout.read_text(encoding='utf-8')), args.textures.strip('/')))
        return 0
    for name, place in placed(json.loads(args.layout.read_text(encoding='utf-8'))).items():
        print(f'{name} (waits for {place["waits_for"]})' if 'waits_for' in place else name)
        for field, value in fields(place).items():
            print(f'  <{field}>{value}</{field}>')
    return 0


if __name__ == '__main__':
    sys.exit(main())
