"""A colony's radio noise, read from a save: `python scripts/machine-noise.py colony` (docs/development/radio-machine-noise.md).

machine-noise.py says what each kind of machine is; this says where those machines stand, which of them run, and what each antenna hears. The
sums are the game's own: tools/NoiseReport compiles the radio's physics straight from src/, so no figure or formula is written a second time here.
The save is only read, from the kit's save index and the file itself.
"""
from collections import Counter, defaultdict
from contextlib import closing
import json
import math
from pathlib import Path
import re
import subprocess
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
TOOL = ROOT / 'tools' / 'NoiseReport'
RADIO = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs'
CURE_FIGURES = {'noiseBlankerDb', 'noiseCancellerDb', 'whistleCutDb'}   # the upgrade figures that take machine noise off a station
ANTENNA, TELESCOPE, JAMMER = (f'Phobos.Radio.CompProperties_{name}' for name in ('Antenna', 'Telescope', 'Jammer'))
KIND_NAMES = {'steady hash': 'SteadyHash', 'clicks': 'Clicks', 'whistles': 'Whistles'}
OFF = (('<brokenDown>True', 'broken down'), ('<switchOn>False', 'switched off'), ('<powerOn>False', 'no power'))
STANDBY_SHARE = 0.1       # CompProperties_Jammer.standbyShare's default, for a jammer whose Def gives none
USUAL_HIT_POINTS = 100    # the game's own figure for a building whose Def gives none
USUAL_MHZ = 146.0         # where the levels are set, for an antenna that names no band we know

# What a player would call each machine, by what makes its noise: the first that fits, so a name comes before a cause.
CATEGORIES = (
    ('Sun lamps', {'things': {'SunLamp'}}),
    ('Our radio, radar and missile gear', {'starts': 'PhobosRadio_'}),
    ("Other mods' radars, missiles and guns", {'whys': {
        "a radar's pulses", 'traverse motors', 'missile electronics', "its laser's power supply", 'its capacitor chargers', 'its signal processors',
        "its dish's power supply", 'its motors and chargers', 'motors and chargers', 'its sparks'}}),
    ('Shields and energy fields', {'whys': {"its field's power supply", "its shield's power supply", "its shield's high-voltage supply"}}),
    ('Power: generators, reactors, solar, batteries', {'whys': {
        'an inverter', 'a generator', 'a generator and an inverter', "an engine's ignition", 'a charge controller', "a vehicle's charger", 'power gear',
        'generators and high-voltage gear', "a reactor's generator", "a steam turbine's generator", 'its power converters'}}),
    ('Oil, chemfuel, paste and chemistry plants', {'whys': {'pumps and refinery motors', 'compressors and pumps', 'its rectifier', "a blower's motor"}}),
    ('Workbenches, factories and farms', {'whys': {
        'motors', 'motors and conveyors', 'machinery', 'workshop motors', 'farm motors', 'food machinery', 'power electronics', 'its high-voltage pulses'}}),
    ('Heating, cooling and fridges', {'whys': {'a compressor and a thermostat', 'climate machinery'}}),
    ('Hydroponics', {'whys': {'a small pump'}}),
    ('Lamps', {'whys': {'a ballast or an LED driver', 'its ballast, as loud as a whole workshop'}}),
    ('Water and air pumps', {'whys': {'pumps and heaters', 'a pump and a heater', 'air pumps', "a pump's motor"}}),
    ('Doors', {'whys': {'a door motor', 'door motors'}}),
    ('Computers, medical gear and screens', {'whys': {
        'digital electronics', 'screens and electronics', 'electronics', 'medical electronics', 'its own synthesiser', 'its computer', 'its computers',
        'its servers'}}),
    ('Household and ship systems', {'whys': {'household electrics', 'ship systems', 'its power supply', 'the power supply of its amplifier'}}),
    ('Strays nothing knows', {'whys': {'unknown electronics'}}),
)
OTHER = 'Anything else'


def category_of(def_name, why):
    for title, test in CATEGORIES:
        if def_name in test.get('things', ()) or why in test.get('whys', ()) or ('starts' in test and def_name.startswith(test['starts'])):
            return title
    return OTHER


