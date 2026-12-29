"""Damage looks and overlays cut to what they show: laid where the game draws them they make the whole canvas's picture again, in every facing
and in a portrait, and every Def and patch places them as its vehicle's layout says."""
import json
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


class LayoutFaults(unittest.TestCase):
    """One small mod with one overlay, its layout and the Def or patch that draws it."""

    def faults(self, kind='Defs', change=lambda xml: xml, drawn=True, waits_for=None):
        with tempfile.TemporaryDirectory() as root:
            textures = Path(root) / 'mods/Mod/Textures/Boat'
            textures.mkdir(parents=True)
            _, place = vl.write_look(whole_look((320, 640), MARKS[0]), textures, 'Boat_Mast', CELL)
            fields = ''.join(f'<{name}>{value}</{name}>' for name, value in vl.fields(place).items())
            if waits_for:
                place['waits_for'] = waits_for
            layout = {'body': {'pixels_a_cell': CELL}, 'overlays': {'Boat_Mast': place}}
            (textures / 'Boat.layout.json').write_text(json.dumps(layout), encoding='utf-8')
            if drawn:
                xml = Path(root) / f'mods/Mod/{kind}/Boat.xml'
                xml.parent.mkdir()
                xml.write_text(change(f'<Defs><graphicData><texPath>Boat/Boat_Mast</texPath>{fields}</graphicData></Defs>'), encoding='utf-8')
            return vl.faults(root)

    def test_an_overlay_in_a_def_or_a_patch_is_held_to_its_layout(self):
        for kind in ('Defs', 'Patches'):
            with self.subTest(kind=kind):
                self.assertEqual(self.faults(kind), [])
                moved = self.faults(kind, lambda xml: xml.replace('<drawOffsetWest>(', '<drawOffsetWest>(1'))
                self.assertEqual(len(moved), 1)
                self.assertIn('drawOffsetWest', moved[0])

    def test_an_overlay_nothing_draws_says_what_it_waits_for(self):
        self.assertEqual(self.faults(drawn=False), ['Boat_Mast: no Def draws it'])
        self.assertEqual(self.faults(drawn=False, waits_for='a sail'), [])
        self.assertIn('no longer say it waits for a sail', self.faults(waits_for='a sail')[0])


class ShippedLooks(unittest.TestCase):
    def test_every_def_places_its_looks_and_overlays_as_its_layout_says(self):
        shipped = {name for _, looks in vl.layouts() for name in looks}
        self.assertLessEqual({'C27J_DamageTail', 'C27J_FireTank', 'Osprey_Hoist'}, shipped)
        self.assertEqual(vl.faults(), [])


if __name__ == '__main__':
    unittest.main()
