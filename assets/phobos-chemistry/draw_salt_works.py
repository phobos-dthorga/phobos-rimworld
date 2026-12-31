"""The salt pan and its crust, the saturator's brine bore and the evaporator in a hall's window, put together by script: nothing was generated here
(docs/development/machines-and-chemistry/cell-hall.md, HM141, HM142 and HM156).

    python assets/phobos-chemistry/draw_salt_works.py [--out FOLDER]

The pan is seven cells by seven: six shallow basins between banks of trodden clay, from brine just let in to a crust ready to rake, and two heaps of raked salt. The crust is a picture of its own over it, seen as
far as the pan is full. The evaporator is the hydrogen vessel of the hall's own cutaway, made smaller and blue.
"""
import argparse
import hashlib
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts/art"))
import art_paths  # noqa: E402

TEXTURES = ROOT / "mods/PhobosChemistry/Common/Textures/Phobos/Chemistry"
DARK, STEEL, LIGHT = (24, 20, 17), (128, 130, 134), (186, 188, 192)
BANK, BANK_LIGHT, BANK_DARK = (146, 122, 92), (170, 146, 114), (112, 92, 68)


def mixed(one, other, share):
    return tuple(round(a + (b - a) * share) for a, b in zip(one, other))


def wobbly(box, chance, amount, step=26):
    """The outline of a basin dug by hand: a rounded box whose edge wanders a little."""
    left, top, right, bottom = box
    points = []
    for (x0, y0), (x1, y1) in (((left, top), (right, top)), ((right, top), (right, bottom)), ((right, bottom), (left, bottom)), ((left, bottom), (left, top))):
        long = math.hypot(x1 - x0, y1 - y0)
        for at in range(step, round(long) - step // 2, step):
            points.append((x0 + (x1 - x0) * at / long + chance.uniform(-amount, amount), y0 + (y1 - y0) * at / long + chance.uniform(-amount, amount)))
    return points


def pan(size=896, fine=2, crust=False):
    """The pan, or its crust alone with every basin dry."""
    chance, digging = random.Random(41), random.Random(7)
    whole = size * fine
    picture = Image.new("RGBA", (whole, whole), (0, 0, 0, 0))
    d = ImageDraw.Draw(picture)
    edge = 10 * fine
    for grow, colour in () if crust else ((0, DARK), (5 * fine, BANK_DARK), (14 * fine, BANK)):
        d.rounded_rectangle((edge + grow, edge + grow, whole - edge - grow, whole - edge - grow), 46 * fine, fill=(*colour, 255))
    for _ in range(0 if crust else 900):
        x, y, r = chance.uniform(40, size - 40) * fine, chance.uniform(40, size - 40) * fine, chance.uniform(1.5, 5) * fine
        d.ellipse((x - r, y - r * 0.6, x + r, y + r * 0.6), fill=(*mixed(BANK, chance.choice((BANK_LIGHT, BANK_DARK)), 0.4), 255))
    # Six basins, three down each side, each further on than the last: from water to crust.
    gap, inner = 40, 42
    wide, high = (size - 2 * inner - gap) / 2, (size - 2 * inner - 2 * gap) / 3
    for basin in range(6):
        column, row = basin % 2, basin // 2
        left, top = inner + column * (wide + gap), inner + row * (high + gap)
        box = tuple(c * fine for c in (left, top, left + wide, top + high))
        dry = 1 if crust else (basin if row % 2 == 0 else basin ^ 1) / 5
        shape = wobbly(box, digging, 4 * fine, 30 * fine)
        if not crust:
            d.polygon(shape, fill=(*DARK, 255))
        inside = [(box[0] + box[2]) / 2 + (x - (box[0] + box[2]) / 2) * 0.965 for x, _ in shape]
        inside = list(zip(inside, [(box[1] + box[3]) / 2 + (y - (box[1] + box[3]) / 2) * 0.95 for _, y in shape]))
        water = mixed((92, 146, 150), (170, 190, 184), dry)
        if not crust:
            d.polygon(inside, fill=(*water, 255))
        layer = Image.new("RGBA", picture.size, (0, 0, 0, 0))
        on = ImageDraw.Draw(layer)
        # A pale shallow at the rim, then the crust in plates, more of them the drier it is.
        on.polygon(inside, fill=(236, 237, 231, 255 if crust else 0))
        on.line([*inside, inside[0]], fill=(*mixed(water, (236, 236, 228), 0.6), 255), width=round((5 + 12 * dry) * fine))
        for _ in range(round(330 * dry ** 1.4)):
            x, y = chance.uniform(box[0] + 14 * fine, box[2] - 14 * fine), chance.uniform(box[1] + 14 * fine, box[3] - 14 * fine)
            r = chance.uniform(7, 20) * fine
            turn = chance.uniform(0, 1)
            plate = [(x + r * chance.uniform(0.7, 1) * math.cos(2 * math.pi * (turn + i / 6)), y + r * 0.8 * chance.uniform(0.7, 1) * math.sin(2 * math.pi * (turn + i / 6))) for i in range(6)]
            on.polygon(plate, fill=(*chance.choice(((240, 240, 234), (228, 230, 226), (246, 246, 242))), 255), outline=(198, 200, 194, 255), width=fine)
        for _ in range(round(9 * (1 - dry))):
            x, y = chance.uniform(box[0] + 40 * fine, box[2] - 80 * fine), chance.uniform(box[1] + 20 * fine, box[3] - 20 * fine)
            on.line((x, y, x + chance.uniform(20, 60) * fine, y), fill=(*mixed(water, (255, 255, 255), 0.35), 255), width=2 * fine)
        hole = Image.new("L", picture.size, 0)
        ImageDraw.Draw(hole).polygon(inside, fill=255)
        picture.paste(Image.alpha_composite(picture, layer), (0, 0), hole)
    if crust:
        return picture.resize((size, size), Image.LANCZOS)
    # Two heaps of raked salt on the middle bank.
    d = ImageDraw.Draw(picture)
    for x, y, r in ((size / 2 - 2, inner + high + gap / 2, 34), (size / 2 + 4, inner + 2 * high + 1.5 * gap, 27)):
        for grow, colour, up in ((4, DARK, 0), (0, (206, 208, 202), 0), (-9, (232, 233, 228), 4), (-20, (248, 248, 244), 8)):
            if r + grow > 0:
                d.ellipse([c * fine for c in (x - (r + grow) * 1.15, y - (r + grow) * 0.9 - up, x + (r + grow) * 1.15, y + (r + grow) * 0.9 - up)], fill=(*colour, 255))
    return picture.resize((size, size), Image.LANCZOS)


def bore(size=128, fine=4):
    """A capped well head with its pipe to the saturator, on its own small slab."""
    picture = Image.new("RGBA", (size * fine, size * fine), (0, 0, 0, 0))
    d = ImageDraw.Draw(picture)

    def disc(at, radius, colour):
        d.ellipse([c * fine for c in (at[0] - radius, at[1] - radius, at[0] + radius, at[1] + radius)], fill=(*colour, 255))
    for grow, colour in ((4, DARK), (0, STEEL)):
        d.rectangle([c * fine for c in (54 - grow, 4, 74 + grow, 70)], fill=(*colour, 255))
        d.rounded_rectangle([c * fine for c in (46 - grow, 8 - grow, 82 + grow, 22 + grow)], 4 * fine, fill=(*colour, 255))
    d.rectangle([c * fine for c in (58, 4, 62, 60)], fill=(*LIGHT, 255))
    for radius, colour in ((44, DARK), (40, STEEL), (28, DARK), (25, (104, 148, 144)), (13, DARK), (10, LIGHT)):
        disc((64, 78), radius, colour)
    for turn in range(8):
        angle = 2 * math.pi * (turn + 0.5) / 8
        at = (64 + 34 * math.cos(angle), 78 + 34 * math.sin(angle))
        disc(at, 5, DARK)
        disc(at, 3, LIGHT)
    return picture.resize((size, size), Image.LANCZOS)


def evaporator():
    """A small steam-heated pan for the hall's window, from the hydrogen vessel painted beside it, with its pipe down to the liquor tank."""
    whole = Image.open(TEXTURES / "Cutaways/CellHall.png").convert("RGBA")
    vessel = whole.crop((1168, 348, 1392, 692))
    # The feet of the vessel above it reach into the corners.
    for corner in ((0, 0, 58, 18), (166, 0, 224, 18)):
        vessel.paste((0, 0, 0, 0), corner)
    blue = [mixed((0, 0, 0), (118, 152, 190), min(1, shade / 150)) for shade in range(256)]
    for y in range(vessel.height):
        for x in range(vessel.width):
            r, g, b, a = vessel.getpixel((x, y))
            if a and r > g * 1.35:
                vessel.putpixel((x, y), (*blue[min(255, round(r * 0.65))], a))
    small = vessel.resize((134, 206), Image.LANCZOS)
    picture = Image.new("RGBA", (134, 320), (0, 0, 0, 0))
    d = ImageDraw.Draw(picture)
    for grow, colour in ((4, DARK), (0, (92, 126, 168))):
        d.rectangle((60 - grow, 190, 74 + grow, 318), fill=(*colour, 255))
    d.rectangle((63, 190, 66, 318), fill=(140, 170, 206, 255))
    picture.alpha_composite(small, (0, 0))
    return picture


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--out", type=Path, help="write all of it here for looking at, changing nothing that ships")
    args = parser.parse_args(argv)
    for place, made, what in (("Things/SaltPan", pan(), "The salt pan"), ("Things/SaltPan_Crust", pan(crust=True), "The salt pan's crust, laid over it as far as it is full"),
                              ("Upgrades/Cutaway/Evaporator", evaporator(), "The evaporator in a cell hall's window, from a vessel of the same painting (`Cutaways/CellHall`, whose own record says how it was made)"),
                              ("Upgrades/Map/BrineBore", bore(), "The saturator's brine bore, on the map")):
        target = args.out / f"{Path(place).name}.png" if args.out else TEXTURES / f"{place}.png"
        made.save(target, optimize=True)
        if args.out:
            continue
        record = art_paths.record_path(target.with_name(f"{target.stem}.record.md"))
        record.parent.mkdir(parents=True, exist_ok=True)
        record.write_text(f"# {target.stem}\n\n{what}, drawn by script (`assets/phobos-chemistry/draw_salt_works.py`). Nothing was generated, and no game or other author's art was used.\n\n"
                          f"- `{target.name}`: SHA-256 `{hashlib.sha256(target.read_bytes()).hexdigest()}`\n", encoding="utf-8", newline="\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
