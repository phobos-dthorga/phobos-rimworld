"""The repeater mast's world pictures with a listening post's antennas (Phobos/Radio/World/RelayMastTall, RelayMastWire and RelayMastTallWire;
docs/development/rtg-carried.md, RC17), composed by script from our own shipped art: the repeater mast's icon, the telescopic HF mast for the tall
antenna, and the long wire's tuner post for the wire's far end. The wire itself is drawn by script. Nothing is generated.

    python assets/phobos-radio/compose_listening_masts.py [--out FOLDER]
"""
import argparse
import hashlib
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts" / "art"))
import art_paths  # noqa: E402

TEXTURES = ROOT / "mods/PhobosRadioFramework/Common/Textures/Phobos/Radio"
MAST, TALL, WIRE = TEXTURES / "World/RelayMast.png", TEXTURES / "Things/HfParts/HfMastTelescopic.png", TEXTURES / "Things/HfLongWire_south.png"
TUNER = (140, 170, 184, 275)                         # the long wire's tuner post in its own picture
SIZE, FINE = 128, 6                                  # shipped pixels, and how many are drawn for each
FOOT = 123                                           # the ground line of every part
DARK, LIGHT = (28, 30, 34, 255), (206, 196, 172, 255)


def part(path, box=None):
    picture = Image.open(path).convert("RGBA")
    picture = picture.crop(box) if box else picture
    return picture.crop(picture.getchannel("A").getbbox())


def stand(big, picture, middle, height):
    """Stands a part on the ground line, its middle at a pixel, this many pixels tall. Returns its top."""
    scale = height * FINE / picture.height
    shown = picture.resize((max(1, round(picture.width * scale)), round(height * FINE)), Image.LANCZOS)
    at = (round(middle * FINE - shown.width / 2), round((FOOT - height) * FINE))
    big.alpha_composite(shown, at)
    return FOOT - height


def sagging(start, end, sag, steps=60):
    for i in range(steps + 1):
        t = i / steps
        yield ((start[0] + (end[0] - start[0]) * t) * FINE, (start[1] + (end[1] - start[1]) * t + sag * 4 * t * (1 - t)) * FINE)


def compose(tall, wire):
    big = Image.new("RGBA", (SIZE * FINE, SIZE * FINE))
    # The tall antenna stands higher than the mast, so the mast is drawn smaller beside it; with the wire alone the mast keeps nearly its own size.
    mast_height = 74 if tall else 104
    mast_at = 68 if tall and wire else 40
    if tall:
        stand(big, part(TALL), 30 if wire else 84, 118)
    top = stand(big, part(MAST), mast_at, mast_height)
    if wire:
        tuner = part(WIRE, TUNER)
        post = 112
        post_top = stand(big, tuner, post, 22)
        line = list(sagging((mast_at, top + mast_height * 0.13), (post, post_top + 3), 3))
        pen = ImageDraw.Draw(big)
        pen.line(line, fill=DARK, width=round(2.4 * FINE), joint="curve")
        pen.line(line, fill=LIGHT, width=round(1.2 * FINE), joint="curve")
    return big.resize((SIZE, SIZE), Image.LANCZOS)


PICTURES = {
    "RelayMastTall": (True, False, "a repeater mast with a listening post's tall antenna beside it"),
    "RelayMastWire": (False, True, "a repeater mast with a listening post's long HF wire strung from its top"),
    "RelayMastTallWire": (True, True, "a repeater mast with both of a listening post's antennas"),
}


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--out", type=Path, help="write the pictures here, changing nothing that ships")
    args = parser.parse_args(argv)
    for name, (tall, wire, what) in PICTURES.items():
        target = (args.out or TEXTURES / "World") / f"{name}.png"
        compose(tall, wire).save(target, optimize=True)
        if args.out:
            continue
        used = [MAST] + ([TALL] if tall else []) + ([WIRE] if wire else [])
        record = art_paths.record_path(target.with_name(f"{name}.record.md"))
        record.parent.mkdir(parents=True, exist_ok=True)
        lines = [f"# {name}", "", f"Composed by script (`assets/phobos-radio/compose_listening_masts.py`, 23 Dec 2026) from our own shipped art: {what}. "
                 "Nothing was generated for it; the parts it is made of have their own records.", ""]
        lines += [f"- Part: `{path.relative_to(ROOT).as_posix()}`, SHA-256 `{sha(path)}`" for path in used]
        lines += [f"- `{name}.png`: SHA-256 `{sha(target)}`", ""]
        record.write_text("\n".join(lines), encoding="utf-8", newline="\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
