"""Ship the owner's picks of night 24's guide scenes (5 Dec 2026, the Picks page) into the player guide's chapters, each with its record.

    python assets/phobos-previews/ship_night24_scenes.py

A scene at the top of a chapter is titled by scripts/art/make_preview.py, as night 18's are (ship_night18_scenes.py); a second scene
lower in a chapter is only cropped to 16:9 and scaled to 640 x 360, with no text. The heroes of the same night went into the mods'
About/Preview.png by make_preview.py alone; their records say so.
"""
import hashlib
import json
import subprocess
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
GENERATED = HERE / 'generated'
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import art_paths  # noqa: E402
from make_preview import cover  # noqa: E402

BANNERS = 'docs/player-guide/banners'
# name: (the owner's pick as the try's file name, where it ships, its title or None for an untitled scene, its line under the title).
# A title is the chapter's heading, or its start where the whole would run off the picture (power lines).
# The lines are the agent's wording for the owner to revise.
PICKS = {
    'guide-care-tape': ('guide-care-tape-1', f'{BANNERS}/care-and-tapes.png', 'Care letters and tapes',
                        'Help through hard days, by letter and on tape'),
    'guide-care-recording': ('guide-care-recording-5', f'{BANNERS}/care-and-tapes-counsellor.png', None, None),
    'guide-power-lines': ('guide-power-lines-5', f'{BANNERS}/power-lines.png', 'Power lines',
                          'Power for your other homes, and for sale'),
    'guide-help-from-others': ('guide-help-from-others-3', f'{BANNERS}/help-from-other-factions.png', 'Help from other factions',
                               'Goods and parts when you are stuck'),
    'guide-radio-desk': ('guide-radio-desk-5', f'{BANNERS}/radio-people.png', 'Talking on the radio',
                         'Calls, watches and company on the air'),
    'guide-radio-hf': ('guide-radio-hf-5', f'{BANNERS}/radio-hf.png', 'HF radio', 'Round the world by the sky'),
    'guide-radar': ('guide-radar-3', f'{BANNERS}/radar.png', 'Radar, missiles and jamming', 'Seeing a raid before it lands'),
    'guide-telescopes': ('guide-telescopes-3', f'{BANNERS}/radio-telescopes.png', 'Radio telescopes', 'Listening to the stars'),
    'guide-radio-mail': ('guide-radio-mail-5', f'{BANNERS}/radio-mail.png', 'Mail and data', 'Letters, news and books by radio'),
    'guide-air-rescue': ('guide-air-rescue-zimage-315', f'{BANNERS}/air-drops-and-rescue.png', 'Drops and rescue from the air',
                         'Parachutes, water drops and air ambulances'),
    'guide-fire-from-the-air': ('guide-fire-from-the-air-6', f'{BANNERS}/air-drops-and-rescue-fire.png', None, None),
    'guide-burns-and-smoke': ('guide-burns-and-smoke-1', f'{BANNERS}/medical-fire-and-gas.png', 'Burns, smoke and gas',
                              'Fire, smoke and bad air'),
    'guide-radiation': ('guide-radiation-3', f'{BANNERS}/medical-radiation.png', 'Radiation', 'Doses, sickness and keeping people alive'),
}


def sha(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def try_file(pick: str) -> Path:
    """The try's master: in its subject's folder, or the subject's Z-Image folder."""
    stem = pick.rsplit('-', 1)[0]
    return GENERATED / stem / f'{pick}.png'


def ship() -> None:
    for name, (pick, out, title, line) in PICKS.items():
        src = try_file(pick)
        rec = json.loads(src.with_suffix('.json').read_text(encoding='utf-8'))
        target = ROOT / out
        target.parent.mkdir(parents=True, exist_ok=True)
        if title:
            subprocess.run([sys.executable, str(ROOT / 'scripts' / 'art' / 'make_preview.py'), str(src), title, line, str(target)],
                           check=True, stdout=subprocess.DEVNULL)
            text = (f'The text ("D\'thorga", "{title}", "{line}") was added by `scripts/art/make_preview.py` in Arial, never generated. '
                    'The background is cropped to 16:9 and scaled to 640 x 360.')
        else:
            cover(Image.open(src).convert('RGB')).save(target)
            text = 'Cropped to 16:9 from its centre and scaled to 640 x 360, with nothing added: it sits lower in its chapter, untitled.'
        size = rec.get('size') or [rec.get('width'), rec.get('height')]
        record = art_paths.record_path(target.with_suffix('.record.md'))
        record.write_text(
            f'# {target.stem}\n\n'
            f"**AI-generated, then picked by the owner on 5 December 2026** (night 24, the Picks page: `{pick}`). Made on "
            f"{rec['date'][:10]} with {rec['generator']}: {rec.get('steps')} steps, seed {rec.get('seed')}, at {size[0]} x {size[1]}. "
            'No reference images and no LoRA. No game art is in this file.\n\n'
            f'{text} Shipped by `assets/phobos-previews/ship_night24_scenes.py`; the request is '
            '`assets/phobos-previews/requests/night-24-docs.json`.\n\n'
            f"**Prompt:** {rec['prompt']}\n\n"
            f"- Model SHA-256: `{rec.get('model_sha256')}`\n"
            f'- Background `{src.name}` SHA-256: `{sha(src)}`\n'
            f'- `{target.name}` SHA-256: `{sha(target)}`\n', encoding='utf-8', newline='\n')
        print('shipped', out)


if __name__ == '__main__':
    ship()
