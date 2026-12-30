"""The stockyard's pictures and the code that prints them hold the same figures (scripts/art/draw_stockyard.py; HeapPictureRule.cs; heavy-lifts.md, HM252)."""
import re
import sys
import unittest
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import draw_stockyard as drawn  # noqa: E402

RULE = (ROOT / 'src' / 'PhobosFramework.Plants' / 'Rules' / 'HeapPictureRule.cs').read_text(encoding='utf-8')


def one(name):
    return float(re.search(rf'\b{name} = ([-0-9.]+)f?[,;]', RULE).group(1))


def row(name):
    return [float(each.strip().rstrip('f')) for each in re.search(rf'\b{name} = \{{([^}}]*)\}}', RULE).group(1).split(',')]


class TheStockyard(unittest.TestCase):
    def test_the_rule_and_the_script_hold_the_same_figures(self):
        self.assertEqual((one('RegionWide'), one('RegionLong')), drawn.REGION)
        self.assertEqual((one('SheetWide'), one('SheetLong')), drawn.SHEET)
        self.assertEqual((one('Gap'), one('PixelsACell')), (drawn.GAP, drawn.CELL))
        self.assertEqual((one('FootWide'), one('FootLong')), drawn.FULL)
        self.assertEqual(list(zip(row('Wide'), row('Long'))), [size[:2] for size in drawn.SIZES])
        self.assertEqual(list(zip(row('BayEast'), row('BayNorth'))), list(drawn.BAYS))

    def test_the_shipped_pictures_are_the_size_the_rule_reads(self):
        for name, size in (('StockyardHeaps_Upright', drawn.SHEET), ('StockyardHeaps_Lying', drawn.SHEET[::-1])):
            for suffix in ('', '_m'):
                with Image.open(drawn.OUT / f'{name}{suffix}.png') as picture:
                    self.assertEqual(picture.size, size)
        for facing in ('north', 'east', 'south', 'west'):
            with Image.open(drawn.OUT / f'Stockyard_{facing}.png') as picture:
                across, down = (drawn.LONG, drawn.WIDE) if facing in ('east', 'west') else (drawn.WIDE, drawn.LONG)
                self.assertEqual((picture.size, picture.mode), ((across * drawn.CELL, down * drawn.CELL), 'RGB'))

    def test_a_heap_stays_inside_its_place_and_is_drawn_the_same_each_time(self):
        for lying in (False, True):
            first, mask = drawn.heap(0, drawn.GRAINS[0], lying)
            again, _ = drawn.heap(0, drawn.GRAINS[0], lying)
            self.assertEqual(first.tobytes(), again.tobytes())
            left, top, right, foot = first.getchannel('A').getbbox()
            self.assertTrue(left > 0 and top > 0 and right < first.width and foot < first.height)
            self.assertEqual(mask.size, first.size)


if __name__ == '__main__':
    unittest.main()
