"""The flue on the ground between a furnace and its stack, drawn by script (D'thorga Chemistry 0.43.0; docs/development/machines-and-chemistry/tall-things.md, HM413).

    python assets/phobos-chemistry/draw_flue.py [--out FOLDER]

- `Things/Stack/Flue`: one cell's length of the duct, running up the picture, which joins itself end to end. The game draws it once a cell.
- `Things/Stack/FlueJoint`: the box at its corner and its ends.

Nothing is generated: every shape is this script's own, in the grey of the stacks' steel. The records are written beside the others, under assets/records.
"""
import hashlib
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
PLACE = "PhobosChemistry/Common/Textures/Phobos/Chemistry/Things/Stack"
SIZE, OVER = 128, 4
INK, STEEL, BAND, RIVET = (24, 23, 23), (118, 113, 110), (140, 135, 131), (176, 171, 166)


def shade(colour, by):
    return tuple(max(0, min(255, round(c * by))) for c in colour) + (255,)


def flue():
    n = SIZE * OVER
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    side, ink = 14 * OVER, 5 * OVER
    d.rectangle((side, 0, n - side, n), fill=INK + (255,))
    # A round duct, lit from the left: five flat tones, as the stacks are painted.
    left, wide = side + ink, n - 2 * (side + ink)
    for i, by in enumerate((0.86, 1.1, 1.0, 0.86, 0.68)):
        d.rectangle((left + wide * i // 5, 0, left + wide * (i + 1) // 5, n), fill=shade(STEEL, by))
    # One riveted band a cell, in the middle, so that two cells meet on plain duct.
    top, foot = 50 * OVER, 78 * OVER
    d.rounded_rectangle((side - 6 * OVER, top, n - side + 6 * OVER, foot), 4 * OVER, fill=INK + (255,))
    d.rounded_rectangle((side - 2 * OVER, top + 4 * OVER, n - side + 2 * OVER, foot - 4 * OVER), 2 * OVER, fill=shade(BAND, 1.0))
    for i in range(4):
        x, y, r = side + 11 * OVER + i * (n - 2 * side - 22 * OVER) // 3, (top + foot) // 2, 5 * OVER
        d.ellipse((x - r, y - r, x + r, y + r), fill=INK + (255,))
        d.ellipse((x - r + 2 * OVER, y - r + 2 * OVER, x + r - 2 * OVER, y + r - 2 * OVER), fill=RIVET + (255,))
    return im.resize((SIZE, SIZE), Image.LANCZOS)


def joint():
    n = SIZE * OVER
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((6 * OVER, 6 * OVER, n - 6 * OVER, n - 6 * OVER), 12 * OVER, fill=INK + (255,))
    d.rounded_rectangle((11 * OVER, 11 * OVER, n - 11 * OVER, n - 11 * OVER), 8 * OVER, fill=shade(STEEL, 0.8))
    d.rounded_rectangle((11 * OVER, 11 * OVER, n - 17 * OVER, n - 17 * OVER), 8 * OVER, fill=shade(STEEL, 1.0))
    d.rounded_rectangle((30 * OVER, 30 * OVER, n - 30 * OVER, n - 30 * OVER), 6 * OVER, fill=INK + (255,))
    d.rounded_rectangle((34 * OVER, 34 * OVER, n - 34 * OVER, n - 34 * OVER), 4 * OVER, fill=shade(BAND, 1.0))
    for x in (21, 107):
        for y in (21, 107):
            d.ellipse(((x - 5) * OVER, (y - 5) * OVER, (x + 5) * OVER, (y + 5) * OVER), fill=INK + (255,))
            d.ellipse(((x - 3) * OVER, (y - 3) * OVER, (x + 3) * OVER, (y + 3) * OVER), fill=RIVET + (255,))
    return im.resize((SIZE, SIZE), Image.LANCZOS)


PICTURES = {"Flue": (flue, "One cell's length of the flue between a furnace and its stack, on the ground."), "FlueJoint": (joint, "The box at a flue's corner and at its ends.")}


def main(argv):
    out = Path(argv[argv.index("--out") + 1]) if "--out" in argv else None
    folder = out or ROOT / "mods" / PLACE
    folder.mkdir(parents=True, exist_ok=True)
    for name, (draw, what) in PICTURES.items():
        path = folder / f"{name}.png"
        draw().save(path, optimize=True)
        print(path)
        if out:
            continue
        record = ROOT / "assets/records" / PLACE / f"{name}.record.md"
        record.parent.mkdir(parents=True, exist_ok=True)
        record.write_text(f"# {name}\n\nDrawn by `assets/phobos-chemistry/draw_flue.py`, every shape from that script: no AI and no other picture. {what}\n\n"
                          f"- `{name}.png`: SHA-256 `{hashlib.sha256(path.read_bytes()).hexdigest()}`\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main(sys.argv[1:])
