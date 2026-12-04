"""The sky map's button (Phobos/Radio/Satellites/SkyMap; docs/development/radio-hydrogen-line.md, HL17), drawn by script in the map's own colours: a galaxy of two arms seen a little
from the side, gold at its middle and blue at its edge, with a small ring where this planet's star is.

    python assets/phobos-radio/draw_sky_map_icon.py [--out FILE]
"""
import argparse
import hashlib
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts" / "art"))
import art_paths  # noqa: E402

TARGET = ROOT / "mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Satellites/SkyMap.png"
SIZE, FINE = 128, 6                                  # shipped pixels, and how many are drawn for each
OUTLINE = (24, 26, 38, 255)
STOPS = [(0.0, (255, 240, 191)), (0.25, (237, 178, 74)), (0.55, (206, 122, 110)), (0.8, (104, 120, 200)), (1.0, (70, 112, 205))]
MARK = (140, 242, 242, 255)
FLAT, TILT, REACH, TURNS = 0.62, math.radians(-24), 55, 1.25


def colour(part):
    for (a, low), (b, high) in zip(STOPS, STOPS[1:]):
        if part <= b:
            t = (part - a) / (b - a)
            return tuple(round(x + (y - x) * t) for x, y in zip(low, high)) + (255,)
    return STOPS[-1][1] + (255,)


def place(far, angle):
    """Where a point of the flat disc falls on the picture, the disc leaning away and turned a little."""
    x, y = far * math.cos(angle), far * math.sin(angle) * FLAT
    return (SIZE / 2 + x * math.cos(TILT) - y * math.sin(TILT), SIZE / 2 + x * math.sin(TILT) + y * math.cos(TILT))


def draw():
    big = Image.new("RGBA", (SIZE * FINE, SIZE * FINE))
    pen = ImageDraw.Draw(big)

    def dot(at, half, fill):
        pen.ellipse([(at[0] - half) * FINE, (at[1] - half) * FINE, (at[0] + half) * FINE, (at[1] + half) * FINE], fill=fill)

    # Each arm winds out from the middle, thick at first and thin at its end. The outline first, under both.
    steps = 420
    beads = []
    for arm in (0.0, math.pi):
        for i in range(steps + 1):
            part = i / steps
            far = 9 + (REACH - 9) * part ** 0.9
            beads.append((place(far, arm + part * TURNS * math.pi), 8.6 * (1 - part) ** 0.75 + 1.9, part))
    for at, half, _ in beads:
        dot(at, half + 2.8, OUTLINE)
    dot(place(0, 0), 17.8, OUTLINE)
    for at, half, part in sorted(beads, key=lambda bead: -bead[2]):
        dot(at, half, colour(0.2 + 0.8 * part))
    for half, part in ((15, 0.22), (11.5, 0.1), (7.5, 0.0)):
        dot(place(0, 0), half, colour(part))
    # "We are here", on the inner edge of an arm.
    here = place(37, math.pi * 1.62)
    dot(here, 7.6, OUTLINE)
    dot(here, 5.6, MARK)
    dot(here, 2.8, OUTLINE)
    return big.resize((SIZE, SIZE), Image.LANCZOS)


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--out", type=Path, help="write the picture here, changing nothing that ships")
    args = parser.parse_args(argv)
    target = args.out or TARGET
    draw().save(target, optimize=True)
    if args.out:
        return 0
    record = art_paths.record_path(target.with_name("SkyMap.record.md"))
    record.parent.mkdir(parents=True, exist_ok=True)
    record.write_text("# SkyMap\n\nDrawn by script (`assets/phobos-radio/draw_sky_map_icon.py`), in the colours of the sky map itself. Nothing was generated.\n\n"
                      f"- `SkyMap.png`: SHA-256 `{hashlib.sha256(target.read_bytes()).hexdigest()}`\n", encoding="utf-8", newline="\n")
    print("wrote", target.relative_to(ROOT).as_posix())
    return 0


if __name__ == "__main__":
    sys.exit(main())
