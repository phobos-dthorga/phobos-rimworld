"""Run factions' plans of attack over a save's past, against the raids that really came, to set the plan figures (docs/development/faction-attacks.md, FA123).

Plans of attack were built in D'thorga Framework 0.710.0, long after most saves began, so a save holds only the last few plans. The replay asks
what the plan clock would have done had it run all along: each day, as the game's own pass does, plans look, gather and ripen by the real rule
(AttackPlanRule), and every raid the storyteller really sent finds its faction's plan ripe, or not. So it says how many raids a plan would have
become, how much warning a gathering would have given, how often a ripe plan waited in vain, and what a changed figure would do.

    python scripts/attack-replay.py                                   the newest save, at the Def's own figures
    python scripts/attack-replay.py --set ripeDays=30                 with a figure changed (the names are PhobosAttackPlansRulesDef's fields)
    python scripts/attack-replay.py --sweep ripeDays=10,20,40,60      one line of results a value
    python scripts/attack-replay.py totals                            the whole past summed, and the save's own plans against the rule
    python scripts/attack-replay.py totals --set ripeDays=20          the same, the Def's figures beside the changed ones
    python scripts/attack-replay.py inputs --save PG5                 only print the history, as JSON

A thin caller for phobos-modkit's `replay` command (the pinned submodule; its guide is docs/replay.md there), which joins this script's `inputs`
with tools/AttackReplay, the program that compiles the real rule from src/PhobosFramework/Rules. The rule is never written a second time here.
What this script adds is this repository's own: which raids count and where they are read from, each faction's distance from home, the Def's
figures and the day's pass tick from our own files, and the save's plans for the check.
"""
import io
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile
from xml.etree import ElementTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)
import deploy  # noqa: E402  (shared path settings)

ROOT = Path(__file__).resolve().parents[1]
REPLAY = 'attack-plans'
RULES = ROOT / 'mods' / 'PhobosFramework' / 'Mods' / 'World' / 'Common' / 'Defs' / 'Phobos' / 'Framework' / 'AttackPlans.xml'
PASS_SOURCE = ROOT / 'src' / 'PhobosFramework.World' / 'Operations' / 'AttackPlans.cs'
FIGURES = ('lookDays', 'gatherDays', 'gatherDaysPerHundredTiles', 'ripeDays', 'worldCap')
TICKS_PER_QUADRUM = 900000
QUADRUMS = ('Aprimay', 'Jugust', 'Septober', 'Decembary')
# The storyteller's raids a plan can become: those that ask our raid home (RaidHomes), the game's enemy raid [A; a raid kind another mod adds
# that reaches the same call would be missed here].
RAID_INCIDENTS = {'RaidEnemy'}
COMBAT_RECORD = '%CombatRecord'            # UI Rethemed's history of threats (UIRethemed.History.CombatRecord), where the save has it
ACCOUNTS = '%GameComponent_PhobosOperations'


class ReplayInputsError(RuntimeError):
    pass


def _save(words, save=None):
    """One rimworld-save report as its JSON envelope."""
    from phobos_modkit.games.rimworld.save_cli import main as rimworld_save
    out = io.StringIO()
    code = rimworld_save([*words, *(['--save', save] if save else []), '--json'], settings_file=deploy.SETTINGS_FILE, out=out)
    if code != 0:
        raise ReplayInputsError(f'rimworld-save {words[0]} failed; run python scripts/query-save.py {words[0]} to see why.')
    return json.loads(out.getvalue())


def _rows(envelope):
    return next((block['rows'] for section in envelope['report']['sections'] for block in section['blocks']
                 if block.get('type') == 'table'), [])


def _sql(query, save):
    return _rows(_save(['sql', query, '--top', '10000000'], save))


def _number(text):
    return float(str(text).replace(',', ''))


def rule_figures(path=RULES):
    """The plan figures as our Def writes them (PhobosAttackPlansRulesDef), which the game reads over the code's own."""
    found = ElementTree.parse(path).getroot().find('.//{*}PhobosAttackPlansRulesDef')
    if found is None:
        found = next((e for e in ElementTree.parse(path).getroot() if e.tag.endswith('PhobosAttackPlansRulesDef')), None)
    figures = {}
    for name in FIGURES:
        text = found.findtext(name) if found is not None else None
        if text is not None:
            figures[name] = float(text)
    return figures


