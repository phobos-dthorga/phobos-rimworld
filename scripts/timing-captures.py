"""Read the timing captures the game kept (Framework 0.901.0, slice ms-s9), with Phobos Scope's own reader.

Dev mode's "Machines: start a timing capture" writes one beside the saves, in DthorgaTiming. Scope (the pinned submodule external/phobos-scope) checks and reports
it: tables, a page to open in a browser, and for a timeline a trace for ui.perfetto.dev. Needs the Rust toolchain. Never changes a capture.

    python scripts/timing-captures.py                      the captures kept, newest first
    python scripts/timing-captures.py read [NAME]          report one (the newest when left out)
    python scripts/timing-captures.py compare BEFORE AFTER two against each other: fewer calls, or cheaper ones

NAME is a file's name or the start of it. Reports go to a new folder under .local/timing-reports.
"""
import argparse
from datetime import datetime
import json
import os
from pathlib import Path
import subprocess
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)

ROOT = Path(__file__).resolve().parents[1]
SCOPE = ROOT / 'external' / 'phobos-scope'
REPORTS = ROOT / '.local' / 'timing-reports'
FOLDER = 'DthorgaTiming'


def game_folder():
    """Where the game keeps them: beside its saves."""
    _modkit.ensure()
    from phobos_modkit.games.rimworld import paths
    return paths.default_user_data() / FOLDER


def captures(folder):
    """The captures in a folder, newest first by the time in their names."""
    return sorted(Path(folder).glob('*.json'), key=lambda path: path.name, reverse=True) if Path(folder).is_dir() else []


def pick(found, name=None):
    """One capture by its name's start; the newest when none is given. ValueError says what was wrong."""
    if not found:
        raise ValueError('No timing capture is kept yet. In the game, with dev mode on: Machines: start a timing capture.')
    if name is None:
        return found[0]
    fits = [path for path in found if path.name.startswith(name)]
    if len(fits) != 1:
        raise ValueError(f'{len(fits)} captures begin with {name!r}.')
    return fits[0]


def row(path):
    """One capture in the list, read from its own metadata."""
    data = json.loads(path.read_text(encoding='utf-8'))
    facts = {entry['key']: entry['value'] for entry in data.get('metadata', [])}
    seconds = data['end_tick'] / data['clock_frequency_hz']
    return f"| {path.stem} | {seconds:.0f} s | {facts.get('phobosdthorga.framework', '?')} | {facts.get('maps', '?')} | {data['stop_reason']} |"


def scope(arguments, run=subprocess.run):
    """Runs Scope's reader, built once into this repository's ignored .local folder."""
    if not (SCOPE / 'Cargo.toml').is_file():
        print('phobos-scope is missing; fetch it with:  git submodule update --init', file=sys.stderr)
        return 2
    environ = dict(os.environ)
    environ.setdefault('CARGO_TARGET_DIR', str(ROOT / '.local' / 'phobos-scope-target'))
    return run(['cargo', 'run', '--release', '--quiet', '--locked', '--', *map(str, arguments)], cwd=SCOPE, env=environ).returncode


def main(argv=None, run=subprocess.run, now=datetime.now):
    parser = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    parser.add_argument('--folder', help='where the captures are, when not beside the saves')
    reports = parser.add_subparsers(dest='report')
    reports.add_parser('list')
    reports.add_parser('read').add_argument('name', nargs='?')
    compare = reports.add_parser('compare')
    compare.add_argument('before')
    compare.add_argument('after')
    chosen = parser.parse_args(argv)
    folder = Path(chosen.folder) if chosen.folder else game_folder()
    found = captures(folder)
    try:
        if chosen.report in (None, 'list'):
            print('| Capture | Ran | Framework | Maps | Ended by |\n| --- | --- | --- | --- | --- |')
            for path in found:
                print(row(path))
            return 0
        out = REPORTS / now().strftime('%Y%m%d-%H%M%S')
        out.parent.mkdir(parents=True, exist_ok=True)
        if chosen.report == 'read':
            code = scope(['analyse', pick(found, chosen.name), out, 1000], run)
        else:
            code = scope(['compare', pick(found, chosen.before), pick(found, chosen.after), out], run)
    except ValueError as wrong:
        print(wrong, file=sys.stderr)
        return 1
    return code


if __name__ == '__main__':
    sys.exit(main())
