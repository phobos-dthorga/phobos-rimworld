"""Draws the weather forecast's small pictures: the seven kinds of sky, the frost mark and the station's page (docs/development/weather-station.md, WX9 and WX10).

    python scripts/art/draw_weather_icons.py [--sheet FILE]

By script, in the game's look (icon_shapes.py): they are shown at 18 to 48 pixels, so their shapes are few. Every shape is ours.
"""
import argparse
import hashlib
import math
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

OUT = HERE.parents[1] / 'mods' / 'PhobosFramework' / 'Common' / 'Textures' / 'Phobos' / 'Framework' / 'UI' / 'Weather'
S = shapes.SCALE
DARK = shapes.OUTLINE
SUN, SUN_LIGHT = (240, 178, 48, 255), (252, 214, 112, 255)
CLOUD, CLOUD_LIGHT, CLOUD_DARK = (190, 200, 210, 255), (226, 232, 238, 255), (112, 122, 136, 255)
RAIN, SNOW, BOLT, FOG, DUST = (74, 150, 232, 255), (214, 240, 250, 255), (250, 214, 80, 255), (186, 160, 224, 255), (206, 132, 76, 255)


def line(d, points, fill, width):
    """A round-ended line with its outline."""
    points = [(x * S, y * S) for x, y in points]
    for w, colour in ((width + 2 * shapes.OUTLINE_PX, DARK), (width, fill)):
        d.line(points, fill=colour, width=int(w * S), joint='curve')
        for x, y in (points[0], points[-1]):
            r = w * S / 2
            d.ellipse((x - r, y - r, x + r, y + r), fill=colour)


def cloud(d, dx, dy, size=1.0, fill=CLOUD, light=CLOUD_LIGHT):
    puffs = ((38, 70, 20), (62, 56, 27), (88, 68, 21), (63, 74, 18))
    at = [((x - 64) * size + 64 + dx, (y - 64) * size + 64 + dy, r * size) for x, y, r in puffs]
    foot = (at[0][0], at[0][1] - 2 * size, at[2][0], at[0][1] + 20 * size)
    for grow, colour in ((shapes.OUTLINE_PX, DARK), (0, fill)):
        for x, y, r in at:
            d.ellipse([v * S for v in (x - r - grow, y - r - grow, x + r + grow, y + r + grow)], fill=colour)
        d.rectangle([v * S for v in (foot[0], foot[1] - grow, foot[2], foot[3] + grow)], fill=colour)
    x, y, r = at[1]
    d.ellipse([v * S for v in (x - r * 0.72, y - r * 0.78, x + r * 0.3, y + r * 0.1)], fill=light)


def sun(d, x, y, radius, rays):
    for i in range(rays):
        a = 2 * math.pi * i / rays
        line(d, [(x + math.cos(a) * radius * 1.45, y + math.sin(a) * radius * 1.45), (x + math.cos(a) * radius * 1.85, y + math.sin(a) * radius * 1.85)], SUN, 7)
    for r, colour in ((radius + shapes.OUTLINE_PX, DARK), (radius, SUN)):
        d.ellipse([v * S for v in (x - r, y - r, x + r, y + r)], fill=colour)
    d.ellipse([v * S for v in (x - radius * 0.7, y - radius * 0.7, x + radius * 0.1, y + radius * 0.1)], fill=SUN_LIGHT)


def flake(d, x, y, radius, width, twigs=False):
    ends = [(x + math.cos(math.pi * i / 3 + math.pi / 2) * radius, y + math.sin(math.pi * i / 3 + math.pi / 2) * radius) for i in range(6)]
    runs = [[ends[i], ends[i + 3]] for i in range(3)]
    if twigs:
        for i in range(6):
            a = math.pi * i / 3 + math.pi / 2
            fork = (x + math.cos(a) * radius * 0.58, y + math.sin(a) * radius * 0.58)
            runs += [[fork, (fork[0] + math.cos(a + turn) * radius * 0.36, fork[1] + math.sin(a + turn) * radius * 0.36)] for turn in (0.95, -0.95)]
    for w, colour in ((width + 2 * shapes.OUTLINE_PX, DARK), (width, SNOW)):
        for run in runs:
            points = [(px * S, py * S) for px, py in run]
            d.line(points, fill=colour, width=int(w * S))
            for px, py in points:
                d.ellipse((px - w * S / 2, py - w * S / 2, px + w * S / 2, py + w * S / 2), fill=colour)


def fair(d):
    sun(d, 64, 64, 28, 8)


def overcast(d):
    sun(d, 88, 42, 19, 8)
    cloud(d, -4, 10)


