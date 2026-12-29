"""Derive the AC-130U Spooky II's four-blade propeller, seen edge on from above, from the C-27J's picked six-blade one
(docs/development/vehicle-ac130u.md, GS34). Free: Pillow and numpy, no generator; the source is never changed.

    python assets/phobos-vehicles/derive_ac130u_propeller.py

The source shows a spinner with one long blade each side and shorter ones above and below them. Four blades with two of them level show
as one long blade each side only, the other two standing on end behind the spinner. So:

  1. the left long blade is cut out between two lines measured on the source, and the shorter blades are dropped;
  2. it is straightened: each column is moved so the blade's middle lies on a nearly straight line (the C-27J's blades sweep back, a
     C-130H's do not), and its two edges are smoothed;
  3. it is mirrored for the right side, given the source's near-black outline, and the source's own spinner is laid back on top.

Writes generated/ac130u-propeller/ac130u-propeller-1.png with its record beside it.
"""
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SOURCE = HERE / 'generated/c27j-propeller/c27j-propeller-4-outlined.png'
OUT = HERE / 'generated/ac130u-propeller'
# Measured on the source, 29 Dec 2026, in its own pixels.
TIP_X, ROOT_X = 196, 1322         # The left long blade, from its tip to the spinner's outline.
UPPER = ((196, 900), (880, 838), (1000, 832), (1100, 834), (1400, 836))   # Above this line are the short upper blades.
LOWER = ((196, 1064), (700, 975), (860, 945), (1000, 936), (1060, 930), (1400, 919))   # Below it are the short lower ones.
PLANE_Y = 878                     # The blades' middle at the spinner.
KEPT_SWEEP = 0.12                 # The share of the source's sweep that is kept, so the blades do not look ruled [A]
SMOOTH = 61                       # Columns the edges are averaged over.
OUTLINE, INK = 6, (10, 10, 12)
SPINNER_LEFT, SPINNER_RIGHT = 1320, 1850
BASE_Y = 942                      # The spinner's flat base, above the source's uneven lower edge.
DARK = 150                        # Darker than this is the object; the ground is white.


def curve(points, xs):
    return np.interp(xs, [p[0] for p in points], [p[1] for p in points])


