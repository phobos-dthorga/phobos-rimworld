"""Fight a save's World War again from its start, with fronts by distance and with fronts by land (docs/development/territories.md, TE17).

The save keeps where the war began (each bloc's members and starting towns, and the tick it began) and where it stands now (who holds which
town), but not the quadrums between: RimPacts fought most of it, and the losses it carried over all bear one tick. So the replay does not
retell the past; it fights the same war again, from the same start, for as many quadrums as it has lasted, through the real rules: each
quadrum the land is worked out (TerritoryRule), the fronts weighed (WorldWarRule.Fronts) and the falls made, sieges counted, and the war's
end judged. Run it with fronts by distance (byLand=0, as the game does now) and by land (byLand=1, TE17), and set both beside where the war
really stands.

    python scripts/war-replay.py                                 the newest save, fronts by land
    python scripts/war-replay.py --set byLand=0                  fronts by distance, as now
    python scripts/war-replay.py --sweep frontWildSteps=3,6,9    one line of results a value
    python scripts/war-replay.py totals                          fronts by distance and by land side by side, with the war as it stands
    python scripts/war-replay.py totals --set frontWildSteps=4   the same, with a changed figure in the land run
    python scripts/war-replay.py tension                         each pair's border part now: facing towns against shared edges
    python scripts/war-replay.py land                            where the land nobody holds lies: gaps inside a faction, between two, wild
    python scripts/war-replay.py land --set joinSteps=30         the same with a changed territory figure
    python scripts/war-replay.py inputs --save PG1               only print the history, as JSON

A thin caller for phobos-modkit's `replay` command (the pinned submodule; its guide is docs/replay.md there), which joins this script's
`inputs` with tools/WarReplay, the program that compiles the real rules from src/PhobosFramework/Rules. The rules are never written a second
time here. What this script adds is this repository's own: the world's tiles, towns and factions from the save, the biomes' and factions'
figures from the installed Defs, and the town kinds from our own Defs.
"""
import argparse
import base64
import io
import json
import os
from array import array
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
REPLAY = 'world-war'
RUNNER = ['dotnet', str(ROOT / 'tools' / 'WarReplay' / 'bin' / 'net10.0' / 'WarReplay.dll')]
BUILD = ['dotnet', 'build', str(ROOT / 'tools' / 'WarReplay' / 'WarReplay.csproj'), '--nologo', '-v', 'q']
TOWN_KINDS = ROOT / 'mods' / 'PhobosFramework' / 'Mods' / 'World' / 'Common' / 'Defs' / 'Phobos' / 'TownKinds.xml'
TERRITORY = ROOT / 'mods' / 'PhobosFramework' / 'Mods' / 'World' / 'Common' / 'Defs' / 'Phobos' / 'Framework' / 'Territory.xml'
PLAYER_FACTION_PREFIX = 'Player'
ELEVATION_OFFSET = 8192          # a saved tile elevation is metres + 8192 (phobos-modkit's atlas)
TICKS_PER_QUADRUM = 900000
QUADRUMS = ('Aprimay', 'Jugust', 'Septober', 'Decembary')
# The game's TechLevel, as a number (RimWorld 1.7).
TECH_LEVELS = {'Undefined': 0, 'Animal': 1, 'Neolithic': 2, 'Medieval': 3, 'Industrial': 4, 'Spacer': 5, 'Ultra': 6, 'Archotech': 7}
SIZES = {'Village': 0, 'Town': 1, 'LargeTown': 2, 'City': 3}
OUTPOST = re.compile(r'Outpost')  # Vanilla Outposts Expanded's outposts and ours, all Outposts.Outpost (Territory.Seeds)
FACTION_DEPTH = 6                # parents walked up for a faction's own figures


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


def stable_hash(text):
    """The world's seed from its seed string, as the game takes it (WorldInfo.Seed, GenText.StableStringHash): a 32-bit signed sum."""
    value = 23
    for character in text:
        value = (value * 31 + ord(character)) & 0xFFFFFFFF
    return value - (1 << 32) if value >= 1 << 31 else value


