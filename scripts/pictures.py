"""Whether the pictures the game takes of our own screens are older than the code that draws them, and taking them again.

A thin caller for phobos-modkit's pictures (the pinned submodule at external/phobos-modkit; its guide is docs/pictures.md there), run
on this repository: its sets are config/pictures.json (the UI kit's gallery, "ui-kit"). It is here so a night plan of
scripts/art-run.py can take the pictures as one of its steps (owner, 6 Dec 2026: "Add it to tonight's GPU queue"), since a night
step runs only a script in this folder:

    {"run": ["scripts/pictures.py", "take", "--set", "ui-kit", "--apply"]}

`take --apply` starts RimWorld, which uses the graphics card: only on the owner's word, never while they play. It is refused while
the game runs, and a game that has not closed itself after 30 minutes is closed, so a later step of the night still runs.

    python scripts/pictures.py                                   each set: fresh, stale, never taken, pictures missing
    python scripts/pictures.py take --set ui-kit                 what taking them would do
    python scripts/pictures.py take --set ui-kit --apply         start the game, and copy its pictures into the docs
"""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)

ROOT = Path(__file__).resolve().parents[1]
REPORTS = ('list', 'take')


def main(argv=None, out=None):
    try:
        _modkit.ensure()
    except _modkit.MissingModKit as missing:
        print(missing, file=sys.stderr)
        return 2
    from phobos_modkit.pictures import main as pictures
    if out is None and hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    argv = list(sys.argv[1:] if argv is None else argv) or ['list']
    if argv[0] in REPORTS and '--root' not in argv:
        argv = argv[:1] + ['--root', str(ROOT)] + argv[1:]
    return pictures(argv, out=out)


if __name__ == '__main__':
    sys.exit(main())
