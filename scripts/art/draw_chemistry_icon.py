"""Draws D'thorga Chemistry's Architect tab icon: a conical flask, its liquid bubbling.

    python scripts/art/draw_chemistry_icon.py

By script, in the game's look (icon_shapes.py): a clear glass flask must read at 24 pixels, so its shapes are few. Every shape is ours.
"""
import hashlib
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

OUT = HERE.parents[1] / 'mods-in-progress' / 'PhobosChemistry' / 'Common' / 'Textures' / 'Phobos' / 'Chemistry' / 'UI' / 'Category.png'
GLASS, LIQUID, SURFACE, LIGHT = (196, 214, 220, 255), (74, 160, 148, 255), (138, 212, 196, 255), (240, 250, 250, 255)
NECK, BODY = (50, 78, 20, 48), ((50, 46), (78, 46), (112, 108), (104, 119), (24, 119), (16, 108))


def flask():
    s = shapes.SCALE
    big, d = shapes.canvas()

    def body(grow, fill):
        points = [(x * s, y * s) for x, y in BODY]
        d.polygon(points, fill=fill)
        if grow:
            d.line(points + points[:2], fill=fill, width=2 * grow, joint='curve')
            for x, y in points:
                d.ellipse((x - grow, y - grow, x + grow, y + grow), fill=fill)

    def neck(grow, fill):
        x0, x1, y0, y1 = (v * s for v in NECK)
        d.rectangle((x0 - grow, y0 - grow, x1 + grow, y1 + grow), fill=fill)

    for grow, fill in ((shapes.OUTLINE_PX * s, shapes.OUTLINE), (0, GLASS)):
        body(grow, fill)
        neck(grow, fill)
    # The liquid fills the flask to a level: the body's own shape, cut off at the top.
    mask = Image.new('L', big.size, 0)
    ImageDraw.Draw(mask).polygon([(x * s, y * s) for x, y in BODY], fill=255)
    mask.paste(0, (0, 0, big.width, 76 * s))
    big.paste(Image.new('RGBA', big.size, LIQUID), (0, 0), mask)
    mask.paste(0, (0, 82 * s, big.width, big.height))
    big.paste(Image.new('RGBA', big.size, SURFACE), (0, 0), mask)
    for x, y, r in ((48, 100, 6), (70, 93, 4.5), (82, 107, 5), (62, 110, 3.5), (60, 62, 4.5), (69, 52, 3)):
        d.ellipse(((x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s), fill=SURFACE if y > 80 else LIGHT)
    # Light down the left of the glass, and the rolled lip.
    d.line([(55 * s, 24 * s), (55 * s, 47 * s), (34 * s, 87 * s)], fill=LIGHT, width=4 * s, joint='curve')
    for grow, fill in ((shapes.OUTLINE_PX * s, shapes.OUTLINE), (0, GLASS)):
        d.rounded_rectangle((44 * s - grow, 12 * s - grow, 84 * s + grow, 19 * s + grow), radius=4 * s + grow, fill=fill)
    return big.resize((shapes.SIZE, shapes.SIZE), Image.LANCZOS)


def main():
    OUT.parent.mkdir(parents=True, exist_ok=True)
    flask().save(OUT, optimize=True)
    art_paths.record_path(OUT.with_name('Category.record.md')).write_text(
        "# Category\n\nDrawn by `scripts/art/draw_chemistry_icon.py`, every shape from that script: no AI and no other picture. D'thorga Chemistry's Architect tab icon.\n\n"
        f'- `{OUT.name}`: SHA-256 `{hashlib.sha256(OUT.read_bytes()).hexdigest()}`\n', encoding='utf-8')
    print('drew', OUT)
    return 0


if __name__ == '__main__':
    sys.exit(main())
