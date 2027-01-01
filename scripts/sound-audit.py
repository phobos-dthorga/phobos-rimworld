"""Which of our things have no sound, which borrow another's, and which sounds were made and never put in.

Asked for by the owner on 1 Jan 2027 ("I want SFX to be incorporated into everything where appropriate"); the plan it serves is in
docs/development/art-and-sound/sound-catalogue.md. It reads our Defs (with the game's, for what they inherit), our C#, and
assets/phobos-sounds. It starts no game, opens no sound file and writes nothing.

    python scripts/sound-audit.py                        the counts: each mod's machines, work tables, vehicles, items, jobs and recipes
    python scripts/sound-audit.py list --state silent    the things themselves; also borrowed, game, own, accepted
    python scripts/sound-audit.py list --mod PhobosRadioFramework --kind machine
    python scripts/sound-audit.py waiting                made or picked and not put in: the owner's picks first, then tries by S number
    python scripts/sound-audit.py borrowed               each sound of ours that more than one thing makes, and who
    python scripts/sound-audit.py unused                 SoundDefs of ours that nothing names, and recordings no SoundDef plays
    python scripts/sound-audit.py screens                buttons, switches, windows, letters and messages in our code
    python scripts/sound-audit.py --json                 any of these as JSON

What it calls things:
  - own: it makes at least one sound of ours that no other kind of thing is the home of. borrowed: every sound of ours it makes belongs to
    another thing (config/sound-audit.json, "homes"). game: only the game's. silent: none. accepted: silent on purpose, with the reason.
  - being built, dropped, picked up, hit or destroyed is not counted as a thing's sound ("handling" in the config).
  - a rule outside a thing may make its sound (a dock's water, by the map): the config's "elsewhere" says so.
  - a work table sounds as its recipes do, a job as its driver or the toils it borrows do.

Its limits:
  - It reads what is written, never what is heard: a sound named by a Def may still be too quiet, or play only in a rare state.
  - A sound played by C# is found in the classes a thing names and their bases, not through other classes those call.
  - A variant made from the same kind of part ("variants" in the config) is counted once for its family.
A next game would need its own reading of which things there are; the counts, the config and the waiting list hold no game's rules.
"""
from __future__ import annotations

import argparse
from collections import Counter, defaultdict
import fnmatch
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)

ROOT = Path(__file__).resolve().parents[1]
STATES = ('silent', 'borrowed', 'game', 'own', 'accepted')
KINDS = ('machine', 'work table', 'vehicle', 'building', 'weapon', 'item', 'other thing', 'recipe', 'job', 'weather')

CLASS = re.compile(r'^([ \t]*)(?:public |internal |private |protected |static |sealed |abstract |partial )*class\s+(\w+)(?:<[^>{]*>)?[^:{\n]*(?::\s*([\w.]+))?',
                   re.M)
PLAYS = re.compile(r'PlayOneShot|TrySpawnSustainer|PlaySustainerOrSound|PlaySoundAt|\bSustainedSound\b|\.WithEffect\(|soundWorking|DoRecipeWork\b')
STATIC_SOUND = re.compile(r'\b\w*SoundDefOf\.(\w+)')
SOUND_FIELD = re.compile(r'public SoundDef\??\s+(\w+)\s*;')
METHOD = re.compile(r'^ {4}(?! )(?:[\w<>\[\]?,.()]+ )+(\w+)(?:<\w+>)?\(', re.M)
NOT_METHODS = {'if', 'for', 'foreach', 'while', 'switch', 'return', 'new', 'lock', 'using', 'catch'}
CALL = re.compile(r'(?:\b([A-Z]\w*)|\w|\)|\]|\?)\.(\w+)\(')
COMP_CLASS = re.compile(r'compClass\s*=\s*typeof\((\w+)\)')


