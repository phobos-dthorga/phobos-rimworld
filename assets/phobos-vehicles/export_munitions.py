"""The generated weapons of D'thorga Vehicles, each one picture for its item, beneath a wing and as it falls (the Mk 82 is draw_mk82_bomb.py's). Free, processor only;
never changes a master.

    python assets/phobos-vehicles/export_munitions.py [--out FOLDER] [NAME ...]

The owner's pick is cut out with the background AI's mask, a pixel of its soft edge taken in, and laid nose up in the middle of a square as long as it is, so one picture
serves everywhere. The first time a picture is cut, `python scripts/art/clean_backgrounds.py masks --cpu --stop-at HH:MM` makes its mask.
"""
import argparse
import hashlib
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import aircraft_art as art  # noqa: E402
import art_paths  # noqa: E402

OUT = ROOT / 'mods/PhobosVehicles/Textures/Phobos/Vehicles/Munitions'
G = HERE / 'generated'
SIZE = 256                        # The longest is drawn 2.1 cells: 122 px a cell, above the aircraft's own 86.
MARGIN = 3                        # Clear pixels at its nose and tail, so a shrunk copy has no cut edge.
# Its file: the pick, and what it is.
PICKS = {
    'BombSmallGuided': (G / 'ac130u-small-bomb/ac130u-small-bomb-2.png', 'the GBU-39 small guided bomb, its wings folded along its back', '29 December 2026'),
    'MissileGriffin': (G / 'ac130u-ramp-missile/ac130u-ramp-missile-1.png', 'the AGM-176 Griffin small guided missile, out of its tube', '30 December 2026'),
}


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def export(name, out):
    """Cuts one, lays it on its square and writes it with its record."""
    pick, what, picked = PICKS[name]
    part = art.cut_part(pick)[0]
    small = art.premultiplied(part, (SIZE - 2 * MARGIN) / part.height)
    square = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
    square.paste(small, ((SIZE - small.width) // 2, (SIZE - small.height) // 2))
    target = out / f'{name}.png'
    target.parent.mkdir(parents=True, exist_ok=True)
    square.save(target)
    if out != OUT:
        return target
    record = art_paths.record_path(target.with_suffix('.record.md'))
    record.parent.mkdir(parents=True, exist_ok=True)
    record.write_text(f'''# {name}

**Made with generative AI (Google Nano Banana Pro through fal.ai), then picked by the owner on {picked}**: {what}. Exported by `assets/phobos-vehicles/export_munitions.py`, {SIZE} x {SIZE} px, nose up. No game or other author's art was used. The request, its words and its cost are in
`assets/phobos-vehicles/requests/ac130u-paid-record.md`.

- The pick, `{pick.relative_to(ROOT).as_posix()}`: SHA-256 `{sha256(pick)}`
- `{name}.png`: SHA-256 `{sha256(target)}`
''', encoding='utf-8', newline='\n')
    return target


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('names', nargs='*', help='which (all)')
    parser.add_argument('--out', type=Path, default=OUT, help='where to write instead of the mod, with no record')
    args = parser.parse_args()
    for name in args.names or PICKS:
        print(export(name, args.out))
    return 0


if __name__ == '__main__':
    sys.exit(main())
