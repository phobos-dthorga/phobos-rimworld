"""Cut the coast station's weather radar overlay (LR66) from the paid edit of the station's master.

    python assets/phobos-radio/cut_coast_radome.py [--preview OUT.png]

export_overlay.py keeps only what an edit changed, and the radome's white panels match the base master's white background, so the difference
alone lost half the dome. So the radar is taken whole from the edit, inside its own box, cut by its dark outline (scripts/art/painted_cutaway.py, 1 Jan 2027,
with the lattice's gaps named; before that by brightness and the background AI, which left white in the gaps and a pale rim) and no wider than that first cut,
which had no stray wires; the dome's disc is kept opaque, and loose specks dropped; it is then framed and scaled exactly as export_sprite framed the station, so it shares
the station's drawSize and drawOffset. The edit redrew the mast and its wires a hair apart, which is why nothing outside the box is kept.
"""
import argparse
import datetime as _dt
import hashlib
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import art_paths  # noqa: E402
import export_overlay as eo  # noqa: E402
import export_sprite  # noqa: E402
import painted_cutaway  # noqa: E402

BASE = ROOT / 'assets/phobos-radio/generated/coast-station/coast-station-1.png'
EDIT = ROOT / 'assets/phobos-radio/generated/coast-station-radome/coast-station-radome-1.png'
TARGET = ROOT / 'mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/CoastStationRadome.png'
STATION = ROOT / 'mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/CoastStation.png'
# Measured in the edit's master pixels: the dome's circle (from its outline) and the radar's box (tower, footing and cable).
CENTRE, RADIUS, BOX = (700, 1436), 76, (588, 1336, 789, 1915)
SPECK = 400
# The white between the lattice's bars, in the edit's master pixels, too small to be told for gaps; all found by eye, 1 Jan 2027.
GAPS = [(721, 1570), (672, 1570), (667, 1580), (733, 1582), (667, 1626), (737, 1626), (730, 1638), (670, 1639), (685, 1675),
        (707, 1674), (674, 1682), (716, 1683), (737, 1696), (694, 1702), (694, 1708), (708, 1725), (661, 1771), (720, 1771)]
CLOSING, GROWN, CRUMB = 14, 2, 200  # How the first cut's shape is smoothed (radius), how far past it the new one may reach, and the least piece kept, in the sprite's pixels.


def _sprite(edit_cut, base_frame):
    """The radar out of one cut of the edit, framed and scaled as the station."""
    part = Image.new('RGBA', edit_cut.size, (0, 0, 0, 0))
    part.paste(edit_cut, (0, 0), edit_cut)
    disc = Image.new('L', edit_cut.size, 0)
    ImageDraw.Draw(disc).ellipse((CENTRE[0] - RADIUS, CENTRE[1] - RADIUS, CENTRE[0] + RADIUS, CENTRE[1] + RADIUS), fill=255)
    part.paste(Image.open(EDIT).convert('RGBA'), (0, 0), disc)
    box = Image.new('L', edit_cut.size, 0)
    ImageDraw.Draw(box).rectangle(BOX, fill=255)
    part.putalpha(ImageChops.multiply(part.getchannel('A'), box))
    keep = eo.drop_specks(part.getchannel('A').point(lambda value: 255 if value > 24 else 0), SPECK)
    part.putalpha(ImageChops.multiply(part.getchannel('A'), keep))
    left, top, width, height = eo.overlay_canvas(part, base_frame)
    if (left, top, width, height) != tuple(base_frame):
        raise SystemExit(f'the radar reaches past the station\'s frame {base_frame}: {left, top, width, height}')
    scale = 1024 / base_frame[2]
    pixels = tuple(-(-round(side * scale) // 4) * 4 for side in (width, height))
    canvas = Image.new('RGBA', (width, height), (0, 0, 0, 0))
    canvas.paste(part, (-left, -top), part)
    return canvas.convert('RGBa').resize(pixels, Image.LANCZOS).convert('RGBA')


def cut(target=TARGET):
    base_cut = export_sprite.white_to_alpha(Image.open(BASE), background=export_sprite.ai_background(BASE))
    _, base_frame = eo.frame(base_cut, 1, 2)
    first = _sprite(export_sprite.white_to_alpha(Image.open(EDIT), background=export_sprite.ai_background(EDIT)), base_frame)
    sprite = np.asarray(_sprite(painted_cutaway.cut(Image.open(EDIT), 'outlined', GAPS, spaces=False)[0], base_frame)).copy()
    down, across = np.mgrid[-CLOSING:CLOSING + 1, -CLOSING:CLOSING + 1]
    shape = np.pad(np.asarray(first)[..., 3] >= 128, 40)
    shape = ndimage.binary_closing(ndimage.binary_opening(shape, np.ones((3, 3))), down ** 2 + across ** 2 <= CLOSING ** 2)[40:-40, 40:-40]
    sprite[~ndimage.binary_dilation(shape, iterations=GROWN)] = 0
    pieces, _ = ndimage.label(sprite[..., 3] > 60)
    sprite[(pieces > 0) & (np.bincount(pieces.ravel()) < CRUMB)[pieces]] = 0
    sprite = Image.fromarray(sprite, 'RGBA')
    sprite.save(target, optimize=True)
    if target != TARGET:
        return sprite
    record = {
        'target': export_sprite.repo_path(TARGET),
        'base_master': export_sprite.repo_path(BASE),
        'base_master_sha256': export_sprite.file_sha256(BASE),
        'edit_master': export_sprite.repo_path(EDIT),
        'edit_master_sha256': export_sprite.file_sha256(EDIT),
        'target_sha256': hashlib.sha256(TARGET.read_bytes()).hexdigest(),
        'size': list(sprite.size),
        'draw_size_for_base_aspect': [1.0, 2.0],
        'centre': list(CENTRE), 'radius': RADIUS, 'box': list(BOX), 'speck': SPECK, 'gaps': [list(point) for point in GAPS],
        'date': _dt.datetime.now().isoformat(timespec='seconds'),
        'tool': 'assets/phobos-radio/cut_coast_radome.py: the radar whole from the edit inside its box, framed and scaled as export_sprite framed the station',
    }
    art_paths.record_path(TARGET.with_suffix('.export.json')).write_text(json.dumps(record, indent=2), encoding='utf-8')
    print(f'wrote {TARGET} {sprite.size} in the station\'s frame {base_frame}')
    return sprite


def preview(sprite, out):
    """The overlay laid on the shipped station, on dark ground, round the pad."""
    station = Image.open(STATION).convert('RGBA')
    ground = Image.new('RGBA', station.size, (58, 52, 44, 255))
    ground.alpha_composite(station)
    ground.alpha_composite(sprite.resize(station.size))
    ground.crop((300, 1200, 1024, 2000)).save(out)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--preview', help='also write the overlay laid on the station, on dark ground')
    args = parser.parse_args()
    made = cut()
    if args.preview:
        preview(made, args.preview)
