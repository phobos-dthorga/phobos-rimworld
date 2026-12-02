"""Which machines in the owner's game would make radio noise, and which of the four layers would catch each (row MN1).

The owner's rule (docs/development/radio-machine-noise.md): a machine's noise comes from its own named tag first, then from what it
does (its comps and class), then from its Architect group, and a stray that nothing knows is still counted by its power draw. This
report reads every ThingDef as the owner's game patched it (the file D'thorga Framework writes on a developer's request; dev mode,
then a restart), resolves inheritance, reads each class's bases from the game's and the active mods' assemblies (metadata only,
nothing loaded), and says which layer catches each powered machine, by the same rules the game reads (the radio's
RadioMachineNoiseDef, mods/PhobosRadioFramework/Common/Defs/Radio/MachineNoise.xml, and our named tags in its Patches/Noise.xml). It
reads the game's files only.

    python scripts/machine-noise.py                 the counts per layer, then each layer's machines and the strays
    python scripts/machine-noise.py --top 60        more rows in each table
    python scripts/machine-noise.py --json          the same as JSON, with every machine under data
"""
import argparse
from collections import Counter, defaultdict
from contextlib import closing
from datetime import datetime, timezone
import json
from pathlib import Path
import re
import sqlite3
import sys
import xml.etree.ElementTree as ET

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)
import deploy  # noqa: E402  (shared path settings)

ROOT = Path(__file__).resolve().parents[1]
RADIO = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common'
RULES = RADIO / 'Defs' / 'Radio' / 'MachineNoise.xml'      # the same Def the game reads (Radio 0.115.0)
OUR_TAGS = RADIO / 'Patches' / 'Noise.xml'                     # our named tags, read here too, as a patched-Defs file may predate them
KINDS = {'SteadyHash': 'steady hash', 'Clicks': 'clicks', 'Whistles': 'whistles', 'Quiet': 'quiet'}
# Facts about the game the rules rest on, not choices: what makes a Def a machine, its power comp, and the comp class each properties
# class sets in its constructor (read in the game's code with scripts/query-code.py, 30 Nov 2026; CompProperties_Power sets none, so a
# power comp always names its class).
GAME = {
    'named': 'Phobos.Radio.RadioNoiseExtension',
    'machines': ['RimWorld.CompPowerTrader', 'RimWorld.CompPowerBattery'],
    'power': 'RimWorld.CompProperties_Power',
    'defaultComps': {
        'RimWorld.CompProperties_Battery': 'RimWorld.CompPowerBattery',
        'RimWorld.CompProperties_Glower': 'Verse.CompGlower',
        'Verse.CompProperties_HeatPusher': 'Verse.CompHeatPusher',
        'RimWorld.CompProperties_TempControl': 'RimWorld.CompTempControl',
        'RimWorld.CompProperties_Breakdownable': 'RimWorld.CompBreakdownable',
        'RimWorld.CompProperties_Refuelable': 'RimWorld.CompRefuelable',
        'RimWorld.CompProperties_Flickable': 'RimWorld.CompFlickable',
    },
}
GAME_VERSION = '1.7'
PREFERRED_NAMESPACES = ('Verse.', 'RimWorld.')   # where a short class name is looked for first, as most Defs mean the game's


# --- Classes and their bases --------------------------------------------------------------------------------------------------

class Types:
    """Every class the assemblies read define, with its base, and short names resolved as the game resolves a Class attribute."""

    def __init__(self, bases):
        self.bases = dict(bases)
        self.by_short = defaultdict(list)
        for name in sorted(self.bases):
            self.by_short[name.rsplit('.', 1)[-1]].append(name)

    def full(self, name):
        """The full name a class name in XML means, or None when no assembly read defines it."""
        if not name:
            return None
        name = name.strip()
        if name in self.bases:
            return name
        found = self.by_short.get(name.rsplit('.', 1)[-1], [])
        if '.' in name:
            return None
        preferred = [full for full in found if full.startswith(PREFERRED_NAMESPACES)]
        return (preferred or found or [None])[0]

    def derives(self, name, target):
        """Whether the class is the target or built on it."""
        seen = set()
        while name and name not in seen:
            if name == target:
                return True
            seen.add(name)
            name = self.bases.get(name)
        return False


