"""What the gate's slow steps read outside this repository, said so that a change to it makes them run again.

The gate leaves a slow step out while the files it names are unchanged (phobos-modkit's docs/gate.md, "inputs"). Git cannot see the rest of
what those steps read: the other mods' DLLs we build against, which Steam replaces in place, the .NET SDK, and the game with its mod list.
config/gate.json names this script as each such step's "state", and its answer counts as one more input.

    python scripts/gate-state.py builds     the .NET SDK's version, and every other mod's DLL Directory.Build.targets points at, by content
    python scripts/gate-state.py mods       the game and every installed mod: their DLLs and XML by size and time, and the active mod list

It only reads. What is not installed is said as such, which is an answer too: the checks pass without a game (CI).
"""
import hashlib
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
TARGETS = 'Directory.Build.targets'
ITEM = re.compile(r'\$\(WorkshopRoot\)[\\/](\d+)')
READ = ('.dll', '.xml')


def properties(root):
    """The folders Directory.Build.targets names: every property that is, or points into, another mod's folder, with its texts."""
    found = {}
    for group in ET.parse(Path(root) / TARGETS).getroot().iter('PropertyGroup'):
        for item in group:
            if item.tag == 'WorkshopRoot' or '$(WorkshopRoot)' in (item.text or ''):
                found.setdefault(item.tag, []).append(item.text.strip())
    return found


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def dlls(folder):
    """A line for each DLL in a mod's Assemblies folders, whichever game version's: the newer one appearing changes what we build against."""
    folder = Path(folder)
    if not folder.is_dir():
        return [f'{folder.name}: not installed']
    files = {p for pattern in ('*.dll', 'Assemblies/*.dll', '*/Assemblies/*.dll') for p in folder.glob(pattern)}
    return [f'{folder.name}/{p.relative_to(folder).as_posix()} {digest(p)}' for p in sorted(files)]


def builds(root=ROOT, environ=None, run=subprocess.run, which=shutil.which):
    environ = os.environ if environ is None else environ
    dotnet = which('dotnet')
    version = run([dotnet, '--version'], cwd=root, capture_output=True, text=True, check=True).stdout.strip() if dotnet else 'none'
    lines = [f'dotnet {version}']
    named = properties(root)
    # Each may be set in the environment instead, as MSBuild reads it.
    given = {name: environ[name] for name in (*named, 'DthorgaMods') if environ.get(name)}
    for name, folder in sorted(given.items()):
        lines += [f'{name}={folder}', *dlls(folder)]
    workshop = Path(given.get('WorkshopRoot') or named['WorkshopRoot'][0].replace('\\', '/'))
    for item in sorted({i for texts in named.values() for text in texts for i in ITEM.findall(text)}):
        lines += dlls(workshop / item)
    return lines


def tree(top):
    """How many DLLs and XML files are under a folder, and one hash of their paths, sizes and times."""
    found, waiting = [], [str(top)]
    while waiting:
        with os.scandir(waiting.pop()) as entries:
            for entry in entries:
                if entry.is_dir():
                    waiting.append(entry.path)
                elif entry.name.lower().endswith(READ):
                    seen = entry.stat()
                    found.append(f'{entry.path}|{seen.st_size}|{seen.st_mtime_ns}')
    return f'{len(found)} files {hashlib.sha256(chr(10).join(sorted(found)).encode("utf-8", "surrogatepass")).hexdigest()}'


def mods(settings_file, environ=None):
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    import _modkit
    _modkit.ensure()
    from phobos_modkit.games.rimworld import paths
    environ = os.environ if environ is None else environ
    game = Path(paths.game_path(None, environ, settings_file))
    if not game.is_dir():
        return ['no game here']
    workshop = Path(paths.workshop_path(game, None, environ, settings_file))
    active = Path(paths.config_path(None, environ, settings_file)) / 'ModsConfig.xml'
    return [f'game {tree(game)}', f'workshop {tree(workshop) if workshop.is_dir() else "none"}',
            f'active mods {digest(active) if active.is_file() else "none"}']


def main(argv=None):
    asked = sys.argv[1:] if argv is None else argv
    if asked == ['builds']:
        lines = builds()
    elif asked == ['mods']:
        lines = mods(ROOT / '.local' / 'install-settings.json')
    else:
        print(__doc__, file=sys.stderr)
        return 2
    print('\n'.join(lines))
    return 0


if __name__ == '__main__':
    sys.exit(main())