# --- What the Defs say --------------------------------------------------------------------------------------------------------

def number(text, default=None):
    try:
        return float((text or '').strip())
    except ValueError:
        return default


def facts_of(node, comps):
    """What the colony report needs of a ThingDef beside its noise: its hit points when they are settled, a bench's idle draw, and its antenna's,
    telescope's and jammer's own figures. comps is machine-noise.py's comps_of."""
    stuffed = node.find('stuffCategories') is not None and len(node.find('stuffCategories')) > 0
    facts = {'label': (node.findtext('label') or '').strip(), 'hitPoints': None if stuffed else number(node.findtext('statBases/MaxHitPoints'), USUAL_HIT_POINTS)}
    for props, _comp, li in comps:
        if li.find('idlePowerDraw') is not None:
            facts['idle'] = number(li.findtext('idlePowerDraw'))
        if props == ANTENNA:
            facts['antenna'] = {'band': li.findtext('bands/li'), 'extraDb': number(li.findtext('noiseExtraDb'), 0.0)}
        elif props == TELESCOPE:
            facts['telescope'] = {'shieldDb': number(li.findtext('figures/shieldDb'), 0.0)}
        elif props == JAMMER:
            facts['standby'] = number(li.findtext('standbyShare'), STANDBY_SHARE)
    return facts


def figures(rules_node, fade, settings):
    """The rules Def's figures as tools/NoiseReport takes them; settings is the player's own (a scale and the gentler choice)."""
    def of(name):
        return float(rules_node.findtext(name))
    slopes = {li.findtext('kind'): number(li.findtext('slopeDbPerDecade'), 0.0) for li in rules_node.find('kinds')}
    return {'restShare': of('restShare'), 'wornBelowShare': of('wornBelowShare'), 'wornMostDb': of('wornMostDb'), 'reachFloorDbm': of('reachFloorDbm'),
            'radiusLeastCells': int(of('radiusLeastCells')), 'radiusMostCells': int(of('radiusMostCells')), 'mergeBlockCells': int(of('mergeBlockCells')),
            'fadeStart': fade, 'metresPerCell': settings['metresPerCell'], 'slopeReferenceMHz': of('slopeReferenceMHz'), 'slopeLowMHz': of('slopeLowMHz'),
            'slopeHighMHz': of('slopeHighMHz'), 'hashSlope': slopes.get('SteadyHash', 0.0), 'clicksSlope': slopes.get('Clicks', 0.0),
            'whistlesSlope': slopes.get('Whistles', 0.0), 'slopeScale': of('gentlerSlopeScale') if settings['gentler'] else 1.0}


def level_figures(rules_node):
    """{kind: (noise a watt, cap)}, with the stray's own pair under 'stray', and the watts of a machine with no trader."""
    found = {li.findtext('kind'): (float(li.findtext('perWattDbm')), float(li.findtext('capDbm'))) for li in rules_node.find('kinds')}
    found['stray'] = (float(rules_node.findtext('strayPerWattDbm')), float(rules_node.findtext('strayCapDbm')))
    return found, float(rules_node.findtext('wattsWithoutTrader'))


def band_centres(folder=RADIO / 'Radio'):
    """{band's defName: its centre in MHz} from our own band Defs, the middle of the band where the Def gives no centre."""
    found = {}
    for path in sorted(Path(folder).glob('*.xml')):
        for node in ET.parse(path).getroot():
            low, high = number(node.findtext('lowMHz')), number(node.findtext('highMHz'))
            if node.tag.endswith('BandDef') and low is not None and high is not None:
                found[node.findtext('defName')] = number(node.findtext('centreMHz')) or (low + high) / 2
    return found


def fade_start(path=RADIO / 'Radio' / 'Rules.xml'):
    return float(next(ET.parse(path).getroot().iter('noiseFadeStartFraction')).text)


def cures(path=RADIO / 'Radio' / 'Upgrades.xml'):
    """({upgrade: label}, {buildings that can take one}) for the upgrades that take machine noise off a station."""
    labels, stations = {}, set()
    for node in ET.parse(path).getroot():
        if CURE_FIGURES & {li.findtext('name') for li in node.findall('figures/li')}:
            labels[node.findtext('defName')] = node.findtext('label')
            stations.update(li.text for li in node.findall('buildings/li'))
    return labels, stations


