"""How many buttons (gizmos) our mods put on the command bar: every place our C# makes one, sorted by kind, and what each host can show.

Asked for by the owner on 30 Dec 2026 ("We really need to do something about the gizmo overload"), for the record
docs/development/screens-and-first-steps/gizmo-crowding.md. It reads our own source and Defs only, and starts no game.

    python scripts/gizmo-count.py                     totals: by kind, by folder, and the hosts that can show most
    python scripts/gizmo-count.py list --over 15      every host that can show 15 or more of ours, worst case
    python scripts/gizmo-count.py host NAME           one host (a class, or part of its name): each button, its kind, file and line
    python scripts/gizmo-count.py loads               every switch our Defs declare (a load with a switch), by the Def that holds it
    python scripts/gizmo-count.py loads --vehicle DEF  the switches a vehicle's loadout declares, parents included
    python scripts/gizmo-count.py game                the last count taken in the running game, from its log (below); --log FILE for another
    python scripts/gizmo-count.py --json              any of these as JSON

The count in the running game (Framework 0.1035.0): with dev mode on, select something and press "Command bar: count buttons" in the debug
actions menu. It writes every button of what is selected to the log, the game's and every mod's, with the mod that made each and the tile it
sits in; `game` reads the last such entry, and --all every one the log holds.

What it finds:
  - a button: each `new Command_...` or `new ...Gizmo` in src/, with its label (in English, from the Keyed files) and its kind:
    switch (a toggle), menu, window, target, stop, emergency, action, dev-only; "one per item" when it is made inside a loop.
  - a host: a class whose own method the game asks for buttons (CompGetGizmosExtra, GetGizmos and the like), or a Harmony patch that
    adds to another class's buttons. What a host can show is every button its method reaches through our own button methods.
  - a tile: a button our code sends through `.In(BarFamilyDefOf.X, "id")` is gathered with the others of its family into one tile, unless the
    player's settings say otherwise. "Drawn at most" counts each family once.

Its limits, said in every report:
  - Worst case, never what one thing shows: it does not weigh the conditions (gear fitted, research done, a state), so a host's count
    is the most it could ever show. Each button's nearest condition is printed so a reader can judge.
  - It cannot see other mods' buttons, or the game's own.
  - A switch declared in a Def (an electrical load) is one button for each load a vehicle really has: `loads` lists them, but which a
    given vehicle shows is the game's to say (its `available` conditions and fittings). Only a count taken in the running game is exact.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

# Method names the game calls for a thing's buttons. A class that overrides one is a host.
ROOT_METHODS = {
    'CompGetGizmosExtra', 'GetGizmos', 'CompGetWornGizmosExtra', 'GetWornGizmosExtra', 'GetCaravanGizmos', 'GetTransportPodsGizmos',
    'CompGetGizmosSelf', 'GetGizmosExtra', 'CompGetExtraGizmos', 'GetZoneAddGizmos', 'GetExtraGizmos',
}
SITE = re.compile(r'\bnew\s+((?:[\w]+\.)*\w*(?:Command|Gizmo)\w*)\s*(?:[({]|$)')
SIGNATURE = re.compile(
    r'^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|private|internal|protected|static|override|virtual|sealed|new|async)\s+)+'
    r'(?P<returns>[\w<>\[\]?,. ]+?)\s+(?P<name>\w+)\s*\((?P<params>.*)$')
CLASS = re.compile(r'^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|private|internal|protected|static|sealed|abstract|partial|readonly|file|unsafe)\s+)*'
                   r'(?:class|struct|record(?:\s+(?:struct|class))?|interface)\s+(\w+)')
# A button gathered into a family's tile (src/PhobosFramework.Vehicles/CommandBar). The classes below are not buttons of their own.
FOLD = re.compile(r'\.In\(\s*BarFamilyDefOf\.(\w+)')
NOT_BUTTONS = {'Gizmo', 'Command', 'GizmoResult', 'GizmoRenderParms', 'Command_PhobosFolded'}
GAME_LOG = Path.home() / 'AppData' / 'LocalLow' / 'Ludeon Studios' / 'RimWorld by Ludeon Studios' / 'Player.log'
# The opening of the log entry and its columns, as BarCount.cs writes them: change both together.
GAME_COUNT = re.compile(r'Command bar count: (?P<what>.*): (?P<drawn>\d+) drawn, (?P<before>\d+) with no tiles\s*$')
GAME_COLUMNS = ('mod', 'tile', 'id', 'kind', 'greyed', 'label')
LOOP = re.compile(r'^\s*(?:foreach|for|while)\s*\(')
CONDITION = re.compile(r'^\s*(?:else\s+)?if\s*\((.*)$')
KEY = re.compile(r'"([A-Za-z_][\w.]*)"\s*\.\s*Translate')
PATCH_TARGET = re.compile(r'HarmonyPatch\(\s*typeof\(\s*([\w.]+)\s*\)\s*(?:,\s*(?:nameof\(\s*[\w.]*?(\w+)\s*\)|"(\w+)"))?')
STOP_WORDS = ('stop', 'cancel', 'call off', 'halt', 'abort', 'stand down')
EMERGENCY_WORDS = ('fire', 'mayday', 'salvo', 'smoke', 'medevac', 'dive', 'eject', 'ditch', 'emergency', 'extinguish', 'bail')
KINDS = ('switch', 'action', 'window', 'menu', 'target', 'stop', 'emergency', 'dev-only')


def _indent(line: str) -> int:
    return len(line) - len(line.lstrip(' '))


def _code(line: str) -> str:
    """The line without a trailing or whole-line comment (a rough cut: a `//` inside a string is rare in button code)."""
    stripped = line.lstrip()
    if stripped.startswith('//') or stripped.startswith('*') or stripped.startswith('/*'):
        return ''
    cut = line.find(' //')
    return line if cut < 0 else line[:cut]


def english(mods: Path) -> dict:
    """Every English Keyed text of our mods, by key."""
    texts: dict = {}
    for path in mods.glob('**/Languages/English/Keyed/*.xml'):
        for key, text in re.findall(r'<([\w.]+)>([^<]*)</\1>', path.read_text(encoding='utf-8', errors='replace')):
            texts.setdefault(key, re.sub(r'\s+', ' ', text).strip())
    return texts


def _enclosing(lines: list, index: int) -> dict:
    """Walk outward from a line through the blocks that hold it: loops, conditions, and the method and class at the top."""
    found = {'loop': False, 'conditions': [], 'method': '', 'method_line': 0, 'class': '', 'dev': False}
    level = _indent(lines[index])
    for back in range(index - 1, -1, -1):
        line = _code(lines[back])
        if not line.strip() or line.strip() == '{':
            continue
        if (match := CLASS.match(line)) and _indent(line) < level:
            found['class'] = match.group(1)
            break
        if _indent(line) >= level:
            continue
        level = _indent(line)
        if found['method']:
            continue
        if LOOP.match(line):
            found['loop'] = True
        elif match := CONDITION.match(line):
            condition = match.group(1).strip().rstrip('{').strip()
            if condition.endswith(')'):
                condition = condition[:-1]
            found['conditions'].append(condition)
            if 'DevMode' in condition or 'godMode' in condition:
                found['dev'] = True
        elif (match := SIGNATURE.match(line)) and not line.rstrip().endswith(';') and not CLASS.match(line):
            found['method'], found['method_line'] = match.group('name'), back + 1
    return found


def _kind(cls: str, label: str, block: str, dev: bool) -> str:
    low = label.lower()
    if dev or low.startswith('dev') or 'DEV:' in block[:400]:
        return 'dev-only'
    if 'Toggle' in cls:
        return 'switch'
    if any(low.startswith(word) for word in STOP_WORDS):
        return 'stop'
    if any(word in low for word in EMERGENCY_WORDS):
        return 'emergency'
    if 'new FloatMenu(' in block:
        return 'menu'
    if 'BeginTargeting' in block or 'Target' in cls:
        return 'target'
    if 'WindowStack.Add(' in block or 'Window_' in block or 'Dialog_' in block:
        return 'window'
    return 'action'


def read_source(src: Path, texts: dict | None = None) -> dict:
    """Every button site and every button method in our C#, with which method calls which."""
    texts = texts or {}
    sites, methods, classes = [], {}, set()
    for path in sorted(src.glob('**/*.cs')):
        parts = path.relative_to(src).parts
        if 'obj' in parts or 'bin' in parts:
            continue
        lines = path.read_text(encoding='utf-8', errors='replace').splitlines()
        relative = path.relative_to(src).as_posix()
        folder = '/'.join(parts[:2]) if len(parts) > 2 else parts[0]
        current_class, patch_target, nesting = '', '', []
        for number, raw in enumerate(lines):
            line = _code(raw)
            if match := PATCH_TARGET.search(line):
                patch_target = match.group(1).split('.')[-1] + '.' + (match.group(2) or match.group(3) or '?')
            if line.strip() and line.strip() != '{':
                # Nested types: the class a line belongs to is the innermost one opened at a smaller indent.
                while nesting and _indent(line) <= nesting[-1][0]:
                    nesting.pop()
                if match := CLASS.match(line):
                    classes.add(match.group(1))
                    nesting.append((_indent(line), match.group(1)))
                    patch_target = patch_target if 'HarmonyPatch' in ' '.join(lines[max(0, number - 4):number + 1]) else ''
                current_class = nesting[-1][1] if nesting else ''
            signature = None if CLASS.match(line) else SIGNATURE.match(line)
            if signature and not line.rstrip().endswith(';') and 'Gizmo' in line.split('=>')[0] + signature.group('returns') \
                    or signature and not line.rstrip().endswith(';') and re.match(r'Command\w*\??$', signature.group('returns').strip()):
                name = signature.group('name')
                body = _body(lines, number)
                key = current_class + '.' + name
                patches = patch_target if '__result' in signature.group('params') or '__result' in ' '.join(lines[number:number + 3]) else ''
                methods[key] = {'class': current_class, 'name': name, 'file': relative, 'line': number + 1, 'end': number + len(body),
                                'body': '\n'.join(_code(text) for text in body), 'folder': folder, 'patches': patches, 'calls': [],
                                'static': ' static ' in ' ' + line.split('(')[0] and not signature.group('params').startswith('this ')}
            for match in SITE.finditer(line):
                cls = match.group(1).split('.')[-1]
                if cls in NOT_BUTTONS:
                    continue
                block = '\n'.join(_code(text) for text in lines[number:number + 30])
                closed = re.search(r'\}(?:;|\.In\()', block)
                tile = FOLD.match(block, closed.start() + 1) if closed else None
                block = block[:closed.start()] if closed else block
                label_match = re.search(r'defaultLabel\s*=\s*([^\n]+)', block)
                expression = (label_match.group(1) if label_match else block.split('\n')[0]).strip().rstrip(',')
                key_match = KEY.search(expression) or (None if label_match else KEY.search(block[:600]))
                label = texts.get(key_match.group(1), key_match.group(1)) if key_match else ('(' + expression[:60] + ')' if label_match else '(set elsewhere)')
                if not key_match and (literal := re.fullmatch(r'"([^"]*)"\s*[,}]?\s*}?;?', expression)):
                    label = literal.group(1)
                around = _enclosing(lines, number)
                sites.append({'file': relative, 'line': number + 1, 'folder': folder, 'class': cls, 'label': label,
                              'kind': _kind(cls, label, block, around['dev']), 'perItem': around['loop'],
                              'condition': around['conditions'][0] if around['conditions'] else '', 'tile': tile.group(1) if tile else '',
                              'variable': (re.search(r'\bvar\s+(\w+)\s*=\s*$', line[:match.start()]) or [None, ''])[1],
                              'method': (around['class'] or current_class) + '.' + around['method'] if around['method'] else ''})
    names = defaultdict(list)
    for key, method in methods.items():
        names[method['name']].append(key)
    by_class = defaultdict(set)
    for key, method in methods.items():
        by_class[method['class']].add(method['name'])
    for key, method in methods.items():
        calls = set()
        for qualifier, name in re.findall(r'(?:(\w+)\s*\.\s*)?(\w+)\s*\(', method['body']):
            if name not in names or name in ROOT_METHODS:
                continue
            if qualifier and name in by_class.get(qualifier, ()):
                calls.add(qualifier + '.' + name)
            elif not qualifier and name in by_class[method['class']]:
                calls.add(method['class'] + '.' + name)
            elif qualifier in classes or qualifier and all(methods[other]['static'] for other in names[name]):
                continue  # another class's method of the same name, which makes no button; a static one is called by its class's name alone
            elif len(names[name]) == 1:
                calls.add(names[name][0])
            elif qualifier:
                # A property or field named after its type (comp.SideTanks.Button()): the one class whose name holds the qualifier.
                close = [other for other in names[name] if qualifier.lower() in other.split('.')[0].lower()]
                if len(close) == 1:
                    calls.add(close[0])
                else:
                    method.setdefault('unresolved', []).append(qualifier + '.' + name)
        calls.discard(key)
        method['calls'] = sorted(calls)
    for site in sites:
        owner = next((key for key, method in methods.items()
                      if method['file'] == site['file'] and method['line'] <= site['line'] <= method['end']), '')
        site['method'] = owner or site['method']
        site['traced'] = bool(owner)
        site['tile'] = site['tile'] or _own_tile(site, owner, methods)
        del site['variable']
    return {'sites': sites, 'methods': methods, 'callTiles': _call_tiles(methods)}


