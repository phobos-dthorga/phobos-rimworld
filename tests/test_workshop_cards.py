"""Vehicle cards draw paint and parts from the supplied source pictures."""
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'scripts' / 'art'))
import review_cards
import workshop_cards


class WorkshopVehicleCardsTests(unittest.TestCase):
    def test_paint_overlay_and_source_records(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            folder = root / 'mods/PhobosVehicles/Textures/Phobos/Vehicles/Truck'
            folder.mkdir(parents=True)
            Image.new('RGBA', (2, 2), (200, 200, 200, 255)).save(folder / 'Body_south.png')
            Image.new('RGBA', (2, 2), (255, 0, 0, 255)).save(folder / 'Body_southm.png')
            overlay = Image.new('RGBA', (2, 2), (0, 0, 0, 0))
            overlay.putpixel((1, 1), (0, 0, 255, 255))
            overlay.save(folder / 'Load_south.png')
            spec = {'folder': 'Truck', 'facing': 'south', 'layers': ['Body', 'Load'],
                    'colours': [[255, 0, 0], [255, 255, 255]]}
            with patch.object(review_cards, 'VEHICLES', folder.parent), patch.object(workshop_cards, 'ROOT', root):
                picture = workshop_cards.vehicle_icon(spec)
                sources = workshop_cards.card_sources({'layout': 'grid', 'tiles': [{'vehicle': spec}]})
            self.assertEqual(picture.getpixel((0, 0)), (200, 0, 0, 255))
            self.assertEqual(picture.getpixel((1, 1)), (0, 0, 255, 255))
            self.assertEqual(len(sources), 3)
            self.assertTrue(any(name.endswith('Body_southm.png') for name in sources))

    def test_part_outside_body_remains_visible(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            folder = root / 'mods/PhobosVehicles/Textures/Phobos/Vehicles/Plane'
            folder.mkdir(parents=True)
            Image.new('RGBA', (4, 4), (200, 200, 200, 255)).save(folder / 'Body_south.png')
            Image.new('RGBA', (2, 2), (0, 0, 255, 255)).save(root / 'part.png')
            spec = {'folder': 'Plane', 'facing': 'south', 'layers': ['Body'],
                    'colours': [[255, 255, 255], [255, 255, 255]],
                    'components': [{'path': 'part.png', 'centre': [0, 0.5], 'size': [0.5, 0.5]}]}
            with patch.object(review_cards, 'VEHICLES', folder.parent), patch.object(workshop_cards, 'ROOT', root):
                picture = workshop_cards.vehicle_icon(spec)
                sources = workshop_cards.card_sources({'layout': 'grid', 'tiles': [{'vehicle': spec}]})
            self.assertEqual(picture.size, (5, 4))
            self.assertEqual(picture.getpixel((0, 1)), (0, 0, 255, 255))
            self.assertIn('part.png', sources)


if __name__ == '__main__':
    unittest.main()
