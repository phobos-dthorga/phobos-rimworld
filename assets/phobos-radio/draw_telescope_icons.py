"""The huge radio telescopes' buttons, their tape case and the valley's marks on the world map (docs/development/radio-huge-telescopes.md), drawn by script.

    python assets/phobos-radio/draw_telescope_icons.py [--out FOLDER]

- `TelescopeOpen`: a pulsar's beats one under another, as the window shows them, in its own amber.
- `TelescopeRadar`: a tumbling rock with a radar's rings going out to it.
- `TapeCase`, on the ground and as the button: a steel case, open, two reels of tape in it.
- `ValleyTelescope` and `LeftValley`: our own bowl (its record says how it was made) among drawn hills; grey and without its receiver where nobody is left.
"""
import argparse
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import compose_sky_heads as heads  # noqa: E402

TEXTURES = ROOT / "mods/PhobosRadioFramework/Common/Textures/Phobos/Radio"
BOWL = TEXTURES / "Things/Telescopes/GreatBowl.png"
SIZE, FINE = 128, 6
DARK, INK = (16, 18, 28, 255), (24, 26, 38, 255)
AMBER, CYAN = (255, 190, 92), (120, 226, 236)


def canvas():
    big = Image.new("RGBA", (SIZE * FINE, SIZE * FINE))
    return big, ImageDraw.Draw(big)


def small(big):
    return big.convert("RGBa").resize((SIZE, SIZE), Image.LANCZOS).convert("RGBA")


def fine(*points):
    return [(x * FINE, y * FINE) for x, y in points]


def disc(pen, at, half, fill):
    pen.ellipse([c * FINE for c in (at[0] - half, at[1] - half, at[0] + half, at[1] + half)], fill=fill)


def mixed(a, b, part):
    return tuple(round(x + (y - x) * part) for x, y in zip(a, b)) + (255,)


def beats():
    big, pen = canvas()
    disc(pen, (64, 64), 60, (74, 78, 98, 255))
    disc(pen, (64, 64), 56, DARK)
    dice = random.Random(1919)
    for row in range(11):
        base = 34 + row * 7
        half = math.sqrt(max(0.0, 52 ** 2 - (base - 64) ** 2)) - 3
        high, sway = 17 + dice.random() * 10, (dice.random() - 0.5) * 5
        points = []
        for i in range(121):
            x = 64 - half + 2 * half * i / 120
            lift = high * math.exp(-((x - 62 - sway) / 7.5) ** 2) + high * 0.45 * math.exp(-((x - 74 - sway) / 4.5) ** 2) + dice.random() * 1.3
            points.append((x, base - lift))
        pen.polygon(fine(*points, (64 + half, base + 3), (64 - half, base + 3)), fill=DARK)
        pen.line(fine(*points), fill=mixed((206, 122, 80), (255, 232, 180), row / 10), width=round(2.1 * FINE), joint="curve")
    return small(big)


def radar():
    big, pen = canvas()
    for far in (34, 52, 70):
        for width, fill in ((8.5, INK), (4.6, mixed(CYAN, (40, 110, 130), (far - 34) / 60))):
            box = [c * FINE for c in (14 - far, 114 - far, 14 + far, 114 + far)]
            pen.arc(box, -76, -14, fill=fill, width=round(width * FINE))
    disc(pen, (16, 112), 12, INK)
    disc(pen, (16, 112), 8.5, CYAN + (255,))
    dice = random.Random(7)
    edge = [(math.tau * i / 14, 25 + dice.uniform(-4.5, 4.5)) for i in range(14)]
    middle = (94, 35)
    rock = [(middle[0] + far * 1.12 * math.cos(a), middle[1] + far * 0.92 * math.sin(a)) for a, far in edge]
    pen.polygon(fine(*[(middle[0] + (x - middle[0]) * 1.14, middle[1] + (y - middle[1]) * 1.16) for x, y in rock]), fill=INK)
    pen.polygon(fine(*rock), fill=(134, 122, 112, 255))
    lit = [(middle[0] - 4 + (x - middle[0]) * 0.72, middle[1] + 4 + (y - middle[1]) * 0.7) for x, y in rock]
    pen.polygon(fine(*lit), fill=(176, 163, 148, 255))
    for x, y, half in ((86, 30, 5), (103, 42, 6.2), (98, 22, 3.4), (84, 46, 3)):
        disc(pen, (x, y), half, (98, 88, 82, 255))
        disc(pen, (x - 0.9, y + 1.1), half * 0.72, (122, 111, 103, 255))
    return small(big)


