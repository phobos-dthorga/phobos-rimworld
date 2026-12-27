#!/usr/bin/env python3
"""The cable hut's stand-in (Signals and Society 0.558.0; docs/development/world-lines.md, WL29): the small brick hut beside our own VLF station's
hall, cut out of the shipped picture and laid on a square canvas. It goes once the owner picks a picture of assets/phobos-radio/requests/cable-hut-paid.json,
which ships under the same name.

    python assets/phobos-radio/cut_cable_hut.py
"""
from pathlib import Path

from PIL import Image

REPOSITORY = Path(__file__).resolve().parents[2]
THINGS = 'PhobosRadioFramework/Common/Textures/Phobos/Radio/Things'
SOURCE = REPOSITORY / 'mods' / THINGS / 'VlfStationHall.png'
TARGET = REPOSITORY / 'mods' / THINGS / 'CableHut.png'
# The hut in the station's picture, its outline included and the cable to the hall left out (read from the picture's clear pixels).
BOX = (724, 252, 816, 385)
SIDE = 256
FILLS = 0.94


def main():
    hut = Image.open(SOURCE).convert('RGBA').crop(BOX)
    # The last few pixels of the cable from the hall, left of the hut's wall.
    pixels = hut.load()
    for y in range(hut.height):
        for x in range(CABLE_ENDS):
            if y >= CABLE_TOP:
                pixels[x, y] = (0, 0, 0, 0)
    hut = hut.crop(hut.getbbox())
    scale = SIDE * FILLS / max(hut.size)
    hut = hut.resize((round(hut.width * scale), round(hut.height * scale)), Image.LANCZOS)
    canvas = Image.new('RGBA', (SIDE, SIDE), (0, 0, 0, 0))
    canvas.paste(hut, ((SIDE - hut.width) // 2, (SIDE - hut.height) // 2))
    canvas.save(TARGET)
    print(f'wrote {TARGET.relative_to(REPOSITORY)}')


# Where the cable's end stands in the cut: this many columns, from this row down.
CABLE_ENDS, CABLE_TOP = 5, 92

if __name__ == '__main__':
    main()
