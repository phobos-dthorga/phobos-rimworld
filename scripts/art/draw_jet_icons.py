"""Draw a jet's buttons by script (docs/development/vehicle-f35b.md): fuel let go in the air, and what later slices add.

    python scripts/art/draw_jet_icons.py                  draw them to the art working folder
    python scripts/art/draw_jet_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 28 Dec 2026, for the owner to revise): buttons only, drawn as the attack run's and the afterburner's are, with no
graphics card, the same files every time. Shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

STEEL = (150, 156, 162)   # the aircraft and the tank
FUEL = (214, 170, 84)     # a pale amber: fuel
STOP = (188, 74, 62)      # a muted red: stop
GLASS = (52, 60, 70)      # a dark window
WAVE = (120, 196, 220)    # a muted sky blue: a signal, as on the quiet switch
PAPER = (222, 216, 200)   # a print's pale edge
HILL = (104, 128, 92)     # the ground in it

RECORD = """# {name}

**Drawn by script, no image generator** (28 Dec 2026), by `scripts/art/draw_jet_icons.py`: {what}, drawn at eight times and shrunk to
128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the other flight buttons drawn so (the
attack run's and the afterburner's). The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No
game or other author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""

WHAT = {
    'DumpFuel': "the button that lets fuel go in the air (JT13), a steel wing seen from the side at the top with three amber drops falling from it",
    'DumpFuelStop': "the button that stops it, the same wing with one amber drop under it, crossed by a muted red bar",
    'HeatWarning': "the switch of the heat warning (JS10), a round steel window of dark glass with an amber flame in it",
    'Listening': "the switch of the listening gear (JS11), a pair of steel headphones with a muted sky blue wave coming in between the cups",
    'CameraSwitch': "the switch of the camera (JS9), a steel ball on a short mount with a round dark window in it",
    'CameraKeep': "the button that keeps the camera on a place, the same ball between four muted sky blue corner marks",
    'CameraFree': "the button that lets the camera go again, the same ball with a muted sky blue arrow under it pointing down",
    'CameraPictures': "the switch of the pictures it takes over the world map, a pale print of a hill under an amber sun with the ball at its corner",
    'NarrowLink': "the switch of the narrow data link (JS14), two small steel jets side by side with a single muted sky blue beam between them",
    'WideLink': "the switch of the wide data link (JS14), one small steel jet at the top with three muted sky blue arcs spreading under it",
    'HelmetDisplay': "the switch of the helmet display (JS16), a pilot's steel helmet from the front with a wide dark visor, on it a muted sky blue "
                     "horizon and a small ring",
    'RadarJam': "the button that turns an aircraft's radar on another to jam it (JS17), a small steel jet low on the left and a steel radar dish high on "
                "the right, with a jagged amber line running from one into the other",
    'RadarJamStop': "the button that ends it, the same with a muted red bar across the line",
}


def drop(d, x, y, size):
    """A falling drop, its point up, with its outline."""
    s = shapes.SCALE
    points = [(x, y - size * 1.5), (x + size * 0.8, y - size * 0.25), (x + size, y + size * 0.35), (x + size * 0.6, y + size), (x, y + size * 1.2),
              (x - size * 0.6, y + size), (x - size, y + size * 0.35), (x - size * 0.8, y - size * 0.25)]
    scaled = [(px * s, py * s) for px, py in points]
    r = shapes.OUTLINE_PX * s
    d.line(scaled + scaled[:2], fill=shapes.OUTLINE, width=2 * r, joint='curve')
    for px, py in scaled:
        d.ellipse((px - r, py - r, px + r, py + r), fill=shapes.OUTLINE)
    d.polygon(scaled, fill=shapes.shade(FUEL, 0))


def wing(d):
    shapes.pipe(d, [(20, 34), (108, 26)], STEEL, width=17)
    shapes.pipe(d, [(56, 44), (72, 43)], (112, 118, 126), width=11)      # the outlet under it


def dump():
    big, d = shapes.canvas()
    drop(d, 64, 72, 9)
    drop(d, 42, 100, 8)
    drop(d, 88, 100, 8)
    wing(d)
    return big


def dump_stop():
    big, d = shapes.canvas()
    drop(d, 64, 84, 13)
    wing(d)
    shapes.pipe(d, [(28, 112), (100, 60)], STOP, width=11)
    return big


