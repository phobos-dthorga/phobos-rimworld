"""Fill a white disc a generator painted where a part was to be "left empty" (30 Nov 2026).

Asked for an empty turntable or mounting ring, the paid generator paints its inside white, and the sprite exporter rightly keeps it:
white the object encloses may be paint. A turning part is drawn over it in game, but where that part is smaller a white ring shows.
This fills the white region round the picture's centre with the colour of the ring that encloses it, a little darker, so it reads as
a plate in shadow.

    python scripts/art/fill_white_disc.py PICTURE.png [PICTURE.png ...]      fill in place
    python scripts/art/fill_white_disc.py --check PICTURE.png                say how much white is at the centre, change nothing

Only the region of near-white, opaque pixels joined to the centre is touched; a picture with no white at its centre is left alone.
"""
import argparse
import sys
from collections import deque

from PIL import Image

WHITE_FLOOR = 225      # every channel at or above this is white
DARKEN = 0.82          # the fill is the ring's colour times this


def white_region(image):
    """The near-white, opaque pixels joined to the centre, and the pixels that border them."""
    width, height = image.size
    pixels = image.load()

    def white(x, y):
        r, g, b, a = pixels[x, y]
        return a > 200 and min(r, g, b) >= WHITE_FLOOR

    start = (width // 2, height // 2)
    if not white(*start):
        return set(), set()
    region, border = {start}, set()
    queue = deque([start])
    while queue:
        x, y = queue.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if not (0 <= nx < width and 0 <= ny < height) or (nx, ny) in region:
                continue
            if white(nx, ny):
                region.add((nx, ny))
                queue.append((nx, ny))
            else:
                border.add((nx, ny))
    return region, border


def fill(path, check=False):
    image = Image.open(path).convert('RGBA')
    region, border = white_region(image)
    share = len(region) / (image.size[0] * image.size[1])
    if not region:
        print(f'{path}: no white at its centre; left alone')
        return 0
    if check:
        print(f'{path}: {len(region)} white pixels at its centre ({share:.1%} of the picture)')
        return len(region)
    pixels = image.load()
    opaque = sorted(pixels[x, y][:3] for x, y in border if pixels[x, y][3] > 200)
    if not opaque:
        print(f'{path}: nothing opaque encloses the white; left alone')
        return 0
    ring = opaque[len(opaque) // 2]
    colour = tuple(int(c * DARKEN) for c in ring) + (255,)
    for x, y in region:
        pixels[x, y] = colour
    image.save(path)
    print(f'{path}: filled {len(region)} pixels ({share:.1%}) with {colour[:3]}')
    return len(region)


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('pictures', nargs='+')
    parser.add_argument('--check', action='store_true', help='report only; change nothing')
    args = parser.parse_args()
    for picture in args.pictures:
        fill(picture, check=args.check)
    return 0


if __name__ == '__main__':
    sys.exit(main())
