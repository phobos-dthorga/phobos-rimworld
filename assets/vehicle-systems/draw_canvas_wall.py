"""Draw the canvas wall's linked atlas and menu icon by script (the docs audit's G3; the owner's choice of 17 Nov 2026 that the canvas
wall's atlas is drawn by script, and the owner's go of 29 Nov 2026), so Phobos_CanvasWall no longer borrows the game's smooth wall.

    python assets/vehicle-systems/draw_canvas_wall.py

The atlas follows the game's linked drawing (Verse.Graphic_Linked.LinkedDrawMatFrom and MaterialAtlasPool.MaterialAtlas, read with
scripts/query-code.py): 4 x 4 cells, cell i holding the wall linked on the bits north 1, east 2, south 4, west 8, at column i % 4 and
row i // 4 counted from the bottom of the picture (Unity's texture origin), each drawn from its middle three quarters (a 1/32 margin
of the whole atlas round each cell). The corner filler (Graphic_LinkedCornerFiller, linkType CornerFiller) paints a wall block's inner
corners with the single texel at UV (0.5, 0.6), so that texel is the canvas's top colour. Drawn in light greys: the Def's colour
(176, 164, 128) tints it canvas, as before. No AI, no game art and no other author's art.
"""
import hashlib
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import art_paths  # noqa: E402

OUT = ROOT / 'mods/PhobosFramework/Mods/VehicleFramework/Common/Textures/Phobos/VehicleSystems/Camp'
CELL = 128                 # pixels a cell of the atlas; its visible part is the middle 96
PAD = CELL // 8            # the margin round the visible part (1/32 of the atlas)
TOP = (226, 226, 222)      # the canvas seen from above, before the Def's tint
SEAM = (204, 204, 198)     # a sewn seam along the wall
FACE = (178, 178, 172)     # the hanging canvas of a wall's open south side
FOLD = (156, 156, 150)     # the folds in it
LINE = (34, 32, 30)        # the outline, near-black as the game's own
POLE = (88, 80, 70)        # the pole's cap
FACE_DEPTH = 24            # pixels of hanging canvas on an open south side
POLE_SHIFT = 18            # pixels a pole stands from the cell's centre toward its open sides


def cell(links: int) -> Image.Image:
    """One cell, margins included: open sides outlined, joined sides run to the cell's edge so neighbours meet without a seam."""
    n, e, s, w = (bool(links & bit) for bit in (1, 2, 4, 8))
    im = Image.new('RGBA', (CELL, CELL), TOP + (255,))
    d = ImageDraw.Draw(im)
    lo, hi = PAD, CELL - PAD - 1          # the visible part's first and last pixel
    left, right = (0 if w else lo), (CELL - 1 if e else hi)
    top, bottom = (0 if n else lo), (CELL - 1 if s else hi)
    # Outside the wall on an open side: transparent.
    if not w:
        d.rectangle((0, 0, lo - 1, CELL - 1), fill=(0, 0, 0, 0))
    if not e:
        d.rectangle((hi + 1, 0, CELL - 1, CELL - 1), fill=(0, 0, 0, 0))
    if not n:
        d.rectangle((0, 0, CELL - 1, lo - 1), fill=(0, 0, 0, 0))
    if not s:
        d.rectangle((0, hi + 1, CELL - 1, CELL - 1), fill=(0, 0, 0, 0))
    mid = CELL // 2
    # Seams along the run of the wall: across for an east-west run, down for a north-south one, both where it turns or stands alone.
    if e or w or not (n or s):
        d.line((left, mid - 18, right, mid - 18), fill=SEAM, width=2)
        d.line((left, mid + 18, right, mid + 18), fill=SEAM, width=2)
    if n or s or not (e or w):
        d.line((mid - 18, top, mid - 18, bottom), fill=SEAM, width=2)
        d.line((mid + 18, top, mid + 18, bottom), fill=SEAM, width=2)
    # An open south side shows the canvas hanging down to the ground, with its folds.
    if not s:
        face_top = hi - FACE_DEPTH
        d.rectangle((left, face_top, right, hi), fill=FACE)
        for x in range(left + 10, right, 14):
            d.line((x, face_top + 3, x, hi - 2), fill=FOLD, width=2)
        d.line((left, face_top, right, face_top), fill=LINE, width=2)
    # The outline on every open side.
    width = 4
    if not w:
        d.rectangle((lo, top, lo + width - 1, bottom), fill=LINE)
    if not e:
        d.rectangle((hi - width + 1, top, hi, bottom), fill=LINE)
    if not n:
        d.rectangle((left, lo, right, lo + width - 1), fill=LINE)
    if not s:
        d.rectangle((left, hi - width + 1, right, hi), fill=LINE)
    # A pole holding the canvas up, seen from above, where a frame has one: at an end, a corner or a junction, or a wall alone;
    # a straight run between them is canvas only. It stands toward the cell's open sides (a corner's pole at the outside of the corner),
    # clear of the quarter the game's corner filler paints over where walls meet diagonally (a 2 x 2 block).
    if not ((e and w and not (n or s)) or (n and s and not (e or w))):
        px = mid + POLE_SHIFT * ((not e) - (not w))
        py = min(mid + POLE_SHIFT * ((not s) - (not n)), hi - FACE_DEPTH - 12)  # never on the hanging face
        d.ellipse((px - 9, py - 9, px + 9, py + 9), fill=POLE, outline=LINE, width=3)
    return im


