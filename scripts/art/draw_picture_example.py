"""Draws the picture example's two textures by script (examples/DthorgaPictureExample; docs/modding/picture-layouts.md): its sheet of parts, and the one
picture of the whole composed from the layout in its own Defs.

    python scripts/art/draw_picture_example.py [--out FOLDER]

They are plain test parts, not art: flat shapes with an outline, each with its name's letter on it, so a part in the wrong place or cut from the wrong region is
seen at once. No image service or model is used. A shipped unit's parts are painted under assets/AGENTS.md; nothing here goes into a shipped mod.
"""
import argparse
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import compose_picture_layout as layouts  # noqa: E402

EXAMPLE = ROOT / 'examples' / 'DthorgaPictureExample'
NAME = 'DthorgaPictureExample_Kiln'
LINE = (28, 26, 26, 255)
S = 4  # drawn so much larger, then made smaller, for smooth edges


def part(draw, name, box):
    """One part inside its region, by name: a body, a lighter upper side and an outline, then its letter."""
    left, top, right, bottom = box
    wide, tall = right - left, bottom - top
    body, light = {'shell': ((132, 126, 120, 255), (168, 162, 154, 255)), 'tyre': ((88, 90, 96, 255), (132, 136, 142, 255)),
                   'pier': ((150, 144, 132, 255), (182, 176, 164, 255)), 'feed': ((104, 120, 108, 255), (138, 156, 142, 255)),
                   'hoodCold': ((128, 92, 74, 255), (162, 122, 98, 255)), 'hoodLit': ((128, 92, 74, 255), (162, 122, 98, 255)),
                   'chimney': ((112, 112, 118, 255), (150, 150, 158, 255)), 'pipe': ((176, 146, 64, 255), (214, 184, 98, 255))}[name]
    if name == 'shell':  # no line at its ends, where the next length joins it
        draw.rectangle(box, fill=body)
        draw.rectangle((left, top + tall * 0.12, right, top + tall * 0.34), fill=light)
        for edge in (top, bottom - 4 * S):
            draw.rectangle((left, edge, right, edge + 4 * S), fill=LINE)
        draw.rectangle((left + wide * 0.48, top, left + wide * 0.52, bottom), fill=LINE)
    else:
        draw.rounded_rectangle(box, radius=min(wide, tall) * 0.16, fill=body, outline=LINE, width=4 * S)
        draw.rectangle((left + wide * 0.16, top + tall * 0.1, right - wide * 0.16, top + tall * 0.24), fill=light)
    if name.startswith('hood'):
        mouth = (left + wide * 0.28, top + tall * 0.5, right - wide * 0.28, top + tall * 0.84)
        draw.ellipse(mouth, fill=(255, 150, 40, 255) if name == 'hoodLit' else (44, 40, 40, 255), outline=LINE, width=4 * S)
        if name == 'hoodLit':
            draw.ellipse((left + wide * 0.38, top + tall * 0.6, right - wide * 0.38, top + tall * 0.8), fill=(255, 232, 130, 255))
    letter = {'hoodCold': 'C', 'hoodLit': 'L'}.get(name, name[0].upper())
    draw.text((left + wide * (0.25 if name == 'shell' else 0.5), top + tall * (0.36 if name.startswith('hood') else 0.55)), letter, fill=LINE, anchor='mm',
              font=ImageFont.load_default(size=min(wide, tall) * 0.34))


def sheet(layout):
    width, height = (round(each) for each in layouts.numbers(layout.findtext('sheetSize')))
    drawn = Image.new('RGBA', (width * S, height * S))
    draw = ImageDraw.Draw(drawn)
    for each in layout.findall('parts/li'):
        left, top, wide, tall = (value * S for value in layouts.numbers(each.findtext('region')))
        part(draw, each.findtext('name'), (left, top, left + wide - 1, top + tall - 1))
    return drawn.resize((width, height), Image.LANCZOS)


def main():
    asked = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    asked.add_argument('--out', type=Path, default=EXAMPLE / 'Textures' / 'DthorgaPictureExample')
    asked.add_argument('--example', type=Path, default=EXAMPLE)
    given = asked.parse_args()
    thing, layout = layouts.building(ET.parse(given.example / 'Defs' / 'Kiln.xml').getroot(), NAME)
    given.out.mkdir(parents=True, exist_ok=True)
    parts = sheet(layout)
    parts.save(given.out / 'KilnParts.png')
    layouts.compose(thing, layout, parts, 64).save(given.out / 'KilnWhole.png')
    print(f'Drew KilnParts.png and KilnWhole.png in {given.out}')


if __name__ == '__main__':
    main()