# --- One Def ------------------------------------------------------------------------------------------------------------------

def comps_of(node, types, rules, unknown):
    """[(properties class, comp class)] for a resolved Def, full names where known; unknown gains every name no assembly defines."""
    found = []
    comps = node.find('comps')
    for li in (comps if comps is not None else []):
        written = li.get('Class') or 'Verse.CompProperties'
        props = types.full(written)
        if props is None:
            unknown[written] += 1
        comp_written = (li.findtext('compClass') or '').strip()
        comp = types.full(comp_written) if comp_written else rules['defaultComps'].get(props)
        if comp_written and comp is None:
            unknown[comp_written] += 1
        found.append((props, comp, li))
    return found


def watts_of(comps, types, rules):
    """(watts, 'draws' or 'makes') from the power comp's basePowerConsumption: a negative figure is what a generator makes."""
    for props, _comp, li in comps:
        if props and types.derives(props, rules['power']):
            text = (li.findtext('basePowerConsumption') or '').strip()
            try:
                value = float(text)
            except ValueError:
                return None, None
            return abs(value), ('makes' if value < 0 else 'draws')
    return None, None


def is_named(node, types, rules):
    extensions = node.find('modExtensions')
    for li in (extensions if extensions is not None else []):
        written = li.get('Class') or ''
        if written == rules['named'] or types.full(written) == rules['named']:
            return True
    return False


def matches(rule, comp_classes, thing_class, group, types, name=None, watts=None):
    if 'things' in rule and name not in rule['things']:
        return False
    if 'mostWatts' in rule and (watts or 0) > rule['mostWatts']:
        return False
    if 'group' in rule and rule['group'] != group:
        return False
    if 'comp' in rule and not any(types.derives(c, rule['comp']) for c in comp_classes):
        return False
    if 'thingClass' in rule and not types.derives(thing_class, rule['thingClass']):
        return False
    if 'with' in rule and not any(types.derives(c, rule['with']) for c in comp_classes):
        return False
    if 'without' in rule and any(types.derives(c, rule['without']) for c in comp_classes):
        return False
    return True


def classify(node, types, rules, unknown):
    """What the four layers say of one resolved ThingDef, or None when it is no powered machine and carries no noise tag."""
    comps = comps_of(node, types, rules, unknown)
    comp_classes = [comp for _props, comp, _li in comps if comp]
    thing_written = (node.findtext('thingClass') or '').strip()
    thing_class = types.full(thing_written) if thing_written else None
    if thing_written and thing_class is None:
        unknown[thing_written] += 1
    machine = any(types.derives(c, m) for c in comp_classes for m in rules['machines'])
    named = is_named(node, types, rules)
    if (not machine and not named) or not node.findtext('defName'):
        return None
    watts, way = watts_of(comps, types, rules)
    group = (node.findtext('designationCategory') or '').strip() or None
    row = {'def': node.findtext('defName'), 'label': (node.findtext('label') or '').strip(), 'group': group,
           'watts': watts, 'power': way, 'machine': machine}
    if named:
        return {**row, 'layer': 'named', 'kind': 'its own figures', 'why': 'tagged by us'}
    if row['def'] in rules.get('ourTags', {}):  # tagged in our patches, which a patched-Defs file may predate
        return {**row, 'layer': 'named', **rules['ourTags'][row['def']]}
    for number, rule in enumerate(rules['function']):
        if matches(rule, comp_classes, thing_class, group, types, row['def'], watts):
            return {**row, 'layer': 'function', 'kind': rule['kind'], 'why': rule['why'], 'rule': number, 'rest': rule.get('rest')}
    if group in rules['groups']:
        return {**row, 'layer': 'group', 'kind': rules['groups'][group]['kind'], 'why': rules['groups'][group]['why']}
    return {**row, 'layer': 'stray', 'kind': rules['stray']['kind'], 'why': rules['stray']['why']}