def atlas() -> Image.Image:
    im = Image.new('RGBA', (CELL * 4, CELL * 4), (0, 0, 0, 0))
    for i in range(16):
        im.alpha_composite(cell(i), ((i % 4) * CELL, (3 - i // 4) * CELL))
    # The corner filler's texel, UV (0.5, 0.6): the canvas top, so a 2 x 2 block of wall closes solid.
    x, y = round(0.5 * im.width), round((1 - 0.6) * im.height)
    ImageDraw.Draw(im).rectangle((x - 3, y - 3, x + 3, y + 3), fill=TOP + (255,))
    return im


def menu_icon() -> Image.Image:
    """A short run of wall, as the game's menu icons show one: the east-west cell between two open ends."""
    run = Image.new('RGBA', (CELL * 3, CELL), (0, 0, 0, 0))
    for k, links in enumerate((2, 10, 8)):     # west end (links east), middle (east and west), east end (links west)
        run.alpha_composite(cell(links), (k * CELL, 0))
    run = run.crop(run.getbbox())
    icon = Image.new('RGBA', (128, 128), (0, 0, 0, 0))
    scale = 120 / run.width
    small = run.resize((120, max(1, round(run.height * scale))), Image.LANCZOS)
    icon.alpha_composite(small, ((128 - small.width) // 2, (128 - small.height) // 2))
    return icon


def sha(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    for name, picture, what in (('CanvasWall_Atlas', atlas(), 'the canvas wall\'s linked atlas, 4 x 4 cells of 128 px'),
                                ('CanvasWall_MenuIcon', menu_icon(), 'the canvas wall\'s menu icon, a short run of it')):
        target = OUT / f'{name}.png'
        picture.save(target)
        art_paths.record_path(target.with_suffix('.record.md')).write_text(
            f'# {name}\n\nDrawn by script: {what}, by `assets/vehicle-systems/draw_canvas_wall.py` (the docs audit\'s G3, 29 Nov 2026). '
            'No AI, no game art and no other author\'s art: light greys the Def tints canvas. Running the script again draws it byte for '
            f'byte.\n\n- `{target.name}`: SHA-256 `{sha(target)}`\n', encoding='utf-8', newline='\n')
        print('drew', target.relative_to(ROOT).as_posix())


if __name__ == '__main__':
    main()
