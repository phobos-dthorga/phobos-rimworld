"""The pictures of tapes, their wallet, their shelf, the recorder and its camera (Framework 0.468.0, Radio 0.223.0; docs/development/radio-care-mail.md).

Seven pictures were bought for these (requests/tapes-paid.json and tapes-2-paid.json). This script cuts them out and puts them together: the shelf
in steps of fullness, with rows of small coloured spines in its openings; the tape with a mask, so that its label takes its kind's colour; the tape
and the wallet as they stand in a bookcase; and the recorder with its camera. The spines and the standing pictures are drawn here, not generated.

    python assets/phobos-framework/compose_tapes.py [--out FOLDER]
"""
import argparse
import hashlib
import json
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts" / "art"))
import art_paths  # noqa: E402
import export_sprite  # noqa: E402

GENERATED = ROOT / "assets" / "phobos-framework" / "generated"
FRAMEWORK = "mods/PhobosRadioFramework/Common/Textures/Phobos/Framework/Tapes"
RADIO = "mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/Tapes"
CELL = 128

# Where things are in the bought pictures, in their own pixels, measured.
FRONT_BOX = (160, 190, 1376, 832)
OPENINGS_X = ((212, 752), (782, 1336))
OPENINGS_Y = ((290, 392), (417, 519), (544, 646), (671, 773))
SIDE_SLOT = (610, 142, 639, 1198)
# How full each picture shows the shelf, as a share of it: empty, then the six steps of Rules/TapeShelfRule.cs.
FULLNESS = (0.0, 0.07, 0.24, 0.41, 0.59, 0.78, 1.0)

OUTLINE = (9, 8, 9, 255)
# Cases and card inlays, muted: charcoal and cream first, as most tapes are, then the colours of kinds.
SPINES = ((214, 203, 178), (214, 203, 178), (190, 178, 152), (196, 124, 78), (108, 138, 148), (122, 132, 96), (156, 98, 92), (206, 178, 108), (96, 104, 124), (72, 74, 80))


def cut(name, holes=()):
    """A bought picture with its white ground taken away."""
    source = GENERATED / name / f"{name}-1.png"
    return export_sprite.white_to_alpha(Image.open(source), holes=holes, background=export_sprite.ai_background(source))


def shrink(image, size):
    return image.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")


def place(image, width_cells, height_cells, scale, centre, up):
    """A cut picture on a canvas of so many cells: `scale` target pixels for one of its own, its middle at `centre` across, its foot `up` cells over the canvas's bottom."""
    box = image.getchannel("A").getbbox()
    body = image.crop(box)
    body = shrink(body, (round(body.width * scale), round(body.height * scale)))
    canvas = Image.new("RGBA", (round(width_cells * CELL), round(height_cells * CELL)))
    canvas.alpha_composite(body, (round(centre * CELL - body.width / 2), round((height_cells - up) * CELL - body.height)))
    return canvas


def darker(colour, share):
    return tuple(round(c * share) for c in colour[:3]) + (255,)


def spines_front(picture, share, chance):
    """Rows of spines in the openings, filled from the top left as anybody fills a shelf."""
    draw = ImageDraw.Draw(picture)
    places = [(x, y) for y in OPENINGS_Y for x in OPENINGS_X]
    left = share * len(places)
    for (x0, x1), (y0, y1) in places:
        part, left = min(1.0, max(0.0, left)), left - 1
        if part <= 0:
            break
        x, end = x0 + 6, x0 + 6 + (x1 - x0 - 14) * part
        while x < end - 8:
            wide = 18
            colour = chance.choice(SPINES)
            top = y0 + 20 + chance.choice((0, 0, 0, 3))
            # The case, its card and the dark shell at its foot: what can be told of one at four pixels.
            draw.rectangle((x, top, x + wide - 1, y1 - 2), fill=OUTLINE)
            draw.rectangle((x + 3, top + 4, x + wide - 3, y1 - 5), fill=colour + (255,))
            draw.rectangle((x + 3, top + 4, x + wide - 3, top + 12), fill=darker(colour, 1.12 if max(colour) < 220 else 1))
            draw.rectangle((x + 3, y1 - 30, x + wide - 3, y1 - 5), fill=darker(colour, 0.62))
            x += wide
    return picture


def spines_side(picture, share, chance):
    """The same seen past the edge of the top board: the fronts of the tapes, one after another down the slot."""
    x0, y0, x1, y1 = SIDE_SLOT
    draw = ImageDraw.Draw(picture)
    y, end = y0 + 4, y0 + 4 + (y1 - y0 - 8) * share
    while y < end - 8:
        colour = chance.choice(SPINES)
        draw.rectangle((x0, y, x1, y + 17), fill=OUTLINE)
        draw.rectangle((x0 + 4, y + 3, x1 - 1, y + 15), fill=darker(colour, 0.85))
        y += 18
    return picture


