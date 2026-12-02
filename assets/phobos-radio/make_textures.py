"""Draw the D'thorga Radio Framework's coax feedlines, in pure Python (zlib only), so every image is reproducible from this file: an
atlas and a blueprint atlas for each grade (Radio 0.157.0), and the heavier grades' icons, recoloured from the coax icon the owner
picked. Everything else this script once drew is generated art now, so it can't overwrite it.

    python assets/phobos-radio/make_textures.py
"""
from pathlib import Path
import struct
import zlib

ROOT = Path(__file__).resolve().parents[2]
TEXTURES = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Textures' / 'Phobos' / 'Radio'
CLEAR = (0, 0, 0, 0)
DARK = (0x2A, 0x2B, 0x27, 255)
ACCENT = (0xD6, 0xB2, 0x5E, 255)


def png(width, height, pixels):
    raw = b''.join(b'\0' + bytes(channel for pixel in row for channel in pixel) for row in pixels)

    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data) & 0xFFFFFFFF)

    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


class Canvas:
    def __init__(self, size):
        self.size = size
        self.pixels = [[CLEAR] * size for _ in range(size)]

    def rect(self, x0, y0, x1, y1, colour):
        for y in range(max(y0, 0), min(y1, self.size)):
            for x in range(max(x0, 0), min(x1, self.size)):
                self.pixels[y][x] = colour

    def save(self, relative):
        path = TEXTURES / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(png(self.size, self.size, self.pixels))
        print(f'wrote {path}')


COAX_UP, COAX_RIGHT, COAX_DOWN, COAX_LEFT = 1, 2, 4, 8
# A heavier cable running straight on has no fitting: only its ends, bends and joins do.
STRAIGHT = (COAX_UP | COAX_DOWN, COAX_LEFT | COAX_RIGHT)


