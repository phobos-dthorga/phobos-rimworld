"""What D'thorga Companion's art and sound plugin asks of this repository (config/art.json names this program; 4 Dec 2026).

    python scripts/art/bench.py look|plan|made|sounds|ready|put   with the question as JSON on standard input, the answer on standard output

The plugin knows no game. It shows the requests, has the Companion ask the paid service and offers the tries on the Picks page; this
program does what is this repository's own, with the tools a session uses: the cut-out and edge check (review_cards.py, export_sprite.py),
the sounds on the processor and their listening aids (art-run.py, sound_review.py), and the export with its record (ship_picks.py,
export_sound.py). The protocol is in phobos-companion, docs/art-and-sound.md.

| Verb | Asked with | Answers |
| --- | --- | --- |
| look | nothing | the requests a session left waiting (config/art.json, "waiting"), and the shipped files a new one could replace |
| plan | ask: one request | what would be made, and every file it would add, by its place in the repository. It changes nothing |
| made | plan, answers, out, show | the originals and their records under out, each try as it would ship under show |
| sounds | plan, out, show | the same for sounds, made here on the processor, beside the game |
| ready | picks | which answered picks can go in, with exactly the files each becomes |
| put | picks, out | those files, under out |

**It never writes into the repository**: what belongs there lands under `out` at its own place, and the Companion puts it in (and can put it
back). It sends nothing anywhere and never runs on the graphics card.
"""
from __future__ import annotations

import contextlib
import datetime as _dt
import hashlib
import importlib.util
import json
import math
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import art_picks  # noqa: E402

CONFIG = 'config/art.json'
SOUNDS = 'assets/phobos-sounds'
SOUND_ENGINE = 'sa3-sfx'  # The distilled small model: 4 to 9 seconds a sound on the processor (docs/development/sound-generation.md).
# How the Companion names what draws, and how a request here does: (engine, model with references, model without). The first is the one in use.
MAKERS = {
    'openai/gpt-image-2.6-sunburst': ('openai', 'gpt-image-2.6-sunburst', 'gpt-image-2.6-sunburst'),
    'openai/gpt-image-2.6-flare': ('openai', 'gpt-image-2.6-flare', 'gpt-image-2.6-flare'),
    'openai/gpt-image-2': ('openai', 'gpt-image-2', 'gpt-image-2'),
    'fal/nano-banana-pro': ('fal', 'fal-ai/nano-banana-pro/edit', 'fal-ai/nano-banana-pro'),
    'fal/nano-banana-2': ('fal', 'fal-ai/nano-banana-2/edit', None),
    'fal/flux-3-edit': ('fal', 'blackforestlabs/flux-3/edit-image', None),
}
MAKER_TITLES = {
    'openai/gpt-image-2.6-sunburst': 'OpenAI, GPT Image 2.6 Sunburst (the one in use)', 'openai/gpt-image-2.6-flare': 'OpenAI, GPT Image 2.6 Flare',
    'openai/gpt-image-2': 'OpenAI, GPT Image 2 (until 10 February 2027)', 'fal/nano-banana-pro': 'fal, Nano Banana Pro',
    'fal/nano-banana-2': 'fal, Nano Banana 2', 'fal/flux-3-edit': 'fal, FLUX 3 (only after other pictures)',
}
LEAST_PIXELS = 655_360  # OpenAI's least; every other maker takes as much.
CANVAS_PIXELS = 1024 * 1024
DEFAULT_PIXELS = 128
SHEET_PIXELS = 512  # A sheet of several objects is shown larger than one sprite, or none of them could be judged.
# The longest line of a plan the Companion takes, in characters: each line of 'does' and a pick's title (phobos-companion,
# plugin_file.rs, MAX_LINE). A longer one refuses the whole plan, as the submarine's air plant was (screen note of 17 Dec 2026).
LONGEST_LINE = 200
PICTURE_MINUTES, SOUND_MINUTES = 30, 60
# A vehicle's facings and paint masks come from one body by script, and are never put in one at a time.
OF_A_SET = re.compile(r'(_north|_east|_south|_west)m?\.png$', re.IGNORECASE)
PLAIN = re.compile(r'[A-Za-z0-9_-][A-Za-z0-9._-]*(/[A-Za-z0-9_-][A-Za-z0-9._-]*){0,15}')


class Refused(Exception):
    """What the person is told, in words."""