class Code:
    """Our C# classes by name: each one's text, its base, the sounds it names and the sound fields its Def could fill."""

    def __init__(self, sources):
        self.body, self.base, self.playing = defaultdict(str), {}, {}
        for source in sources:
            starts = list(CLASS.finditer(source))
            for match, after in zip(starts, starts[1:] + [None]):
                text = source[match.start():after.start() if after else len(source)]
                # A class inside another is brought to the margin, so that a method is always four spaces in.
                self.body[match[2]] += re.sub('^' + match[1], '', text, flags=re.M) if match[1] else text
                if match[3]:
                    self.base.setdefault(match[2], match[3].rsplit('.', 1)[-1])
        self._find_playing()

    def _methods(self, name):
        """(method, its text) for each method of a class, a method running to the next one's first line."""
        body = self.body[name]
        starts = [m for m in METHOD.finditer(body) if m[1] not in NOT_METHODS and not m[0].split()[0] in NOT_METHODS]
        return [(m[1], body[m.start():after.start() if after else len(body)]) for m, after in zip(starts, starts[1:] + [None])]

    def _find_playing(self):
        """{(class, method): the sounds it names} of each method that plays a sound itself, or calls one that does (three steps)."""
        methods = defaultdict(str)
        for name in self.body:
            for method, text in self._methods(name):
                methods[name, method] += text
        self.declared = Counter(method for _, method in methods)
        self.home_of = {method: name for name, method in methods}
        calls = {key: self._calls(text, key[0]) for key, text in methods.items()}
        self.playing = {key: set(STATIC_SOUND.findall(text)) for key, text in methods.items() if PLAYS.search(text)}
        for _ in range(3):
            self.playing.update({key: set().union(*(self.playing[k] for k in found)) for key, called in calls.items()
                                 if key not in self.playing and (found := called & self.playing.keys())})

    def _calls(self, text, own=''):
        """The methods of ours a text calls: by class name, within its own class, or on an object when one class alone has a method so named."""
        found = set()
        for owner, method in CALL.findall(text):
            found.add((owner, method) if owner in self.body else (self.home_of[method], method) if self.declared[method] == 1 else None)
        if own:
            found |= {(own, method) for method in re.findall(r'(?<![.\w])(\w+)\(', text)}
        return found - {None}

    def _called(self, text):
        return self._calls(text) & self.playing.keys()

    def family(self, name):
        """The class, its bases and, for a comp's properties, the comp it makes: every class of ours whose code it runs."""
        found, queue = [], [name.rsplit('.', 1)[-1]]
        while queue:
            name = queue.pop()
            if name in found or name not in self.body:
                continue
            found.append(name)
            queue += COMP_CLASS.findall(self.body[name])
            if name in self.base:
                queue.append(self.base[name])
        return found

    def sounds(self, name):
        found = {s for c in self.family(name) for s in STATIC_SOUND.findall(self.body[c])}
        return found.union(*(self.playing[key] for c in self.family(name) for key in self._called(self.body[c])))

    def plays(self, name):
        return any(PLAYS.search(self.body[c]) or self._called(self.body[c]) for c in self.family(name))

    def fields(self, name):
        return {f for c in self.family(name) for f in SOUND_FIELD.findall(self.body[c])}


class Thing:
    def __init__(self, name, label, mod, kind, file):
        self.name, self.label, self.mod, self.kind, self.file = name, label, mod, kind, file
        self.sounds, self.waiting_fields, self.why, self.state = set(), set(), '', 'silent'

    def as_dict(self):
        return {'name': self.name, 'label': self.label, 'mod': self.mod, 'kind': self.kind, 'state': self.state, 'file': self.file,
                'sounds': sorted(self.sounds), 'emptyFields': sorted(self.waiting_fields), 'why': self.why}


def _child(node, tag):
    found = node.find(tag)
    return '' if found is None or found.text is None else found.text.strip()


def _named(node, names, skip):
    """The names in this set that a Def's text holds, outside the fields skipped."""
    found, queue = set(), [node]
    while queue:
        element = queue.pop()
        if element.tag in skip:
            continue
        value = (element.text or '').strip()
        if value in names:
            found.add(value)
        queue.extend(element)
    return found


def _classes(node):
    """Every class a Def names: its comps, extensions, and the class fields."""
    found = set()
    for element in node.iter():
        if element.get('Class'):
            found.add(element.get('Class'))
        if isinstance(element.tag, str) and element.tag.endswith('Class') and element.text:
            found.add(element.text.strip())
    return found


def kind_of(tag, node, classes, config):
    """What a Def is to this audit, or None when it is nothing a player would hear or miss."""
    if tag == 'RecipeDef':
        return 'recipe'
    if tag == 'JobDef':
        return 'job'
    if tag in ('WeatherDef', 'GameConditionDef'):
        return 'weather'
    if tag.endswith('VehicleDef'):
        return 'vehicle'
    if tag != 'ThingDef':
        return None
    category = _child(node, 'category')
    short = {c.rsplit('.', 1)[-1] for c in classes}
    if category == 'Building' or node.find('building') is not None:
        if 'WorkTable' in _child(node, 'thingClass') or node.find('recipes') is not None:
            return 'work table'
        if any(fnmatch.fnmatch(c, pattern) for c in short for pattern in config['machineComps']):
            return 'machine'
        return 'building'
    if node.find('verbs') is not None and category == 'Item':
        return 'weapon'
    return 'item' if category == 'Item' else 'other thing'


