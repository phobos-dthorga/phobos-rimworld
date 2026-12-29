"""What the exporters of our propeller aircraft do alike (the C-27J's first, the AC-130U's second): the pick made ready for the body's export,
the way from the pick's pixels to cells, a part drawn alone on white cut out and laid on, the propeller still and turning, and the preview's
tint. Pillow and numpy, processor only; a master is never changed. The body's own export is export_vehicle.py's, the cut looks are
vehicle_looks.py's; an aircraft's exporter keeps its measurements and its placements (assets/phobos-vehicles/export_*.py).
"""
import json
import math
from pathlib import Path
import sys

import numpy as np
from PIL import Image, ImageChops, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
from export_sprite import ai_background, file_sha256, white_to_alpha  # noqa: E402

HEADROOM = 1.03            # The body is pre-shrunk to this much above its drawn size, so the exporter still only shrinks
SPIN_ALPHA = (0.22, 0.62)  # The turning blur's opacity at the hub and at most toward the tips [A]


def white_mask(rgb):
    r, g, b = rgb.split()
    return ImageChops.multiply(ImageChops.multiply(r.point(lambda v: 255 if v >= 235 else 0), g.point(lambda v: 255 if v >= 235 else 0)),
                               b.point(lambda v: 255 if v >= 235 else 0))


def darken_spinners(pick, spinners, half_width):
    """The body's spinners in black, so the propeller's own black spinner, a little narrower, leaves no grey sliver beside it: every
    non-white pixel of each cone, its shading kept as a dark ramp. spinners: (centre x, tip y, base y) of each, in the pick's pixels."""
    a = np.asarray(pick).astype(np.float32)
    for x, top, base in spinners:
        x0, x1 = int(x - half_width), int(x + half_width) + 1
        block = a[top - 4:base, x0:x1]
        lum = block @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
        inside = lum < 235
        dark = (14 + lum * 0.22)[..., None]
        block[inside] = np.minimum(block[inside], np.repeat(dark, 3, axis=-1)[inside])
    return Image.fromarray(a.clip(0, 255).astype(np.uint8))


def prepare_body(pick_path, picture, path, cells_long, pixels_per_cell):
    """The pick (picture: the same with its spinners darkened) shrunk to just above its drawn size and saved at path, with the background
    AI's mask of the pick shrunk alike and filed under it. Returns how much it was shrunk."""
    box = ImageChops.invert(white_mask(picture)).getbbox()
    prescale = cells_long * pixels_per_cell * HEADROOM / (box[3] - box[1])
    size = (round(picture.width * prescale), round(picture.height * prescale))
    picture.resize(size, Image.LANCZOS).save(path)
    mask = art_paths.find('bgmasks', f'{file_sha256(pick_path)}.png')
    if mask is None:
        raise SystemExit('the background AI has not looked at the pick: run clean_backgrounds.py masks --cpu --also <pick> first')
    target = art_paths.work('bgmasks', f'{file_sha256(path)}.png')
    target.parent.mkdir(parents=True, exist_ok=True)
    Image.open(mask).convert('L').resize(size, Image.LANCZOS).save(target)
    return prescale


def file_parts_map(masks, body_master, made_by):
    """An aircraft's named parts (each a mask on the pick: {name: path}) as the parts map the paint's repair and the fleck check read
    (paint_segments.py's place, under the shrunk body's own hash): every pixel's part by number, 0 for none."""
    size = Image.open(body_master).size
    labels = np.zeros(size[::-1], np.uint8)
    for number, name in enumerate(sorted(masks), 1):
        labels[np.asarray(Image.open(masks[name]).resize(size, Image.NEAREST)) >= 128] = number
    target = art_paths.work('segments', f'{file_sha256(body_master)}.png')
    target.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(labels).save(target)
    target.with_suffix('.json').write_text(json.dumps({'made_by': f'{made_by}, from its named parts', 'parts': sorted(masks)}, indent=2), encoding='utf-8')


class Mapping:
    """The pick's pixels to the body texture's pixels and to cells from its centre (x right, y forward)."""

    def __init__(self, prescale, transform, pixels_per_cell):
        self.total = prescale * transform['scale']
        self.offset, self.canvas = transform['offset'], transform['canvas']
        self.pixels_per_cell = pixels_per_cell

    def pixels(self, x, y):
        return x * self.total + self.offset[0], y * self.total + self.offset[1]

    def cells(self, x, y):
        tx, ty = self.pixels(x, y)
        return round((tx - self.canvas[0] / 2) / self.pixels_per_cell, 3), round(-(ty - self.canvas[1] / 2) / self.pixels_per_cell, 3)


def cut_part(path):
    """A part drawn alone on white, cut out with the background AI's mask, its soft edge taken in a pixel; with its crop's offset."""
    cut = white_to_alpha(Image.open(path).convert('RGB'), background=ai_background(path))
    box = cut.getchannel('A').point(lambda alpha: 255 if alpha >= 128 else 0).getbbox()
    part = cut.crop(box)
    part.putalpha(part.getchannel('A').filter(ImageFilter.MinFilter(3)))
    return part, box


def premultiplied(picture, factor):
    """Scaled with its alpha premultiplied, so no white or dark fringe."""
    size = (max(1, round(picture.width * factor)), max(1, round(picture.height * factor)))
    return picture.convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')


