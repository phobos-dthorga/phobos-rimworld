"""What fitted upgrades look like on the radio's antennas (Radio 0.167.0; docs/development/radio-upgrades-review.md): a taller mast, a longer collinear, the
aviation and marine antennas, a preamplifier's box, a taller ground-plane, more radials and a five-element beam. The owner, 3 Dec 2026, of a tower
offered on an antenna that showed none: "The tower and any like it should resemble visually what the upgrades can offer and vice versa."

Nothing is generated: every picture is put together from our own shipped pictures, which are the owner's picks, with thin wires and arms drawn by script.

    python assets/phobos-radio/compose_upgrades.py [--out FOLDER]
"""
import argparse
import hashlib
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
THINGS = ROOT / "mods" / "PhobosRadioFramework" / "Common" / "Textures" / "Phobos" / "Radio" / "Things"
CELL = 128          # every picture here is drawn at 128 pixels a cell, as the mast and the ground-planes are
STEEL_DARK, STEEL, STEEL_LIGHT = (30, 31, 33, 255), (105, 108, 110, 255), (150, 153, 155, 255)
GUY, COPPER_DARK, COPPER = (52, 54, 54, 255), (66, 36, 22, 255), (132, 80, 52, 255)

# Where things are in Mast.png (384 by 576), in pixels, measured from the picture.
AXIS = 192          # the mast's middle
PLATE = 203         # just under the top plate the guys are tied to
SHAFT = (206, 302)  # plain lattice under it, to make another section from
TUBE = (50, 115)    # the plain part of the white radome
LIFT = 192          # the extension: 5 m more, at the scale that draws 10 m, 15 m and 25 m masts 4.5, 6 and 8 cells tall
LONGER = 100        # how much longer the longer collinear's radome is


def load(name):
    return Image.open(THINGS / f"{name}.png").convert("RGBA")


def rod(draw, points, width, dark=STEEL_DARK, mid=STEEL, light=STEEL_LIGHT):
    """A thin rod in the pictures' own style: a dark edge, a grey body and a lit line."""
    draw.line(points, fill=dark, width=width + 2)
    draw.line(points, fill=mid, width=width)
    if width > 2:
        draw.line([(x - 1, y) for x, y in points], fill=light, width=1)


def lengthen(im, rows, more, columns=None):
    """A picture with a plain stretch of rows made longer by repeating it there and back, so no seam shows; everything above moves up. `columns`
    keeps the repeat to a pole, where something else reaches beside it."""
    top, bottom = rows
    strip = im.crop((0, top, im.width, bottom))
    if columns:
        ImageDraw.Draw(strip).rectangle((0, 0, columns[0] - 1, strip.height), fill=(0, 0, 0, 0))
        ImageDraw.Draw(strip).rectangle((columns[1], 0, strip.width, strip.height), fill=(0, 0, 0, 0))
    out = Image.new("RGBA", (im.width, im.height + more))
    out.paste(im.crop((0, 0, im.width, bottom)), (0, 0))
    y, flip = bottom, True
    while y < bottom + more:
        piece = strip.transpose(Image.FLIP_TOP_BOTTOM) if flip else strip
        out.paste(piece.crop((0, 0, im.width, min(piece.height, bottom + more - y))), (0, y))
        y, flip = y + piece.height, not flip
    out.paste(im.crop((0, bottom, im.width, im.height)), (0, bottom + more))
    return out


def width_at(y):
    """The lattice's sides at a row of Mast.png, measured: it widens evenly downward. The guys beside it are left out."""
    half = 14.5 + (y - 210) * 0.0508
    return round(AXIS - half), round(AXIS + half)


def longer_collinear(mast):
    return lengthen(mast, TUBE, LONGER)