def shelf():
    out = {}
    front, side, back = cut("tape-shelf-front"), cut("tape-shelf-side"), cut("tape-shelf-back")
    scale = 1.94 * CELL / (FRONT_BOX[2] - FRONT_BOX[0])
    end = side.getchannel("A").getbbox()
    side_scale = 2.16 * CELL / (end[3] - end[1])
    out["TapeShelf/Shelf0_north"] = place(back, 3, 2, scale, 1.5, 0.44)
    for step, share in enumerate(FULLNESS):
        out[f"TapeShelf/Shelf{step}_south"] = place(spines_front(front.copy(), share, random.Random(1961)), 3, 2, scale, 1.5, 0.44)
        out[f"TapeShelf/Shelf{step}_east"] = place(spines_side(side.copy(), share, random.Random(1961)), 2, 3, side_scale, 1.0, 0.5)
    # Its button, with no bare canvas round it: the fullest one, as that says best what it is for.
    out["TapeShelf/ShelfIcon"] = square(out[f"TapeShelf/Shelf{len(FULLNESS) - 1}_south"], CELL, 0.02)
    return out


def square(image, size, margin=0.04):
    return shrink(export_sprite.pad_to_aspect(export_sprite.crop_to_content(image, margin), 1, 1), (size, size))


def cassette():
    """The tape, its label made plain so that a colour shows true on it, and the mask that says where the label is."""
    picture = cut("cassette")
    pixels = picture.load()
    mask = Image.new("RGB", picture.size)
    marks = mask.load()
    stack, seen = [(512, 250)], {(512, 250)}
    while stack:
        x, y = stack.pop()
        r, g, b, a = pixels[x, y]
        if a < 200 or r < 120:
            continue
        # As light as the paper is, with none of its own cream: the kind's colour is laid over it.
        light = min(255, round((r + g + b) / 3 * 1.14))
        pixels[x, y] = (light, light, light, a)
        marks[x, y] = (255, 0, 0)
        for beside in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if beside not in seen:
                seen.add(beside)
                stack.append(beside)
    box = picture.getchannel("A").getbbox()
    side = round((box[2] - box[0]) * 1.06)
    frame = ((box[0] + box[2] - side) // 2, (box[1] + box[3] - side) // 2)
    frame += (frame[0] + side, frame[1] + side)
    return shrink(picture.crop(frame), (CELL, CELL)), mask.crop(frame).resize((CELL, CELL), Image.LANCZOS)


def standing(top, spine, stripe, height, depth, back):
    """A thing standing in a bookcase, in the layout the game's own spines have (a cell of 256 pixels, the spine 40 wide, its foot at 220): its top
    above, the side towards us below."""
    picture = Image.new("RGBA", (256, 256))
    draw = ImageDraw.Draw(picture)
    x0, x1, foot = 108, 147, 220
    split = foot - height
    draw.rounded_rectangle((x0, split - depth, x1, foot), 5, fill=OUTLINE)
    draw.rectangle((x0 + 4, split - depth + 4, x1 - 4, split - 2), fill=top)
    draw.rectangle((x0 + 4, split + 2, x1 - 4, foot - 5), fill=spine)
    if not back:
        draw.rectangle((x0 + 9, split + 10, x1 - 9, foot - 14), fill=(218, 206, 180, 255))
        draw.rectangle((x0 + 9, split + 10, x1 - 9, split + 10 + max(8, height // 6)), fill=stripe)
    return picture.resize((64, 64), Image.LANCZOS)


def lying_side(top, face, stripe, width, height, thick):
    """The same from its side, for a bookcase that stands along the wall at the left or right."""
    picture = Image.new("RGBA", (256, 256))
    draw = ImageDraw.Draw(picture)
    x1, foot = 182, 196
    x0, split = x1 - width, foot - height
    draw.rounded_rectangle((x0, split - thick, x1, foot), 5, fill=OUTLINE)
    draw.rectangle((x0 + 4, split - thick + 4, x1 - 4, split - 2), fill=top)
    draw.rectangle((x0 + 4, split + 2, x1 - 4, foot - 5), fill=face)
    draw.rectangle((x0 + 12, split + 12, x1 - 14, split + 12 + height // 2), fill=(218, 206, 180, 255))
    draw.rectangle((x0 + 12, split + 12, x1 - 14, split + 12 + height // 8), fill=stripe)
    return picture.resize((64, 64), Image.LANCZOS)


def stands(name, top, spine, stripe, height, depth):
    return {f"{name}_north": standing(top, spine, stripe, height, depth, False), f"{name}_south": standing(top, spine, stripe, height, depth, True),
            f"{name}_east": lying_side(top, spine, stripe, depth + 24, round(height * 0.86), 40)}


def recorder():
    """The recorder on one cell, and the same cell with only the camera on it, clamped over the set's upper edge and looking at whoever speaks."""
    body = cut("recorder")
    box = body.getchannel("A").getbbox()
    side = round((box[2] - box[0]) * 1.05)
    middle = ((box[0] + box[2]) // 2, (box[1] + box[3]) // 2)
    # A little room is left over the set for the camera, so both pictures are the same square.
    top = middle[1] - side // 2 - round(side * 0.05)
    frame = (middle[0] - side // 2, top, middle[0] - side // 2 + side, top + side)
    camera = cut("camera-part")
    camera = camera.crop(camera.getchannel("A").getbbox())
    tall = round(side * 0.30)
    camera = shrink(camera, (round(camera.width * tall / camera.height), tall))
    over = Image.new("RGBA", body.size)
    # Over the handle in the middle, its lens just on the set.
    edge = box[1]
    over.alpha_composite(camera, (round(middle[0] - camera.width / 2), max(0, edge - round(tall * 0.26))))
    size = round(1.5 * CELL)
    return {"Recorder": shrink(body.crop(frame), (size, size)), "RecorderCamera": shrink(over.crop(frame), (size, size))}


def build():
    """Every picture: where it ships, the picture, the bought pictures behind it, and whether it is drawn by script alone."""
    tape, mask = cassette()
    rust, slate, black = (190, 104, 62, 255), (66, 76, 100, 255), (40, 41, 46, 255)
    made = {f"{FRAMEWORK}/Tape": (tape, ("cassette",)), f"{FRAMEWORK}/Tape_m": (mask, ("cassette",)), f"{FRAMEWORK}/TapeWallet": (square(cut("tape-wallet"), CELL), ("tape-wallet",))}
    made |= {f"{FRAMEWORK}/{name}": (picture, ()) for name, picture in {**stands("TapeStanding", (84, 86, 94, 255), black, rust, 88, 22),
                                                                       **stands("WalletStanding", (84, 94, 120, 255), slate, rust, 104, 62)}.items()}
    for name, picture in shelf().items():
        behind = "tape-shelf-back" if name.endswith("north") else "tape-shelf-side" if name.endswith("east") else "tape-shelf-front"
        made[f"{RADIO}/{name}"] = (picture, (behind,))
    made |= {f"{RADIO}/{name}": (picture, (("recorder",) if name == "Recorder" else ("camera-part",))) for name, picture in recorder().items()}
    return made


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def record(target, sources):
    """How a picture was made, beside the other records."""
    if sources:
        made = [json.loads((GENERATED / name / f"{name}-1.json").read_text(encoding="utf-8")) for name in sources]
        how = (f"Made with OpenAI {made[0].get('model') or 'gpt-image-2'} through the OpenAI image API (paid per image): **AI-generated**. Its references were our own approved art, for style "
               "only; no game or other author's art was uploaded or used. Bought on the owner's word of 5 December 2026 (one try of each); **the owner picked it** on the "
               "Companion's Picks page the same day. The requests are `assets/phobos-framework/requests/tapes-paid.json` and `tapes-2-paid.json`. Cut out, and put together with spines drawn by script where it shows "
               "any, by `assets/phobos-framework/compose_tapes.py`.")
    else:
        how = "Drawn by script, `assets/phobos-framework/compose_tapes.py`, with no picture behind it: no AI and no other author's art."
    lines = [f"# {target.stem}", "", how, ""]
    lines += [f"- Master: `{name}-1`, SHA-256 `{digest(GENERATED / name / f'{name}-1.png')}`" for name in sources]
    lines.append(f"- `{target.name}`: SHA-256 `{digest(target)}`")
    path = art_paths.record_path(target.with_suffix(".record.md"))
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--out", help="another folder to draw into, to look at; no records are written there")
    args = parser.parse_args()
    for name, (picture, sources) in build().items():
        target = (Path(args.out) / Path(name).name if args.out else ROOT / name).with_suffix(".png")
        target.parent.mkdir(parents=True, exist_ok=True)
        picture.save(target, optimize=True)
        if not args.out:
            record(target, sources)
        print(f"{name}: {picture.width} x {picture.height}")


if __name__ == "__main__":
    main()
