"""Sail coasters over a save's whole past, to see what the sea did to them (docs/development/living-region.md, "The sea replay").

Every lane the game would sail near your homes is found again from the save (the ports, the water between and the game's own lane search),
and a coaster sets out on each, every day since the game began, through the mod's real sea rules: the wind of every past hour from the world's
seed, the waves it raised, and the skipper's look ahead before she sails and once a day at sea. Each quadrum of each lane says how many were
held in port, turned back, or caught out in a sea above what they were made for. Change a figure and run it again.

    python scripts/sea-replay.py                                  the newest save, at the rules' own figures
    python scripts/sea-replay.py --save PG23                      one save
    python scripts/sea-replay.py --set lookHours=12               with a skipper who looks only 12 hours ahead
    python scripts/sea-replay.py --sweep lookHours=6,12,24,48     one line of results for each value
    python scripts/sea-replay.py totals --set forecastHours=48    what the colony's 48-hour forecast, heard in port, would save
    python scripts/sea-replay.py totals --set lookHours=12        every voyage counted, at the rules' figures and with the change
    python scripts/sea-replay.py totals --set radarTiles=12 --set radarAtPort=1 --region 120
                                                                  LR66's weather radar, stood at each lane's home port
    python scripts/sea-replay.py inputs --save PG23               only print the history, as JSON
    python scripts/sea-replay.py --region 75                      towns this many tiles from home, where the rules' region holds none
                                                                  by the sea: real lanes of the world the game does not sail for you

A thin caller for phobos-modkit's `replay` command (the pinned submodule; its guide is docs/replay.md there), which joins this script's
`inputs` with tools/SeaReplay, the program that compiles the real sea rules from src/PhobosFramework/Rules. The rules are never written a
second time here. What this script adds is this repository's own: which towns sail (the game's SeaTraffic.Pick, from the save), and where
each tile lies, from phobos-modkit's planet (the game's own tile centres, headings and distances).
"""
import io
import json
from pathlib import Path
import re
import sys
import tempfile
from xml.etree import ElementTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import _modkit  # noqa: E402  (the shared tools' import path)
import deploy  # noqa: E402  (shared path settings)

ROOT = Path(__file__).resolve().parents[1]
REPLAY = 'sea-voyages'
RULES = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Radio' / 'Rules.xml'
PLAYER_FACTION_PREFIX = 'Player'
ELEVATION_OFFSET = 8192          # a saved tile elevation is metres + 8192 (phobos-modkit's atlas)
TICKS_PER_QUADRUM = 900000
TICKS_PER_DAY = 60000
CARAVAN_TICKS_PER_MOVE = 3300    # CaravanTicksPerMoveUtility.DefaultTicksPerMove, RimWorld 1.7 (read 14 Dec 2026)
LAKE = 'Lake'                    # the game's lake biome, which TileSea tells apart from the open sea
MARGIN_TILES = 12                # water gathered past the farthest port a lane may reach, for the lane search [A]
FACTION_DEPTH = 5                # parents walked up for a faction's trader kinds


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
    return _rows(_save(['sql', query, '--top', '1000000'], save))


def _number(text):
    return float(str(text).replace(',', ''))


def stable_hash(text):
    """The world's seed from its seed string, as the game takes it (WorldInfo.Seed, GenText.StableStringHash): a 32-bit signed sum."""
    value = 23
    for character in text:
        value = (value * 31 + ord(character)) & 0xFFFFFFFF
    return value - (1 << 32) if value >= 1 << 31 else value


def rule(name):
    """A figure of the radio's rules Def, as written."""
    found = ElementTree.parse(RULES).getroot().find(f'.//{name}')
    if found is None or not (found.text or '').strip():
        raise ReplayInputsError(f'The radio rules have no {name}.')
    return float(found.text)


def tiles_per_day():
    """A coaster's pace (SeaTraffic.TilesPerDay): a walking caravan's, as the radio's traders keep it, times the coasters' own share."""
    return TICKS_PER_DAY / (CARAVAN_TICKS_PER_MOVE * rule('radioTraderTravelFactor')) * rule('seaTrafficPace')


