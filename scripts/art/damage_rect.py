"""Fit a building's damageData rect to its picture, so the game's own scratches fall on the building and not on the bare ground round it.

With no damageData the game scatters its scratches over the whole footprint (SectionLayer_BuildingsDamage.PrintScratches, from its code):
3 of them, plus one for every 1.85 cells of area past four, each a square min(half the rect's shorter side, 1 cell) across, their centres
kept half a scratch inside the rect. On a round picture that leaves the corners' scratches on the grass. A damageData rect, in cells from
the footprint's lower-left corner, narrows where they go, and turns with a rotatable building as its picture does (a Graphic_Single
picture turns with the building unless drawRotated is off).

This finds the largest rectangle inside the picture's solid outline (alpha at least ALPHA), kept INSET cells inside its rim, within the
footprint, and prints it as the Def's <rect>. Each rect is an agent placement, measured from the picture, for the owner to revise; the
Defs carry the figures this prints (docs/development/damage-marks.md, "Round and odd-shaped buildings").

    python scripts/art/damage_rect.py                         every building in BUILDINGS: its rect, and whether its Def has it
    python scripts/art/damage_rect.py --preview PNG           also a sheet of each laid on its building, outside the repository
    python scripts/art/damage_rect.py --only PhobosFarming_Silo

The preview shows the footprint's cells in red, the rect in yellow, and the game's scratches as it would place them on three buildings of
different ID at the last hit point (all of them shown), drawn as squares at a random turn.
"""
import argparse
import math
import random
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
ALPHA = 128  # A pixel at least this opaque is part of the building [A].
INSET = 0.12  # Cells kept clear inside the picture's rim [A].
GRID = 40  # Grid steps a cell when fitting: a rect's figures come to 1/40 of a cell.

RADIO = 'PhobosRadioFramework/Common/Textures/Phobos/Radio/Things'

# defName: (picture under mods/, footprint cells (x, z), cells the picture is drawn across (x, z), its drawOffset's z, the Def's file)
BUILDINGS = {
    'PhobosRadio_GreatDish': (f'{RADIO}/Telescopes/GreatDishTower.png', (7, 7), (7.86, 7.86), 0,
                              'PhobosRadioFramework/Telescopes/Defs/Telescopes.xml'),
    'PhobosRadio_GreatBowl': (f'{RADIO}/Telescopes/GreatBowl.png', (25, 25), (28.5, 28.5), 0,
                              'PhobosRadioFramework/Telescopes/Defs/Telescopes.xml'),
    'PhobosRadio_SatelliteDish': (f'{RADIO}/SkyGear/SatelliteDishStand.png', (3, 3), (3, 3), 0,
                                  'PhobosRadioFramework/SkyGear/Defs/SkyGear.xml'),
    'PhobosRadio_BounceArray': (f'{RADIO}/SkyGear/SatelliteDishStand.png', (3, 3), (3, 3), 0,
                                'PhobosRadioFramework/SkyGear/Defs/SkyGear.xml'),
    'PhobosRadio_SkyAntenna': (f'{RADIO}/SkyGear/SkyAntenna.png', (1, 1), (1.3, 1.95), 0.55,
                               'PhobosRadioFramework/SkyGear/Defs/SkyGear.xml'),
    'PhobosRadio_SkyAntennaLarge': (f'{RADIO}/SkyGear/SkyAntennaLarge.png', (1, 1), (1.9, 2.85), 0.85,
                                    'PhobosRadioFramework/SkyGear/Defs/SkyGear.xml'),
    'PhobosRadio_LauncherMediumRange': ('PhobosRadioFramework/AirDefence/Textures/Phobos/Radio/Things/AirDefence/LauncherMediumRange.png',
                                        (3, 3), (3, 3), 0, 'PhobosRadioFramework/AirDefence/Defs/AirDefence.xml'),
    'PhobosRadio_FireControlLongRange': ('PhobosRadioFramework/AirDefence/Textures/Phobos/Radio/Things/AirDefence/FireControlLongRange.png',
                                         (4, 4), (4, 4), 0, 'PhobosRadioFramework/AirDefence/Defs/AirDefence.xml'),
    'PhobosFarming_FieldBin': ('PhobosFarming/Common/Textures/Phobos/Farming/FieldBin/FieldBin.png', (3, 3), (3, 3), 0,
                               'PhobosFarming/Common/Defs/Phobos/Farming/Buildings_GrainStores.xml'),
    'PhobosFarming_Silo': ('PhobosFarming/Common/Textures/Phobos/Farming/Silo/Silo.png', (4, 4), (4, 4), 0,
                           'PhobosFarming/Common/Defs/Phobos/Farming/Buildings_GrainStores.xml'),
}