def tools():
    """scripts/generate-art.py, whose name no import statement can spell."""
    spec = importlib.util.spec_from_file_location('generate_art', ROOT / 'scripts' / 'generate-art.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def config(root=ROOT) -> dict:
    return json.loads((Path(root) / CONFIG).read_text(encoding='utf-8'))


def say(label: str, step: int | None = None, of: int | None = None) -> None:
    """How far it is, for whoever asked to be told (phobos_modkit.progress)."""
    sys.path.insert(0, str(ROOT / 'scripts'))
    import _modkit
    _modkit.ensure()
    from phobos_modkit.progress import Progress
    Progress()(label, step, of)


# ---- requests ----

def entries_of(file: Path) -> list[dict]:
    """The requests of a file; some request files are another tool's, and hold none."""
    try:
        found = json.loads(file.read_text(encoding='utf-8'))
    except (OSError, ValueError):
        return []
    return [entry for entry in found if isinstance(entry, dict) and entry.get('name')] if isinstance(found, list) else []


def request_files(root=ROOT) -> list[Path]:
    return sorted(Path(root).glob('assets/*/requests/*.json'))


def place_of(path: Path, root=ROOT) -> str:
    return Path(path).relative_to(root).as_posix()


def is_sound(entry: dict) -> bool:
    return str(entry.get('engine', '')).startswith('sa3')


def ending(entry: dict) -> str:
    return '.flac' if is_sound(entry) else '.png'


def original(file: Path, entry: dict, seed) -> Path:
    return file.parent.parent / 'generated' / entry['name'] / f"{entry['name']}-{seed}{ending(entry)}"


def maker_of(entry: dict) -> str | None:
    """The Companion's name for what draws a request, or None where it can't."""
    if entry.get('engine') == 'openai':
        return 'openai/' + entry.get('model', tools().paid.MODEL)
    return next((name for name, (engine, *models) in MAKERS.items() if engine == entry.get('engine') and entry.get('model') in models), None)


def goes_to(entry: dict) -> str:
    """The one file a pick would become, or '' where a session must put it in: a sheet of several things names the folder they go to, and a picture
    a script must lay names no ending. A folder is never said as the file (28 Dec 2026): the Picks page took two sheets for one folder as tries of
    one picture, so picking one refused the other, and the Companion offers nothing for a place that is a folder already."""
    plan = entry.get('art_plan') or {}
    goes = plan.get('ships_as') or (plan.get('export') or {}).get('target') or ''
    return goes if Path(goes).suffix else ''


def shown(file: Path, entry: dict, missing: list, send: list[str], root=ROOT) -> dict:
    """A waiting request as the plugin shows it."""
    plan, sound = entry.get('art_plan') or {}, is_sound(entry)
    going_by = [{'path': ref, 'role': ''} if isinstance(ref, str) else {'path': ref['image'], 'role': ref.get('role', '')}
                for ref in entry.get('references', [])]
    why_not, maker = '', None if sound else maker_of(entry)
    if sound and entry['engine'] != SOUND_ENGINE:
        why_not = "Its sound model needs your graphics card, so it waits for a night run."
    elif not sound and maker not in MAKERS:
        why_not = 'It is drawn on your graphics card, so it waits for a night run.'
    elif unsent := [ref['path'] for ref in going_by if not may_send(ref['path'], send)]:
        why_not = f'It goes by {unsent[0]}, which may not be sent from here.'
    goes = goes_to(entry)
    return {
        'key': f'{place_of(file, root)}#{entry["name"]}', 'name': entry['name'], 'title': entry.get('title') or entry['name'],
        'why': plan.get('item') or plan.get('why') or '', 'kind': 'sound' if sound else 'picture', 'why_not': why_not, 'with': maker,
        'prompt': entry.get('prompt', ''), 'width': entry.get('width'), 'height': entry.get('height'), 'quality': entry.get('quality', 'medium'),
        'tries': len(missing), 'go_by': going_by, 'seconds': entry.get('seconds'), 'loop': bool(entry.get('loop')), 'goes': goes,
        'replaces': bool(goes) and (Path(root) / goes).is_file(),
    }


def may_send(path: str, send: list[str]) -> bool:
    """Whether a picture lies in a folder of our own art this repository names, spelled plainly."""
    return bool(PLAIN.fullmatch(path)) and any(path.startswith(folder.rstrip('/') + '/') for folder in send)


def waiting(root=ROOT) -> list[tuple[Path, dict, list]]:
    """(file, request, its tries not made yet) for every request left for the owner."""
    found = []
    for name in config(root).get('waiting', []):
        file = Path(root) / name
        for entry in entries_of(file):
            missing = [seed for seed in entry.get('seeds', [1]) if not original(file, entry, seed).is_file()]
            if missing:
                found.append((file, entry, missing))
    return found


# ---- what is in the mods, and could be replaced ----

def picture_places(root=ROOT) -> list[dict]:
    """Every shipped picture a new one can simply replace: the sprite exporter made it from an original, and it stands alone."""
    found = []
    for record_file in sorted((Path(root) / 'assets' / 'records').rglob('*.export.json')):
        try:
            record = json.loads(record_file.read_text(encoding='utf-8'))
            target, (width, height) = record['target'], record['size']
        except (OSError, ValueError, KeyError, TypeError):
            continue
        plain = str(record.get('tool', '')).startswith('export_sprite.py') and not record.get('silhouette') and not record.get('centre')
        if not plain or OF_A_SET.search(target) or not PLAIN.fullmatch(target) or not (Path(root) / target).is_file():
            continue
        found.append({'id': target, 'kind': 'picture', 'path': target, 'title': target.split('/Textures/')[-1].removesuffix('.png'),
                      'width': width, 'height': height})
    return found


def sound_places(root=ROOT) -> list[dict]:
    """Every shipped sound made from a generated one, not cut from a recording of the real machine."""
    file = Path(root) / SOUNDS / 'exports.json'
    if not file.is_file():
        return []
    return [{'id': spec['name'], 'kind': 'sound', 'path': spec['target'], 'title': spec.get('use') or spec['name'], 'loop': spec['kind'] == 'loop'}
            for spec in json.loads(file.read_text(encoding='utf-8'))['exports'] if not spec.get('recording')]


def look(_said: dict) -> dict:
    send = config().get('send', [])
    return {'waiting': [shown(file, entry, missing, send) for file, entry, missing in waiting()],
            'places': picture_places() + sound_places(), 'makers': [{'id': key, 'title': MAKER_TITLES[key]} for key in MAKERS]}


# ---- the plan ----

def canvas_for(width: int, height: int) -> tuple[int, int]:
    """A canvas of exactly a shipped picture's shape, near a million pixels, whose sides the makers take (both divide by 16)."""
    across, up = width // math.gcd(width, height), height // math.gcd(width, height)
    step = max(1, round(math.sqrt(CANVAS_PIXELS / (across * up)) / 16)) * 16
    while across * up * step * step < LEAST_PIXELS:
        step += 16
    return across * step, up * step


def slug(title: str) -> str:
    return re.sub(r'[^a-z0-9]+', '-', title.lower()).strip('-')[:48].strip('-') or 'own'


def camel(title: str) -> str:
    return ''.join(word[:1].upper() + word[1:] for word in re.findall(r'[A-Za-z0-9]+', title))[:48] or 'Own'


def record_of(target: str, root=ROOT) -> dict:
    file = art_paths.record_path(Path(root) / Path(target).with_suffix('.export.json'), root=root, make=False)
    try:
        return json.loads(file.read_text(encoding='utf-8'))
    except (OSError, ValueError):
        return {}


def own_request(ask: dict, root=ROOT, today=None) -> tuple[str, dict]:
    """The owner's own words as a request of the repository's: (its asset set, the entry without its tries)."""
    title, kind = str(ask.get('title') or '').strip(), ask.get('kind')
    if not title:
        raise Refused('Say what it is called.')
    settings = config(root)
    today = today or _dt.date.today().isoformat()
    why = f"asked for by the owner through D'thorga Companion's art and sound plugin, {today}"
    place = next((one for one in (sound_places(root) if kind == 'sound' else picture_places(root)) if one['id'] == ask.get('place')), None)
    if ask.get('place') and place is None:
        raise Refused(f"{ask['place']} is nothing a new one can replace by itself.")
    if kind == 'sound':
        entry = {'name': slug(title), 'title': title, 'engine': SOUND_ENGINE, 'seconds': ask.get('seconds') or 3,
                 'loop': place['loop'] if place else bool(ask.get('loop')), 'art_plan': {'item': title, 'why': why}}
        if place:
            entry['art_plan'] |= {'replaces': place['id'], 'ships_as': place['path']}
        return SOUNDS, entry
    if ask.get('with') not in MAKERS:
        raise Refused(f"{ask.get('with')} is not something this repository has pictures drawn with.")
    if place:
        source = str(record_of(place['path'], root).get('source', ''))
        home = '/'.join(source.split('/')[:2]) if re.match(r'assets/[^/]+/generated/', source) else settings['sets'][0]['assets']
        width, height = canvas_for(place['width'], place['height'])
        ships_as, pixels = place['path'], min(place['width'], place['height'])
    else:
        chosen = next((one for one in settings['sets'] if one['id'] == ask.get('set')), None)
        if chosen is None:
            raise Refused('Say which mod it is for.')
        home, width, height = chosen['assets'], int(ask['width']), int(ask['height'])
        ships_as, pixels = f"{chosen['textures']}/{camel(title)}.png", int(ask.get('pixels') or DEFAULT_PIXELS)
    entry = {'name': slug(title), 'title': title, 'engine': None, 'width': width, 'height': height,
             'art_plan': {'item': title, 'ships_as': ships_as, 'pixels': pixels, 'style': ask.get('style') or '', 'why': why}}
    return home, entry


def numbers(home: str, name: str, count: int, root=ROOT) -> list[int]:
    """The next tries of a request: never the number of one that was made or asked for, so no original is ever written over."""
    used = [int(found.group(1)) for file in (Path(root) / home / 'generated' / name).glob(f'{name}-*.*')
            if (found := re.fullmatch(re.escape(name) + r'-(\d+)\.\w+', file.name))]
    used += [seed for file in (Path(root) / home / 'requests').glob('*.json') for entry in entries_of(file) if entry['name'] == name
             for seed in entry.get('seeds', []) if isinstance(seed, int)]
    first = max(used, default=0) + 1
    return list(range(first, first + count))


def asked_before(name: str, kind: str, root=ROOT) -> tuple[str, dict]:
    """The newest request of this name, to be asked again: the same file to become and the same shape, and tries of its own."""
    found = [(max([seed for seed in entry.get('seeds', []) if isinstance(seed, int)], default=0), place_of(file.parent.parent, root), entry)
             for file in request_files(root) for entry in entries_of(file) if entry['name'] == name and is_sound(entry) == (kind == 'sound')]
    if not found:
        raise Refused('What was asked before was not found here, so ask for it afresh.')
    _, home, entry = max(found, key=lambda one: one[0])
    return home, {key: value for key, value in entry.items() if key not in ('seeds', 'holes')}


def with_settings(entry: dict, ask: dict) -> dict:
    """What the owner may change of any request before it is made: its words, and for a picture who draws it, how well, and what it goes by."""
    entry = {**entry, 'prompt': str(ask.get('prompt') or '').strip()}
    if is_sound(entry):
        seconds = float(ask.get('seconds') or entry.get('seconds') or 3)
        return {**entry, 'seconds': int(seconds) if seconds == int(seconds) else seconds}
    maker = MAKERS.get(ask.get('with'))
    if maker is None:
        raise Refused(f"{ask.get('with')} is not something this repository has pictures drawn with.")
    going_by = [{'image': one['path'], **({'role': one['role']} if one.get('role') else {})} for one in ask.get('go_by') or []]
    engine, model = maker[0], maker[1 if going_by else 2]
    if model is None:
        raise Refused('That one only draws after other pictures: give it one to go by, or choose another.')
    entry = {**entry, 'engine': engine, 'quality': ask.get('quality') or entry.get('quality') or 'medium', 'references': going_by}
    entry.pop('model', None)
    if model != tools().paid.MODEL:
        entry['model'] = model
    if engine == 'fal':
        entry.pop('quality')
    if not going_by:
        entry.pop('references')
    return entry


def problems_of(entry: dict, root=ROOT) -> list[str]:
    """What is wrong with a request, found before anything is sent: the paid engine's own checks, and our rule on whose art is sent."""
    art = tools()
    if not entry.get('prompt'):
        return ['Say what it should be, in words.']
    if is_sound(entry):
        seconds = entry['seconds']
        return [] if 0.5 <= seconds <= 30 else [f'{seconds} seconds is not from 0.5 to 30.']
    # How it will be cut is checked here, before it is paid for: two pictures were paid for and then refused (screen note of 23 Dec 2026).
    import ship_picks
    try:
        ship_picks.cut_of(entry)
    except ValueError as why:
        return [f'{why}. Nothing was sent; a session must put the request right.']
    send = config(root).get('send', [])
    unsent = [path for path in art.reference_paths(entry) if not may_send(path, send) or not (Path(root) / path).is_file()]
    if unsent:
        return [f'{path} may not be sent from here, or is not on this PC.' for path in unsent]
    return art.provider(entry).request_problems(entry, art.OWN_ART_ROOTS if root == ROOT else None, root)


def clipped(text: str, most: int = 0) -> str:
    """Text cut to fit a line of the Companion's plan, with an ellipsis where it was cut; text that fits is left whole."""
    most = most or LONGEST_LINE
    return text if len(text) <= most else text[:most - 1].rstrip() + '…'


def plan(said: dict, root=ROOT) -> dict:
    """What a request would make, and the files it would add. Nothing is written."""
    ask, root = said['ask'], Path(root)
    if ask.get('key'):
        file, entry, seeds = next(((file, entry, missing) for file, entry, missing in waiting(root)
                                   if f'{place_of(file, root)}#{entry["name"]}' == ask['key']), (None, None, None))
        if file is None:
            raise Refused('That request has been made already, or is no longer waiting. Look again.')
        home, changed = place_of(file.parent.parent, root), with_settings(entry, ask)
        if ask.get('tries') is not None and (wanted := max(1, min(8, int(ask['tries'])))) != len(seeds):
            # The owner sets how many are made when it is planned: fewer of those not made yet, or new numbers after every one used.
            made_already = [seed for seed in entry.get('seeds', [1]) if seed not in seeds]
            seeds = seeds[:wanted] if wanted < len(seeds) else seeds + numbers(place_of(file.parent.parent, root), entry['name'], wanted - len(seeds), root)
            changed['seeds'] = made_already + seeds
        request, rewrite = place_of(file, root), any(changed.get(key) != entry.get(key) for key in set(changed) | set(entry))
        entry = changed
    else:
        if ask.get('again'):
            home, entry = asked_before(str(ask['again']), ask.get('kind'), root)
        else:
            home, entry = own_request(ask, root)
            taken = {found['name'] for file in request_files(root) for found in entries_of(file)}
            first = entry['name']
            entry['name'] = next(name for name in (first, *(f'{first}-{n}' for n in range(2, 1000))) if name not in taken)
        entry = with_settings(entry, ask)
        seeds = numbers(home, entry['name'], max(1, min(8, int(ask.get('tries') or 2))), root)
        entry['seeds'] = seeds
        request, rewrite = next(path for n in range(1, 1000) if not (root / (path := f"{home}/requests/own-{entry['name']}{'' if n == 1 else f'-{n}'}.json")).exists()), True
    if found := problems_of(entry, root):
        raise Refused(' '.join(found))
    sound = is_sound(entry)
    folder = f"{home}/generated/{entry['name']}"
    files = [f"{folder}/{entry['name']}-{seed}{end}" for seed in seeds for end in (ending(entry), '.json')]
    bad = [path for path in (*files, request) if not PLAIN.fullmatch(path)]
    if bad:
        raise Refused(f'{bad[0]} is no plain name for a file, so a session must make this one.')
    many = f'{len(seeds)} {"sounds" if sound else "pictures"}' if len(seeds) > 1 else ('1 sound' if sound else '1 picture')
    goes = goes_to(entry)
    title = entry.get('title') or entry['name']
    opening = f"{'Make' if sound else 'Have drawn'} {many} of “"
    return {
        'does': [clipped(f"{opening}{clipped(title, LONGEST_LINE - len(opening) - 2)}”."),
                 *(['They are made here, on your processor, beside your game.'] if sound else []),
                 clipped(f"Keep each original and its record in {folder}."),
                 clipped(f"If you then pick one, it can go in as {goes}." if goes else 'It holds several things, so a session cuts the one you pick apart and puts them in.'
                         if (entry.get('art_plan') or {}).get('sheet') else 'Nothing in the mods is named for it yet, so a session puts the one you pick in.')],
        'files': files + ([request] if rewrite else []), 'minutes': SOUND_MINUTES if sound else PICTURE_MINUTES, 'tries': seeds,
        'pick': {'id': art_picks.item_id(entry['name'], 'sound' if sound else 'picture'), 'title': clipped(title)},
        'ask': {'with': ask.get('with'), 'prompt': entry['prompt'], 'width': entry.get('width'), 'height': entry.get('height'),
                'quality': entry.get('quality'), 'go_by': [one['image'] for one in entry.get('references', [])]},
        'own': {'entry': entry, 'seeds': seeds, 'request': request, 'rewrite': rewrite, 'home': home},
    }


# ---- made ----

def keep_request(own: dict, out: Path, root=ROOT) -> None:
    """The request as it was asked, at its place: its own file, or changed in the one it waited in."""
    if not own['rewrite']:
        return
    target = out / own['request']
    # Another request of the same file, made earlier in the same queue, has written it here already: this one changes that.
    entries = entries_of(target if target.is_file() else Path(root) / own['request'])
    at = next((n for n, found in enumerate(entries) if found['name'] == own['entry']['name']), None)
    if at is None:
        entries.append(own['entry'])
    else:
        entries[at] = own['entry']
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(json.dumps(entries, indent=1, ensure_ascii=False) + '\n', encoding='utf-8', newline='\n')


def as_png(data: bytes) -> tuple[bytes, str | None]:
    """A picture as PNG: as it came, or, where a service sent another kind, the same pixels kept losslessly, saying so."""
    if data.startswith(b'\x89PNG'):
        return data, None
    import io
    from PIL import Image
    picture, kept = Image.open(io.BytesIO(data)), io.BytesIO()
    picture.save(kept, 'PNG')
    return kept.getvalue(), f'it came as {picture.format}, SHA-256 {hashlib.sha256(data).hexdigest()}, and is kept as PNG with the same pixels'


def look_at_backgrounds(originals: list[Path]) -> None:
    """The background AI looks at each original, on the processor: the exporter reads its masks by the original's hash."""
    command = [sys.executable, str(HERE / 'clean_backgrounds.py'), 'masks', '--cpu', '--stop-at', '23:59']
    subprocess.run([*command, *(part for path in originals for part in ('--also', str(path)))], check=True, stdout=subprocess.DEVNULL)


def cutaway_card(original: Path, out: Path, entry: dict, pixels: int) -> Path:
    """A try whose request asks for flat magenta windows (art_plan.cut "painted_cutaway"), cut as painted_cutaway.py ships it, so the
    card is the very picture put would ship (17 Dec 2026)."""
    from PIL import Image
    import painted_cutaway
    out.parent.mkdir(parents=True, exist_ok=True)
    with Image.open(original) as master:
        picture, _ = painted_cutaway.picture_of(master, painted_cutaway.width_for(entry, master.size, pixels), painted_cutaway.shut_in_of(entry))
    picture.save(out, optimize=True)
    return out


def made(said: dict, root=ROOT, backgrounds=look_at_backgrounds) -> dict:
    """The pictures that came, kept with their records, and each cut out as it would ship, for the Picks page."""
    import review_cards
    import ship_picks
    art, own, out, show = tools(), said['plan'], Path(said['out']), Path(said['show'])
    entry, seeds, notes, came = own['entry'], own['seeds'], [], []
    folder = out / own['home'] / 'generated' / entry['name']
    folder.mkdir(parents=True, exist_ok=True)
    for answer in said['answers']:
        seed = seeds[answer['try'] - 1]
        if answer.get('problem'):
            notes.append(f"Try {seed} did not come: {answer['problem']}")
            continue
        data, changed = as_png(Path(answer['path']).read_bytes())
        target = folder / f"{entry['name']}-{seed}.png"
        target.write_bytes(data)
        size = art.paid.png_size(data)
        info = {'asked_by': "D'thorga Companion's art and sound plugin, with the owner's own key", 'cost_usd': None, 'cost_is_estimate': True,
                'cost_note': 'what it cost is in the Companion, under what plugins did and in the month\'s sum', 'returned_size': size}
        if size and size != [entry['width'], entry['height']]:
            info['size_note'] = f"asked for {entry['width']}x{entry['height']}, received {size[0]}x{size[1]}"
        if changed:
            info['file_note'] = changed
        record = art.make_paid_record(entry, target, data, seed, Path(root) / own['request'], [Path(root) / path for path in art.reference_paths(entry)], info)
        target.with_suffix('.json').write_text(json.dumps(record, indent=2, ensure_ascii=False), encoding='utf-8')
        came.append((seed, target))
    if not came:
        raise Refused('No picture came. ' + ' '.join(notes))
    keep_request(own, out, root)
    say('The background AI is looking at each, on your processor')
    backgrounds([path for _, path in came])
    plan_ = entry.get('art_plan') or {}
    target = plan_.get('ships_as')
    pixels = plan_.get('pixels') or (SHEET_PIXELS if plan_.get('sheet') else None) or min(record_of(target, root).get('size') or [DEFAULT_PIXELS] if target else [DEFAULT_PIXELS])
    across, up = entry['width'] // math.gcd(entry['width'], entry['height']), entry['height'] // math.gcd(entry['width'], entry['height'])
    tries = []
    for number, (seed, path) in enumerate(came, 1):
        say(f'Cutting out try {seed}', number, len(came))
        show.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(path, show / f'{seed}-original.png')
        try:
            if ship_picks.cut_of(entry) == 'painted_cutaway':
                shown_as = cutaway_card(path, show / f'{seed}.png', entry, pixels)
            else:
                shown_as = review_cards.export(path, show / f'{seed}.png', pixels, f'{across}:{up}', review_cards.holes_of(entry, path), review_cards.ai_off(entry, path))
            note = review_cards.edge_note(shown_as)
        except (Exception, SystemExit) as why:  # it is paid for by now, so whatever the cutting trips on, the picture is kept and offered
            shown_as, note = show / f'{seed}-original.png', 'not cut out: a session must cut it'
            notes.append(f'Try {seed} came and is kept, but could not be cut out: {why}'[:300])
        shown_as.with_suffix('.export.json').unlink(missing_ok=True)  # the record of an export that ships nothing
        tries.append({'id': str(seed), 'label': f'Try {seed}', 'file': shown_as.name, 'note': note,
                      'also': [{'label': 'As it was drawn', 'file': f'{seed}-original.png'}]})
    many = f'{len(came)} of {len(said["answers"])} came' if len(came) < len(said['answers']) else f'{len(came)} came'
    how = 'cut out as they would be in the game' if all(one['file'] == f"{one['id']}.png" for one in tries) else 'but not every one could be cut out'
    return {'said': [f'{many}, {how}.', *notes], 'kind': 'picture', 'tries': tries, **pick_places(entry, root)}


def pick_places(entry: dict, root=ROOT) -> dict:
    """What a pick's card says besides its tries: the file in use, the file they would become, and what it is for."""
    target, plan_ = goes_to(entry), entry.get('art_plan') or {}
    return {'inUse': target if target and (Path(root) / target).is_file() else None, 'slot': target or None, 'context': plan_.get('item') or plan_.get('why') or ''}


def run_sounds(request: Path, until: _dt.datetime) -> None:
    """The runner, on the processor alone and away from the game's cores, as a session starts it."""
    command = [sys.executable, str(ROOT / 'scripts' / 'art-run.py'), 'generate', str(request), '--cpu', '--stop-at', until.isoformat(timespec='seconds')]
    done = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding='utf-8', errors='replace', check=False)
    print(done.stdout[-4000:])
    if done.returncode:
        raise Refused('The sounds were not made: ' + (done.stdout.strip().splitlines() or ['the runner said nothing'])[-1][:400])


