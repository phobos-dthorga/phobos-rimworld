"""The parts of the satellite dish's and the bounce array's heads (docs/development/radio-orbit-gear.md, SG9 and SG11), which the game puts together and
tilts as a solid thing (Phobos.Radio.Physics.SkySolid).

    python assets/phobos-radio/compose_sky_heads.py --dish 1 [--out FOLDER] [--preview PICTURE]

- The dish's face and back are the two halves of one bought picture, `sky-dish-views`, so they match.
- The array's beam is put together from the owner's picked picture of the heavy tracking beam: its boom, longer, with more rods, each shorter than the one behind.
- The tube and the dish's feed are drawn here. Nothing is generated.

`--preview` also draws both heads as the game does, at several bearings and heights, from the figures in SkyGear.xml.
"""
import argparse
import hashlib
import math
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts" / "art"))
import art_paths  # noqa: E402

MADE = ROOT / "assets/phobos-radio/generated"
VIEWS = MADE / "sky-dish-views"
BEAM = MADE / "tracking-beam-head/tracking-beam-head-2.png"
SHIPS = ROOT / "mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/SkyGear"
DEFS = ROOT / "mods/PhobosRadioFramework/SkyGear/Defs/SkyGear.xml"
WHITE, LINE = (255, 255, 255), (20, 20, 21)

# Each try's circles, measured: the face's middle, the back's, and half the side of a square that just holds either with its brackets.
CIRCLES = {1: ((382, 479), (1149, 478), 358), 2: ((381, 479), (1155, 479), 370)}


def dish_half(pick, back):
    """One view of the dish, its middle the picture's."""
    x, y = CIRCLES[pick][1 if back else 0]
    half = CIRCLES[pick][2]
    sheet = Image.open(VIEWS / f"sky-dish-views-{pick}.png").convert("RGB")
    out = Image.new("RGB", (2 * half, 2 * half), WHITE)
    out.paste(sheet.crop((x - half, y - half, x + half, y + half)), (0, 0))
    return out