def player_settings(config):
    """The radio's settings the noise sums read, as the player's own settings file has them; each default is the code's (RadioMod.cs)."""
    found = {'metresPerCell': 1.0, 'gentler': False, 'depth': 'Everything', 'terminalNoise': True}
    for path in Path(config).glob('Mod_*_RadioMod.xml'):
        root = ET.parse(path).getroot()

        def of(name, default):
            node = next(root.iter(name), None)
            return default if node is None or not node.text else node.text.strip()
        found.update(metresPerCell=number(of('metresPerCell', '1'), 1.0), gentler=of('gentlerMachineNoiseOnHf', 'False') == 'True',
                     depth=of('machineNoiseDepth', 'Everything'), terminalNoise=of('terminalNoise', 'True') == 'True')
    return found


# --- What the save says -------------------------------------------------------------------------------------------------------

def saved_state(text):
    """'on', or why not. The game writes these only where they differ from a machine that runs."""
    return next((words for mark, words in OFF if mark in text), 'on')


def saved_upgrades(text):
    fitted = re.search(r'<PhobosUpgradesFitted>(.*?)</PhobosUpgradesFitted>', text, re.S)
    return re.findall(r'<li>([^<]+)</li>', fitted.group(1)) if fitted else []


def read_colony(conn, save, wanted, stamp, map_position=None):
    """The player's things of the wanted Defs that stand on one map: [{def, x, z, hitPoints, text}], with the map's size. stamp() must say the
    file is still the one indexed, before and after."""
    from phobos_modkit.games.rimworld.save_reports import PLAYER_FACTION_PREFIX
    maps = {position: (x, z) for position, x, z in conn.execute('SELECT position, size_x, size_z FROM map')}
    ours = {f'Faction_{load_id}' for load_id, def_name in conn.execute('SELECT load_id, def FROM faction') if (def_name or '').startswith(PLAYER_FACTION_PREFIX)}
    rows = [row for row in conn.execute('SELECT map, def, faction, pos_x, pos_z, hit_points, start, "end" FROM thing WHERE holder IS NULL AND map >= 0 '
                                        'AND pos_x IS NOT NULL ORDER BY start') if row[1] in wanted and row[2] in ours]
    if not rows:
        raise RuntimeError(f'{save.name} holds no powered machine of yours on any map.')
    chosen = map_position if map_position is not None else Counter(row[0] for row in rows).most_common(1)[0][0]
    if not stamp():
        raise RuntimeError(f'{save.name} has been saved again since it was indexed. Run this again.')
    found = []
    with open(save, 'rb') as handle:
        for where, def_name, _faction, x, z, hit_points, start, end in rows:
            if where != chosen:
                continue
            handle.seek(start)
            found.append({'def': def_name, 'x': x, 'z': z, 'hitPoints': hit_points, 'text': handle.read(end - start).decode('utf-8', 'replace')})
    if not stamp():
        raise RuntimeError(f'{save.name} was saved while it was being read. Run this again.')
    return {'save': save.name, 'things': found, 'size': maps.get(chosen, (0, 0)), 'map': chosen, 'otherMaps': len({row[0] for row in rows}) - 1}


