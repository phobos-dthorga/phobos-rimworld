"""Draws the stockyard: its floor facing each way, its heaps in five sizes and two grains, the soft shadow under them, and its menu icon.

    python scripts/art/draw_stockyard.py [--out FOLDER] [--look PICTURE.png]

By script, as the earth banks and the leaching tank's heaps are (heavy-lifts.md, HM252): no image service, no model and no other picture. The heaps are in greys, for the game to
tint with the good's own two colours: beside each sheet lies its mask, red where a lump takes the first colour and green where it takes the second, so an ore can be dark rock set
with pale crystals. A heap is a height field: every lump stands on it, is lit by the heap's slope and by its own faces, and hides what lies behind it, back to front. Everything
comes from fixed seeds, so every run draws the same pictures.

The sheets' cells and the bays' places are what HeapPictureRule (C#) prints from: change them together (tests/test_draw_stockyard.py holds the two to each other).
--look also puts a filled yard together, facing north and east, as the game would, to look at with the game closed. It is a drawing, never proof of the game.
"""
import argparse
import hashlib
import math
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))

OUT = ROOT / 'mods' / 'PhobosChemistry' / 'Common' / 'Textures' / 'Phobos' / 'Chemistry' / 'Things' / 'Stockyard'
CELL, S = 96, 3  # Pixels a cell as shipped, and how much larger everything is drawn first.

# ---- The yard, in cells from its upper left corner, facing north: the loading end is its foot ----
WIDE, LONG = 8, 16
KERB = 0.3
BAY = (3.55, 6.7)
# Each bay's middle in cells from the yard's middle: east, north. Turned with the building.
BAYS = ((-1.925, 4.35), (1.925, 4.35), (-1.925, -2.65), (1.925, -2.65))
LOADING = tuple((x, 15) for x in range(8))  # The loading cells' upper left corners.
APRON = 14  # The loading end's first row.

# ---- The heaps' sheets ----
REGION, GAP = (336, 640), 16  # One heap's cell of the sheet, upright: 3.5 by 6 2/3 cells of the map.
SHEET = (1792, 1536)  # Upright: sizes across, grains down. Lying is the same turned about its diagonal.
SIZES = ((0.42, 0.26, 0.55), (0.62, 0.44, 0.85), (0.80, 0.64, 1.15), (0.93, 0.83, 1.4), (1.0, 1.0, 1.6))  # Its width and length as shares of the full heap's, and its height in cells.
FULL = (3.1, 6.1)  # The full heap's foot, in cells.
TILT = 0.34  # How far up the picture a cell of height moves a lump: the game's own slant.
LIGHT = np.array((-0.52, -0.62, 0.59))  # From the upper left, as the painted machines are lit (x right, y down, z up).


class Grain:
    """How a good breaks: its lumps' radius in cells, how uneven they are, how many corners, how far apart, and the share of them in the second colour."""
    def __init__(self, name, radius, spread, corners, step, second, line):
        self.name, self.radius, self.spread, self.corners, self.step, self.second, self.line = name, radius, spread, corners, step, second, line


GRAINS = (Grain('Coarse', 0.235, 0.34, (5, 7), 1.18, 0.30, 0.026), Grain('Fine', 0.125, 0.30, (5, 6), 1.22, 0.26, 0.018))


def smooth_noise(rng, wide, tall, cells, octaves=3):
    """Value noise from -1 to 1: random grids blown up smoothly, each half as strong and twice as fine as the last."""
    total, weight, strength = np.zeros((tall, wide)), 0.0, 1.0
    for octave in range(octaves):
        across, down = max(2, round(cells * 2 ** octave)), max(2, round(cells * 2 ** octave * tall / wide))
        grid = Image.fromarray((rng.random((down, across)) * 255).astype(np.uint8)).resize((wide, tall), Image.BICUBIC)
        total += (np.asarray(grid, dtype=float) / 127.5 - 1) * strength
        weight += strength
        strength *= 0.5
    return total / weight