def sounds(said: dict, root=ROOT, run=run_sounds) -> dict:
    """The sounds, made here, with their listening aids: one loudness, the highs moved down, and the pictures."""
    import sound_review
    own, out, show = said['plan'], Path(said['out']), Path(said['show'])
    entry, seeds = own['entry'], own['seeds']
    folder = out / own['home'] / 'generated' / entry['name']
    folder.mkdir(parents=True, exist_ok=True)
    show.mkdir(parents=True, exist_ok=True)
    exe = sound_review.find_ffmpeg()
    if exe is None:
        raise Refused('ffmpeg was not found, which prepares every sound: install it with winget install Gyan.FFmpeg')
    tries = []
    with tempfile.TemporaryDirectory(prefix='phobos-sounds-', dir=art_paths.work_root() if art_paths.work_root().is_dir() else None) as temporary:
        # The runner writes beside the request it is given, so it is given a copy: nothing half made is ever in the repository.
        request = Path(temporary, 'requests', Path(own['request']).name)
        request.parent.mkdir()
        request.write_text(json.dumps([{**entry, 'seeds': seeds}], ensure_ascii=False), encoding='utf-8')
        say(f'Making {len(seeds)} sounds on your processor')
        run(request, _dt.datetime.now() + _dt.timedelta(minutes=SOUND_MINUTES - 10))
        masters = [path for seed in seeds if (path := Path(temporary, 'generated', entry['name'], f"{entry['name']}-{seed}.flac")).is_file()]
        if not masters:
            raise Refused('No sound was made. The runner said nothing more.')
        for number, master in enumerate(masters, 1):
            say(f'Measuring and preparing sound {number}', number, len(masters))
            record = json.loads(master.with_suffix('.json').read_text(encoding='utf-8'))
            sound_review.prepare(exe, master, record)
            record['request_file'] = own['request']
            shutil.copyfile(master, folder / master.name)
            (folder / master.name).with_suffix('.json').write_text(json.dumps(record, indent=2, ensure_ascii=False), encoding='utf-8')
            seed, label, review, flags, also = sound_review.pick_try(master)
            for file in (review, *(path for _, path in also)):
                shutil.copyfile(file, show / file.name)
            tries.append({'id': str(seed), 'label': label, 'file': review.name, 'note': flags, 'also': [{'label': words, 'file': path.name} for words, path in also]})
    keep_request(own, out, root)
    return {'said': [f'{len(tries)} of {len(seeds)} sounds made. Each is at one loudness, with a copy whose high notes are moved down.'], 'kind': 'sound',
            'tries': tries, **pick_places(entry, root)}


