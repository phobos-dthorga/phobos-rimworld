"""The owner's settings for our mods, each value beside its default, read from the game's Config folder; any other mod's too.

A thin caller for phobos-modkit's rimworld-settings (the pinned submodule at external/phobos-modkit; its guide is
docs/rimworld-settings.md there). RimWorld writes a value only when it differs from the default, so this script reads
every ModSettings class in src/ (scripts/_csharp.py) and passes the defaults along: the report then shows each saved
value beside its default, the keys left at default, keys our code no longer reads, and defaults that disagree. Paths
come from the options, then the environment, then .local/install-settings.json, as for deploy.py. Reads only.

    python scripts/mod-settings.py                       our mods' settings (package IDs phobosdthorga.*)
    python scripts/mod-settings.py --mod "ceteam.*"      another mod's (name, package ID or Workshop folder; * and ?)
    python scripts/mod-settings.py --list                every mod with settings, and files left by removed mods
    python scripts/mod-settings.py snapshot FILE         every value now; then compare FILE later to see what changed
    python scripts/mod-settings.py changes --since REV   settings our code added, removed or gave a new default since a
                                                         commit (REV is anything git understands: a hash, HEAD~5, a tag)
    python scripts/mod-settings.py changes --since REV --json
                                                         the same as JSON, each with its mod and, where one is found, the label
                                                         the settings window shows (phobos-modkit's installs reads it)
    python scripts/mod-settings.py history --json        every setting of ours ever added, removed or given a new default, with
                                                         the commit and time of each, oldest first, and what is not committed yet
                                                         last (D'thorga Companion's Mods page and Timeline read it; each commit is
                                                         read once and kept in the kit's cache)
    python scripts/mod-settings.py defaults --json       every setting of ours as the code has it now: its default and the label the
                                                         settings window shows (D'thorga Companion's Settings in play reads it)

The owner asked on 10 Nov 2026 to be told whenever a setting of ours is added or changed, so they can look at it or set it;
`changes` is how a session finds out, reading only the repository's history, never the game.
"""
from pathlib import Path
import hashlib
import json
import os
import re
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _csharp  # noqa: E402  (our settings classes' defaults)
import _modkit  # noqa: E402  (the shared tools' import path)
import deploy  # noqa: E402  (shared path settings)

ROOT = Path(__file__).resolve().parents[1]
OUR_MODS = 'phobosdthorga.*'
CHOOSERS = ('--mod', '--all', '--list', 'snapshot', 'compare')


def is_source(path):
    parts = Path(path).parts
    return path.endswith('.cs') and 'obj' not in parts and 'bin' not in parts


def sources_now(root=ROOT):
    return {p.relative_to(root).as_posix(): p.read_text(encoding='utf-8') for p in Path(root, 'src').rglob('*.cs') if is_source(p.as_posix())}


def sources_at(revision, root=ROOT):
    """{path: text} of every C# file under src/ as it was at a commit, read from git's history in one batch."""
    names = subprocess.run(['git', '-c', 'core.fsmonitor=false', 'ls-tree', '-r', '--name-only', revision, '--', 'src'], cwd=root,
                           capture_output=True, text=True, encoding='utf-8', check=True).stdout.split('\n')
    names = [n for n in names if n and is_source(n)]
    batch = subprocess.run(['git', '-c', 'core.fsmonitor=false', 'cat-file', '--batch'], cwd=root, check=True, capture_output=True,
                           input=''.join(f'{revision}:{n}\n' for n in names).encode('utf-8')).stdout
    sources, at = {}, 0
    for name in names:
        header_end = batch.index(b'\n', at)
        size = int(batch[at:header_end].split()[2])
        sources[name] = batch[header_end + 1:header_end + 1 + size].decode('utf-8', 'replace')
        at = header_end + 1 + size + 1
    return sources


def changes(old, new):
    """What differs between two defaults documents: [(class, key, what, old default, new default)], what being added, removed or
    default. A class added or removed whole counts each of its keys."""
    found = []
    for cls in sorted(set(old['classes']) | set(new['classes'])):
        before, after = old['classes'].get(cls, {}), new['classes'].get(cls, {})
        for key in after:
            if key not in before:
                found.append((cls, key, 'added', None, after[key]['default']))
            elif before[key]['default'] != after[key]['default']:
                found.append((cls, key, 'default', before[key]['default'], after[key]['default']))
        found += [(cls, key, 'removed', before[key]['default'], None) for key in before if key not in after]
    return found


