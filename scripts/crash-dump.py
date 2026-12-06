"""Say what a Windows crash dump shows: the exception, whether a call loop ran away, and in a full dump the methods.

A thin caller for phobos-modkit's crash-dump tool (the pinned submodule at external/phobos-modkit; its guide docs/crash-dump.md
there). With no file named it reads the newest RimWorld crash: Windows' CrashDumps folder, and the game's own Crashes folder,
where 1.7's crash handler leaves a zip per crash (its "unrecoverable error" dialog). That zip's .NET crash report names every
thread's methods, so it is read first (kit 1.203.0). In a dump holding the game's full memory it names the methods on the failing
stack with Microsoft's dotnet-dump (installed on first use; needs the .NET SDK).

    python scripts/crash-dump.py                  the newest RimWorld dump
    python scripts/crash-dump.py FILE.dmp         one dump
    python scripts/crash-dump.py FILE.zip         one crash zip from the game's Crashes folder
    python scripts/crash-dump.py --list           every RimWorld dump and crash zip kept, newest first
    python scripts/crash-dump.py setup            whether Windows keeps full dumps of RimWorld, and the lines that ask it to
    python scripts/crash-dump.py setup --apply    ask it to (the owner, in an administrator window; agents never run this)
    python scripts/crash-dump.py setup --off      back to Windows' default small dumps for RimWorld
    python scripts/crash-dump.py --help           every option
"""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)

PROGRAM = 'RimWorld'
SETUP = 'setup'
# crash-dump's options that take a value: their values are not a file named.
VALUE_OPTIONS = {'--program', '--folder', '--also', '--top'}


def file_named(argv):
    """True when the arguments name a file: a bare word that is not an option's value (`--top 3` names none)."""
    after_option = False
    for a in argv:
        if after_option:
            after_option = False
        elif a in VALUE_OPTIONS:
            after_option = True
        elif not a.startswith('-'):
            return True
    return False


def arguments(argv, crashes=None):
    """The arguments to pass on: RimWorld's dumps, and its crash zips in `crashes`, unless a file or another program is named."""
    argv = list(argv)
    named = '--program' in argv or file_named(argv)
    if named or '-h' in argv or '--help' in argv:
        return argv
    also = ['--also', str(crashes)] if crashes else []
    return ['--program', PROGRAM, *also, *argv]


def crashes_folder():
    """RimWorld 1.7's Crashes folder (setting rimworldCrashesPath), or None when it is not there."""
    import deploy  # the shared path settings
    from phobos_modkit.games.rimworld import paths
    folder = Path(paths.crashes_path(None, None, deploy.SETTINGS_FILE))
    return folder if folder.is_dir() else None


def setup_arguments(argv):
    """windows-dumps' arguments for `setup`: RimWorld unless another program is named."""
    argv = list(argv)
    return argv if '--program' in argv or '-h' in argv or '--help' in argv else ['--program', PROGRAM, *argv]


def main(argv=None, out=None):
    try:
        _modkit.ensure()
    except _modkit.MissingModKit as missing:
        print(missing, file=sys.stderr)
        return 2
    if out is None and hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    argv = list(sys.argv[1:] if argv is None else argv)
    if argv[:1] == [SETUP]:
        from phobos_modkit.windows_dumps import main as windows_dumps
        return windows_dumps(setup_arguments(argv[1:]), out=out)
    from phobos_modkit.crashdump_cli import main as crash_dump
    return crash_dump(arguments(argv, crashes_folder()), out=out)


if __name__ == '__main__':
    raise SystemExit(main())