def softened(field, reach):
    """Each value the mean of those within `reach` of it, across and then down."""
    for axis in (0, 1):
        padded = np.cumsum(np.pad(field, [(reach + 1, reach) if a == axis else (0, 0) for a in (0, 1)], mode='edge'), axis=axis)
        field = (np.take(padded, range(2 * reach + 1, padded.shape[axis]), axis) - np.take(padded, range(padded.shape[axis] - 2 * reach - 1), axis)) / (2 * reach + 1)
    return field


# ---- The heaps ----

def height_field(size, lying, seed):
    """A heap's height in cells over its foot, on a grid of the region at 1x: rubble lies at one slope from its edge, to a ridge that is not sharp."""
    wide, tall = REGION[::-1] if lying else REGION
    share_w, share_l, top = SIZES[size]
    foot = (FULL[0] * share_w, FULL[1] * share_l)
    if lying:
        foot = foot[::-1]
    rng = np.random.default_rng(seed)
    y, x = np.mgrid[0:tall, 0:wide].astype(float)
    # Its foot sits low in the region, so its raised top stays inside it.
    cx, cy = wide / 2, tall / 2 + top * TILT * CELL / 2
    half_w, half_h = foot[0] * CELL / 2, min(foot[1] * CELL, tall - 14 - top * TILT * CELL) / 2
    wobble = 1 + 0.085 * smooth_noise(rng, wide, tall, 5)
    radius = min(half_w, half_h)
    # The distance inside a box with fully rounded ends, which is what tipping along a line leaves.
    dx, dy = np.maximum(np.abs(x - cx) - (half_w - radius), 0), np.maximum(np.abs(y - cy) - (half_h - radius), 0)
    inside = (radius * wobble - np.hypot(dx, dy)) / CELL
    slope = top / (radius / CELL) * 1.15
    height = np.clip(inside, 0, None) * slope
    height = top * (1 - np.exp(-1.9 * height / top)) / (1 - math.exp(-1.9 * 1.15))
    lumps = 1 + 0.16 * smooth_noise(rng, wide, tall, 4, 2)
    return np.where(inside > 0, height * lumps, 0), inside > 0


def lump(draw, mask, x, y, radius, grain, rng, tone, second):
    """One lump at S times the size: its dark edge, a face on each side shaded by which way it looks, and its top."""
    count = rng.randint(*grain.corners)
    turn = rng.uniform(0, math.tau)
    reach = [rng.uniform(0.80, 1.14) for _ in range(count)]
    angles = [turn + math.tau * (i + rng.uniform(-0.2, 0.2)) / count for i in range(count)]

    def ring(grow, dx=0.0, dy=0.0):
        return [(x + dx + math.cos(a) * radius * r * grow, y + dy + math.sin(a) * radius * r * grow * 0.9) for a, r in zip(angles, reach)]

    edge = grain.line * CELL * S
    outer, body = ring(1.0), ring(1 - edge / radius)
    top = ring(rng.uniform(0.46, 0.60), -radius * 0.10, -radius * 0.15)
    draw.polygon(outer, fill=round(34 + 22 * tone))
    mask.polygon(outer, fill=255 if second else 0)
    for i in range(count):
        j = (i + 1) % count
        middle = (angles[i] + (angles[j] - angles[i]) % math.tau / 2)
        facing = -(math.cos(middle) * 0.64 + math.sin(middle) * 0.77)  # 1 towards the light, -1 away from it
        draw.polygon((body[i], body[j], top[j], top[i]), fill=grey(tone * (0.72 + 0.22 * facing)))
    draw.polygon(top, fill=grey(tone))


def grey(tone):
    return max(0, min(255, round(255 * tone)))