# ---- putting a pick in ----

def find_request(pick: dict, root=ROOT) -> tuple[Path, dict] | None:
    """The request a picked try is from: the pick's id is its name, and the try is one of its own."""
    files = request_files(root)
    files.sort(key=lambda file: place_of(file, root) != pick.get('from'))
    for file in files:
        for entry in entries_of(file):
            if art_picks.item_id(entry['name'], pick['kind']) == pick['id'] and str(pick['try']) in map(str, entry.get('seeds', [1])) and is_sound(entry) == (pick['kind'] == 'sound'):
                return file, entry
    return None


def sound_spec(entry: dict, seed, specs: list[dict], today=None) -> dict | None:
    """How a picked sound is exported: as its request says (art_plan.export), or as the sound it replaces, without what was cut or
    filtered for that one's own original. None when nobody has said yet."""
    plan_ = entry.get('art_plan') or {}
    told = plan_.get('export')
    if told is None:
        told = next((spec for spec in specs if spec['name'] == plan_.get('replaces') and not spec.get('recording')), None)
        told = told and {key: value for key, value in told.items() if key not in ('cut', 'span', 'filter', 'why', 'picked_by')}
    if told is None or not {'name', 'kind', 'target', 'reference', 'volume'} <= set(told):
        return None
    return {**told, 'picked': today or _dt.date.today().isoformat(), 'candidate': f"{entry['name']}/{entry['name']}-{seed}.flac",
            'why': f"{told.get('why') or ''} The owner's pick on the Companion's Picks page, put in from there.".strip()}