def project_mods(root=ROOT):
    """{project folder name: mod folder} from each C# project's ModFolder property."""
    found = {}
    for csproj in Path(root, 'src').glob('*/*.csproj'):
        match = re.search(r'<ModFolder>\s*([^<]+?)\s*</ModFolder>', csproj.read_text(encoding='utf-8', errors='replace'))
        if match:
            found[csproj.parent.name] = match.group(1)
    return found


def class_mods(sources_list, root=ROOT):
    """{settings class name: mod folder}, from the project folder each class's file sits in."""
    return mods_of_paths([class_paths(sources) for sources in sources_list], root)


def class_paths(sources, classes=None):
    """{settings class name: the file it is written in}. `classes`, when they are read already."""
    return {name: cls.path for name, cls in (classes or _csharp.read_settings_classes(sources)).items()}


def mods_of_paths(paths_list, root=ROOT):
    """class_mods, from what class_paths gave."""
    projects = project_mods(root)
    found = {}
    for paths in paths_list:
        for name, path in paths.items():
            parts = Path(path).parts
            if len(parts) > 1 and parts[0] == 'src' and parts[1] in projects:
                found.setdefault(name, projects[parts[1]])
    return found


# Reading every C# file at one commit takes seconds, and D'thorga Companion's Mods page asks for each installed mod's commit: eight
# of them held the page for over two minutes after every edit (the owner's screen note 20261222-173410). So each reading is kept in
# the kit's cache: a commit's for good, since a commit never changes, and the working tree's until a C# file does.
READS_CACHE = 'mod-settings-reads'


def _reads_store(root=ROOT):
    """The kept readings (the kit's remembered.Answers); None when the kit is not here, and every reading is then made afresh."""
    try:
        _modkit.ensure()
        from phobos_modkit.remembered import Answers
    except (_modkit.MissingModKit, ImportError):
        return None
    return Answers(READS_CACHE, root)


def _reader_digest():
    """A digest of the code that reads settings: a change to it reads everything again."""
    digest = hashlib.sha1()
    for file in (Path(__file__), Path(_csharp.__file__)):
        digest.update(file.read_bytes())
    return digest.hexdigest()


def _read_once(question, depends, sources, root):
    """{'document': defaults_document, 'paths': class_paths} of the sources `sources()` gives, kept by what it depends on."""
    store, depends = _reads_store(root), f'{_reader_digest()} {depends}'
    kept = store.get(question, depends) if store else None
    if isinstance(kept, dict) and 'document' in kept and 'paths' in kept:
        return kept
    found = sources()
    classes = _csharp.read_settings_classes(found)
    read = {'document': defaults_document(classes=classes), 'paths': class_paths(found, classes)}
    if store:
        store.put(question, depends, read)
    return read


def read_commit(revision, root=ROOT):
    """Our settings as they were at a commit (_read_once's shape). CalledProcessError when git does not know the revision."""
    commit = subprocess.run(['git', 'rev-parse', '--verify', '--quiet', '--end-of-options', f'{revision}^{{commit}}'], cwd=root,
                            capture_output=True, text=True, encoding='utf-8', check=True).stdout.strip()
    return _read_once(f'commit {commit}', '', lambda: sources_at(commit, root), root)


def read_tree(root=ROOT):
    """Our settings as the working tree has them now (_read_once's shape)."""
    files = sorted(p for p in Path(root, 'src').rglob('*.cs') if is_source(p.as_posix()))
    return _read_once('working tree', _files_digest(root, files), lambda: sources_now(root), root)


def keyed_texts(root=ROOT):
    """{key: English text} from every mod's Keyed language files."""
    texts = {}
    for file in Path(root, 'mods').glob('*/**/Languages/English/Keyed/*.xml'):
        try:
            for element in ET.parse(file).getroot():
                if isinstance(element.tag, str) and element.text:
                    texts.setdefault(element.tag, element.text.strip())
        except (ET.ParseError, OSError):
            continue
    return texts


