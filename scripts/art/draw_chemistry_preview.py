"""Draws D'thorga Chemistry's Workshop preview from the mod's own picked pictures: the kiln cut open and burning, as its window draws it.

    python scripts/art/draw_chemistry_preview.py BACKGROUND.png OUT.png

Nothing is generated. The working kiln's pieces come from the rules' own test (see draw_plant_view.py), laid without the figures' tags, and the porthole's
molecules stand beside it in a brass ring. BACKGROUND.png keeps the picture without its words; make_preview.py adds those for OUT.png.
"""
import argparse
import os
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

from draw_plant_view import PIECES, ROOT, lay, read
from make_preview import ACCENT, make_preview

SIZE = (1280, 720)
PAINTING = 'mods*/PhobosChemistry/Common/Textures/Phobos/Chemistry/Cutaways/LimeKiln.png'
KILN_WIDTH = 985
KILN_AT = (290, -6)
HOLE = (196, 218, 150)  # The porthole's centre and radius.


def ground():
    """Dark slate, a little lighter behind the kiln, so its edges read."""
    picture = Image.new('RGBA', SIZE, (17, 20, 24, 255))
    glow = Image.new('RGBA', SIZE, (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse((430, 20, 1230, 700), fill=(66, 62, 58, 190))
    return Image.alpha_composite(picture, glow.filter(ImageFilter.GaussianBlur(110)))


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('background', type=Path)
    parser.add_argument('out', type=Path)
    args = parser.parse_args(argv)
    pictures = {path.stem: Image.open(path).convert('RGBA') for path in PIECES.glob('*.png')}
    painting = Image.open(next(ROOT.glob(PAINTING))).convert('RGBA')
    scale = KILN_WIDTH / painting.width
    size = (KILN_WIDTH, round(painting.height * scale))
    with tempfile.TemporaryDirectory() as folder:
        subprocess.run(['dotnet', 'test', str(ROOT / 'tests' / 'PhobosFramework.Rules.Tests'), '--filter', 'The_pieces_can_be_written_out', '--nologo', '-v', 'q'],
                       check=True, env={**os.environ, 'PHOBOS_PLANT_VIEWS': folder}, stdout=subprocess.DEVNULL)
        pieces = read(Path(folder) / 'PhobosPlant_LimeKiln-working.txt')
    kiln = Image.new('RGBA', size, (0, 0, 0, 0))
    lay(kiln, pieces['behind'], scale, pictures)
    kiln.alpha_composite(painting.convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA'))
    lay(kiln, pieces['over'], scale, pictures)
    picture = ground()
    picture.alpha_composite(kiln, (max(0, KILN_AT[0]), 0), (max(0, -KILN_AT[0]), max(0, -KILN_AT[1])))
    x, y, r = HOLE
    wide, high = 3 * r, 2 * r
    hole = Image.new('RGBA', (wide, high), (10, 13, 17, 255))
    lay(hole, [(name, px * wide, py * high, w * wide, h * high, *rest) for name, px, py, w, h, *rest in pieces['porthole']], 1, pictures)
    hole = hole.crop((r // 2, 0, r // 2 + 2 * r, 2 * r))
    mask = Image.new('L', (8 * r, 8 * r), 0)
    ImageDraw.Draw(mask).ellipse((0, 0, 8 * r - 1, 8 * r - 1), fill=255)
    picture.paste(hole, (x - r, y - r), mask.resize(hole.size, Image.LANCZOS))
    ring = Image.new('RGBA', (SIZE[0] * 2, SIZE[1] * 2), (0, 0, 0, 0))
    ImageDraw.Draw(ring).ellipse([2 * v for v in (x - r - 5, y - r - 5, x + r + 5, y + r + 5)], outline=ACCENT, width=18)
    picture.alpha_composite(ring.resize(SIZE, Image.LANCZOS))
    args.background.parent.mkdir(parents=True, exist_ok=True)
    picture.convert('RGB').save(args.background)
    args.out.parent.mkdir(parents=True, exist_ok=True)
    make_preview(picture, 'Chemistry', 'Fertiliser from stone, wood, water and air').save(args.out, optimize=True)
    print(f'wrote {args.out}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
