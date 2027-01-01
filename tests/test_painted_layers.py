"""The building windows' paintings and the layers lifted off map pictures (3 Dec 2026), on synthetic pictures."""
import importlib.util
import sys
import unittest
from pathlib import Path

ART = Path(__file__).resolve().parents[1] / 'scripts' / 'art'
READY = all(importlib.util.find_spec(name) for name in ('PIL', 'numpy', 'scipy'))


@unittest.skipUnless(READY, 'needs Pillow, numpy and scipy')
class PaintedLayerTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        sys.path.insert(0, str(ART))
        import lift_layer
        import painted_cutaway
        cls.lift_layer, cls.painted_cutaway = lift_layer, painted_cutaway

    @classmethod
    def tearDownClass(cls):
        sys.path.remove(str(ART))

    def test_spaces_and_the_outside_are_cut_clear_and_small_white_paint_stays(self):
        from PIL import Image, ImageDraw
        picture = Image.new('RGB', (300, 200), 'white')
        draw = ImageDraw.Draw(picture)
        draw.rectangle((20, 20, 279, 179), fill=(150, 80, 60), outline=(10, 10, 10), width=3)
        draw.rectangle((60, 40, 119, 159), fill=(255, 0, 255))
        draw.rectangle((200, 60, 239, 99), fill='white')  # Shut in by the machine: outside, seen between a pipe and a wall.
        draw.rectangle((180, 120, 184, 124), fill='white')  # A small gap, between a pump's feet.
        draw.rectangle((150, 120, 154, 124), fill=(244, 244, 244))  # A shine on a rivet is never quite white.
        cut, spaces = self.painted_cutaway.cut(picture)
        self.assertEqual(spaces, [(60, 40, 120, 160)])
        alpha = cut.getchannel('A')
        self.assertEqual([alpha.getpixel(at) for at in ((5, 5), (90, 100), (220, 80), (182, 122), (152, 122), (140, 60))], [0, 0, 0, 0, 255, 255])
        self.assertEqual(self.painted_cutaway.shares(spaces[0], picture.size), [0.2, 0.2, 0.2, 0.6])

    def test_a_gap_is_told_from_a_shine_by_the_outline_round_it(self):
        from PIL import Image, ImageDraw
        picture = Image.new('RGB', (600, 400), (254, 254, 253))
        draw = ImageDraw.Draw(picture)
        draw.rectangle((0, 100, 450, 300), fill=(150, 150, 150), outline=(10, 10, 10), width=4)
        draw.rectangle((0, 150, 300, 158), fill='white')  # The shine along a pipe that runs off the picture's edge.
        draw.rectangle((100, 200, 160, 212), fill='white')  # A shine in the middle of the metal.
        draw.rectangle((250, 190, 330, 260), fill=(254, 254, 253), outline=(10, 10, 10), width=4)  # A gap onto the background.
        picture.paste((150, 150, 150), (0, 104, 4, 150))
        picture.paste((150, 150, 150), (0, 159, 4, 297))
        entry = {'art_plan': {'gaps': 'outlined'}}
        alpha = self.painted_cutaway.picture_of(picture, None, self.painted_cutaway.shut_in_of(entry))[0].getchannel('A')
        self.assertEqual([alpha.getpixel(at) for at in ((60, 154), (130, 206), (200, 280), (290, 225), (590, 10))], [255, 255, 255, 0, 0])

    def test_an_outline_loses_the_white_it_fades_into_and_keeps_what_lies_within(self):
        from PIL import Image
        import cut_sheet
        # Paper, the outline's fade, the outline, and a pale body: what an enlarged edge looks like.
        across = [254] * 10 + [220, 150, 90] + [15] * 5 + [235] * 30 + [15] * 5 + [90, 150, 220] + [254] * 10
        picture = Image.new('RGB', (len(across), 40), 'white')
        for x, light in enumerate(across):
            picture.paste((light,) * 3, (x, 0, x + 1, 40))
        cut = self.painted_cutaway.cut(picture, 'outlined')[0]
        edge, outline, body = (cut.getpixel((x, 20)) for x in (11, 15, 30))
        self.assertTrue(0 < edge[3] < 255 and max(edge[:3]) <= 90, edge)
        self.assertEqual((outline, body), ((15, 15, 15, 255), (235, 235, 235, 255)))
        # A sheet with its own transparency: the glow goes, and the soft edge takes the colour of the solid one.
        glow = Image.new('RGBA', (60, 60), (255, 255, 255, 0))
        glow.paste((240, 240, 240, 20), (10, 10, 50, 50))
        glow.paste((240, 240, 240, 140), (19, 19, 41, 41))
        glow.paste((30, 40, 50, 255), (20, 20, 40, 40))
        mended = cut_sheet.solid_edged(glow)
        self.assertEqual((mended.getpixel((12, 12))[3], mended.getpixel((19, 30))[:3], mended.getpixel((30, 30))), (0, (30, 40, 50), (30, 40, 50, 255)))
        self.assertTrue(0 < mended.getpixel((19, 30))[3] < 255)

    def test_a_sheet_falls_apart_into_its_objects_and_a_piece_can_be_notched(self):
        from PIL import Image, ImageDraw
        import cut_sheet
        sheet = Image.new('RGBA', (400, 200), (0, 0, 0, 0))
        draw = ImageDraw.Draw(sheet)
        # The first crosses the line between the squares, and a crumb of it lies close by; the second is alone.
        draw.rectangle((40, 60, 210, 139), fill=(90, 90, 92, 255))
        draw.rectangle((215, 90, 220, 95), fill=(200, 120, 60, 255))
        draw.ellipse((280, 60, 359, 139), fill=(150, 80, 60, 255))
        first, second = cut_sheet.objects(sheet, 2, 1)
        self.assertEqual((first.size, second.size), ((181, 80), (80, 80)))
        notched = cut_sheet.without(second, (0.5, 0.4, 0.5, 0.2))
        self.assertEqual((notched.getpixel((60, 40))[3], notched.getpixel((20, 40))[3]), (0, 255))
        self.assertEqual(cut_sheet.sized(first, 64, True).size, (64, 64))
        # A valve with its lever up: the square's middle falls on its pipe, three quarters down.
        valve = cut_sheet.sized(Image.new('RGBA', (100, 80), (90, 90, 92, 255)), 100, 160, 0.75)
        self.assertEqual((valve.size, valve.getbbox()), ((160, 160), (30, 20, 130, 100)))
        self.assertIsNone(cut_sheet.objects(Image.new('RGBA', (100, 50), (0, 0, 0, 0)), 2, 1)[0])

    def test_what_lies_in_a_box_lifts_off_and_goes_back_as_it_was(self):
        from PIL import Image, ImageChops, ImageDraw
        picture = Image.new('RGB', (200, 200), (70, 70, 72))
        draw = ImageDraw.Draw(picture)
        for x in range(70, 130, 12):
            for y in range(110, 170, 12):
                draw.ellipse((x, y, x + 13, y + 13), fill=(215, 210, 205), outline=(30, 28, 26))
        empty, layer = self.lift_layer.lift(picture, (60, 100, 145, 185), (60, 20, 145, 90))
        self.assertEqual(max(empty.getextrema()[0]), 70)
        self.assertEqual(layer.getchannel('A').getpixel((100, 50)), 0)
        self.assertEqual(layer.getchannel('A').getpixel((100, 140)), 255)
        again = empty.copy()
        again.paste(layer, (0, 0), layer)
        # A soft rim may differ a little; nothing else may.
        self.assertLess(max(high for _, high in ImageChops.difference(again, picture).getextrema()), 60)


if __name__ == '__main__':
    unittest.main()
