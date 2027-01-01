"""The rotary kiln's, the blast furnace's and the cell hall's parts, each on one sheet, with the layout that puts them together (HM82, HM87, HM91).

    python assets/phobos-chemistry/draw_huge_sheets.py [--out FOLDER]

The parts were painted one by one (requests/hm-trials-paid.json, hm-wave-two-paid.json) and picked by the owner on 31 Dec 2026. This script cuts them by colour,
lays them on a sheet at the same pixels a cell, 16 pixels apart, and writes:

- `Things/RotaryKilnParts`, `Things/BlastFurnaceParts`, `Things/CellHallParts`: the sheets the game cuts by region;
- `layouts/*.xml` beside this script: each one's `PhobosPictureLayoutExtension` in a small Def, ready to copy (docs/modding/picture-layouts.md). The session that
  builds the machine adds stages, states and vessels to the pieces;
- `Things/RotaryKiln`, `Things/BlastFurnace`: the whole, put together from that same XML, for the blueprint and the icon; and the kiln's two shorter lengths,
  `Things/RotaryKiln24` and `Things/RotaryKiln18`, from the same sheet;
- `Things/TurningShine`: the pale band that slides over a turning drum (HM88), drawn here, not painted.

The masters are never changed, and --out writes everything in a folder for looking at, with no records.
"""
import argparse
import hashlib
import json
import math
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / "scripts/art"))
import art_paths  # noqa: E402
import cut_sheet  # noqa: E402
import painted_cutaway  # noqa: E402

THINGS = ROOT / "mods/PhobosChemistry/Common/Textures/Phobos/Chemistry/Things"
MADE = HERE / "generated"
# What a shorter kiln is called in its Def, where that is not its picture's name.
CALLED = {"RotaryKiln24": "RotaryKilnMedium", "RotaryKiln18": "RotaryKilnShort"}
GAP = 16  # Pixels between parts on a sheet: zoomed far out, the game blends neighbours.


# Paintings whose polished metal the first cut took for the white ground: the kiln's hood and the cell hall's pipes had holes in them (1 Jan 2027).
METAL_BACK = ("kiln-ends", "cell-hall-pieces")


def metal_back(first, outlined):
    """The first cut with the metal it lost put back from a cut by the outline. Only within the first cut's own bounds, and only where a whole patch more than three pixels deep had gone
    clear: its outlines stay as they shipped."""
    was, now = np.asarray(first).copy(), np.asarray(outlined)
    lost = (now[..., 3] >= 250) & (was[..., 3] < 250)
    patches, _ = ndimage.label(lost)
    deep = lost & (was[..., 3] < 8) & (ndimage.distance_transform_edt(now[..., 3] >= 250) > 3)
    left, top, right, bottom = first.getbbox()
    bounds = np.zeros(lost.shape, bool)
    bounds[top:bottom, left:right] = True
    lost &= np.isin(patches, np.unique(patches[deep])) & bounds
    was[lost] = now[lost]
    return Image.fromarray(was)


def cut(name, attempt, square=None, grid=(2, 2)):
    """One painted part, cut out: the whole picture's object, or one square of a sheet of them."""
    with Image.open(MADE / name / f"{name}-{attempt}.png") as master:
        clear = cut_sheet.transparent(master.filename)
        if clear is None:
            clear = painted_cutaway.cut(master)[0]
            if name in METAL_BACK:
                clear = metal_back(clear, painted_cutaway.cut(master, "outlined", spaces=False)[0])
    return clear.crop(clear.getbbox()) if square is None else cut_sheet.objects(clear, *grid)[square]


def shell():
    """A length of kiln shell without its end outlines, so that one meets the next."""
    whole = cut("kiln-shell", 2)
    edge = round(whole.width * 0.02)
    return whole.crop((edge, 0, whole.width - edge, whole.height))


def hot_main():
    """Three cells of the hot air main, from one clamp to the next: cut from the one-picture painting, as no part was painted for it."""
    whole = cut("blast-furnace-whole", 1)
    across, down = whole.width / 940, whole.height / 705
    return whole.crop((round(88 * across), round(268 * down), round(263 * across), round(330 * down)))