def load_rules(rules_file=RULES, tags_file=OUR_TAGS):
    """The rules as the report uses them: the radio's RadioMachineNoiseDef read from its XML, the game's facts above, and the Defs our
    noise patches tag by name (with their kinds)."""
    root = ET.parse(rules_file).getroot()
    node = next(child for child in root if child.tag.endswith('RadioMachineNoiseDef'))
    function = []
    for li in node.find('function'):
        rule = {key: li.findtext(key).strip() for key in ('comp', 'thingClass', 'with', 'without', 'group', 'rest') if li.find(key) is not None}
        if li.find('things') is not None:
            rule['things'] = [name.text.strip() for name in li.find('things')]
        if li.find('mostWatts') is not None:
            rule['mostWatts'] = float(li.findtext('mostWatts'))
        function.append({**rule, 'kind': KINDS.get(li.findtext('kind'), li.findtext('kind')), 'why': li.findtext('why')})
    groups = {li.findtext('group'): {'kind': KINDS.get(li.findtext('kind'), li.findtext('kind')), 'why': li.findtext('why')}
              for li in node.find('groups')}
    stray = {'kind': KINDS.get(node.findtext('strayKind') or 'SteadyHash'), 'why': 'unknown electronics'}
    tags = {}
    for operation in ET.parse(tags_file).getroot().iter('Operation'):
        xpath = operation.findtext('xpath') or ''
        li = operation.find('.//li')
        if li is None or 'RadioNoiseExtension' not in (li.get('Class') or ''):
            continue
        kind = KINDS.get(li.findtext('kind') or '', 'its own figures')
        for name in re.findall(r'defName="([^"]+)"', xpath):
            tags[name] = {'kind': kind, 'why': li.findtext('why') or 'tagged in our patches'}
    return {**GAME, 'function': function, 'groups': groups, 'stray': stray, 'ourTags': tags}


def rule_label(rule):
    target = rule.get('comp') or rule.get('thingClass')
    if target is None:
        return ', '.join(rule['things'][:3]) + (f" and {len(rule['things']) - 3} more" if len(rule['things']) > 3 else '')
    extra = f" in {rule['group']}" if 'group' in rule else ''
    extra += f" with {rule['with'].rsplit('.', 1)[-1]}" if 'with' in rule else ''
    extra += f" without {rule['without'].rsplit('.', 1)[-1]}" if 'without' in rule else ''
    extra += f" up to {rule['mostWatts']:g} W" if 'mostWatts' in rule else ''
    return f"{target.rsplit('.', 1)[-1]}{extra}"


def rule_names(rules):
    """Every class name the rules name, to say which no assembly read defines."""
    names = {rules['named'], rules['power'], *rules['machines'], *rules['defaultComps'], *rules['defaultComps'].values()}
    for rule in rules['function']:
        names.update(rule[key] for key in ('comp', 'thingClass', 'with', 'without') if key in rule)
    return names


# --- Reading the install ------------------------------------------------------------------------------------------------------

def resolved_thing_defs(patched_index):
    """Every ThingDef that is not abstract, as the game patched it, with inheritance resolved (the kit's resolve_defs)."""
    from phobos_modkit.games.rimworld.mod_xml import resolve_defs
    nodes = []
    with closing(sqlite3.connect(patched_index)) as conn:
        for (xml,) in conn.execute("SELECT xml FROM pdef WHERE def_type = 'ThingDef' ORDER BY id"):
            nodes.append((ET.fromstring(xml), None))
    owner_of = {id(node): 'patched' for node, _ in nodes}
    resolved, missing, _ = resolve_defs(nodes, owner_of, ('ThingDef',))
    kept = {}  # the game keeps the last Def of a name, in load order, as the patched file lists them
    for node, _ in resolved['ThingDef']:
        kept[node.findtext('defName') or id(node)] = node
    return list(kept.values()), len(missing)


