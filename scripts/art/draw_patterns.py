"""Floors and other surfaces that repeat, drawn from their request's description by phobos-modkit's `patterns` and offered on the Picks page
(docs/development/drawn-patterns.md; the owner's cards of 20 Dec 2026: all three of the submarine's floors, and the mix).

    python scripts/art/draw_patterns.py REQUEST.json [--only NAME] [--no-offer]

A request entry says how in `art_plan`: `cut` "pattern", `pattern` (the description, its `from` picture named from the asset folder's
`generated/`), and `tries`, each with `says` (its few words on the card) and `pattern` (what it changes of the description). Each try is drawn
as its original, `generated/NAME/NAME-TRY.png`, with a record of its description and the picture its colours came from, so everything that
handles a generated try handles this one: `ship_picks.py REQUEST.json NAME=TRY` puts it in, and so does the Companion's own press.
Where the owner chose a floor by a card and not by a pick, `chosen_by` says so in its record.

RimWorld's own figures are here and nowhere in the kit (PT7): a floor's picture is TERRAIN_CELLS cells of TERRAIN_CELL pixels across,
and opaque. A tile smaller than that is laid until it fills it, so it must divide it.
"""
import argparse
import datetime as dt
import hashlib
import json
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(ROOT / 'scripts'))
import _modkit  # noqa: E402

_modkit.ensure()
from phobos_modkit import patterns  # noqa: E402
import art_paths  # noqa: E402
import art_picks  # noqa: E402

CUT = 'pattern'
TERRAIN_CELL = 64  # Pixels a cell of terrain, as the agent reads the game's floors [I].
TERRAIN_CELLS = 16  # Cells across the terrain picture: 1,024 px.
CLOSE = 256  # Pixels of a floor shown close up beside a try: four cells by four.
OPENING = 'Drawn by script from a pattern description'  # What config/art-audit.json knows such a record by.


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def description(entry, pick):
    """A try's whole description: the entry's, with what the try changes."""
    plan = entry['art_plan']
    tries = plan.get('tries', {})
    if tries and str(pick) not in tries:
        raise ValueError(f"{entry['name']}: no try {pick} is described")
    return {**plan['pattern'], **tries.get(str(pick), {}).get('pattern', {})}


