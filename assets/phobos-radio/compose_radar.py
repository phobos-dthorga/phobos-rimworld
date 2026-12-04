"""What fitted upgrades look like on the radars and the missile batteries (Radio 0.192.0; docs/development/radio-upgrades-review.md, slice 5): the radars' taller
towers, the fire-control radars' phased array and optical tracker, and the launchers' ready racks. By the shared rule an upgrade and its picture agree, both ways.

Nothing is generated: the towers are put together from our own shipped pictures, which are the owner's picks, and the rest is drawn by script in their style.

    python assets/phobos-radio/compose_radar.py [--out FOLDER]
"""
import argparse
import hashlib
import sys
from pathlib import Path

from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parent))
import compose_upgrades as parts

ROOT = parts.ROOT
MOD = ROOT / "mods" / "PhobosRadioFramework"
RADAR = MOD / "Radar" / "Textures" / "Phobos" / "Radio" / "Things" / "Radar"
BATTERY = MOD / "AirDefence" / "Textures" / "Phobos" / "Radio" / "Things" / "AirDefence"
CELL = parts.CELL
BIG = 4             # drawn this much larger, then made smaller, so edges are smooth
INK = (22, 23, 23, 255)
OLIVE, OLIVE_LIGHT, OLIVE_DARK = (93, 92, 70, 255), (116, 114, 89, 255), (66, 66, 52, 255)
STEEL, STEEL_LIGHT, STEEL_DARK = (92, 94, 96, 255), (128, 131, 133, 255), (58, 60, 62, 255)
PANEL = (178, 176, 164, 255)
GLASS, GLINT = (40, 58, 74, 255), (126, 160, 184, 255)


def radar(name):
    return Image.open(RADAR / f"{name}.png").convert("RGBA")


def canvas(wide, high):
    image = Image.new("RGBA", (round(wide * CELL * BIG), round(high * CELL * BIG)))
    return image, ImageDraw.Draw(image)