def _label_fingerprint(root, options, reader=None):
    """A digest of what one mod's labels are read from: the C# files its table names and the mod's Keyed files (by path, size and
    time), the table's options, and the reader's own code. The same digest means the same labels."""
    root, files = Path(root), []
    for pattern in options.get('sources') or ['.']:
        for base in sorted(root.glob(pattern)):
            files += [base] if base.is_file() else sorted(p for p in base.rglob('*.cs') if is_source(p.as_posix()))
    files += sorted((root / options['mod']).glob('**/Languages/*/Keyed/*.xml'))
    code = getattr(sys.modules.get(getattr(reader, '__module__', None)), '__file__', None)
    read_by = hashlib.sha1(Path(code).read_bytes()).hexdigest() if code else ''
    return _files_digest(root, files, json.dumps(options, sort_keys=True) + read_by)


def _files_digest(root, files, also=''):
    """A digest of files by path, size and time, and of the text `also`."""
    digest = hashlib.sha1(also.encode('utf-8'))
    for path in files:
        try:
            stat = path.stat()
        except OSError:
            continue
        digest.update(f'{path.relative_to(root).as_posix()}|{stat.st_size}|{stat.st_mtime_ns}\n'.encode('utf-8'))
    return digest.hexdigest()


def window_labels(root=ROOT, progress=None, mods=None):
    """{mod folder: {saved key: label}} as each settings window shows it, read from the window's drawing code by the kit's
    settings reader (the one that writes docs/development/settings-reference.md) for every mod config/doc-tables.json lists, or
    only for the mod folders in `mods`. It finds the labels of mods whose keys do not follow the Prefix_SettingThing naming
    (D'thorga Radio Framework's terminalNoise, D'thorga Farming's). D'thorga Framework's alone take nine seconds, so each mod's are
    kept in the kit's cache until one of its own files changes. {} when the kit has no reader or the config cannot be read."""
    try:
        from phobos_modkit.doc_tables import settings_reader
        config = json.loads(Path(root, 'config', 'doc-tables.json').read_text(encoding='utf-8'))
    except (ImportError, OSError, ValueError):
        return {}
    tables = [t.get('options') or {} for t in config.get('tables', []) if t.get('kind') == 'mod-settings']
    tables = [t for t in tables if t.get('mod') and (mods is None or Path(t['mod']).name in mods)]
    store = _labels_store(root)
    try:
        kept = json.loads(store.read_text(encoding='utf-8'))
        kept = kept['mods'] if kept.get('format') == LABELS_FORMAT else {}
    except (OSError, ValueError, AttributeError, KeyError):
        kept = {}
    labels, fresh = {}, False
    for position, options in enumerate(tables, 1):
        name, reader = Path(options['mod']).name, settings_reader(options.get('game'))
        if reader is None:
            continue
        fingerprint = _label_fingerprint(root, options, reader)
        was = kept.get(options['mod'])
        if not was or was.get('fingerprint') != fingerprint:
            if progress:
                progress(f'Reading the settings window labels of {name}', position, len(tables))
            found = {}
            for setting in reader(Path(root), options).settings:
                if setting.label:
                    found.setdefault(setting.key, setting.label)
            was = kept[options['mod']] = {'fingerprint': fingerprint, 'labels': found}
            fresh = True
        labels[name] = {**was['labels'], **labels.get(name, {})}
    if fresh:
        store.parent.mkdir(parents=True, exist_ok=True)
        store.write_text(json.dumps({'format': LABELS_FORMAT, 'mods': kept}), encoding='utf-8')
    return labels


def _labels_store(root=ROOT):
    from phobos_modkit import cache as derived
    return derived.folder(LABELS_CACHE) / f'{Path(root).resolve().name}.json'


def setting_label(key, texts, window=None):
    """The settings window's label for a saved key: what the window's own code shows (`window`, one mod's {key: label} from
    window_labels), else, for a setting the code no longer draws, the label beside the key where the mod follows its own naming
    (Prefix_Thing beside Prefix_SettingThing); None when no label is found."""
    if window and window.get(key):
        return window[key]
    prefix, _, rest = key.partition('_')
    for candidate in (f'{prefix}_Setting{rest}', f'{key}Label', f'{key}_Label', key):
        if rest and candidate in texts:
            return texts[candidate]
    return None