def coax_atlas(name, colour, centre):
    """A 4 x 4 linked atlas: tile i has arms for the bits Up=1, Right=2, Down=4, Left=8; column i % 4,
    row i // 4 counted from the bottom (Unity's texture offset origin), so PNG row = 3 - i // 4."""
    c = Canvas(256)
    tile = 64
    for i in range(16):
        ox = (i % 4) * tile
        oy = (3 - i // 4) * tile
        cx, cy = ox + 32, oy + 32
        c.rect(cx - 5, cy - 5, cx + 5, cy + 5, centre)
        if i & COAX_UP: c.rect(cx - 3, oy, cx + 3, cy, colour)
        if i & COAX_DOWN: c.rect(cx - 3, cy, cx + 3, oy + tile, colour)
        if i & COAX_LEFT: c.rect(ox, cy - 3, cx, cy + 3, colour)
        if i & COAX_RIGHT: c.rect(cx, cy - 3, ox + tile, cy + 3, colour)
        if i == 0: c.rect(cx - 7, cy - 7, cx + 7, cy + 7, colour)
    c.save(f'Linked/{name}.png')


def cable_atlas(name, jacket, shine, half, ridged=False, fitting=ACCENT):
    """A heavier grade's atlas (Radio 0.157.0): the same tiles as coax_atlas, with a thicker cable that has a dark edge and a light line
    along its length, and across it the rings of a corrugated hardline. `half` is half the cable's width in pixels of a 64 px cell."""
    c = Canvas(256)
    tile = 64
    edge = tuple(v * 45 // 100 for v in jacket[:3]) + (255,)
    for i in range(16):
        ox = (i % 4) * tile
        oy = (3 - i // 4) * tile
        cx, cy = ox + 32, oy + 32
        arms = []
        if i & COAX_UP: arms.append((True, oy, cy))
        if i & COAX_DOWN: arms.append((True, cy, oy + tile))
        if i & COAX_LEFT: arms.append((False, ox, cx))
        if i & COAX_RIGHT: arms.append((False, cx, ox + tile))
        for upright, start, end in arms:
            for along in range(start, end):
                ring = ridged and (along % 4 == 0)
                for across in range(-half, half):
                    colour = edge if across in (-half, half - 1) or ring else shine if across in (-half // 2, -half // 2 + 1) else jacket
                    x, y = (cx + across, along) if upright else (along, cy + across)
                    c.pixels[y][x] = colour
        if i in STRAIGHT: continue
        size = half + 2 if i else half + 4
        c.rect(cx - size, cy - size, cx + size, cy + size, edge)
        c.rect(cx - size + 1, cy - size + 1, cx + size - 1, cy + size - 1, fitting)
    c.save(f'Linked/{name}.png')


def blueprint_atlas(name, half):
    c = Canvas(256)
    tile = 64
    for i in range(16):
        ox = (i % 4) * tile
        oy = (3 - i // 4) * tile
        cx, cy = ox + 32, oy + 32
        if i & COAX_UP: c.rect(cx - half, oy, cx + half, cy, BLUEPRINT)
        if i & COAX_DOWN: c.rect(cx - half, cy, cx + half, oy + tile, BLUEPRINT)
        if i & COAX_LEFT: c.rect(ox, cy - half, cx, cy + half, BLUEPRINT)
        if i & COAX_RIGHT: c.rect(cx, cy - half, ox + tile, cy + half, BLUEPRINT)
        if i in STRAIGHT: continue
        size = half + 2 if i else half + 4
        c.rect(cx - size, cy - size, cx + size, cy + size, BLUEPRINT_FITTING)
    c.save(f'Linked/{name}.png')


def recoloured_icon(name, dark, light):
    """The coax icon with its black jacket in a grade's own colour: only dark greys move, from `dark` to `light` by how bright they were,
    so the outline, the plug and the copper stay as they were picked."""
    from PIL import Image
    icon = Image.open(TEXTURES / 'UI/CoaxIcon.png').convert('RGBA')
    pixels = icon.load()
    for y in range(icon.height):
        for x in range(icon.width):
            r, g, b, a = pixels[x, y]
            bright = (r + g + b) / 3
            if a == 0 or max(r, g, b) - min(r, g, b) > 24 or not 22 < bright < 112: continue
            # The plug is grey too: it is the upper right corner of the picture.
            if x - y > 20 and x > 72: continue
            share = min((bright - 22) / 60, 1.0)
            pixels[x, y] = tuple(round(d + (l - d) * share) for d, l in zip(dark, light)) + (a,)
    icon.save(TEXTURES / f'UI/{name}.png', optimize=True)
    print(f'wrote {name}')


BLUEPRINT, BLUEPRINT_FITTING = (0x63, 0xA4, 0xE0, 180), (0x8F, 0xBD, 0xE6, 220)
COPPER, COPPER_SHINE = (0xA8, 0x63, 0x38, 255), (0xD9, 0x9A, 0x66, 255)
SILVER, SILVER_SHINE = (0x8C, 0x93, 0x9A, 255), (0xC9, 0xCF, 0xD4, 255)
BLUE, BLUE_SHINE = (0x2F, 0x45, 0x5C, 255), (0x5E, 0x82, 0xA3, 255)


if __name__ == '__main__':
    coax_atlas('Coax_Atlas', DARK, ACCENT)
    coax_atlas('Coax_Blueprint_Atlas', BLUEPRINT, BLUEPRINT_FITTING)
    cable_atlas('CoaxLowLoss_Atlas', BLUE, BLUE_SHINE, 4)
    cable_atlas('CoaxHardline_Atlas', COPPER, COPPER_SHINE, 5, ridged=True)
    cable_atlas('CoaxHeavyHardline_Atlas', SILVER, SILVER_SHINE, 7, ridged=True)
    blueprint_atlas('CoaxLowLoss_Blueprint_Atlas', 4)
    blueprint_atlas('CoaxHardline_Blueprint_Atlas', 5)
    blueprint_atlas('CoaxHeavyHardline_Blueprint_Atlas', 7)
    recoloured_icon('CoaxLowLossIcon', (30, 48, 70), (94, 138, 178))
    recoloured_icon('CoaxHardlineIcon', (116, 62, 32), (222, 148, 92))
    recoloured_icon('CoaxHeavyHardlineIcon', (104, 112, 120), (214, 220, 226))
