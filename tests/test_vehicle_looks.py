"""Damage looks cut to their own marks: laid where the game draws them they make the whole canvas's picture again, in every facing and in a
portrait, and every Def places its looks as its vehicle's layout says."""
from pathlib import Path
import sys
import tempfile
import unittest

from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'scripts' / 'art'))
import vehicle_looks as vl  # noqa: E402

CELL = 32
CANVASES = {'wider than long, as the C-27J': (34, 27), 'longer than wide, as the Osprey': (19, 21), 'a long truck': (4, 11), 'square': (12, 12)}
# Marks as shares of the canvas: a wing, a nacelle, a small gear door, the tail, a cockpit
MARKS = [(0.02, 0.4, 0.45, 0.5), (0.6, 0.2, 0.64, 0.6), (0.42, 0.48, 0.44, 0.55), (0.3, 0.86, 0.7, 0.97), (0.45, 0.05, 0.56, 0.16)]


def whole_look(canvas, share):
    """Uneven marks on an empty canvas, so a turn, a mirror or a shift of one pixel shows."""
    look = Image.new('RGBA', canvas, (0, 0, 0, 0))
    left, top, right, bottom = (round(part * side) for part, side in zip(share, canvas * 2))
    draw = ImageDraw.Draw(look)
    draw.rectangle((left, top, right - 1, bottom - 1), fill=(20, 18, 16, 90))
    draw.rectangle((left, top, left + 2, top + 5), fill=(250, 0, 0, 255))
    draw.line((left, bottom - 1, right - 1, top), fill=(0, 200, 0, 255))
    return look


def portrait_scale(look, vehicle, horizontal):
    """Vehicle Framework's VehicleDef.ScaleDrawRatio on a square portrait: the pixels it gives each cell of an overlay's width."""
    size = look[::-1] if horizontal else look
    width, height = size[0] / vehicle[0], size[1] / vehicle[1]
    return (width if width < height else height * size[0] / size[1]) / size[0]


class CutLooks(unittest.TestCase):
    def cuts(self):
        for title, cells in CANVASES.items():
            canvas = (cells[0] * CELL, cells[1] * CELL)
            for share in MARKS:
                with self.subTest(vehicle=title, marks=share), tempfile.TemporaryDirectory() as folder:
                    look = whole_look(canvas, share)
                    _, place = vl.write_look(look, Path(folder), 'Look', CELL)
                    pictures = {}
                    for facing in vl.ev.FACINGS:
                        with Image.open(Path(folder) / f'Look_{facing}.png') as picture:
                            pictures[facing] = picture.convert('RGBA')
                    yield cells, canvas, look, place, pictures

    def test_a_cut_look_lies_where_the_whole_one_did_in_every_facing(self):
        for _, canvas, look, place, pictures in self.cuts():
            turned = canvas[::-1]
            east = look.transpose(Image.ROTATE_270)
            wanted = {'north': (look, canvas), 'east': (east, turned), 'south': (look.transpose(Image.ROTATE_180), canvas),
                      'west': (east.transpose(Image.FLIP_LEFT_RIGHT), turned)}
            pictures['west'] = pictures['east'].transpose(Image.FLIP_LEFT_RIGHT)   # Vehicle Framework mirrors east for west
            for facing, (whole, size) in wanted.items():
                again = vl.laid(pictures[facing], place, size, CELL, facing)
                self.assertEqual(again.tobytes(), whole.tobytes(), facing)

    def test_a_portrait_scales_a_cut_look_as_it_scaled_the_whole_one(self):
        for cells, _, _, place, _ in self.cuts():
            for horizontal in (False, True):
                self.assertAlmostEqual(portrait_scale(tuple(place['draw_size']), cells, horizontal), portrait_scale(cells, cells, horizontal), 5)

    def test_sides_are_in_steps_and_the_marks_have_room_round_them(self):
        for _, _, _, _, pictures in self.cuts():
            for picture in pictures.values():
                self.assertEqual((picture.width % vl.STEP, picture.height % vl.STEP), (0, 0))
                left, top, right, bottom = picture.getchannel('A').getbbox()
                self.assertGreaterEqual(min(left, top, picture.width - right, picture.height - bottom), 8)

    def test_a_canvas_off_the_grid_and_an_empty_look_are_refused(self):
        with tempfile.TemporaryDirectory() as folder:
            with self.assertRaises(ValueError):
                vl.write_look(whole_look((202, 300), MARKS[0]), Path(folder), 'Look', CELL)
            with self.assertRaises(ValueError):
                vl.write_look(Image.new('RGBA', (64, 64), (0, 0, 0, 0)), Path(folder), 'Look', CELL)


class ShippedLooks(unittest.TestCase):
    def test_every_def_places_its_looks_as_its_layout_says(self):
        self.assertTrue(list(vl.layouts()), 'no layout with damage looks was found')
        self.assertEqual(vl.faults(), [])


if __name__ == '__main__':
    unittest.main()