def colony_input(colony, machines, facts, rules_node, fade, settings, centres):
    """(what tools/NoiseReport takes, its machines' things, its antennas' things, [(def, why not running)])."""
    levels, small = level_figures(rules_node)
    layers = {'NamedOnly': 1, 'UpToFunction': 2, 'UpToGroup': 3}.get(settings['depth'], 4)
    rank = {'named': 1, 'function': 2, 'group': 3, 'stray': 4}
    sources, things, ears, ear_things, idle = [], [], [], [], []
    for thing in colony['things']:
        name = thing['def']
        known, machine = facts.get(name, {}), machines.get(name)
        state = saved_state(thing['text'])
        if 'antenna' in known or 'telescope' in known:
            antenna = known.get('antenna', {})
            ears.append({'name': name, 'x': thing['x'], 'z': thing['z'], 'mhz': centres.get(antenna.get('band'), USUAL_MHZ), 'extraDb': antenna.get('extraDb', 0.0),
                         'shield': known['telescope']['shieldDb'] if 'telescope' in known else None})
            ear_things.append(thing)
        if machine is None or machine['kind'] not in KIND_NAMES or rank[machine['layer']] > layers or (machine.get('computer') and not settings['terminalNoise']):
            continue
        if state != 'on' and machine.get('when', 'PowerOn') == 'PowerOn':
            idle.append((name, state))
            continue
        kind, rest = KIND_NAMES[machine['kind']], machine.get('rest')
        watts = small if machine.get('battery') else machine['watts'] or 0.0
        if 'standby' in known and '<PhobosJammerSending>True' not in thing['text']:
            watts *= known['standby']
        if rest == 'Unattended' and known.get('idle'):
            watts = known['idle']
        if machine.get('shielded'):
            watts = 0.0   # its own power is shielded, and what a save shows of it is only that: an amplifier's watts are live, and not saved
        if machine.get('level') is None and not watts:
            continue
        per_watt, cap = levels['stray' if machine['layer'] == 'stray' else kind]
        whole = known.get('hitPoints')
        sources.append({'name': name, 'category': category_of(name, machine['why']), 'x': thing['x'], 'z': thing['z'], 'kind': kind, 'watts': watts, 'perWatt': per_watt,
                        'cap': cap, 'fixed': machine.get('level'), 'radius': int(machine.get('radius') or 0), 'atRest': bool(rest) and rest != 'Never',
                        'sound': thing['hitPoints'] / whole if whole and thing['hitPoints'] is not None else None})
        things.append(thing)
    width, height = colony['size']
    return {'figures': figures(rules_node, fade, settings), 'machines': sources, 'ears': ears, 'width': width or 0, 'height': height or 0}, things, ear_things, idle


def run_tool(payload):
    """tools/NoiseReport's answer, building it first when it is missing or older than the sums it compiles."""
    dll = TOOL / 'bin' / 'net10.0' / 'NoiseReport.dll'
    sources = [TOOL / 'Program.cs', TOOL / 'NoiseReport.csproj', *(ROOT / 'src' / 'PhobosRadio' / 'Physics').glob('*.cs')]
    if not dll.is_file() or any(source.stat().st_mtime > dll.stat().st_mtime for source in sources):
        built = subprocess.run(['dotnet', 'build', str(TOOL / 'NoiseReport.csproj'), '--nologo', '-v', 'q'], capture_output=True, text=True)
        if built.returncode != 0:
            raise RuntimeError('tools/NoiseReport did not build:\n' + built.stdout[-2000:] + built.stderr[-2000:])
    done = subprocess.run(['dotnet', str(dll)], input=json.dumps(payload), capture_output=True, text=True, encoding='utf-8')
    if done.returncode != 0:
        raise RuntimeError('tools/NoiseReport failed:\n' + done.stderr[-2000:])
    return json.loads(done.stdout)


# --- The report ---------------------------------------------------------------------------------------------------------------

def dbm(value):
    return 'silent' if value is None else f'{value:.0f}'


def share(value):
    return f'{100 * value:.0f}%' if value >= 0.01 or value == 0 else 'under 1%'


def tally(payload, answer, key):
    """{key of a machine: [how many, their power together in milliwatts]}."""
    found = defaultdict(lambda: [0, 0.0])
    for machine, level in zip(payload['machines'], answer['levels']):
        if level is not None:
            found[machine[key]][0] += 1
            found[machine[key]][1] += 10 ** (level / 10)
    return found


def together(milliwatts):
    return 10 * math.log10(milliwatts)