def averaged(values):
    padded = np.pad(values, SMOOTH // 2, mode='edge')
    return np.convolve(padded, np.ones(SMOOTH) / SMOOTH, mode='valid')


def main():
    source = np.asarray(Image.open(SOURCE).convert('RGB')).astype(np.float32)
    height, width, _ = source.shape
    dark = source.max(axis=2) < DARK
    columns = np.nonzero(dark[:, SPINNER_LEFT + 100:SPINNER_RIGHT - 100].any(axis=1))[0]
    ends = np.nonzero(dark.any(axis=0))[0]
    centre = (ends[0] + ends[-1]) / 2
    xs = np.arange(max(TIP_X, ends[0]), ROOT_X + 40)
    upper, lower = curve(UPPER, xs), curve(LOWER, xs)
    top, bottom = np.zeros(xs.size), np.zeros(xs.size)
    for i, x in enumerate(xs):    # The blade's own edges in each column, inside the two lines.
        rows = np.nonzero(dark[:, min(x, ROOT_X - 12)])[0]
        rows = rows[(rows >= upper[i]) & (rows <= lower[i])]
        top[i], bottom[i] = (rows.min(), rows.max()) if rows.size else (np.nan, np.nan)
    good = ~np.isnan(top)
    xs, top, bottom = xs[good], averaged(top[good]), averaged(bottom[good])
    middle = (top + bottom) / 2
    shift = PLANE_Y - middle + (middle - middle[-1]) * KEPT_SWEEP
    new_top, new_bottom = top + shift, bottom + shift

    blade = np.full_like(source, 255)
    alpha = np.zeros((height, width), np.float32)
    rows = np.arange(height)
    for i, x in enumerate(xs):
        inside = (rows >= new_top[i]) & (rows <= new_bottom[i])
        # Sampled a little inside the source blade, whose own outline and soft edge are left behind.
        span = max(1.0, bottom[i] - top[i])
        place = np.clip((rows[inside] - new_top[i]) / max(1.0, new_bottom[i] - new_top[i]), 0.16, 0.80)
        wanted = top[i] + place * span
        for channel in range(3):
            blade[inside, x, channel] = np.interp(wanted, rows, source[:, min(x, ROOT_X - 12), channel])
        alpha[inside, x] = 255
    mirror = np.clip(np.round(2 * centre - np.arange(width)).astype(int), 0, width - 1)
    right = np.arange(width) > centre
    alpha[:, right], blade[:, right] = alpha[:, mirror][:, right], blade[:, mirror][:, right]

    shape = Image.fromarray(alpha.astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)).point(lambda v: 255 if v >= 128 else 0)
    inner = shape.filter(ImageFilter.MinFilter(2 * OUTLINE + 1)).filter(ImageFilter.GaussianBlur(1))
    picture = Image.new('RGB', (width, height), 'white')
    picture.paste(Image.new('RGB', (width, height), INK), mask=shape.filter(ImageFilter.GaussianBlur(1)))
    picture.paste(Image.fromarray(blade.clip(0, 255).astype(np.uint8)), mask=inner)

    # The spinner: the source's cone, each side carried on down past the short blades along the line the source draws there.
    spinner = np.zeros((height, width), np.uint8)
    halves = {}
    for y in range(columns.min(), 780):
        run = np.nonzero(dark[y])[0]
        halves[y] = (run.max() - run.min()) / 2
    slope = (centre - SPINNER_LEFT - halves[779]) / (BASE_Y - 779)
    for y in range(columns.min(), BASE_Y + 1):
        half = halves[y] if y in halves else halves[779] + slope * (y - 779)
        spinner[y, int(round(centre - half)):int(round(centre + half)) + 1] = 255
    cone = Image.fromarray(spinner)
    picture.paste(Image.new('RGB', (width, height), INK), mask=cone.filter(ImageFilter.GaussianBlur(1)))
    picture.paste(Image.fromarray(source.astype(np.uint8)), mask=cone.filter(ImageFilter.MinFilter(9)).filter(ImageFilter.GaussianBlur(1)))

    OUT.mkdir(parents=True, exist_ok=True)
    target = OUT / 'ac130u-propeller-1.png'
    picture.save(target)
    ends = np.nonzero((np.asarray(picture).max(axis=2) < DARK).any(axis=0))[0]
    record = {'file': target.name, 'sha256': hashlib.sha256(target.read_bytes()).hexdigest(), 'date': '2026-12-29',
              'made_by': 'assets/phobos-vehicles/derive_ac130u_propeller.py (Pillow and numpy; no generator, no cost)',
              'source': {'file': SOURCE.relative_to(ROOT).as_posix(), 'sha256': hashlib.sha256(SOURCE.read_bytes()).hexdigest()},
              'span_px': int(ends[-1] - ends[0]), 'centre_x': float(centre), 'blade_plane_y': PLANE_Y,
              'spinner_px': {'top': int(columns.min()), 'bottom': BASE_Y, 'width_at_base': int(round(2 * half))},
              'steps': __doc__.split('So:')[1].split('Writes')[0].split('\n\n')[1].strip(),
              'ai_disclosure': 'Derived by script from a picture made with generative AI: Google Nano Banana Pro (Gemini 3 Pro Image), through '
                               'fal.ai.'}
    (OUT / 'ac130u-propeller-1.json').write_text(json.dumps(record, indent=2) + '\n', encoding='utf-8', newline='\n')
    print(f'wrote {target.relative_to(ROOT).as_posix()}: {record["span_px"]} px across, spinner {record["spinner_px"]}')


if __name__ == '__main__':
    main()