def pass_offset(path=PASS_SOURCE):
    """The tick within each day the plans' pass runs at (AttackPlans.PassOffset), read from the code so it is kept in one place."""
    found = re.search(r'PassOffset\s*=\s*(\d+)', path.read_text(encoding='utf-8'))
    if not found:
        raise ReplayInputsError(f'{path.name} no longer says when the plans\' day pass runs (PassOffset).')
    return int(found.group(1))


def items(rows, first):
    """A component's saved list as one dict an item, from its (path, value) rows in save order; each item begins at its <first> key."""
    found = []
    for path, value in rows:
        key = path.rsplit('/', 1)[-1]
        if path.endswith('/' + first) and path.count('/li/') == 1:
            found.append({})
        if found and path.count('/li/') == 1:
            found[-1][key] = str(value).strip()
    return found


def combat_raids(save):
    """[(faction load ID, tick)] of the storyteller's raids on the colony's homes, from UI Rethemed's record; None when the save has none."""
    rows = _sql(f"SELECT path, value FROM component_view WHERE component LIKE '{COMBAT_RECORD}' AND path LIKE 'threats/li/%' ORDER BY id", save)
    if not rows:
        return None
    raids = []
    for item in items(rows, 'id'):
        if item.get('incidentDef') in RAID_INCIDENTS and item.get('home') == 'True' and item.get('factionId') and item.get('startTick'):
            raids.append((int(_number(item['factionId'])), int(_number(item['startTick']))))
    return raids


def account_raids(save):
    """[(faction load ID, tick)] from our own raid accounts: the last few raids of each faction (GameComponent_PhobosOperations)."""
    rows = _sql(f"SELECT path, value FROM component_view WHERE component LIKE '{ACCOUNTS}' AND path LIKE 'PhobosOperations_Accounts/li/%' ORDER BY id", save)
    return [(int(item['faction'].rpartition('_')[2]), int(_number(item['begun']))) for item in items(rows, 'faction')
            if item.get('faction', '').startswith('Faction_') and item.get('begun')]


def period_names(first, last, first_year):
    return [f'{QUADRUMS[q % 4]} {first_year + q // 4}' for q in range(first, last + 1)]


def _shape(save):
    """The planet's tile model, for distances as the game reckons them; None when the save's world cannot be placed."""
    from phobos_modkit import cache
    from phobos_modkit.games.rimworld import planet
    rows = _sql("SELECT element, data FROM planet_grid WHERE element IN ('tileElevation', 'tileElevationDeflate') ORDER BY id", save)
    if not rows:
        return None
    count = len(planet.decode(rows[0][1], rows[0][0].endswith('Deflate'), 'H'))
    subdivisions = planet.subdivisions_for(count)
    if subdivisions is None:
        return None
    return planet.load_shape(cache.folder(planet.CACHE_FOLDER, settings_file=deploy.SETTINGS_FILE), subdivisions)


