"""draw_patterns.py: a floor drawn from its request is the same picture when it is put in, opaque, and its record says the colours are from
a generated picture. No game art: the source is drawn by the test."""
import json
import os
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import draw_patterns  # noqa: E402
import ship_picks  # noqa: E402

FLOORS = ROOT / 'assets/phobos-submarines/requests/floor-patterns.json'


class DrawPatternsTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name).resolve()
        self.generated = self.root / 'assets/things/generated'
        (self.generated / 'boards').mkdir(parents=True)
        picture = Image.new('RGB', (100, 80), (30, 20, 10))
        for row in range(4):
            picture.paste((150, 100, 50), (0, row * 20 + 2, 100, row * 20 + 20))
        picture.save(self.generated / 'boards/boards-1.png')
        (self.generated / 'boards/boards-1.json').write_text(json.dumps({'engine': 'openai', 'generator': 'OpenAI, through its API'}), encoding='utf-8')
        self.entry = {'name': 'floor', 'title': 'A floor', 'seeds': [1, 2], 'art_plan': {
            'cut': 'pattern', 'pixels': 64, 'ships_as': 'mods/Thing/Textures/Floor.png',
            'pattern': {'kind': 'planks', 'tile': [32, 32], 'width': 8, 'length': 32, 'grain': 1, 'from': {'picture': 'boards/boards-1.png'},
                        'colours': {'plank': 60, 'seam': 0}},
            'tries': {'1': {'says': 'Narrow', 'pattern': {}}, '2': {'says': 'Broad', 'pattern': {'width': 16}}}}}

    def test_a_try_changes_only_what_it_says_and_an_undescribed_one_is_refused(self):
        self.assertEqual([draw_patterns.description(self.entry, pick)['width'] for pick in (1, 2)], [8, 16])
        with self.assertRaisesRegex(ValueError, 'no try 3 is described'):
            draw_patterns.description(self.entry, 3)

    def test_a_tile_fills_the_floor_opaque_or_is_refused(self):
        floor = draw_patterns.floor(self.entry, 1, self.generated)
        self.assertEqual((floor.size, floor.getchannel('A').getextrema()), ((64, 64), (255, 255)))
        self.entry['art_plan']['pixels'] = 48
        with self.assertRaisesRegex(ValueError, 'a whole number of times'):
            draw_patterns.floor(self.entry, 1, self.generated)

    def test_a_pick_goes_in_as_the_very_picture_offered_with_its_source_disclosed(self):
        master = draw_patterns.make(self.entry, 2, self.generated, 'assets/things/requests/r.json')
        records = self.root / 'records'
        records.mkdir()
        with mock.patch.object(draw_patterns, 'ROOT', self.root), mock.patch.object(ship_picks, 'ROOT', self.root), \
                mock.patch.object(draw_patterns.art_paths, 'record_path', lambda path: records / Path(path).name):
            target = ship_picks.ship(self.entry, '2', 'assets/things/requests/r.json', master)
            self.assertEqual(target.read_bytes(), master.read_bytes())
            text = (records / 'Floor.record.md').read_text(encoding='utf-8')
            self.assertTrue(text.startswith('# Floor\n\nDrawn by script from a pattern description; its colours and its grain are taken from `boards-1`'))
            self.assertIn('**AI-generated**', text)
            self.assertIn('(try 2: Broad)', text)
            self.entry['art_plan']['pattern']['seed'] = 9  # changed since it was offered: not what the owner picked
            with self.assertRaisesRegex(ValueError, 'no longer draws the picture that was offered'):
                ship_picks.ship(self.entry, '2', 'assets/things/requests/r.json', master)

    def test_the_audit_knows_a_drawn_pattern_from_the_opening_of_its_record(self):
        from phobos_modkit import artaudit
        source = self.generated / 'boards/boards-1.png'
        landed = self.root / 'Floor.png'
        landed.write_bytes(b'floor')
        text = draw_patterns.record_text(self.entry, 1, 'r.json', landed, landed, source)
        self.assertEqual(artaudit.classify(text, artaudit.kinds_of(artaudit.load_config(ROOT)))[0], 'pattern')

    def test_her_floors_are_described_at_the_scale_used_now(self):
        for entry in json.loads(FLOORS.read_text(encoding='utf-8')):
            with self.subTest(entry['name']):
                plan = entry['art_plan']
                self.assertEqual(plan['pixels'], draw_patterns.TERRAIN_CELL * draw_patterns.TERRAIN_CELLS)
                self.assertEqual(ship_picks.cut_of(entry), draw_patterns.CUT)
                self.assertEqual(sorted(plan['tries']), sorted(map(str, entry['seeds'])))
                for pick in plan['tries']:
                    if pick in plan.get('ships_tries', {}) or pick == '1':
                        self.assertTrue((ROOT / ship_picks.target_of(entry, pick)).is_file())

    def test_a_floor_chosen_by_a_card_never_says_it_was_picked_on_the_picks_page(self):
        self.entry['art_plan']['chosen_by'] = "The owner's answer to a card"
        landed = self.root / 'Floor.png'
        landed.write_bytes(b'floor')
        text = draw_patterns.record_text(self.entry, 1, 'r.json', landed, landed, self.generated / 'boards/boards-1.png')
        self.assertIn("The owner's answer to a card. The request", text)
        self.assertNotIn('Picks page', text)


if __name__ == '__main__':
    unittest.main()