def solid_grid(picture, size, drawn, lift):
    """The picture's solid outline, shrunk by INSET, on a grid of GRID steps a cell over the footprint (row 0 at its top)."""
    alpha = picture.getchannel('A').point(lambda a: 255 if a >= ALPHA else 0)
    per_cell_x, per_cell_z = picture.width / drawn[0], picture.height / drawn[1]
    shrink = max(1, round(INSET * per_cell_x))
    # Shrunk by a blur kept only where nearly whole (Pillow's MinFilter divides by zero on this machine's Python 3.14 build).
    alpha = alpha.filter(ImageFilter.BoxBlur(shrink)).point(lambda a: 255 if a > 250 else 0)
    # The footprint's part of the picture: the picture is drawn centred on the footprint, lifted by its drawOffset's z.
    left = (drawn[0] - size[0]) / 2 * per_cell_x
    top = (drawn[1] / 2 + lift - size[1] / 2) * per_cell_z
    box = (round(left), round(top), round(left + size[0] * per_cell_x), round(top + size[1] * per_cell_z))
    grid = alpha.crop(box).resize((size[0] * GRID, size[1] * GRID), Image.NEAREST)
    data = grid.load()
    return [[data[x, y] > 0 for x in range(grid.width)] for y in range(grid.height)]


def largest_rect(solid):
    """The largest all-solid rectangle (left, top, width, height) in grid steps, by the histogram method."""
    width = len(solid[0])
    heights = [0] * width
    best = (0, 0, 0, 0, 0)
    for row, cells in enumerate(solid):
        for col in range(width):
            heights[col] = heights[col] + 1 if cells[col] else 0
        stack = []
        for col in range(width + 1):
            h = heights[col] if col < width else 0
            start = col
            while stack and stack[-1][1] >= h:
                start, top = stack.pop()
                if top * (col - start) > best[0]:
                    best = (top * (col - start), start, row - top + 1, col - start, top)
            stack.append((start, h))
    return best[1:]


def fit(picture, size, drawn, lift):
    """The rect in cells from the footprint's lower-left corner, (x, y, width, height), to two places."""
    left, top, width, height = largest_rect(solid_grid(picture, size, drawn, lift))
    w, h = width / GRID, height / GRID
    return tuple(round(v, 2) for v in (left / GRID, size[1] - (top / GRID + h), w, h))