def beam():
    """One long beam, aimed up: eleven rods on a boom, and the clamp that holds it at its middle."""
    master = Image.open(BEAM).convert("RGB").crop((60, 60, 460, 960))
    boom, left, right, rod = 172, 18, 326, 365           # in the crop: the boom's middle, and the longest rod's ends and row
    step, rods, room = 84, 11, 62
    height = 2 * room + step * (rods - 1)
    out = Image.new("RGB", (330, height), WHITE)
    middle = out.width // 2
    plain = master.crop((boom - 12, 115, boom + 12, 175))
    for y in range(30, height - 30 - plain.height, plain.height):
        out.paste(plain, (middle - 12, y))
    out.paste(plain, (middle - 12, height - 30 - plain.height))
    out.paste(master.crop((boom - 13, 34, boom + 13, 60)), (middle - 13, 8))
    out.paste(master.crop((boom - 13, 826, boom + 13, 850)), (middle - 13, height - 32))
    for i in range(rods):
        y, half = room + step * i, 104 + 5 * i
        # Twice as thick as in the master, which is drawn larger in the game: thin rods vanish as a beam tilts.
        for piece, x in (((left, left + half), middle - half), ((right - half, right), middle)):
            out.paste(master.crop((piece[0], rod - 6, piece[1], rod + 6)).resize((half, 24), Image.LANCZOS), (x, y - 12))
        out.paste(plain.crop((0, 0, 24, 24)), (middle - 12, y - 12))
    out.paste(master.crop((boom - 16, 408, boom + 14, 478)).resize((48, 84), Image.LANCZOS), (middle - 24, height // 2 - 42))
    return out


def tube():
    """A steel tube, aimed up, its ends square, so it may be stretched."""
    out = Image.new("RGBA", (32, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(out)
    draw.rectangle((3, 0, 28, 255), fill=LINE)
    draw.rectangle((8, 5, 23, 250), fill=(128, 128, 126))
    draw.rectangle((10, 5, 14, 250), fill=(168, 168, 163))
    return out


def feed():
    """The box at the dish's focus, seen from either end."""
    big = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    draw = ImageDraw.Draw(big)
    for inset, fill in ((16, LINE), (56, (104, 106, 108)), (104, LINE), (128, (150, 150, 146)), (200, (66, 67, 70))):
        draw.ellipse((inset, inset, 512 - inset, 512 - inset), fill=fill)
    return big.convert("RGBa").resize((96, 96), Image.LANCZOS).convert("RGBA")


# ---- The game's own sums, to look at the result without the game: Phobos.Radio.Physics.SkySolid, written again here for a picture only.

SLANT, THINNEST = 0.55, 0.12


def axes(bearing, elevation):
    """The head's own right, up and ahead, as east, north and up."""
    b, e = math.radians(bearing), math.radians(elevation)
    right = (math.cos(b), -math.sin(b), 0.0)
    up = (-math.sin(b) * math.sin(e), -math.cos(b) * math.sin(e), math.cos(e))
    ahead = (math.sin(b) * math.cos(e), math.cos(b) * math.cos(e), math.sin(e))
    return right, up, ahead


def seen(point, frame):
    """Where a point of the head shows, in cells east and up the screen, and how near the eye it is."""
    world = [sum(point[i] * frame[i][k] for i in range(3)) for k in range(3)]
    return world[0], world[1] + SLANT * world[2], world[2] - SLANT * world[1]


def widen(a, b, least):
    """The two sides of a disc's picture on the screen, its thin side at least `least` of its wide one."""
    (ax, ay), (bx, by) = a, b
    s1, s2 = math.hypot(ax + by, ay - bx), math.hypot(ax - by, ay + bx)
    wide, thin = (s1 + s2) / 2, abs(s1 - s2) / 2
    if thin >= least * wide:
        return a, b
    angle = 0.5 * math.atan2(2 * (ax * ay + bx * by), ax * ax + bx * bx - ay * ay - by * by)
    mx, my = math.cos(angle), math.sin(angle)            # along the wide direction; (-my, mx) is across it
    ma, mb, na, nb = ax * mx + ay * my, bx * mx + by * my, ay * mx - ax * my, by * mx - bx * my
    size = least if ma * nb - mb * na > 0 else -least
    na, nb = -mb * size, ma * size
    return (ma * mx - na * my, ma * my + na * mx), (mb * mx - nb * my, mb * my + nb * mx)


def vector(text):
    return tuple(float(x) for x in text.strip("()").split(","))


def parts_of(def_name):
    """A building's head, its stand and their sizes, from its Def."""
    for thing in ET.parse(DEFS).getroot().iter("ThingDef"):
        if thing.findtext("defName") == def_name:
            mount = next(li for li in thing.iter("li") if li.get("Class", "").endswith("CompProperties_SkyMount"))
            return ([{child.tag: child.text for child in li} for li in mount.find("parts")], vector(mount.findtext("headOffset", "(0,0,0)")),
                    thing.findtext("graphicData/texPath"), vector(thing.findtext("graphicData/drawSize"))[0])
    raise SystemExit(f"no {def_name} in {DEFS.name}")


def draw_head(canvas, cell, centre, parts, textures, bearing, elevation):
    frame = axes(bearing, elevation)
    todo = []
    for part in parts:
        width = float(part["width"])
        if part.get("kind") == "Disc":
            x, y, near = seen(vector(part.get("at", "(0,0,0)")), frame)
            a, b = widen(*((width * axis[0], width * (axis[1] + SLANT * axis[2])) for axis in frame[:2]), THINNEST)
            behind = a[0] * b[1] - a[1] * b[0] > 0       # seen from behind, looking the way the head does
            if behind and part.get("frontOnly") == "true":
                continue
            picture = part["backTexPath"] if behind and "backTexPath" in part else part["texPath"]
            todo.append((near, picture, (x, y), a if behind else (-a[0], -a[1]), b))
            continue
        p, q = seen(vector(part["from"]), frame), seen(vector(part["to"]), frame)
        dx, dy = q[0] - p[0], q[1] - p[1]
        length = math.hypot(dx, dy)
        ux, uy = (dx / length, dy / length) if length > 1e-4 else (0.0, 1.0)
        length = max(length, math.dist(vector(part["from"]), vector(part["to"])) * float(part.get("shortest", 0)))
        todo.append(((p[2] + q[2]) / 2, part["texPath"], ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2), (uy * width, -ux * width), (ux * length, uy * length)))
    for _, picture, (x, y), a, b in sorted(todo, key=lambda t: t[0]):
        lay(canvas, textures[Path(picture).name], centre[0] + x * cell, centre[1] - y * cell, (a[0] * cell, -a[1] * cell), (b[0] * cell, -b[1] * cell))


def lay(canvas, picture, x, y, a, b):
    """A picture laid with its right along `a` and its top along `b`, in pixels right and down the canvas."""
    w, h = picture.size
    det = a[0] * b[1] - a[1] * b[0]
    if abs(det) < 1e-3:
        return
    ia, ib = (b[1] / det, -b[0] / det), (-a[1] / det, a[0] / det)
    data = (w * ia[0], w * ia[1], w * (0.5 - ia[0] * x - ia[1] * y), -h * ib[0], -h * ib[1], h * (0.5 + ib[0] * x + ib[1] * y))
    canvas.alpha_composite(picture.convert("RGBa").transform(canvas.size, Image.AFFINE, data, Image.BICUBIC).convert("RGBA"))


ATTITUDES = ((180, 25), (135, 40), (90, 20), (45, 35), (0, 60), (0, 10), (290, 50), (0, 90))


def building(def_name, textures, stands, bearing, elevation, big, side, ground):
    """One building as the game draws it, on a square of the ground."""
    parts, offset, stand, stand_size = parts_of(def_name)
    tile = Image.new("RGBA", (big * side, big * side), ground)
    base = Image.open(stands / f"{Path(stand).name}.png").convert("RGBA").resize((round(stand_size * big),) * 2, Image.LANCZOS)
    tile.alpha_composite(base, ((tile.width - base.width) // 2, (tile.height - base.height) // 2))
    draw_head(tile, big, (tile.width / 2 + offset[0] * big, tile.height / 2 - offset[2] * big), parts, textures, bearing, elevation)
    return tile


def scene(def_name, textures, stands, bearing, elevation, cell=64, side=6, soil=(104, 88, 66)):
    """One building on soil, drawn three times as large and shrunk."""
    return building(def_name, textures, stands, bearing, elevation, cell * 3, side, (*soil, 255)).convert("RGB").resize((cell * side,) * 2, Image.LANCZOS)


ICONS = {"SatelliteDishIcon": ("PhobosRadio_SatelliteDish", 135, 35), "BounceArrayIcon": ("PhobosRadio_BounceArray", 60, 25)}


def icon(def_name, bearing, elevation, textures, stands):
    """The building on a clear square that just holds it, for the build menu."""
    whole = building(def_name, textures, stands, bearing, elevation, 128, 8, (0, 0, 0, 0))
    left, top, right, bottom = whole.getchannel("A").getbbox()
    side = max(right - left, bottom - top)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(whole.crop((left, top, right, bottom)), ((side - right + left) // 2, (side - bottom + top) // 2))
    return square.convert("RGBa").resize((128, 128), Image.LANCZOS).convert("RGBA")


def preview(path, textures, stands):
    names = ("PhobosRadio_SatelliteDish", "PhobosRadio_BounceArray")
    tiles = [[scene(name, textures, stands, *at) for at in ATTITUDES] for name in names]
    side = tiles[0][0].width
    sheet = Image.new("RGB", (side * 4, side * 4))
    for n, row in enumerate(tiles):
        for i, tile in enumerate(row):
            ImageDraw.Draw(tile).text((8, 6), "bearing {}, {} up".format(*ATTITUDES[i]), fill="white")
            sheet.paste(tile, (i % 4 * side, (n * 2 + i // 4) * side))
    sheet.save(path)
    print("wrote", path)


def record(target, text, master=None):
    path = art_paths.record_path(target.with_name(target.stem + ".record.md"))
    path.parent.mkdir(parents=True, exist_ok=True)
    lines = [f"# {target.stem}", "", text, ""]
    if master:
        lines.append(f"- Master: `{master.stem}`, SHA-256 `{hashlib.sha256(master.read_bytes()).hexdigest()}`")
    lines.append(f"- `{target.name}`: SHA-256 `{hashlib.sha256(target.read_bytes()).hexdigest()}`")
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print("wrote", target.relative_to(ROOT).as_posix())


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--dish", type=int, choices=sorted(CIRCLES), required=True, help="which try of sky-dish-views")
    parser.add_argument("--out", type=Path, help="write the parts here, changing nothing that ships")
    parser.add_argument("--stands", type=Path, default=SHIPS, help="where the stands' pictures are, for --preview")
    parser.add_argument("--preview", type=Path)
    args = parser.parse_args(argv)
    folder = args.out or SHIPS
    folder.mkdir(parents=True, exist_ok=True)
    work = MADE / "sky-heads"
    work.mkdir(parents=True, exist_ok=True)
    views = VIEWS / f"sky-dish-views-{args.dish}.png"
    cut = {  # name: (whole picture, pixels along the shorter side, shape, what it is, its master)
        "SatelliteDishFace": (dish_half(args.dish, False), 384, "1:1", "the left half of one bought picture, the dish from the front", views),
        "SatelliteDishBack": (dish_half(args.dish, True), 384, "1:1", "the right half of one bought picture, the dish from behind", views),
        "BounceBeam": (beam(), 128, "1:3", "the picked heavy tracking beam's boom, made longer, with eleven of its rods, each shorter than the one behind", BEAM)}
    for name, (whole, size, shape, what, master) in cut.items():
        source, target = work / f"{name}-{args.dish}.png", folder / f"{name}.png"
        whole.save(source, optimize=True)
        subprocess.run([sys.executable, str(ROOT / "scripts/art/export_sprite.py"), str(source), str(target), "--size", str(size), "--aspect", shape,
                        "--ai-off", "--centre", f"{whole.width // 2},{whole.height // 2}"], check=True, stdout=subprocess.DEVNULL)
        if not args.out:
            record(target, "Cut by script (`assets/phobos-radio/compose_sky_heads.py`) from our own picture, made with OpenAI gpt-image-2 (paid per image): "
                   f"**AI-generated**. It is {what}. The owner's choice, by card, 3 Dec 2026. Exported by `scripts/art/export_sprite.py`.", master)
    for name, picture, what in (("SkyTube", tube(), "a steel tube"), ("SatelliteDishFeed", feed(), "the box at the dish's focus")):
        target = folder / f"{name}.png"
        picture.save(target, optimize=True)
        if not args.out:
            record(target, f"Drawn by script (`assets/phobos-radio/compose_sky_heads.py`): {what}. Nothing was generated.")
    textures = {p.stem: Image.open(p).convert("RGBA") for p in folder.glob("*.png")}
    for name, (def_name, bearing, elevation) in ICONS.items():
        target = folder / f"{name}.png"
        icon(def_name, bearing, elevation, textures, args.stands).save(target, optimize=True)
        if not args.out:
            record(target, "Put together by script (`assets/phobos-radio/compose_sky_heads.py`) from our own shipped pictures of the building's stand and head, whose own records "
                   "say how they were made (**AI-generated**), as the game draws them.")
    if args.preview:
        preview(args.preview, textures, args.stands)
    return 0


if __name__ == "__main__":
    sys.exit(main())
