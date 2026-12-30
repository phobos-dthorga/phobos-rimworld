"""Draws the little pictures a plant's live window is made of: lumps, flames, puffs, bubbles, marks, atoms (docs/development/building-systems.md, BS9).

    python scripts/art/draw_plant_pieces.py [--out FOLDER] [--only NAME]

Each is named as Rules/PlantScene.cs names it (ScenePicture). All but the flames are white and grey, for the game to tint, with their dark outline
drawn in, so a tinted lump keeps its line. Drawn four times over and shrunk. Every shape is ours and drawn by this script; nothing is generated
by AI and no other picture is used. The same seeds give the same pictures, so running it again changes nothing.
"""
import argparse
import hashlib
import math
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

OUT = ROOT / 'mods' / 'PhobosFramework' / 'Mods' / 'Plants' / 'Common' / 'Textures' / 'Phobos' / 'Plants'
S = 4
LINE = (22, 18, 17, 255)


def blank(w, h):
    image = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    return image, ImageDraw.Draw(image)


def shrink(image):
    return image.convert('RGBa').resize((image.width // S, image.height // S), Image.LANCZOS).convert('RGBA')


def from_alpha(alpha, rgb=(255, 255, 255)):
    alpha = np.clip(alpha, 0, 1)
    out = np.zeros((*alpha.shape, 4), np.uint8)
    out[..., :3] = rgb
    out[..., 3] = (alpha * 255).round()
    return Image.fromarray(out, 'RGBA')


def grid(w, h):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    return (x + 0.5) / w, (y + 0.5) / h


def glow_up():
    _, y = grid(8, 128)
    return from_alpha(y ** 1.6)


def glow_round():
    x, y = grid(128, 128)
    return from_alpha(np.clip(1 - np.hypot(x - 0.5, y - 0.5) * 2, 0, 1) ** 1.5)


def lump(seed):
    n = 96
    image, draw = blank(n, n)
    rng = random.Random(seed)
    sides = rng.choice((7, 8, 9))
    turn = rng.random() * 6.28
    points = []
    for i in range(sides):
        at = turn + i * 2 * math.pi / sides + rng.uniform(-0.16, 0.16)
        reach = n * S * rng.uniform(0.37, 0.46)
        points.append((n * S / 2 + math.cos(at) * reach, n * S / 2 + math.sin(at) * reach * 0.92))
    top = (n * S * rng.uniform(0.42, 0.52), n * S * rng.uniform(0.36, 0.46))
    for i, a in enumerate(points):
        b = points[(i + 1) % sides]
        facing = math.atan2((a[1] + b[1]) / 2 - top[1], (a[0] + b[0]) / 2 - top[0])
        # Lit from the upper left, in three flat tones, as the game's own pictures are.
        light = 0.5 + 0.5 * math.cos(facing - math.radians(-125))
        tone = 255 if light > 0.66 else 224 if light > 0.3 else 188
        draw.polygon([top, a, b], fill=(tone, tone, tone, 255))
    draw.line([*points, points[0], points[1]], fill=LINE, width=int(3.4 * S), joint='curve')
    return shrink(image)


def log():
    w, h = 156, 60
    image, draw = blank(w, h)
    draw.rounded_rectangle((3 * S, 8 * S, (w - 3) * S, (h - 8) * S), 20 * S, fill=(210, 210, 210, 255), outline=LINE, width=int(3.2 * S))
    for y, tone in ((20, 178), (31, 236), (42, 168)):
        draw.line((46 * S, y * S, (w - 22) * S, (y + 1) * S), fill=(tone, tone, tone, 255), width=3 * S)
    draw.ellipse((4 * S, 8 * S, 40 * S, (h - 8) * S), fill=(255, 250, 240, 255), outline=LINE, width=int(3 * S))
    draw.ellipse((14 * S, 20 * S, 30 * S, (h - 20) * S), outline=(170, 160, 150, 255), width=2 * S)
    return shrink(image)


def flame(seed):
    w, h = 128, 224
    rng = random.Random(seed)
    lean, waves = rng.uniform(-0.1, 0.1), [rng.uniform(0, 6.28) for _ in range(3)]
    x, y = grid(w, h)
    up = 1 - y
    middle = 0.5 + lean * up + 0.05 * np.sin(up * 7 + waves[0]) * up
    body = np.clip(np.sin(np.clip(up * 0.86 + 0.14, 0, 1) * math.pi), 0, 1) ** 0.8 * (1 - up * 0.35)
    out = np.zeros((h, w, 4), np.float32)
    for wide, tall, colour in ((0.46, 1.0, (235, 74, 14)), (0.33, 0.8, (255, 150, 30)), (0.2, 0.56, (255, 226, 120))):
        here = np.clip(np.sin(np.clip((up / tall) * 0.86 + 0.14, 0, 1) * math.pi), 0, 1) ** 0.8 * (1 - up / tall * 0.35)
        edge = wide * here + 0.016 * np.sin(up * 23 + waves[1]) * (up > 0.1)
        inside = np.clip((edge - np.abs(x - middle)) * w / 5, 0, 1) * (up < tall) * np.clip((tall - up) * 9, 0, 1)
        out[..., :3] = out[..., :3] * (1 - inside[..., None]) + np.array(colour, np.float32) * inside[..., None]
        out[..., 3] = np.maximum(out[..., 3], inside)
    out[..., 3] *= np.clip(up * 14, 0, 1) * (1 - 0.45 * up) * (body > 0.02)
    out[..., 3] *= 255
    out[out[..., 3] < 1, :3] = (235, 74, 14)
    return Image.fromarray(out.round().astype(np.uint8), 'RGBA')


def from_smooth(alpha):
    return np.asarray(from_alpha(alpha).filter(ImageFilter.GaussianBlur(2.5)).getchannel('A')).astype(np.float32) / 255


def puff():
    n = 128
    rng = random.Random(5)
    x, y = grid(n, n)
    clear = np.ones((n, n), np.float32)
    for i in range(11):
        at, far, size = i * 0.571 + rng.uniform(-0.1, 0.1), rng.uniform(0.12, 0.24), rng.uniform(0.18, 0.25)
        clear *= 1 - 0.55 * np.clip(1 - (np.hypot(x - 0.5 - math.cos(at) * far, y - 0.5 - math.sin(at) * far) / size) ** 2, 0, 1)
    return from_alpha(from_smooth(1 - clear) * 0.95)


def bubble():
    n = 48
    image, draw = blank(n, n)
    draw.ellipse((4 * S, 4 * S, (n - 4) * S, (n - 4) * S), fill=(255, 255, 255, 60), outline=(255, 255, 255, 255), width=3 * S)
    draw.ellipse((13 * S, 11 * S, 22 * S, 18 * S), fill=(255, 255, 255, 255))
    return shrink(image)


def mark():
    w, h = 60, 44
    image, draw = blank(w, h)
    points = [(14 * S, 7 * S), (44 * S, 22 * S), (14 * S, 37 * S)]
    draw.line(points, fill=(16, 18, 20, 190), width=15 * S, joint='curve')
    draw.line(points, fill=(255, 255, 255, 255), width=8 * S, joint='curve')
    return shrink(image)


def wheel():
    n = 192
    image, draw = blank(n, n)
    c = n * S / 2
    for i in range(6):
        at = i * math.pi / 3
        blade = [(c + math.cos(at + turn) * c * reach, c + math.sin(at + turn) * c * reach)
                 for reach, turn in ((0.2, -0.3), (0.55, -0.16), (0.95, 0.1), (0.93, 0.42), (0.6, 0.3), (0.22, 0.34))]
        draw.polygon(blade, fill=(255, 255, 255, 255))
    draw.ellipse((c - c * 0.24, c - c * 0.24, c + c * 0.24, c + c * 0.24), fill=(255, 255, 255, 255))
    return shrink(image)


def grain():
    w, h = 44, 44
    image, draw = blank(w, h)
    draw.ellipse((3 * S, 5 * S, (w - 3) * S, (h - 5) * S), fill=(214, 214, 214, 255), outline=LINE, width=int(3 * S))
    draw.ellipse((11 * S, 11 * S, 25 * S, 20 * S), fill=(255, 255, 255, 255))
    return shrink(image)


def frost():
    """A patch of frost on cold metal: six-armed crystals close together, thinning out at the rim so that no edge of the picture shows."""
    n = 256
    image, draw = blank(n, n)
    rng = random.Random(11)
    for _ in range(95):
        # More of them, and larger, towards the middle.
        cx, cy = (0.5 + rng.uniform(-0.42, 0.42) * rng.uniform(0.6, 1) for _ in 'xy')
        near = 1 - max(abs(cx - 0.5), abs(cy - 0.5)) * 2
        reach, start = (7 + 24 * near * rng.uniform(0.5, 1)) * S, rng.uniform(0, math.pi / 3)
        light = int(110 + 130 * min(1, near * 2))
        for arm in range(6):
            way = start + arm * math.pi / 3
            x, y = cx * n * S, cy * n * S
            draw.line((x, y, x + math.cos(way) * reach, y + math.sin(way) * reach), fill=(255, 255, 255, light), width=int(1.6 * S))
            for part in (0.45, 0.7):
                bx, by = x + math.cos(way) * reach * part, y + math.sin(way) * reach * part
                for turn in (-1, 1):
                    draw.line((bx, by, bx + math.cos(way + turn) * reach * 0.3, by + math.sin(way + turn) * reach * 0.3), fill=(255, 255, 255, light * 3 // 4), width=int(1.1 * S))
    x, y = grid(n, n)
    # A round-cornered haze, full over the middle and gone before the edge.
    far = (np.abs(x - 0.5) ** 3 + np.abs(y - 0.5) ** 3) ** (1 / 3) * 2
    haze = np.clip((0.98 - far) / 0.5, 0, 1) ** 1.3 * 0.38
    crystals = np.asarray(shrink(image).getchannel('A')).astype(np.float32) / 255 * np.clip((1 - far) / 0.2, 0, 1)
    return from_alpha(1 - (1 - haze) * (1 - crystals))


def crack():
    w, h = 64, 512
    image, draw = blank(w, h)
    rng = random.Random(3)
    for start, width in ((0.46, 5), (0.6, 3)):
        x, y = start * w * S, rng.uniform(0, 30) * S
        points = [(x, y)]
        while y < (h - 16) * S:
            x = min(max(x + rng.uniform(-15, 15) * S, 8 * S), (w - 8) * S)
            y += rng.uniform(16, 34) * S
            points.append((x, y))
            if rng.random() < 0.35:
                draw.line((x, y, min(max(x + rng.uniform(-22, 22) * S, 3 * S), (w - 3) * S), y + rng.uniform(8, 26) * S), fill=(255, 255, 255, 220), width=2 * S)
        draw.line(points, fill=(255, 255, 255, 255), width=width * S, joint='curve')
    sharp = shrink(image)
    soft = np.asarray(sharp.filter(ImageFilter.GaussianBlur(5)).getchannel('A')).astype(np.float32) / 255
    return from_alpha(np.maximum(np.asarray(sharp.getchannel('A')).astype(np.float32) / 255, soft * 0.8))


def ripple():
    x, y = grid(256, 24)
    crest = 0.5 + 0.2 * np.sin(x * 2 * math.pi * 5) + 0.1 * np.sin(x * 2 * math.pi * 11 + 1)
    return from_alpha(np.clip(1 - np.abs(y - crest) * 5, 0, 1))


def atom():
    n = 64
    image, draw = blank(n, n)
    draw.ellipse((2 * S, 2 * S, (n - 2) * S, (n - 2) * S), fill=(185, 185, 185, 255), outline=LINE, width=int(2.6 * S))
    draw.ellipse((6 * S, 5 * S, (n - 12) * S, (n - 13) * S), fill=(232, 232, 232, 255))
    draw.ellipse((15 * S, 12 * S, 29 * S, 24 * S), fill=(255, 255, 255, 255))
    return shrink(image)


def ring():
    n = 96
    x, y = grid(n, n)
    return from_alpha(np.clip(1 - np.abs(np.hypot(x - 0.5, y - 0.5) - 0.4) * 14, 0, 1) ** 0.8)


def button():
    """The button that opens the window: a bolted porthole with a fire behind its glass."""
    big, d = shapes.canvas()
    s = shapes.SCALE
    shapes.disc(d, (64, 64), 58, (136, 140, 146))
    for i in range(8):
        at = i * math.pi / 4 + math.pi / 8
        x, y = 64 + math.cos(at) * 47, 64 + math.sin(at) * 47
        d.ellipse(((x - 5) * s, (y - 5) * s, (x + 5) * s, (y + 5) * s), fill=shapes.OUTLINE)
        d.ellipse(((x - 2.6) * s, (y - 3) * s, (x + 2.2) * s, (y + 1.8) * s), fill=(196, 200, 204, 255))
    d.ellipse((24 * s, 24 * s, 104 * s, 104 * s), fill=shapes.OUTLINE)
    d.ellipse((29 * s, 29 * s, 99 * s, 99 * s), fill=(44, 24, 20, 255))
    for wide, tall, colour in ((24, 58, (214, 84, 28)), (16, 40, (240, 152, 44)), (8, 22, (255, 222, 130))):
        foot = 92
        d.polygon([((64 + wide * math.sin(t * math.pi) ** 0.8 * (1 - t) ** 0.55 * 1.35 * side) * s, (foot - tall * t) * s)
                   for side, steps in ((1, range(0, 41)), (-1, range(40, -1, -1))) for t in (k / 40 for k in steps)], fill=(*colour, 255))
    d.arc((34 * s, 34 * s, 94 * s, 94 * s), 195, 250, fill=(225, 235, 240, 255), width=4 * s)
    return big.resize((shapes.SIZE, shapes.SIZE), Image.LANCZOS)


def let_out():
    """The button that empties a gas holder: a tank with gas leaving the short vent pipe on its top."""
    big, d = shapes.canvas()
    s = shapes.SCALE
    puffs = ((86, 34, 15, 225), (104, 22, 12, 205), (72, 18, 11, 240))
    for edge in (3, 0):
        for x, y, r, shade in puffs:
            r += edge
            d.ellipse(((x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s), fill=shapes.OUTLINE if edge else (shade, shade + 5, shade + 10, 255))
    d.rectangle((68 * s, 46 * s, 88 * s, 76 * s), fill=shapes.OUTLINE)
    d.rectangle((72 * s, 50 * s, 84 * s, 76 * s), fill=(150, 154, 160, 255))
    d.rounded_rectangle((12 * s, 66 * s, 106 * s, 122 * s), radius=18 * s, fill=shapes.OUTLINE)
    d.rounded_rectangle((17 * s, 71 * s, 101 * s, 117 * s), radius=14 * s, fill=(206, 204, 194, 255))
    d.rounded_rectangle((30 * s, 88 * s, 88 * s, 102 * s), radius=6 * s, fill=shapes.OUTLINE)
    d.rectangle((35 * s, 92 * s, 52 * s, 98 * s), fill=(214, 112, 52, 255))
    return big.resize((shapes.SIZE, shapes.SIZE), Image.LANCZOS)


def empty_out():
    """The button that empties a tank or silo out: a tank with a tap at its foot, a drop falling from it, and flasks stood on the ground beside it."""
    big, d = shapes.canvas()
    s = shapes.SCALE
    body = (206, 204, 194, 255)
    steel = (150, 154, 160, 255)
    # The tank, upright, on the left.
    d.rounded_rectangle((6 * s, 6 * s, 60 * s, 106 * s), radius=15 * s, fill=shapes.OUTLINE)
    d.rounded_rectangle((11 * s, 11 * s, 55 * s, 101 * s), radius=11 * s, fill=body)
    # Its gauge window, as the tanks have, part full.
    d.rounded_rectangle((20 * s, 24 * s, 32 * s, 88 * s), radius=4 * s, fill=shapes.OUTLINE)
    d.rectangle((23 * s, 56 * s, 29 * s, 85 * s), fill=(214, 112, 52, 255))
    # The tap: a short pipe out of its foot, turned down, its red handle on a stem.
    d.rectangle((54 * s, 80 * s, 82 * s, 94 * s), fill=shapes.OUTLINE)
    d.rectangle((54 * s, 84 * s, 78 * s, 90 * s), fill=steel)
    d.rectangle((70 * s, 84 * s, 82 * s, 102 * s), fill=shapes.OUTLINE)
    d.rectangle((73 * s, 88 * s, 79 * s, 99 * s), fill=steel)
    d.rectangle((61 * s, 70 * s, 69 * s, 82 * s), fill=shapes.OUTLINE)
    d.rectangle((63.5 * s, 72 * s, 66.5 * s, 82 * s), fill=steel)
    d.rounded_rectangle((52 * s, 64 * s, 78 * s, 74 * s), radius=4 * s, fill=shapes.OUTLINE)
    d.rounded_rectangle((55 * s, 66.5 * s, 75 * s, 71.5 * s), radius=2 * s, fill=(196, 52, 40, 255))
    # A drop falling from the spout.
    d.polygon([(76 * s, 104 * s), (71 * s, 114 * s), (81 * s, 114 * s)], fill=shapes.OUTLINE)
    d.ellipse((70 * s, 108 * s, 82 * s, 121 * s), fill=shapes.OUTLINE)
    d.polygon([(76 * s, 109 * s), (73.5 * s, 114 * s), (78.5 * s, 114 * s)], fill=(214, 112, 52, 255))
    d.ellipse((73 * s, 111 * s, 79 * s, 118 * s), fill=(214, 112, 52, 255))
    # Flasks stood on the ground to its right: one behind, two in front.
    for left, top in ((100, 70), (88, 88), (106, 88)):
        right = left + 14
        d.rounded_rectangle(((left - 3) * s, (top - 3) * s, (right + 3) * s, 124 * s), radius=4 * s, fill=shapes.OUTLINE)
        d.rounded_rectangle((left * s, top * s, right * s, 121 * s), radius=3 * s, fill=(196, 52, 40, 255))
        d.rectangle(((left + 4) * s, (top - 8) * s, (right - 4) * s, top * s), fill=shapes.OUTLINE)
        d.rectangle((left * s, (top + 10) * s, right * s, (top + 14) * s), fill=(236, 230, 214, 255))
    return big.resize((shapes.SIZE, shapes.SIZE), Image.LANCZOS)


def served():
    """The button for who is served first when a heat main is short: a pipe that splits to three, the first way wide and hot, the others narrow and cool."""
    big, d = shapes.canvas()
    s = shapes.SCALE
    steel, hot, lit = (150, 154, 160), (214, 112, 52), 34
    ways = ((32, 20, 28, 114, hot), (76, 9, 15, 103, steel), (108, 9, 15, 103, steel))
    # Every outline first, then every fill, so the pipes open into one another with no line across a joint.
    for edge in (shapes.OUTLINE_PX, 0):
        def bar(left, top, right, foot, fill):
            d.rectangle(((left - edge) * s, (top - edge) * s, (right + edge) * s - 1, (foot + edge) * s - 1), fill=shapes.OUTLINE if edge else (*fill, 255))
        for y, wide, head, tip, fill in ways:
            bar(46 if edge else 48, y - wide / 2, tip - head + 2, y + wide / 2, fill)
        bar(9, 62, 36, 78, steel)
        bar(32, 22, 48, 112.5, steel)
        for y, wide, head, tip, fill in ways:
            # The outline of a head follows its slopes, so its tip is as thick as its sides.
            half = head * 0.72
            reach = edge * (head * head + half * half) ** 0.5 / half
            up = half * (head + reach + edge) / head
            d.polygon([((tip + reach) * s, y * s), ((tip - head - edge) * s, (y - up) * s), ((tip - head - edge) * s, (y + up) * s)], fill=shapes.OUTLINE if edge else (*fill, 255))
    # Lit along its upper side and its left, as the other buttons' steel is.
    d.rectangle((9 * s, 64 * s, 32 * s - 1, 68 * s - 1), fill=shapes.shade(steel, lit))
    d.rectangle((34 * s, 24 * s, 38 * s - 1, 110 * s - 1), fill=shapes.shade(steel, lit))
    d.rectangle((48 * s, 24 * s, 86 * s - 1, 29 * s - 1), fill=shapes.shade(hot, lit))
    return big.resize((shapes.SIZE, shapes.SIZE), Image.LANCZOS)


PIECES = {
    'GlowUp': glow_up, 'GlowRound': glow_round, 'Lump1': lambda: lump(21), 'Lump2': lambda: lump(34), 'Lump3': lambda: lump(57), 'Lump4': lambda: lump(90), 'Log': log,
    'Flame1': lambda: flame(2), 'Flame2': lambda: flame(8), 'Puff': puff, 'Bubble': bubble, 'Mark': mark, 'Wheel': wheel, 'Grain': grain, 'Frost': frost, 'Crack': crack,
    'Ripple': ripple, 'Atom': atom, 'Ring': ring, 'Button': button, 'LetOut': let_out, 'EmptyOut': empty_out, 'Served': served,
}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--out', type=Path, default=OUT)
    parser.add_argument('--only', choices=PIECES, metavar='NAME', help='draw one of them alone')
    args = parser.parse_args(argv)
    args.out.mkdir(parents=True, exist_ok=True)
    for name, draw in PIECES.items():
        if args.only and args.only != name:
            continue
        path = args.out / f'{name}.png'
        draw().save(path, optimize=True)
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        use = 'The button that opens a plant\'s window.' if name == 'Button' else 'The button that lets the gas out of a holder.' if name == 'LetOut' else 'The button that has a tank or silo emptied out.' if name == 'EmptyOut' else 'The button for who is served first when a heat main is short.' if name == 'Served' else 'One of the little pictures a plant\'s live window is made of, tinted by the game.'
        text = (f'# {name}\n\nDrawn by `scripts/art/draw_plant_pieces.py`, every shape from that script: no AI and no other picture. {use}\n\n'
                f'- `{path.name}`: SHA-256 `{digest}`\n')
        art_paths.record_path(path.with_name(name + '.record.md')).write_text(text, encoding='utf-8')
    print('drew', args.only or f'{len(PIECES)} pictures', 'in', args.out)
    return 0


if __name__ == '__main__':
    sys.exit(main())