def report_changes(argv, out=None):
    out = out or sys.stdout
    as_json = '--json' in argv
    argv = [a for a in argv if a != '--json']
    if len(argv) != 2 or argv[0] != '--since':
        print('usage: mod-settings.py changes --since REV [--json]', file=sys.stderr)
        return 2
    try:
        old = read_commit(argv[1])
    except subprocess.CalledProcessError as error:
        print(f'git could not read {argv[1]}: {(error.stderr or "no such commit").strip()}', file=sys.stderr)
        return 2
    new = read_tree()
    found = changes(old['document'], new['document'])
    if as_json:
        # The labels take seconds to read, so they are read only for the mods with something to label.
        mods = mods_of_paths([new['paths'], old['paths']]) if found else {}
        texts = keyed_texts() if found else {}
        window = window_labels(mods={mods.get(change[0]) for change in found}) if found else {}
        json.dump([{'mod': mods.get(cls), 'class': cls, 'key': key,
                    'label': setting_label(key, texts, window.get(mods.get(cls) or '')), 'what': what,
                    'before': before, 'after': after} for cls, key, what, before, after in found], out)
        out.write('\n')
        return 0
    if not found:
        print(f'No setting of ours was added, removed or given a new default since {argv[1]}.', file=out)
        return 0
    print(f'{len(found)} setting change(s) since {argv[1]}:', file=out)
    for cls, key, what, before, after in found:
        text = {'added': f'added, default {after!r}', 'removed': f'removed (was {before!r})',
                'default': f'default changed from {before!r} to {after!r}'}[what]
        print(f'  {cls}: {key} {text}', file=out)
    return 0


# Commits whose changes touch a settings class: a saved key, its default, or the class itself.
SETTINGS_TOUCHED = r'Scribe_Values\.Look|:\s*ModSettings'
HISTORY_CACHE = 'mod-settings-history'
HISTORY_FORMAT = 1
LABELS_CACHE = 'mod-settings-labels'
LABELS_FORMAT = 2


def history_commits(root=ROOT):
    """[(commit, ISO time, subject)] of every commit whose diff touches a settings class under src/, oldest first."""
    out = subprocess.run(['git', '-c', 'core.fsmonitor=false', 'log', '--reverse', '--format=%H%x1f%cI%x1f%s', '-G', SETTINGS_TOUCHED,
                          '--', 'src'], cwd=root, capture_output=True, text=True, encoding='utf-8', check=True).stdout
    return [tuple(line.split('\x1f', 2)) for line in out.splitlines() if line.count('\x1f') == 2]


def _history_store(root=ROOT):
    from phobos_modkit import cache as derived
    return derived.folder(HISTORY_CACHE) / f'{Path(root).resolve().name}.json'


def _changed_in(commit, root=ROOT):
    """What one commit changed in our settings: [{mod, class, key, what, before, after}] against its first parent."""
    try:
        old_sources = sources_at(f'{commit}^', root)
    except subprocess.CalledProcessError:
        old_sources = {}    # the repository's first commit
    new_sources = sources_at(commit, root)
    mods = class_mods([new_sources, old_sources], root)
    return [{'mod': mods.get(cls), 'class': cls, 'key': key, 'what': what, 'before': before, 'after': after}
            for cls, key, what, before, after in changes(defaults_document(sources=old_sources),
                                                         defaults_document(sources=new_sources))]


def settings_history(root=ROOT, progress=None):
    """Every setting of ours ever added, removed or given a new default, oldest first: [{time, commit, subject, mod, class, key,
    label, what, before, after}], with the working tree's changes not yet committed last (commit None). A commit never changes, so
    what each one changed is kept in the kit's cache and only new commits are read."""
    store = _history_store(root)
    try:
        kept = json.loads(store.read_text(encoding='utf-8'))
        if kept.get('format') != HISTORY_FORMAT:
            kept = {}
    except (OSError, ValueError, AttributeError):
        kept = {}
    commits = kept.setdefault('commits', {})
    found, fresh = [], False
    listed = history_commits(root)
    for position, (commit, when, subject) in enumerate(listed, 1):
        if commit not in commits:
            if progress:
                progress(f'Reading what {commit[:8]} changed in our settings', position, len(listed))
            commits[commit] = _changed_in(commit, root)
            fresh = True
        found += [{'time': when, 'commit': commit, 'subject': subject, **change} for change in commits[commit]]
    head = read_commit('HEAD', root)
    now = read_tree(root)
    mods = mods_of_paths([now['paths'], head['paths']], root)
    from datetime import datetime, timezone
    when = datetime.now(timezone.utc).isoformat(timespec='seconds')
    found += [{'time': when, 'commit': None, 'subject': None, 'mod': mods.get(cls), 'class': cls, 'key': key, 'what': what,
               'before': before, 'after': after}
              for cls, key, what, before, after in changes(head['document'], now['document'])]
    if fresh:
        kept['format'] = HISTORY_FORMAT
        store.parent.mkdir(parents=True, exist_ok=True)
        store.write_text(json.dumps(kept), encoding='utf-8')
    texts, window = keyed_texts(root), window_labels(root, progress)
    for change in found:
        change['label'] = setting_label(change['key'], texts, window.get(change.get('mod') or ''))
    return found


