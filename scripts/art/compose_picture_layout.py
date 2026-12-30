"""Composes a building's layout of parts into one picture, as the game would print it (docs/modding/picture-layouts.md; huge-pictures.md, HM82).

    python scripts/art/compose_picture_layout.py DEFS.xml DEFNAME SHEET.png --out WHOLE.png
        [--pixels 64] [--stage N] [--with UPGRADE] [--when working|idle|STATE]

For the one picture of the whole that the building's graphicData needs (its blueprint and icon), and for looking at a layout, a stage or a state of it with
the game closed. It reads the same XML the game does. The places follow PictureLayoutRule.cs, whose tests are the rule; this is a drawing, never proof of the
game: its light, its shader and what stands beside it are not here.
"""
import argparse
import xml.etree.ElementTree as ET
from pathlib import Path

from PIL import Image

LAYOUT = 'Phobos.Framework.Upgrades.PhobosPictureLayoutExtension'


def numbers(text):
    return tuple(float(each) for each in text.strip().strip('()').split(','))


def building(root, name):
    """A building's ThingDef by its defName, and its own layout."""
    for thing in root.iter('ThingDef'):
        if thing.findtext('defName') == name:
            layout = thing.find(f"modExtensions/li[@Class='{LAYOUT}']")
            if layout is None or layout.find('pieces') is None:
                raise SystemExit(f'{name} has no layout of its own in that file.')
            return thing, layout
    raise SystemExit(f'No ThingDef named {name} in that file.')


def shows(piece, stage=None, fitted=(), when='idle'):
    def names(tag):
        return {each.text for each in piece.findall(f'{tag}/li')}
    return ((stage is None or int(piece.findtext('stage', '0')) <= stage) and names('with') <= set(fitted) and not names('without') & set(fitted)
            and piece.findtext('when', when) == when)


def placed(layout, **state):
    """(part, x, z, width, height, anticlockwise degrees) of each picture that shows, lowest first."""
    parts = {part.findtext('name'): part for part in layout.findall('parts/li')}
    pieces = [piece for piece in layout.findall('pieces/li') if shows(piece, **state)]
    for piece in sorted(pieces, key=lambda each: int(each.findtext('order', '0'))):
        part = parts[piece.findtext('part')]
        (x, z), (dx, dz) = numbers(piece.findtext('at', '(0,0)')), numbers(piece.findtext('step', '(0,0)'))
        width, height = numbers(piece.findtext('size') or part.findtext('size'))
        for copy in range(int(piece.findtext('count', '1'))):
            yield part, x + copy * dx, z + copy * dz, width, height, float(piece.findtext('angle', '0'))


def compose(thing, layout, sheet, pixels, **state):
    """The whole at so many pixels a cell, as large as the building's drawSize."""
    wide, tall = numbers(thing.findtext('graphicData/drawSize'))
    whole = Image.new('RGBA', (round(wide * pixels), round(tall * pixels)))
    scale = sheet.width / numbers(layout.findtext('sheetSize'))[0]
    for part, x, z, width, height, angle in placed(layout, **state):
        left, top, w, h = (each * scale for each in numbers(part.findtext('region')))
        picture = sheet.crop((round(left), round(top), round(left + w), round(top + h))).resize((round(width * pixels), round(height * pixels)), Image.LANCZOS)
        if angle:
            picture = picture.rotate(angle, Image.BICUBIC, expand=True)
        at = (round((wide / 2 + x) * pixels - picture.width / 2), round((tall / 2 - z) * pixels - picture.height / 2))
        layer = Image.new('RGBA', whole.size)
        layer.paste(picture, at)
        whole = Image.alpha_composite(whole, layer)
    return whole


def main():
    asked = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    asked.add_argument('defs', type=Path)
    asked.add_argument('name')
    asked.add_argument('sheet', type=Path)
    asked.add_argument('--out', type=Path, required=True)
    asked.add_argument('--pixels', type=float, default=64, help='pixels a cell (64)')
    asked.add_argument('--stage', type=int, help='as a build in stages with so many standing (all of them)')
    asked.add_argument('--with', dest='fitted', action='append', default=[], metavar='UPGRADE')
    asked.add_argument('--when', default='idle', help='the state it is in (idle)')
    given = asked.parse_args()
    thing, layout = building(ET.parse(given.defs).getroot(), given.name)
    whole = compose(thing, layout, Image.open(given.sheet).convert('RGBA'), given.pixels, stage=given.stage, fitted=given.fitted, when=given.when)
    given.out.parent.mkdir(parents=True, exist_ok=True)
    whole.save(given.out)
    print(f'{given.out}: {whole.width} x {whole.height}')


if __name__ == '__main__':
    main()
