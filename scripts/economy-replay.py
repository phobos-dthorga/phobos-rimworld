"""Replay the living economy over a save's whole past, to tune its figures (docs/development/living-economy.md).

Every town's harvest since the game began is worked out again from the save, exactly as the game would have measured it (the
tile's real temperatures against its season's), and run through the mod's real economy rules, quadrum by quadrum: which towns,
factions and the world would have been in a boom or a recession, when, and how often. Change a figure and run it again.

    python scripts/economy-replay.py                                  the newest save, at the rules' own figures
    python scripts/economy-replay.py --save PG19                      one save
    python scripts/economy-replay.py --set recessionGap=-0.08         with a figure changed (the names are EconomyFigures' fields)
    python scripts/economy-replay.py --sweep boomGap=0.03,0.05,0.1    one line of results for each value
    python scripts/economy-replay.py --keep K:/what-if.json           also keep the history, to change by hand
    python scripts/economy-replay.py --inputs K:/what-if.json         run a kept history: what if a town were hit, or trade grew
    python scripts/economy-replay.py inputs --save PG19               only print the history, as JSON
    python scripts/economy-replay.py own < asked.json                 the owner's own figures file, as the kit's `replay own` asks

A thin caller for phobos-modkit's `replay` command (the pinned submodule; its guide is docs/replay.md there), which joins this
script's `inputs` with tools/EconomyReplay, the program that compiles the real rules from src/PhobosFramework/Rules. The rules are
never written a second time here. What this script adds is this repository's own: which towns the economy counts, the hour each is
sampled at, and the check below.

**The check**: a save made with the living economy holds each town's growth sums for the quadrum in progress. The history's own
sums for the same days are set against them, and the result is a line of every report, so a change in the game's weather rules or
in ours shows at once.
"""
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
CHECK_DAYS = 15                   # daily samples asked for, to set against the save's own sums for the quadrum in progress
ROUNDING = 0.051                  # the save keeps a sum to one decimal place
ECONOMY_LINES = ("SELECT value FROM component_view WHERE component LIKE '%GameComponent_PhobosEconomy' "
                 "AND path = 'PhobosEconomy_Places/li' ORDER BY id")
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
    saved = saved_sums(lines)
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
        'Every town counts the rules\' people for a town of unknown size, so a faction\'s and the world\'s sums weigh every town alike.',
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
                                 **({'daily': place['daily'][:len(periods)]} if 'daily' in place else {})}} for place in towns],
        'arrivals': events,
        'check': {'compared': compared, 'agree': agree},
    }


def inputs(save=None):
    # Every day, so the rule's own Day runs over the whole past, frost and all (WF1).
    climate = _save(['climate', '--hour', 'own', '--days', str(CHECK_DAYS), '--daily'], save)
    lines = [row[0] for row in _rows(_save(['sql', ECONOMY_LINES, '--top', '100000'], save))]
    route_rows = _rows(_save(['sql', ROUTE_VALUES, '--top', '100000'], save))
    return build_inputs(climate, lines, route_rows, climate['data'].get('save', save or ''))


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
