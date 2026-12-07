"""Draw a mod's Workshop page pictures from a list: a painted scene or a screenshot, with the words laid on by script, never generated.

    python scripts/art/workshop_cards.py workshop/PhobosFramework/cards.json            draw every card into the list's folder
    python scripts/art/workshop_cards.py workshop/PhobosFramework/cards.json --out DIR  draw them somewhere else, to look first

The owner's choice of 30 Nov 2026 for the Workshop pages: pictures first, text behind, paid pictures mixed with what we have, hosted
from the public repository. A card list names each picture's layout, its source and its words, so the whole set is drawn again at
every release in seconds and a page's pictures never go stale. Three layouts:

- header: a wide scene with the house crest, "D'thorga", the mod's name and a line, on a dark band at the left;
- section: a wide scene with a headline and a line at the bottom left, as the guide's banners and the mods' previews have;
- shot: a screenshot from the owner's game, cropped to a box, with a headline on a dark band above it;
- grid: many features in one picture (the owner's request of 8 Dec 2026, "dense information"): a headline, then tiles of an icon,
  a label and a short line each, `columns` across (default 3). Icons are the mods' own textures or night-run icons. A vehicle tile
  may name its RimWorld paint colours, layers and attached pictures; the existing review-card painter applies its paint mask;
- facts: big figures with a label under each (counts, ranges, tie-ins), `columns` across (default 4), on the dark band.

Words drawn into a picture cannot be searched or translated, so every grid and facts card's words are also written as text on the
page (agent default, the reason the owner chose "pictures first, text behind" on 30 Nov 2026).

Paintings are written as JPEG (smaller, no loss you can see in a painting) and screenshots as PNG (the game's lettering stays sharp).
The house layout's colours and fonts are make_preview.py's (Windows' Arial; agent default for the owner to change). Every picture gets a
record beside it naming its sources by hash. Other games can use the other layouts with their own pictures; their vehicle paint
would need its own adapter. Needs Pillow.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw

import make_preview as house

ROOT = Path(__file__).resolve().parents[2]
WIDTH = 1270  # Twice the width Steam draws a description's picture at (about 635), so it stays sharp on dense screens.
HEADER_HEIGHT = 430
SECTION_HEIGHT = 400
BAND = (10, 12, 14)


def sha(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def left_shade(image: Image.Image, reach: float = 0.62, darkest: int = 215) -> Image.Image:
    """Darken the left part, most at the edge and nothing past <reach> of the width, so words can sit there."""
    width, height = image.size
    overlay = Image.new('RGBA', image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    end = int(width * reach)
    for x in range(end):
        draw.line((x, 0, x, height), fill=BAND + (int(darkest * (1 - x / end) ** 1.4),))
    return Image.alpha_composite(image, overlay)


def bottom_shade(image: Image.Image, start: float = 0.5, darkest: int = 230) -> Image.Image:
    width, height = image.size
    overlay = Image.new('RGBA', image.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    top = int(height * start)
    for y in range(top, height):
        draw.line((0, y, width, y), fill=BAND + (int(darkest * (y - top) / max(1, height - top)),))
    return Image.alpha_composite(image, overlay)


def words(draw, at, text, size, bold=True, fill=house.INK, anchor='ls'):
    face = house.font(['arialbd.ttf', 'DejaVuSans-Bold.ttf'] if bold else ['arial.ttf', 'DejaVuSans.ttf'], size)
    draw.text(at, text, font=face, fill=fill, anchor=anchor, stroke_width=house.OUTLINE_WIDTH + 1, stroke_fill=house.OUTLINE)


def header(card: dict, source: Path, crest: Path | None) -> Image.Image:
    image = left_shade(bottom_shade(house.cover(Image.open(source).convert('RGBA'), (WIDTH, HEADER_HEIGHT)), 0.7, 160))
    x = 44
    if crest is not None:
        mark = Image.open(crest).convert('RGBA')
        side = HEADER_HEIGHT - 80
        mark = mark.resize((side, side), Image.LANCZOS)
        image.alpha_composite(mark, (24, 40))
        x = 24 + side + 18
    draw = ImageDraw.Draw(image)
    middle = HEADER_HEIGHT // 2
    words(draw, (x + 2, middle - 52), house.HOUSE, 34, fill=house.ACCENT)
    words(draw, (x, middle + 20), card['title'], 72)
    if card.get('line'):
        words(draw, (x + 2, middle + 70), card['line'], 30, bold=False, fill=house.SUB_INK)
    return image.convert('RGB')


def section(card: dict, source: Path) -> Image.Image:
    image = bottom_shade(house.cover(Image.open(source).convert('RGBA'), (WIDTH, SECTION_HEIGHT)))
    draw = ImageDraw.Draw(image)
    bottom = SECTION_HEIGHT - 34
    if card.get('line'):
        words(draw, (40, bottom), card['line'], 30, bold=False, fill=house.SUB_INK)
        bottom -= 50
    words(draw, (38, bottom), card['headline'], 58)
    return image.convert('RGB')


def shot(card: dict, source: Path) -> Image.Image:
    picture = Image.open(source).convert('RGB')
    if card.get('box'):
        picture = picture.crop(tuple(card['box']))
    height = round(picture.height * WIDTH / picture.width)
    picture = picture.resize((WIDTH, height), Image.LANCZOS)
    band = 84 if card.get('headline') else 0
    image = Image.new('RGB', (WIDTH, height + band), BAND)
    image.paste(picture, (0, band))
    if band:
        draw = ImageDraw.Draw(image)
        words(draw, (34, band - 26), card['headline'], 46)
        if card.get('line'):
            words(draw, (WIDTH - 34, band - 28), card['line'], 26, bold=False, fill=house.SUB_INK, anchor='rs')
    return image


TILE_HEIGHT = 250
FACT_HEIGHT = 170
TOP = 96


def band_with_headline(card: dict, height: int) -> tuple[Image.Image, ImageDraw.ImageDraw]:
    image = Image.new('RGB', (WIDTH, height), BAND)
    draw = ImageDraw.Draw(image)
    draw.line((34, TOP - 18, WIDTH - 34, TOP - 18), fill=house.ACCENT[:3], width=2)
    words(draw, (34, TOP - 34), card['headline'], 46)
    if card.get('line'):
        words(draw, (WIDTH - 34, TOP - 36), card['line'], 26, bold=False, fill=house.SUB_INK, anchor='rs')
    return image, draw


def vehicle_icon(spec: dict) -> Image.Image:
    """Use RimWorld's existing paint-mask renderer, then place the shipped parts."""
    import review_cards

    folder, facing = spec['folder'], spec.get('facing', 'south')
    colours = tuple(spec['colours'])
    layers = spec['layers']
    picture = review_cards.tinted(folder, layers[0], colours, facing)
    for layer in layers[1:]:
        overlay = review_cards.tinted(folder, layer, colours, facing)
        if overlay.size != picture.size:
            overlay = overlay.resize(picture.size, Image.Resampling.LANCZOS)
        picture.alpha_composite(overlay)
    components = spec.get('components', [])
    if components:
        # Attachment positions and sizes are supplied in the source picture's
        # own coordinate system. Expand the canvas if a part extends past it.
        width, height = picture.size
        placed = []
        for part in components:
            overlay = Image.open(ROOT / part['path']).convert('RGBA')
            overlay = overlay.resize((round(width * part['size'][0]), round(height * part['size'][1])), Image.Resampling.LANCZOS)
            if part.get('rotate'):
                overlay = overlay.rotate(part['rotate'], expand=True, resample=Image.Resampling.BICUBIC)
            x = round(width * part['centre'][0] - overlay.width / 2)
            y = round(height * part['centre'][1] - overlay.height / 2)
            placed.append((overlay, x, y))
        left = min([0] + [x for _, x, _ in placed])
        top = min([0] + [y for _, _, y in placed])
        right = max([width] + [x + part.width for part, x, _ in placed])
        bottom = max([height] + [y + part.height for part, _, y in placed])
        canvas = Image.new('RGBA', (right - left, bottom - top))
        canvas.alpha_composite(picture, (-left, -top))
        for part, x, y in placed:
            canvas.alpha_composite(part, (x - left, y - top))
        picture = canvas
    return picture


