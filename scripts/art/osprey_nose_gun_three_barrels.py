"""Take the fourth barrel out of the Osprey's nose gun button.

The bought picture (osprey-nose-gun-button-1.png) drew four barrels where the gun has three, and one paid correction kept
four. The fourth shows only at the right-hand edge, so this clears it and draws the outline round the three that stay.
The original is read, never written.

    python scripts/art/osprey_nose_gun_three_barrels.py
"""
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

FOLDER = Path(__file__).resolve().parents[2] / "assets/phobos-vehicles/generated/osprey-nose-gun-button"
SOURCE = FOLDER / "osprey-nose-gun-button-1.png"
TARGET = FOLDER / "osprey-nose-gun-button-1-three-barrels.png"
SCALE = 4
# A point on each staying barrel's pale rim, and the area the fourth barrel fills, in the picture's own pixels.
RIMS = [(885, 678), (813, 745), (832, 829)]
AREA = [(877, 707), (900, 711), (925, 694), (942, 688), (1000, 688), (1000, 822), (893, 822), (893, 790), (880, 765), (860, 753), (874, 727)]
OUTLINE = 13
INK = (11, 12, 24)


def rim_mask(picture: Image.Image, point: tuple[int, int]) -> Image.Image:
    """The barrel's whole round end: its rim, and the hole inside it."""
    dark = picture.convert("L").point(lambda v: 255 if v < 62 else 0)
    filled = dark.copy()
    ImageDraw.floodfill(filled, point, 128)
    rim = filled.point(lambda v: 255 if v == 128 else 0)
    outside = rim.copy()
    ImageDraw.floodfill(outside, (0, 0), 128)
    return outside.point(lambda v: 0 if v == 128 else 255)


def main() -> None:
    picture = Image.open(SOURCE).convert("RGB")
    ends = Image.new("L", picture.size, 0)
    for point in RIMS:
        mask = rim_mask(picture, point)
        box = mask.getbbox()
        if box is None or box[2] - box[0] > 90 or box[3] - box[1] > 110:
            raise SystemExit(f"the barrel end at {point} was not found cleanly: {box}")
        ends.paste(255, mask=mask)
    big = (picture.width * SCALE, picture.height * SCALE)
    ends_big = ends.resize(big, Image.LANCZOS).point(lambda v: 255 if v > 127 else 0)
    grown = ends_big
    for step in range(72):  # the ends stamped round a circle: an even, round outline
        angle = math.radians(step * 5)
        moved = ImageChops.offset(ends_big, round(OUTLINE * SCALE * math.cos(angle)), round(OUTLINE * SCALE * math.sin(angle)))
        grown = ImageChops.lighter(grown, moved)
    outline = grown.resize(picture.size, Image.LANCZOS)
    area = Image.new("L", big, 0)
    ImageDraw.Draw(area).polygon([(x * SCALE, y * SCALE) for x, y in AREA], fill=255)
    area = area.resize(picture.size, Image.LANCZOS)
    patch = Image.new("RGB", picture.size, (255, 255, 255))
    patch.paste(INK, mask=outline)
    patch.paste(picture, mask=ends)
    picture.paste(patch, mask=area)
    picture.save(TARGET)
    print(TARGET)


if __name__ == "__main__":
    main()
