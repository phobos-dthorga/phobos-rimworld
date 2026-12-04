"""What the far-future upgrades look like on the radio's antennas and dishes (Radio 0.194.0; docs/development/radio-upgrades-review.md, slice 6): the adaptive array
round the mast, the shortened dipoles' cold coils and their cooler, the laser on a dish's head, and at last the preamplifier's box on the antennas that look up, with
its cooler. The owner, 3 Dec 2026: "The tower and any like it should resemble visually what the upgrades can offer and vice versa."

Nothing is generated: the boxes are our own shipped feed box, an owner's pick, and the rest is drawn by script in the pictures' own style, at four times its size.

    python assets/phobos-radio/compose_far_future.py [--out FOLDER]
"""
import argparse
import hashlib
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
THINGS = ROOT / "mods" / "PhobosRadioFramework" / "Common" / "Textures" / "Phobos" / "Radio" / "Things"
K = 4
EDGE, DARK, STEEL, LIGHT = (26, 27, 29, 255), (74, 77, 80, 255), (112, 116, 118, 255), (164, 168, 169, 255)
FROST_EDGE, FROST, FROST_LIGHT = (120, 134, 142, 255), (206, 216, 220, 255), (238, 243, 245, 255)
GLASS, GLASS_LIGHT, ORANGE = (38, 66, 92, 255), (122, 176, 206, 255), (196, 112, 44, 255)


def load(name):
    return Image.open(THINGS / f"{name}.png").convert("RGBA")


class Sheet:
    """A clear picture drawn at four times its size, in its own pixels."""

    def __init__(self, width, height):
        self.size = (width, height)
        self.image = Image.new("RGBA", (width * K, height * K))
        self.draw = ImageDraw.Draw(self.image)

    def line(self, points, width, fill=STEEL, edge=EDGE, rim=1.6):
        points = [(x * K, y * K) for x, y in points]
        self.draw.line(points, fill=edge, width=round((width + 2 * rim) * K), joint="curve")
        for x, y in points:
            r = (width / 2 + rim) * K
            self.draw.ellipse((x - r, y - r, x + r, y + r), fill=edge)
        self.draw.line(points, fill=fill, width=round(width * K), joint="curve")
        for x, y in points:
            r = width / 2 * K
            self.draw.ellipse((x - r, y - r, x + r, y + r), fill=fill)

    def box(self, box, fill, radius=2.0, edge=EDGE, rim=1.6):
        self.draw.rounded_rectangle([v * K for v in box], radius=radius * K, fill=fill, outline=edge, width=round(rim * K))

    def disc(self, x, y, r, fill, edge=EDGE, rim=1.6):
        self.draw.ellipse([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], fill=fill, outline=edge, width=round(rim * K))

    def flat(self, box, fill):
        self.draw.rectangle([v * K for v in box], fill=fill)

    def done(self):
        return self.image.resize(self.size, Image.LANCZOS)


def preamp_box(size):
    """The weatherproof box the mast's preamplifier has: our wire antennas' feed box."""
    return load("HfParts/HfFeed").crop((8, 2, 34, 30)).resize((size, size), Image.LANCZOS)


def cooler(size):
    """A cryogenic cooler: a finned block, and the frosted flask it keeps cold, 64 pixels wide as drawn."""
    s = Sheet(64, 64)
    s.box((6, 24, 38, 58), DARK, 4)
    for y in (30, 36, 42, 48):
        s.flat((10, y, 34, y + 2.6), LIGHT)
    s.flat((10, 53, 34, 55.4), ORANGE)
    s.line([(36, 34), (44, 34)], 4, STEEL)
    s.box((40, 8, 58, 54), FROST, 8, FROST_EDGE)
    s.flat((45, 15, 48, 47), FROST_LIGHT)
    s.box((43, 4, 55, 12), STEEL, 2)
    return s.done().resize((size, size), Image.LANCZOS)


def at(canvas, piece, x, y):
    out = Image.new("RGBA", canvas)
    out.alpha_composite(piece, (round(x - piece.width / 2), round(y - piece.height / 2)))
    return out


def cold_coil():
    """A loading coil in its flask: our coil's own eyes, and a frosted case where its winding was."""
    coil = load("HfParts/HfCoil")
    s = Sheet(80, 32)
    s.box((17, 4, 63, 28), FROST, 7, FROST_EDGE)
    s.flat((24, 9, 56, 12), FROST_LIGHT)
    s.box((14, 7, 22, 25), STEEL, 2)
    s.box((58, 7, 66, 25), STEEL, 2)
    s.flat((38.4, 5.4, 41.6, 26.6), ORANGE)
    out = Image.new("RGBA", (80, 32))
    eye = coil.crop((0, 0, 11, 21))
    out.alpha_composite(eye, (3, 5))
    out.alpha_composite(eye.transpose(Image.FLIP_LEFT_RIGHT), (63, 5))
    out.alpha_composite(s.done())
    return out


