"""Ship the owner's picked tries of a request into the mods, each with its record (27 Nov 2026: replaces a ship script per batch).

    python scripts/art/ship_picks.py REQUEST.json NAME=TRY [NAME=TRY ...] [--size PIXELS] [--note NAME="extra sentence"]

Each pick ships where its request entry's art_plan.ships_as says, exported by scripts/art/export_sprite.py (the background AI looked
at every try when review_cards.py drew its card), with a record under assets/records that opens with how the picture was made, read
from the try's own record (its generator and engine), so a local, OpenAI or fal try each says what it is. A try the near-copy check
flagged against others' art is refused (sort_rules.flagged_in_record). Pictures only; sounds ship through export_sound.py.

**A card is cut here too** (29 Dec 2026): review_cards.py and bench.py draw the picture the owner picks from with cut_out and size_of below,
so whatever a request says of its cut is on the card and in the mod alike. A new key of the kind goes in extra_arguments and nowhere else.

A request entry may say more about how its tries ship (3 Dec 2026): "holes" per try; art_plan.turns_about,
the point of the picture the game turns it about, which becomes the sprite's middle ({"1": [x, y]} where each try has its own);
art_plan.ai_off, the tries whose cut-out the background AI spoils ([1]); and art_plan.ships_tries, {"2": path}, where one try ships
somewhere else than ships_as because the owner kept two.

A request entry says how big it ships and how it is cut (17 Dec 2026, after the tank farm's picks came out at 128 px with their gauge
windows solid): art_plan.pixels, along the shorter side (the size bench.py already drew its card at), and art_plan.cut, "sprite" (the
sprite exporter, the default) or "painted_cutaway" (scripts/art/painted_cutaway.py: flat magenta windows and the white outside made clear,
by colour alone). --size overrides art_plan.pixels; with neither, a sprite ships at DEFAULT_PIXELS and a cutaway at painted_cutaway's own
default width. So a pick put in from D'thorga Companion comes out as a session would have made it.
"""
import argparse
import hashlib
import json
import math
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import sort_rules  # noqa: E402


DEFAULT_PIXELS = 128  # A sprite's shorter side when neither --size nor art_plan.pixels says.
SHEET_PIXELS = 512  # A sheet of several objects is shown larger than one sprite, or none of them could be judged. cut_sheet.py ships it.
# How a picked try may be cut, as art_plan.cut names it; the first is the default. 'ai' is cut_sheet.py's word for the sprite exporter's cut.
# 'pattern' cuts nothing: the try is drawn from its description (draw_patterns.py).
CUTS = ('sprite', 'painted_cutaway', 'ai', 'pattern')


def cut_of(entry: dict) -> str:
    """How an entry's tries are cut: art_plan.cut, else a sprite. An unknown cut is refused rather than shipped another way."""
    cut = (entry.get('art_plan') or {}).get('cut') or CUTS[0]
    if cut not in CUTS:
        raise ValueError(f"{entry.get('name')}: art_plan.cut {cut!r} is none of {', '.join(CUTS)}")
    return cut


def size_of(entry: dict, given: int | None = None) -> int | None:
    """The pixels an entry ships at along its shorter side: `given`, else art_plan.pixels; None when neither says, so each cut takes its
    own default."""
    pixels = given or (entry.get('art_plan') or {}).get('pixels')
    return int(pixels) if pixels else None


def card_size(entry: dict, given: int | None = None) -> int | None:
    """The pixels an entry's card is drawn at along its shorter side: what it ships at, or SHEET_PIXELS for a sheet that names no size."""
    return size_of(entry, given) or (SHEET_PIXELS if (entry.get('art_plan') or {}).get('sheet') else None)


def aspect_of(entry: dict) -> str:
    """The shape an entry's sprite is padded to, width:height. The request's own canvas gives it (28 Nov 2026: a 3:2 board shipped square
    without it); a building whose shape no canvas the generator offers can hold (a 3 by 1 drying rack, 12 Dec 2026) names its own in
    art_plan.aspect."""
    w, h = int(entry.get('width', 1)), int(entry.get('height', 1))
    return str((entry.get('art_plan') or {}).get('aspect') or f'{w // math.gcd(w, h)}:{h // math.gcd(w, h)}')


