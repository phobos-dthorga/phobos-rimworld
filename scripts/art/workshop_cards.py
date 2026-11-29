"""Draw a mod's Workshop page pictures from a list: a painted scene or a screenshot, with the words laid on by script, never generated.

    python scripts/art/workshop_cards.py workshop/PhobosFramework/cards.json            draw every card into the list's folder
    python scripts/art/workshop_cards.py workshop/PhobosFramework/cards.json --out DIR  draw them somewhere else, to look first

The owner's choice of 30 Nov 2026 for the Workshop pages: pictures first, text behind, paid pictures mixed with what we have, hosted
from the public repository. A card list names each picture's layout, its source and its words, so the whole set is drawn again at
every release in seconds and a page's pictures never go stale. Three layouts:

- header: a wide scene with the house crest, "D'thorga", the mod's name and a line, on a dark band at the left;
- section: a wide scene with a headline and a line at the bottom left, as the guide's banners and the mods' previews have;
- shot: a screenshot from the owner's game, cropped to a box, with a headline on a dark band above it.

Paintings are written as JPEG (smaller, no loss you can see in a painting) and screenshots as PNG (the game's lettering stays sharp).
The house layout's colours and fonts are make_preview.py's (Windows' Arial; agent default for the owner to change). Every picture gets a
record beside it naming its sources by hash. Game-free: a next game's pages use the same list with their own pictures. Needs Pillow.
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
        source = ROOT / card['source']
        layout = card['layout']
        image = header(card, source, crest) if layout == 'header' else section(card, source) if layout == 'section' else shot(card, source)
        target = folder / (card['name'] + ('.png' if layout == 'shot' else '.jpg'))
        if layout == 'shot':
            image.save(target, optimize=True)
        else:
            image.save(target, quality=88, optimize=True, progressive=True)
        sources = [f"- `{card['source']}`: SHA-256 `{sha(source)}`"]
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