def period_names(begun_abs, now_abs, first_year):
    """The quadrums from the one a war began in to the last closed, each named as the game names it, and the first quadrum's number."""
    first, last = int(begun_abs // TICKS_PER_QUADRUM), int(now_abs // TICKS_PER_QUADRUM)
    return [f'{QUADRUMS[q % 4]} {first_year + q // 4}' for q in range(first, last)], first


def town_kinds(path=TOWN_KINDS):
    """Our town kinds as TownKindRule weighs them: size, people, tech range, commonality. Plans are left out (see the notes)."""
    kinds = []
    for element in ElementTree.parse(path).getroot():
        if not element.tag.endswith('PhobosTownKindDef') or element.get('Abstract') == 'True':
            continue
        kinds.append({
            'name': element.findtext('defName'),
            'size': SIZES.get((element.findtext('size') or 'Village').strip(), 0),
            'people': int(element.findtext('people') or 100),
            'minTech': TECH_LEVELS.get((element.findtext('minTechLevel') or 'Undefined').strip(), 0),
            'maxTech': TECH_LEVELS.get((element.findtext('maxTechLevel') or 'Archotech').strip(), 7),
            'commonality': float(element.findtext('commonality') or 0),
        })
    return kinds


def territory_figures(path=TERRITORY):
    """The territory figures as our Def writes them (PhobosTerritoryRulesDef's figures), which the game reads over the code's own."""
    found = ElementTree.parse(path).getroot().find('.//figures')
    figures = {}
    for element in found if found is not None else []:
        text = (element.text or '').strip()
        # A switch (TE19's encloseGround) is read as 1 or 0, as the runner takes every figure as a number.
        if text.lower() in ('true', 'false'):
            figures[element.tag] = 1.0 if text.lower() == 'true' else 0.0
            continue
        try:
            figures[element.tag] = float(text)
        except ValueError:
            continue
    return figures


def _def_source():
    """The installed mods' Defs, patched where the patched file has them: (DefSource, connections to close, notes)."""
    from phobos_modkit.games.rimworld import save_cli
    args = argparse.Namespace(no_defs=False, cache=None, game=None, workshop=None, config=None, patched_defs=None)
    return save_cli._def_source(args, os.environ, deploy.SETTINGS_FILE)


def faction_figures(source, def_name):
    """A faction Def's tech level, whether it is a permanent enemy, has people, or is hidden, from its own XML or a parent's."""
    from phobos_modkit.games.rimworld import def_lookup
    element = source.get('FactionDef', def_name) if source.available else None
    tech = def_lookup.text(element, 'techLevel') if element is not None else None
    return {
        'tech': TECH_LEVELS.get(tech or 'Undefined', 0),
        'permanentEnemy': (def_lookup.text(element, 'permanentEnemy') or '').lower() == 'true',
        'humanlike': (def_lookup.text(element, 'humanlikeFaction') or 'true').lower() != 'false',
        'hidden': (def_lookup.text(element, 'hidden') or '').lower() == 'true',
        'known': element is not None,
    }


def biome_table(source, hashes_in_use):
    """{short hash: (name, movement difficulty, impassable)} for the biomes the world uses."""
    from phobos_modkit.games.rimworld import atlas, def_lookup
    names = atlas.Names(source.written).names('BiomeDef') if source.written is not None else []
    by_hash = atlas.short_hashes(names)
    table = {}
    for value in hashes_in_use:
        name = by_hash.get(value)
        element = source.get('BiomeDef', name) if name else None
        table[value] = (name or f'unknown {value}', def_lookup.number(element, 'movementDifficulty', 1.0),
                        (def_lookup.text(element, 'impassable') or '').lower() == 'true')
    return table


def _component(save, cls):
    """[(path, value)] of a component's saved values, in save order."""
    envelope = _save(['components', '--class', cls, '--top', '1000000'], save)
    return [(row[2], row[3]) for row in _rows(envelope)]


def world_war(save):
    """The World War as saved: each bloc's name, leader, members and starting towns, when it began, and who occupies which town now."""
    values = _component(save, '*PhobosWars')
    war = {'first': {'members': [], 'startingTowns': []}, 'second': {'members': [], 'startingTowns': []}, 'occupiers': {}}
    keys, holders = [], []
    for path, value in values:
        value = str(value).strip()
        parts = path.split('/')
        if parts[0] != 'PhobosWars_WorldWar':
            if path == 'PhobosWars_CarriedFromRimPacts':
                war['carried'] = value == 'True'
            continue
        if len(parts) >= 3 and parts[1] in ('first', 'second'):
            bloc = war[parts[1]]
            if parts[2] in ('members', 'startingTowns'):
                bloc[parts[2]].append(int(value) if parts[2] == 'startingTowns' else value)
            else:
                bloc[parts[2]] = value
        elif parts[1:3] == ['occupiers', 'keys']:
            keys.append(int(value))
        elif parts[1:3] == ['occupiers', 'values']:
            holders.append(value)
        elif len(parts) == 2:
            war[parts[1]] = value
    war['occupiers'] = {str(town): holder for town, holder in zip(keys, holders)}
    if not war['first']['members'] or not war['second']['members'] or 'begun' not in war:
        raise ReplayInputsError('This save holds no World War of ours with two blocs, so there is no war to fight again.')
    return war


def _packed(values, code):
    return base64.b64encode(array(code, values).tobytes()).decode('ascii')


def world_part(save=None):
    """The world the replays share, war or no war: (what the runner reads of it, the game's clock, its layers and shape, the biomes by hash, what the
    installed Defs' reader said). scripts/economy-replay.py asks for it too, for the land each town holds."""
    from phobos_modkit import cache
    from phobos_modkit.games.rimworld import planet
    game = _sql('SELECT ticks_game, game_start_abs_tick, world_seed, starting_year FROM game', save)
    if not game:
        raise ReplayInputsError('This save holds no game clock.')
    clock, seed_text = (_number(game[0][0]), _number(game[0][1]), int(_number(game[0][3] or 5500))), str(game[0][2])
    layers = _sql("SELECT element, data FROM planet_grid WHERE element IN ('tileElevation', 'tileElevationDeflate', 'tileBiome', "
                  "'tileBiomeDeflate', 'tileHilliness', 'tileHillinessDeflate') ORDER BY id", save)

    def layer(name, code):
        for element, data in layers:
            if element in (name, name + 'Deflate'):
                return planet.decode(data, element.endswith('Deflate'), code)
        return None

    elevation, biome, hills = layer('tileElevation', 'H'), layer('tileBiome', 'H'), layer('tileHilliness', 'B')
    if elevation is None or biome is None or hills is None:
        raise ReplayInputsError("This save holds no elevation, biome or hills layer for its planet's surface.")
    count = len(elevation)
    subdivisions = planet.subdivisions_for(count)
    if subdivisions is None:
        raise ReplayInputsError(f'This world has {count:,} surface tiles, which is not a whole planet: its tiles cannot be placed.')
    shape = planet.load_shape(cache.folder(planet.CACHE_FOLDER, settings_file=deploy.SETTINGS_FILE), subdivisions)
    source, connections, def_notes = _def_source()
    try:
        biomes = biome_table(source, sorted(set(biome)))
        factions = {}
        for load_id, def_name, name in _sql('SELECT load_id, def, name FROM faction', save):
            ref = f'Faction_{int(_number(load_id))}'
            factions[ref] = {'id': int(_number(load_id)), 'def': def_name, 'name': name or def_name,
                             'player': str(def_name or '').startswith(PLAYER_FACTION_PREFIX), **faction_figures(source, def_name)}
    finally:
        for connection in connections:
            connection.close()
    biome_order = sorted(biomes)
    biome_at = {value: i for i, value in enumerate(biome_order)}
    towns, homes = [], []
    for object_id, name, cls, ref, tile in _sql(
            "SELECT object_id, name, class, faction, tile FROM world_object_view WHERE faction LIKE 'Faction_%' ORDER BY object_id", save):
        number, _, on_layer = str(tile or '').partition(',')
        if not number.isdigit() or (on_layer or '0') != '0' or ref not in factions:
            continue
        faction = factions[ref]
        place = {'id': int(_number(object_id)), 'name': name or cls, 'tile': int(number), 'owner': ref,
                 'centre': [round(v, 7) for v in shape.centre(int(number))]}
        if cls == 'Settlement' and not faction['hidden']:
            (homes if faction['player'] else towns).append(place)
        elif faction['player'] and OUTPOST.search(str(cls)):
            homes.append(place)
    found = {
        'tiles': {
            'count': count,
            'offsets': _packed(shape.start, 'i'), 'neighbours': _packed(shape.neighbours, 'i'),
            'water': base64.b64encode(bytes(1 if e - ELEVATION_OFFSET <= 0 else 0 for e in elevation)).decode('ascii'),
            'hills': base64.b64encode(bytes(hills)).decode('ascii'),
            'biome': _packed([biome_at[b] for b in biome], 'H'),
        },
        'biomes': [{'name': biomes[b][0], 'difficulty': biomes[b][1], 'impassable': biomes[b][2]} for b in biome_order],
        'tileSize': shape.tile_size(), 'worldSeed': stable_hash(seed_text),
        'kinds': town_kinds(), 'territoryFigures': territory_figures(),
        'factions': factions, 'towns': towns, 'homes': homes,
    }
    return found, clock, {'shape': shape, 'elevation': elevation, 'biome': biome, 'hills': hills}, biomes, def_notes


def town_land(world):
    """The number of the town, home or outpost whose land each surface tile is now, -1 for none: worked out by the game's own rules (TerritoryRule),
    each town held by its owner."""
    answer = _run_runner({'figures': {}, 'inputs': {**world, 'mode': 'townLand', 'periods': []}})
    land = array('i')
    land.frombytes(base64.b64decode(answer['townLand']))
    return land


def build_inputs(save=None):
    war = world_war(save)
    world, (ticks_game, start_tick, first_year), _, _, def_notes = world_part(save)
    factions, towns, count = world['factions'], world['towns'], world['tiles']['count']
    begun = _number(war['begun'])
    periods, first_quadrum = period_names(start_tick + begun, start_tick + ticks_game, first_year)
    sides = {ref: 1 for ref in war['first']['members']} | {ref: 2 for ref in war['second']['members']}
    on_side = [town for town in towns if town['owner'] in sides]
    unknown = sorted({factions[t['owner']]['def'] for t in towns if not factions[t['owner']]['known']})
    notes = [
        '**The war is fought again from its start, not retold**: the save keeps each bloc\'s starting towns and where the war stands now, '
        'but not the quadrums between (RimPacts fought most of it, and the losses it carried over all bear one tick). Both runs start from '
        'every town held by its owner and fight the same number of quadrums, so set them against each other first, and against the war as '
        'it stands only as a rough guide.',
        '**Not in it**: towns founded or razed since the war began (the replay knows only today\'s), the economy\'s booms and hard times '
        '(every town is neither), winter (no attack is weakened by it), client states\' own head counts, other mods\' town plans and the '
        'land\'s lean on town sizes (each town\'s kind is drawn by TownKindRule from its own number, as the game draws one with neither), '
        'and the colony, whose homes hold land but are never fronts.',
    ]
    if unknown:
        notes.append(f'{len(unknown)} faction Defs could not be read from the installed mods ({", ".join(unknown[:5])}): their towns count as '
                     'tech level 0 and as a people.')
    notes.extend(def_notes)
    real_occupied = sum(1 for town in on_side if war['occupiers'].get(str(town['id'])) not in (None, town['owner']))
    facts = [['Save', save or 'the newest'], ['World War', f"{war['first'].get('name', 'first bloc')} against {war['second'].get('name', 'second bloc')}"],
             ['Begun', periods[0] if periods else 'this quadrum'], ['Quadrums fought', f'{len(periods)}'],
             ['Towns of its two blocs', f'{len(on_side):,} of {len(towns):,}'], ['Held by the enemy now, really', f'{real_occupied:,}'],
             ['Surface tiles', f'{count:,}']]
    return {
        'facts': facts, 'notes': notes, 'periods': periods,
        'places': [{'key': str(town['id']), 'name': town['name'], 'group': factions[town['owner']]['name'], 'measures': {}} for town in on_side],
        **world,
        'factions': {ref: {k: f[k] for k in ('id', 'name', 'tech', 'permanentEnemy', 'humanlike', 'player')} for ref, f in factions.items()},
        'war': {'first': war['first'], 'second': war['second'], 'occupiers': war['occupiers'], 'realOccupied': real_occupied},
        'firstQuadrum': first_quadrum,
    }


SERIES = ('towns on fronts', 'falls', 'held by the enemy', 'pairs facing')


def _result(envelope):
    """The runner's answer from a `replay run --json` envelope."""
    return (envelope.get('data') or envelope)['result']


def totals(result):
    """The whole's series summed over its periods, the last quadrum's hold, and how the war ended."""
    series = (result.get('whole') or {}).get('series') or {}
    found = {name: sum(value for value in series.get(name, []) if value is not None) for name in SERIES}
    held = [value for value in series.get('held by the enemy', []) if value is not None]
    found['held by the enemy'] = held[-1] if held else 0
    fronts = [value for value in series.get('towns on fronts', []) if value is not None]
    found['towns on fronts'] = round(sum(fronts) / len(fronts), 1) if fronts else 0
    found['outcome'] = (result.get('outcome') or {}).get('words', 'goes on')
    return found


ROWS = (('towns on fronts', 'Towns on a front, a quadrum on average'), ('falls', 'Towns changing hands, all told'),
        ('held by the enemy', 'Held by the enemy at the end'),
        ('outcome', 'How the war ended'))


def totals_text(by_distance, by_land, real, figures):
    """The two runs side by side, with the war as it really stands."""
    changed = ', '.join(f'{k} = {v:g}' for k, v in figures.items() if k != 'byLand')
    lines = ['| Over the war | Fronts by distance (now) | Fronts by land' + (f' ({changed})' if changed else '') + ' | The war as it stands |',
             '| --- | --- | --- | --- |']
    for key, label in ROWS:
        a, b = by_distance[key], by_land[key]
        stands = f'{real:,}' if key == 'held by the enemy' else ''
        lines.append(f'| {label} | {a if isinstance(a, str) else f"{a:,}"} | {b if isinstance(b, str) else f"{b:,}"} | {stands} |')
    return '\n'.join(lines)


def tension_text(answer, top=30):
    """Each pair's border part now: by facing towns (now) and by shared edges (TE17)."""
    pairs = answer.get('pairs') or []
    lines = [f"{len(pairs)} pairs of factions meet by either rule. Border part out of {answer.get('borderWeight', 0.3):g}: "
             f"facing towns full at {answer.get('borderFull', 12)}, shared edges full at {answer.get('borderEdgesFull', 60)}.", '',
             '| Pair | Facing towns | Border part now | Shared edges | Border part by land | Change |', '| --- | --- | --- | --- | --- | --- |']
    for pair in pairs[:top]:
        lines.append(f"| {pair['a']} and {pair['b']} | {pair['facing']} | {pair['old']:.3f} | {pair['edges']} | {pair['new']:.3f} | "
                     f"{pair['new'] - pair['old']:+.3f} |")
    if len(pairs) > top:
        lines.append(f'| {len(pairs) - top} more | | | | | |')
    meet_old, meet_new = sum(1 for p in pairs if p['facing'] > 0), sum(1 for p in pairs if p['edges'] > 0)
    lines += ['', f'Pairs meeting: {meet_old} by facing towns, {meet_new} by land. '
              f"Their border parts sum to {sum(p['old'] for p in pairs):.2f} now and {sum(p['new'] for p in pairs):.2f} by land."]
    land = answer.get('land')
    if land:
        filled = land['held'] - land['unfilled']
        lines += ['', f"Land held: {land['held']:,} of {land['tiles']:,} land tiles; {filled:,} of them filled between a faction's own pieces "
                  f"(towns joined within {land.get('joinSteps', 0):g} steps, closeSteps {land['closeSteps']}, pockets up to {land['gapMost']} tiles), "
                  f"{land['unfilled']:,} without."]
        if 'pieces' in land:
            lines.append(f"Separate pieces of land: {land['pieces']:,}, against {land['piecesUnfilled']:,} with no filling.")
    beneath = answer.get('beneath')
    if beneath:
        homes = beneath.get('homes') or []
        on = [h['on'] for h in homes if h.get('on')]
        lines += ['', f"Worker time for one working-out (this PC, one thread): the spread {beneath['spreadMs']:,.1f} ms, the facing "
                  f"{beneath['facingMs']:,.1f} ms, the spread without the colony's homes {beneath['beneathMs']:,.1f} ms "
                  f"({beneath['colonyTiles']:,} tiles of the colony's own land read back).",
                  f"The colony's homes on another's land: {len(on)} of {len(homes)}" + (f" ({', '.join(sorted(set(on)))})." if on else ".")]
    return '\n'.join(lines)


def land_text(answer, top=15):
    """Where the land nobody holds lies (card wi4-land, 18 Dec 2026): gaps within one faction's land, between two factions', fringe and deep wild."""
    u = answer.get('unheld')
    if not u:
        return 'The replay gave no unheld-land figures.'
    tiles, held = u['landTiles'], u['held']

    def share(n):
        return f'{n:,} ({100 * n / tiles:.1f}%)'

    lines = [f"Land tiles: {tiles:,}; held {share(held)}; nobody's {share(u['unheld'])}. Impassable ground, never land of anyone's: "
             f"{u['impassableTiles']:,} tiles more.", '',
             "Nobody's land in a gap between two separate pieces of held land, by the gap's width (tiles across, counted in steps over nobody's "
             "land, never across water, impassable ground or another's land); each row includes the narrower ones:", '',
             "| Gap up to | Inside one faction's land | Between two factions' | of which a sworn enemy's (pirates and the like) on one side | "
             "Held if all were filled |", '| --- | --- | --- | --- | --- |']
    for row in u['widths']:
        lines.append(f"| {row['width']} | {row['withinOne']:,} | {row['betweenTwo']:,} | {row['betweenSworn']:,} | "
                     f"{share(held + row['withinOne'] + row['betweenTwo'])} |")
    widest = u['widths'][-1]['width'] if u['widths'] else 0
    lines += ['', f"Beyond a {widest}-tile gap: {u['fringe']:,} tiles within {u['fringeSteps']} steps of one piece only (its fringe), "
              f"{u['deep']:,} deeper in the wild, and {u['noTown']:,} on ground no held land reaches (islands, cut-off valleys)."]
    outer = u.get('outer')
    if outer:
        # TE18's measure: the outer wild as it lay before the sharing of gaps, and how much of it is still nobody's. The figures above are
        # measured from the land as it is now, whose edges stand nearer the wild, so they alone cannot say whether the wild was kept.
        lines += ['', f"Before the sharing of gaps (up to {outer['fillWidth']} tiles across), held {share(outer['heldBefore'])}: of its fringe, "
                  f"{outer['fringeKept']:,} of {outer['fringeBefore']:,} tiles are still nobody's, and of its deep wild {outer['deepKept']:,} "
                  f"of {outer['deepBefore']:,}."]
    lines += enclosed_lines(answer.get('enclosed'), top)
    bands = (answer.get('neighbours') or {}).get('bands') or []
    if bands:
        lines += ['', 'Pairs of towns standing near each other, and whether their land meets (one piece, or two that touch); each band counts '
                  'only the pairs between it and the one before. "Apart" is given as all apart / of those with no way over land half as '
                  'far again as they stand apart (sea or impassable ground between):', '',
                  '| Towns apart (tiles) | One faction: meet | One faction: apart | Two factions: meet | Two factions: apart | '
                  'A sworn enemy: meet | A sworn enemy: apart |', '| --- | --- | --- | --- | --- | --- | --- |']
        before = 0

        def cell(kind):
            return f"{kind['apart']:,} / {kind.get('noWay', 0):,}"

        for band in bands:
            k = band['kinds']
            lines.append(f"| {f'{before} to ' if before else 'up to '}{band['tiles']} | {k['one']['met']:,} | {cell(k['one'])} | "
                         f"{k['two']['met']:,} | {cell(k['two'])} | {k['sworn']['met']:,} | {cell(k['sworn'])} |")
            before = band['tiles']
    factions, pairs = u.get('factions') or [], u.get('pairs') or []
    if factions:
        lines += ['', f"Gaps up to {u['tableWidth']} tiles inside one faction's land, by faction:", '',
                  '| Faction | Nobody\'s tiles in its gaps | Its land now |', '| --- | --- | --- |']
        lines += [f"| {f['name']}{' (sworn enemy)' if f['sworn'] else ''} | {f['tiles']:,} | {f['area']:,} |" for f in factions[:top]]
        if len(factions) > top:
            lines.append(f'| {len(factions) - top} more | | |')
    if pairs:
        lines += ['', f"Gaps up to {u['tableWidth']} tiles between two factions' land, by pair:", '', '| Pair | Nobody\'s tiles between |',
                  '| --- | --- |']
        lines += [f"| {p['a']} and {p['b']}{' (a sworn enemy)' if p['sworn'] else ''} | {p['tiles']:,} |" for p in pairs[:top]]
        if len(pairs) > top:
            lines.append(f'| {len(pairs) - top} more | |')
    return '\n'.join(lines)


STRETCH_LABELS = (('open', 'The open sea (the largest stretch)'), ('one', "One faction's land alone: held by TE19"),
                  ('sworn', "A sworn enemy's alone: never held"), ('wild', "Some nobody's land"), ('two', "Two or more factions' land"),
                  ('none', 'No land at all'))


def enclosed_lines(e, top=15):
    """What TE19 gives on TE18's land: impassable ground and water held without it, with its enclosed ground alone, and with its narrow sea."""
    if not e:
        return []
    switch = 'on' if e['encloseGround'] else 'off'
    lines = ['', f"Enclosed ground and water (TE19: enclosed ground {switch}, narrow sea up to {e['narrowSeaWidth']} tiles across), of "
             f"{e['impassableTiles']:,} impassable tiles and {e['waterTiles']:,} of water on the world:", '',
             '| Worked out | Impassable ground held | Water held |', '| --- | --- | --- |']
    for label, key in (('Without TE19 (water: the coastal tiles)', 'before'), ('With enclosed ground (impassable ground, and lakes past the coastal tiles)', 'enclosed'),
                       ('With narrow sea too (adds straits and bays)', 'after')):
        stage = e[key]
        lines.append(f"| {label} | {stage['impassable']:,} | {stage['water']:,} |")
    lines += ['', f"All tiles held, land and water: {e['areaBefore']:,} without TE19, {e['areaAfter']:,} with it."]
    stretches = e.get('stretches') or {}
    if stretches:
        lines += ['', "Why the rest stays nobody's: each stretch of impassable ground and water together (as TE19 joins them), by the land "
                  'beside it, on the land without TE19:', '', '| The land beside it | Stretches | Impassable tiles | Water tiles |',
                  '| --- | --- | --- | --- |']
        for key, label in STRETCH_LABELS:
            row = stretches.get(key)
            if row:
                lines.append(f"| {label} | {row['stretches']:,} | {row['impassable']:,} | {row['water']:,} |")
    factions = e.get('factions') or []
    if factions:
        lines += ['', 'Who gained them:', '', '| Faction | Impassable ground | Water |', '| --- | --- | --- |']
        lines += [f"| {f['name']} | {f['impassable']:,} | {f['water']:,} |" for f in factions[:top]]
        if len(factions) > top:
            lines.append(f'| {len(factions) - top} more | | |')
    return lines


def _figures(argv):
    figures = {}
    for i, word in enumerate(argv):
        if word == '--set' and i + 1 < len(argv) and re.match(r'^\w+=[-\d.]+$', argv[i + 1]):
            name, value = argv[i + 1].split('=')
            figures[name] = float(value)
    return figures


def _run_runner(payload):
    subprocess.run(BUILD, cwd=ROOT, check=True, capture_output=True)
    done = subprocess.run(RUNNER, cwd=ROOT, input=json.dumps(payload), capture_output=True, text=True, encoding='utf-8')
    if done.returncode != 0:
        raise ReplayInputsError(done.stderr.strip() or 'The war replay failed.')
    return json.loads(done.stdout)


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
        if argv[:1] in (['tension'], ['land']):
            inputs = build_inputs(save)
            inputs['mode'] = 'tension'
            answer = _run_runner({'figures': _figures(argv), 'inputs': inputs})
            out.write((tension_text(answer) if argv[0] == 'tension' else land_text(answer)) + '\n')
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
            # The history is gathered once and kept, and the second run reads it back: both fight the same war.
            for sets, source in ((['--set', 'byLand=0'], [*passes, '--keep', kept]),
                                 ([w for name, value in {**figures, 'byLand': figures.get('byLand', 1)}.items()
                                   for w in ('--set', f'{name}={value:g}')], ['--inputs', kept])):
                buffer = io.StringIO()
                if replay(['run', REPLAY, '--root', str(ROOT), '--json', *sets, *source], out=buffer) != 0:
                    return 1
                runs.append(_result(json.loads(buffer.getvalue())))
            real = json.loads(Path(kept).read_text(encoding='utf-8'))['war']['realOccupied']
        out.write(totals_text(totals(runs[0]), totals(runs[1]), real, figures) + '\n')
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