def _own_tile(site: dict, owner: str, methods: dict) -> str:
    """The family a button is sent into where its own method returns it."""
    if not owner or not site['variable']:
        return ''
    for line in methods[owner]['body'].split('\n')[site['line'] - methods[owner]['line']:]:
        if re.search(rf"\breturn\b.*\b{site['variable']}\b", line) and (match := FOLD.search(line)):
            return match.group(1)
    return ''


def _call_tiles(methods: dict) -> dict:
    """The family a method's buttons are sent into by one that calls it, by (caller, called): the same button may be loose for another caller."""
    classes, found = {method['class'] for method in methods.values()}, {}
    for caller_key, caller in methods.items():
        lines = caller['body'].split('\n')
        for called in caller['calls']:
            name = methods[called]['name']
            for number, line in enumerate(lines):
                call = re.search(rf"(?:(\w+)\s*\.\s*)?\b{name}\s*\(", line)
                if not call or call.group(1) in classes and call.group(1) != methods[called]['class']:
                    continue
                match = FOLD.search(line, call.start())
                # Or the return, within two lines, of what the call was kept in.
                kept = None if match else re.search(rf"\b(\w+)\s*=\s*(?:\w+\s*\.\s*)?{name}\s*\(", line)
                for later in lines[number + 1:number + 3] if kept else ():
                    match = match or re.search(rf"\breturn {kept.group(1)}\b", later) and FOLD.search(later)
                if match:
                    found[caller_key, called] = match.group(1)
                    break
    return found