def extension(mast, extra):
    """Another lattice section under the mast's head and a second set of guys; `extra` is what the head is taller by already."""
    head = mast.crop((AXIS - 24, 0, AXIS + 25, PLATE + extra))
    body = mast.copy()
    # One plain section as wide all the way up as the shaft is at its top, made from the shaft under the plate.
    left, right = width_at(SHAFT[0])
    wide = right - left + 1
    section = Image.new("RGBA", (wide, SHAFT[1] - SHAFT[0]))
    for i in range(section.height):
        a, b = width_at(SHAFT[0] + i)
        section.paste(mast.crop((a, SHAFT[0] + extra + i, b + 1, SHAFT[0] + extra + i + 1)).resize((wide, 1), Image.BILINEAR), (0, i))
    out = Image.new("RGBA", (mast.width, mast.height + LIFT))
    # The radome and its pole leave the old top: only the plate and its guys stay there.
    ImageDraw.Draw(body).rectangle((0, 0, body.width, PLATE + extra - 52), fill=(0, 0, 0, 0))
    draw = ImageDraw.Draw(out)
    top = PLATE + extra - 10
    for side in (-1, 1):
        foot = (26 if side < 0 else 355, 421 + extra + LIFT)     # the anchors' chains, as they are laid below
        draw.line([(AXIS + side * 14, top), foot], fill=GUY, width=2)
    out.alpha_composite(body, (0, LIFT))
    y = PLATE + extra - 8
    flip = False
    while y < LIFT + PLATE + extra - 8:
        piece = section.transpose(Image.FLIP_TOP_BOTTOM) if flip else section
        piece = piece.crop((0, 0, wide, min(piece.height, LIFT + PLATE + extra - 8 - y)))
        out.alpha_composite(piece, (left, y))
        y, flip = y + piece.height, not flip
    out.alpha_composite(head, (AXIS - 24, 0))
    # The second guys' anchors: the first ones' own picture, further out.
    for side in (-1, 1):
        anchor = mast.crop((53, 400 + extra, 90, 445 + extra)) if side < 0 else mast.crop((300, 400 + extra, 334, 445 + extra))
        out.alpha_composite(anchor, (AXIS - 168 - 24 if side < 0 else AXIS + 168 - 12, 418 + extra + LIFT))
    return out


def small_ground_plane(size):
    """Our compact ground-plane's shape, small: an aviation antenna at the mast's scale. Drawn, as its picture's rods vanish when made this small."""
    k = 4
    big = Image.new("RGBA", (size * k, round(size * 0.9) * k))
    draw = ImageDraw.Draw(big)
    cx, cy, reach = big.width // 2, round(big.height * 0.62), big.width * 0.44
    for dark, width in ((True, 3.4), (False, 1.6)):
        for x, y in ((-1, -0.5), (1, -0.5), (-1, 0.5), (1, 0.5), (0, -1.15)):
            draw.line([(cx, cy), (cx + x * reach, cy + y * reach)], fill=STEEL_DARK if dark else STEEL_LIGHT, width=round(width * k))
    r = round(5 * k)
    draw.ellipse((cx - r, cy - r * 0.8, cx + r, cy + r * 0.8), fill=STEEL, outline=STEEL_DARK, width=round(1.2 * k))
    return big.resize((size, round(size * 0.9)), Image.LANCZOS)