def grid(card: dict) -> Image.Image:
    tiles = card['tiles']
    columns = card.get('columns', 3)
    rows = -(-len(tiles) // columns)
    image, draw = band_with_headline(card, TOP + rows * TILE_HEIGHT + 20)
    width = (WIDTH - 68) // columns
    icon_side = 128
    for index, tile in enumerate(tiles):
        x = 34 + (index % columns) * width
        y = TOP + (index // columns) * TILE_HEIGHT
        draw.rounded_rectangle((x + 6, y + 6, x + width - 6, y + TILE_HEIGHT - 6), 14, fill=(22, 26, 30), outline=(48, 54, 60), width=2)
        middle = x + width // 2
        if tile.get('vehicle') or tile.get('icon'):
            icon = vehicle_icon(tile['vehicle']) if tile.get('vehicle') else Image.open(ROOT / tile['icon']).convert('RGBA')
            icon.thumbnail((icon_side, icon_side), Image.LANCZOS)
            image.paste(icon, (middle - icon.width // 2, y + 18 + (icon_side - icon.height) // 2), icon)
        words(draw, (middle, y + 18 + icon_side + 40), tile['label'], 30, anchor='ms')
        if tile.get('line'):
            words(draw, (middle, y + 18 + icon_side + 76), tile['line'], 22, bold=False, fill=house.SUB_INK, anchor='ms')
    return image


def facts(card: dict) -> Image.Image:
    items = card['facts']
    columns = card.get('columns', 4)
    rows = -(-len(items) // columns)
    image, draw = band_with_headline(card, TOP + rows * FACT_HEIGHT + 10)
    width = (WIDTH - 68) // columns
    for index, fact in enumerate(items):
        middle = 34 + (index % columns) * width + width // 2
        y = TOP + (index // columns) * FACT_HEIGHT
        words(draw, (middle, y + 86), fact['figure'], 72, fill=house.ACCENT, anchor='ms')
        words(draw, (middle, y + 130), fact['label'], 26, bold=False, fill=house.SUB_INK, anchor='ms')
    return image


def card_sources(card: dict) -> list[str]:
    if card['layout'] == 'grid':
        sources = []
        for tile in card['tiles']:
            if tile.get('vehicle'):
                spec = tile['vehicle']
                base = Path('mods/PhobosVehicles/Textures/Phobos/Vehicles') / spec['folder']
                for layer in spec['layers']:
                    for suffix in ('.png', 'm.png'):
                        path = base / (layer + '_' + spec.get('facing', 'south') + suffix)
                        if (ROOT / path).is_file():
                            sources.append(path.as_posix())
                sources.extend(part['path'] for part in spec.get('components', []))
                sources.extend(spec.get('references', []))
            elif tile.get('icon'):
                sources.append(tile['icon'])
        return sources
    if card['layout'] == 'facts':
        return []
    return [card['source']]


DRAWN = {'grid': grid, 'facts': facts}
SHARP = ('shot', 'grid', 'facts')  # Lettering and icons stay sharp as PNG.


RECORD = """# {name}

**{made}** Laid out by script (`scripts/art/workshop_cards.py`, {date}) for a Workshop page, from `{list}`: layout `{layout}`. Its words
were laid on by script in Windows' Arial, never generated. Sources:

{sources}
- `{file}`: SHA-256 `{sha}`
"""


def draw(listing: Path, out: Path | None = None, date: str = '') -> list[Path]:
    spec = json.loads(listing.read_text(encoding='utf-8'))
    folder = out or (listing.parent / spec.get('folder', 'images'))
    folder.mkdir(parents=True, exist_ok=True)
    crest = ROOT / spec['crest'] if spec.get('crest') else None
    written = []
    for card in spec['cards']:
        layout = card['layout']
        if layout in DRAWN:
            image = DRAWN[layout](card)
        else:
            source = ROOT / card['source']
            image = header(card, source, crest) if layout == 'header' else section(card, source) if layout == 'section' else shot(card, source)
        target = folder / (card['name'] + ('.png' if layout in SHARP else '.jpg'))
        if layout in SHARP:
            image.save(target, optimize=True)
        else:
            image.save(target, quality=88, optimize=True, progressive=True)
        sources = [f"- `{path}`: SHA-256 `{sha(ROOT / path)}`" for path in card_sources(card)] or ['- none: drawn from the words in the card list']
        if layout == 'header' and crest is not None:
            sources.append(f"- `{spec['crest']}`: SHA-256 `{sha(crest)}`")
        target.with_suffix('.record.md').write_text(RECORD.format(
            name=card['name'], made=card.get('made') or spec.get('made') or 'Made from the sources below.', date=date or 'drawn again at each release', list=listing.relative_to(ROOT).as_posix(), layout=layout,
            sources='\n'.join(sources), file=target.name, sha=sha(target)), encoding='utf-8', newline='\n')
        written.append(target)
    return written


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('listing', help='a cards.json beside a mod\'s page')
    parser.add_argument('--out', help='draw into this folder instead of the list\'s own')
    parser.add_argument('--date', default='', help='the date for the records')
    args = parser.parse_args(argv)
    for path in draw(Path(args.listing).resolve(), Path(args.out) if args.out else None, args.date):
        print(path)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