def _at_home(name, sound, homes):
    return any(fnmatch.fnmatch(name, pattern) for pattern in homes.get(sound, ()))


def state_of(thing, ours, homes, generic):
    """own, borrowed, game or silent, from the sounds a thing makes."""
    mine = thing.sounds & ours
    voices = {s for s in mine if s not in generic}
    if any(not homes.get(s) or _at_home(thing.name, s, homes) for s in voices):
        return 'own'
    if voices:
        return 'borrowed'
    return 'own' if mine else 'game' if thing.sounds else 'silent'


def judge(nodes, ours, game, code, config):
    """The audited things. nodes: [(tag, resolved node, mod, file)], ours and game: the SoundDef names of each side."""
    sounds, handling = ours | game, set(config['handling'])
    holders, held = {}, {}
    for tag, node, _, _ in nodes:
        if '.' in tag and not tag.endswith('VehicleDef') and not tag.endswith('UpgradeDef'):
            holders[_child(node, 'defName')] = node
    for name, node in holders.items():
        held[name] = _named(node, sounds, handling)
    things, recipes_at, sound_of = [], defaultdict(set), {}
    for tag, node, mod, file in nodes:
        classes = _classes(node)
        kind, name = kind_of(tag, node, classes, config), _child(node, 'defName')
        if kind is None or not name:
            continue
        thing = Thing(name, _child(node, 'label') or _child(node, 'reportString') or name, mod, kind, file)
        thing.sounds = _named(node, sounds, handling)
        for other in _named(node, set(holders), set()):
            thing.sounds |= held[other]
        for c in classes:
            # A sound C# plays is played in some state of some things: where the config names its home, only its home is given it.
            thing.sounds |= {s for s in code.sounds(c) & sounds if not config['homes'].get(s) or _at_home(name, s, config['homes'])}
            thing.waiting_fields |= {f for f in code.fields(c) if node.find('.//' + f) is None and not any(
                holders[h].find('.//' + f) is not None for h in _named(node, set(holders), set()))}
        thing.sounds |= set(config['elsewhere'].get(name, ())) & sounds
        if kind == 'job' and not thing.sounds and code.plays(_child(node, 'driverClass')):
            thing.sounds.add('(its work)')
        if kind == 'job' and not code.family(_child(node, 'driverClass')):
            thing.sounds.add("(the game's own job)")
        if kind == 'recipe':
            sound_of[name] = thing.sounds
            for user in node.findall('recipeUsers/li'):
                recipes_at[(user.text or '').strip()].add(name)
        things.append(thing)
        for recipe in node.findall('recipes/li'):
            recipes_at[name].add((recipe.text or '').strip())
    for thing in things:
        if thing.kind == 'work table':
            for recipe in recipes_at[thing.name]:
                thing.sounds |= sound_of.get(recipe, {'(a recipe of the game)'})
        thing.state = state_of(thing, ours, config['homes'], set(config['generic']))
        if thing.state == 'silent':
            for entry in config['silent']:
                if entry.get('kind', thing.kind) == thing.kind and any(fnmatch.fnmatch(thing.name, p) for p in entry['things']):
                    thing.state, thing.why = 'accepted', entry['reason']
                    break
    return things


def read_nodes(root):
    """Our Defs with what they inherit, the SoundDefs of ours and of the game, and whether the game was read."""
    _modkit.ensure()
    from phobos_modkit.games.rimworld import loading, paths
    from phobos_modkit.games.rimworld.def_check_cli import installed_mods
    from phobos_modkit.games.rimworld.mod_xml import ModXml, resolve_defs
    mods = []
    for folder in sorted((root / 'mods').iterdir()):
        if (folder / 'About' / 'About.xml').is_file():
            sets = loading.load_folders_by_version(folder)
            mods.append(ModXml(folder, folder.name, sets[max(sets, key=loading.version_key)], lines=False))
    others = []
    game = paths.game_path(None, None, None)
    if game and Path(game, 'Data').is_dir():
        others = [ModXml(folder, package, [folder], lines=False) for package, (folder, source) in sorted(installed_mods(game, None).items())
                  if source == 'Ludeon']
    nodes, owner, ours = [], {}, set()
    for files in others + mods:
        for node, source in files.defs:
            nodes.append((node, source))
            owner[id(node)] = files.label
            if files in mods:
                ours.add(id(node))
    our_sounds = {_child(n, 'defName') for n, _ in nodes if n.tag == 'SoundDef' and id(n) in ours} - {''}
    game_sounds = {_child(n, 'defName') for n, _ in nodes if n.tag == 'SoundDef' and id(n) not in ours} - {''}
    resolved, _, _ = resolve_defs(nodes, owner, wanted=lambda n: id(n) in ours)
    out = [(tag, node, owner[id(node)], source) for tag, found in resolved.items() for node, source in found]
    return out, our_sounds, game_sounds, bool(others), mods