def _faction_xml(name):
    """A Def's XML with every patch applied, from rimworld-defs, or None."""
    from phobos_modkit.games.rimworld.defs_cli import main as rimworld_defs
    out = io.StringIO()
    if rimworld_defs(['patched', name, '--lines', '0', '--json'], settings_file=deploy.SETTINGS_FILE, out=out) != 0:
        return None
    blocks = [block for section in json.loads(out.getvalue())['report']['sections'] for block in section['blocks']
              if block.get('type') == 'code' and block.get('language') == 'xml']
    try:
        return ElementTree.fromstring('\n'.join(blocks[0]['lines'])) if blocks else None
    except ElementTree.ParseError:
        return None


def trades(def_name, known):
    """Whether a faction's towns send traders (GroundTraffic.Trades): humanlike, with caravan trader kinds, its own or a parent's."""
    if def_name in known:
        return known[def_name]
    name, humanlike, kinds = def_name, None, None
    for _ in range(FACTION_DEPTH):
        xml = _faction_xml(name)
        if xml is None:
            break
        if humanlike is None and xml.find('humanlikeFaction') is not None:
            humanlike = (xml.findtext('humanlikeFaction') or '').strip().lower() != 'false'
        if kinds is None and xml.find('caravanTraderKinds') is not None:
            kinds = len(xml.findall('caravanTraderKinds/li')) > 0
        if (humanlike is not None and kinds is not None) or not xml.get('ParentName'):
            break
        name = xml.get('ParentName')
    known[def_name] = humanlike is not False and bool(kinds)
    return known[def_name]


def _layer(rows, name, typecode):
    from phobos_modkit.games.rimworld import planet
    for element, data in rows:
        if element in (name, name + 'Deflate'):
            return planet.decode(data, element.endswith('Deflate'), typecode)
    return None