def fog(d):
    cloud(d, 0, -24, 0.86)
    for y, x0, x1 in ((82, 22, 106), (100, 34, 92), (118, 22, 106)):
        line(d, [(x0, y), (x1, y)], FOG, 7)


def dust(d):
    for y, x0, x1 in ((36, 40, 112), (62, 14, 96), (88, 34, 114)):
        wave = [(x0 + (x1 - x0) * i / 24, y + math.sin(i / 24 * 2 * math.pi) * 8) for i in range(25)]
        line(d, wave, DUST, 9)
    for x, y, r in ((22, 40, 6), (108, 66, 6), (18, 92, 6), (60, 112, 6)):
        shapes.disc(d, (x, y), r + 2, DUST, lit=False)


def rain(d):
    for x, y in ((40, 94), (64, 100), (88, 94)):
        line(d, [(x + 5, y), (x - 4, y + 18)], RAIN, 7)
    cloud(d, 0, -16)


def snow(d):
    for x, y in ((36, 104), (64, 113), (92, 104)):
        flake(d, x, y, 9, 4)
    cloud(d, 0, -18)


def storm(d):
    cloud(d, 0, -16, fill=CLOUD_DARK, light=(150, 160, 174, 255))
    bolt = [(70, 66), (46, 98), (62, 98), (52, 122), (84, 88), (67, 88), (78, 66)]
    points = [(x * S, y * S) for x, y in bolt]
    d.line(points + points[:2], fill=DARK, width=2 * shapes.OUTLINE_PX * S, joint='curve')
    d.polygon(points, fill=BOLT)


def frost(d):
    flake(d, 64, 64, 48, 8, twigs=True)


def page(d):
    """The louvred box on its legs, with the sun behind it."""
    sun(d, 94, 32, 15, 8)
    wood, white = (150, 112, 72, 255), (226, 230, 232, 255)
    for x in (34, 86):
        line(d, [(x, 88), (x, 118)], wood, 7)
    shapes.block(d, (20, 34, 100, 94), white)
    for y in (50, 62, 74):
        line(d, [(34, y), (86, y)], (120, 130, 140, 255), 2)
    for grow, colour in ((shapes.OUTLINE_PX, DARK), (0, wood)):
        d.rounded_rectangle([v * S for v in (12 - grow + 4, 24 - grow, 104 + grow, 34 + grow)], radius=4 * S, fill=colour)


ICONS = {'Fair': fair, 'Cloud': overcast, 'Fog': fog, 'Dust': dust, 'Rain': rain, 'Snow': snow, 'Storm': storm, 'Frost': frost, 'Page': page}
SAYS = {'Fair': 'a sun with eight rays', 'Cloud': 'a cloud with the sun behind it', 'Fog': 'a cloud over three flat bands of fog', 'Dust': 'three waves of blown sand',
        'Rain': 'a cloud and three streaks of rain', 'Snow': 'a cloud and three flakes', 'Storm': 'a dark cloud and a bolt of lightning', 'Frost': 'one large ice crystal',
        'Page': 'a louvred instrument screen on legs, with the sun behind it'}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--sheet', help='also writes all of them side by side, large and at their shown size, on dark ground')
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    made = []
    for name, draw in ICONS.items():
        big, d = shapes.canvas()
        draw(d)
        image = big.resize((shapes.SIZE, shapes.SIZE), Image.LANCZOS)
        path = OUT / f'{name}.png'
        image.save(path, optimize=True)
        record = art_paths.record_path(path.with_suffix('.record.md'))
        record.parent.mkdir(parents=True, exist_ok=True)
        record.write_text(f"# {name}: a picture of the weather forecast\n\nDrawn by script, with no image model: `python scripts/art/draw_weather_icons.py` (5 Dec 2026, D'thorga Framework "
                          f"0.451.0; agent-authored). It shows {SAYS[name]}. Every shape is ours.\n\n- SHA-256: `{hashlib.sha256(path.read_bytes()).hexdigest()}`\n",
                          encoding='utf-8', newline='\n')
        made.append(image)
    if args.sheet:
        sheet = Image.new('RGBA', (len(made) * 140, 220), (28, 31, 34, 255))
        for i, image in enumerate(made):
            sheet.alpha_composite(image, (i * 140 + 6, 6))
            x = i * 140 + 10
            for size in (48, 28, 18):
                small = image.resize((size, size), Image.LANCZOS)
                sheet.alpha_composite(small, (x, 150))
                x += size + 6
        sheet.save(args.sheet)
    print(f'{len(made)} pictures in {OUT.name}')


if __name__ == '__main__':
    main()