def build_inputs(save=None):
    game = _sql('SELECT ticks_game, game_start_abs_tick, starting_year FROM game', save)
    if not game:
        raise ReplayInputsError('This save holds no game clock.')
    now, start_abs, first_year = int(_number(game[0][0])), int(_number(game[0][1])), int(_number(game[0][2] or 5500))
    raids, source = combat_raids(save), "UI Rethemed's record of threats"
    if raids is None:
        raids, source = account_raids(save), 'our own raid accounts (the last five of each faction)'
    snapshot = _save(['plans'], save)['data']['snapshot']
    saved = snapshot['plans']
    if not raids and not saved:
        raise ReplayInputsError('This save holds no raids on the colony and no plans of attack: there is nothing to replay.')
    factions = {int(_number(load)): {'def': def_, 'name': name or def_} for load, def_, name in _sql('SELECT load_id, def, name FROM faction', save)}
    homes = [int(str(tile).partition(',')[0]) for tile, in _sql(
        "SELECT w.tile FROM map m JOIN world_object w ON m.world_object = w.def || '_' || w.object_id OR m.world_object = 'WorldObject_' || w.object_id "
        "WHERE m.generator LIKE '%Player%' ORDER BY m.position", save) if str(tile).partition(',')[0].isdigit()]
    towns = {}
    for ref, tile in _sql("SELECT faction, tile FROM world_object WHERE class = 'Settlement' AND faction LIKE 'Faction_%'", save):
        number, _, layer = str(tile or '').partition(',')
        if number.isdigit() and (layer or '0') == '0':
            towns.setdefault(int(ref.rpartition('_')[2]), []).append(int(number))
    shape = _shape(save) if homes else None
    start = min([tick for _, tick in raids] + [p['stages'][0][1] for p in saved if p['stages'] and p['stages'][0][1] is not None])
    by_faction = {}
    for load, tick in raids:
        by_faction.setdefault(load, []).append(tick)
    for plan in saved:
        by_faction.setdefault(int(plan['sender']['id']), [])
    places, distances = [], {'saved plan': 0, 'nearest town': 0, 'none known': 0}
    for load in sorted(by_faction, key=lambda f: factions.get(f, {}).get('name', str(f))):
        own = [p for p in saved if p['sender']['id'] == str(load) and p.get('tiles')]
        if own:
            tiles, how = float(own[-1]['tiles']), 'saved plan'
        elif shape is not None and towns.get(load):
            tiles, how = min(shape.tiles_apart(homes[0], town) for town in towns[load]), 'nearest town'
        else:
            tiles, how = 0.0, 'none known'
        distances[how] += 1
        info = factions.get(load, {'def': '?', 'name': f'faction {load}'})
        places.append({'key': str(load), 'name': info['name'], 'group': info['def'],
                       'measures': {'raids': sorted(by_faction[load]), 'tiles': round(tiles, 1), 'tilesFrom': how,
                                    'plans': 0 if how == 'none known' else 1}})
    first_quadrum, last_quadrum = (start_abs + start) // TICKS_PER_QUADRUM, (start_abs + now) // TICKS_PER_QUADRUM
    periods = period_names(first_quadrum, last_quadrum, first_year)
    if periods:
        periods[-1] += ' (so far)'
    notes = [
        f"**The raids are the storyteller's own, read from {source}**: {len(raids)} enemy raids on the colony's homes from day {start // 60000}. "
        "A raid kind another mod adds, or a raid on a place that is no home, is not counted. Before the record begins nothing is replayed.",
        "**Every faction that raided is taken to hold a cause throughout, and its town and the colony's home to stand**: the save keeps no "
        "history of goodwill, of causes or of towns, so the replay cannot ask again as the game does each day (FA5). It counts only factions "
        "that raided or planned, so the world's cap is met less often than in the game, where every hostile faction with a cause plans.",
        f"**Distances**: from the faction's newest saved plan for {distances['saved plan']}, from the home to its nearest town for "
        f"{distances['nearest town']} (the game picks a raid's home town by its people, near or far). "
        f"{distances['none known']} hold no town on the colony's layer of the world, so make no plan, as in the game: all their raids come unplanned.",
        '**A raid is never held back on its way in here**, so a ripe plan never waits for one past its days.',
        "**A plan never slips or stands down for means lost here** (FA29, Framework 0.802.0): the save keeps no history of a town's means, "
        "so the replay's plans keep the time the rule gives; the save's own plans that slipped are counted apart in `totals`.",
    ]
    facts = [['Save', save or 'the newest'], ['Raids', f'{len(raids):,}, from {source}'], ['Factions', f'{len(places)}'],
             ['From', f'day {start // 60000:,}'], ['To', f'day {now // 60000:,}'], ['Plans in the save', f'{len(saved)}']]
    return {
        'facts': facts, 'notes': notes, 'periods': periods, 'places': places,
        'startTick': start, 'endTick': now, 'gameStartAbsTick': start_abs, 'firstQuadrum': first_quadrum,
        'passOffset': pass_offset(), 'ruleFigures': rule_figures(),
        'savedPlans': [{'id': p['id'], 'stages': [s for s, _ in p['stages']], 'ticks': [t for _, t in p['stages']], 'tiles': p.get('tiles') or 0}
                       for p in saved if all(t is not None for _, t in p['stages'])],
    }


SERIES = ('plans made', 'became raids', 'stood down', 'raids', 'raids from a plan', 'days from gathering to raid', 'days ripe before the raid',
          'days held by the world\'s cap')


def totals(result):
    """The whole's series summed over its periods, with the shares and means worked out from them."""
    series = (result.get('whole') or {}).get('series') or {}
    found = {name: sum(value for value in series.get(name, []) if value is not None) for name in SERIES}
    planned = found['raids from a plan']
    found['share'] = 100 * planned / found['raids'] if found['raids'] else 0
    found['warning'] = found['days from gathering to raid'] / planned if planned else 0
    found['waited'] = found['days ripe before the raid'] / planned if planned else 0
    return found