def floor(entry, pick, generated):
    """The picture a try ships as: its tile laid until it fills a floor's picture, opaque."""
    side = int(entry['art_plan']['pixels'])
    tile = patterns.draw(description(entry, pick), generated)
    if side % tile.width or side % tile.height:
        raise ValueError(f"{entry['name']}: a tile of {tile.width} by {tile.height} does not fill {side} px a whole number of times")
    return patterns.laid(tile, side // tile.width, side // tile.height).convert('RGBA')


def source_of(entry, pick, generated):
    """The picture a try's colours and grain came from, or None."""
    said = description(entry, pick).get('from')
    return Path(generated) / said['picture'] if said else None


def make(entry, pick, generated, request):
    """Draws one try as its original, with its record. Returns the picture's path."""
    out = Path(generated) / entry['name'] / f"{entry['name']}-{pick}.png"
    out.parent.mkdir(parents=True, exist_ok=True)
    floor(entry, pick, generated).save(out, optimize=True)
    source = source_of(entry, pick, generated)
    record = {'engine': 'pattern', 'generator': "phobos-modkit's patterns", 'request': request, 'try': str(pick),
              'date': dt.datetime.now().isoformat(timespec='seconds'), 'description': description(entry, pick), 'sha256': sha(out),
              'from': {'picture': source.name, 'sha256': sha(source)} if source else None}
    out.with_suffix('.json').write_bytes((json.dumps(record, indent=2) + '\n').encode('utf-8'))
    return out


def ship(entry, pick, request, master, note=''):
    """Puts a picked try in, drawn again from its description, with its records. ship_picks.py's way for an entry cut "pattern"."""
    import ship_picks  # imports this module, so it is imported only when needed
    generated = Path(master).parent.parent
    drawn = floor(entry, pick, generated)
    with Image.open(master) as opened:
        if opened.convert('RGBA').tobytes() != drawn.tobytes():
            raise ValueError(f"{entry['name']}: try {pick} no longer draws the picture that was offered, so its description or its source has "
                             'changed: draw the tries again and offer them')
    place = ship_picks.target_of(entry, str(pick))
    target = ROOT / place
    landed = art_paths.landing(target)
    landed.parent.mkdir(parents=True, exist_ok=True)
    landed.write_bytes(Path(master).read_bytes())  # the very file picked, so the Picks page sees it is in
    source = source_of(entry, pick, generated)
    export = {'target': place, 'source': Path(master).relative_to(ROOT).as_posix(), 'source_sha256': sha(master),
              'target_sha256': sha(landed), 'size': list(drawn.size), 'date': dt.datetime.now().isoformat(timespec='seconds'),
              'tool': 'draw_patterns.py: drawn from its description, seamless by construction', 'description': description(entry, pick)}
    art_paths.record_path(target.with_suffix('.export.json')).write_bytes((json.dumps(export, indent=2) + '\n').encode('utf-8'))
    text = record_text(entry, pick, request, target, landed, source, note)
    art_paths.record_path(target.with_name(target.stem + '.record.md')).write_bytes(text.encode('utf-8'))
    return target


def record_text(entry, pick, request, target, landed, source, note=''):
    import ship_picks
    mixed = ''
    if source:
        made = ship_picks.made_with(json.loads(source.with_suffix('.json').read_text(encoding='utf-8')))
        grain = ' and its grain are' if description(entry, pick).get('grain') else ' are'
        mixed = f"; its colours{grain} taken from `{source.stem}`, a picture of ours. {made.replace('Made with', 'That one was made with', 1)}"
    says = entry['art_plan'].get('tries', {}).get(str(pick), {}).get('says')
    # A floor the owner chose by a card, with no pick of its own, says so in its request (art_plan.chosen_by).
    chosen = entry['art_plan'].get('chosen_by') or f"Picked by the owner on the Picks page (try {pick}{f': {says}' if says else ''})"
    lines = [f'# {target.stem}', '',
             f"{OPENING}{mixed or '.'} {entry['title']}. {chosen}. The request, with "
             f"the description, is `{request}`.{(' ' + note) if note else ''} No game or other author's art was used. Drawn by "
             "`scripts/art/draw_patterns.py` with phobos-modkit's `patterns`, which draws the same picture from the same description, so no "
             'original of it is archived.', '',
             *([f'- Colours from: `{source.stem}`, SHA-256 `{sha(source)}`, on the `art-masters` branch'] if source else []),
             f'- `{target.name}`: SHA-256 `{sha(landed)}` (see its export.json)']
    return '\n'.join(lines) + '\n'


def close_up(picture, out):
    """The first four cells by four, at twice their size without smoothing."""
    out.parent.mkdir(parents=True, exist_ok=True)
    with Image.open(picture) as opened:
        opened.convert('RGB').crop((0, 0, CLOSE, CLOSE)).resize((CLOSE * 2, CLOSE * 2), Image.NEAREST).save(out)
    return out


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('request')
    parser.add_argument('--only', help='one entry by name')
    parser.add_argument('--no-offer', action='store_true', help="draw the tries only, offering no pick on the Companion's Picks page")
    args = parser.parse_args(argv)
    file = Path(args.request).resolve()
    request, generated = file.relative_to(ROOT).as_posix(), file.parent.parent / 'generated'
    for entry in json.loads(file.read_text(encoding='utf-8')):
        plan = entry.get('art_plan') or {}
        if plan.get('cut') != CUT or args.only not in (None, entry['name']):
            continue
        cards = art_paths.work('cards', file.stem, entry['name'])
        shipped = ROOT / plan['ships_as']
        now = [('As it is now, four cells by four', close_up(shipped, cards / 'now.png'))] if shipped.is_file() else []
        tries = []
        for pick in map(str, entry['seeds']):
            made = make(entry, pick, generated, request)
            print('drew', made.relative_to(ROOT).as_posix())
            tries.append((pick, f'Try {pick}', made, plan.get('tries', {}).get(pick, {}).get('says', ''),
                          [('This try, four cells by four', close_up(made, cards / f'{pick}.png')), *now]))
        if not args.no_offer:
            art_picks.offer(entry['name'], entry['title'], 'picture', tries, in_use=plan['ships_as'] if shipped.is_file() else None,
                            context=plan.get('item', ''), source=request, slot=plan['ships_as'], slices=plan.get('slices'))
            print('offered', entry['name'])
    return 0


if __name__ == '__main__':
    sys.exit(main())