def flame(d, x, y, size, colour):
    """A flame, its tip up and leaning a little, with its outline."""
    s = shapes.SCALE
    points = [(x + size * 0.1, y - size * 1.5), (x + size * 0.62, y - size * 0.62), (x + size * 0.98, y + size * 0.1), (x + size * 0.86, y + size * 0.72),
              (x + size * 0.4, y + size * 1.1), (x - size * 0.4, y + size * 1.1), (x - size * 0.86, y + size * 0.72), (x - size * 0.94, y + size * 0.05),
              (x - size * 0.55, y - size * 0.35), (x - size * 0.4, y + size * 0.1), (x - size * 0.12, y - size * 0.5)]
    scaled = [(px * s, py * s) for px, py in points]
    r = shapes.OUTLINE_PX * s
    d.line(scaled + scaled[:2], fill=shapes.OUTLINE, width=2 * r, joint='curve')
    for px, py in scaled:
        d.ellipse((px - r, py - r, px + r, py + r), fill=shapes.OUTLINE)
    d.polygon(scaled, fill=shapes.shade(colour, 0))


def heat_warning():
    big, d = shapes.canvas()
    shapes.disc(d, (64, 64), 50, STEEL)
    shapes.disc(d, (64, 64), 36, GLASS, lit=False)
    flame(d, 63, 68, 17, FUEL)
    return big


def listening():
    big, d = shapes.canvas()
    # The band over the top, and a cup at each end of it.
    band = [(64 + 42 * math.cos(math.radians(a)), 66 + 42 * math.sin(math.radians(a))) for a in range(180, 361, 6)]
    shapes.pipe(d, band, STEEL, width=11)
    shapes.block(d, (12, 64, 34, 106), STEEL)
    shapes.block(d, (94, 64, 116, 106), STEEL)
    # What comes in: one wave between them.
    wave = [(44 + i, 86 - 15 * math.sin(i / 40 * 2 * math.pi)) for i in range(0, 41, 2)]
    shapes.pipe(d, wave, WAVE, width=7)
    return big


def ball(d, x, y, r):
    """The camera: a steel ball with its round window, looking a little to one side."""
    shapes.disc(d, (x, y), r, STEEL)
    shapes.disc(d, (x - r * 0.16, y + r * 0.2), r * 0.5, GLASS, lit=False)
    s, gx, gy, g = shapes.SCALE, x - r * 0.34, y + r * 0.04, r * 0.14      # a glint on the glass
    d.ellipse([v * s for v in (gx - g, gy - g, gx + g, gy + g)], fill=WAVE)


def camera_switch():
    big, d = shapes.canvas()
    shapes.block(d, (38, 14, 90, 34), (112, 118, 126))
    ball(d, 64, 72, 40)
    return big


def camera_keep():
    big, d = shapes.canvas()
    ball(d, 64, 64, 30)
    for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
        corner = [(64 + sx * 26, 64 + sy * 50), (64 + sx * 50, 64 + sy * 50), (64 + sx * 50, 64 + sy * 26)]
        shapes.pipe(d, corner, WAVE, width=9)
    return big


def camera_free():
    big, d = shapes.canvas()
    ball(d, 64, 40, 30)
    shapes.pipe(d, [(64, 82), (64, 112)], WAVE, width=9)
    shapes.pipe(d, [(46, 97), (64, 114), (82, 97)], WAVE, width=9)
    return big


def camera_pictures():
    big, d = shapes.canvas()
    s = shapes.SCALE
    shapes.block(d, (12, 20, 104, 92), PAPER)
    d.rectangle([v * s for v in (22, 30, 94, 82)], fill=(134, 170, 190))
    d.ellipse([v * s for v in (70, 36, 84, 50)], fill=FUEL)
    d.polygon([(px * s, py * s) for px, py in ((22, 82), (22, 68), (44, 48), (62, 66), (74, 58), (94, 74), (94, 82))], fill=HILL)
    ball(d, 94, 90, 24)
    return big


