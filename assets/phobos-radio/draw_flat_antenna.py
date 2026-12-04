"""The flat satellite antenna for vehicles (PhobosFitting_SatelliteFlat; docs/development/radio-orbit-gear.md, with SG12), drawn by script as the satellite
dome beside it looks: an off-white lid on a grey steel frame, seen from straight above, with an orange mark at its front.

    python assets/phobos-radio/draw_flat_antenna.py [--out FILE]
"""
import argparse
import hashlib
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts" / "art"))
import art_paths  # noqa: E402

TARGET = ROOT / "mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Textures/Phobos/Radio/Fittings/SatelliteFlat.png"
SIZE, FINE = 128, 8                                  # shipped pixels, and how many are drawn for each
OUTLINE, FRAME, FRAME_LIGHT, FRAME_DARK = (38, 38, 38, 255), (143, 141, 136, 255), (170, 168, 162, 255), (118, 116, 112, 255)
LID, LID_LIGHT, LID_DARK = (238, 230, 213, 255), (247, 239, 223, 255), (219, 210, 191, 255)
ORANGE = (231, 130, 78, 255)


def draw():
    big = Image.new("RGBA", (SIZE * FINE, SIZE * FINE))
    pen = ImageDraw.Draw(big)

    def box(inset, radius, fill, bottom=None):
        low = SIZE - (inset if bottom is None else bottom)
        pen.rounded_rectangle([inset * FINE, inset * FINE, low * FINE, low * FINE], radius * FINE, fill=fill)

    # Four feet, bolted to the vehicle.
    for x in (17, 111):
        for y in (17, 111):
            for half, fill in ((13, OUTLINE), (10.5, FRAME), (4.8, OUTLINE), (2.8, FRAME_LIGHT)):
                pen.ellipse([(x - half) * FINE, (y - half) * FINE, (x + half) * FINE, (y + half) * FINE], fill=fill)
    box(13, 21, OUTLINE)
    box(15.5, 18.5, FRAME_DARK)
    box(15.5, 18.5, FRAME, bottom=18)
    box(17.5, 16.5, FRAME_LIGHT, bottom=23)
    box(19.5, 15, FRAME, bottom=22)
    # The lid: a low step up from the frame, its middle raised a little and lit from the upper left, as the dome's is.
    box(26, 11, OUTLINE)
    box(28, 9.5, LID_DARK)
    box(28, 9.5, LID, bottom=31.5)
    box(37, 8, LID_DARK)
    box(37, 8, LID_LIGHT, bottom=39)
    pen.rounded_rectangle([44 * FINE, 43 * FINE, 62 * FINE, 48 * FINE], 2.5 * FINE, fill=(253, 248, 238, 255))
    # The mark that shows its front.
    pen.rectangle([57 * FINE, 16 * FINE, 71 * FINE, 25.5 * FINE], fill=ORANGE)
    return big.resize((SIZE, SIZE), Image.LANCZOS)


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--out", type=Path, help="write the picture here, changing nothing that ships")
    args = parser.parse_args(argv)
    target = args.out or TARGET
    draw().save(target, optimize=True)
    if args.out:
        return 0
    record = art_paths.record_path(target.with_name("SatelliteFlat.record.md"))
    record.parent.mkdir(parents=True, exist_ok=True)
    record.write_text("# SatelliteFlat\n\nDrawn by script (`assets/phobos-radio/draw_flat_antenna.py`), to sit beside the satellite dome's picture. Nothing was generated.\n\n"
                      f"- `SatelliteFlat.png`: SHA-256 `{hashlib.sha256(target.read_bytes()).hexdigest()}`\n", encoding="utf-8", newline="\n")
    print("wrote", target.relative_to(ROOT).as_posix())
    return 0


if __name__ == "__main__":
    sys.exit(main())