def heap(size, grain, lying):
    """One heap: its picture in greys with its alpha, and its mask, each the region's size."""
    name = f'{grain.name}{size}{lying}'
    seed = int(hashlib.sha256(name.encode()).hexdigest()[:8], 16)
    wide, tall = REGION[::-1] if lying else REGION
    height, inside = height_field(size, lying, seed)
    rng = random.Random(seed)
    # How the heap's own slope is lit.
    soft = softened(height, 7)
    down, right = np.gradient(soft * CELL)
    normal = np.stack((-right, -down, np.full_like(soft, 1.0)))
    lit = np.tensordot(LIGHT, normal / np.linalg.norm(normal, axis=0), axes=1)
    broad = smooth_noise(np.random.default_rng(seed + 1), wide, tall, 3, 2)
    tone = np.clip(0.55 + 0.68 * lit + 0.05 * broad, 0.46, 1.14)

    step = grain.radius * grain.step * CELL
    places = []
    y, row = -step, 0
    while y < tall + step:
        x = -step + (step / 2 if row % 2 else 0)
        while x < wide + step:
            px, py = x + rng.uniform(-0.34, 0.34) * step, y + rng.uniform(-0.34, 0.34) * step
            ix, iy = int(px), int(py)
            if 0 <= ix < wide and 0 <= iy < tall and inside[iy, ix]:
                places.append((py, px, height[iy, ix], tone[iy, ix]))
            x += step
        y += step * 0.62  # Closer from back to front: the near face of a heap is seen steeply, and would show gaps.
        row += 1
    places.sort()

    grey_big, mask_big = Image.new('L', (wide * S, tall * S), 40), Image.new('L', (wide * S, tall * S), 0)
    shape = Image.new('L', grey_big.size, 0)
    draw, mask, solid = ImageDraw.Draw(grey_big), ImageDraw.Draw(mask_big), ImageDraw.Draw(shape)
    margin = 3 + grain.line * CELL
    for py, px, up, light in places:
        near_edge = up < 0.16 * SIZES[size][2]
        radius = grain.radius * CELL * (1 + rng.uniform(-grain.spread, grain.spread)) * (0.86 if near_edge else 1.0)
        x = min(max(px, radius * 1.14 + margin), wide - radius * 1.14 - margin)
        y = min(max(py - up * TILT * CELL, radius * 1.14 + margin), tall - radius * 1.14 - margin)
        light *= rng.uniform(0.88, 1.08)
        lump(draw, mask, x * S, y * S, radius * S, grain, rng, light, rng.random() < grain.second)
        r = radius * S * 0.8
        solid.rectangle((x * S - r, y * S, x * S + r, min(py, tall - radius * 1.14 - margin) * S), fill=255)  # What it stands on: no hole through the heap.
        solid.ellipse((x * S - r, y * S - r, x * S + r, y * S + r), fill=255)
    # The heap's outline is a little past its lumps, dark, as the game outlines a thing; a hole between two lumps is dark, not clear.
    edge = max(3, round(0.030 * CELL * S) | 1)
    drawn = ImageChops.lighter(shape, grey_big.point(lambda v: 255 if v != 40 else 0))
    drawn = drawn.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9))
    alpha = drawn.filter(ImageFilter.MaxFilter(edge))
    rim = ImageChops.subtract(alpha, drawn)
    grey_big.paste(34, (0, 0), rim)
    # The foot away from the light is darker: nothing lights it but the sky.
    shade = Image.fromarray((255 * np.clip(0.80 + 0.30 * np.minimum(height / (0.45 * SIZES[size][2]), 1), 0, 1)).astype(np.uint8))
    shade = ImageChops.offset(shade, 0, -round(0.10 * CELL)).filter(ImageFilter.GaussianBlur(6)).resize(grey_big.size, Image.BICUBIC)
    grey_big = ImageChops.multiply(grey_big, shade)
    picture = Image.merge('RGBA', (grey_big, grey_big, grey_big, alpha)).convert('RGBa').resize((wide, tall), Image.LANCZOS).convert('RGBA')
    second = mask_big.resize((wide, tall), Image.LANCZOS)
    return picture, Image.merge('RGB', (ImageChops.invert(second), second, Image.new('L', second.size, 0)))