def jet(d, x, y, size):
    """A small jet seen from above, its nose up."""
    s = shapes.SCALE
    points = [(0, -1.3), (0.22, -0.5), (1.0, 0.35), (1.0, 0.6), (0.26, 0.45), (0.5, 1.05), (-0.5, 1.05), (-0.26, 0.45), (-1.0, 0.6), (-1.0, 0.35), (-0.22, -0.5)]
    scaled = [((x + px * size) * s, (y + py * size) * s) for px, py in points]
    r = shapes.OUTLINE_PX * s
    d.line(scaled + scaled[:2], fill=shapes.OUTLINE, width=2 * r, joint='curve')
    for px, py in scaled:
        d.ellipse((px - r, py - r, px + r, py + r), fill=shapes.OUTLINE)
    d.polygon(scaled, fill=shapes.shade(STEEL, 0))
    d.polygon([scaled[0]] + scaled[6:], fill=shapes.shade(STEEL, -28))


def narrow_link():
    big, d = shapes.canvas()
    shapes.pipe(d, [(36, 88), (92, 40)], WAVE, width=10)
    jet(d, 28, 90, 22)
    jet(d, 100, 36, 22)
    return big


def wide_link():
    big, d = shapes.canvas()
    for radius in (34, 51, 68):
        points = [(64 + radius * math.cos(math.radians(a)), 38 + radius * math.sin(math.radians(a))) for a in range(40, 141, 5)]
        shapes.pipe(d, points, WAVE, width=8)
    jet(d, 64, 36, 24)
    return big


def helmet_display():
    big, d = shapes.canvas()
    s = shapes.SCALE
    shapes.block(d, (44, 88, 84, 118), (112, 118, 126))                   # the mask under the visor
    shapes.disc(d, (64, 58), 48, STEEL)
    shapes.block(d, (20, 44, 108, 84), GLASS)
    d.line([v * s for v in (30, 68, 50, 68)], fill=WAVE, width=6 * s)      # the horizon, broken where the ring is
    d.line([v * s for v in (78, 68, 98, 68)], fill=WAVE, width=6 * s)
    d.ellipse([v * s for v in (54, 54, 74, 74)], outline=WAVE, width=5 * s)
    return big


def dish(d, x, y, size):
    """A radar dish on its foot, opening down to the left."""
    s = shapes.SCALE
    shapes.pipe(d, [(x + size * 0.35, y + size * 0.1), (x + size * 0.75, y + size * 1.25)], STEEL, width=9)
    bowl = [(x + size * math.cos(math.radians(a)), y + size * math.sin(math.radians(a))) for a in range(-55, 126, 6)]
    scaled = [(px * s, py * s) for px, py in bowl]
    r = shapes.OUTLINE_PX * s
    d.line(scaled + scaled[:2], fill=shapes.OUTLINE, width=2 * r, joint='curve')
    for px, py in scaled:
        d.ellipse((px - r, py - r, px + r, py + r), fill=shapes.OUTLINE)
    d.polygon(scaled, fill=shapes.shade(STEEL, 0))
    d.line([scaled[0], scaled[-1]], fill=shapes.shade(STEEL, -40), width=5 * s)


def radar_jam_parts(d):
    dish(d, 84, 36, 26)
    jet(d, 28, 98, 24)
    shapes.pipe(d, [(40, 76), (52, 74), (50, 60), (64, 58), (62, 46), (76, 44)], FUEL, width=8)


def radar_jam():
    big, d = shapes.canvas()
    radar_jam_parts(d)
    return big


def radar_jam_stop():
    big, d = shapes.canvas()
    radar_jam_parts(d)
    shapes.pipe(d, [(30, 40), (92, 94)], STOP, width=13)
    return big


ICONS = {'DumpFuel': dump, 'DumpFuelStop': dump_stop, 'HeatWarning': heat_warning, 'Listening': listening, 'CameraSwitch': camera_switch,
         'CameraKeep': camera_keep, 'CameraFree': camera_free, 'CameraPictures': camera_pictures, 'NarrowLink': narrow_link, 'WideLink': wide_link,
         'HelmetDisplay': helmet_display, 'RadarJam': radar_jam, 'RadarJamStop': radar_jam_stop}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    parser.add_argument('--only', nargs='*', help='only these icons')
    args = parser.parse_args(argv)
    for name, draw in ICONS.items():
        if args.only and name not in args.only:
            continue
        record = RECORD.format(name=name, what=WHAT[name])
        shapes.ship(draw(), art_paths.work('jet-icons'), name, art_paths, record, args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