def scratches(rect, seed):
    """Where the game puts every scratch in rect (cells), and their size: its PrintScratches and AddScratch, with Python's random."""
    x, y, w, h = rect
    count = 3 + (round((w * h - 4) * 0.54) if w * h > 4 else 0)
    size = min(0.5 * min(w, h), 1)
    x, y, w, h = x + size / 2, y + size / 2, w - size, h - size
    rng = random.Random(seed)
    min_dist = max(w, h) * 0.7
    placed = []
    for _ in range(count):
        while min_dist >= 0.001:
            tries = [(rng.random() * w, rng.random() * h) for _ in range(5)]
            found = next((p for p in tries if all((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2 >= min_dist ** 2 for q in placed)), None)
            if found:
                placed.append(found)
                break
            min_dist *= 0.85
    return [(x + px, y + py, rng.random() * 360) for px, py in placed], size


def def_rect(file, name):
    """The rect the Def writes now, or None."""
    text = (ROOT / 'mods' / file).read_text(encoding='utf-8')
    block = re.search(rf'<defName>{name}</defName>(.*?)</ThingDef>', text, re.S)
    found = block and re.search(r'<damageData>\s*<rect>\(([^)]*)\)</rect>', block.group(1))
    return tuple(float(v) for v in found.group(1).split(',')) if found else None


def preview_tile(name, picture, size, drawn, lift, rect, tile=420):
    span = max(drawn[0], drawn[1] + 2 * abs(lift), size[0], size[1])
    per_cell = tile * 0.92 / span
    canvas = Image.new('RGBA', (tile, tile + 22), (78, 74, 58, 255))
    centre_x, centre_z = tile / 2, tile / 2  # the footprint's centre
    shown = (round(drawn[0] * per_cell), round(drawn[1] * per_cell))
    canvas.alpha_composite(picture.resize(shown, Image.LANCZOS),
                           (round(centre_x - shown[0] / 2), round(centre_z - lift * per_cell - shown[1] / 2)))
    draw = ImageDraw.Draw(canvas)

    def at(cx, cz):  # cells from the footprint's lower-left to canvas pixels
        return centre_x + (cx - size[0] / 2) * per_cell, centre_z - (cz - size[1] / 2) * per_cell

    for k in range(size[0] + 1):
        draw.line([at(k, 0), at(k, size[1])], fill=(255, 40, 40, 110))
    for k in range(size[1] + 1):
        draw.line([at(0, k), at(size[0], k)], fill=(255, 40, 40, 110))
    for seed, colour in ((11, (30, 30, 30, 170)), (2903, (60, 30, 90, 150)), (77777, (20, 70, 90, 150))):
        marks, mark_size = scratches(rect, seed)
        reach = mark_size * per_cell / 2 * math.sqrt(2)
        for cx, cz, turn in marks:
            px, pz = at(cx, cz)
            draw.polygon([(px + reach * math.cos(math.radians(turn + a)), pz + reach * math.sin(math.radians(turn + a)))
                          for a in (45, 135, 225, 315)], outline=colour, width=2)
    x, y, w, h = rect
    draw.rectangle([at(x, y + h), at(x + w, y)], outline=(255, 220, 40, 255), width=2)
    draw.text((6, tile + 4), f'{name}  ({x:g},{y:g},{w:g},{h:g})', fill=(240, 240, 240, 255))
    return canvas


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--preview', metavar='PNG', help='also write a sheet of each laid on its building to this file, outside the repository')
    parser.add_argument('--only', metavar='DEFNAME', action='append', help='only this building (repeatable)')
    args = parser.parse_args()
    tiles = []
    for name, (path, size, drawn, lift, file) in BUILDINGS.items():
        if args.only and name not in args.only:
            continue
        picture = Image.open(ROOT / 'mods' / path).convert('RGBA')
        rect = fit(picture, size, drawn, lift)
        written = def_rect(file, name)
        state = 'the Def has it' if written == rect else f'the Def has {written}' if written else 'not in the Def yet'
        print(f'{name}: <damageData><rect>({rect[0]:g},{rect[1]:g},{rect[2]:g},{rect[3]:g})</rect></damageData>  ({state})')
        if args.preview:
            tiles.append(preview_tile(name, picture, size, drawn, lift, rect))
    if args.preview and tiles:
        columns = min(4, len(tiles))
        rows = (len(tiles) + columns - 1) // columns
        sheet = Image.new('RGB', (tiles[0].width * columns, tiles[0].height * rows), (40, 38, 34))
        for i, tile in enumerate(tiles):
            sheet.paste(tile.convert('RGB'), ((i % columns) * tile.width, (i // columns) * tile.height))
        sheet.save(args.preview)
        print('wrote', args.preview)


if __name__ == '__main__':
    main()