def read_code(root):
    return Code(path.read_text(encoding='utf-8-sig') for path in sorted((root / 'src').rglob('*.cs')) if 'obj' not in path.parts)


def waiting(root, settled=()):
    """What was made and is not in a mod: the owner's picks, then the tries of each request that carries an S number."""
    folder = root / 'assets' / 'phobos-sounds'
    exports = json.loads((folder / 'exports.json').read_text(encoding='utf-8'))['exports']
    picks = json.loads((folder / 'picks.json').read_text(encoding='utf-8'))['picks']
    shipped = {Path(e['candidate']).name.rsplit('.', 1)[0] for e in exports if e.get('candidate')}
    subjects = {name.rsplit('-', 1)[0] for name in shipped}
    picked = [p for p in picks if p.get('candidate') and Path(p['candidate']).name.rsplit('.', 1)[0] not in shipped]
    picked_subjects = {p['candidate'].split('/')[0] for p in picks if p.get('candidate')}
    tries = []
    for path in sorted((folder / 'requests').glob('*.json')):
        entries = json.loads(path.read_text(encoding='utf-8'))
        for entry in entries if isinstance(entries, list) else entries.get('requests', []):
            name = entry.get('name', '')
            plan = entry.get('art_plan') or {}
            if name and name not in subjects | picked_subjects and not any(fnmatch.fnmatch(name, p) for p in settled):
                tries.append({'request': path.name, 'name': name, 'sound': plan.get('sound', ''), 'why': plan.get('why', ''),
                              'triesHere': len(list((folder / 'generated' / name).glob('*.flac')))})
    return picked, tries


def unused(nodes, ours, code, mods):
    """SoundDefs of ours that no Def, patch or C# names, and recordings no SoundDef plays."""
    named = set()
    for tag, node, _, _ in nodes:
        if tag != 'SoundDef':
            named |= _named(node, ours, set())
    for files in mods:
        for patch, _ in files.patches:
            named |= _named(patch, ours, set())
    for body in code.body.values():
        named |= {word for word in re.findall(r'\b(\w+)\b(?!\s*=\s*null!)', body) if word in ours}
    clips, folders = set(), set()
    for tag, node, _, _ in nodes:
        if tag == 'SoundDef':
            clips |= {(e.text or '').strip() for e in node.iter('clipPath')}
            folders |= {(e.text or '').strip().rstrip('/') for e in node.iter('clipFolderPath')}
    loose = []
    for files in mods:
        for path in sorted(files.folder.rglob('*.ogg')):
            clip = path.as_posix().split('/Sounds/', 1)[-1].rsplit('.', 1)[0]
            if clip not in clips and not any(clip.startswith(f + '/') for f in folders):
                loose.append(path.relative_to(files.folder.parent).as_posix())
    return sorted(ours - named), loose


def screens(code, nodes):
    """What our C# puts on screen, and how many of each name a sound."""
    counts = Counter()
    for name, body in code.body.items():
        for made in re.finditer(r'new (Command_\w+)', body):
            counts[made[1]] += 1
        counts['activateSound set'] += len(re.findall(r'activateSound\s*=', body))
        counts['switches with our own click'] += len(re.findall(r'\.AsPhysicalSwitch\(\)', body))
        counts['buttons inside windows'] += len(re.findall(r'\bButton(?:Text|Image)\(', body))
        for kind in re.findall(r'LetterDefOf\.(\w+)', body):
            counts['letter: ' + kind] += 1
        for kind in re.findall(r'MessageTypeDefOf\.(\w+)', body):
            counts['message: ' + kind] += 1
    for tag, node, _, _ in nodes:
        if tag == 'LetterDef':
            counts['letter kind of ours, its sound named' if _child(node, 'arriveSound') else "letter kind of ours, the game's usual sound"] += 1
    return counts


def _table(rows, heads, out):
    print('| ' + ' | '.join(heads) + ' |\n|' + ' --- |' * len(heads), file=out)
    for row in rows:
        print('| ' + ' | '.join(str(cell) for cell in row) + ' |', file=out)