def propeller_cut(path, base_y):
    """A propeller seen edge on from above, cut out of its white ground, with the spinner's own mask: the cone, continued at its taper under
    the blades' roots to its base at base_y."""
    cut = white_to_alpha(Image.open(path).convert('RGB'), background=ai_background(path))
    alpha = np.asarray(cut.getchannel('A')) >= 128
    rows, cols = np.nonzero(alpha)
    left, right, top = cols.min(), cols.max(), rows.min()
    centre = (left + right) / 2
    # The cone's half width on each row down to where the blades begin, then carried on at the same taper to the base.
    widths = {}
    for y in range(top, base_y + 1):
        run = alpha[y]
        c = int(round(centre))
        if not run[c]:
            continue
        a = c
        while a > 0 and run[a - 1]:
            a -= 1
        b = c
        while b < run.size - 1 and run[b + 1]:
            b += 1
        widths[y] = (b - a) / 2
    rows_sorted = sorted(widths)
    # The blades begin where the run on the centre line jumps wider from one row to the next (the cone widens a pixel or so a row).
    blades_from = next((y for y in rows_sorted[1:] if widths[y] - widths.get(y - 1, widths[y]) > 20), base_y)
    before = [y for y in rows_sorted if y < blades_from - 5]
    y0, y1 = before[-30], before[-1]
    slope = (widths[y1] - widths[y0]) / max(1, y1 - y0)
    spinner = np.zeros_like(alpha)
    for y in range(top, base_y + 1):
        half = widths[y] if y <= y1 else widths[y1] + slope * (y - y1)
        spinner[y, max(0, int(centre - half)):int(centre + half) + 1] = True
    spinner &= alpha
    return cut, spinner, {'centre_x': float(centre), 'span_px': int(right - left), 'tip_y': int(top), 'blades_from_y': int(blades_from)}


def propeller_spin(cut, spinner, centre_x):
    """A turning propeller seen edge on: each blade sweeps the width of the disc. At a distance x from the hub a blade spends time in
    proportion to 1 / sqrt(r^2 - x^2) (plain geometry of a point on a turning circle), so the blur is fainter by the hub and densest
    toward the tips; fore and aft it covers the blades' own depth at that distance. The spinner stays crisp on top."""
    a = np.asarray(cut).astype(np.float32)
    alpha = a[..., 3] >= 128
    blades = alpha & ~spinner
    height, width = alpha.shape
    radius = max(centre_x - np.nonzero(blades.any(0))[0].min(), np.nonzero(blades.any(0))[0].max() - centre_x)
    band = np.zeros((height, width), np.float32)
    for x in range(width):
        d = abs(x - centre_x)
        if d > radius:
            continue
        mirror = int(round(2 * centre_x - x))
        rows = np.nonzero(blades[:, x] | (blades[:, mirror] if 0 <= mirror < width else False))[0]
        if rows.size == 0:
            continue
        u = min(d / radius, 0.985)
        density = 1 / math.sqrt(1 - u * u)
        band[rows.min():rows.max() + 1, x] = min(SPIN_ALPHA[1], SPIN_ALPHA[0] * density)
    band = np.asarray(Image.fromarray((band * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6))).astype(np.float32) / 255
    out = np.zeros((height, width, 4), np.uint8)
    out[..., :3] = (18, 18, 20)
    out[..., 3] = (band * 255).astype(np.uint8)
    blur = Image.fromarray(out, 'RGBA')
    crisp = cut.copy()
    crisp.putalpha(Image.fromarray(np.where(spinner, a[..., 3], 0).astype(np.uint8)))
    blur.alpha_composite(crisp)
    return blur


def propeller_picture(picture, centre_x, plane_y, factor, draw, pixels_per_cell):
    """Shrunk to the game's scale and placed on a canvas of draw cells with the hub (centre x, the blade plane) at its centre."""
    side_x, side_y = round(draw[0] * pixels_per_cell), round(draw[1] * pixels_per_cell)
    half_x, half_y = side_x / 2 / factor, side_y / 2 / factor
    box = (round(centre_x - half_x), round(plane_y - half_y), round(centre_x + half_x), round(plane_y + half_y))
    crop = Image.new('RGBA', (box[2] - box[0], box[3] - box[1]), (0, 0, 0, 0))
    crop.alpha_composite(picture.crop((max(0, box[0]), max(0, box[1]), min(picture.width, box[2]), min(picture.height, box[3]))),
                         (max(0, -box[0]), max(0, -box[1])))
    reach = picture.getchannel('A').point(lambda v: 255 if v >= 16 else 0).getbbox()
    if reach[0] < box[0] or reach[1] < box[1] or reach[2] > box[2] or reach[3] > box[3]:
        raise SystemExit(f'the propeller {reach} reaches past its canvas {box}: widen its draw size')
    return crop.convert('RGBa').resize((side_x, side_y), Image.LANCZOS).convert('RGBA')


def tinted(texture, mask, colour):
    """A texture with one paint as the game's pattern shader shows it, for a preview: the paint by the mask's own strength at each pixel
    (paint_check.drawn). Painted or not by halves, a dark paint got a rim of pale dots at every outline that the game never shows."""
    t = np.asarray(texture).astype(np.float32)
    strength = np.asarray(mask.convert('RGB')).astype(np.float32)[..., :1] / 255
    t[..., :3] *= 1 - strength + strength * np.array(colour, np.float32) / 255
    return Image.fromarray(t.clip(0, 255).astype(np.uint8), 'RGBA')