def region(size, grain, lying):
    """Where a heap lies on its sheet: left and top in pixels."""
    across, down = GAP + size * (REGION[0] + GAP), GAP + grain * (REGION[1] + GAP)
    return (down, across) if lying else (across, down)


def sheet(lying):
    shape = SHEET[::-1] if lying else SHEET
    picture, mask = Image.new('RGBA', shape, (0, 0, 0, 0)), Image.new('RGB', shape, (255, 0, 0))
    for number, grain in enumerate(GRAINS):
        for size in range(len(SIZES)):
            drawn, colours = heap(size, grain, lying)
            picture.paste(drawn, region(size, number, lying))
            mask.paste(colours, region(size, number, lying))
    return picture, mask


def shadow():
    """The soft dark patch a heap lies on, stretched under each: densest under the heap, gone at the picture's edge."""
    side = 256
    y, x = np.mgrid[0:side, 0:side].astype(float)
    out = (np.abs((x - 127.5) / 127.5) ** 2.6 + np.abs((y - 127.5) / 127.5) ** 2.6) ** (1 / 2.6)
    fade = np.clip((1 - out) / 0.30, 0, 1)
    fade = fade * fade * (3 - 2 * fade)
    return Image.merge('RGBA', [Image.new('L', (side, side), v) for v in (18, 16, 14)] + [Image.fromarray((fade * 150).astype(np.uint8))])


# ---- The floor ----

def turned(box, facing):
    """A box of the yard facing north, in cells (left, top, right, foot), where it lies when the yard faces another way."""
    left, top, right, foot = box
    return {'north': (left, top, right, foot), 'south': (WIDE - right, LONG - foot, WIDE - left, LONG - top),
            'east': (LONG - foot, left, LONG - top, right), 'west': (top, WIDE - right, foot, WIDE - left)}[facing]


def kerbs():
    """The walls of the bays, as boxes: both sides, the back, the spine between the two rows and the wall across."""
    middle = WIDE / 2
    return ((0, 0, WIDE, KERB), (0, 0, KERB, APRON), (WIDE - KERB, 0, WIDE, APRON), (middle - KERB / 2, 0, middle + KERB / 2, APRON),
            (0, KERB + BAY[1], WIDE, 2 * KERB + BAY[1]))


