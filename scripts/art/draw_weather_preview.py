"""Draws D'thorga Weather's Workshop preview from the mod's own picked pictures: the two instruments on their lawn at dusk, and the days ahead as the game's card tells them.

    python scripts/art/draw_weather_preview.py BACKGROUND.png OUT.png --screen MASTER.png --barometer MASTER.png

Nothing is generated. The instruments are the owner's picks, cut out of their masters (export_sprite.py --size 480) so that they are not scaled up; the sky pictures and
the bands' colours are those of the station's page. BACKGROUND.png keeps the picture without its words; make_preview.py adds those for OUT.png.
"""
import argparse
import math
from pathlib import Path
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

from make_preview import ACCENT, INK, font, make_preview

ROOT = Path(__file__).resolve().parents[2]
ICONS = ROOT / 'mods' / 'PhobosFramework' / 'Common' / 'Textures' / 'Phobos' / 'Framework' / 'UI' / 'Weather'
SIZE = (1280, 720)
HORIZON = 396
PANEL = (22, 25, 29, 236)
EDGE = (92, 100, 108, 255)
# The station's page's own colours (Forecasts/ForecastPictures.cs): fair, cloud, rain, storm.
FAIR, CLOUD, RAIN, STORM = (201, 133, 0), (124, 136, 148), (47, 120, 214), (217, 72, 72)
DAYS = (('Today', 'Fair', '10%'), ('Tomorrow', 'Rain', '70%'), ('The day after', 'Frost', '20%'))


def ground():
    """An evening sky that darkens to the left, where the weather comes from, over a strip of lawn."""
    picture = Image.new('RGB', SIZE)
    pen = ImageDraw.Draw(picture)
    top, low = (25, 33, 50), (116, 92, 84)
    for y in range(HORIZON):
        share = (y / HORIZON) ** 1.6
        pen.line((0, y, SIZE[0], y), fill=tuple(round(a + (b - a) * share) for a, b in zip(top, low)))
    for y in range(HORIZON, SIZE[1]):
        share = (y - HORIZON) / (SIZE[1] - HORIZON)
        pen.line((0, y, SIZE[0], y), fill=tuple(round(a + (b - a) * share) for a, b in zip((52, 66, 44), (24, 32, 24))))
    clouds = Image.new('RGBA', SIZE, (0, 0, 0, 0))
    pen = ImageDraw.Draw(clouds)
    for x, y, r in ((-20, 60, 190), (170, 20, 170), (350, 10, 130), (500, -20, 110), (60, 190, 110), (-60, 260, 130)):
        pen.ellipse((x - r * 1.5, y - r * 0.7, x + r * 1.5, y + r * 0.7), fill=(20, 25, 36, 235))
    picture = picture.convert('RGBA')
    picture.alpha_composite(clouds.filter(ImageFilter.GaussianBlur(34)))
    rain = Image.new('RGBA', SIZE, (0, 0, 0, 0))
    pen = ImageDraw.Draw(rain)
    dice = random.Random(7)
    for _ in range(150):
        x, y = dice.randrange(-20, 400), dice.randrange(110, HORIZON - 30)
        pen.line((x, y, x - 9, y + 34), fill=(150, 176, 210, 62), width=2)
    picture.alpha_composite(rain)
    return picture


def stand(picture, path, height, left, foot):
    """An instrument with its shadow on the grass."""
    one = Image.open(path).convert('RGBA')
    one = one.crop(one.getbbox())
    one = one.convert('RGBa').resize((round(one.width * height / one.height), height), Image.LANCZOS).convert('RGBA')
    shadow = Image.new('RGBA', SIZE, (0, 0, 0, 0))
    ImageDraw.Draw(shadow).ellipse((left - 12, foot - 20, left + one.width + 34, foot + 16), fill=(0, 0, 0, 130))
    picture.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(9)))
    picture.alpha_composite(one, (left, foot - height))


def card(picture):
    """The days ahead, and the hours under them as bands of colour."""
    left, top, wide, high = 706, 44, 530, 372
    pen = ImageDraw.Draw(picture)
    pen.rounded_rectangle((left, top, left + wide, top + high), 14, fill=PANEL, outline=EDGE, width=3)
    words, chances = font(['arial.ttf'], 25), font(['arialbd.ttf', 'arial.ttf'], 34)
    for i, (name, icon, chance) in enumerate(DAYS):
        middle = left + wide * (2 * i + 1) // 6
        pen.text((middle, top + 30), name, font=words, fill=INK, anchor='mm')
        sky = Image.open(ICONS / f'{icon}.png').convert('RGBA').resize((104, 104), Image.LANCZOS)
        picture.alpha_composite(sky, (middle - 52, top + 52))
        pen.text((middle, top + 182), chance, font=chances, fill=INK, anchor='mm')
    x0, y0, w, h = left + 24, top + 216, wide - 48, high - 240
    for x in range(w):
        day = 3 * x / w
        wet = 0.08 + 0.66 * math.exp(-((day - 1.45) / 0.36) ** 2) + 0.12 * max(0, day - 2)
        storm = 0.2 * math.exp(-((day - 1.5) / 0.22) ** 2)
        cloud = 0.14 + 0.10 * math.exp(-((day - 0.95) / 0.3) ** 2)
        at = y0 + h
        for share, colour in ((storm, STORM), (wet - storm, RAIN), (cloud, CLOUD), (1, FAIR)):
            to = max(y0, at - share * h)
            pen.line((x0 + x, at, x0 + x, to), fill=colour)
            at = to
    for day in (1, 2):
        pen.line((x0 + w * day // 3, y0, x0 + w * day // 3, y0 + h), fill=(22, 25, 29, 255), width=3)
    pen.rectangle((x0, y0, x0 + w, y0 + h), outline=ACCENT, width=3)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('background', type=Path)
    parser.add_argument('out', type=Path)
    parser.add_argument('--screen', type=Path, required=True)
    parser.add_argument('--barometer', type=Path, required=True)
    args = parser.parse_args(argv)
    picture = ground()
    stand(picture, args.screen, 408, 96, 446)
    stand(picture, args.barometer, 236, 486, 442)
    card(picture)
    args.background.parent.mkdir(parents=True, exist_ok=True)
    picture.convert('RGB').save(args.background)
    args.out.parent.mkdir(parents=True, exist_ok=True)
    make_preview(picture, 'Weather', 'The days ahead, with honest odds').save(args.out, optimize=True)
    print(f'wrote {args.out}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