def mods_and_assemblies(defs_index, game):
    """({defName: the mod whose ThingDef the game keeps}, [assembly files]) from the Defs index's mods, in load order."""
    from phobos_modkit.games.rimworld.loading import load_folders
    owner, assemblies = {}, [Path(game) / 'Assembly-CSharp.dll']
    with closing(sqlite3.connect(f'file:{defs_index}?mode=ro', uri=True)) as conn:
        mods = conn.execute('SELECT position, name, package_id, folder FROM mod ORDER BY position').fetchall()
        for def_name, mod in conn.execute("SELECT d.def_name, m.name FROM def d JOIN mod m ON m.position = d.mod_position "
                                          "WHERE d.def_type = 'ThingDef' AND d.def_name IS NOT NULL ORDER BY d.mod_position"):
            owner[def_name] = mod
    active = {(package or '').lower().replace('_steam', '') for _p, _n, package, _f in mods}
    for _position, _name, _package, folder in mods:
        if not folder or not Path(folder).is_dir():
            continue
        for place in load_folders(folder, GAME_VERSION, active):
            assemblies.extend(sorted((Path(place) / 'Assemblies').glob('*.dll')))
    return owner, assemblies


def read_bases(assemblies):
    from phobos_modkit.dotnet_metadata import read_assembly_types
    bases, read, unread = {}, 0, []
    for path in assemblies:
        types = read_assembly_types(path) if Path(path).is_file() else {}
        if types:
            read += 1
            bases.update({name: info['base'] for name, info in types.items() if '#' not in name})
        else:
            unread.append(Path(path).name)
    return bases, read, unread


# --- The report ---------------------------------------------------------------------------------------------------------------

LAYERS = (('named', '1. Named devices'), ('function', '2. By function'), ('group', '3. By group'), ('stray', '4. Strays'))


def build_report(machines, rules, facts, unknown, unknown_rules, top):
    from phobos_modkit.report import Bullets, Fact, Report, Table
    counted = [m for m in machines if m['machine'] or m['layer'] == 'named']
    by_layer = Counter(m['layer'] for m in counted)
    report = Report('Machine radio noise: which layer catches each machine',
                    facts=[Fact(label, value) for label, value in facts])
    report.lines.append(f"{len(counted):,} powered machines and noise-tagged things in the owner's game, as patched; "
                        'no figures are written yet, only which layer would catch each and the kind of noise it would be given.')
    report.section('By layer', Table(['Layer', 'Machines', 'Share'], [
        [title, by_layer[key], f"{100 * by_layer[key] / max(len(counted), 1):.0f}%"] for key, title in LAYERS]))
    kinds = Counter((m['layer'], m['kind']) for m in counted)
    report.section('By kind of noise', Table(['Layer', 'Kind', 'Machines'],
                                             [[layer, kind, n] for (layer, kind), n in sorted(kinds.items())]))

    named = [m for m in counted if m['layer'] == 'named']
    report.section(LAYERS[0][1], Table(['Def', 'Mod', 'Watts', 'Kind'], [[m['def'], m['mod'], watt_text(m), m['kind']]
                                                                        for m in sorted(named, key=sort_key)][:top],
                                       total=len(named)))

    by_rule = defaultdict(list)
    for m in counted:
        if m['layer'] == 'function':
            by_rule[m['rule']].append(m)
    rows = [[rule_label(rule), rule['kind'], rule['why'], len(by_rule[number]),
             ', '.join(m['def'] for m in sorted(by_rule[number], key=sort_key)[:3])]
            for number, rule in enumerate(rules['function'])]
    report.section(LAYERS[1][1], Table(['Rule', 'Kind', 'Why', 'Machines', 'Biggest three'], rows))

    by_group = defaultdict(list)
    for m in counted:
        if m['layer'] == 'group':
            by_group[m['group']].append(m)
    report.section(LAYERS[2][1], Table(['Architect group', 'Kind', 'Machines', 'Biggest three'], [
        [group, rules['groups'][group]['kind'], len(found), ', '.join(m['def'] for m in sorted(found, key=sort_key)[:3])]
        for group, found in sorted(by_group.items(), key=lambda item: -len(item[1]))]))

    strays = [m for m in counted if m['layer'] == 'stray']
    stray_groups = Counter(m['group'] or '(none: not buildable)' for m in strays)
    report.section('Strays by Architect group', Bullets([
        'A group no rule knows; adding it to the MachineNoise.xml of the radio moves its strays to layer 3.']),
        Table(['Architect group', 'Strays'], [[g, n] for g, n in stray_groups.most_common(top)], total=len(stray_groups)))
    report.section(LAYERS[3][1] + ', the biggest power first', Table(
        ['Def', 'Label', 'Mod', 'Watts', 'Architect group'],
        [[m['def'], m['label'], m['mod'], watt_text(m), m['group'] or ''] for m in sorted(strays, key=sort_key)[:top]],
        total=len(strays)))

    limits = ['Inheritance is resolved across every mod together, the last Def of a name winning, as near as a file of patched '
              'Defs allows; a mod that sets a comp class in a constructor the rules do not list counts as no machine.']
    if unknown:
        limits.append(f"{len(unknown):,} class names in Defs no assembly read defines (their Defs fall to a lower layer): "
                      + ', '.join(f'{name} ({n})' for name, n in unknown.most_common(8)))
    if unknown_rules:
        limits.append('Class names in the rules no assembly read defines (check their namespace): ' + ', '.join(sorted(unknown_rules)))
    report.section('Limits', Bullets(limits))
    return report