def drawn(buttons: list) -> int:
    """How many of a host's buttons the bar draws, every family being one."""
    shown = [site for site in buttons if site['kind'] != 'dev-only']
    return sum(1 for site in shown if not site['tile']) + len({site['tile'] for site in shown if site['tile']})


def read_game(log: Path) -> list:
    """Every count the running game wrote to its log, oldest first."""
    counts, current = [], None
    for line in log.read_text(encoding='utf-8', errors='replace').splitlines():
        if match := GAME_COUNT.search(line):
            current = {'what': match.group('what'), 'drawn': int(match.group('drawn')), 'before': int(match.group('before')), 'buttons': []}
            counts.append(current)
            continue
        parts = [part.strip() for part in line.split(' | ')]
        if current is None or len(parts) != len(GAME_COLUMNS):
            current = None
            continue
        if tuple(parts) != GAME_COLUMNS:
            current['buttons'].append(dict(zip(GAME_COLUMNS, parts)))
    return counts


def _body(lines: list, start: int) -> list:
    """A method's lines, from its signature to the brace that closes it (or its `;` when it is one expression)."""
    level = _indent(lines[start])
    if '=>' in lines[start] and lines[start].rstrip().endswith(';'):
        return lines[start:start + 1]
    for number in range(start + 1, len(lines)):
        text = lines[number]
        if text.strip() and _indent(text) <= level and (text.strip().startswith('}') or text.rstrip().endswith(';')):
            return lines[start:number + 1]
    return lines[start:]


