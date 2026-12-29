"""Draw flat layouts of the AC-130U Spooky II's four guns from above with Pillow, as layout references of our own for their paid
pictures (docs/development/vehicle-ac130u.md, GS34).

The first try of three of them, asked for in words alone, came out standing up and seen at a slant: oval rings, and the bore looking
at the camera. The C-27J's 30 mm barrels, made in November, have the same slant. The body kept to straight overhead when it was given a layout drawing (draw_ac130u_plan.py), so the guns get one too.

No image generator, photograph, drawing or other author's art is involved. Every size is by eye, for layout only: the widths are
drawn heavier than life so the guns still read at about 100 to 200 pixels in the game. The drawings are references only and are
never shipped.

    python assets/phobos-vehicles/draw_ac130u_guns.py

It writes ac130u-gun-25-plan.png, -30-, -40- and -105-plan.png and ac130u-guns-plan.record.json to
assets/phobos-vehicles/references/ (kept off main; drawn again by this script).
"""
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'assets/phobos-vehicles/references'
WIDTH, HEIGHT = 1366, 2048        # The requests' own shape.
MIDDLE = WIDTH // 2
LINE = 14                         # The outline, about as heavy as the body's at this size.
OUTLINE = (12, 12, 14)
DARK, MID, LIGHT = (62, 66, 74), (84, 89, 98), (118, 124, 134)
STEEL, CRADLE, CRADLE_LIGHT = (160, 164, 172), (112, 114, 98), (132, 134, 116)


def slab(draw, x0, y0, x1, y1, fill, line=LINE):
    draw.rectangle((x0, y0, x1, y1), fill=fill, outline=OUTLINE, width=line)


def tube(draw, centre, half, top, bottom, line=LINE):
    """A round tube lying flat, from above: a rectangle with a lighter stripe along its length. Both ends are straight lines."""
    slab(draw, centre - half, top, centre + half, bottom, MID, line)
    draw.rectangle((centre + half * 0.45, top + line, centre + half - line, bottom - line), fill=DARK)
    draw.rectangle((centre - half * 0.45, top + line, centre - half * 0.05, bottom - line), fill=LIGHT)


def gun_25(draw):
    for offset in (-74, 74, 0):   # Five barrels in a ring show as three from above, the middle one on top.
        tube(draw, MIDDLE + offset, 38, 300, 1500)
    for top in (400, 950):        # The two clamps, straight across.
        tube(draw, MIDDLE, 132, top, top + 64)
    tube(draw, MIDDLE, 160, 1480, 1760)


def gun_30(draw):
    tube(draw, MIDDLE, 44, 480, 1480)
    tube(draw, MIDDLE, 66, 270, 510)
    for top in (316, 376, 436):   # The muzzle brake's slots, three on each side.
        for side in (-1, 1):
            draw.rectangle((MIDDLE + side * 44 - 16, top, MIDDLE + side * 44 + 16, top + 26), fill=OUTLINE)
    tube(draw, MIDDLE, 72, 1440, 1640)
    tube(draw, MIDDLE, 122, 1620, 1780)


def gun_40(draw):
    tube(draw, MIDDLE, 42, 420, 1300)
    cone = [(MIDDLE - 112, 250), (MIDDLE + 112, 250), (MIDDLE + 50, 520), (MIDDLE - 50, 520)]
    draw.polygon(cone, fill=MID)
    draw.polygon([(MIDDLE - 56, 250), (MIDDLE - 8, 250), (MIDDLE - 4, 520), (MIDDLE - 26, 520)], fill=LIGHT)
    draw.line([*cone, cone[0], cone[1]], fill=OUTLINE, width=LINE, joint='curve')
    slab(draw, MIDDLE - 66, 1200, MIDDLE + 66, 1640, DARK)
    for top in range(1210, 1620, 46):   # The recoil spring's turns, as slanting bands.
        band = [(MIDDLE - 84, top + 18), (MIDDLE + 84, top), (MIDDLE + 84, top + 26), (MIDDLE - 84, top + 44)]
        draw.polygon(band, fill=STEEL)
        draw.line([*band, band[0]], fill=OUTLINE, width=8)
    tube(draw, MIDDLE, 120, 1640, 1790)


def gun_105(draw):
    slab(draw, MIDDLE - 170, 1000, MIDDLE + 170, 1800, CRADLE)
    draw.rectangle((MIDDLE - 156, 1014, MIDDLE - 128, 1786), fill=CRADLE_LIGHT)
    for side in (-1, 1):
        slab(draw, MIDDLE + side * 116 - 17, 1050, MIDDLE + side * 116 + 17, 1740, STEEL, 8)
    tube(draw, MIDDLE, 78, 250, 1720)
    tube(draw, MIDDLE, 92, 250, 340)


GUNS = {'25': gun_25, '30': gun_30, '40': gun_40, '105': gun_105}


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    record = {'made_by': 'assets/phobos-vehicles/draw_ac130u_guns.py (Pillow shapes; no generator, no photograph, no other art)',
              'sizes': 'by eye, for layout only', 'files': {}}
    for name, paint in GUNS.items():
        image = Image.new('RGB', (WIDTH, HEIGHT), 'white')
        paint(ImageDraw.Draw(image))
        target = OUT / f'ac130u-gun-{name}-plan.png'
        image.save(target)
        record['files'][target.name] = hashlib.sha256(target.read_bytes()).hexdigest()
        print(f'wrote {target.relative_to(ROOT).as_posix()}')
    (OUT / 'ac130u-guns-plan.record.json').write_text(json.dumps(record, indent=2), encoding='utf-8')


if __name__ == '__main__':
    main()