def case():
    big, pen = canvas()

    def box(x0, y0, x1, y1, round_, fill):
        pen.rounded_rectangle([c * FINE for c in (x0, y0, x1, y1)], round_ * FINE, fill=fill)

    # The lid, standing open behind, then the case with its padding.
    box(12, 14, 116, 52, 8, INK)
    box(15.5, 17.5, 112.5, 50, 5.5, (118, 126, 134, 255))
    box(21, 23, 107, 49, 3, (62, 66, 74, 255))
    box(8, 44, 120, 112, 9, INK)
    box(11.5, 47.5, 116.5, 108.5, 6.5, (142, 150, 158, 255))
    box(17, 53, 111, 103, 4, (46, 49, 56, 255))
    for x in (41, 87):
        disc(pen, (x, 78), 22.5, INK)
        disc(pen, (x, 78), 20, (188, 192, 196, 255))
        disc(pen, (x, 78), 16.5, (92, 58, 40, 255))
        for ring in (14, 11.5):
            disc(pen, (x, 78), ring, (74, 46, 32, 255))
            disc(pen, (x, 78), ring - 0.9, (98, 63, 44, 255))
        disc(pen, (x, 78), 8, (206, 209, 212, 255))
        for i in range(3):
            turn = math.tau * i / 3 + x
            disc(pen, (x + 4.9 * math.cos(turn), 78 + 4.9 * math.sin(turn)), 1.6, (46, 49, 56, 255))
        disc(pen, (x, 78), 2, INK)
    box(56, 106, 72, 116, 2.5, INK)
    box(58.5, 108, 69.5, 113.5, 1.5, AMBER + (255,))
    return small(big)


def valley(left):
    side = SIZE * 4
    dice = random.Random(40)
    middle = side / 2
    hills = Image.new("RGBA", (side, side))
    pen = ImageDraw.Draw(hills)
    outline = [(middle + (side * 0.475 + dice.uniform(-9, 9)) * math.cos(math.tau * i / 40), middle + (side * 0.475 + dice.uniform(-9, 9)) * math.sin(math.tau * i / 40)) for i in range(40)]
    pen.polygon(outline, fill=(70, 78, 48, 255))
    for _ in range(150):
        turn, far = dice.random() * math.tau, side * dice.uniform(0.36, 0.44)
        x, y, half = middle + far * math.cos(turn), middle + far * math.sin(turn), dice.uniform(9, 22)
        pen.ellipse((x - half, y - half * 0.8, x + half, y + half * 0.8), fill=(56, 64, 40, 255))
        pen.ellipse((x - half * 0.85, y - half * 0.9, x + half * 0.6, y + half * 0.4), fill=tuple(c + dice.randint(-8, 8) for c in (104, 110, 66)) + (255,))
    hills.putalpha(ImageChops.darker(hills.getchannel("A"), hills.getchannel("A").filter(ImageFilter.GaussianBlur(1.5))))
    bowl = Image.open(BOWL).convert("RGBA").resize((round(side * 0.78),) * 2, Image.LANCZOS)
    hills.alpha_composite(bowl, (round(middle - bowl.width / 2),) * 2)
    pen = ImageDraw.Draw(hills)
    if not left:
        for i in range(3):
            turn = math.tau * i / 3 - math.pi / 2
            pen.line((middle, middle, middle + side * 0.35 * math.cos(turn), middle + side * 0.35 * math.sin(turn)), fill=INK, width=9)
        pen.ellipse((middle - 44, middle - 44, middle + 44, middle + 44), fill=INK)
        pen.ellipse((middle - 33, middle - 33, middle + 33, middle + 33), fill=(236, 238, 240, 255))
        pen.ellipse((middle - 27, middle - 29, middle + 13, middle + 11), fill=(255, 255, 255, 255))
    out = hills.convert("RGBa").resize((SIZE, SIZE), Image.LANCZOS).convert("RGBA")
    if left:
        alpha = out.getchannel("A")
        out = ImageEnhance.Brightness(ImageEnhance.Color(out.convert("RGB")).enhance(0.25)).enhance(0.62).convert("RGBA")
        out.putalpha(alpha)
    return out


DRAWN = "Drawn by script (`assets/phobos-radio/draw_telescope_icons.py`): {what}. Nothing was generated."
HILLS = ("Drawn by script (`assets/phobos-radio/draw_telescope_icons.py`) round our own shipped picture of the bowl (`Things/Telescopes/GreatBowl`, whose own record says how it was made: "
         "**AI-generated**): {what}.")
PICTURES = {
    "UI/TelescopeOpen": (beats, DRAWN, "a pulsar's beats one under another, as the telescope window shows them"),
    "UI/TelescopeRadar": (radar, DRAWN, "a rock with a radar's rings going out to it"),
    "UI/TelescopeTape": (case, DRAWN, "a steel case with two reels of tape"),
    "Things/Telescopes/TapeCase": (case, DRAWN, "a steel case with two reels of tape"),
    "World/ValleyTelescope": (lambda: valley(False), HILLS, "a valley telescope, on the world map"),
    "World/LeftValley": (lambda: valley(True), HILLS, "a valley telescope nobody lives in, on the world map"),
}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--out", type=Path, help="write the pictures here, changing nothing that ships")
    args = parser.parse_args(argv)
    for path, (draw, words, what) in PICTURES.items():
        target = (args.out / f"{Path(path).name}.png") if args.out else TEXTURES / f"{path}.png"
        target.parent.mkdir(parents=True, exist_ok=True)
        draw().save(target, optimize=True)
        if not args.out:
            heads.record(target, words.format(what=what))
    return 0


if __name__ == "__main__":
    sys.exit(main())
