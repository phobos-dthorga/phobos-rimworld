"""The hand-pointed beam (PhobosRadio_HandBeam; docs/development/radio-orbit-gear.md, SG8), put together from the owner's picked picture of the
tracking beam's head: one short boom carrying both its antennas' rods, with a foam grip to hold it by, laid at a slant like an item put down.

Nothing is generated. The master of `TrackingBeamHead` is on the `art-masters` branch; its copy in `generated/` is the input here.

    python assets/phobos-radio/compose_hand_beam.py [--out FOLDER]
"""
import argparse
import hashlib
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts" / "art"))
import art_paths  # noqa: E402

MASTER = ROOT / "assets/phobos-radio/generated/tracking-beam-head/tracking-beam-head-1.png"
TARGET = ROOT / "mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/SkyGear/HandBeam.png"
WHITE = (255, 255, 255)

# Measured from the master: the long rods' boom is at x 220, the short rods' at x 803.
LONG_BOOM, SHORT_BOOM = 220, 803
TOP, PLAIN = 96, 375                    # the tip's cap, and the last row before the bare boom under the third long rod
LONG_RODS = (162, 252, 351)
SHORT_ROD = (200, 221)                  # one short rod, with its clip
GRIP = 150


def compose():
    long = Image.open(MASTER).convert("RGB")
    head = long.crop((80, TOP, 361, PLAIN))
    bare = long.crop((80, 385, 361, 445))
    out = Image.new("RGB", (281, head.height + 60 + 40 + GRIP), WHITE)
    out.paste(head, (0, 0))
    out.paste(bare, (0, head.height))
    out.paste(bare, (0, head.height + 40))
    middle = LONG_BOOM - 80
    rod = long.crop((SHORT_BOOM - 68, SHORT_ROD[0], SHORT_BOOM + 68, SHORT_ROD[1]))
    for y in (207, 302, 396):           # one short rod after each long one
        out.paste(rod, (middle - 68, y - TOP - rod.height // 2))
    draw = ImageDraw.Draw(out)
    top, bottom = head.height + 78, out.height - 4
    draw.rounded_rectangle((middle - 24, top, middle + 24, bottom), 14, fill=(20, 20, 21))
    draw.rounded_rectangle((middle - 17, top + 7, middle + 17, bottom - 7), 9, fill=(62, 63, 66))
    draw.rounded_rectangle((middle - 13, top + 10, middle - 3, bottom - 12), 5, fill=(92, 94, 98))
    for y in range(top + 26, bottom - 18, 24):
        draw.line([(middle - 17, y), (middle + 17, y)], fill=(34, 35, 37), width=6)
    # Laid down at a slant, on a square with room round it.
    turned = out.rotate(-40, Image.BICUBIC, expand=True, fillcolor=WHITE)
    side = max(turned.size) + 40
    square = Image.new("RGB", (side, side), WHITE)
    square.paste(turned, ((side - turned.width) // 2, (side - turned.height) // 2))
    return square


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--out", type=Path, help="write the composed picture and its sprite here, changing nothing that ships")
    args = parser.parse_args(argv)
    folder = args.out or ROOT / "assets/phobos-radio/generated/hand-beam"
    folder.mkdir(parents=True, exist_ok=True)
    whole = folder / "hand-beam.png"
    compose().save(whole, optimize=True)
    target = folder / "HandBeam.png" if args.out else TARGET
    subprocess.run([sys.executable, str(ROOT / "scripts/art/export_sprite.py"), str(whole), str(target), "--size", "128", "--aspect", "1:1",
                    "--all-white", "--ai-off"], check=True)
    if args.out:
        return 0
    record = art_paths.record_path(target.with_name("HandBeam.record.md"))
    record.parent.mkdir(parents=True, exist_ok=True)
    sha = hashlib.sha256
    record.write_text(
        "# HandBeam\n\nPut together by script (`assets/phobos-radio/compose_hand_beam.py`) from the owner's picked picture of the tracking "
        "beam's head, whose own record says how it was made (**AI-generated**, gpt-image-2): one boom of it with rods of both its antennas, a "
        "grip drawn by the script, laid at a slant. No picture was bought for it. Exported by `scripts/art/export_sprite.py` at 128 px.\n\n"
        f"- Master: `tracking-beam-head-1`, SHA-256 `{sha(MASTER.read_bytes()).hexdigest()}`\n"
        f"- `HandBeam.png`: SHA-256 `{sha(target.read_bytes()).hexdigest()}` (see its export.json)\n", encoding="utf-8")
    print("wrote", target.relative_to(ROOT).as_posix())
    return 0


if __name__ == "__main__":
    sys.exit(main())