def hosts(data: dict) -> list:
    """Each host, with every button its method reaches."""
    methods, sites = data['methods'], data['sites']
    by_method = defaultdict(list)
    for site in sites:
        by_method[site['method']].append(site)
    found = []
    for key, method in methods.items():
        if method['name'] not in ROOT_METHODS and not method['patches']:
            continue
        seen, stack = {}, [(key, '')]
        while stack:
            current, tile = stack.pop()
            if current in seen or current not in methods:
                continue
            seen[current] = tile
            stack.extend((called, tile or data['callTiles'].get((current, called), '')) for called in methods[current]['calls'])
        reached = sorted(({**site, 'tile': site['tile'] or tile} for name, tile in seen.items() for site in by_method.get(name, ())), key=lambda site: (site['file'], site['line']))
        if not reached:
            continue
        name = method['class'] + (' (adds to ' + method['patches'] + ')' if method['patches'] else '')
        found.append({'host': name, 'class': method['class'], 'file': method['file'], 'line': method['line'], 'folder': method['folder'],
                      'buttons': reached, 'count': sum(1 for site in reached if site['kind'] != 'dev-only'), 'drawn': drawn(reached),
                      'perItem': sum(1 for site in reached if site['perItem'] and site['kind'] != 'dev-only'),
                      'kinds': dict(Counter(site['kind'] for site in reached))})
    return sorted(found, key=lambda host: (-host['count'], host['host']))


