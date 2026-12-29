"""bench.py: what D'thorga Companion's art and sound plugin asks of this repository. Pictures here are drawn by the test; nothing is sent."""
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import art_paths  # noqa: E402
import bench  # noqa: E402

SUNBURST = 'openai/gpt-image-2.6-sunburst'


def drawn(path, size=(1024, 1024), colour=(90, 60, 40)):
    """A dark shape on white, as a service returns one."""
    path.parent.mkdir(parents=True, exist_ok=True)
    picture = Image.new('RGB', size, 'white')
    ImageDraw.Draw(picture).ellipse((size[0] // 5, size[1] // 5, size[0] * 4 // 5, size[1] * 4 // 5), fill=colour)
    picture.save(path)
    return path


class Repository(unittest.TestCase):
    """A repository of a few made-up files, laid out as this one is."""

    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name).resolve()
        shutil.copytree(ROOT / 'config', self.root / 'config', ignore=lambda _, names: [name for name in names if name != 'art-audit.json'])
        self.write('config/art.json', {
            'schemaVersion': 1, 'program': 'scripts/art/bench.py', 'send': ['assets', 'mods'], 'waiting': ['assets/kettles/requests/left.json'],
            'sets': [{'id': 'kettles', 'title': 'Kettles', 'assets': 'assets/kettles', 'textures': 'mods/Kettles/Textures/Own'}], 'styles': []})
        drawn(self.root / 'mods/Kettles/Textures/Pot.png', (96, 64))
        self.write('assets/records/Kettles/Textures/Pot.export.json', {
            'target': 'mods/Kettles/Textures/Pot.png', 'source': 'assets/kettles/generated/pot/pot-1.png', 'size': [96, 64], 'tool': 'export_sprite.py: cut'})
        self.write('assets/kettles/requests/left.json', [
            {'name': 'kettle', 'title': 'The kettle', 'engine': 'openai', 'width': 1024, 'height': 1024, 'quality': 'medium', 'seeds': [1, 2], 'prompt': 'A kettle.',
             'references': [{'image': 'mods/Kettles/Textures/Pot.png', 'role': 'our pot'}], 'art_plan': {'item': 'the kettle', 'ships_as': 'mods/Kettles/Textures/Kettle.png'}},
            {'name': 'icon', 'engine': 'klein-base', 'width': 1024, 'height': 1024, 'seeds': [1], 'prompt': 'An icon.'}])
        self.write('assets/phobos-sounds/exports.json', {'note': '', 'exports': [
            {'name': 'Whistle', 'use': 'the kettle whistling', 'candidate': 'old/old-1.flac', 'kind': 'oneshot', 'target': 'mods/Kettles/Sounds/Whistle.ogg',
             'reference': 'Metal_Drop', 'offset_db': -6, 'volume': 25, 'filter': 'lowpass=f=8000', 'why': 'Old.'}]})

    def write(self, path, data):
        place = self.root / path
        place.parent.mkdir(parents=True, exist_ok=True)
        place.write_text(json.dumps(data), encoding='utf-8')
        return place

    def ask(self, **more):
        return {'kind': 'picture', 'title': 'A copper lid', 'set': 'kettles', 'style': 'item', 'with': SUNBURST, 'prompt': 'A lid.', 'width': 1024, 'height': 1024,
                'pixels': 64, 'tries': 2, 'quality': 'medium', 'go_by': [{'path': 'mods/Kettles/Textures/Pot.png', 'role': 'our pot'}], **more}

    def plan(self, **more):
        return bench.plan({'ask': self.ask(**more)}, self.root)


class LookTests(Repository):
    def test_a_request_left_waiting_is_shown_whole_and_one_for_the_graphics_card_says_it_waits(self):
        found = [bench.shown(file, entry, missing, ['assets', 'mods'], self.root) for file, entry, missing in bench.waiting(self.root)]
        self.assertEqual([(one['title'], one['with'], one['tries'], one['goes']) for one in found],
                         [('The kettle', SUNBURST, 2, 'mods/Kettles/Textures/Kettle.png'), ('icon', None, 1, '')])
        self.assertEqual(found[0]['why_not'], '')
        self.assertIn('graphics card', found[1]['why_not'])

    def test_it_waits_no_longer_once_its_tries_are_there(self):
        for seed in (1, 2):
            drawn(self.root / f'assets/kettles/generated/kettle/kettle-{seed}.png')
        self.assertEqual([entry['name'] for _, entry, _ in bench.waiting(self.root)], ['icon'])

    def test_only_a_picture_that_stands_alone_is_offered_to_be_replaced(self):
        self.write('assets/records/Kettles/Textures/Van_north.export.json', {'target': 'mods/Kettles/Textures/Van_north.png', 'size': [8, 8], 'tool': 'export_sprite.py: cut'})
        drawn(self.root / 'mods/Kettles/Textures/Van_north.png', (8, 8))
        self.assertEqual([one['path'] for one in bench.picture_places(self.root)], ['mods/Kettles/Textures/Pot.png'])
        self.assertEqual([one['id'] for one in bench.sound_places(self.root)], ['Whistle'])


class PlanTests(Repository):
    def test_your_own_words_become_a_request_with_files_of_its_own(self):
        plan = self.plan()
        self.assertEqual(plan['files'], [f'assets/kettles/generated/a-copper-lid/a-copper-lid-{end}' for end in ('1.png', '1.json', '2.png', '2.json')]
                         + ['assets/kettles/requests/own-a-copper-lid.json'])
        entry = plan['own']['entry']
        self.assertEqual((entry['engine'], entry['seeds'], entry['art_plan']['ships_as'], entry['art_plan']['pixels']),
                         ('openai', [1, 2], 'mods/Kettles/Textures/Own/ACopperLid.png', 64))
        self.assertNotIn('model', entry, 'the model in use is not written down: the engine knows it')
        self.assertEqual(plan['pick'], {'id': 'a-copper-lid', 'title': 'A copper lid'})
        self.assertFalse((self.root / 'assets/kettles/requests/own-a-copper-lid.json').exists(), 'a plan writes nothing')

    def test_one_in_place_of_another_has_its_very_shape_and_size(self):
        plan = self.plan(place='mods/Kettles/Textures/Pot.png')
        entry = plan['own']['entry']
        self.assertEqual((entry['width'] * 2, entry['width'] % 16, entry['height'] % 16), (entry['height'] * 3, 0, 0))
        self.assertGreaterEqual(entry['width'] * entry['height'], bench.LEAST_PIXELS)
        self.assertEqual((entry['art_plan']['ships_as'], entry['art_plan']['pixels']), ('mods/Kettles/Textures/Pot.png', 64))
        with self.assertRaises(bench.Refused):
            self.plan(place='mods/Kettles/Textures/Other.png')

    def test_asking_again_goes_on_counting_and_keeps_where_it_goes(self):
        first = self.plan()
        bench.keep_request(first['own'], self.root, self.root)
        again = self.plan(again='a-copper-lid', set=None, prompt='A rounder lid.')
        self.assertEqual((again['own']['seeds'], again['own']['request']), ([3, 4], 'assets/kettles/requests/own-a-copper-lid-2.json'))
        self.assertEqual(again['own']['entry']['art_plan'], first['own']['entry']['art_plan'])
        self.assertEqual(again['pick']['id'], first['pick']['id'])
        self.assertEqual(self.plan()['own']['entry']['name'], 'a-copper-lid-2', 'a new one of the same title is another')
        with self.assertRaises(bench.Refused):
            self.plan(again='never-asked')

    def test_a_waiting_request_asked_as_it_stands_leaves_its_file_alone_and_a_changed_one_is_written(self):
        key = 'assets/kettles/requests/left.json#kettle'
        as_it_stands = self.plan(key=key, prompt='A kettle.')
        self.assertNotIn('assets/kettles/requests/left.json', as_it_stands['files'])
        changed = self.plan(key=key, prompt='A taller kettle.')
        self.assertIn('assets/kettles/requests/left.json', changed['files'])
        out = self.root / 'out'
        bench.keep_request(changed['own'], out, self.root)
        kept = json.loads((out / 'assets/kettles/requests/left.json').read_text(encoding='utf-8'))
        self.assertEqual([(entry['name'], entry['prompt']) for entry in kept], [('kettle', 'A taller kettle.'), ('icon', 'An icon.')])

    def test_a_long_title_is_shortened_to_a_line_the_companion_takes(self):
        long = 'The kettle and its nine parts: ' + ', '.join(['a spout, a lid, a handle'] * 9)
        plan = self.plan(title=long)
        self.assertTrue(all(len(line) <= bench.LONGEST_LINE for line in plan['does']), 'a longer line refuses the whole plan')
        self.assertLessEqual(len(plan['pick']['title']), bench.LONGEST_LINE)
        self.assertTrue(plan['does'][0].startswith('Have drawn 2 pictures of “The kettle') and plan['does'][0].endswith('…”.'))
        self.assertEqual(self.plan()['pick']['title'], 'A copper lid', 'a title that fits is left whole')

    def test_a_waiting_request_makes_as_many_as_the_owner_sets_when_it_is_planned(self):
        key = 'assets/kettles/requests/left.json#kettle'
        self.assertEqual(self.plan(key=key, prompt='A kettle.', tries=2)['tries'], [1, 2], 'as it stands, its file is left alone')
        fewer = self.plan(key=key, prompt='A kettle.', tries=1)
        self.assertEqual((fewer['tries'], fewer['own']['entry']['seeds']), ([1], [1]))
        self.assertIn('assets/kettles/requests/left.json', fewer['files'])
        drawn(self.root / 'assets/kettles/generated/kettle/kettle-1.png')
        more = self.plan(key=key, prompt='A kettle.', tries=4)
        self.assertEqual((more['tries'], more['own']['entry']['seeds']), ([2, 3, 4, 5], [1, 2, 3, 4, 5]), 'never a number made before')

    def test_two_requests_of_one_file_in_a_queue_both_keep_their_changes(self):
        out = self.root / 'out'
        bench.keep_request(self.plan(key='assets/kettles/requests/left.json#kettle', prompt='A taller kettle.')['own'], out, self.root)
        bench.keep_request({**self.plan(key='assets/kettles/requests/left.json#kettle', prompt='A kettle.', tries=3)['own'],
                            'entry': {'name': 'icon', 'prompt': 'A rounder icon.'}}, out, self.root)
        kept = json.loads((out / 'assets/kettles/requests/left.json').read_text(encoding='utf-8'))
        self.assertEqual([(entry['name'], entry['prompt']) for entry in kept], [('kettle', 'A taller kettle.'), ('icon', 'A rounder icon.')])

    def test_nothing_outside_the_named_folders_is_ever_sent(self):
        drawn(self.root / 'game/Thing.png')
        for path in ('game/Thing.png', 'mods/../game/Thing.png', '/mods/Kettles/Textures/Pot.png', 'mods/Kettles/Textures/Gone.png'):
            with self.subTest(path=path), self.assertRaises(bench.Refused):
                self.plan(go_by=[{'path': path}])

    def test_what_the_service_would_refuse_is_said_before_anything_is_sent(self):
        for more in ({'prompt': ''}, {'width': 1000}, {'quality': 'best'}, {'with': 'openai/other'}, {'with': 'fal/flux-3-edit', 'go_by': []}, {'title': ' '}):
            with self.subTest(more=more), self.assertRaises(bench.Refused):
                self.plan(**more)

    def test_each_maker_is_asked_by_its_own_name(self):
        for maker, (engine, with_pictures, _) in bench.MAKERS.items():
            entry = bench.with_settings({'name': 'a', 'width': 1024, 'height': 1024, 'engine': None}, self.ask(**{'with': maker}))
            self.assertEqual((entry['engine'], bench.maker_of(entry)), (engine, maker))
            self.assertEqual(entry.get('model', with_pictures), with_pictures)
        self.assertEqual(set(bench.MAKERS), set(bench.MAKER_TITLES))

    def test_a_sound_is_made_here_and_may_replace_one_there_is(self):
        plan = self.plan(kind='sound', place='Whistle', seconds=2.5, loop=True)
        entry = plan['own']['entry']
        self.assertEqual((entry['engine'], entry['seconds'], entry['loop'], plan['pick']['id']), ('sa3-sfx', 2.5, False, 'sound-a-copper-lid'))
        self.assertTrue(all(path.startswith('assets/phobos-sounds/') for path in plan['files']))
        with self.assertRaises(bench.Refused):
            self.plan(kind='sound', seconds=99)


class MadeTests(Repository):
    def test_the_originals_and_records_land_under_out_and_the_tries_as_they_would_ship(self):
        planned, out, show = self.plan(), self.root / 'out', self.root / 'show'
        came = self.root / 'answer.png'
        drawn(came)
        with mock.patch('sys.stdout', new=io.StringIO()):
            made = bench.made({'plan': planned['own'], 'out': str(out), 'show': str(show),
                               'answers': [{'try': 1, 'path': str(came)}, {'try': 2, 'problem': 'too busy'}]}, self.root, backgrounds=lambda _: None)
        self.assertEqual([one['id'] for one in made['tries']], ['1'])
        self.assertIn('too busy', ' '.join(made['said']))
        with Image.open(show / made['tries'][0]['file']) as try_one:
            self.assertEqual((try_one.size, try_one.convert('RGBA').getpixel((0, 0))[3]), ((64, 64), 0), 'cut out, at the size it ships')
        original = out / 'assets/kettles/generated/a-copper-lid/a-copper-lid-1.png'
        self.assertEqual(original.read_bytes(), came.read_bytes(), 'kept byte for byte')
        record = json.loads(original.with_suffix('.json').read_text(encoding='utf-8'))
        self.assertIn('gpt-image-2.6-sunburst', record['generator'])
        self.assertEqual(record['references'][0]['role'], 'our pot')
        self.assertTrue((out / 'assets/kettles/requests/own-a-copper-lid.json').is_file())
        self.assertFalse((self.root / 'assets/kettles/generated').exists(), 'the repository itself is never written in')

    def made_of(self, entry_more, **patches):
        """What comes of one try of a waiting request whose art_plan says more."""
        self.write('assets/kettles/requests/left.json', [{'name': 'kettle', 'engine': 'openai', 'width': 1536, 'height': 1024, 'seeds': [1], 'prompt': 'Kettles.',
                                                          'art_plan': {'ships_as': 'mods/Kettles/Textures/Kettles', **entry_more}}])
        planned = self.plan(key='assets/kettles/requests/left.json#kettle', go_by=[], tries=1)
        came = drawn(self.root / 'answer.png', (1536, 1024))
        with mock.patch('sys.stdout', new=io.StringIO()):
            return bench.made({'plan': planned['own'], 'out': str(self.root / 'out'), 'show': str(self.root / 'show'), 'answers': [{'try': 1, 'path': str(came)}]},
                              self.root, backgrounds=lambda _: None)

    def test_a_sheet_cut_by_the_ai_is_made_and_shown_large_enough_to_judge(self):
        made = self.made_of({'cut': 'ai', 'sheet': [3, 2], 'pieces': []})
        with Image.open(self.root / 'show' / made['tries'][0]['file']) as card:
            self.assertEqual((card.size, card.convert('RGBA').getpixel((0, 0))[3]), ((768, 512), 0))

    def test_a_sheet_is_never_offered_as_the_folder_its_things_go_to(self):
        (self.root / 'mods/Kettles/Textures/Kettles').mkdir(parents=True, exist_ok=True)
        made = self.made_of({'cut': 'ai', 'sheet': [3, 2], 'pieces': []})
        self.assertEqual((made['slot'], made['inUse']), (None, None), 'two sheets for one folder are two picks')
        planned = self.plan(key='assets/kettles/requests/left.json#kettle', go_by=[], tries=1)
        self.assertIn('It holds several things, so a session cuts the one you pick apart and puts them in.', planned['does'])

    def test_a_picture_paid_for_is_kept_and_offered_when_cutting_it_fails(self):
        import review_cards
        with mock.patch.object(review_cards, 'export', side_effect=RuntimeError('the scissors broke')):
            made = self.made_of({})
        self.assertEqual([one['file'] for one in made['tries']], ['1-original.png'])
        self.assertTrue((self.root / 'show/1-original.png').is_file() and (self.root / 'out/assets/kettles/generated/kettle/kettle-1.png').is_file())
        self.assertIn('the scissors broke', ' '.join(made['said']))

    def test_a_picture_too_close_to_one_of_the_games_is_kept_and_not_offered(self):
        drawn(self.root / '.local/references/set/GameKettle.png', (96, 64), (110, 80, 60))
        made = self.made_of({})
        self.assertEqual(made['tries'], [])
        self.assertIn("too close to the game's GameKettle.png", ' '.join(made['said']))
        self.assertIn('none can be picked', made['said'][0])
        record = self.root / 'out/assets/kettles/generated/kettle/kettle-1.json'
        self.assertEqual([flag['source'] for flag in json.loads(record.read_text(encoding='utf-8'))['near_copy_flags']], ['GameKettle.png'])
        self.assertTrue(record.with_suffix('.png').is_file(), 'it was paid for, so it is kept')

    def test_a_picture_that_could_not_be_compared_is_offered_and_says_so(self):
        made = self.made_of({})
        self.assertEqual(len(made['tries']), 1)
        self.assertIn("not compared with the game's own pictures", ' '.join(made['said']))

    def test_a_card_has_the_shape_its_request_names_and_not_its_canvas(self):
        made = self.made_of({'aspect': '3:1', 'pixels': 64, 'ships_as': 'mods/Kettles/Textures/Kettle.png'})
        with Image.open(self.root / 'show' / made['tries'][0]['file']) as card:
            self.assertEqual(card.size, (192, 64))

    def test_an_unknown_cut_is_refused_before_anything_is_paid_for(self):
        with self.assertRaisesRegex(bench.Refused, 'scissors.*Nothing was sent'):
            self.made_of({'cut': 'scissors'})

    def test_nothing_came_is_said(self):
        with self.assertRaises(bench.Refused):
            bench.made({'plan': self.plan()['own'], 'out': str(self.root / 'out'), 'show': str(self.root / 'show'), 'answers': [{'try': 1, 'problem': 'no'}]}, self.root)

    def test_another_kind_of_picture_is_kept_as_png_and_says_so(self):
        kept = io.BytesIO()
        Image.new('RGB', (4, 4), 'red').save(kept, 'WEBP', lossless=True)
        data, note = bench.as_png(kept.getvalue())
        self.assertTrue(data.startswith(b'\x89PNG') and 'WEBP' in note)
        self.assertEqual(bench.as_png(data), (data, None))


class PutTests(Repository):
    def made_request(self, **plan):
        self.write('assets/kettles/requests/lid.json', [{'name': 'lid', 'engine': 'openai', 'width': 1024, 'height': 1024, 'seeds': [1], 'prompt': 'A lid.',
                                                        'art_plan': {'ships_as': 'mods/Kettles/Textures/Lid.png', **plan}}])
        self.write('assets/kettles/generated/lid/lid-1.json', {'engine': 'openai', 'generator': 'OpenAI'})
        return drawn(self.root / 'assets/kettles/generated/lid/lid-1.png')

    def pick(self, **more):
        return {'id': 'lid', 'kind': 'picture', 'try': '1', 'title': 'The lid', 'path': '', **more}

    def test_a_pick_that_can_go_in_names_every_file_it_becomes(self):
        self.made_request()
        self.assertEqual(bench.ready_one(self.pick(), self.root), {
            'id': 'lid', 'can': True, 'why_not': '', 'goes': 'mods/Kettles/Textures/Lid.png',
            'files': ['mods/Kettles/Textures/Lid.png', 'assets/records/Kettles/Textures/Lid.export.json', 'assets/records/Kettles/Textures/Lid.record.md']})

    def test_one_a_session_must_put_in_says_why(self):
        self.assertIn('request was not found', bench.ready_one(self.pick(), self.root)['why_not'])
        original = self.made_request(ships_as='mods/Kettles/Textures/Lid_north.png')
        self.assertIn('made together', bench.ready_one(self.pick(), self.root)['why_not'])
        self.made_request(ships_as='')
        self.assertIn('names no file', bench.ready_one(self.pick(), self.root)['why_not'])
        original.unlink()
        self.assertIn('original', bench.ready_one(self.pick(), self.root)['why_not'])

    def test_a_sounds_place_comes_from_its_request_or_the_sound_it_replaces(self):
        specs = json.loads((self.root / 'assets/phobos-sounds/exports.json').read_text(encoding='utf-8'))['exports']
        entry = {'name': 'steam', 'engine': 'sa3-sfx', 'art_plan': {'replaces': 'Whistle'}}
        spec = bench.sound_spec(entry, 3, specs, today='2026-12-04')
        self.assertEqual((spec['name'], spec['candidate'], spec['volume'], spec['picked']), ('Whistle', 'steam/steam-3.flac', 25, '2026-12-04'))
        self.assertNotIn('filter', spec, "a filter was for the old one's own original")
        told = {'name': 'Steam', 'kind': 'loop', 'target': 'mods/Kettles/Sounds/Steam.ogg', 'reference': 'Metal_Drop', 'volume': 20, 'why': 'A hiss.'}
        self.assertTrue(bench.sound_spec({'name': 'steam', 'art_plan': {'export': told}}, 1, specs)['why'].startswith('A hiss. '))
        self.assertIsNone(bench.sound_spec({'name': 'steam', 'art_plan': {}}, 1, specs))


class LandingTests(unittest.TestCase):
    def test_the_exporters_write_elsewhere_while_told_to_and_records_name_the_real_place(self):
        with tempfile.TemporaryDirectory() as folder:
            original = drawn(Path(folder, 'lid-1.png'), (64, 64))
            target = 'mods/NoSuchMod/Textures/BenchTest.png'
            done = subprocess.run([sys.executable, str(ROOT / 'scripts/art/export_sprite.py'), str(original), str(ROOT / target), '--size', '16', '--aspect', '1:1'],
                                  env={**os.environ, art_paths.OUT_VAR: folder}, capture_output=True, text=True, check=False)
            self.assertEqual(done.returncode, 0, done.stderr)
            self.assertTrue(Path(folder, target).is_file())
            record = json.loads(Path(folder, 'assets/records/NoSuchMod/Textures/BenchTest.export.json').read_text(encoding='utf-8'))
            self.assertEqual(record['target'], target)
        self.assertFalse((ROOT / 'mods/NoSuchMod').exists())

    def test_without_being_told_a_path_is_itself(self):
        self.assertEqual(art_paths.landing(ROOT / 'mods/a.png', environ={}), ROOT / 'mods/a.png')
        with tempfile.TemporaryDirectory() as folder:
            outside = Path(folder, 'a.png')
            self.assertEqual(art_paths.landing(outside, environ={art_paths.OUT_VAR: folder}), outside)


class ConfigTests(unittest.TestCase):
    def test_our_own_settings_name_what_is_there(self):
        settings = bench.config()
        self.assertTrue((ROOT / settings['program']).is_file())
        self.assertEqual([name for name in settings['waiting'] if not (ROOT / name).is_file()], [])
        for one in settings['sets']:
            self.assertTrue((ROOT / one['assets']).is_dir() and (ROOT / one['textures']).parent.is_dir(), one)
        for style in settings['styles']:
            self.assertTrue(style.get('waits') or style['kind'] == 'sound' or style['with'] in bench.MAKERS, style['id'])
            for picture in style.get('go_by', []):
                self.assertTrue(bench.may_send(picture['path'], settings['send']) and (ROOT / picture['path']).is_file(), picture)

    def test_a_question_comes_as_json_and_what_is_wrong_is_the_answer(self):
        done = subprocess.run([sys.executable, str(ROOT / 'scripts/art/bench.py'), 'plan'], input=json.dumps({'ask': {'kind': 'picture', 'title': ''}}), capture_output=True,
                              text=True, encoding='utf-8', check=False)
        self.assertEqual((done.returncode, json.loads(done.stdout)), (0, {'problem': 'Say what it is called.'}))


if __name__ == '__main__':
    unittest.main()