ROWS = (('plans made', 'Plans made', '{:,.0f}'), ('became raids', 'Became the storyteller\'s raid', '{:,.0f}'),
        ('stood down', 'Stood down, ripe too long', '{:,.0f}'), ('raids', 'Raids on the colony\'s homes', '{:,.0f}'),
        ('share', 'Raids that came from a plan', '{:.0f}%'), ('warning', 'Days from gathering to the raid, on average', '{:.1f}'),
        ('waited', 'Days ripe before the raid, on average', '{:.1f}'), ('days held by the world\'s cap', 'Faction-days held by the world\'s cap', '{:,.0f}'))


def totals_text(own, changed, figures, check):
    named = ', '.join(f'{k} = {v:g}' for k, v in figures.items())
    lines = ['| Over the past replayed | At the Def\'s figures' + (f' | With {named}' if figures else '') + ' |',
             '| --- | --- |' + (' --- |' if figures else '')]
    for key, label, form in ROWS:
        lines.append(f'| {label} | {form.format(own[key])}' + (f' | {form.format(changed[key])}' if figures else '') + ' |')
    if check:
        lines += ['', f"The save's own plans against the rule at the Def's figures: {check['agree']} of {check['compared']} stages reached on the "
                  f"day the rule gives, {check['earlier']} stood down earlier for another reason (a cause, town or target gone, the town "
                  f"attacked or too weak), {check.get('slipped', 0)} slipped as the town lost means (back to gathering, or ripe later)." + (' Differing: ' + '; '.join(check['off'][:5]) + '.' if check['off'] else '')]
    return '\n'.join(lines)


def _figures(argv):
    figures = {}
    for i, word in enumerate(argv):
        if word == '--set' and i + 1 < len(argv) and re.match(r'^\w+=[-\d.]+$', argv[i + 1]):
            name, value = argv[i + 1].split('=')
            figures[name] = float(value)
    return figures


def _result(envelope):
    return (envelope.get('data') or envelope)['result']


def main(argv=None, out=None):
    argv = list(sys.argv[1:] if argv is None else argv)
    try:
        _modkit.ensure()
    except _modkit.MissingModKit as missing:
        print(missing, file=sys.stderr)
        return 2
    if out is None and hasattr(sys.stdout, 'reconfigure'):
        sys.stdout.reconfigure(encoding='utf-8', errors='replace')
    out = out or sys.stdout
    save = argv[argv.index('--save') + 1] if '--save' in argv and argv.index('--save') + 1 < len(argv) else None
    try:
        if argv[:1] == ['inputs']:
            out.write(json.dumps(build_inputs(save)) + '\n')
            return 0
    except (ReplayInputsError, subprocess.CalledProcessError) as problem:
        print(problem, file=sys.stderr)
        return 1
    from phobos_modkit.replay import main as replay
    if argv[:1] == ['totals']:
        figures = _figures(argv)
        passes = ['--pass', '--save ' + json.dumps(save)] if save else []
        runs = []
        with tempfile.TemporaryDirectory() as folder:
            kept = str(Path(folder) / 'history.json')
            # The history is gathered once and kept, and the second run reads it back: both replay the same past.
            for sets, source in (([], [*passes, '--keep', kept]),
                                 ([w for name, value in figures.items() for w in ('--set', f'{name}={value:g}')], ['--inputs', kept])):
                if source[-2:-1] == ['--inputs'] and not figures:
                    runs.append(runs[0])
                    continue
                buffer = io.StringIO()
                if replay(['run', REPLAY, '--root', str(ROOT), '--json', *sets, *source], out=buffer) != 0:
                    return 1
                runs.append(_result(json.loads(buffer.getvalue())))
        out.write(totals_text(totals(runs[0]), totals(runs[1]), figures, runs[0].get('check')) + '\n')
        return 0
    words = []
    while argv:
        word = argv.pop(0)
        if word == '--save' and argv:
            words += ['--pass', word + ' ' + json.dumps(argv.pop(0))]
        else:
            words.append(word)
    return replay(['run', REPLAY, '--root', str(ROOT), *words], out=out)


if __name__ == '__main__':
    sys.exit(main())
