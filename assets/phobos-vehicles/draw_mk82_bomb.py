"""Draw the Mk 82 bomb's picture, to scale: PhobosHung_BombPlain, lying in store, in a hold's row, under a wing and falling (piece rb-s4.2).

Drawn by script, not by an image model: the paid service drew the wrong shape from words, and refused the request that named the thing (30 Dec 2026,
docs/development/aircraft/ramp-bombs.md). General figures for the bomb with its low-drag conical tail, 2.22 m long and 273 mm across [C, unverified], and
the outline as the owner corrected it: a blunt cut-off nose, nearly straight sides, a slight taper to a wide rear ring, then a tail cone with fins. The fins
stand as an X, so from above one shows on each side and two are seen nearly edge on. Shaded as our other bombs are: three flat tones and a dark outline.
Square, nose up, its length nearly filling it, as every falling thing is drawn. Run from the repository's root: python assets/phobos-vehicles/draw_mk82_bomb.py [OUT]
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

OUT = Path(__file__).resolve().parents[2] / 'mods/PhobosVehicles/Textures/Phobos/Vehicles/Munitions/BombPlain.png'
SIZE, FINE = 512, 8
LONG = 2220
SCALE = 492 / LONG                      # Pixels a millimetre, at the shipped size.
GIRTH = 1.5                             # Fatter than life, so it reads at the game's sizes (the owner, 30 Dec 2026: "a little phatter"; "B: half as fat again").
LINE, THIN = 6.5, 3.2                   # Outline and inner lines, pixels.
INK = (24, 24, 19, 255)
OLIVE = ((104, 112, 72), (82, 90, 55), (59, 66, 41))      # Lit, plain and shaded.
SHEET = ((112, 119, 80), (90, 97, 62), (66, 72, 46))      # The tail's thinner metal, a little paler.
STEEL = ((142, 143, 138), (108, 109, 105), (76, 77, 74))
YELLOW = ((232, 187, 62), (209, 162, 40), (166, 126, 32))

# Millimetres from the nose, and the half width there.
PLUG = [(0, 32), (48, 40)]
BODY = [(44, 64), (110, 81), (190, 97), (300, 114), (430, 127), (560, 134), (700, 136.5), (1000, 136.5), (1180, 134), (1320, 128), (1440, 120), (1545, 112)]
RING = [(1540, 105), (1590, 105)]
CONE = [(1588, 99), (2220, 46)]
FIN = [(1800, 74), (1965, 176), (2205, 176), (2205, 40)]
BAND = (215, 292)
LUGS = (662, 1018)                      # 356 mm (14 in) apart.


def at(along, aside):
    return (SIZE / 2 + aside * GIRTH * SCALE) * FINE, ((SIZE - LONG * SCALE) / 2 + along * SCALE) * FINE


def half_at(half, along):
    for (a, r), (b, s) in zip(half, half[1:]):
        if a <= along <= b:
            return r + (s - r) * (along - a) / (b - a)
    return half[-1][1]


def mask_of(points):
    mask = Image.new('L', (SIZE * FINE, SIZE * FINE), 0)
    ImageDraw.Draw(mask).polygon(points, fill=255)
    return mask


def outline(picture, points, wide=LINE):
    draw, r = ImageDraw.Draw(picture), wide * FINE / 2
    draw.line(points + points[:1], fill=INK, width=round(wide * FINE))
    for x, y in points:
        draw.ellipse((x - r, y - r, x + r, y + r), fill=INK)


def turned(half, inner=1.0, shift=0.0):
    """The outline of a round thing from its half widths; `inner` a share of them, `shift` moved aside by a share."""
    return [at(x, r * (shift + inner)) for x, r in half] + [at(x, r * (shift - inner)) for x, r in reversed(half)]


def round_thing(picture, half, tones, line=LINE):
    """One round piece: shaded sides, a plain middle and a lit strip left of its centre line."""
    whole = turned(half)
    picture.paste(tones[2], (0, 0), mask_of(whole))
    picture.paste(tones[1], (0, 0), mask_of(turned(half, 0.70, -0.08)))
    picture.paste(tones[0], (0, 0), mask_of(turned(half, 0.27, -0.24)))
    outline(picture, whole, line)


def draw():
    picture = Image.new('RGBA', (SIZE * FINE, SIZE * FINE), (0, 0, 0, 0))
    for side in (-1, 1):
        fin = [at(x, side * r) for x, r in FIN]
        picture.paste(SHEET[1] if side < 0 else SHEET[2], (0, 0), mask_of(fin))
        outline(picture, fin)
    round_thing(picture, CONE, SHEET)
    for side in (-1, 1):                # The two upper fins, seen nearly edge on.
        blade = [at(1815, side * 24), at(1960, side * 52), at(2205, side * 52), at(2205, side * 24)]
        picture.paste(SHEET[0] if side < 0 else SHEET[1], (0, 0), mask_of(blade))
        outline(picture, blade, THIN)
    round_thing(picture, RING, STEEL)
    round_thing(picture, PLUG, STEEL)
    round_thing(picture, BODY, OLIVE)
    first, last = BAND                  # The band, inside the body's own outline and shaded as it is.
    band = [(first, half_at(BODY, first)), (last, half_at(BODY, last))]
    inside = mask_of(turned(BODY, 1 - LINE / 2 / (110 * GIRTH * SCALE)))
    for tone, inner, shift in ((YELLOW[2], 1.0, 0.0), (YELLOW[1], 0.70, -0.08), (YELLOW[0], 0.27, -0.24)):
        picture.paste(tone, (0, 0), ImageChops.multiply(mask_of(turned(band, inner, shift)), inside))
    pen = ImageDraw.Draw(picture)
    for along in (1300,):               # The seam where the case was closed.
        wide = half_at(BODY, along)
        pen.line([at(along, -wide), at(along, wide)], fill=(46, 51, 32, 255), width=round(2 * FINE))
    for along in LUGS:
        plate = [at(along - 34, -20), at(along - 34, 20), at(along + 34, 20), at(along + 34, -20)]
        picture.paste(STEEL[1], (0, 0), mask_of(plate))
        outline(picture, plate, THIN)
        pen.line([at(along - 16, 0), at(along + 16, 0)], fill=STEEL[0] + (255,), width=round(2.4 * FINE))
    return picture.resize((SIZE, SIZE), Image.Resampling.LANCZOS)


if __name__ == '__main__':
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else OUT
    out.parent.mkdir(parents=True, exist_ok=True)
    draw().save(out)
    print(out)