def report_history(argv, out=None):
    out = out or sys.stdout
    try:
        _modkit.ensure()
    except _modkit.MissingModKit as missing:
        print(missing, file=sys.stderr)
        return 2
    try:
        found = settings_history()
    except subprocess.CalledProcessError as error:
        print(f'git could not read the history: {(error.stderr or "").strip()}', file=sys.stderr)
        return 2
    if '--json' in argv:
        json.dump(found, out)
        out.write('\n')
        return 0
    print(f'{len(found)} setting change(s) in the history of our settings:', file=out)
    for change in found:
        print(f"  {change['time'][:10]} {(change['commit'] or 'not committed')[:8]} {change['key']} {change['what']}", file=out)
    return 0


def defaults_document(root=ROOT, sources=None, classes=None):
    """{schemaVersion, classes: {settings class: {key: {default, initial, field}}}} from every ModSettings class in src/, or in the
    sources given, or from the classes already read."""
    if classes is None:
        classes = _csharp.read_settings_classes(sources if sources is not None else sources_now(root))
    document = {'schemaVersion': 1, 'classes': {}}
    for name, cls in sorted(classes.items()):
        entries = {}
        for key in _csharp.all_keys(cls, classes):
            entry = {'default': key.default, 'field': key.field}
            if key.initial is not None:
                entry['initial'] = key.initial
            entries[key.key] = entry
        document['classes'][name] = entries
    return document


def report_defaults(argv, out=None):
    """defaults_document of the working tree with each key's settings window label, for a program (config/installs.json names it)."""
    out = out or sys.stdout
    if argv != ['--json']:
        print('usage: mod-settings.py defaults --json', file=sys.stderr)
        return 2
    read = read_tree()
    mods, texts, window = mods_of_paths([read['paths']]), keyed_texts(), window_labels()
    document = {**read['document'], 'classes': {}}
    for cls, entries in read['document']['classes'].items():
        labels = window.get(mods.get(cls) or '')
        document['classes'][cls] = {key: {**entry, 'label': setting_label(key, texts, labels)} for key, entry in entries.items()}
    json.dump(document, out)
    out.write('\n')
    return 0


def main(argv=None, out=None):
    argv = list(sys.argv[1:] if argv is None else argv)
    if argv[:1] == ['changes']:
        return report_changes(argv[1:], out)
    if argv[:1] == ['history']:
        return report_history(argv[1:], out)
    if argv[:1] == ['defaults']:
        return report_defaults(argv[1:], out)
    try:
        _modkit.ensure()
    except _modkit.MissingModKit as missing:
        print(missing, file=sys.stderr)
        return 2
    from phobos_modkit.games.rimworld.settings_cli import main as rimworld_settings
    if not any(arg in CHOOSERS for arg in argv) and not any(a in ('-h', '--help') for a in argv):
        argv += ['--mod', OUR_MODS]
    if out is None and hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    handle, defaults = tempfile.mkstemp(prefix='phobos-settings-defaults-', suffix='.json')
    try:
        with os.fdopen(handle, 'w', encoding='utf-8') as file:
            json.dump(defaults_document(), file)
        if not any(a in ('-h', '--help') for a in argv) and '--defaults' not in argv:
            argv += ['--defaults', defaults]
        return rimworld_settings(argv, settings_file=deploy.SETTINGS_FILE, out=out)
    finally:
        os.remove(defaults)


if __name__ == '__main__':
    sys.exit(main())