def sort_key(machine):
    return (-(machine['watts'] or 0), machine['def'] or '')


def watt_text(machine):
    if machine['watts'] is None:
        return ''
    return f"{machine['watts']:,.0f} ({machine['power']})"


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.split('\n\n')[0])
    parser.add_argument('--top', type=int, default=25, help='rows in each table (default 25)')
    parser.add_argument('--json', action='store_true', help='print the report and every machine as JSON')
    args = parser.parse_args(argv)
    try:
        _modkit.ensure()
    except _modkit.MissingModKit as missing:
        print(missing, file=sys.stderr)
        return 2
    from phobos_modkit import cache as derived
    from phobos_modkit.games.rimworld import defs, patched_defs, paths
    from phobos_modkit.report import envelope_text, home_redactor, render_markdown
    if hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')

    settings = deploy.SETTINGS_FILE
    game = paths.game_path(None, None, settings)
    config = paths.config_path(None, None, settings)
    install = defs.Install(game, paths.workshop_path(game, None, None, settings), config)
    cache = derived.folder(defs.CACHE_FOLDER, None, None, settings)
    dump = Path(paths.patched_defs_path(None, None, settings, config))
    if not dump.is_file():
        print(f'No patched-Defs file at {dump}: in the game, turn on D\'thorga Framework\'s dev setting "write patched Defs at the '
              'next start", then restart it once.', file=sys.stderr)
        return 2
    defs_index, _ = defs.ensure(install, cache)
    patched_index, _ = patched_defs.ensure(dump, cache)
    rules = load_rules()

    owner, assemblies = mods_and_assemblies(defs_index, game)
    bases, read, unread = read_bases(assemblies)
    types = Types(bases)
    nodes, missing_parents = resolved_thing_defs(patched_index)
    unknown, machines = Counter(), []
    for node in nodes:
        found = classify(node, types, rules, unknown)
        if found:
            machines.append({**found, 'mod': owner.get(found['def'], '')})
    unknown_rules = {name for name in rule_names(rules) if name not in bases}

    written = datetime.fromtimestamp(dump.stat().st_mtime, timezone.utc).strftime('%d %b %Y %H:%M UTC')
    facts = [('Patched Defs', f'written {written}'), ('ThingDefs', f'{len(nodes):,}'),
             ('Assemblies read', f'{read:,} of {len(assemblies):,}')]
    if missing_parents:
        facts.append(('Parents not found', f'{missing_parents:,}'))
    report = build_report(machines, rules, facts, unknown, unknown_rules, args.top)
    redact = home_redactor()
    if args.json:
        print(envelope_text('machine-noise', report, redact, data={'machines': machines, 'unreadAssemblies': unread}))
    else:
        print(render_markdown(report, redact))
    return 0


if __name__ == '__main__':
    sys.exit(main())
