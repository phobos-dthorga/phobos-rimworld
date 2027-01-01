"""Draws the heaps of the boron line's machines on the map: the boric acid and the glass of the roasting furnace, and the glass and the charcoal of the hydride line.

    python scripts/art/draw_boron_heaps.py

By script, in the manner of the leaching tank's (draw_leaching_heaps.py, which draws each lump), on pictures as large as each building's own.
"""
import hashlib
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import art_paths  # noqa: E402
import draw_leaching_heaps as lumps  # noqa: E402

POWDER = (((204, 210, 214), (244, 246, 246)), ((196, 203, 209), (236, 239, 240)))
GLASS = (((138, 176, 178), (206, 230, 228)), ((128, 166, 172), (190, 220, 222)))
CHARCOAL = (((30, 30, 32), (62, 62, 66)), ((36, 34, 34), (76, 74, 76)))
# For each heap: its building's size, its box in the building's picture, its piece's radius and corners, and its colours, as the leaching tank's are written.
HEAPS = {
    'RoastingFurnace_Acid': ((768, 512), ((22, 163, 136, 300), 4.2, (6, 8), POWDER, 'the boric acid in the hopper of the roasting furnace')),
    'RoastingFurnace_Glass': ((768, 512), ((611, 168, 743, 345), 9.5, (4, 6), GLASS, 'the boron glass in the tray of the roasting furnace')),
    'HydrideLine_Glass': ((512, 512), ((54, 372, 115, 445), 6.5, (4, 6), GLASS, 'the boron glass in a hopper of the hydride line')),
    'HydrideLine_Charcoal': ((512, 512), ((140, 372, 201, 445), 6.5, (5, 7), CHARCOAL, 'the charcoal in a hopper of the hydride line')),
}


def main():
    for name, (size, spec) in HEAPS.items():
        out = lumps.THINGS / f'{name}.png'
        lumps.heap(name, spec, size).save(out, optimize=True)
        art_paths.record_path(out.with_name(f'{name}.record.md')).write_text(
            f'# {name}\n\nDrawn by `scripts/art/draw_boron_heaps.py`, every shape from that script: no AI and no other picture. It is {spec[-1]}, on the map.\n\n'
            f'- `{out.name}`: SHA-256 `{hashlib.sha256(out.read_bytes()).hexdigest()}`\n', encoding='utf-8')
        print('drew', out)
    return 0


if __name__ == '__main__':
    sys.exit(main())