def read_loads(mods: Path) -> dict:
    """Every load with a switch that our Defs and patches declare, by the Def that holds it, and each Def's parent."""
    loads, parents, selectors = defaultdict(list), {}, {}
    top = re.compile(r'^  <([\w.]+)((?:\s+[\w]+="[^"]*")*)\s*>\s*$')
    for path in sorted(mods.glob('**/*.xml')):
        if 'Languages' in path.parts or 'About' in path.parts:
            continue
        lines = path.read_text(encoding='utf-8', errors='replace').splitlines()
        current, pending = '', None
        for number, line in enumerate(lines):
            if match := top.match(line):
                attributes = dict(re.findall(r'(\w+)="([^"]*)"', match.group(2)))
                pending = attributes
                current = attributes.get('Name', '')
                if current and attributes.get('ParentName'):
                    parents[current] = attributes['ParentName']
            elif pending is not None and (match := re.match(r'^    <defName>([^<]+)</defName>', line)):
                current = match.group(1)
                if pending.get('ParentName'):
                    parents[current] = pending['ParentName']
                if pending.get('Name'):
                    parents[pending['Name']] = pending.get('ParentName', parents.get(pending['Name'], ''))
                    parents[current] = pending.get('ParentName', '')
                    selectors[pending['Name']] = current
                pending = None
            elif match := re.search(r'defName\s*=\s*"([^"]+)"', line):
                current = match.group(1)
            if '<toggle>true</toggle>' not in line:
                continue
            start = number
            while start > 0 and not re.match(r'^\s*<li\b', lines[start]):
                start -= 1
            end = number
            while end < len(lines) - 1 and _indent(lines[end]) > _indent(lines[start]) or end == start:
                end += 1
                if lines[end].strip() == '</li>' and _indent(lines[end]) == _indent(lines[start]):
                    break
            block = '\n'.join(lines[start:end + 1])
            name = re.search(r'<name>([^<]+)</name>', block)
            label = re.search(r'<label>([^<]+)</label>', block)
            available = re.search(r'<available Class="([^"]+)"', block)
            loads[current or path.name].append({
                'name': name.group(1) if name else '', 'label': label.group(1) if label else '',
                'available': available.group(1).split('.')[-1] if available else '',
                'file': path.relative_to(mods).as_posix(), 'line': number + 1})
    return {'loads': dict(loads), 'parents': {key: value for key, value in parents.items() if value}, 'names': selectors}


def vehicle_loads(found: dict, loadout: str) -> list:
    """The switches a loadout declares, its parents' included, nearest first; a child's load replaces a parent's of the same name."""
    seen, result, current = set(), [], loadout
    while current and current not in seen:
        seen.add(current)
        for load in list(found['loads'].get(current, ())) + list(found['loads'].get(found.get('names', {}).get(current, ''), ())):
            if load['name'] not in {other['name'] for other in result}:
                result.append({**load, 'from': current})
        current = found['parents'].get(current, '')
    return result


def loadout_of(vehicle: str) -> str:
    """The loadout the game bound a vehicle to, from the report D'thorga Framework writes at each start."""
    import importlib.util
    spec = importlib.util.spec_from_file_location('vehicle_bindings', Path(__file__).with_name('vehicle-bindings.py'))
    bindings = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(bindings)
    path = bindings.report_path()
    if not path.is_file():
        return ''
    low = vehicle.lower()
    for entry in bindings.load(path).get('vehicles', ()):
        if low in (entry.get('def', '').lower(), entry.get('label', '').lower()):
            return entry.get('loadout', '')
    return ''