def build_inputs(save=None, region=None):
    from phobos_modkit import cache
    from phobos_modkit.games.rimworld import atlas, planet
    game = _sql('SELECT ticks_game, game_start_abs_tick, world_seed, starting_year FROM game', save)
    if not game:
        raise ReplayInputsError('This save holds no game clock.')
    ticks_game, start_tick, seed_text, first_year = (_number(game[0][0]), _number(game[0][1]), str(game[0][2]), int(_number(game[0][3] or 5500)))
    layers = _sql("SELECT element, data FROM planet_grid WHERE element IN ('tileElevation', 'tileElevationDeflate', 'tileBiome', "
                  "'tileBiomeDeflate') ORDER BY id", save)
    elevation, biome = _layer(layers, 'tileElevation', 'H'), _layer(layers, 'tileBiome', 'H')
    if elevation is None or biome is None:
        raise ReplayInputsError("This save holds no elevation or biome layer for its planet's surface.")
    subdivisions = planet.subdivisions_for(len(elevation))
    if subdivisions is None:
        raise ReplayInputsError(f'This world has {len(elevation):,} surface tiles, which is not a whole planet: its tiles cannot be placed.')
    shape = planet.load_shape(cache.folder(planet.CACHE_FOLDER, settings_file=deploy.SETTINGS_FILE), subdivisions)
    lake = atlas.short_hash(LAKE)

    def water(tile):
        return elevation[tile] - ELEVATION_OFFSET <= 0

    def water_for(tile):
        """TileSea.WaterFor: the tile itself if water, else the open sea beside it, else a lake beside it; None for none."""
        if water(tile):
            return tile
        lakes = [next_tile for next_tile in shape.around(tile) if water(next_tile) and biome[next_tile] == lake]
        sea = [next_tile for next_tile in shape.around(tile) if water(next_tile) and biome[next_tile] != lake]
        return sea[0] if sea else lakes[0] if lakes else None

    relations = _sql('SELECT f.load_id, r.other, r.kind FROM faction_relation r JOIN faction f ON f.id = r.faction', save)
    hostile = {(f'Faction_{a}', b) for a, b, kind in relations if kind == 'Hostile'}
    homes = [int(str(tile).partition(',')[0]) for tile, def_ in _sql(
        "SELECT w.tile, w.faction_def FROM map m JOIN world_object_view w ON 'WorldObject_' || w.object_id = m.world_object", save)
        if str(def_ or '').startswith(PLAYER_FACTION_PREFIX) and str(tile).endswith(',0')]
    if not homes:
        raise ReplayInputsError('This save has no home of the colony on the surface, so no coaster sails near one.')
    towns, known = [], {}
    for object_id, name, ref, faction_name, faction_def, tile in _sql(
            "SELECT object_id, name, faction, faction_name, faction_def, tile FROM world_object_view WHERE class = 'Settlement' ORDER BY object_id", save):
        number, _, layer = str(tile or '').partition(',')
        if not number.isdigit() or (layer or '0') != '0' or str(faction_def or '').startswith(PLAYER_FACTION_PREFIX):
            continue
        number = int(number)
        sea = water_for(number)
        if sea is None:
            continue
        towns.append({'id': int(_number(object_id)), 'name': name, 'faction': ref, 'group': faction_name or faction_def,
                      'def': faction_def, 'tile': number, 'water': sea})
    rules_region, trip = rule('seaTrafficRegionTiles'), rule('seaTrafficTripTiles')
    region = region or rules_region
    near = [town for town in towns if any(shape.tiles_apart(home, town['tile']) <= region for home in homes)
            and trades(town['def'], known)]
    pairs = []
    for a in near:
        for b in towns:
            if b is a or (a['faction'], b['faction']) in hostile or (b['faction'], a['faction']) in hostile:
                continue
            if shape.tiles_apart(a['tile'], b['tile']) <= trip:
                pairs.append((a, b))
    ports = {town['id']: town for pair in pairs for town in pair}
    # The water the lanes may cross: round every port, as far as a lane's longest reach.
    reach = int(trip + MARGIN_TILES)
    gathered = set()
    for town in near:
        for tile in shape.rings(town['water'], reach):
            if water(tile):
                gathered.add(tile)
    for town in ports.values():
        gathered.add(town['water'])
    tiles = {}
    for tile in sorted(gathered):
        around = list(shape.around(tile))
        land = [next_tile for next_tile in around if not water(next_tile)]
        longitude, latitude = shape.long_lat(tile)
        tiles[str(tile)] = {
            'c': [round(v, 7) for v in shape.centre(tile)], 'lat': round(latitude, 4), 'lon': round(longitude, 4),
            'north': shape.ys[tile] >= 0, 'lake': biome[tile] == lake, 'depth': -(elevation[tile] - ELEVATION_OFFSET),
            'landBeside': len(land), 'land': [round(shape.heading(tile, next_tile), 2) for next_tile in land],
            'water': [next_tile for next_tile in around if water(next_tile)],
        }
    first_quadrum = int(start_tick // TICKS_PER_QUADRUM)
    last_quadrum = int((start_tick + ticks_game) // TICKS_PER_QUADRUM)
    quadrums = ('Aprimay', 'Jugust', 'Septober', 'Decembary')
    # The quadrum in progress is not closed in the game, so the replay does not close it either.
    periods = [f'{quadrums[q % 4]} {first_year + q // 4}' for q in range(first_quadrum, last_quadrum)]
    notes = [
        'Every lane is found again from the save as the game finds it: towns within the rules\' region of a home that trade, each to every '
        'port in reach of a side not hostile to it, by the game\'s own lane search. **Not in it**: which towns were hurt or held by another '
        'side in the past (the save keeps no history of it), so every lane sails all the way back; and the boats\' own limit, so every '
        'coaster is held to the rules\' fallback (limitMetres). **No harbour is counted as sheltered** (the replay reads no landforms), so '
        'a bay\'s calmer waters are left out.',
        'A coaster sets out on every lane each day (sailEveryHours): the counts are of voyages, not of the ships the game would have sent.',
    ]
    if region != rules_region:
        notes.insert(0, f'**These lanes start from towns up to {region:g} tiles from a home, where the rules sail only from towns within '
                        f'{rules_region:g}** (seaTrafficRegionTiles): they are real lanes of this world, under its real weather, that the '
                        'game does not sail for this colony.')
    facts = [['Save', save or 'the newest'], ['Seed', seed_text], ['Towns a lane starts from', f'{len(near):,}, within {region:g} tiles of a home'],
             ['Pairs of ports in reach', f'{len(pairs):,}'], ['Water tiles read', f'{len(tiles):,}'],
             ['Coaster pace', f'{tiles_per_day():.1f} tiles a day']]
    return {
        'facts': facts, 'notes': notes, 'periods': periods,
        'places': [{'key': f"{a['id']}>{b['id']}", 'name': f"{a['name']} to {b['name']}", 'group': a['group'],
                    'measures': {'from': str(a['id']), 'to': str(b['id'])}} for a, b in pairs],
        'ports': [{'key': str(town['id']), 'tile': town['tile'], 'water': town['water']} for town in ports.values()],
        'homes': [[round(v, 7) for v in shape.centre(home)] for home in homes],
        'tiles': tiles, 'seed': stable_hash(seed_text), 'tilesPerDay': tiles_per_day(), 'tileSize': shape.tile_size(),
        'gameStartAbsTick': start_tick, 'ticksGame': ticks_game, 'firstQuadrum': first_quadrum,
    }


SERIES = ('voyages', 'caught out', 'hours caught out', 'held in port', 'hours held', 'turned back', 'ran on', 'given up', 'hours sailing',
          'warned', 'turned back on a warning', 'hours back on a warning')


def _result(envelope):
    """The runner's answer from a `replay run --json` envelope."""
    return (envelope.get('data') or envelope)['result']


def totals(result):
    """Every series of the whole, summed over its periods."""
    series = (result.get('whole') or {}).get('series') or {}
    return {name: sum(value for value in series.get(name, []) if value is not None) for name in SERIES}


def totals_text(base, changed, figures):
    """The two runs side by side, every voyage counted."""
    lines = ['| Over the whole past | At the rules\' figures | With ' + ', '.join(f'{k} = {v:g}' for k, v in figures.items()) + ' | Change |',
             '| --- | --- | --- | --- |']
    for name in SERIES:
        a, b = base[name], changed[name]
        lines.append(f'| {name} | {a:,.0f} | {b:,.0f} | {b - a:+,.0f}' + (f' ({(b - a) / a:+.0%})' if a else '') + ' |')
    voyages = base['voyages'] or 1
    lines.append(f"| caught out, as a share of voyages | {base['caught out'] / voyages:.2%} | "
                 f"{changed['caught out'] / (changed['voyages'] or 1):.2%} | |")
    return '\n'.join(lines)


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
    if argv[:1] == ['inputs']:
        try:
            region = float(argv[argv.index('--region') + 1]) if '--region' in argv else None
            out.write(json.dumps(build_inputs(save, region)) + '\n')
        except ReplayInputsError as problem:
            print(problem, file=sys.stderr)
            return 1
        return 0
    from phobos_modkit.replay import main as replay
    if argv[:1] == ['totals']:
        figures = {}
        for i, word in enumerate(argv):
            if word == '--set' and i + 1 < len(argv) and re.match(r'^\w+=[-\d.]+$', argv[i + 1]):
                name, value = argv[i + 1].split('=')
                figures[name] = float(value)
        passes = [w for name in ('--save', '--region') if name in argv and argv.index(name) + 1 < len(argv)
                  for w in ('--pass', name + ' ' + json.dumps(argv[argv.index(name) + 1]))]
        runs = []
        with tempfile.TemporaryDirectory() as folder:
            kept = str(Path(folder) / 'history.json')
            # The history is gathered once and kept, and the changed run reads it back: the two runs sail the same lanes.
            for sets, source in (([], [*passes, '--keep', kept]),
                                 ([w for name, value in figures.items() for w in ('--set', f'{name}={value:g}')], ['--inputs', kept])):
                buffer = io.StringIO()
                if replay(['run', REPLAY, '--root', str(ROOT), '--json', *sets, *source], out=buffer) != 0:
                    return 1
                runs.append(totals(_result(json.loads(buffer.getvalue()))))
        out.write(totals_text(runs[0], runs[1], figures) + '\n')
        return 0
    words = []
    while argv:
        word = argv.pop(0)
        if word in ('--save', '--region') and argv:
            words += ['--pass', word + ' ' + json.dumps(argv.pop(0))]
        else:
            words.append(word)
    return replay(['run', REPLAY, '--root', str(ROOT), *words], out=out)


if __name__ == '__main__':
    sys.exit(main())
