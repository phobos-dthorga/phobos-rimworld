"""The game started by the tools to check itself at start-up (GR1), and what its log said.

A thin caller for phobos-modkit's game-runs (the pinned submodule at external/phobos-modkit; its guide is docs/game-runs.md there),
run on this repository: its runs are config/game-runs.json, answered by D'thorga Framework's GameRuns. It is here so a night plan
of scripts/art-run.py can run it as one of its steps (the owner's card of 6 Dec 2026: "from the night queue, when stale"), since a
night step runs only a script in this folder:

    {"run": ["scripts/game-runs.py", "take", "--kind", "startup", "--stale", "--apply"]}

`take --apply` starts RimWorld, which uses the graphics card: the night queue or the owner's word only, never while they play. It
runs on a data folder of its own in the kit's cache, and the owner's Player.log is put back afterwards. A finding never fails the
gate; it refuses a Workshop upload of that mod's version.

    python scripts/game-runs.py                                          each run: fresh or due, and its findings
    python scripts/game-runs.py take --kind startup                      what a run of our mods would start
    python scripts/game-runs.py take --kind startup --stale --apply      the runs that are due: ours, and the whole list weekly
    python scripts/game-runs.py take --kind colony --stale --apply       a new colony of ours alone: ticks, saves, loads (its own night step)
    python scripts/game-runs.py standard --apply                         copy the owner's newest save as the standard (GR3)
    python scripts/game-runs.py take --kind screens --apply              load it and save a picture of each screen of ours
    python scripts/game-runs.py screens                                  each screen against the accepted picture; then accept, flag, publish
    python scripts/game-runs.py take --kind pictures --apply             the largest picture the game takes, and its graphics memory
    python scripts/game-runs.py pictures                                 what that run found
"""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)

ROOT = Path(__file__).resolve().parents[1]
REPORTS = ('list', 'take', 'standard', 'screens', 'accept', 'flag', 'publish', 'pictures')


def main(argv=None, out=None):
    try:
        _modkit.ensure()
    except _modkit.MissingModKit as missing:
        print(missing, file=sys.stderr)
        return 2
    from phobos_modkit.game_runs import main as game_runs
    if out is None and hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    argv = list(sys.argv[1:] if argv is None else argv) or ['list']
    if argv[0] in REPORTS and '--root' not in argv:
        argv = argv[:1] + ['--root', str(ROOT)] + argv[1:]
    return game_runs(argv, out=out)


if __name__ == '__main__':
    sys.exit(main())