def floor(facing):
    across, down = (LONG, WIDE) if facing in ('east', 'west') else (WIDE, LONG)
    wide, tall = across * CELL, down * CELL
    big = (wide * 2, tall * 2)
    k = CELL * 2
    rng = np.random.default_rng(2520)
    pick = random.Random(2521)

    def px(box):
        return [round(v * k) for v in turned(box, facing)]

    # Poured concrete: broad stains, a fine grain, a slab a little lighter or darker than the next.
    level = 0.56 + 0.035 * smooth_noise(rng, *big, 6, 4) + 0.012 * (rng.random((big[1], big[0])) - 0.5)
    slabs = Image.new('L', big, 128)
    lay = ImageDraw.Draw(slabs)
    for column in range(0, WIDE, 2):
        for row in range(0, LONG, 2):
            lay.rectangle(px((column, row, column + 2, row + 2)), fill=128 + pick.randint(-7, 7))
    level += (np.asarray(slabs, dtype=float) - 128) / 255
    # What has been tipped in the bays has worn into the floor.
    dirt = Image.new('L', big, 0)
    mark = ImageDraw.Draw(dirt)
    for x, north in BAYS:
        cx, cy = WIDE / 2 + x, LONG / 2 - north
        box = px((cx - BAY[0] / 2 + 0.25, cy - BAY[1] / 2 + 0.25, cx + BAY[0] / 2 - 0.25, cy + BAY[1] / 2 - 0.25))
        mark.rounded_rectangle(box, radius=k, fill=190)
    for wheel in (2.55, 3.25, 4.75, 5.45):  # The ruts of what comes to the loading end.
        mark.rectangle(px((wheel - 0.11, APRON + 0.2, wheel + 0.11, LONG)), fill=110)
    worn = np.asarray(dirt.filter(ImageFilter.GaussianBlur(k * 0.35)), dtype=float) / 255
    worn *= np.clip(0.72 + 0.6 * smooth_noise(rng, *big, 9, 4), 0, 1)
    concrete = np.stack([level * v for v in (252, 247, 236)], axis=-1)
    earth = np.stack([level * v for v in (176, 158, 134)], axis=-1)
    picture = Image.fromarray(np.clip(concrete * (1 - worn[..., None]) + earth * worn[..., None], 0, 255).astype(np.uint8))
    draw = ImageDraw.Draw(picture)
    # The joints between slabs.
    for column in range(2, WIDE, 2):
        left, top, right, foot = px((column - 0.012, 0, column + 0.012, LONG))
        draw.rectangle((left, top, right, foot), fill=(92, 88, 80))
    for row in range(2, LONG, 2):
        left, top, right, foot = px((0, row - 0.012, WIDE, row + 0.012))
        draw.rectangle((left, top, right, foot), fill=(92, 88, 80))
    # Cracks: a few short walks.
    for _ in range(9):
        x, y = pick.uniform(0.6, across - 0.6), pick.uniform(0.6, down - 0.6)
        way = pick.uniform(0, math.tau)
        walk = [(x * k, y * k)]
        for _ in range(pick.randint(4, 8)):
            way += pick.uniform(-0.8, 0.8)
            x, y = x + math.cos(way) * 0.13, y + math.sin(way) * 0.13
            walk.append((x * k, y * k))
        draw.line(walk, fill=(98, 93, 85), width=3)
    # Crumbs of old loads.
    for _ in range(420):
        x, y, r = pick.uniform(0.1, across - 0.1) * k, pick.uniform(0.1, down - 0.1) * k, pick.uniform(1.5, 4.2)
        shade = pick.choice(((86, 78, 68), (104, 96, 84), (164, 158, 146)))
        draw.ellipse((x - r, y - r * 0.8, x + r, y + r * 0.8), fill=shade)
    # The loading end: a drain across it, and the two cells marked in worn yellow paint.
    drain = px((KERB, APRON + 0.10, WIDE - KERB, APRON + 0.28))
    draw.rectangle(drain, fill=(58, 58, 60), outline=(40, 40, 42), width=3)
    along = drain[2] - drain[0] > drain[3] - drain[1]
    for at in range(drain[0] + 12, drain[2] - 6, 14) if along else range(drain[1] + 12, drain[3] - 6, 14):
        bar = (at, drain[1] + 6, at + 5, drain[3] - 6) if along else (drain[0] + 6, at, drain[2] - 6, at + 5)
        draw.rectangle(bar, fill=(128, 128, 130))
    paint = Image.new('L', big, 0)
    brush = ImageDraw.Draw(paint)
    for x, y in LOADING:
        left, top, right, foot = px((x + 0.05, y + 0.05, x + 0.95, y + 0.95))
        arm, line = round(0.27 * k), round(0.075 * k)
        for ex, ey, sx, sy in ((left, top, 1, 1), (right, top, -1, 1), (left, foot, 1, -1), (right, foot, -1, -1)):
            for ax, ay in ((ex + sx * arm, ey + sy * line), (ex + sx * line, ey + sy * arm)):
                brush.rectangle((min(ex, ax), min(ey, ay), max(ex, ax), max(ey, ay)), fill=235)
    wear = np.clip(0.80 + 0.55 * smooth_noise(rng, *big, 40, 2), 0.15, 1)
    paint = Image.fromarray((np.asarray(paint, dtype=float) * wear).astype(np.uint8))
    picture.paste((206, 164, 62), (0, 0), paint)

    # The kerbs' shade on the floor, down and to the right of them, then the kerbs.
    cast = Image.new('L', big, 0)
    fall = ImageDraw.Draw(cast)
    for box in kerbs():
        left, top, right, foot = px(box)
        fall.rectangle((left + round(0.10 * k), top + round(0.13 * k), right + round(0.10 * k), foot + round(0.13 * k)), fill=120)
    picture.paste((26, 24, 22), (0, 0), cast.filter(ImageFilter.GaussianBlur(k * 0.045)))
    draw = ImageDraw.Draw(picture)
    line = round(0.028 * k)
    boxes = [px(box) for box in kerbs()]
    for left, top, right, foot in boxes:
        draw.rectangle((left, top, right, foot), fill=(46, 44, 42))
    for left, top, right, foot in boxes:
        draw.rectangle((left + line, top + line, right - line, foot - line), fill=(150, 147, 139))
    face = round(0.085 * k)
    for left, top, right, foot in boxes:  # A lit edge above and left, the front seen a little below, and a joint each cell and a half.
        if right - left > foot - top:
            draw.rectangle((left + line, top + line, right - line, top + line * 2), fill=(188, 185, 175))
            draw.rectangle((left + line, foot - line - face, right - line, foot - line), fill=(112, 109, 103))
            for at in range(left + round(1.5 * k), right - k // 2, round(1.5 * k)):
                draw.rectangle((at, top + line, at + 3, foot - line), fill=(84, 81, 76))
        else:
            draw.rectangle((left + line, top + line, left + line * 2, foot - line), fill=(180, 177, 168))
            draw.rectangle((right - line * 2, top + line, right - line, foot - line), fill=(122, 119, 112))
            for at in range(top + round(1.5 * k), foot - k // 2, round(1.5 * k)):
                draw.rectangle((left + line, at, right - line, at + 3), fill=(84, 81, 76))
    # Where two kerbs meet, the top is one: no line of either crosses the other.
    for i, one in enumerate(boxes):
        for other in boxes[i + 1:]:
            left, top, right, foot = max(one[0], other[0]), max(one[1], other[1]), min(one[2], other[2]), min(one[3], other[3])
            if right > left and foot > top:
                draw.rectangle((left + line, top + line * 2, right - line, foot - line - face), fill=(150, 147, 139))
    draw.rectangle((0, 0, big[0] - 1, big[1] - 1), outline=(46, 44, 42), width=line)
    return picture.resize((wide, tall), Image.LANCZOS)


# ---- Put together, for the icon and to look at ----

# (first colour, second colour, grain) of what a yard may hold. For the pictures here only: the game takes them from its Defs.
LOOKS = {'sandstone': ((126, 104, 94), (112, 92, 83), 0), 'brown coal': ((112, 76, 54), (80, 54, 40), 1), 'briquettes': ((92, 88, 86), (64, 62, 62), 1),
         'borate ore': ((112, 104, 96), (226, 190, 124), 1), 'marble': ((132, 135, 132), (118, 121, 118), 0), 'granite': ((105, 95, 97), (92, 84, 86), 0)}


def tinted(picture, mask, first, second):
    """As the game's CutoutComplex shader colours it."""
    grey_part, share = np.asarray(picture, dtype=float), np.asarray(mask, dtype=float) / 255
    colour = share[..., :1] * np.array(first) + share[..., 1:2] * np.array(second)
    return Image.fromarray(np.concatenate((grey_part[..., :3] * colour / 255, grey_part[..., 3:]), axis=-1).astype(np.uint8))


def yard(facing, sheets, goods):
    """A yard facing a way with (good, size from 1 to 5) in its bays, as the game prints it."""
    lying = facing in ('east', 'west')
    picture, mask = sheets[lying]
    whole = floor(facing).convert('RGBA')
    wide, tall = REGION[::-1] if lying else REGION
    for (x, north), (good, size) in zip(BAYS, goods):
        if not size:
            continue
        x, north = {'north': (x, north), 'east': (north, -x), 'south': (-x, -north), 'west': (-north, x)}[facing]
        cx, cy = whole.width / 2 + x * CELL, whole.height / 2 - north * CELL
        share_w, share_l, _ = SIZES[size - 1]
        foot = (FULL[0] * share_w + 0.5, FULL[1] * share_l + 0.5)
        dark = shadow().resize([round(v * CELL) for v in (foot[::-1] if lying else foot)], Image.LANCZOS)
        whole.alpha_composite(dark, (max(0, round(cx - dark.width / 2 + 0.10 * CELL)), max(0, round(cy - dark.height / 2 + 0.22 * CELL))))
        first, second, grain = LOOKS[good]
        left, top = region(size - 1, grain, lying)
        box = (left, top, left + wide, top + tall)
        whole.alpha_composite(tinted(picture.crop(box), mask.crop(box), first, second), (round(cx - wide / 2), round(cy - tall / 2)))
    return whole


def main(argv=None):
    asked = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    asked.add_argument('--out', type=Path, default=OUT)
    asked.add_argument('--look', type=Path, help='also put a filled yard together here')
    given = asked.parse_args(argv)
    import art_paths
    given.out.mkdir(parents=True, exist_ok=True)
    sheets = {lying: sheet(lying) for lying in (False, True)}
    full = yard('north', sheets, (('sandstone', 5), ('brown coal', 4), ('borate ore', 3), ('briquettes', 4)))
    icon = Image.new('RGBA', (256, 256), (0, 0, 0, 0))
    icon.paste(full.resize((124, 248), Image.LANCZOS), (66, 4))
    drawn = [(f'Stockyard_{facing}', floor(facing), f'The stockyard\'s floor facing {facing}: four bays between kerbs, and its loading end.') for facing in ('north', 'east', 'south', 'west')]
    for lying, name in ((False, 'Upright'), (True, 'Lying')):
        way = 'east or west' if lying else 'north or south'
        drawn.append((f'StockyardHeaps_{name}', sheets[lying][0], f'The heaps of a yard facing {way}: two grains in five sizes, in greys, for the game to tint.'))
        drawn.append((f'StockyardHeaps_{name}_m', sheets[lying][1], f'Which of its good\'s two colours each lump of StockyardHeaps_{name} takes.'))
    drawn.append(('StockyardShadow', shadow(), 'The soft shadow under a heap, stretched to each.'))
    drawn.append(('Stockyard_MenuIcon', icon, 'The stockyard in the build menu: put together from the pictures beside it.'))
    for name, picture, what in drawn:
        path = given.out / (name + '.png')
        picture.save(path, optimize=True)
        art_paths.record_path(path.with_name(name + '.record.md')).write_text(
            f'# {name}\n\nDrawn by script, `scripts/art/draw_stockyard.py`, every shape from that script: no AI and no other picture. {what}\n\n'
            f'- `{path.name}`: SHA-256 `{hashlib.sha256(path.read_bytes()).hexdigest()}`\n', encoding='utf-8', newline='\n')
        print('drew', path)
    if given.look:
        look = Image.new('RGB', (2 * WIDE * CELL + LONG * CELL + 4 * 64, LONG * CELL + 128), (92, 84, 62))
        half = yard('north', sheets, (('marble', 1), ('granite', 2), ('briquettes', 5), ('sandstone', 3)))
        lying = yard('east', sheets, (('borate ore', 5), ('brown coal', 5), ('granite', 4), ('briquettes', 2)))
        for picture, at in ((full, (64, 64)), (half, (128 + WIDE * CELL, 64)), (lying, (192 + 2 * WIDE * CELL, 64))):
            look.paste(picture, at, picture)
        given.look.parent.mkdir(parents=True, exist_ok=True)
        look.save(given.look)
        print('drew', given.look)
    return 0


if __name__ == '__main__':
    sys.exit(main())
