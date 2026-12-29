"""What the aircraft exporters share: places in cells, black spinners, and a propeller's picture and blur, on made-up pictures."""
from pathlib import Path
import sys
import tempfile
import unittest

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'scripts' / 'art'))
import aircraft_art as art  # noqa: E402

PLANE, BASE, CENTRE = 200, 230, 300


def propeller(folder):
    """A cone with its base at BASE and two level blades at PLANE, on white."""
    picture = Image.new('RGB', (601, 320), 'white')
    draw = ImageDraw.Draw(picture)
    draw.rectangle((40, PLANE - 8, 560, PLANE + 8), fill=(40, 40, 44))
    draw.polygon(((CENTRE, 60), (CENTRE - 60, BASE), (CENTRE + 60, BASE)), fill=(20, 20, 22))
    path = Path(folder) / 'propeller.png'
    picture.save(path)
    return path


class AircraftArt(unittest.TestCase):
    def test_a_place_on_the_pick_becomes_cells_from_the_middle(self):
        mapping = art.Mapping(0.5, {'scale': 2, 'offset': [8, -4], 'canvas': [400, 200]}, 10)
        self.assertEqual(mapping.pixels(100, 50), (108, 46))
        self.assertEqual(mapping.cells(192, 104), (0, 0))
        self.assertEqual(mapping.cells(202, 94), (1, 1), 'right is x up, and nearer the nose is y up')

    def test_only_the_spinner_goes_black(self):
        picture = Image.new('RGB', (100, 100), 'white')
        ImageDraw.Draw(picture).rectangle((30, 20, 70, 90), fill=(200, 200, 210))
        dark = art.darken_spinners(picture, [(50, 20, 50)], 25)
        self.assertLess(max(dark.getpixel((50, 40))), 0.24 * 255, 'dark enough to be outline, never paint')
        self.assertEqual(dark.getpixel((50, 60)), (200, 200, 210), 'the engine behind it keeps its grey')
        self.assertEqual(dark.getpixel((27, 40)), (255, 255, 255), 'the white ground stays white')

    def test_the_hub_lies_at_the_middle_of_the_propellers_picture(self):
        with tempfile.TemporaryDirectory() as folder:
            cut, spinner, measured = art.propeller_cut(propeller(folder), BASE)
        self.assertEqual(measured['centre_x'], CENTRE)
        self.assertTrue(spinner[BASE - 2, CENTRE + 50], 'the cone goes on to its base, past the blades')
        self.assertFalse(spinner[PLANE, CENTRE + 100], 'a blade is no part of the cone')
        whole = art.propeller_picture(cut, CENTRE, PLANE, 0.25, (4, 2), 40)
        self.assertEqual(whole.size, (160, 80))
        solid = np.asarray(whole.getchannel('A')) >= 128
        rows, columns = np.nonzero(solid[:, :40])[0], np.nonzero(solid.any(axis=0))[0]
        self.assertAlmostEqual(rows.mean(), 39.5, delta=1, msg='the blades lie across the middle')
        self.assertAlmostEqual((columns.min() + columns.max()) / 2, 79.5, delta=1)

    def test_a_propeller_too_wide_for_its_canvas_is_refused(self):
        with tempfile.TemporaryDirectory() as folder:
            cut, _, _ = art.propeller_cut(propeller(folder), BASE)
        with self.assertRaises(SystemExit):
            art.propeller_picture(cut, CENTRE, PLANE, 0.25, (2, 2), 40)

    def test_turning_blades_are_a_blur_and_the_cone_stays_crisp(self):
        with tempfile.TemporaryDirectory() as folder:
            cut, spinner, measured = art.propeller_cut(propeller(folder), BASE)
        alpha = np.asarray(art.propeller_spin(cut, spinner, measured['centre_x']).getchannel('A'))
        self.assertEqual(alpha[150, CENTRE], 255)
        self.assertLess(alpha[PLANE, 120], 255 * 0.7)
        self.assertGreater(alpha[PLANE, 60], alpha[PLANE, 200], 'densest toward the tips')

    def test_a_half_painted_pixel_takes_half_the_paint(self):
        grey, mask = Image.new('RGBA', (3, 1), (200, 200, 200, 255)), Image.new('RGBA', (3, 1), (0, 0, 0, 255))
        mask.putpixel((1, 0), (128, 0, 0, 255))
        mask.putpixel((2, 0), (255, 0, 0, 255))
        self.assertEqual([art.tinted(grey, mask, (102, 102, 102)).getpixel((x, 0))[0] for x in range(3)], [200, 139, 80])


if __name__ == '__main__':
    unittest.main()
