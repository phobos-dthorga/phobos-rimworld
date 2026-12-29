"""ship_picks.py: a picked try's record opens with how it was made, read from the try's own record, and it ships at the size and
with the cut its request names. No game art: the pictures are drawn by the test."""
import json
import os
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, 'scripts', 'art'))
import ship_picks  # noqa: E402


class ShipPicksTests(unittest.TestCase):
    def test_each_engine_says_where_it_ran(self):
        local = ship_picks.made_with({'generator': 'ComfyUI 0.41.0, local, FLUX.2 Klein 4B base', 'engine': 'klein-base'})
        self.assertIn("on the owner's own graphics card", local)
        paid = ship_picks.made_with({'generator': 'OpenAI gpt-image-2', 'engine': 'openai'})
        self.assertIn('through a paid image service', paid)
        fal = ship_picks.made_with({'generator': 'Nano Banana Pro, through fal.ai (paid per image)', 'engine': 'fal'})
        self.assertEqual(fal.count('through'), 1)
        self.assertTrue(all(text.endswith('**AI-generated**.') for text in (local, paid, fal)))

    def test_a_record_names_the_pick_the_request_and_both_hashes(self):
        with tempfile.TemporaryDirectory() as work:
            master, target = Path(work) / 'icon-2.png', Path(work) / 'Icon.png'
            master.write_bytes(b'master')
            target.write_bytes(b'target')
            text = ship_picks.record_text('icon', '2', {'art_plan': {'button': 'Do the thing'}, 'references': [{'image': 'x'}]},
                                          'assets/x/requests/r.json', {'engine': 'openai', 'generator': 'OpenAI'}, master, target, 128)
        self.assertTrue(text.startswith('# Icon\n\nMade with OpenAI'))
        self.assertIn('Do the thing. Picked by the owner on the Picks page (try 2)', text)
        self.assertIn('`assets/x/requests/r.json`', text)
        self.assertIn('our own approved art, for style only', text)
        self.assertEqual(text.count('SHA-256'), 2)

    def test_a_kept_second_try_ships_to_its_own_place(self):
        entry = {'art_plan': {'ships_as': 'a/Base.png', 'ships_tries': {'2': 'a/BaseLarge.png'}}}
        self.assertEqual([ship_picks.target_of(entry, pick) for pick in ('1', '2')], ['a/Base.png', 'a/BaseLarge.png'])

    def test_the_exporter_is_told_the_holes_and_the_turning_point(self):
        entry = {'holes': {'2': [[3, 4]]}, 'art_plan': {'ships_as': 'a.png', 'turns_about': [5, 6]}}
        self.assertEqual(ship_picks.extra_arguments(entry, '1'), ['--centre', '5,6'])
        self.assertEqual(ship_picks.extra_arguments(entry, '2'), ['--hole', '3,4', '--centre', '5,6'])

    def test_the_background_ai_is_left_out_only_where_the_request_says(self):
        entry = {'art_plan': {'ships_as': 'a.png', 'ai_off': [1]}}
        self.assertEqual([ship_picks.extra_arguments(entry, pick) for pick in ('1', '2')], [['--ai-off'], []])

    def test_enclosed_white_is_cleared_only_where_the_request_says(self):
        entry = {'art_plan': {'ships_as': 'a.png', 'all_white': [1]}}
        self.assertEqual([ship_picks.extra_arguments(entry, pick) for pick in ('1', '2')], [['--all-white'], []])

    def test_a_request_may_name_the_cuts_edge(self):
        entry = {'art_plan': {'ships_as': 'a.png', 'threshold': 225, 'soft': 60}}
        self.assertEqual(ship_picks.extra_arguments(entry, '1'), ['--threshold', '225', '--soft', '60'])



