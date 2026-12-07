"""Which of the owner's mods are new, switched or updated since the last review, and whether each is safe.

A thin caller for phobos-modkit's mod-review (the pinned submodule at external/phobos-modkit; its guide is docs/mod-review.md
there), for RimWorld, with our own mods listed apart (their package-ID prefixes are in config/mod-review.json). It only reads the
game; `accept --apply` writes the review's baseline in the kit's cache and nothing else. The design is
docs/development/mod-review-tool.md.

    python scripts/mod-review.py                        what changed since the last accepted review, and each mod's health
    python scripts/mod-review.py --since 2026-11-24     every mod first seen since a date
    python scripts/mod-review.py --online --known       also ask Steam about each item, and judge the feeds' known problems
    python scripts/mod-review.py --harmony              also each mod's Harmony patches, off mods too, and the methods ours patch
    python scripts/mod-review.py --harmony --defs       also its Defs and XML patches against ours, and tie-in hints from our
                                                        topic tags (config/mod-review.json); a hint is a lead, never a verdict
    python scripts/mod-review.py record --harmony --defs --out docs/development/new-mods-review-DATE.md --apply
                                                        the review as a record skeleton for a session to finish
    python scripts/mod-review.py accept --apply         the review is read: move the baseline to now
    python scripts/mod-review.py baseline               what the last accepted review saw
"""
import json
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)
import deploy  # noqa: E402  (shared path settings)

ROOT = Path(__file__).resolve().parents[1]
CONFIG = ROOT / 'config' / 'mod-review.json'
REPORTS = ('review', 'record', 'baseline', 'accept')


def arguments(argv, config=CONFIG, settings=deploy.SETTINGS_FILE):
    """The kit's command line: the report (review by default), RimWorld, our prefixes and this repository (for its topic tags,
    tie-ins and by-name readers, read with --defs) for a review or a record, the settings file."""
    argv = list(argv)
    report = argv.pop(0) if argv and argv[0] in REPORTS else 'review'
    extra = ['--name', 'RimWorld']
    if report in ('review', 'record'):
        for prefix in json.loads(Path(config).read_text(encoding='utf-8')).get('ourPrefixes', []):
            extra += ['--ours', prefix]
        extra += ['--repo', str(Path(config).resolve().parents[1])]
    if Path(settings).is_file():
        extra += ['--settings', str(settings)]
    return [report] + extra + argv


def main(argv=None, out=None):
    try:
        _modkit.ensure()
    except _modkit.MissingModKit as missing:
        print(missing, file=sys.stderr)
        return 2
    from phobos_modkit.mod_review import main as mod_review
    if out is None and hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    return mod_review(arguments(sys.argv[1:] if argv is None else argv), out=out)


if __name__ == '__main__':
    sys.exit(main())