def aviation():
    """Two small ground-planes on side arms, over the mast's picture: one each for the civil and the military band."""
    out = Image.new("RGBA", (384, 576))
    draw = ImageDraw.Draw(out)
    for side, y, size in ((-1, 246, 58), (1, 268, 44)):
        end = AXIS + side * 50
        rod(draw, [(AXIS + side * 9, y), (end, y)], 4)
        rod(draw, [(end, y + 2), (end, y - 12)], 4)
        plane = small_ground_plane(size)
        out.alpha_composite(plane, (end - plane.width // 2, y - 12 - round(plane.height * 0.62)))
    return out


def marine():
    """A short white marine antenna on a side arm: our collinear's own radome, small."""
    out = Image.new("RGBA", (384, 576))
    draw = ImageDraw.Draw(out)
    end, y = AXIS + 34, 222
    rod(draw, [(AXIS + 8, y), (end, y)], 4)
    tube = load("Mast").crop((AXIS - 10, 20, AXIS + 11, 140)).resize((10, 78), Image.LANCZOS)
    out.alpha_composite(tube, (end - 5, y - 74))
    return out


def preamp(at, size):
    """A weatherproof box on the mast or the pole: our wire antennas' feed box, small."""
    x, y, canvas = at
    out = Image.new("RGBA", canvas)
    box = load("HfParts/HfFeed").crop((8, 2, 34, 30)).resize((size, size), Image.LANCZOS)
    out.alpha_composite(box, (x - size // 2, y - size // 2))
    return out


def radials(count, reach):
    """Copper wires out from an upright's foot in the ground, seen as the antennas are."""
    w, h = round(reach * 2 * CELL) + 16, round(reach * 2 * 0.8 * CELL) + 16
    big = Image.new("RGBA", (w * 2, h * 2))
    draw = ImageDraw.Draw(big)
    for i in range(count):
        turn = 2 * math.pi * (i + 0.5) / count
        long = reach * (1.0 if i % 2 else 0.86)
        end = (w + long * 2 * CELL * math.cos(turn), h + long * 2 * CELL * 0.8 * math.sin(turn))
        draw.line([(w, h), end], fill=COPPER_DARK, width=5)
        draw.line([(w, h), end], fill=COPPER, width=2)
    return big.resize((w, h), Image.LANCZOS)


def long_beam():
    """The three-element beam with a longer boom and two more directors: five elements."""
    head = load("HfParts/HfYagiHead")
    room, gap = 110, 168
    out = Image.new("RGBA", (head.width + room + 2 * gap, head.height))
    boom = head.crop((200, 0, 201, head.height))
    out.paste(head.crop((0, 0, 200, head.height)), (0, 0))
    for x in range(200, 200 + room):
        out.paste(boom, (x, 0))
    out.paste(head.crop((200, 0, 560, head.height)), (200 + room, 0))
    for x in range(560 + room, 560 + room + 2 * gap):
        out.paste(boom, (x, 0))
    out.paste(head.crop((560, 0, head.width, head.height)), (560 + room + 2 * gap, 0))
    director = head.crop((506, 160, 542, 476))
    for i, less in ((1, 8), (2, 16)):
        x = 506 + room + i * gap
        # Each a little shorter than the last: its rods cut nearer the boom, its ends kept.
        piece = Image.new("RGBA", director.size)
        piece.paste(director.crop((0, 60, 36, 256)), (0, 60))
        piece.paste(director.crop((0, 0, 36, 60 - less)), (0, less))
        piece.paste(director.crop((0, 256 + less, 36, 316)), (0, 256))
        ImageDraw.Draw(out).rectangle((x, 0, x + 35, out.height), fill=(0, 0, 0, 0))
        for k in range(36):
            out.paste(boom, (x + k, 0))
        out.alpha_composite(piece, (x, 160))
    return out


def build():
    mast = load("Mast")
    longer = longer_collinear(mast)
    return {
        "MastTall": (extension(mast, 0), "Mast"),
        "MastLong": (longer, "Mast"),
        "MastTallLong": (extension(longer, LONGER), "Mast"),
        "MastAviation": (aviation(), None),
        "MastMarine": (marine(), "Mast"),
        "MastPreamp": (preamp((AXIS, 180, (384, 576)), 22), "HfParts/HfFeed"),
        "WhipTall": (lengthen(load("Whip"), (124, 194), 64, (84, 109)), "Whip"),
        "WhipFullSizeTall": (lengthen(load("WhipFullSize"), (128, 179), 64, (82, 110)), "WhipFullSize"),
        "WhipPreamp": (preamp((96, 148, (192, 288)), 26), "HfParts/HfFeed"),
        "VerticalRadials": (radials(36, 2.2), None),
        "HfParts/HfYagiHeadLong": (long_beam(), "HfParts/HfYagiHead"),
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--out", help="another folder to draw into, to look at; no records are written there")
    args = parser.parse_args()
    out = Path(args.out) if args.out else THINGS
    sys.path.insert(0, str(ROOT / "scripts" / "art"))
    import art_paths
    for name, (picture, source) in build().items():
        target = out / (f"{name}.png" if source is None or "/" in name or args.out is None else f"{name}.png")
        target.parent.mkdir(parents=True, exist_ok=True)
        picture.save(target)
        print(f"{name}: {picture.width} x {picture.height}")
        if args.out:
            continue
        made = ("Drawn by script, no picture behind it; no AI and no other author's art." if source is None else
                f"Put together by script from our own shipped `{source}.png`, **an AI-generated picture the owner picked** (its record says how it was made), "
                "with the thin arms and wires drawn by script. Nothing new was generated.")
        record = art_paths.record_path(target.with_suffix(".record.md"))
        record.parent.mkdir(parents=True, exist_ok=True)
        digest = hashlib.sha256(target.read_bytes()).hexdigest()
        record.write_text(f"# {target.stem}\n\n{made} Made by `assets/phobos-radio/compose_upgrades.py` (Radio 0.167.0), for the look of a fitted upgrade.\n\n"
                          f"- `{target.name}`: SHA-256 `{digest}`\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
