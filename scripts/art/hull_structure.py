"""The strategic submarine's structure pictures, built from the owner's paid sheet hull-structure (19 Dec 2026): both tries, try 1 for her
main deck and try 2 for her plant room (the owner's note on the pick: "Maybe the both of these will turn out useful too?").

    python scripts/art/hull_structure.py            builds every picture below, with its records
    python scripts/art/hull_structure.py --to DIR   the same pictures in DIR, to look at, with no records

Each try's sheet is cut as cut_sheet.py cuts it (art_plan.cut "ai": through the background AI's masks), six pieces of 128 px. Then:

- a wall's linked atlas (RimWorld's CornerFiller, 4 by 4 cells of 128 px, each showing only its middle 96 px, read from the bottom row up:
  Verse.MaterialAtlasPool, checked in the 1.7 code 19 Dec 2026), one cell for each of the 16 ways a wall joins its neighbours (LinkDirections:
  up 1, right 2, down 4, left 8). Each cell is the straight piece's plain panel (its beam blended out, row by row) with the beam laid on as a
  stub in the middle and an arm toward every neighbour it joins. A corner of exactly two neighbours at right angles takes the curved piece's
  beam instead, bent so it meets the straight beam exactly: the drawn curve ran off the cell's middle (try 1 by 13 px, try 2 near the
  edges), so the band of the curve is mapped, radius by radius, onto the band the straight beam runs in;
- the bulkhead's atlas the same way from its piece (its bar turned upright first), with no curve;
- the watertight door's mover: the door's left half on a clear right half, as the game draws two leaves, the second mirrored, sliding apart
  (Building_Door.DrawMovers), so a shut door shows the whole picture;
- her deck plating as a terrain: the deck plate at 64 px a cell, 16 by 16 on one 1,024 px picture (the agent's reading [I] that the game draws
  terrain at about 64 px a cell; the shader keeps its scale, so it is to be looked at in play);
- the pieces themselves where a Def shows them whole: the hatch, and the menu icons.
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
import ship_picks  # noqa: E402

REQUEST = ROOT / 'assets/phobos-submarines/requests/hull-paid.json'
NAME = 'hull-structure'
OUT = 'mods/PhobosSubmarines/Common/Textures/Phobos/Submarines/Structure'
CELL = 128  # Each piece's side, as the request cuts it.
ATLAS_CELL = 128  # One cell of a linked atlas; the game shows its middle three quarters.
SHOWN = 96  # ATLAS_CELL * 0.75: what of an atlas cell the game draws (scale 0.1875 of a 4-cell atlas).
UP, RIGHT, DOWN, LEFT = 1, 2, 4, 8
DARK = 150  # Darker than this, on the light panel, is the beam or the frame.
CURVE_DARK = 165  # The curve's band, straps and rivets included, is darker than this.
EDGE = 10  # The frame's width and a little more, left out where the curve's band is measured.
GROUND = (40, 42, 46, 255)  # Under every wall cell: a wall covers the floor, so a clear pixel at a piece's edge would show black. The frame's own
# near-black steel, so the frame reads on unchanged.
TERRAIN_CELL = 64  # Pixels a cell of terrain, as the agent reads the game's floors [I].
TERRAIN_CELLS = 16  # Cells across the terrain picture: 1,024 px.

# What each try makes, and where. Corner is where the curved piece's arc is centred, as it was drawn.
TRIES = {
    '1': {'corner': 'se', 'folder': OUT, 'why': "her main deck's structure: the owner's pick of 19 Dec 2026 (try 1)",
          'make': ['wall', 'bulkhead', 'door', 'deck', 'hatch', 'icons']},
    '2': {'corner': 'nw', 'folder': OUT + '/PlantRoom', 'why': "her plant room's structure: the other try, on the owner's note on the pick, "
          '"Maybe the both of these will turn out useful too?"', 'make': ['wall', 'deck', 'hatch', 'icons']},
}


def pieces(pick):
    """The try's six pieces, by name, as cut_sheet.py cuts them."""
    entry = next(e for e in json.loads(REQUEST.read_text(encoding='utf-8')) if e['name'] == NAME)
    plan = entry['art_plan']
    source = REQUEST.parent.parent / 'generated' / NAME / f'{NAME}-{pick}.png'
    picture = cut_sheet.transparent(source) or cut_sheet.ai_cut(source)
    parts = cut_sheet.objects(picture, *plan['sheet'])
    return entry, source, {p['name']: cut_sheet.sized(part, p['size'], p.get('square', False)) for p, part in zip(plan['pieces'], parts)}


