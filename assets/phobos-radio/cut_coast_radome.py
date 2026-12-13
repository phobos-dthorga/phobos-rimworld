"""Cut the coast station's weather radar overlay (LR66) from the paid edit of the station's master.

    python assets/phobos-radio/cut_coast_radome.py [--preview OUT.png]

export_overlay.py keeps only what an edit changed, and the radome's white panels match the base master's white background, so the difference
alone lost half the dome. So the radar is taken whole from the edit, inside its own box (the background AI's mask clears its lattice gaps),
the dome's disc kept opaque, and loose specks dropped; it is then framed and scaled exactly as export_sprite framed the station, so it shares
the station's drawSize and drawOffset. The edit redrew the mast and its wires a hair apart, which is why nothing outside the box is kept.
"""
import argparse
import datetime as _dt
import hashlib
import json
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import art_paths  # noqa: E402
import export_overlay as eo  # noqa: E402
import export_sprite  # noqa: E402

BASE = ROOT / 'assets/phobos-radio/generated/coast-station/coast-station-1.png'
EDIT = ROOT / 'assets/phobos-radio/generated/coast-station-radome/coast-station-radome-1.png'
TARGET = ROOT / 'mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/CoastStationRadome.png'
STATION = ROOT / 'mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/CoastStation.png'
# Measured in the edit's master pixels: the dome's circle (from its outline) and the radar's box (tower, footing and cable).
CENTRE, RADIUS, BOX = (700, 1436), 76, (588, 1336, 789, 1915)
SPECK = 400


def cut():
    base_cut = export_sprite.white_to_alpha(Image.open(BASE), background=export_sprite.ai_background(BASE))
    edit_cut = export_sprite.white_to_alpha(Image.open(EDIT), background=export_sprite.ai_background(EDIT))
    _, base_frame = eo.frame(base_cut, 1, 2)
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
    sprite = canvas.convert('RGBa').resize(pixels, Image.LANCZOS).convert('RGBA')
    sprite.save(TARGET, optimize=True)
    record = {
        'target': export_sprite.repo_path(TARGET),
        'base_master': export_sprite.repo_path(BASE),
        'base_master_sha256': export_sprite.file_sha256(BASE),
        'edit_master': export_sprite.repo_path(EDIT),
        'edit_master_sha256': export_sprite.file_sha256(EDIT),
        'target_sha256': hashlib.sha256(TARGET.read_bytes()).hexdigest(),
        'size': list(sprite.size),
        'draw_size_for_base_aspect': [1.0, 2.0],
        'centre': list(CENTRE), 'radius': RADIUS, 'box': list(BOX), 'speck': SPECK,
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