def sha(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def made_with(try_record: dict) -> str:
    """The record's opening: how the try was made, from its own record."""
    generator = try_record.get('generator') or try_record.get('engine') or 'an unrecorded generator'
    paid = try_record.get('engine') in ('openai', 'fal')
    if 'through' in generator:  # the generator already says where it ran (fal's does)
        return f'Made with {generator}: **AI-generated**.'
    where = 'through a paid image service' if paid else "on the owner's own graphics card"
    return f'Made with {generator}, {where}: **AI-generated**.'


def record_text(name: str, pick: str, entry: dict, request: str, try_record: dict, master: Path, target: Path, size: int,
                note: str = '') -> str:
    plan = entry.get('art_plan') or {}
    what = plan.get('button') or entry.get('title') or name
    refs = entry.get('references') or []
    ref_line = (' Its references were our own approved art, for style only; no game or other author\'s art was uploaded or used.'
                if refs else '')
    cut = ('by its white alone, as the background AI spoilt its outline' if pick in map(str, plan.get('ai_off', []))
           else 'after the background AI had looked at the master')
    lines = [f'# {target.stem}', '',
             f'{made_with(try_record)} {what}. Picked by the owner {plan.get("picked", "on the Picks page")} (try {pick}). The request is `{request}`.'
             f'{ref_line}{(" " + note) if note else ""} Exported by `scripts/art/export_sprite.py` at {size} px {cut}, by '
             '`scripts/art/ship_picks.py`. The master and its record go to the `art-masters` branch, the other tries to `art-references`.',
             '',
             f'- Master: `{master.stem}`, SHA-256 `{sha(master)}`',
             f'- `{target.name}`: SHA-256 `{sha(target)}` (see its export.json)']
    return '\n'.join(lines) + '\n'


def target_of(entry: dict, pick: str) -> str:
    """Where a try ships: its own place in art_plan.ships_tries, else art_plan.ships_as."""
    plan = entry['art_plan']
    return plan.get('ships_tries', {}).get(pick, plan['ships_as'])


def extra_arguments(entry: dict, pick: str) -> list[str]:
    """What the exporter is told besides the size and shape: the try's holes, and the point the game turns the picture about."""
    out = [part for x, y in entry.get('holes', {}).get(pick, []) for part in ('--hole', f'{x},{y}')]
    about = (entry.get('art_plan') or {}).get('turns_about')
    if about := about.get(pick) if isinstance(about, dict) else about:
        out += ['--centre', f'{about[0]},{about[1]}']
    if pick in map(str, (entry.get('art_plan') or {}).get('ai_off', [])):
        out.append('--ai-off')
    # A pale or polished thing on white (the boron line's machines, 1 Jan 2027): its outline says where it ends, not how bright it is.
    if (entry.get('art_plan') or {}).get('gaps') == 'outlined':
        out.append('--outlined')
    # A picture whose lattice and wires enclose white the background AI leaves (the first VLF station, 17 Dec 2026) names its tries in all_white.
    if pick in map(str, (entry.get('art_plan') or {}).get('all_white', [])):
        out.append('--all-white')
    # Where the white cut's own edge settings leave a pale rim on thin lines (the same station's wires), the request names its own; and a
    # long building that must reach both ends of its cells names its margin (the dry dock gate, 19 Dec 2026: 0).
    for key in ('threshold', 'soft', 'margin'):
        if (value := (entry.get('art_plan') or {}).get(key)) is not None:
            out += [f'--{key}', str(value)]
    return out


def cut_out(entry: dict, pick: str, master: Path, target: Path, size: int | None = None) -> None:
    """Has the sprite exporter cut one try to `target` as its request says: the one place both a card and a shipped sprite are cut."""
    subprocess.run([sys.executable, str(HERE / 'export_sprite.py'), str(master), str(target), '--size', str(size_of(entry, size) or DEFAULT_PIXELS),
                    '--aspect', aspect_of(entry), *extra_arguments(entry, pick)], check=True, stdout=subprocess.DEVNULL)


def ship(entry: dict, pick: str, request: str, master: Path, size: int | None = None, note: str = '') -> Path:
    """Exports one picked try to where it ships, cut as its entry says, with its record. `size` overrides art_plan.pixels. The files land
    where art_paths.landing says; the place is returned."""
    if (entry.get('art_plan') or {}).get('pieces'):
        raise ValueError(f"{entry['name']}: a sheet of several pieces is shipped by scripts/art/cut_sheet.py, one file each")
    if cut_of(entry) == 'pattern':
        import draw_patterns  # imports this module, so it is imported only when needed
        return draw_patterns.ship(entry, pick, request, master, note)
    size = size_of(entry, size)
    if cut_of(entry) == 'painted_cutaway':
        import painted_cutaway  # imports this module, so it is imported only when needed
        return painted_cutaway.ship(entry, pick, request, master, size)[0]
    size = size or DEFAULT_PIXELS
    target = ROOT / target_of(entry, pick)
    landed = art_paths.landing(target)
    landed.parent.mkdir(parents=True, exist_ok=True)
    cut_out(entry, pick, master, target, size)
    try_record = json.loads(master.with_suffix('.json').read_text(encoding='utf-8'))
    text = record_text(entry['name'], pick, entry, request, try_record, master, landed, size, note)
    base = target.with_suffix('')
    art_paths.record_path(base.with_name(base.name + '.record.md')).write_text(text, encoding='utf-8')
    if parts := (entry.get('art_plan') or {}).get('parts'):
        return split_parts(parts, target, landed, text)
    return target


def split_parts(parts: list, target: Path, landed: Path, text: str) -> Path:
    """Cuts a shipped picture into the parts its request names, for a building the game draws as two things (the VLF stations' hall
    and towers, 17 Dec 2026): each part keeps the rows `keep` ([top, bottom), shipped pixels) of the whole, clear elsewhere, on the rows
    `canvas` of it, so the parts laid where they were make the whole again. Each part gets the whole's record, with a line saying which
    rows it keeps; the whole, its record and its export record are taken away, as nothing draws it. The first part's place is returned."""
    from PIL import Image
    with Image.open(landed) as opened:  # closed before the whole is taken away
        whole = opened.convert('RGBA')
    export = art_paths.record_path(target.with_suffix('.export.json'))
    for part in parts:
        (top, bottom), (c_top, c_bottom) = part['keep'], part['canvas']
        piece = Image.new('RGBA', (whole.width, c_bottom - c_top), (0, 0, 0, 0))
        piece.paste(whole.crop((0, top, whole.width, bottom)), (0, top - c_top))
        place = ROOT / part['as']
        out = art_paths.landing(place)
        out.parent.mkdir(parents=True, exist_ok=True)
        piece.save(out)
        stem = place.with_suffix('')
        own = text.replace(f'# {target.stem}\n', f'# {place.stem}\n', 1).replace(f'- `{target.name}`: SHA-256 `{sha(landed)}`',
                                                                              f'- `{place.name}`: SHA-256 `{sha(out)}`')
        own += (f'\nCut by `ship_picks.py` from the whole, `{target.relative_to(ROOT).as_posix()}`, which is not shipped: this part keeps '
                f'its rows {top} to {bottom} on a canvas of its rows {c_top} to {c_bottom}.\n')
        art_paths.record_path(stem.with_name(stem.name + '.record.md')).write_bytes(own.encode('utf-8'))  # LF on every system, as git keeps it
        if export.exists():
            made = json.loads(export.read_text(encoding='utf-8'))
            made.update(target=part['as'], target_sha256=sha(out), size=list(piece.size), cut_from=made.get('target'), keeps_rows=[top, bottom],
                        canvas_rows=[c_top, c_bottom])
            art_paths.record_path(place.with_suffix('.export.json')).write_bytes((json.dumps(made, indent=2) + '\n').encode('utf-8'))
    base = target.with_suffix('')
    for gone in (landed, art_paths.record_path(base.with_name(base.name + '.record.md')), export):
        gone.unlink(missing_ok=True)
    return ROOT / parts[0]['as']


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('request')
    parser.add_argument('picks', nargs='+', metavar='NAME=TRY')
    parser.add_argument('--size', type=int, help=f"pixels along the shorter side; by default the entry's art_plan.pixels, else {DEFAULT_PIXELS}")
    parser.add_argument('--note', action='append', default=[], metavar='NAME=TEXT', help='a sentence added to that pick\'s record')
    args = parser.parse_args(argv)
    request_file = Path(args.request).resolve()
    request = request_file.relative_to(ROOT).as_posix()
    entries = {e['name']: e for e in json.loads(request_file.read_text(encoding='utf-8'))}
    notes = dict(n.split('=', 1) for n in args.note)
    generated = request_file.parent.parent / 'generated'
    for pick_arg in args.picks:
        name, pick = pick_arg.split('=', 1)
        entry = entries[name]
        master = generated / name / f'{name}-{pick}.png'
        if flags := sort_rules.flagged_in_record(master):
            print(f'refused {master.name}: near-copy flag against {", ".join(f["source"] for f in flags)}')
            return 1
        target = ship(entry, pick, request, master, args.size, notes.get(name, ''))
        print('shipped', target.relative_to(ROOT).as_posix())
    return 0


if __name__ == '__main__':
    sys.exit(main())
