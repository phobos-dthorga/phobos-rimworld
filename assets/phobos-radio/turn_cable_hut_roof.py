"""Turns the vent's slats and the hatch's lid on the cable hut's back and side pictures (Radio 0.559.3; docs/development/world-lines.md, WL29).

    python assets/phobos-radio/turn_cable_hut_roof.py

The owner's note on both picks, 27 Dec 2026: "The vent and manhole are incorrect with the rest of the other images". The painter moved the
two parts with the roof and drew them facing as on the front. This turns what lies inside each one's frame about its own middle: half way
round on the back, a quarter clockwise on the side. The frames, their thickness and their shadows stay, as the eye looks from the same
side. Nothing is painted anew. Each result is a new try, "1-turned", beside the original, which is never changed; ship_picks.py ships it.

The fourth side, "1-west", is made from the side picture as well: mirrored, as the game would do by itself, and then with the vent and the
hatch changed over, since a mirror leaves the vent at the back of the roof where a hut turned that way has it at the front.
"""
from hashlib import sha256
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageOps

GENERATED = Path(__file__).resolve().parent / 'generated'
# Per picture: degrees anticlockwise, the vent's opening (left, top, right, bottom), and the lid inside its ring, in pixels of the original.
HUTS = {
    'cable-hut-back': (180, (536, 249, 797, 518), (218, 287, 421, 489)),
    'cable-hut-side': (-90, (392, 146, 633, 369), (407, 462, 616, 661)),
}

# The strip of the side picture's roof that holds the vent and its shadow, and the one under it that holds the hatch and its.
VENT_STRIP, HATCH_STRIP = (330, 107, 700, 427), (330, 433, 700, 716)


def turned(picture: Image.Image, box: tuple, degrees: int, round_lid: bool) -> None:
    size = (box[2] - box[0], box[3] - box[1])
    part = picture.crop(box).rotate(degrees, expand=True).resize(size, Image.Resampling.LANCZOS)
    mask = Image.new('L', size, 255)
    if round_lid:
        mask.paste(0, (0, 0, *size))
        ImageDraw.Draw(mask).ellipse((2, 2, size[0] - 3, size[1] - 3), fill=255)
        mask = mask.filter(ImageFilter.GaussianBlur(1))
    picture.paste(part, box[:2], mask)


def west(side: Image.Image) -> Image.Image:
    """The hut turned the other way: the side picture mirrored, its hatch at the back of the roof and its vent at the front."""
    out = ImageOps.mirror(side)
    top, bottom = VENT_STRIP[1], HATCH_STRIP[3]
    vent_top = bottom - (VENT_STRIP[3] - VENT_STRIP[1])
    moved = {}
    # The bare roof between the two strips first, so that no old edge shows.
    for strip, to in ((HATCH_STRIP, top), (VENT_STRIP, vent_top)):
        left = side.width - strip[2]
        part = ImageOps.mirror(side.crop(strip))
        mask = Image.new('L', part.size, 0)
        ImageDraw.Draw(mask).rectangle((4, 0, part.width - 5, part.height), fill=255)
        moved[strip] = (part, (left, to), mask.filter(ImageFilter.GaussianBlur(2)))
    bare = out.getpixel((side.width - 345, 430))
    ImageDraw.Draw(out).rectangle((side.width - 696, top, side.width - 334, bottom), fill=bare)
    for part, place, mask in moved.values():
        out.paste(part, place, mask)

    def follow(box: tuple, strip: tuple, to: int) -> tuple:
        return side.width - box[2], box[1] - strip[1] + to, side.width - box[0], box[3] - strip[1] + to
    _, vent, lid = HUTS['cable-hut-side']
    turned(out, follow(vent, VENT_STRIP, vent_top), 90, round_lid=False)
    turned(out, follow(lid, HATCH_STRIP, top), 90, round_lid=True)
    return out


def save(picture: Image.Image, source: Path, tried: str, how: str) -> None:
    out = source.with_name(f'{source.stem}-{tried}.png')
    picture.save(out)
    record = json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
    record.update(file=out.name, edited_from=source.name, edited_from_sha256=record['sha256'], sha256=sha256(out.read_bytes()).hexdigest(),
                  edited_by=f'assets/phobos-radio/turn_cable_hut_roof.py: {how}')
    out.with_suffix('.json').write_text(json.dumps(record, ensure_ascii=False, indent=2) + '\n', encoding='utf-8', newline='\n')
    print('wrote', out.name)


def main() -> None:
    for name, (degrees, vent, lid) in HUTS.items():
        source = GENERATED / name / f'{name}-1.png'
        original = Image.open(source).convert('RGB')
        picture = original.copy()
        turned(picture, vent, degrees, round_lid=False)
        turned(picture, lid, degrees, round_lid=True)
        save(picture, source, 'turned', "the vent's slats and the hatch's lid turned with the hut")
        if name == 'cable-hut-side':
            save(west(original), source, 'west', 'mirrored, with the vent and the hatch changed over and turned')


if __name__ == '__main__':
    main()