def build(colony, payload, answer, ear_things, idle, machines, facts, cure_labels, stations, settings, top, before=None):
    from phobos_modkit.report import Bullets, Fact, Finding, Findings, Report, Table

    def label(name):
        return facts.get(name, {}).get('label') or name
    by_type, by_category = tally(payload, answer, 'name'), tally(payload, answer, 'category')
    whole = sum(power for _n, power in by_type.values()) or 1.0
    count = sum(n for n, _p in by_type.values())
    ears = list(zip(payload['ears'], answer['ears']))
    report = Report("Your colony's radio noise", facts=[
        Fact('Save', colony['save']), Fact('Map', f"{colony['size'][0]} by {colony['size'][1]}" + (f", and {colony['otherMaps']} more not read (--map)" if colony['otherMaps'] else '')),
        Fact('Machines making noise', f'{count:,}'), Fact('Sources once merged', f"{answer['sources']:,}"), Fact('Antennas and telescopes', f'{len(ears)}')])
    report.lines.append('Every machine of yours on the map that runs, by the sums the game itself does. Noise is in dBm in a 12.5 kHz voice channel: every 3 more is twice '
                        'the noise, and a usual station hears down to about -127 by itself.')

    findings = []
    for ear, heard in ears:
        if heard['ownShare'] > 0.01:
            findings.append(Finding(f"{label(ear['name'])} at ({ear['x']}, {ear['z']}) hears itself: {share(heard['ownShare'])} of its noise is its own supply. What listens should be "
                                    'quiet in MachineNoise.xml.', role='risk', value=heard['ownShare']))
        if heard['kelvin'] is not None:
            verdict = 'good' if heard['kelvin'] < 60 else 'too much to hear anything but you' if heard['kelvin'] > 400 else 'fair'
            findings.append(Finding(f"{label(ear['name'])} at ({ear['x']}, {ear['z']}) works at {heard['kelvin']:,.0f} K: {verdict} (its own receiver is 25 K).",
                                    role='success' if heard['kelvin'] < 60 else 'risk' if heard['kelvin'] > 400 else 'observed', value=heard['kelvin'], unit='K'))
    if findings:
        report.blocks.append(Findings(findings))

    at_antennas, loudest_at = Counter(), Counter()
    for _ear, heard in ears:
        for category, part in heard['categories'].items():
            at_antennas[category] += part / len(ears)
        if heard['categories']:
            loudest_at[max(heard['categories'], key=heard['categories'].get)] += 1
    report.section('By category', Table(['Category', 'Machines', 'Of all noise made', 'Of what the antennas hear', 'Loudest at'], [
        [category, n, share(power / whole), share(at_antennas[category]), f'{loudest_at[category]} of {len(ears)}' if loudest_at[category] else '']
        for category, (n, power) in sorted(by_category.items(), key=lambda item: (-at_antennas[item[0]], -item[1][1]))]))

    report.section('At each antenna', Table(['Antenna', 'Place', 'MHz', 'Noise', 'The loudest three: how many cells off, and their share'], [
        [label(ear['name']), f"({ear['x']}, {ear['z']})", f"{ear['mhz']:g}", dbm(heard['dbm']),
         '; '.join(f"{label(payload['machines'][one['machine']]['name'])} {one['cells']:.0f} off, {share(one['share'])}" for one in heard['loudest'])]
        for ear, heard in sorted(ears, key=lambda pair: -(pair[1]['dbm'] if pair[1]['dbm'] is not None else -999))]))
    if answer.get('map'):
        tenths = answer['map']['tenthsDbm']
        report.section('Over the whole map, on 2 m', Bullets([
            f"The quietest tenth of the map is under {tenths[0]:.0f} dBm, half of it under {tenths[4]:.0f}, and the loudest tenth over {tenths[8]:.0f}.",
            f"{share(answer['map']['quietShare'])} of it is quieter than a usual station's own noise ({answer['map']['quietDbm']:.0f} dBm)."]))

    report.section('By type, the most noise together first', Table(['Machine', 'Def', 'How many', 'Each', 'Together', 'Of all noise made', 'Kind', 'What makes it', 'Layer'], [
        [label(name), name, n, f'{together(power / n):.0f}', f'{together(power):.0f}', share(power / whole), machines[name]['kind'], machines[name]['why'], machines[name]['layer']]
        for name, (n, power) in sorted(by_type.items(), key=lambda item: -item[1][1])[:top]], total=len(by_type)))

    fitted = [(thing, [cure_labels[u] for u in saved_upgrades(thing['text']) if u in cure_labels]) for thing in colony['things'] if thing['def'] in stations]
    if fitted:
        report.section('Fitted against noise', Bullets([f'{sum(bool(have) for _t, have in fitted)} of your {len(fitted)} stations have a cure fitted.']), Table(
            ['Station', 'Place', 'Fitted'], [[label(t['def']), f"({t['x']}, {t['z']})", ', '.join(have) or 'nothing'] for t, have in fitted][:top], total=len(fitted)))

    strays = Counter({name: n for name, (n, _p) in by_type.items() if machines[name]['layer'] == 'stray'})
    if strays:
        report.section('Strays: machines no rule knows', Table(['Machine', 'Def', 'Architect group', 'How many'], [
            [label(name), name, machines[name]['group'] or '', n] for name, n in strays.most_common(top)], total=len(strays)))
    if idle:
        stopped = Counter(idle)
        report.section('Not running, so silent', Table(['Machine', 'Why', 'How many'], [[label(name), why, n] for (name, why), n in stopped.most_common(min(top, 12))],
                                                       total=len(stopped)))
    if before:
        now, then = {name: n for name, (n, _p) in by_type.items()}, before['types']
        changed = sorted(((name, now.get(name, 0) - then.get(name, 0)) for name in {*now, *then}), key=lambda item: (-abs(item[1]), item[0]))
        report.section(f"Since {before['save']}", Bullets([f"{count - sum(then.values()):+,} machines making noise ({sum(then.values()):,} then), "
                                                           f"{answer['sources'] - before['sources']:+,} sources ({before['sources']:,} then)."]),
                       Table(['Machine', 'Def', 'Then', 'Now', 'Change'], [[label(name), name, then.get(name, 0), now.get(name, 0), f'{change:+d}'] for name, change in changed if change][:top],
                             total=sum(bool(change) for _name, change in changed)))

    limits = ['A save does not hold what each machine draws at the moment: solar panels count at their full figure (none at night), and a machine whose draw follows its work, '
              "as D'thorga's own plants' does, at what its Def says.",
              'Workbenches count as unattended and turrets as having no target. In use, each is up to 13 dB louder.',
              'Jamming, running vehicles and the air itself are not in it.']
    if settings['depth'] != 'Everything':
        limits.insert(0, f"Your setting \"Which machines make radio noise\" is {settings['depth']}, and the machines it leaves out are left out here.")
    report.section('Limits', Bullets(limits))
    return report