def main(argv=None, out=None, root=ROOT):
    parser = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    parser.add_argument('report', nargs='?', default='counts', choices=('counts', 'list', 'waiting', 'borrowed', 'unused', 'screens'))
    parser.add_argument('--mod')
    parser.add_argument('--kind', choices=KINDS)
    parser.add_argument('--state', choices=STATES)
    parser.add_argument('--json', action='store_true')
    args = parser.parse_args(argv)
    if out is None:
        out = sys.stdout
        if hasattr(out, 'reconfigure'):
            out.reconfigure(encoding='utf-8', errors='replace')
    config = json.loads((root / 'config' / 'sound-audit.json').read_text(encoding='utf-8'))
    if args.report == 'waiting':
        picked, tries = waiting(root, [name for entry in config['settled'] for name in entry['requests']])
        if args.json:
            print(json.dumps({'picked': picked, 'tries': tries}, indent=1), file=out)
            return 0
        print(f'# Made and not put in: {len(picked)} picked tries, {len(tries)} subjects with no pick\n\n## Picked by the owner\n', file=out)
        _table([(p['candidate'].split('/')[-1], p.get('use', '')) for p in picked], ('Try', 'For'), out)
        print('\n## Asked for, with no pick in picks.json or exports.json\n', file=out)
        _table([(t['sound'] or '-', t['name'], t['triesHere'], t['request']) for t in tries], ('ID', 'Request', 'Tries on this PC', 'File'), out)
        return 0
    try:
        nodes, ours, game, game_read, mods = read_nodes(root)
    except _modkit.MissingModKit as missing:
        print(missing, file=sys.stderr)
        return 2
    code = read_code(root)
    if not game_read:
        print("The game was not found, so what our Defs inherit from it is missing and its sounds are not known.\n", file=sys.stderr)
    if args.report == 'unused':
        names, loose = unused(nodes, ours, code, mods)
        if args.json:
            print(json.dumps({'soundDefs': names, 'recordings': loose}, indent=1), file=out)
        else:
            print(f'# Nothing names {len(names)} SoundDefs; no SoundDef plays {len(loose)} recordings\n', file=out)
            print('\n'.join('- ' + n for n in names + loose), file=out)
        return 0
    if args.report == 'screens':
        counts = screens(code, nodes)
        if args.json:
            print(json.dumps(counts, indent=1), file=out)
        else:
            _table(sorted(counts.items()), ('What', 'Places in our code'), out)
        return 0
    things = [t for t in judge(nodes, ours, game, code, config)
              if (not args.mod or t.mod == args.mod) and (not args.kind or t.kind == args.kind)]
    if args.report == 'borrowed':
        makers = defaultdict(list)
        for thing in things:
            for sound in thing.sounds & ours:
                makers[sound].append(thing)
        rows = [(s, 'shared on purpose' if s in config['generic'] else ', '.join(config['homes'].get(s, ['no home named'])),
                 ', '.join(t.name for t in who)) for s, who in sorted(makers.items()) if len(who) > 1]
        print(json.dumps(rows, indent=1), file=out) if args.json else _table(rows, ('Sound', 'Its home', 'Who makes it'), out)
        return 0
    if args.report == 'list':
        things = [t for t in things if not args.state or t.state == args.state]
        if args.json:
            print(json.dumps([t.as_dict() for t in things], indent=1), file=out)
            return 0
        _table([(t.mod, t.kind, t.name, t.label, t.state, ', '.join(sorted(t.sounds)) or t.why or
                 ('could name: ' + ', '.join(sorted(t.waiting_fields)) if t.waiting_fields else '')) for t in
                sorted(things, key=lambda t: (t.mod, KINDS.index(t.kind), t.name))],
               ('Mod', 'Kind', 'Def', 'What it is', 'State', 'Sounds, or why not'), out)
        return 0
    counts = Counter((t.mod, t.kind, t.state) for t in things)
    groups = sorted({key[:2] for key in counts}, key=lambda g: (g[0], KINDS.index(g[1])))
    if args.json:
        print(json.dumps([{'mod': m, 'kind': k, **{s: counts[m, k, s] for s in STATES}} for m, k in groups], indent=1), file=out)
        return 0
    total = Counter(t.state for t in things)
    print(f"# {len(things)} things of ours: {total['silent']} silent, {total['borrowed']} borrowing, {total['game']} with the game's sounds, "
          f"{total['own']} with their own, {total['accepted']} silent on purpose\n", file=out)
    _table([(m, k, *(counts[m, k, s] or '' for s in STATES)) for m, k in groups], ('Mod', 'Kind', *(s.capitalize() for s in STATES)), out)
    return 0


if __name__ == '__main__':
    sys.exit(main())