LIMIT = ('Worst case from our own code: conditions are not weighed, other mods\' and the game\'s buttons are not seen, and a Def\'s '
         'switches (`loads`) come on top. Only a count taken in the running game is exact.')


def _print_buttons(buttons: list, out) -> None:
    print('| Kind | Button | Tile | Made when | Where |', file=out)
    print('| --- | --- | --- | --- | --- |', file=out)
    for site in sorted(buttons, key=lambda site: (KINDS.index(site['kind']), site['label'])):
        kind = site['kind'] + (', one per item' if site['perItem'] else '')
        condition = site['condition'].replace('|', '\\|')[:70]
        print(f"| {kind} | {site['label'][:50]} | {site['tile']} | {condition} | {site['file']}:{site['line']} |", file=out)


def main(argv=None, out=None) -> int:
    out = out or sys.stdout
    if hasattr(out, 'reconfigure'):
        out.reconfigure(encoding='utf-8')
    parser = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    parser.add_argument('command', nargs='?', default='totals', choices=['totals', 'list', 'host', 'loads', 'game'])
    parser.add_argument('name', nargs='?', default='')
    parser.add_argument('--over', type=int, default=10, help='for list: hosts with at least this many buttons (default 10)')
    parser.add_argument('--vehicle', default='', help='for loads: a vehicle, by defName or label')
    parser.add_argument('--loadout', default='', help='for loads: a loadout Def, when the game\'s bindings report is not at hand')
    parser.add_argument('--src', type=Path, default=ROOT / 'src')
    parser.add_argument('--mods', type=Path, default=ROOT / 'mods')
    parser.add_argument('--log', type=Path, default=GAME_LOG, help='for game: the log to read (default: the game\'s own)')
    parser.add_argument('--all', action='store_true', help='for game: every count in the log, not the last alone')
    parser.add_argument('--json', action='store_true')
    args = parser.parse_args(argv)

    if args.command == 'game':
        counts = read_game(args.log) if args.log.is_file() else []
        counts = counts if args.all else counts[-1:]
        if not counts:
            print('No count in the log. In the game, with dev mode on, select something and press "Command bar: count buttons" in the debug actions menu.', file=out)
            return 1
        if args.json:
            print(json.dumps(counts, indent=2), file=out)
            return 0
        for one in counts:
            print(f"# {one['what']}: {one['drawn']} buttons drawn, {one['before']} with no tiles\n", file=out)
            print('| Made by | Buttons | Of them in a tile |', file=out)
            print('| --- | --- | --- |', file=out)
            tiled = Counter(button['mod'] for button in one['buttons'] if button['tile'] != '-')
            for mod, number in Counter(button['mod'] for button in one['buttons']).most_common():
                print(f'| {mod} | {number} | {tiled[mod]} |', file=out)
            print('\n| Tile | Button | Made by | Greyed |', file=out)
            print('| --- | --- | --- | --- |', file=out)
            for button in sorted(one['buttons'], key=lambda button: button['tile']):
                print(f"| {button['tile']} | {button['label']} | {button['mod']} | {button['greyed']} |", file=out)
            print('', file=out)
        return 0

    if args.command == 'loads':
        found = read_loads(args.mods)
        if args.vehicle or args.loadout:
            loadout = args.loadout or loadout_of(args.vehicle)
            if not loadout:
                print(f'No loadout found for "{args.vehicle}": the bindings report is missing or does not name it. Give --loadout.', file=out)
                return 1
            mine = vehicle_loads(found, loadout)
            if args.json:
                print(json.dumps({'loadout': loadout, 'loads': mine}, indent=2), file=out)
                return 0
            print(f'# Switches the loadout {loadout} declares: {len(mine)}\n', file=out)
            print('Each is one button when the vehicle has the load. "Only when" names the condition that must hold; fittings and '
                  'rules add more.\n', file=out)
            print('| Switch | Name | Only when | From |', file=out)
            print('| --- | --- | --- | --- |', file=out)
            for load in mine:
                print(f"| {load['label']} | {load['name']} | {load['available']} | {load['from']} |", file=out)
            return 0
        if args.json:
            print(json.dumps(found, indent=2), file=out)
            return 0
        total = sum(len(group) for group in found['loads'].values())
        print(f'# Switches our Defs declare: {total}, in {len(found["loads"])} Defs\n', file=out)
        print('| Def | Switches | Their labels |', file=out)
        print('| --- | --- | --- |', file=out)
        for name, group in sorted(found['loads'].items(), key=lambda pair: (-len(pair[1]), pair[0])):
            print(f"| {name} | {len(group)} | {', '.join(load['label'] or load['name'] for load in group)} |", file=out)
        return 0

    data = read_source(args.src, english(args.mods))
    found = hosts(data)
    if args.command == 'host':
        low = args.name.lower()
        mine = [host for host in found if low in host['host'].lower()]
        if args.json:
            print(json.dumps(mine, indent=2), file=out)
            return 0
        if not mine:
            print(f'No host of ours matches "{args.name}".', file=out)
            return 1
        for host in mine:
            print(f"# {host['host']}: {host['count']} buttons at most, {host['drawn']} drawn ({host['file']}:{host['line']})\n", file=out)
            _print_buttons(host['buttons'], out)
            print('', file=out)
        print(LIMIT, file=out)
        return 0
    if args.command == 'list':
        mine = [host for host in found if host['count'] >= args.over]
        if args.json:
            print(json.dumps([{key: value for key, value in host.items() if key != 'buttons'} for host in mine], indent=2), file=out)
            return 0
        print(f'# Hosts that can show {args.over} or more of our buttons: {len(mine)}\n', file=out)
        print('| Host | Buttons at most | Drawn at most | One per item | Switches | Windows and menus | Actions | Where |', file=out)
        print('| --- | --- | --- | --- | --- | --- | --- | --- |', file=out)
        for host in mine:
            kinds = host['kinds']
            print(f"| {host['host']} | {host['count']} | {host['drawn']} | {host['perItem']} | {kinds.get('switch', 0)} | "
                  f"{kinds.get('window', 0) + kinds.get('menu', 0)} | "
                  f"{kinds.get('action', 0) + kinds.get('target', 0) + kinds.get('stop', 0) + kinds.get('emergency', 0)} | "
                  f"{host['file']}:{host['line']} |", file=out)
        print('\n' + LIMIT, file=out)
        return 0

    sites = data['sites']
    kinds = Counter(site['kind'] for site in sites)
    folders = Counter(site['folder'] for site in sites if site['kind'] != 'dev-only')
    untraced = [site for site in sites if not site['traced']]
    if args.json:
        print(json.dumps({'buttons': len(sites), 'kinds': dict(kinds), 'folders': dict(folders),
                          'perItem': sum(1 for site in sites if site['perItem']), 'untraced': len(untraced),
                          'hosts': [{key: value for key, value in host.items() if key != 'buttons'} for host in found[:15]]}, indent=2), file=out)
        return 0
    print(f'# Buttons our code makes: {len(sites)} places ({kinds.get("dev-only", 0)} dev-only)\n', file=out)
    print('| Kind | Places |', file=out)
    print('| --- | --- |', file=out)
    for kind in KINDS:
        print(f'| {kind} | {kinds.get(kind, 0)} |', file=out)
    print(f'| made one per item (inside a loop; no upper limit) | {sum(1 for site in sites if site["perItem"])} |', file=out)
    print(f'| outside any button method (not traced to a host) | {len(untraced)} |', file=out)
    folded = {called: tile for (_, called), tile in data['callTiles'].items()}
    tiles = Counter(tile for site in sites if (tile := site['tile'] or folded.get(site['method'], '')))
    print(f'| gathered into a tile ({len(tiles)} families) | {sum(tiles.values())} |', file=out)
    print('\n## By folder\n', file=out)
    print('| Folder | Places |', file=out)
    print('| --- | --- |', file=out)
    for folder, count in folders.most_common(20):
        print(f'| {folder} | {count} |', file=out)
    print('\n## The hosts that can show most\n', file=out)
    print('| Host | Buttons at most | Drawn at most, with our tiles | One per item |', file=out)
    print('| --- | --- | --- | --- |', file=out)
    for host in found[:12]:
        print(f"| {host['host']} | {host['count']} | {host['drawn']} | {host['perItem']} |", file=out)
    print('\n' + LIMIT, file=out)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