def array(front):
    """Eight upright elements on a ring round the mast, seen as the mast is: the four behind it and its hoop go behind, the rest before."""
    s = Sheet(384, 576)
    cx, cy, rx, ry, tall = 192, 258, 74, 30, 44
    ring = [(cx + rx * math.cos(a), cy + ry * math.sin(a)) for a in (math.pi * 2 * i / 96 for i in range(97))]
    behind, before = [p for p in ring if p[1] <= cy + 0.01], [p for p in ring if p[1] >= cy - 0.01]
    places = [(math.pi * 2 * (i + 0.5) / 8) for i in range(8)]
    for a in places:
        x, y = cx + rx * math.cos(a), cy + ry * math.sin(a)
        if (y > cy) != front:
            continue
        s.line([(cx, cy), (x, y)], 2.2, DARK, rim=1.2)
    s.line(sorted(before if front else behind), 3.4, STEEL)
    for a in places:
        x, y = cx + rx * math.cos(a), cy + ry * math.sin(a)
        if (y > cy) != front:
            continue
        s.line([(x, y - 4), (x, y - tall)], 3.2, LIGHT, rim=1.4)
        s.box((x - 5, y - 7, x + 5, y + 6), DARK, 2)
    if front:
        s.box((cx + 14, cy + 34, cx + 40, cy + 66), DARK, 3)        # the computer, on the lattice
        for y in (41, 47, 53):
            s.flat((cx + 19, cy + y, cx + 35, cy + y + 2), LIGHT)
        s.flat((cx + 19, cy + 59, cx + 24, cy + 62), ORANGE)
    return s.done()


def laser():
    """The laser and its telescope beside the dish's hub, on the head's own canvas: it looks where the dish does, up the picture."""
    s = Sheet(256, 256)
    s.line([(134, 122), (166, 122)], 5, DARK)
    s.box((154, 70, 182, 138), DARK, 5)
    s.flat((160, 100, 176, 103), ORANGE)
    for y in (112, 119, 126):
        s.flat((160, y, 176, y + 3), LIGHT)
    s.box((151, 56, 185, 78), STEEL, 4)
    s.disc(168, 57, 12, GLASS)
    s.disc(164, 53, 4, GLASS_LIGHT, GLASS_LIGHT, 0.1)
    return s.done()


def build():
    out = {
        "MastArrayBehind": (array(False), None),
        "MastArray": (array(True), None),
        "HfParts/HfColdCoil": (cold_coil(), "HfParts/HfCoil"),
        "HfParts/HfCooler": (cooler(64), None),
        "Microwave/DishLaser": (laser(), None),
    }
    # Each antenna that looks up: its canvas, where the preamplifier's box goes and how big, and where the cooler goes beside it.
    for name, canvas, box, size, cold, cold_size in (
            ("SkyAntenna", (192, 288), (97, 184), 26, (124, 188), 30),
            ("SkyAntennaLarge", (192, 288), (96, 182), 24, (121, 186), 28),
            ("TrackingBeam", (256, 256), (74, 176), 26, (74, 204), 34),
            ("TrackingBeamHeavy", (256, 256), (80, 168), 24, (80, 194), 32),
            ("SatelliteDish", (384, 384), (84, 284), 38, (52, 336), 54)):
        out[f"SkyGear/{name}Preamp"] = (at(canvas, preamp_box(size), *box), "HfParts/HfFeed")
        out[f"SkyGear/{name}Cooler"] = (at(canvas, cooler(cold_size), *cold), None)
    return out


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--out", help="another folder to draw into, to look at; no records are written there")
    args = parser.parse_args()
    out = Path(args.out) if args.out else THINGS
    sys.path.insert(0, str(ROOT / "scripts" / "art"))
    import art_paths
    for name, (picture, source) in build().items():
        target = out / f"{name}.png"
        target.parent.mkdir(parents=True, exist_ok=True)
        picture.save(target)
        print(f"{name}: {picture.width} x {picture.height}")
        if args.out:
            continue
        made = ("Drawn by script, no picture behind it; no AI and no other author's art." if source is None else
                f"Put together by script from our own shipped `{source}.png`, **an AI-generated picture the owner picked** (its record says how it was made). "
                "Nothing new was generated.")
        record = art_paths.record_path(target.with_suffix(".record.md"))
        record.parent.mkdir(parents=True, exist_ok=True)
        digest = hashlib.sha256(target.read_bytes()).hexdigest()
        record.write_text(f"# {target.stem}\n\n{made} Made by `assets/phobos-radio/compose_far_future.py` (Radio 0.194.0), for the look of a fitted upgrade.\n\n"
                          f"- `{target.name}`: SHA-256 `{digest}`\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