def data_of(payload, answer, idle):
    """The figures behind the report, for --json."""
    return {'machines': [{**machine, 'level': level} for machine, level in zip(payload['machines'], answer['levels'])],
            'antennas': [{**ear, **heard} for ear, heard in zip(payload['ears'], answer['ears'])], 'sources': answer['sources'], 'map': answer.get('map'),
            'notRunning': [{'def': name, 'why': why, 'count': n} for (name, why), n in Counter(idle).most_common()]}


def read_save(name, args, machines, facts, rules_node, settings, cache, environ=None, settings_file=None):
    """(colony, payload, answer, antennas' things, not running) for one save, the newest when no name is given."""
    from phobos_modkit import cache as derived
    from phobos_modkit.games.rimworld import paths, save as saves
    folder = paths.saves_path(None, environ, settings_file)
    save = saves.find_save(folder, name)
    index, _built = saves.ensure(save, cache, environ=environ)
    _labels, stations = cures()
    wanted = {n for n, m in machines.items() if m['kind'] in KIND_NAMES} | {n for n, f in facts.items() if 'antenna' in f or 'telescope' in f} | stations
    with closing(derived.open_read_only(index)) as conn:
        meta = dict(conn.execute('SELECT key, value FROM meta'))
        colony = read_colony(conn, save, wanted, lambda: all(meta.get(k) == v for k, v in derived.file_stamp(save).items()), args.map)
    payload, _things, ear_things, idle = colony_input(colony, machines, facts, rules_node, fade_start(), settings, band_centres())
    return colony, payload, run_tool(payload), ear_things, idle
