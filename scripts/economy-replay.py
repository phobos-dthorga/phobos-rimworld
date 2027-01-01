"""Replay the living economy over a save's whole past, to tune its figures (docs/development/living-economy.md).

Every town's harvest since the game began is worked out again from the save, exactly as the game would have measured it (the
tile's real temperatures against its season's), and run through the mod's real economy rules, quadrum by quadrum: which towns,
factions and the world would have been in a boom or a recession, when, and how often. Change a figure and run it again.

    python scripts/economy-replay.py                                  the newest save, at the rules' own figures
    python scripts/economy-replay.py --save PG19                      one save
    python scripts/economy-replay.py --set recessionGap=-0.08         with a figure changed (the names are EconomyFigures' fields)
    python scripts/economy-replay.py --sweep boomGap=0.03,0.05,0.1    one line of results for each value
    python scripts/economy-replay.py --set shares.livingShare=0.7     the same for the share market's figures (ShareFigures)
    python scripts/economy-replay.py --keep K:/what-if.json           also keep the history, to change by hand
    python scripts/economy-replay.py --inputs K:/what-if.json         run a kept history: what if a town were hit, or trade grew
    python scripts/economy-replay.py inputs --save PG19               only print the history, as JSON
    python scripts/economy-replay.py longer 50 < a.json > b.json      a kept history made to last fifty years, by repeating it
    python scripts/economy-replay.py own < asked.json                 the owner's own figures file, as the kit's `replay own` asks

A thin caller for phobos-modkit's `replay` command (the pinned submodule; its guide is docs/replay.md there), which joins this
script's `inputs` with tools/EconomyReplay, the program that compiles the real rules from src/PhobosFramework/Rules. The rules are
never written a second time here. What this script adds is this repository's own: which towns the economy counts, the hour each is
sampled at, and the check below.

**The check**: a save made with the living economy holds each town's growth sums for the quadrum in progress. The history's own
sums for the same days are set against them, and the result is a line of every report, so a change in the game's weather rules or
in ours shows at once.
"""
import importlib.util
import io
import json
from pathlib import Path
import re
import sys
from xml.etree import ElementTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)
import deploy  # noqa: E402  (shared path settings)

ROOT = Path(__file__).resolve().parents[1]
REPLAY = 'living-economy'
PLAYER_FACTION_PREFIX = 'PlayerColony'
TICKS_PER_DAY = 60000
QUADRUMS_A_YEAR = 4
CHECK_DAYS = 15                   # daily samples asked for, to set against the save's own sums for the quadrum in progress
ROUNDING = 0.051                  # the save keeps a sum to one decimal place
ECONOMY_LINES = ("SELECT value FROM component_view WHERE component LIKE '%GameComponent_PhobosEconomy' "
                 "AND path = 'PhobosEconomy_Places/li' ORDER BY id")
PLACE_KINDS = ROOT / 'mods' / 'PhobosIndustry' / 'Common' / 'Defs' / 'Phobos' / 'Industry' / 'PlaceKinds.xml'
GROUND_SHEET = ROOT / 'mods' / 'PhobosFramework' / 'Mods' / 'World' / 'Common' / 'Defs' / 'Phobos' / 'WorldIndustry' / 'GroundSheet.xml'
HALL_KINDS = ROOT / 'mods' / 'PhobosIndustry' / 'Common' / 'Defs' / 'Phobos' / 'Industry' / 'HallKinds.xml'
TOWN_KINDS = ROOT / 'mods' / 'PhobosFramework' / 'Mods' / 'World' / 'Common' / 'Defs' / 'Phobos' / 'TownKinds.xml'
NEED_PER_PERSON = 10.0            # an ordinary quadrum's output a person (EconomyFigures: 4 of harvest and 6 of crafts)
ROUTE_VALUES = ("SELECT path, value FROM component_view WHERE component LIKE '%GameComponent_PhobosGroundTraffic' "
                "AND path LIKE 'PhobosRadio_GroundRoutes/li/%' ORDER BY id")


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


