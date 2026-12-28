"""Draws a plant's live window to a picture file, from the same pieces the game draws, so it can be looked at with the game closed.

    python scripts/art/draw_plant_view.py PAINTING.png PLANT OUT.png [--width 900] [--state working]

It runs the rules' own test that writes the pieces out (PlantSceneTests), then lays them behind and over the painting as
Plants/PlantPictureDrawer.cs does. One picture for each state the test writes (cold, warming, working, worn), with the porthole beneath, and each
figure where the window sets it. With --state, that state alone and no porthole: a picture for the player guide.
"""
import argparse
import os
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
PIECES = ROOT / 'mods' / 'PhobosFramework' / 'Mods' / 'Plants' / 'Common' / 'Textures' / 'Phobos' / 'Plants'
GROUND = (28, 30, 33, 255)


def tinted(picture, colour):
    r, g, b, a = picture.split()
    return Image.merge('RGBA', [band.point(lambda v, k=k: round(v * k)) for band, k in zip((r, g, b, a), colour)])


def lay(canvas, pieces, scale, pictures):
    for name, x, y, w, h, turn, *colour in pieces:
        size = (max(1, round(w * scale)), max(1, round(h * scale)))
        if name == 'Solid':
            piece = Image.new('RGBA', size, (255, 255, 255, 255))
        else:
            if '/' in name:
                # A painted piece of the machine itself, by its texture path.
                path, _, flip = name.partition('|')
                pictures[name] = Image.open(next(ROOT.glob(f'mods*/*/Common/Textures/{path}.png'))).convert('RGBA')
                if flip:
                    pictures[name] = pictures[name].transpose(Image.FLIP_LEFT_RIGHT)
            piece = pictures[name].convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')
        piece = tinted(piece, colour)
        if turn:
            piece = piece.rotate(-turn, Image.BICUBIC, expand=True)
        layer = Image.new('RGBA', canvas.size, (0, 0, 0, 0))
        layer.paste(piece, (round(x * scale - piece.width / 2), round(y * scale - piece.height / 2)))
        canvas.alpha_composite(layer)


def read(path):
    found = {'behind': [], 'over': [], 'porthole': [], 'tag': []}
    for line in path.read_text(encoding='utf-8').splitlines():
        layer, name, *numbers = line.split()
        found[layer].append((name, *(float(n) for n in numbers)))
    return found


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('painting', type=Path)
    parser.add_argument('plant')
    parser.add_argument('out', type=Path)
    parser.add_argument('--width', type=int, default=900)
    parser.add_argument('--state')
    args = parser.parse_args(argv)
    pictures = {path.stem: Image.open(path).convert('RGBA') for path in PIECES.glob('*.png')}
    painting = Image.open(args.painting).convert('RGBA')
    scale = args.width / painting.width
    small = painting.convert('RGBa').resize((args.width, round(painting.height * scale)), Image.LANCZOS).convert('RGBA')
    with tempfile.TemporaryDirectory() as folder:
        subprocess.run(['dotnet', 'test', str(ROOT / 'tests' / 'PhobosFramework.Rules.Tests'), '--filter', 'The_pieces_can_be_written_out', '--nologo', '-v', 'q'],
                       check=True, env={**os.environ, 'PHOBOS_PLANT_VIEWS': folder}, stdout=subprocess.DEVNULL)
        drawn = []
        for path in sorted(Path(folder).glob(f'{args.plant}-{args.state or "*"}.txt')):
            pieces = read(path)
            view = Image.new('RGBA', small.size, GROUND)
            lay(view, pieces['behind'], scale, pictures)
            view.alpha_composite(small)
            lay(view, pieces['over'], scale, pictures)
            pen = ImageDraw.Draw(view)
            for name, x, y, value in pieces['tag']:
                words = f'{name} {value:g}'
                half = pen.textlength(words) / 2 + 6
                box = (x * scale - half, y * scale - 10, x * scale + half, y * scale + 10)
                pen.rectangle(box, fill=(10, 13, 15, 255), outline=(90, 92, 95, 255))
                pen.text((x * scale, y * scale), words, fill=(225, 228, 230, 255), anchor='mm')
            if args.state:
                drawn.append(view)
                continue
            hole = Image.new('RGBA', (450, 300), (10, 13, 17, 255))
            lay(hole, [(name, x * 450, y * 300, w * 450, h * 300, *rest) for name, x, y, w, h, *rest in pieces['porthole']], 1, pictures)
            whole = Image.new('RGBA', (view.width, view.height + 310), GROUND)
            whole.paste(view, (0, 0))
            whole.paste(hole, (0, view.height + 10))
            drawn.append(whole)
            print(path.stem, sum(len(v) for v in pieces.values()), 'pieces')
    if args.state:
        args.out.parent.mkdir(parents=True, exist_ok=True)
        drawn[0].convert('RGB').save(args.out, optimize=True)
        return 0
    across = 2
    sheet = Image.new('RGBA', (drawn[0].width * across + 10, (drawn[0].height + 10) * ((len(drawn) + 1) // across)), (60, 60, 60, 255))
    for i, picture in enumerate(drawn):
        sheet.paste(picture, ((i % across) * (picture.width + 10), (i // across) * (picture.height + 10)))
    args.out.parent.mkdir(parents=True, exist_ok=True)
    sheet.convert('RGB').save(args.out)
    return 0


if __name__ == '__main__':
    sys.exit(main())