def painted(path, size=(1024, 1024)):
    """A grey tank on white with one flat magenta window across it, as the paid service draws a cutaway."""
    from PIL import Image, ImageDraw
    path.parent.mkdir(parents=True, exist_ok=True)
    picture = Image.new('RGB', size, 'white')
    draw = ImageDraw.Draw(picture)
    w, h = size
    draw.rectangle((w // 8, h // 8, w * 7 // 8, h * 7 // 8), fill=(70, 80, 70), outline=(20, 20, 20), width=8)
    draw.rectangle((w // 3, h // 2, w * 2 // 3, h * 5 // 8), fill=(255, 0, 255))
    picture.save(path)
    return path


def ring(path):
    """The same master with a round white window in its tank, for a request that names it as a hole."""
    from PIL import Image, ImageDraw
    with Image.open(path) as opened:
        picture = opened.convert('RGB')
    ImageDraw.Draw(picture).ellipse((462, 670, 562, 770), fill='white', outline=(20, 20, 20), width=6)
    picture.save(path)
    return path


class ShipsAsTheRequestSaysTests(unittest.TestCase):
    """A request entry names its size and cut (art_plan.pixels, art_plan.cut), so a pick put in from the Companion ships as a session
    would have shipped it (17 Dec 2026: the tank farm's came out at 128 px with their gauge windows solid)."""

    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name).resolve()
        import painted_cutaway
        self.painted_cutaway = painted_cutaway
        for module in (ship_picks, painted_cutaway):
            patcher = mock.patch.object(module, 'ROOT', self.root)
            patcher.start()
            self.addCleanup(patcher.stop)
        self.master = painted(self.root / 'assets/x/generated/tank/tank-1.png')
        self.master.with_suffix('.json').write_text(json.dumps({'engine': 'openai', 'generator': 'OpenAI'}), encoding='utf-8')

    def entry(self, **plan):
        return {'name': 'tank', 'width': 1024, 'height': 1024, 'art_plan': {'ships_as': 'mods/X/Tank.png', **plan}}

    def test_the_size_and_cut_default_only_when_the_request_names_none(self):
        self.assertEqual((ship_picks.cut_of(self.entry()), ship_picks.size_of(self.entry())), ('sprite', None))
        self.assertEqual(ship_picks.size_of(self.entry(pixels=512)), 512)
        self.assertEqual(ship_picks.size_of(self.entry(pixels=512), 256), 256, '--size still overrides')
        with self.assertRaises(ValueError):
            ship_picks.cut_of(self.entry(cut='scissors'))

    def test_a_cutaway_is_as_wide_as_its_shorter_side_says(self):
        width_for = self.painted_cutaway.width_for
        self.assertEqual(width_for(self.entry(pixels=512), (1024, 1024)), 512)
        self.assertEqual(width_for(self.entry(pixels=1024), (1536, 1024)), 1536, 'the machines\' 3:2 windows ship as they did')
        self.assertEqual(width_for(self.entry(), (1536, 1024)), self.painted_cutaway.DEFAULT_WIDTH)

    def test_a_painted_cutaway_ships_at_its_pixels_with_its_window_clear(self):
        from PIL import Image
        target = ship_picks.ship(self.entry(pixels=512, cut='painted_cutaway'), '1', 'assets/x/requests/r.json', self.master)
        with Image.open(target) as shipped:
            self.assertEqual(shipped.size, (512, 512))
            alpha = shipped.getchannel('A')
            self.assertEqual(alpha.getpixel((256, 290)), 0, 'the magenta window is clear')
            self.assertEqual(alpha.getpixel((5, 5)), 0, 'the white outside is clear')
            self.assertEqual(alpha.getpixel((100, 150)), 255, 'the tank stays')
        record = json.loads((self.root / 'mods/X/Tank.export.json').read_text(encoding='utf-8'))
        self.assertEqual(len(record['spaces']), 1)
        self.assertIn('Cut by `scripts/art/painted_cutaway.py` at 512 px wide', (self.root / 'mods/X/Tank.record.md').read_text(encoding='utf-8'))

    def test_the_picks_card_is_the_very_picture_that_ships(self):
        """bench.py put refuses a pick unless what it ships is the card the owner picked from."""
        from PIL import Image
        import bench
        import review_cards
        entry = self.entry(pixels=512, cut='painted_cutaway')
        card = review_cards.export(self.master, self.root / 'show/1.png', entry)
        target = ship_picks.ship(entry, '1', 'assets/x/requests/r.json', self.master, ship_picks.size_of(entry))
        self.assertTrue(bench.same_picture(card, target))
        with Image.open(card) as shown:
            self.assertEqual(shown.size, (512, 512))

    def test_the_card_of_a_plain_sprite_is_the_very_picture_that_ships(self):
        """29 Dec 2026: the card was drawn from the request's holes and ai_off alone, so a request naming its size, shape, margin, edge or
        turning point had the owner pick from another picture than the one that shipped."""
        import bench
        import review_cards
        plain = review_cards.export(self.master, self.root / 'show/plain.png', self.entry())
        for name, more in {'edges': {'pixels': 96, 'aspect': '2:1', 'margin': 0, 'threshold': 225, 'soft': 60, 'turns_about': [300, 400]},
                           'white': {'pixels': 128, 'all_white': [1], 'ai_off': [1]}}.items():
            with self.subTest(name):
                entry = {**self.entry(**more), 'holes': {'1': [[512, 700]]}}
                card = review_cards.export(ring(self.master), self.root / f'show/{name}.png', entry)
                target = ship_picks.ship(entry, '1', 'assets/x/requests/r.json', self.master)
                self.assertTrue(bench.same_picture(card, target))
                self.assertFalse(bench.same_picture(card, plain), 'what the request says shows on the card')

    def test_a_card_and_a_shipped_sprite_are_cut_with_the_same_words(self):
        """Every setting of the cut, one at a time: the exporter is told the same for a card as for the mod, and told of each."""
        import review_cards
        told = []

        def run(command, **_):
            told.append(command[command.index('--size'):])
            Path(command[3]).parent.mkdir(parents=True, exist_ok=True)
            Path(command[3]).write_bytes(b'cut')
        of_the_plan = ({'pixels': 96}, {'aspect': '3:1'}, {'margin': 0}, {'threshold': 225}, {'soft': 60}, {'turns_about': [5, 6]},
                       {'turns_about': {'1': [7, 8]}}, {'all_white': [1]}, {'ai_off': [1]})
        settings = [*({'art_plan': {'ships_as': 'mods/X/Tank.png', **more}} for more in of_the_plan), {'holes': {'1': [[3, 4]]}}]
        with mock.patch.object(ship_picks.subprocess, 'run', run):
            for more in settings:
                entry = {**self.entry(), 'width': 1536, **more}
                review_cards.export(self.master, self.root / 'show/1.png', entry)
                ship_picks.ship(entry, '1', 'assets/x/requests/r.json', self.master)
                self.assertEqual(told[-2], told[-1], more)
        self.assertEqual(len({tuple(words) for words in told}), len(settings), 'each setting reaches the exporter')
        self.assertIn('3:2', told[4], "the request's own canvas gives the shape")

    def test_a_sprite_ships_at_its_pixels(self):
        from PIL import Image
        target = ship_picks.ship(self.entry(pixels=64), '1', 'assets/x/requests/r.json', self.master)
        with Image.open(target) as shipped:
            self.assertEqual(shipped.size, (64, 64))


    def test_a_picture_drawn_as_two_things_ships_as_its_parts(self):
        """A VLF station's hall and towers are two buildings (the owner's card vlf-tower-passing, 17 Dec 2026): one pick, two pictures,
        each keeping its own rows, laid where they were in the whole; the whole is not shipped."""
        from PIL import Image
        parts = [{'as': 'mods/X/TankTop.png', 'keep': [0, 40], 'canvas': [0, 48]},
                 {'as': 'mods/X/TankFoot.png', 'keep': [40, 64], 'canvas': [32, 64]}]
        target = ship_picks.ship(self.entry(pixels=64, parts=parts), '1', 'assets/x/requests/r.json', self.master)
        self.assertEqual(target, self.root / 'mods/X/TankTop.png')
        self.assertFalse((self.root / 'mods/X/Tank.png').exists())
        self.assertFalse((self.root / 'mods/X/Tank.record.md').exists())
        with Image.open(self.root / 'mods/X/TankTop.png') as top, Image.open(self.root / 'mods/X/TankFoot.png') as foot:
            self.assertEqual((top.size, foot.size), ((64, 48), (64, 32)))
            self.assertEqual(top.getchannel('A').getpixel((32, 44)), 0, 'the top part leaves the foot\'s rows clear')
            self.assertEqual(foot.getchannel('A').getpixel((32, 4)), 0, 'the foot leaves the top\'s rows clear')
            self.assertEqual(top.getchannel('A').getpixel((32, 20)), 255)
            self.assertEqual(foot.getchannel('A').getpixel((32, 12)), 255)
        record = (self.root / 'mods/X/TankFoot.record.md').read_text(encoding='utf-8')
        self.assertTrue(record.startswith('# TankFoot\n'))
        self.assertIn('keeps its rows 40 to 64 on a canvas of its rows 32 to 64', record)
        self.assertTrue((self.root / 'mods/X/TankFoot.export.json').exists())


if __name__ == '__main__':
    unittest.main()