def busbar():
    """Four cells of copper bar on three insulators, drawn by script."""
    fine, wide, high = 4, 768, 60
    big = Image.new("RGBA", (wide * fine, high * fine), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    for box, colour in (((0, 14, wide, 46), (18, 16, 14)), ((0, 19, wide, 41), (176, 100, 58)), ((0, 21, wide, 27), (214, 140, 92))):
        d.rectangle([c * fine for c in box], fill=(*colour, 255))
    for x in (128, 384, 640):
        for grow, colour in ((5, (18, 16, 14)), (0, (150, 152, 156))):
            d.rounded_rectangle([c * fine for c in (x - 17 - grow, 5 - grow, x + 17 + grow, 55 + grow)], 8 * fine, fill=(*colour, 255))
        d.ellipse([c * fine for c in (x - 8, 22, x + 8, 38)], fill=(212, 214, 218, 255), outline=(18, 16, 14, 255), width=3 * fine)
    return big.resize((wide, high), Image.LANCZOS)


DARK, STEEL, LIGHT = (18, 16, 14), (128, 130, 134), (186, 188, 192)


def paving():
    """Three cells by two of the pale paving the towers beside the hall stand on, drawn by script: it meets itself at every edge."""
    fine, cell = 4, 192
    big = Image.new("RGBA", (3 * cell * fine, 2 * cell * fine), (176, 168, 156, 255))
    d = ImageDraw.Draw(big)
    shades = ((178, 170, 158), (171, 163, 151), (182, 174, 162), (174, 167, 155))
    for row in range(2):
        for column in range(-1, 3):
            left, top = (column + row * 0.5) * cell * fine, row * cell * fine
            d.rectangle((left, top, left + cell * fine, top + cell * fine), fill=(*shades[(column * 3 + row * 2 + 4) % 4], 255), outline=(112, 104, 94, 255), width=2 * fine)
    return big.resize((3 * cell, 2 * cell), Image.LANCZOS)


def evaporator():
    """The evaporator from above: a flanged steel pan of liquor with a dome over its steam, and the pipe that takes the steam off, drawn by script."""
    fine, across = 4, 364
    big = Image.new("RGBA", (across * fine, across * fine), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)

    def ring(radius, colour, at=(182, 182)):
        d.ellipse([c * fine for c in (at[0] - radius, at[1] - radius, at[0] + radius, at[1] + radius)], fill=(*colour, 255))
    for radius, colour in ((178, DARK), (173, STEEL), (150, DARK), (146, (150, 146, 190)), (128, (168, 163, 208))):
        ring(radius, colour)
    for turn in range(16):
        angle = 2 * math.pi * turn / 16
        at = (182 + 161 * math.cos(angle), 182 + 161 * math.sin(angle))
        ring(7, DARK, at)
        ring(4.5, LIGHT, at)
    for grow, colour in ((5, DARK), (0, STEEL)):
        d.rectangle([c * fine for c in (168 - grow, 182, 196 + grow, 338 + grow)], fill=(*colour, 255))
        d.rounded_rectangle([c * fine for c in (156 - grow, 300 - grow, 208 + grow, 322 + grow)], 5 * fine, fill=(*colour, 255))
    d.rectangle([c * fine for c in (172, 182, 178, 336)], fill=(*LIGHT, 255))
    for radius, colour in ((64, DARK), (59, STEEL), (46, DARK), (42, (156, 158, 162)), (26, (186, 188, 192))):
        ring(radius, colour)
    return big.resize((across, across), Image.LANCZOS)


def standby():
    """The kiln's standby drive: the engine with its red tank that the wood chipper has, our own art, seen from above."""
    with Image.open(ROOT / "mods/PhobosFarming/Common/Textures/Phobos/Farming/WoodChipper/Engine.png") as engine:
        return engine.convert("RGBA")


def kiln(shells, tyres, gear):
    """A kiln's pieces for one length: its shell from one end to the other, its tyres, its gear, and the standby drive beside the gear's motor."""
    def pieces(length):
        middle = length / 2
        return [("shell", (4.7, 2), 1, shells, (3, 0)), ("tyre", (middle - tyres[0], 2), 2, tyres[1], (2 * tyres[0] / (tyres[1] - 1), 0)), ("gear", (middle + gear, 2), 2, 1, None),
                ("standby", (middle + gear + 1.76, 3.55), 2, 1, None, "PhobosChemistry_UpgradeKilnStandby"), ("coldEnd", (2, 2), 3, 1, None), ("hotEnd", (length - 2, 2), 3, 1, None)]
    return pieces


def hall(wide, high):
    """The membrane hall's pieces at one of its two sizes, on paving to its edges."""
    across, down = wide // 3, high // 2
    pieces = [("paving", (1.5, 1 + 2 * row), 0, across, (3, 0)) for row in range(down)]
    if wide == 6:
        return pieces + [("busbar", (3.9, 3.55), 1, 1, None), ("rectifier", (1.1, 2.75), 2, 1, None), ("membraneCell", (2.65, 2.45), 2, 4, (0.92, 0)), ("header", (3.95, 0.75), 3, 1, None),
                         ("evaporator", (1.1, 1), 2, 1, None, "PhobosChemistry_UpgradeEvaporator")]
    if wide == 8:
        # The mercury hall: its own cells, on slabs that lie over one another under them.
        slabs = [("paving", (1.5, middle), 0, 2, (5, 0)) for middle in (1, 4)] + [("paving", (4, middle), 0, 1, None) for middle in (1, 4)] + [("paving", (1.5, 2.5), 0, 2, (5, 0)), ("paving", (4, 2.5), 0, 1, None)]
        return slabs + [("busbar", (5.05, 4.5), 1, 1, None), ("rectifier", (1.15, 1.15), 2, 1, None), ("rectifier", (1.15, 3.75), 2, 1, None),
                        ("mercuryCell", (2.75, 2.75), 2, 6, (0.92, 0)), ("header", (5.05, 0.7), 3, 1, None)]
    return pieces + [("busbar", (5.2, 0.3), 1, 2, (4, 0)), ("busbar", (5.2, 5.7), 1, 2, (4, 0)), ("rectifier", (1.15, 1.05), 2, 1, None), ("rectifier", (1.15, 4.95), 2, 1, None),
                     ("membraneCell", (2.95, 1.45), 2, 10, (0.94, 0)), ("membraneCell", (2.95, 4.55), 2, 10, (0.94, 0)), ("header", (5.2, 3), 3, 2, (4, 0)),
                     ("evaporator", (1.1, 3), 2, 1, None, "PhobosChemistry_UpgradeEvaporator")]


def shine():
    """A soft pale band with rivets' glints in it, clear at its long edges."""
    band = Image.new("RGBA", (512, 64), (255, 255, 255, 0))
    pixels = band.load()
    for y in range(64):
        strength = round(70 * (1 - abs(y - 31.5) / 32) ** 1.5)
        for x in range(512):
            pixels[x, y] = (255, 255, 255, strength)
    return band


# Each sheet: pixels a cell, its size, its parts as (where on the sheet, how it is cut, size in cells or None to keep the painted shape at that height), and its
# pieces as (part, middle in cells from the footprint's upper left corner, order, count, step). Kept in cells from a corner, as the plans are (draw_huge_plans.py).
SHEETS = {
    "RotaryKiln": {
        "footprint": (30, 4), "cell": 192, "sheet": (1600, 1600), "whole": 64,
        "sources": ("kiln-ends-2", "kiln-shell-2", "kiln-ring-and-gear-2"),
        "parts": {
            "coldEnd": ((8, 8), lambda: cut("kiln-ends", 2, 0, (2, 1)), (4, 4)),
            "hotEnd": ((800, 8), lambda: cut("kiln-ends", 2, 1, (2, 1)), (4, 4)),
            "tyre": ((8, 800), lambda: cut("kiln-ring-and-gear", 2, 0, (2, 1)), (None, 4)),
            "gear": ((290, 800), lambda: cut("kiln-ring-and-gear", 2, 1, (2, 1)), (None, 4)),
            "shell": ((820, 800), shell, (3, 2.4)),
            "standby": ((820, 1290), standby, (None, 0.85)),
        },
        "pieces": kiln(8, (8.2, 3), 2.9)(30),
        "lengths": {24: kiln(6, (5.2, 2), 0.6)(24), 18: kiln(4, (3.4, 2), -0.2)(18)},
    },
    "BlastFurnace": {
        "footprint": (16, 12), "cell": 185, "sheet": (3008, 1856), "whole": 64,
        "sources": ("blast-furnace-body-1", "blast-furnace-cast-house-2", "blast-furnace-small-parts-1", "blast-furnace-small-parts-2", "blast-furnace-whole-1"),
        "parts": {
            "furnace": ((8, 8), lambda: cut("blast-furnace-body", 1), (8, 8)),
            "castHouse": ((1504, 8), lambda: cut("blast-furnace-cast-house", 2), (8, 6)),
            "stove": ((1504, 1134), lambda: cut("blast-furnace-small-parts", 1, 0), (3, 3.85)),
            "dustCatcher": ((2075, 1134), lambda: cut("blast-furnace-small-parts", 1, 2), (3.5, 3.5)),
            "gasPipe": ((2740, 1134), lambda: cut("blast-furnace-small-parts", 1, 3), (1.2, 3.6)),
            "skip": ((8, 1504), lambda: cut("blast-furnace-small-parts", 2, 1), (4.6, 1.5)),
            "hotMain": ((875, 1504), hot_main, (2.98, 1.05)),
        },
        "pieces": [("castHouse", (4, 9), 1, 1, None), ("furnace", (12, 8), 1, 1, None), ("dustCatcher", (11.75, 1.95), 1, 1, None), ("hotMain", (2.95, 4.25), 2, 3, (2.98, 0)),
                   ("stove", (1.5, 1.93), 3, 3, (3, 0)), ("gasPipe", (11.8, 4.4), 4, 1, None), ("skip", (13.7, 8), 4, 1, None)],
    },
    "CellHall": {
        "footprint": (12, 6), "cell": 192, "sheet": (984, 1300), "whole": 96,
        "sources": ("cell-hall-pieces-1",),
        "parts": {
            "header": ((8, 8), lambda: cut("cell-hall-pieces", 1, 3), (4, None)),
            "busbar": ((8, 240), busbar, (4, None)),
            "membraneCell": ((8, 316), lambda: cut("cell-hall-pieces", 1, 0), (None, 2)),
            "mercuryCell": ((206, 316), lambda: cut("cell-hall-pieces", 1, 1), (None, 3)),
            "rectifier": ((368, 316), lambda: cut("cell-hall-pieces", 1, 2), (2, None)),
            "paving": ((8, 908), paving, (3, 2)),
            "evaporator": ((602, 908), evaporator, (1.9, 1.9)),
        },
        "pieces": hall(12, 6),
        "smaller": {"CellRoom": (6, 4), "MercuryHall": (8, 5)},
    },
}


def sized(part, cells, cell):
    wide, high = cells
    wide = wide or high * part.width / part.height
    high = high or wide * part.height / part.width
    pixels = (round(wide * cell), round(high * cell))
    return part.convert("RGBa").resize(pixels, Image.LANCZOS).convert("RGBA"), (round(wide, 3), round(high, 3))


def number(value):
    return f"{value:.3f}".rstrip("0").rstrip(".")


def build(name, spec):
    """The sheet, and its layout as XML."""
    sheet, regions, taken = Image.new("RGBA", spec["sheet"], (0, 0, 0, 0)), {}, []
    for part, ((left, top), make, cells) in spec["parts"].items():
        picture, cells = sized(make(), cells, spec["cell"])
        box = (left, top, left + picture.width, top + picture.height)
        if box[2] > sheet.width or box[3] > sheet.height:
            raise SystemExit(f"{name}: {part} runs off its sheet: {box}")
        for other, there in taken:
            if box[0] < there[2] + GAP and there[0] < box[2] + GAP and box[1] < there[3] + GAP and there[1] < box[3] + GAP:
                raise SystemExit(f"{name}: {part} {box} lies within {GAP} pixels of {other} {there}")
        taken.append((part, box))
        sheet.paste(picture, (left, top))
        regions[part] = (left, top, picture.width, picture.height, *cells)
    lines = ["<?xml version=\"1.0\" encoding=\"utf-8\"?>", f"<!-- Written by assets/phobos-chemistry/draw_huge_sheets.py: {name}'s parts, to copy into its Def. -->", "<Defs>",
             "  <ThingDef>", f"    <defName>PhobosChemistry_{name}</defName>"]
    if spec["footprint"]:
        wide, high = spec["footprint"]
        lines += [f"    <graphicData><texPath>Phobos/Chemistry/Things/{name}</texPath><drawSize>({wide},{high})</drawSize></graphicData>", f"    <size>({wide},{high})</size>"]
    lines += ["    <modExtensions>", "      <li Class=\"Phobos.Framework.Upgrades.PhobosPictureLayoutExtension\">", f"        <texPath>Phobos/Chemistry/Things/{name}Parts</texPath>",
              f"        <sheetSize>({sheet.width},{sheet.height})</sheetSize>", "        <parts>"]
    lines += [f"          <li><name>{part}</name><region>({x},{y},{w},{h})</region><size>({number(cw)},{number(ch)})</size></li>" for part, (x, y, w, h, cw, ch) in regions.items()]
    lines += ["        </parts>"]
    if spec["pieces"]:
        wide, high = spec["footprint"]
        lines += ["        <pieces>"]
        for part, (x, y), order, count, step, *fitted in spec["pieces"]:
            row = f"<count>{count}</count><step>({number(step[0])},{number(step[1])})</step>" if step else ""
            row += f"<with><li>{fitted[0]}</li></with>" if fitted else ""
            lines += [f"          <li><part>{part}</part><at>({number(x - wide / 2)},{number(high / 2 - y)})</at>{row}<order>{order}</order></li>"]
        lines += ["        </pieces>"]
    lines += ["      </li>", "    </modExtensions>", "  </ThingDef>", "</Defs>"]
    return sheet, "\n".join(lines) + "\n"


def compose(name, layout, sheet, whole, pixels):
    subprocess.run([sys.executable, str(ROOT / "scripts/art/compose_picture_layout.py"), str(layout), f"PhobosChemistry_{name}", str(sheet), "--out", str(whole),
                    "--pixels", str(pixels)], check=True, stdout=subprocess.DEVNULL)


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def record(target, opening, sources):
    lines = [f"# {target.stem}", "", opening, ""]
    lines += [f"- Master: `{each}`, SHA-256 `{sha(MADE / each.rsplit('-', 1)[0] / f'{each}.png')}`" for each in sources]
    lines += [f"- `{target.name}`: SHA-256 `{sha(target)}`"]
    place = art_paths.record_path(target.with_name(f"{target.stem}.record.md"))
    place.parent.mkdir(parents=True, exist_ok=True)
    place.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--out", type=Path, help="write everything here for looking at, changing nothing that ships")
    args = parser.parse_args(argv)
    things, layouts = (args.out, args.out) if args.out else (THINGS, HERE / "layouts")
    layouts.mkdir(parents=True, exist_ok=True)
    painted = ("Made with OpenAI gpt-image-2.6-sunburst through the OpenAI image API (paid per image): **AI-generated**. {what} Picked by the owner by card in the session, "
               "31 Dec 2026. Its references were our own approved art and plans, for style and shape only; no game or other author's art was uploaded or used. Cut by colour "
               "and put together by `assets/phobos-chemistry/draw_huge_sheets.py`. The masters go to the `art-masters` branch, the other tries to `art-references`.")
    for name, spec in SHEETS.items():
        sheet, xml = build(name, spec)
        target, layout = things / f"{name}Parts.png", layouts / f"{name}.xml"
        sheet.save(target, optimize=True)
        layout.write_text(xml, encoding="utf-8", newline="\n")
        drawn = {"CellHall": " Its busbar, paving and evaporator are drawn by script.", "RotaryKiln": " Its standby drive is the wood chipper's engine, our own art."}.get(name, "")
        flagged = (" The copy check marked both tries of the shell as like the game's nutrient paste dispenser; the owner looked and called it \"absolutely a false alarm\"."
                   if name == "RotaryKiln" else "")
        if not args.out:
            record(target, painted.format(what=f"The parts of one machine on one sheet, laid out by data (HM82).{drawn}{flagged}"), spec["sources"])
        if spec["whole"]:
            whole = things / f"{name}.png"
            compose(name, layout, target, whole, spec["whole"])
            if not args.out:
                record(whole, painted.format(what="The whole machine, put together from its parts, for its blueprint and icon."), spec["sources"])
            others = [(f"{name}{length}", (length, spec["footprint"][1]), pieces, f"{length} cells long", CALLED.get(f"{name}{length}")) for length, pieces in spec.get("lengths", {}).items()]
            others += [(other, size, hall(*size), ("with mercury cells in place of the membrane cells, " if other == "MercuryHall" else "") + f"at {size[0]} cells by {size[1]}", None) for other, size in spec.get("smaller", {}).items()]
            for other, size, pieces, how, called in others:
                shorter = {**spec, "footprint": size, "pieces": pieces}
                (layouts / f"{other}.xml").write_text(build(name, shorter)[1].replace(f"PhobosChemistry_{name}<", f"PhobosChemistry_{called or other}<").replace(
                    f"Things/{name}<", f"Things/{other}<"), encoding="utf-8", newline="\n")
                compose(called or other, layouts / f"{other}.xml", target, things / f"{other}.png", spec["whole"])
                if not args.out:
                    record(things / f"{other}.png", painted.format(what=f"The same machine {how}, put together from the same parts, for its blueprint and icon."), spec["sources"])
        print(json.dumps({"sheet": name, "size": sheet.size}))
    target = things / "TurningShine.png"
    shine().save(target, optimize=True)
    if not args.out:
        record(target, "Drawn by script (`assets/phobos-chemistry/draw_huge_sheets.py`): the pale band that slides over a turning drum (HM88). Nothing was generated.", ())
    return 0


if __name__ == "__main__":
    sys.exit(main())