def saved_sums(lines):
    """{town ID: (real growth, ordinary growth, days)} for the quadrum in progress, from the economy's saved lines."""
    found = {}
    for line in lines:
        fields = line.split('|')
        if fields[0].startswith('t') and fields[0][1:].isdigit() and len(fields) > 4 and fields[4].count(';') >= 2:
            real, ordinary, days = fields[4].split(';')[:3]
            found[int(fields[0][1:])] = (float(real), float(ordinary), int(days))
    return found


def saved_people(lines):
    """{town ID: about how many live there} from the economy's saved lines: the middle of a town's kept outputs over what a person makes in an ordinary
    quadrum. The save keeps no head count (TownKinds draws it from the town's number and its land), and a middle quadrum is an ordinary one."""
    found = {}
    for line in lines:
        fields = line.split('|')
        if not (fields[0].startswith('t') and fields[0][1:].isdigit()) or len(fields) < 3:
            continue
        outputs = sorted(float(v) for v in fields[2].split(';') if v)
        if outputs and outputs[len(outputs) // 2] > 0:
            found[int(fields[0][1:])] = max(10, round(outputs[len(outputs) // 2] / NEED_PER_PERSON))
    return found


def town_place(people, tech, path=None):
    """A town's size, 0 a village to 3 a city, from its people: the size of the town kind of its tech level (TownKinds.xml) whose people are nearest, by
    the ratio of the two."""
    sizes, techs = ('Village', 'Town', 'LargeTown', 'City'), ('Undefined', 'Animal', 'Neolithic', 'Medieval', 'Industrial', 'Spacer', 'Ultra', 'Archotech')
    best = (float('inf'), 1)
    for kind in ElementTree.parse(path or TOWN_KINDS).getroot().iter('Phobos.Framework.WorldMap.PhobosTownKindDef'):
        if not (techs.index(kind.findtext('minTechLevel') or 'Undefined') <= tech <= techs.index(kind.findtext('maxTechLevel') or 'Archotech')):
            continue
        typical = float(kind.findtext('people') or 100)
        best = min(best, (max(typical / people, people / typical), sizes.index(kind.findtext('size') or 'Village')))
    return best[1]


def check(places, saved):
    """(towns compared, towns that agree) between the history's sums over each town's newest days and the save's own. A town the
    save measured for more days than were asked for is left out."""
    compared = agree = 0
    for place in places:
        if place['id'] not in saved:
            continue
        real, ordinary, days = saved[place['id']]
        samples = place.get('lastDays', [])
        if days <= 0 or days > len(samples):
            continue
        compared += 1
        ours_real = sum(sample[4] for sample in samples[-days:])
        ours_ordinary = sum(sample[3] for sample in samples[-days:])
        # A save loaded part-way through a quadrum rounds its sums once more each time, so a tenth either way a load still agrees.
        agree += abs(ours_real - real) <= ROUNDING * 2 and abs(ours_ordinary - ordinary) <= ROUNDING * 2
    return compared, agree


def routes(rows):
    """The save's weekly trade routes: [{from, to, every, due}], towns by their IDs, due in the game's ticks."""
    found = []
    for path, value in rows:
        key = path.rsplit('/', 1)[-1]
        if key == 'faction':
            found.append({'every': 7})
        if not found:
            continue
        if key in ('fromTown', 'toTown') and str(value).startswith('WorldObject_'):
            found[-1]['from' if key == 'fromTown' else 'to'] = int(str(value)[len('WorldObject_'):])
        elif key in ('everyDays', 'due', 'ended'):
            found[-1]['every' if key == 'everyDays' else key] = int(value)
    return [route for route in found if 'from' in route and 'to' in route and 'due' in route and route.get('ended', -1) < 0]


def arrivals(found, keys, game, first, periods):
    """Each route's arrivals through the whole history, as if it had always run: [{period, from, to, count}]."""
    events = {}
    for route in found:
        if route['from'] not in keys or route['to'] not in keys:
            continue
        step = max(1, route['every']) * TICKS_PER_DAY
        tick = min(route['due'], game['ticksGame'])
        while tick >= 0:
            period = (tick + game['gameStartAbsTick']) // (15 * TICKS_PER_DAY) - first
            if 0 <= period < periods:
                key = (period, keys[route['from']], keys[route['to']])
                events[key] = events.get(key, 0) + 1
            tick -= step
    return [{'period': period, 'from': a, 'to': b, 'count': count} for (period, a, b), count in sorted(events.items())]


def build_inputs(climate, lines, route_rows, save_name):
    """The history the replay runs: every town the economy counts, its growth sums a quadrum, and the save's trade routes."""
    data = climate['data']
    game, quadrums = data['game'], data['quadrums']
    saved, people = saved_sums(lines), saved_people(lines)
    towns = [place for place in data['places'] if not place['factionDef'].startswith(PLAYER_FACTION_PREFIX)]
    if saved:
        # The game's own list of who counts (a people's town, its faction standing): better than a guess from the save.
        towns = [place for place in towns if place['id'] in saved]
    # The quadrum in progress has not been closed in the game, so the replay does not close it either.
    periods = quadrums[:-1]
    first = quadrums[0]['index'] if quadrums else 0
    keys = {place['id']: f"t{place['id']}" for place in towns}
    events = arrivals(routes(route_rows), keys, game, first, len(periods))
    compared, agree = check(towns, saved)
    notes = [
        'Harvests are the only measure a save can give for its whole past: the tile\'s real temperatures against its season\'s, a '
        'sample a day at the hour the game samples each town, each day through the rule\'s own Day, so a killing frost counts. **Not in it**: past volcanic winters and toxic fallout, pollution, '
        'wars, hits from the air, raids, changes of owner and the colony\'s own trades, none of which a save keeps a history of. '
        'A kept history (--keep, then --inputs) can be given them by hand.',
        'A town\'s people are read back from the outputs the save keeps for it, the same through the whole past; one with none counts the rules\' people for '
        'a town of unknown size.',
    ]
    if events:
        notes.append(f'{len({(e["from"], e["to"]) for e in events})} weekly trade routes the save holds are taken to have run through '
                     'the whole history.')
    if not saved:
        notes.append('This save was made without the living economy, so every other faction\'s settlement is counted and there '
                     'is nothing to check the weather against.')
    facts = [['Save', save_name], ['Towns', f'{len(towns):,}'], ['Quadrums', f'{len(periods):,} closed, since the game began'],
             ['Checked against the save', f'{agree:,} of {compared:,} towns\' own growth sums agree' if compared
              else 'nothing to compare: the save holds no growth sums for few enough days']]
    return {
        'facts': facts, 'notes': notes, 'periods': [quadrum['label'] for quadrum in periods],
        'seasons': [quadrum['index'] % 4 for quadrum in periods],
        'places': [{'key': keys[place['id']], 'name': place['name'], 'group': place['factionName'] or place['factionDef'],
                    'measures': {'realGrowth': place['real'][:len(periods)], 'ordinaryGrowth': place['season'][:len(periods)],
                                 'days': place['days'][:len(periods)],
                                 **({'people': people[place['id']]} if place['id'] in people else {}),
                                 **({'daily': place['daily'][:len(periods)]} if 'daily' in place else {})}} for place in towns],
        'arrivals': events,
        'check': {'compared': compared, 'agree': agree},
    }


def inputs(save=None):
    # Every day, so the rule's own Day runs over the whole past, frost and all (WF1).
    climate = _save(['climate', '--hour', 'own', '--days', str(CHECK_DAYS), '--daily'], save)
    lines = [row[0] for row in _rows(_save(['sql', ECONOMY_LINES, '--top', '100000'], save))]
    route_rows = _rows(_save(['sql', ROUTE_VALUES, '--top', '100000'], save))
    found = build_inputs(climate, lines, route_rows, climate['data'].get('save', save or ''))
    people = {place['key']: place['measures']['people'] for place in found['places'] if 'people' in place['measures']}
    industry, notes = industry_inputs(save, [int(place['key'][1:]) for place in found['places']], people)
    found['notes'] += notes
    if industry:
        found['industry'] = industry
    return found


def longer(found, years):
    """A kept history made to last so many years, by running it again from its start: whole years only, so the seasons stay in step."""
    have = len(found['periods'])
    whole, want = have - have % QUADRUMS_A_YEAR, years * QUADRUMS_A_YEAR
    if whole <= 0 or want <= 0:
        raise ReplayInputsError('a history can be made longer once it holds a whole year, and only to a year or more.')

    def over(values):
        return [values[i] if i < have else values[i % whole] for i in range(want)]

    places = [{**place, 'measures': {name: over(each) if isinstance(each, list) and len(each) == have else each
                                     for name, each in place['measures'].items()}} for place in found['places']]
    # The arrivals of a period are repeated with it.
    by_period = {}
    for event in found.get('arrivals') or []:
        by_period.setdefault(event['period'], []).append(event)
    again = [{**event, 'period': i} for i in range(want) for event in by_period.get(i if i < have else i % whole, [])]
    start = [int(part) for part in re.findall(r'\d+', found['periods'][0])] or [0]
    labels = [found['periods'][i] if i < have else f"{found['periods'][i % QUADRUMS_A_YEAR].rsplit(' ', 1)[0]} {start[-1] + i // QUADRUMS_A_YEAR}"
              for i in range(want)]
    notes = list(found.get('notes') or [])
    if want > have:
        notes.append(f'**Made longer by hand**: from {labels[have]} on, its first {whole // QUADRUMS_A_YEAR} years are run again.')
    return {**found, 'periods': labels, 'seasons': over(found['seasons']), 'places': places, 'arrivals': again, 'notes': notes}


def _script(name, module):
    """Another of this folder's scripts, as a module: its readers are used, never written twice."""
    spec = importlib.util.spec_from_file_location(module, Path(__file__).resolve().parent / name)
    loaded = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(loaded)
    return loaded


def hall_kinds(table, path=None):
    """The kinds of hall towns may build (D'thorga Industry's HallKinds.xml, each with its parent's fields), as tools/EconomyReplay reads them, with the
    input table's row for each one's family; [] without the file."""
    path = path or HALL_KINDS
    if not path.is_file():
        return []
    root = ElementTree.parse(path).getroot()
    parents = {e.get('Name'): e for e in root if e.get('Name')}
    rows = {row['family']: row for row in table}
    sizes, techs = ('Village', 'Town', 'LargeTown', 'City'), ('Undefined', 'Animal', 'Neolithic', 'Medieval', 'Industrial', 'Spacer', 'Ultra', 'Archotech')
    kinds = []
    for e in root:
        if e.get('Abstract', '').lower() == 'true' or not isinstance(e.tag, str):
            continue
        parent = parents.get(e.get('ParentName'))

        def of(tag):
            found = e.find(tag)
            return found if found is not None or parent is None else parent.find(tag)

        def text(tag, default=''):
            found = of(tag)
            return default if found is None else (found.text or '').strip()

        family = text('family')
        row = rows.get(family, {})
        kinds.append({
            'key': text('defName'), 'family': family, 'leastPlace': sizes.index(text('leastPlace', 'Village')),
            'leastTech': techs.index(text('leastTech', 'Undefined')),
            'goods': [float(li.text) for li in of('goods')], 'cost': [int(li.text) for li in of('cost')],
            'work': float(text('workShare', '0')),
            'inputs': {li.findtext('family'): float(li.findtext('share')) for li in (e.find('inputs') if e.find('inputs') is not None else [])},
            'smoke': [float(li.text) for li in of('smoke')] if of('smoke') is not None else [], 'metalsShare': float(text('metalsShare', '0')),
            'needsWater': text('needsWater', 'false').lower() == 'true',
            'measuredWork': row.get('workShare', 0), 'measuredInputs': row.get('shares', {}),
        })
    return kinds


def industry_families(goods, worth):
    """The families as the rules know them, with each one's worth a kilogram as the goods report works it out."""
    return {'families': [{key: family[key] for key in ('key', 'makeShare', 'needShare', 'leastPlace', 'leastTech', 'groundYields')}
                         for family in goods.read_families()],
            'worthPerKg': worth}


def industry_inputs(save, ids, people=None):
    """World industry's part of the history (Framework 0.772.0; docs/development/world-industry.md, watch only): the goods families, each family's
    worth a kilogram from the patched Defs (goods-report.py's own reading, through tools/GoodsReport), and each town's place on the planet in tiles,
    its owner and its owner's tech level, so the runner can run the same pass the game runs after each quadrum. Answers (industry or None, notes)."""
    notes = ['**World industry** runs after each quadrum as in the game, watch only. **Not in it**: the ground (every town\'s counts as neutral, '
             'as no ground sheet is worked out here) and relations (every faction at peace, so no deal breaks for war); and '
             'every town counts as one by the water, so a shipyard may open where the game would not let it. **Town sizes** are read back '
             'from the people each town\'s own outputs speak for; one with none saved counts as a town.']
    people = people or {}
    goods = _script('goods-report.py', 'goods_report')
    war = _script('war-replay.py', 'war_replay')
    from phobos_modkit.games.rimworld import paths
    dump = Path(paths.patched_defs_path(settings_file=deploy.SETTINGS_FILE))
    worth, table, defs = {}, [], None
    if dump.is_file():
        jf = goods._patched_defs()
        defs = jf.Defs(dump)
        extra = [defs.merged(goods.FAMILY_TAG, n) for n in defs.by_type.get(goods.FAMILY_TAG, {})]
        answer = goods.run_tool(goods.World(defs, jf, goods.read_families(extra=extra)).input())
        worth, table = answer.get('worthPerKg', {}), answer.get('table', [])
    else:
        notes.append('No patched-Defs file, so no family has a worth a kilogram and no deal is settled; the towns\' goods are still summed.')
    try:
        towns = industry_towns(war, save, set(ids))
    except war.ReplayInputsError as missing:
        notes.append(f'World industry is left out: {missing}')
        return None, notes
    towns, homes = towns
    for key, town in towns.items():
        if key in people:
            town['place'] = town_place(people[key], town['tech'])
    found = {**industry_families(goods, worth), 'hallKinds': hall_kinds(table), 'towns': towns, 'homes': homes}
    if defs is not None:
        try:
            found.update(place_inputs(war, defs, save, set(towns)))
            notes.append('**Places on the world map** stand on each town\'s own land as the game\'s rules share it out now, each town held by its owner, through the '
                         'whole past; what the ground gives is near enough (Planetsmith\'s climate is not in a save). They give their towns nothing yet.')
        except war.ReplayInputsError as missing:
            notes.append(f'Places on the world map are left out: {missing}')
    return found, notes


# ---- Places on the world map (Framework 0.875.0) ----

PLACE_KIND_TAG = 'Phobos.Industry.PhobosPlaceKindDef'
PLACE_REACH = 12                  # steps from its town a place may stand (IndustryPlaceFigures.farthest)
PLACE_CATEGORY = 'Plant'


def place_kinds(path=None):
    """The kinds of place a town may open (D'thorga Industry's PlaceKinds.xml), as tools/EconomyReplay reads them; [] without the file."""
    path = path or PLACE_KINDS
    if not path.is_file():
        return []
    kinds = []
    for e in ElementTree.parse(path).getroot().iter(PLACE_KIND_TAG):
        if e.get('Abstract', '').lower() == 'true' or (e.findtext('abandoned') or '').strip().lower() == 'true':
            continue
        least, _, most = (e.findtext('years') or '0~0').partition('~')
        base = next((b for b in ElementTree.parse(path).getroot().iter(PLACE_KIND_TAG) if b.get('Name') == e.get('ParentName')), None)
        moves = e.findtext('movesMost') or (base.findtext('movesMost') if base is not None else None) or '0.08'
        kinds.append({
            'key': e.findtext('defName'), 'movesMost': float(moves), 'leastYears': float(least), 'mostYears': float(most or least),
            'smoke': float(e.findtext('smoke') or 0),
            'wants': [{'family': li.findtext('family'),
                       'yields': {y.findtext('yield'): float(y.findtext('counts') or 1) for y in li.findall('yields/li')}} for li in e.findall('works/li')],
        })
    return kinds


def ground_features(path=None):
    """What each tile feature gives and how much it raises digging, from D'thorga Framework's ground sheet: {name: {digging, gives}}."""
    path = path or GROUND_SHEET
    return {li.findtext('defName'): {'digging': float(li.findtext('digging') or 1),
                                     'gives': [{'yield': g.findtext('yield'), 'share': float(g.findtext('share') or 1)} for g in li.findall('gives/li')]}
            for li in ElementTree.parse(path).getroot().findall('.//features/li')}


def biome_plants(biome, plants):
    """(how thick a biome's trees stand, how thick its other plants that animals eat), as the game sums them (BiomeDef.TreeDensity) and as D'thorga Industry's
    PlaceGround does: plants is {name: (is a tree, is grazed, {biome: how common})}."""
    name, density = (biome.findtext('defName') or '').strip(), float(biome.findtext('plantDensity') or 0)
    common = {}
    for li in biome.find('wildPlants') if biome.find('wildPlants') is not None else []:
        plant, share = (li.findtext('plant'), li.findtext('commonality')) if li.tag == 'li' else (li.tag, li.text)
        if plant in plants:
            common[plant] = float(share or 0)
    for plant, (_, _, wild) in plants.items():
        if name in wild:
            common[plant] = (common[plant] + wild[name]) / 2 if plant in common else wild[name]
    everything = sum(common.values())
    if everything <= 0:
        return 0.0, 0.0
    trees = sum(share for plant, share in common.items() if plants[plant][0])
    grazed = sum(share for plant, share in common.items() if share > 0 and plants[plant][1])
    return round(trees / everything * density, 5), round(grazed / everything * density, 5)


def _plants(defs):
    """Every plant of the patched Defs: {name: (is a tree, is grazed, {biome: how common})}."""
    found = {}
    for name in defs.by_type['ThingDef']:
        thing = defs.merged('ThingDef', name)
        plant = thing.find('plant') if thing is not None else None
        if plant is None or (thing.findtext('category') or '').strip() != PLACE_CATEGORY:
            continue
        wild = {}
        for li in plant.find('wildBiomes') if plant.find('wildBiomes') is not None else []:
            biome, share = (li.findtext('biome'), li.findtext('commonality')) if li.tag == 'li' else (li.tag, li.text)
            wild[(biome or '').strip()] = float(share or 0)
        food = {word.strip() for word in (thing.findtext('ingestible/foodType') or '').split(',')}
        tree = (plant.findtext('treeCategory') or 'None').strip() != 'None'
        found[name] = (tree, bool(food & {'Plant', 'VegetarianRoughAnimal', 'OmnivoreRoughAnimal'}), wild)
    return found


def steps_from(shape, start, most):
    """{tile: steps} within so many steps of a tile, over any ground."""
    found, edge = {start: 0}, [start]
    for step in range(1, most + 1):
        following = []
        for tile in edge:
            for beside in shape.around(tile):
                if beside not in found:
                    found[beside] = step
                    following.append(beside)
        edge = following
    return found


def place_inputs(war, defs, save, keys):
    """Each town's own land within reach, and what a place needs to know of it: worked out by the war replay's runner (TerritoryRule), every town held by its
    owner. keys are the towns the replay counts."""
    from phobos_modkit.games.rimworld import atlas, climate, planet
    world, _, layers, biomes, _ = war.world_part(save)
    owner = war.town_land(world)
    shape, elevation, hills, biome = layers['shape'], layers['elevation'], layers['hills'], layers['biome']
    raw = {}
    wanted = ('tileTemperature', 'tileRainfall', 'tileSwampiness', 'tileRiverOrigins', 'tileRiverAdjacency', 'tileMutatorTiles', 'tileMutatorDefs')
    codes = {'tileSwampiness': 'B', 'tileRiverAdjacency': 'B', 'tileRiverOrigins': 'i', 'tileMutatorTiles': 'i'}
    names = ', '.join(f"'{name}', '{name}Deflate'" for name in wanted)
    for element, data in war._sql(f'SELECT element, data FROM planet_grid WHERE element IN ({names}) ORDER BY id', save):
        name = element.removesuffix('Deflate')
        raw.setdefault(name, planet.decode(data, element.endswith('Deflate'), codes.get(name, 'H')))
    if any(name not in raw for name in wanted[:3]):
        raise war.ReplayInputsError("this save holds no temperature, rainfall or swampiness layer for its planet's surface.")
    rivers = set()
    for origin, position in zip(raw.get('tileRiverOrigins', ()), raw.get('tileRiverAdjacency', ())):
        around = shape.around(origin)
        rivers.add(origin)
        if position < len(around):
            rivers.add(around[position])
    by_hash = atlas.short_hashes(list(defs.by_type['TileMutatorDef']))
    listed = ground_features()
    feature_names = sorted(listed)
    features = {}
    for tile, value in zip(raw.get('tileMutatorTiles', ()), raw.get('tileMutatorDefs', ())):
        name = by_hash.get(value)
        if name in listed:
            features.setdefault(tile, []).append(feature_names.index(name))
    plants = _plants(defs)
    order = sorted(biomes)
    at = {value: i for i, value in enumerate(order)}
    elements = {value: defs.merged('BiomeDef', biomes[value][0]) if biomes[value][0] in defs.by_type['BiomeDef'] else None for value in order}
    grown = [biome_plants(elements[value], plants) if elements[value] is not None else (0.0, 0.0) for value in order]
    taken = {int(str(tile).partition(',')[0]) for (tile,) in war._sql('SELECT tile FROM world_object_view', save) if str(tile or '').partition(',')[0].isdigit()
             and (str(tile).partition(',')[2] or '0') == '0'}
    land = {}
    for town in world['towns']:
        key = f"t{town['id']}"
        if key not in keys:
            continue
        tiles = []
        for tile, steps in sorted(steps_from(shape, town['tile'], PLACE_REACH).items()):
            if owner[tile] != town['id'] or elevation[tile] <= war.ELEVATION_OFFSET or hills[tile] >= 5 or biomes[biome[tile]][2]:
                continue
            average = raw['tileTemperature'][tile] / 10 - climate.TEMPERATURE_OFFSET
            tiles.append([tile, steps, int(tile in taken), hills[tile], int(tile in rivers), at[biome[tile]], round(average, 1),
                          round(average + climate.swing(abs(shape.ys[tile])), 1), raw['tileRainfall'][tile], round(raw['tileSwampiness'][tile] / 255, 3),
                          elevation[tile] - war.ELEVATION_OFFSET, features.get(tile, [])])
        land[key] = tiles
    return {'placeKinds': place_kinds(), 'groundFeatures': listed, 'featureNames': feature_names, 'placeBiomes': grown, 'townLand': land}


def industry_towns(war, save, ids):
    """({key: {centre, faction, place, tech}}, [centre]) for the towns the replay counts, and the player's homes (slice 2, pieces 4 and 5: which
    deals lie near home): the centre in tiles, as the game's GetTileCenter over its average tile size, from the save's planet grid (war-replay.py's
    reading)."""
    from phobos_modkit import cache
    from phobos_modkit.games.rimworld import planet
    layers = war._sql("SELECT element, data FROM planet_grid WHERE element IN ('tileElevation', 'tileElevationDeflate') ORDER BY id", save)
    elevation = next((planet.decode(data, element.endswith('Deflate'), 'H') for element, data in layers), None)
    if elevation is None:
        raise war.ReplayInputsError("this save holds no elevation layer for its planet's surface, so its towns cannot be placed.")
    subdivisions = planet.subdivisions_for(len(elevation))
    if subdivisions is None:
        raise war.ReplayInputsError(f'this world has {len(elevation):,} surface tiles, which is not a whole planet.')
    shape = planet.load_shape(cache.folder(planet.CACHE_FOLDER, settings_file=deploy.SETTINGS_FILE), subdivisions)
    size = shape.tile_size()
    source, connections, _ = war._def_source()
    try:
        factions = war._sql('SELECT load_id, def FROM faction', save)
        tech = {f'Faction_{int(war._number(load_id))}': war.faction_figures(source, def_name)['tech'] for load_id, def_name in factions}
        players = {f'Faction_{int(war._number(load_id))}' for load_id, def_name in factions if str(def_name or '').startswith('Player')}
    finally:
        for connection in connections:
            connection.close()
    towns, homes = {}, []
    for object_id, ref, tile in war._sql("SELECT object_id, faction, tile FROM world_object_view WHERE class = 'Settlement' "
                                         "AND faction LIKE 'Faction_%' ORDER BY object_id", save):
        number, _, on_layer = str(tile or '').partition(',')
        town = int(war._number(object_id))
        if not number.isdigit() or (on_layer or '0') != '0':
            continue
        centre = [round(v / size, 5) for v in shape.centre(int(number))]
        if ref in players:
            homes.append(centre)
        if town in ids:
            towns[f't{town}'] = {'centre': centre, 'faction': ref, 'place': 1, 'tech': tech.get(ref, 4)}
    return towns, homes


# The owner's own figures (WI3, 10 Dec 2026): a patch of the rules Def's economy block, laid over the installed Radio by deploy.py from
# the git-ignored own/ folder at each install, so it outlives every update and never ships. Kept from D'thorga Companion's what-if page
# through the kit's `replay own`; this answers the file and writes nothing.
OWN_MOD = 'PhobosRadioFramework'
OWN_PATH = f'{deploy.OWN}/{OWN_MOD}/Common/Patches/OwnEconomyFigures.xml'
OWN_ECONOMY = 'Defs/Phobos.Radio.RadioRulesDef[defName="PhobosRadio_Rules"]/economy'
FIGURE_NAME = re.compile(r'^[A-Za-z][A-Za-z0-9]*$')


def own_figures(text):
    """{name: value} from an own figures file as own_text writes it; {} for none."""
    if not text.strip():
        return {}
    found = {}
    for value in ElementTree.fromstring(text).iter('value'):
        for figure in value:
            try:
                found[figure.tag] = float(figure.text)
            except (TypeError, ValueError):
                continue
    return found


def _number(value):
    return f'{value:g}'


def own_text(figures):
    """The patch: each figure replaced where the Def has it, added where only the code has a default."""
    lines = ['<?xml version="1.0" encoding="utf-8"?>',
             '<!-- The owner\'s own living-economy figures, kept from D\'thorga Companion\'s what-if page (phobos-modkit replay own).',
             '     Laid over the installed Radio by scripts/deploy.py from own/; never shipped. Remove a figure there to give it back. -->',
             '<Patch>']
    for name, value in sorted(figures.items()):
        lines += ['  <Operation Class="PatchOperationConditional">',
                  f'    <xpath>{OWN_ECONOMY}/{name}</xpath>',
                  '    <match Class="PatchOperationReplace">',
                  f'      <xpath>{OWN_ECONOMY}/{name}</xpath>',
                  f'      <value><{name}>{_number(value)}</{name}></value>',
                  '    </match>',
                  '    <nomatch Class="PatchOperationAdd">',
                  f'      <xpath>{OWN_ECONOMY}</xpath>',
                  f'      <value><{name}>{_number(value)}</{name}></value>',
                  '    </nomatch>',
                  '  </Operation>']
    return '\n'.join(lines + ['</Patch>', ''])


def own(asked, root=ROOT):
    """What `replay own` asks: the file with these changes, as {path, figures, text}."""
    path = Path(root) / OWN_PATH
    figures = own_figures(path.read_text(encoding='utf-8')) if path.is_file() else {}
    for name, value in (asked.get('figures') or {}).items():
        if not FIGURE_NAME.match(str(name)):
            raise ReplayInputsError(f'{name!r} is not a figure name.')
        figures[str(name)] = float(value)
    for name in asked.get('remove') or []:
        figures.pop(str(name), None)
    return {'path': OWN_PATH, 'figures': figures, 'text': own_text(figures)}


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
    if argv[:1] == ['own']:
        try:
            out.write(json.dumps(own(json.loads(sys.stdin.read() or '{}'))) + '\n')
        except (ReplayInputsError, ValueError, ElementTree.ParseError) as problem:
            print(problem, file=sys.stderr)
            return 1
        return 0
    if argv[:1] == ['longer']:
        try:
            out.write(json.dumps(longer(json.loads(sys.stdin.read() or '{}'), int(argv[1]))) + '\n')
        except (ReplayInputsError, ValueError, KeyError, IndexError) as problem:
            print(f'longer YEARS < HISTORY: {problem}', file=sys.stderr)
            return 1
        return 0
    if argv[:1] == ['inputs']:
        save = argv[argv.index('--save') + 1] if '--save' in argv and argv.index('--save') + 1 < len(argv) else None
        try:
            out.write(json.dumps(inputs(save)) + '\n')
        except ReplayInputsError as problem:
            print(problem, file=sys.stderr)
            return 1
        return 0
    from phobos_modkit.replay import main as replay
    words = []
    while argv:
        word = argv.pop(0)
        if word == '--save' and argv:
            words += ['--pass', '--save ' + json.dumps(argv.pop(0))]
        else:
            words.append(word)
    return replay(['run', REPLAY, '--root', str(ROOT), *words], out=out)


if __name__ == '__main__':
    sys.exit(main())