def small(image):
    return image.resize((image.width // BIG, image.height // BIG), Image.LANCZOS)


def box(draw, rect, radius, fill, edge=5, outline=INK):
    """A rounded plate with the pictures' thick dark outline; sizes in final pixels."""
    draw.rounded_rectangle([v * BIG for v in rect], radius * BIG, fill=outline)
    inner = (rect[0] + edge, rect[1] + edge, rect[2] - edge, rect[3] - edge)
    draw.rounded_rectangle([v * BIG for v in inner], max(1, radius - edge) * BIG, fill=fill)


def disc(draw, at, r, fill, edge=5, outline=INK):
    for radius, colour in ((r, outline), (r - edge, fill)):
        draw.ellipse([(at[0] - radius) * BIG, (at[1] - radius) * BIG, (at[0] + radius) * BIG, (at[1] + radius) * BIG], fill=colour)


# ---- The radars' towers ----

def tower(scale, foot_cells, hub_pixels):
    """Our lattice tower without its pulley, with a turning ring on top. Comes with how far over its foot's line the ring is, in pixels."""
    lattice = parts.load("HfParts/HfMastLattice")
    lattice = lattice.crop((0, parts.TOWER_CUT, lattice.width, lattice.height))
    lattice = lattice.resize((round(lattice.width * scale), round(lattice.height * scale)), Image.LANCZOS)
    hub = parts.load("Microwave/DishBase").crop((88, 85, 168, 165))
    ring = Image.new("L", (320, 320))
    ImageDraw.Draw(ring).ellipse((2, 2, 317, 317), fill=255)
    hub.putalpha(ring.resize((80, 80), Image.LANCZOS))
    hub = hub.resize((hub_pixels, hub_pixels), Image.LANCZOS)
    above = hub_pixels // 2 + 2
    out = Image.new("RGBA", (max(lattice.width, hub_pixels), lattice.height + above))
    out.alpha_composite(lattice, ((out.width - lattice.width) // 2, above))
    out.alpha_composite(hub, ((out.width - hub_pixels) // 2, 2))
    foot = round(foot_cells * CELL)
    head = out.height - foot - above
    return out, head, foot


def cleared(name, hole, clean, keep):
    """A station's ground with its own low mast painted out: the concrete of a clean part of it laid over the hole, there and back so no seam shows.
    Its conduit is kept up to the new tower's foot."""
    ground = radar(name)
    conduit = ground.crop(keep)
    patch, left, top = ground.crop(clean), hole[0], hole[1]
    tiled = Image.new("RGBA", (hole[2] - left, hole[3] - top))
    for row in range(tiled.height // patch.height + 1):
        for column in range(tiled.width // patch.width + 1):
            piece = patch.transpose(Image.FLIP_TOP_BOTTOM) if row % 2 else patch
            tiled.paste(piece.transpose(Image.FLIP_LEFT_RIGHT) if column % 2 else piece, (column * patch.width, row * patch.height))
    ground.paste(tiled, (left, top))
    ground.paste(conduit, keep[:2])
    return ground


def report(name, picture, head, foot):
    """Where the game draws it: its middle over the station's, when its foot stands `foot` pixels below the station's middle."""
    above = picture.height - foot
    print(f"{name}: draw {picture.width / CELL:.4g} by {picture.height / CELL:.4g}, moved up {(above - picture.height / 2) / CELL:.4f}; the antenna turns {head / CELL:.4f} over the middle")


# ---- The batteries' gear ----

def phased_array(cells):
    """A low pyramid with a flat array on each of its four sides, so the beam looks every way and nothing turns."""
    image, draw = canvas(cells, cells)
    size, middle = cells * CELL, cells * CELL / 2
    reach, cap = middle - 6, middle * 0.30

    def turn(point, quarter):
        x, y = point
        for _ in range(quarter):
            x, y = -y, x
        return ((middle + x) * BIG, (middle + y) * BIG)

    draw.rounded_rectangle([4 * BIG, 4 * BIG, (size - 4) * BIG, (size - 4) * BIG], 14 * BIG, fill=INK)
    # North, east, south, west: lit from the top left, as the rest are.
    for quarter, light in ((0, 1.06), (1, 0.84), (2, 0.74), (3, 0.97)):
        face = [(-reach, -reach), (reach, -reach), (cap, -cap), (-cap, -cap)]
        shade = tuple(min(255, round(c * light)) for c in PANEL[:3]) + (255,)
        edge = tuple(round(c * light) for c in STEEL[:3]) + (255,)
        draw.polygon([turn(p, quarter) for p in face], fill=edge)
        inset = [(-reach + 22, -reach + 9), (reach - 22, -reach + 9), (cap - 1, -cap - 8), (-cap + 1, -cap - 8)]
        draw.polygon([turn(p, quarter) for p in inset], fill=shade)
        dark = tuple(round(c * light * 0.62) for c in PANEL[:3]) + (255,)
        rows = max(4, round((reach - cap) / 13))
        for row in range(rows):
            far = (row + 0.5) / rows
            y = -(reach - 9) + far * (reach - 9 - cap - 8)
            half = (reach - 24) + far * (cap - 4 - (reach - 24))
            count = max(3, round(half * 2 / 13))
            for i in range(count):
                x = -half + (i + 0.5) * 2 * half / count
                w = 3.4 * (1 - 0.25 * far)
                draw.polygon([turn(p, quarter) for p in ((x - w, y - 3), (x + w, y - 3), (x + w, y + 3), (x - w, y + 3))], fill=dark)
        a, b = turn((-reach, -reach), quarter), turn((-cap, -cap), quarter)
        draw.line([a, b], fill=INK, width=5 * BIG)
    box(draw, (middle - cap - 3, middle - cap - 3, middle + cap + 3, middle + cap + 3), 8, OLIVE, 5)
    box(draw, (middle - cap * 0.55, middle - cap * 0.55, middle + cap * 0.55, middle + cap * 0.55), 5, OLIVE_LIGHT, 3)
    for dx in (-1, 1):
        for dy in (-1, 1):
            disc(draw, (middle + dx * cap * 0.76, middle + dy * cap * 0.76), 3, STEEL_DARK, 1)
    return small(image)


def tracker_stand():
    """The optical tracker's post: a round footing with three bolted feet."""
    image, draw = canvas(0.75, 0.75)
    for x, y in ((18, 22), (78, 22), (48, 80)):
        draw.line([(48 * BIG, 48 * BIG), (x * BIG, y * BIG)], fill=INK, width=17 * BIG)
        draw.line([(48 * BIG, 48 * BIG), (x * BIG, y * BIG)], fill=STEEL, width=9 * BIG)
        disc(draw, (x, y), 12, STEEL_LIGHT, 4)
        disc(draw, (x, y), 4, STEEL_DARK, 1)
    disc(draw, (48, 48), 26, STEEL_DARK)
    disc(draw, (48, 48), 17, STEEL, 2)
    return small(image)


def tracker_head():
    """The camera itself from above, looking north: two barrels with glass at their ends, a big one for the day and a small one for heat."""
    image, draw = canvas(0.75, 0.75)
    box(draw, (14, 42, 82, 62), 6, STEEL_DARK)                       # the yoke it nods in
    box(draw, (24, 30, 72, 80), 8, OLIVE)                            # the body
    box(draw, (28, 10, 51, 44), 5, OLIVE_LIGHT)                      # the day camera's barrel
    box(draw, (54, 17, 70, 44), 4, OLIVE_LIGHT)                      # the heat camera's
    box(draw, (28, 8, 51, 19), 3, GLASS, 4)
    box(draw, (54, 15, 70, 24), 3, (92, 44, 40, 255), 4)
    draw.line([(34 * BIG, 13 * BIG), (40 * BIG, 13 * BIG)], fill=GLINT, width=2 * BIG)
    box(draw, (33, 52, 63, 72), 4, OLIVE_LIGHT, 3)
    for y in (58, 62, 66):
        draw.line([(39 * BIG, y * BIG), (57 * BIG, y * BIG)], fill=OLIVE_DARK, width=2 * BIG)
    return small(image)


def rack(wide, high, across, beams):
    """A cradle for spare missiles: a frame with padded cross beams. `across` lays the missiles along x; else they point north."""
    image, draw = canvas(wide, high)
    w, h = wide * CELL, high * CELL
    long, short = (w, h) if across else (h, w)

    def plate(a0, b0, a1, b1, *style):
        box(draw, (a0, b0, a1, b1) if across else (b0, a0, b1, a1), *style)

    for b in (3, short - 14):
        plate(long * 0.1, b, long * 0.9, b + 11, 3, OLIVE_DARK, 3)
    for i in range(beams):
        a = long * (0.2 + 0.6 * i / (beams - 1))
        plate(a - 9, 1, a + 9, short - 1, 4, OLIVE, 4)
        plate(a - 4, short * 0.28, a + 4, short * 0.72, 2, STEEL_DARK, 1)
    return small(image)


def build():
    out = {}
    # 30 m for 8, 30 m for 15 and 60 m for 30. Heights are squeezed, as every mast's in this mod is, so a tower stays on the screen.
    gap, head, foot = tower(0.60, 0.55, 52)
    report("GapFillerTower", gap, head, foot)
    out["Radar/GapFillerTower"] = (gap, ["HfParts/HfMastLattice", "Microwave/DishBase"])
    air, head, foot = tower(0.92, 0.75, 78)
    report("AirSearchTower", air, head, foot)
    out["Radar/AirSearchTower"] = (air, ["HfParts/HfMastLattice", "Microwave/DishBase"])
    out["Radar/AirSearchGround"] = (cleared("AirSearch", (150, 180, 480, 456), (64, 200, 134, 400), (258, 408, 296, 456)), ["Radar/AirSearch"])
    far, head, foot = tower(1.45, 1.35, 132)
    report("LongRangeTower", far, head, foot)
    out["Radar/LongRangeTower"] = (far, ["HfParts/HfMastLattice", "Microwave/DishBase"])
    out["AirDefence/PhasedArrayMediumRange"] = (phased_array(2.2), None)
    out["AirDefence/PhasedArrayLongRange"] = (phased_array(2.4), None)
    out["AirDefence/OpticalTrackerStand"] = (tracker_stand(), None)
    out["AirDefence/OpticalTracker"] = (tracker_head(), None)
    out["AirDefence/ReadyRackShortRange"] = (rack(1.5, 0.62, True, 2), None)
    out["AirDefence/ReadyRackMediumRange"] = (rack(0.62, 2.1, False, 2), None)
    out["AirDefence/ReadyRackLongRange"] = (rack(0.8, 2.9, False, 3), None)
    return out


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--out", help="another folder to draw into, to look at; no records are written there")
    args = parser.parse_args()
    sys.path.insert(0, str(ROOT / "scripts" / "art"))
    import art_paths
    for name, (picture, sources) in build().items():
        folder, _, file = name.partition("/")
        target = (Path(args.out) if args.out else RADAR if folder == "Radar" else BATTERY) / f"{file}.png"
        target.parent.mkdir(parents=True, exist_ok=True)
        picture.save(target)
        print(f"{name}: {picture.width} x {picture.height}")
        if args.out:
            continue
        made = ("Drawn by script, no picture behind it; no AI and no other author's art." if sources is None else
                "Put together by script from our own shipped " + " and ".join(f"`{s}.png`" for s in sources) +
                ", **AI-generated pictures the owner picked** (their records say how they were made). Nothing new was generated.")
        record = art_paths.record_path(target.with_suffix(".record.md"))
        record.parent.mkdir(parents=True, exist_ok=True)
        digest = hashlib.sha256(target.read_bytes()).hexdigest()
        record.write_text(f"# {target.stem}\n\n{made} Made by `assets/phobos-radio/compose_radar.py` (Radio 0.192.0), for the look of a fitted upgrade.\n\n"
                          f"- `{target.name}`: SHA-256 `{digest}`\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
