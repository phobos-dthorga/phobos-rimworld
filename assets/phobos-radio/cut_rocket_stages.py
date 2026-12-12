"""Cut the satellite rocket's picture into its upper stage and its booster (Radio 0.433.0; docs/development/launch-kit.md, "The booster falls
away"; the owner's card of 13 Dec 2026: "Booster falls away").

The rocket's picture (Rocket.png, 384 x 576, drawn at 2 x 3 cells) has a dark band round its body from row 410 to 427: the joint between the
stages. This cuts it at row 419, the band's middle, into:

- RocketStage.png: the whole canvas, everything from the cut down cleared, so it draws at the rocket's own size and place;
- RocketBooster.png: rows 419 to 575 on a canvas of their own (384 x 157), so the falling booster turns about its own middle.

No AI, no new drawing: both are our own picture, cut. Run from the repository's root:

    python assets/phobos-radio/cut_rocket_stages.py

and it writes both pictures and their records under assets/records.
"""
import hashlib
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
FOLDER = 'mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things/Satellites'
SOURCE = ROOT / FOLDER / 'Rocket.png'
RECORDS = ROOT / 'assets/records' / FOLDER.removeprefix('mods/')
CUT = 419


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def record(name, what):
    target = ROOT / FOLDER / f'{name}.png'
    text = (f'# {name}\n\n'
            f'Cut by script (`assets/phobos-radio/cut_rocket_stages.py`) from the satellite rocket\'s picture, `Rocket.png`, which is **AI-generated** '
            f'(OpenAI gpt-image-2, picked by the owner on 30 Nov 2026; see `Rocket.record.md`). {what} Nothing was drawn or generated for it; '
            f'no game or other author\'s art was used.\n\n'
            f'- Source: `Rocket.png`, SHA-256 `{sha(SOURCE)}`\n'
            f'- `{name}.png`: SHA-256 `{sha(target)}`\n')
    (RECORDS / f'{name}.record.md').write_text(text, encoding='utf-8', newline='\n')


def main():
    rocket = Image.open(SOURCE).convert('RGBA')
    width, height = rocket.size
    stage = rocket.copy()
    stage.paste((0, 0, 0, 0), (0, CUT, width, height))
    stage.save(ROOT / FOLDER / 'RocketStage.png')
    rocket.crop((0, CUT, width, height)).save(ROOT / FOLDER / 'RocketBooster.png')
    RECORDS.mkdir(parents=True, exist_ok=True)
    record('RocketStage', f'The upper stage: the whole canvas ({width} x {height}), with everything from row {CUT} down (the middle of the dark '
                          'band at the stage joint) cleared, so it draws at the rocket\'s own size and place once its booster has dropped.')
    record('RocketBooster', f'The booster: rows {CUT} to {height - 1} on a canvas of their own ({width} x {height - CUT}), so it turns about '
                            'its own middle as it falls away.')


if __name__ == '__main__':
    main()