def ready_one(pick: dict, root=ROOT) -> dict:
    """Whether an answered pick can go in by a press, and as which files; why not, in words, when a session must do it."""
    def no(why):
        return {'id': pick['id'], 'can': False, 'why_not': why, 'files': [], 'goes': ''}

    found = find_request(pick, root)
    if found is None:
        return no('Its request was not found here, so a session puts it in.')
    file, entry = found
    master = original(file, entry, pick['try'])
    if not master.is_file() or not master.with_suffix('.json').is_file():
        return no("Its original isn't on this PC.")
    if pick['kind'] == 'sound':
        specs = json.loads((Path(root) / SOUNDS / 'exports.json').read_text(encoding='utf-8'))['exports']
        spec = sound_spec(entry, pick['try'], specs)
        if spec is None:
            return no('Nobody has said yet where in the mods it plays, so a session puts it in.')
        target = spec['target']
        files = [target, record_place(target + '.record.md', root), *(f'{SOUNDS}/{name}' for name in ('exports.json', 'exported.json', 'picks.json'))]
    else:
        import ship_picks
        plan_ = entry.get('art_plan') or {}
        if not plan_.get('ships_as'):
            return no('Its request names no file of a mod, so a session puts it in.')
        target = ship_picks.target_of(entry, str(pick['try']))
        if OF_A_SET.search(target) or not target.endswith('.png'):
            return no('It is one of several pictures made together, so a session puts it in.')
        base = target.removesuffix('.png')
        files = [target, record_place(base + '.export.json', root), record_place(base + '.record.md', root)]
    if bad := [path for path in files if not PLAIN.fullmatch(path)]:
        return no(f'{bad[0]} is no plain name for a file, so a session puts it in.')
    return {'id': pick['id'], 'can': True, 'why_not': '', 'files': files, 'goes': target}


