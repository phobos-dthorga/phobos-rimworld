"""Ship the owner's picks of the docs audit's G3 paid pictures (assets/vehicle-systems/requests/g3-in-world.json), reproducibly.

    python assets/vehicle-systems/ship_g3.py

As assets/vehicle-systems/ship_paid25.py: each pick is exported by scripts/art/export_sprite.py (the background AI had looked at every try
when its card was drawn); the tent bed's master is its south facing (pillow at the top, as the game's own beds), north and east turned
by script (the game mirrors east for west); each texture gets its record under assets/records.
"""
import hashlib
import subprocess
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import art_paths  # noqa: E402

REQUEST = 'assets/vehicle-systems/requests/g3-in-world.json'
GENERATED = ROOT / 'assets' / 'vehicle-systems' / 'generated'
VS = 'mods/PhobosFramework/Mods/VehicleFramework/Common/Textures/Phobos/VehicleSystems'

# request name, the owner's pick (Picks page, 29 Nov 2026), target without extension, size, a bed's facings, what it is
PICKS = [
    ('g3-tent-bed-south', 1, f'{VS}/Cabins/TentBed', 256, True,
     "the bed inside a deck tent (both tent beds), 1 x 2 drawn at 2 x 2, replacing the swag's picture"),
    ('g3-analyser-bench', 1, 'mods/PhobosVehicles/Textures/Phobos/Vehicles/SeabedCrawler/AnalyserBench', 128, False,
     "the analyser bench, an item, replacing the laboratory upgrade's icon"),
]


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def export(master, target, size):
    target.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run([sys.executable, str(ROOT / 'scripts' / 'art' / 'export_sprite.py'), str(master), str(target), '--size', str(size)],
                   check=True, stdout=subprocess.DEVNULL)


def main():
    for name, pick, target, size, bed, what in PICKS:
        master = GENERATED / name / f'{name}-{pick}.png'
        base = ROOT / target
        if bed:
            south = base.with_name(f'{base.name}_south.png')
            export(master, south, size)
            picture = Image.open(south)
            turned = [('east', Image.Transpose.ROTATE_90), ('north', Image.Transpose.ROTATE_180)]
            for facing, turn in turned:
                picture.transpose(turn).save(base.with_name(f'{base.name}_{facing}.png'))
            files = [south] + [base.with_name(f'{base.name}_{facing}.png') for facing, _ in turned]
        else:
            files = [base.with_suffix('.png')]
            export(master, files[0], size)
        lines = [f'# {base.name}', '',
                 f'Made on 29 Nov 2026 with OpenAI gpt-image-2 through the image API, at medium quality: **AI-generated**, {what}. '
                 f'Picked by the owner from two attempts (attempt {pick}) on the Picks page (the docs audit\'s G3). Exported by '
                 f'`scripts/art/export_sprite.py` at {size} px after the background AI had looked at the master, by '
                 f'`assets/vehicle-systems/ship_g3.py`. The prompt and its references are in `{REQUEST}`; the master and its record go to '
                 'the `art-masters` branch, the other attempt to `art-references`. The only references uploaded were our own approved art, '
                 'for style only. No game or other author\'s art was uploaded or used.']
        if bed:
            lines.append('The master is the south facing, the pillow at the top as on the game\'s own beds (a bed faces from its head to '
                         'its foot); north and east are it turned by script (180 degrees, and 90 degrees anticlockwise so the pillow is on '
                         'the left); the game mirrors east for west.')
        lines += ['', f'- Master: `{name}-{pick}`, SHA-256 `{sha(master)}`']
        lines += [f'- `{f.name}`: SHA-256 `{sha(f)}`' + (' (see its export.json)' if i == 0 else '') for i, f in enumerate(files)]
        art_paths.record_path(base.with_name(base.name + '.record.md')).write_text('\n'.join(lines) + '\n', encoding='utf-8',
                                                                                     newline='\n')
        print('shipped', target, len(files), 'file(s)')


if __name__ == '__main__':
    main()
