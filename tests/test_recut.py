"""Pictures cut again by their outline, and made again from their records (1 Jan 2027), on synthetic paintings."""
import importlib.util
import sys
import unittest
from pathlib import Path

ART = Path(__file__).resolve().parents[1] / 'scripts' / 'art'
READY = all(importlib.util.find_spec(name) for name in ('PIL', 'numpy', 'scipy'))


@unittest.skipUnless(READY, 'needs Pillow, numpy and scipy')
class RecutTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        sys.path.insert(0, str(ART))
        import painted_cutaway
        import recut
        cls.painted_cutaway, cls.recut = painted_cutaway, recut

    @classmethod
    def tearDownClass(cls):
        sys.path.remove(str(ART))

    def painting(self):
        """A grey plate with two white squares ringed by an outline: a hole at 100, 100 and a sheet of paper at 220, 100."""
        from PIL import Image, ImageDraw
        picture = Image.new('RGB', (320, 200), 'white')
        draw = ImageDraw.Draw(picture)
        draw.rectangle((40, 40, 279, 159), fill=(150, 150, 150), outline=(10, 10, 10), width=4)
        for left in (80, 200):
            draw.rectangle((left, 80, left + 40, 120), fill='white', outline=(10, 10, 10), width=4)
        return picture

    def test_outer_keeps_the_white_a_thing_shuts_in_but_the_holes_named(self):
        points = ((5, 5), (100, 100), (220, 100), (60, 60))
        for gaps, holes, expected in (('outlined', (), [0, 0, 0, 255]), ('outer', (), [0, 255, 255, 255]), ('outer', ((100, 100),), [0, 0, 255, 255])):
            alpha = self.painted_cutaway.cut(self.painting(), gaps, holes, spaces=False)[0].getchannel('A')
            self.assertEqual([alpha.getpixel(at) for at in points], expected, (gaps, holes))

    def test_a_picture_keeps_the_frame_its_record_gives_even_past_the_painting(self):
        record = {'size': [180, 120], 'recut': {'gaps': 'outer', 'holes': [[100, 100]], 'frame': [-20, -20, 360, 240]}}
        made = self.recut.redo(record, self.painting())
        self.assertEqual(made.size, (180, 120))
        # Half size, and moved 20 pixels of the painting: the plate runs from 30, 30 to 150, 90.
        self.assertEqual(made.getchannel('A').point(lambda v: 255 if v > 127 else 0).getbbox(), (30, 30, 150, 90))
        self.assertEqual([made.getpixel(at)[3] for at in ((60, 60), (120, 60))], [0, 255])

    def test_an_object_of_a_sheet_is_cut_in_its_old_box(self):
        from PIL import Image
        sheet = Image.new('RGBA', (200, 100), (255, 255, 255, 0))
        sheet.paste((40, 50, 60, 255), (20, 30, 60, 70))
        sheet.paste((90, 50, 60, 255), (120, 30, 180, 70))
        record = {'size': [60, 60], 'square': 2, 'recut': {'gaps': 'own', 'sheet': {'grid': [2, 1], 'box': [120, 30, 180, 70], 'size': 60, 'square': True}}}
        made = self.recut.redo(record, sheet)
        self.assertEqual((made.size, made.getchannel('A').getbbox(), made.getpixel((30, 30))), ((60, 60), (0, 10, 60, 50), (90, 50, 60, 255)))


if __name__ == '__main__':
    unittest.main()