def record_place(path: str, root=ROOT) -> str:
    return place_of(art_paths.record_path(Path(root) / path, root=root, make=False), Path(root).resolve())


def ready(said: dict) -> dict:
    return {'picks': [ready_one(pick) for pick in said['picks']]}


def same_picture(one: Path, other: Path) -> bool:
    from PIL import Image
    with Image.open(one) as first, Image.open(other) as second:
        return first.size == second.size and first.convert('RGBA').tobytes() == second.convert('RGBA').tobytes()


def put_picture(pick: dict, file: Path, entry: dict) -> str:
    """The picked try exported to its place, only if that is the very picture the owner picked."""
    from PIL import Image
    import ship_picks
    import sort_rules
    master = original(file, entry, pick['try'])
    if sort_rules.flagged_in_record(master):
        raise Refused(f"{entry['name']} is too near a picture of somebody else's, so it can't go in.")
    # The size the request names (art_plan.pixels), else the size its card was shown at; the cut is the request's (art_plan.cut).
    with Image.open(pick['path']) as shown_one:
        size = ship_picks.size_of(entry) or min(shown_one.size)
    target = ship_picks.ship(entry, str(pick['try']), place_of(file), master, size)
    if not same_picture(art_paths.landing(target), Path(pick['path'])):
        raise Refused(f"{pick.get('title') or pick['id']} came out other than the picture you picked: it was prepared another way. A session must put this one in.")
    return place_of(target)