def rgba(image):
    return np.asarray(image.convert('RGBA')).astype(float)


def beam_columns(piece):
    """The columns an upright beam or bar runs in: dark down most of the middle rows, inside the frame."""
    v = rgba(piece)[..., :3].mean(axis=2)
    share = (v[CELL // 4:3 * CELL // 4] < DARK).mean(axis=0)
    columns = [x for x in range(EDGE + 2, CELL - EDGE - 2) if share[x] > 0.6]
    return min(columns), max(columns)


def panel(piece, columns):
    """The piece with its upright beam blended out: each row's pixels across the beam, and two beside it, drawn straight between the panel
    pixels either side. Its frame and the panel's lines across stay."""
    a = rgba(piece)
    left, right = columns[0] - 3, columns[1] + 3
    for x in range(left + 1, right):
        share = (x - left) / (right - left)
        a[:, x] = a[:, left] * (1 - share) + a[:, right] * share
    return Image.fromarray(a.round().astype(np.uint8))


def arms(piece, columns):
    """The beam's stub and its arm upward, each as a clear picture with only the beam on it: the others are the arm turned."""
    a = np.asarray(piece.convert('RGBA')).copy()
    beam = np.zeros_like(a)
    beam[:, columns[0]:columns[1] + 1] = a[:, columns[0]:columns[1] + 1]
    middle = (columns[0] + columns[1]) // 2
    half = (columns[1] - columns[0]) // 2 + 1
    stub = np.zeros_like(a)
    stub[middle - half:middle + half + 1] = beam[middle - half:middle + half + 1]
    up = np.zeros_like(a)
    up[:middle + 1] = beam[:middle + 1]
    return Image.fromarray(stub), Image.fromarray(up)


CORNERS = {'se': (CELL, CELL), 'sw': (0, CELL), 'nw': (0, 0), 'ne': (CELL, 0)}
TURNS_TO_SE = {'se': 0, 'ne': 90, 'nw': 180, 'sw': 270}  # Degrees anticlockwise that take a corner's arc to the bottom right.


def bent_curve(curve, corner, columns):
    """The curved piece's beam, bent onto the straight beam's band, as an arc about the bottom-right corner joining down and right. Its band
    is measured from the curve's dark pixels; each pixel of the new band takes the curve's pixel at the matching depth through the band,
    along the same line from the corner."""
    a = rgba(curve)
    cx, cy = CORNERS[corner]
    ys, xs = np.mgrid[0:CELL, 0:CELL]
    r = np.hypot(xs + 0.5 - cx, ys + 0.5 - cy)
    v = a[..., :3].mean(axis=2)
    inside = (xs >= EDGE) & (xs < CELL - EDGE) & (ys >= EDGE) & (ys < CELL - EDGE)
    band = r[(v < CURVE_DARK) & inside & (a[..., 3] > 200)]
    r0, r1 = np.percentile(band, 3), np.percentile(band, 97)
    # The new band, about the bottom-right corner: as far from it as the straight beam's columns are from the far edge.
    b0, b1 = CELL - 1 - columns[1] + 0.5, CELL - columns[0] - 0.5
    out = np.zeros((CELL, CELL, 4))
    d = np.hypot(CELL - (xs + 0.5), CELL - (ys + 0.5))
    angle = np.arctan2(CELL - (ys + 0.5), CELL - (xs + 0.5))  # 0 along the bottom edge, a right angle up the right edge
    # The source arc's own angle runs about its corner; turn the bottom-right angle into it.
    turn = np.radians(TURNS_TO_SE[corner])
    depth = r0 + (d - b0) * (r1 - r0) / (b1 - b0)
    # A point at angle t about the bottom-right corner, leftward and upward, is the same point of the arc turned back to its own corner.
    ux, uy = -np.cos(angle), -np.sin(angle)  # from the bottom-right corner into the cell
    c, s = np.cos(turn), np.sin(turn)
    # Undo the anticlockwise turn (image y runs down, so anticlockwise on screen is (x, y) -> (x cos + y sin, -x sin + y cos)).
    sx, sy = ux * c - uy * s, ux * s + uy * c
    px = cx + sx * depth
    py = cy + sy * depth
    keep = (d >= b0 - 0.5) & (d <= b1 + 0.5)
    pxi = np.clip(px.round().astype(int), 0, CELL - 1)
    pyi = np.clip(py.round().astype(int), 0, CELL - 1)
    out[keep] = a[pyi[keep], pxi[keep]]
    edge = np.clip(np.minimum(d - (b0 - 0.5), (b1 + 0.5) - d), 0, 1)
    out[..., 3] = np.where(keep, out[..., 3] * edge, 0)
    return Image.fromarray(out.round().astype(np.uint8))


def wall_cells(straight, curve=None, corner=None):
    """The 16 cells of a wall, by link set."""
    columns = beam_columns(straight)
    base = panel(straight, columns)
    stub, up = arms(straight, columns)
    turned = {UP: up, RIGHT: up.rotate(-90), DOWN: up.rotate(180), LEFT: up.rotate(90)}
    bend = bent_curve(curve, corner, columns) if curve is not None else None
    elbows = {DOWN | RIGHT: 0, UP | RIGHT: 90, UP | LEFT: 180, DOWN | LEFT: 270}  # anticlockwise from the bottom-right elbow
    cells = []
    for links in range(16):
        cell = base.copy()
        if bend is not None and links in elbows:
            cell.alpha_composite(bend.rotate(elbows[links]))
        else:
            for direction, arm in turned.items():
                if links & direction:
                    cell.alpha_composite(arm)
            cell.alpha_composite(stub)
        ground = Image.new('RGBA', cell.size, GROUND)
        ground.alpha_composite(cell)
        cells.append(ground)
    return cells


def atlas(cells):
    """The 4 by 4 atlas the game reads: cell i at column i % 4 and row i // 4 counted from the bottom, each cell shrunk to the 96 px the game
    shows and its edge pixels carried out to the cell's border, so no neighbour bleeds in."""
    sheet = Image.new('RGBA', (4 * ATLAS_CELL, 4 * ATLAS_CELL), (0, 0, 0, 0))
    pad = (ATLAS_CELL - SHOWN) // 2
    for i, cell in enumerate(cells):
        shown = np.asarray(cell.convert('RGBa').resize((SHOWN, SHOWN), Image.LANCZOS).convert('RGBA'))
        tile = np.pad(shown, ((pad, pad), (pad, pad), (0, 0)), mode='edge')
        sheet.paste(Image.fromarray(tile), ((i % 4) * ATLAS_CELL, (3 - i // 4) * ATLAS_CELL))
    return sheet


def mover(door):
    """The door's left half on a clear right half: the game draws it twice, the second mirrored."""
    a = np.asarray(door.convert('RGBA')).copy()
    a[:, CELL // 2:, 3] = 0
    return Image.fromarray(a)


def terrain(plate):
    """The deck plate at TERRAIN_CELL a cell, TERRAIN_CELLS by TERRAIN_CELLS, fully opaque."""
    small = plate.convert('RGBa').resize((TERRAIN_CELL, TERRAIN_CELL), Image.LANCZOS).convert('RGBA')
    ground = Image.new('RGBA', small.size, GROUND)
    ground.alpha_composite(small)
    return Image.fromarray(np.tile(np.asarray(ground), (TERRAIN_CELLS, TERRAIN_CELLS, 1)))


def build(pick):
    """Every picture a try makes, as {relative path: (picture, how it was made)}."""
    plan = TRIES[pick]
    entry, source, p = pieces(pick)
    folder = plan['folder']
    made = {}
    if 'wall' in plan['make']:
        made[f'{folder}/Wall_Atlas.png'] = (atlas(wall_cells(p['WallStraight'], p['WallCurved'], plan['corner'])),
                                            'a linked wall atlas built from the straight and curved pieces')
    if 'bulkhead' in plan['make']:
        made[f'{folder}/Bulkhead_Atlas.png'] = (atlas(wall_cells(p['Bulkhead'].rotate(90))),
                                                'a linked wall atlas built from the bulkhead piece, its bar turned upright')
    if 'door' in plan['make']:
        made[f'{folder}/WatertightDoor_Mover.png'] = (mover(p['WatertightDoor']), "the door's left half, for the game's two sliding leaves")
        made[f'{folder}/WatertightDoor.png'] = (p['WatertightDoor'], 'the door piece whole, for its icon')
    if 'deck' in plan['make']:
        made[f'{folder}/DeckPlating.png'] = (terrain(p['DeckPlate']), f'the deck plate at {TERRAIN_CELL} px a cell, {TERRAIN_CELLS} by {TERRAIN_CELLS}')
    if 'hatch' in plan['make']:
        made[f'{folder}/Hatch.png'] = (p['Hatch'], 'the hatch piece whole')
    if 'icons' in plan['make']:
        made[f'{folder}/WallStraight.png'] = (p['WallStraight'], 'the straight wall piece whole, for its icon')
        if 'bulkhead' in plan['make']:
            made[f'{folder}/Bulkhead.png'] = (p['Bulkhead'], 'the bulkhead piece whole, for its icon')
    return entry, source, made


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--to', type=Path, help='write the pictures here to look at, with no records')
    args = parser.parse_args(argv)
    request = REQUEST.relative_to(ROOT).as_posix()
    for pick, plan in TRIES.items():
        entry, source, made = build(pick)
        try_record = json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
        for rel, (picture, how) in made.items():
            if args.to:
                place = args.to / f'try{pick}' / Path(rel).name
                place.parent.mkdir(parents=True, exist_ok=True)
                picture.save(place)
                continue
            target = ROOT / rel
            landed = art_paths.landing(target)
            landed.parent.mkdir(parents=True, exist_ok=True)
            picture.save(landed, optimize=True)
            export = {'target': rel, 'source': source.relative_to(ROOT).as_posix(), 'source_sha256': sha(source),
                      'target_sha256': sha(landed), 'size': list(picture.size), 'date': dt.datetime.now().isoformat(timespec='seconds'),
                      'tool': f'hull_structure.py: {how}'}
            art_paths.record_path(target.with_suffix('.export.json')).write_bytes((json.dumps(export, indent=2) + '\n').encode('utf-8'))
            text = (f'# {target.stem}\n\n{ship_picks.made_with(try_record)} {entry["title"]}, try {pick}: {plan["why"]}. The request is '
                    f"`{request}`. Its references were our own approved art, for style only; no game or other author's art was uploaded or "
                    f'used. Cut by `scripts/art/cut_sheet.py` through the background AI\'s masks, then {how} by `scripts/art/hull_structure.py`. '
                    'The master and its record go to the `art-masters` branch.\n\n'
                    f'- Master: `{source.stem}`, SHA-256 `{sha(source)}`\n- `{target.name}`: SHA-256 `{sha(landed)}` (see its export.json)\n')
            base = target.with_suffix('')
            art_paths.record_path(base.with_name(base.name + '.record.md')).write_bytes(text.encode('utf-8'))
            print('wrote', rel, picture.size)
    return 0


if __name__ == '__main__':
    sys.exit(main())