def put_sounds(chosen: list[tuple[dict, dict]], out: Path, root=ROOT) -> list[str]:
    """The picked sounds levelled and exported, with their lines in the export list, its record and the list of picks."""
    import export_sound
    import game_sounds
    import sound_review
    folder = Path(root) / SOUNDS
    kept = {name: json.loads((folder / f'{name}.json').read_text(encoding='utf-8')) for name in ('exports', 'exported', 'picks')}
    exe, game = sound_review.find_ffmpeg(), game_sounds._deploy.game_path()
    if exe is None:
        raise Refused('ffmpeg was not found, which prepares every sound: install it with winget install Gyan.FFmpeg')
    said = []
    for pick, entry in chosen:
        specs = kept['exports']['exports']
        spec = sound_spec(entry, pick['try'], specs)
        exported = export_sound.export_one(exe, spec, folder / 'generated', game)
        if bad := export_sound.refusals(spec, exported):
            raise Refused(f"{pick.get('title') or pick['id']} may not go in as it is: {', '.join(bad)}. A session can filter or cut it, or pick another.")
        at = next((n for n, old in enumerate(specs) if old['name'] == spec['name']), None)
        if at is None:
            specs.append(spec)
        else:
            specs[at] = spec
        kept['exported'][spec['name']] = exported
        kept['picks']['picks'].append({'candidate': spec['candidate'], 'picked': spec['picked'], 'use': spec.get('use') or spec['name']})
        said.append(spec['target'])
    for name, data in kept.items():
        target = out / SOUNDS / f'{name}.json'
        target.parent.mkdir(parents=True, exist_ok=True)
        old = (folder / f'{name}.json').read_bytes()
        target.write_text(json.dumps(data, indent=2, ensure_ascii=b'\\u' in old) + '\n', encoding='utf-8', newline='\r\n' if b'\r\n' in old else '\n')
    return said


def put(said: dict, root=ROOT) -> dict:
    """The picks' files, under out. Either all of them can go in, or nothing does."""
    out = Path(said['out']).resolve()
    os.environ[art_paths.OUT_VAR] = str(out)
    placed, sound_ones = [], []
    for number, pick in enumerate(said['picks'], 1):
        say(f"Putting in {pick.get('title') or pick['id']}", number, len(said['picks']))
        state = ready_one(pick, root)
        if not state['can']:
            raise Refused(f"{pick.get('title') or pick['id']}: {state['why_not']}")
        file, entry = find_request(pick, root)
        if pick['kind'] == 'sound':
            sound_ones.append((pick, entry))
        else:
            placed.append(put_picture(pick, file, entry))
    if sound_ones:
        placed += put_sounds(sound_ones, out, root)
    return {'said': [f'In the mod as {path}.' for path in placed]}


VERBS = {'look': look, 'plan': plan, 'made': made, 'sounds': sounds, 'ready': ready, 'put': put}


def main(argv=None) -> int:
    argv = sys.argv[1:] if argv is None else argv
    if len(argv) != 1 or argv[0] not in VERBS:
        print(__doc__)
        return 2
    said = json.loads(sys.stdin.buffer.read().decode('utf-8') or '{}')
    # The tools below print as they work; standard output is for the one answer.
    with contextlib.redirect_stdout(sys.stderr):
        try:
            answer = VERBS[argv[0]](said)
        except Refused as why:
            answer = {'problem': str(why)}
    sys.stdout.buffer.write(json.dumps(answer, ensure_ascii=False).encode('utf-8') + b'\n')
    return 0


if __name__ == '__main__':
    sys.exit(main())
