"""Offline checks of the unattended art safeguards and the sorting rules. No server, no GPU, no game, no Pillow."""
import datetime as dt
import importlib.util
import json
import os
import sys
import tempfile
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, 'scripts', 'art'))
import lora_experiment  # noqa: E402
import safeguards  # noqa: E402
import sort_rules  # noqa: E402

NOON = dt.datetime(2026, 11, 5, 12, 0)
LATER = dt.datetime(2026, 11, 5, 18, 0)
PLENTY = {'C:\\': 150.0, 'D:\\': 29.0}


class StopTimeTests(unittest.TestCase):
    def test_a_time_later_today_is_today(self):
        self.assertEqual(safeguards.parse_stop_at('18:00', NOON), LATER)

    def test_a_time_already_past_means_tomorrow(self):
        self.assertEqual(safeguards.parse_stop_at('07:00', NOON), dt.datetime(2026, 11, 6, 7, 0))

    def test_exactly_now_means_tomorrow_not_an_instant_stop(self):
        self.assertEqual(safeguards.parse_stop_at('12:00', NOON), dt.datetime(2026, 11, 6, 12, 0))

    def test_a_full_date_is_taken_as_written(self):
        self.assertEqual(safeguards.parse_stop_at('2026-11-07T06:30', NOON), dt.datetime(2026, 11, 7, 6, 30))

    def test_a_full_date_in_the_past_is_refused(self):
        with self.assertRaises(ValueError):
            safeguards.parse_stop_at('2026-11-01T06:30', NOON)


class ProcessTests(unittest.TestCase):
    LISTING = '"System Idle Process","0","Services","0","8 K"\n"RimWorld.exe","60744","Console","1","12,883,600 K"\n'

    def test_tasklist_names_are_lower_case(self):
        self.assertEqual(safeguards.parse_tasklist(self.LISTING), {'system idle process', 'rimworld.exe'})

    def test_both_game_versions_are_watched(self):
        self.assertEqual(safeguards.game_running({'rimworld.exe'}), 'rimworld.exe')
        self.assertEqual(safeguards.game_running({'rimworldwin64.exe'}), 'rimworldwin64.exe')
        self.assertIsNone(safeguards.game_running({'explorer.exe'}))

    def test_no_art_tool_names_the_game_by_itself(self):
        """18 Nov 2026: two graphics card tools looked for the 1.6 name only and ran beside the 1.7 game. Every tool asks
        safeguards.py, which knows both."""
        folder = os.path.join(ROOT, 'scripts', 'art')
        for name in sorted(os.listdir(folder)):
            if not name.endswith('.py') or name == 'safeguards.py':
                continue
            with open(os.path.join(folder, name), encoding='utf-8') as source:
                text = source.read().lower()
            self.assertNotIn("'rimworldwin64.exe' in", text, f'{name} checks for one game name; use safeguards.game_running')
            self.assertNotIn("'rimworld.exe' in", text, f'{name} checks for one game name; use safeguards.game_running')


class ArtWorkPathTests(unittest.TestCase):
    """The art tools' working folder (owner, 19 Nov 2026: K: instead of D:), and files made before the move still found."""

    def setUp(self):
        import json
        import tempfile
        import art_paths
        self.art_paths = art_paths
        self.folder = tempfile.mkdtemp()
        self.settings = os.path.join(self.folder, 'install-settings.json')
        self.work = os.path.join(self.folder, 'work')
        with open(self.settings, 'w', encoding='utf-8') as fh:
            json.dump({'artWorkPath': self.work}, fh)

    def tearDown(self):
        import shutil
        shutil.rmtree(self.folder, ignore_errors=True)

    def test_the_environment_wins_then_the_settings_then_the_old_folder(self):
        ap = self.art_paths
        self.assertEqual(str(ap.work_root({'PHOBOS_ART_WORK': 'X:/art'}, self.settings)), str(ap.Path('X:/art')))
        self.assertEqual(str(ap.work_root({'PHOBOS_SETTINGS': os.path.join(tempfile.gettempdir(), 'phobos-no-central-settings.json')}, self.settings)), self.work)
        self.assertEqual(ap.work_root({'PHOBOS_SETTINGS': os.path.join(tempfile.gettempdir(), 'phobos-no-central-settings.json')}, os.path.join(self.folder, 'missing.json')), ap.OLD)
        central = os.path.join(self.folder, 'central.json')
        with open(central, 'w', encoding='utf-8') as handle:
            json.dump({'artWorkPath': 'Y:/central'}, handle)
        self.assertEqual(str(ap.work_root({'PHOBOS_SETTINGS': central}, os.path.join(self.folder, 'missing.json'))),
                         str(ap.Path('Y:/central')))

    def test_a_file_is_read_from_the_new_folder_and_none_when_nowhere(self):
        ap = self.art_paths
        os.makedirs(os.path.join(self.work, 'bgmasks'))
        open(os.path.join(self.work, 'bgmasks', 'abc.png'), 'wb').close()
        self.assertEqual(str(ap.find('bgmasks', 'abc.png', environ={}, settings_file=self.settings)),
                         os.path.join(self.work, 'bgmasks', 'abc.png'))
        self.assertIsNone(ap.find('bgmasks', 'not-made-anywhere.png', environ={}, settings_file=self.settings))


class StopReasonTests(unittest.TestCase):
    def test_nothing_wrong_means_no_reason(self):
        self.assertIsNone(safeguards.stop_reason(NOON, LATER, {'explorer.exe'}, PLENTY))

    def test_the_stop_time_ends_the_run(self):
        self.assertIn('stop time', safeguards.stop_reason(LATER, LATER, {'explorer.exe'}, PLENTY))

    def test_the_game_ends_the_run(self):
        self.assertIn('RimWorld', safeguards.stop_reason(NOON, LATER, {'rimworld.exe'}, PLENTY, names=('RimWorld.exe',)))

    def test_the_game_is_named_first_when_both_apply(self):
        self.assertIn('rimworld', safeguards.stop_reason(LATER, LATER, {'rimworld.exe'}, {'C:\\': 1.0}).lower())

    def test_an_unreadable_process_list_stops_rather_than_assumes(self):
        self.assertIn('process list', safeguards.stop_reason(NOON, LATER, None, PLENTY))

    def test_a_drive_under_the_floor_ends_the_run_and_is_named(self):
        reason = safeguards.stop_reason(NOON, LATER, set(), {'C:\\': 150.0, 'D:\\': 4.9}, min_free_gb=5.0)
        self.assertIn('D:', reason)

    def test_a_drive_at_the_floor_is_fine(self):
        self.assertIsNone(safeguards.stop_reason(NOON, LATER, set(), {'D:\\': 5.0}, min_free_gb=5.0))


def measure(name, border=1.0, sharp=400.0, content=0.5, value=0):
    return {'file': name, 'border_white': border, 'sharpness': sharp, 'content': content, 'hash': value}


class SortingTests(unittest.TestCase):
    def test_a_perfect_candidate_scores_one(self):
        self.assertEqual(sort_rules.score(measure('a.png')), 1.0)

    def test_a_busy_background_costs_most(self):
        self.assertLess(sort_rules.score(measure('a.png', border=0.0)), sort_rules.score(measure('b.png', sharp=0.0)))

    def test_a_subject_filling_the_frame_loses_framing(self):
        self.assertEqual(sort_rules.score(measure('a.png', content=0.99)), 0.8)

    def test_sharpness_beyond_full_marks_is_capped(self):
        self.assertEqual(sort_rules.score(measure('a.png', sharp=9000.0)), 1.0)

    def test_rank_is_best_first_and_stable_on_ties(self):
        ranked = sort_rules.rank([measure('c.png', border=0.0, value=0xFFFF), measure('b.png', value=0xFF0000), measure('a.png', value=0xFF000000)])
        self.assertEqual([m['file'] for m in ranked], ['a.png', 'b.png', 'c.png'])

    def test_a_repeat_is_marked_but_kept(self):
        ranked = sort_rules.rank([measure('a.png', value=0b1111), measure('b.png', border=0.5, value=0b1110), measure('c.png', value=(1 << 40) - 1)])
        files = {m['file']: m for m in ranked}
        self.assertEqual(files['b.png']['duplicate_of'], 'a.png')
        self.assertNotIn('duplicate_of', files['c.png'])
        self.assertEqual(len(ranked), 3)

    def test_hamming_counts_differing_bits(self):
        self.assertEqual(sort_rules.hamming(0b1010, 0b0110), 2)

    def test_either_signal_flags_a_near_copy(self):
        self.assertTrue(sort_rules.is_near_copy(12, 0.1))
        self.assertTrue(sort_rules.is_near_copy(40, 0.60))
        self.assertFalse(sort_rules.is_near_copy(13, 0.59))

    def test_the_hash_counts_only_between_subjects_of_like_proportions(self):
        # The owner's fuel tank (0.19 wide to tall) hashed 7 bits from the game's wide 1 by 3 altar (3.1): not a copy.
        self.assertFalse(sort_rules.same_proportions(0.193, 3.097))
        self.assertFalse(sort_rules.is_near_copy(7, 0.34, proportions_agree=False))
        # A blurred or tilted copy stays within 1.13 times of its source, and still flags on the hash.
        self.assertTrue(sort_rules.same_proportions(0.50, 0.565))
        self.assertTrue(sort_rules.is_near_copy(7, 0.34, proportions_agree=True))
        # The structural score flags whatever the proportions.
        self.assertTrue(sort_rules.is_near_copy(40, 0.60, proportions_agree=False))
        self.assertFalse(sort_rules.same_proportions(0.0, 1.0))

    def test_blank_on_blank_windows_do_not_count_as_shared_structure(self):
        self.assertFalse(sort_rules.compares_structure(255, 240))
        self.assertTrue(sort_rules.compares_structure(255, 40))
        self.assertTrue(sort_rules.compares_structure(30, 30))

    def test_nothing_drawn_in_either_picture_shares_no_structure(self):
        self.assertEqual(sort_rules.mean_or_zero([]), 0.0)
        self.assertEqual(sort_rules.mean_or_zero([1.0, 0.5]), 0.75)

    def test_a_folder_of_our_own_art_is_known_by_its_marker_or_by_name(self):
        # 21 Nov 2026: night 9's likenesses to our own house-v1 set were held back as if they were the game's art.
        with tempfile.TemporaryDirectory() as work:
            ours, theirs = os.path.join(work, 'house', 'dataset'), os.path.join(work, 'vanilla', 'dataset')
            os.makedirs(ours)
            os.makedirs(theirs)
            self.assertFalse(sort_rules.is_own_art_folder(ours))
            lora_experiment.mark_own_art(ours, 'origin/art-masters')
            self.assertTrue(sort_rules.is_own_art_folder(ours))
            self.assertFalse(sort_rules.is_own_art_folder(theirs))
            self.assertTrue(sort_rules.is_own_art_folder(theirs, own=[os.path.join(work, 'vanilla')]))

    def test_likenesses_to_our_own_art_are_kept_apart_from_flags(self):
        game = {'output': 'a.png', 'source': 'IconMorbidA.png', 'own': False}
        house = {'output': 'a.png', 'source': 'gizmo-hold-11.png', 'own': True}
        older = {'output': 'b.png', 'source': 'Bed.png'}  # A report written before the split carries no "own": it stays a flag.
        self.assertEqual(sort_rules.split_flags([house, game, older]), ([game, older], [house]))

    def test_a_flag_is_kept_in_the_tries_own_record(self):
        # 27 Nov 2026: near-copy.json holds only the latest batch, so night 16's two flagged supply-run tries would have been
        # offered as picks once a later batch wrote it. The flag now lives in the try's record, and a recheck can clear it.
        import near_copy
        with tempfile.TemporaryDirectory() as work:
            flagged, clean = os.path.join(work, 'a-1.png'), os.path.join(work, 'a-2.png')
            for picture in (flagged, clean):
                open(picture, 'wb').close()
            with open(flagged[:-4] + '.json', 'w', encoding='utf-8') as f:
                json.dump({'seed': 1}, f)
            clean_text = '{"seed": 2}'
            with open(clean[:-4] + '.json', 'w', encoding='utf-8') as f:
                f.write(clean_text)
            entry = {'output': 'a-1.png', 'source': 'IconMorbidA.png', 'hash_distance': 9, 'ssim': 0.068, 'own': False}
            pictures = [near_copy.Path(flagged), near_copy.Path(clean)]
            self.assertEqual(near_copy.mark_sidecars(pictures, [entry]), 1)
            self.assertEqual(sort_rules.flagged_in_record(flagged),
                             [{'source': 'IconMorbidA.png', 'hash_distance': 9, 'ssim': 0.068}])
            self.assertEqual(sort_rules.flagged_in_record(clean), [])
            with open(clean[:-4] + '.json', encoding='utf-8') as f:
                self.assertEqual(f.read(), clean_text)  # A record with nothing to say is never rewritten.
            near_copy.mark_sidecars(pictures, [])
            self.assertEqual(sort_rules.flagged_in_record(flagged), [])

    def test_the_owner_can_let_a_flag_past_with_a_reason(self):
        # 31 Dec 2026: a round cooling tower was flagged against two round game icons, and the owner picked it.
        import near_copy
        with tempfile.TemporaryDirectory() as work:
            picture = near_copy.Path(work, 'a-1.png')
            picture.touch()
            sidecar = picture.with_suffix('.json')
            icon, other = ({'output': 'a-1.png', 'source': name, 'hash_distance': 5, 'ssim': 0.057} for name in ('IconMorbidA.png', 'Bed.png'))
            accepted = {'by': 'owner', 'date': '2026-12-31', 'reason': 'both are only round', 'sources': ['IconMorbidA.png']}
            for held, record in ((True, {}), (False, accepted), (True, {**accepted, 'reason': ''}), (True, {**accepted, 'by': 'agent'})):
                sidecar.write_text(json.dumps({sort_rules.NEAR_COPY_ACCEPTED_KEY: record}), encoding='utf-8')
                near_copy.mark_sidecars([picture], [icon])
                self.assertEqual(bool(sort_rules.flagged_in_record(picture)), held, record)
            sidecar.write_text(json.dumps({sort_rules.NEAR_COPY_ACCEPTED_KEY: accepted}), encoding='utf-8')
            near_copy.mark_sidecars([picture], [icon, other])  # A recheck keeps the owner's word, and it answers only what it names.
            self.assertEqual([flag['source'] for flag in sort_rules.flagged_in_record(picture)], ['Bed.png'])


class LoraExperimentTests(unittest.TestCase):
    def test_a_square_sprite_fits_the_long_side(self):
        self.assertEqual(lora_experiment.fit_long_side(64, 64), (1024, 1024))

    def test_a_tall_sprite_keeps_its_shape_on_the_step(self):
        self.assertEqual(lora_experiment.fit_long_side(128, 192), (688, 1024))

    def test_a_thin_sprite_never_collapses_to_nothing(self):
        self.assertEqual(lora_experiment.fit_long_side(1, 1000), (16, 1024))

    def test_the_tally_counts_each_style_models_picks_against_its_tries(self):
        v2 = {'lora': 'phobos-private-house-v2.safetensors', 'date': '2026-12-02T03:00:00'}
        old = {'lora': 'phobos-private-vanilla.safetensors', 'date': '2026-11-05T01:00:00'}
        picked = [(v2, 'n22-icon'), (old, 'n4-icon')]
        tried = [(v2, 'n22-icon'), (v2, 'n22-icon'), (old, 'n4-icon'), ({'date': '2026-11-07'}, 'n3-depth'), (v2, 'cmp-whip-house-v2-refs')]
        self.assertEqual(lora_experiment.tally_rows(picked, tried),
                         [('house-v2', 1, 3, '2026-12-02', '2026-12-02'), ('vanilla', 1, 2, '2026-11-05', '2026-11-05'),
                          ('none', 0, 1, '2026-11-07', '2026-11-07')])

    def test_captions_describe_the_subject_after_the_trigger(self):
        self.assertEqual(lora_experiment.caption_for('HospitalBed_south', 'phobosvanilla'), 'phobosvanilla, hospital bed')
        self.assertEqual(lora_experiment.caption_for('MedicineUltratech_a', 'phobosvanilla'), 'phobosvanilla, medicine ultratech')

    def test_the_config_trains_klein_base_with_a_12_gb_card_in_mind(self):
        process = lora_experiment.training_config('v', 'C:/d', 'C:/o', 'x')['config']['process'][0]
        self.assertEqual(process['model']['arch'], 'flux2_klein_4b')
        self.assertTrue(process['model']['low_vram'])
        self.assertTrue(process['model']['quantize'])
        self.assertTrue(process['train']['cache_text_embeddings'])
        self.assertFalse(process['save']['push_to_hub'])
        self.assertEqual(process['trigger_word'], 'x')

    def test_the_comparison_runs_three_routes_on_the_same_seeds(self):
        requests = [{'name': 'tank', 'engine': 'klein-base', 'prompt': 'A tank. Style.', 'subject': 'a tank', 'references': ['r.png'], 'width': 1024, 'height': 1024},
                    {'name': 'hero', 'engine': 'zimage', 'prompt': 'A ward.', 'width': 1280, 'height': 720}]
        routes = lora_experiment.route_requests(requests, 'x', 'l.safetensors')
        by_name = {r['name']: r for r in routes}
        self.assertEqual(set(by_name), {'tank-references', 'tank-lora', 'tank-both'})
        self.assertEqual({tuple(r['seeds']) for r in routes}, {lora_experiment.ROUTE_SEEDS})
        self.assertNotIn('lora', by_name['tank-references'])
        self.assertNotIn('references', by_name['tank-lora'])
        self.assertEqual(by_name['tank-lora']['prompt'], 'x, a tank')
        self.assertEqual(by_name['tank-both']['lora'], 'l.safetensors')
        self.assertEqual(by_name['tank-both']['references'], ['r.png'])

    def test_a_subject_can_stay_out_of_the_lora_comparison(self):
        requests = [{'name': 'tank', 'engine': 'klein-base', 'prompt': 'A tank.', 'references': ['r.png'], 'lora_comparison': False}]
        self.assertEqual(lora_experiment.route_requests(requests, 'x', 'l.safetensors'), [])

    def test_the_text_encoder_can_run_unsqueezed(self):
        process = lora_experiment.training_config('v', 'C:/d', 'C:/o', 'x', {'low_vram': False})['config']['process'][0]
        self.assertFalse(process['model']['low_vram'])

    def test_a_pick_is_captioned_with_its_requests_subject(self):
        with tempfile.TemporaryDirectory() as folder:
            request = os.path.join(folder, 'r.json')
            with open(request, 'w', encoding='utf-8') as fh:
                json.dump([{'name': 'deliver', 'subject': 'A dump truck tipping into a bay', 'prompt': 'x'}], fh)
            self.assertEqual(lora_experiment.subject_for({'request_file': request}, 'deliver'), 'A dump truck tipping into a bay')

    def test_a_tag_adds_its_words_only_where_its_pattern_matches(self):
        tags = [('vehicles/dashboard/*', 'flat solid black silhouette')]
        self.assertEqual(lora_experiment.tag_words('vehicles/dashboard/dash-fuel-14.png', tags), ['flat solid black silhouette'])
        self.assertEqual(lora_experiment.tag_words('vehicles/icons/gizmo-hold-11.png', tags), [])

    def test_without_its_request_a_pick_is_captioned_from_its_prompts_first_sentence(self):
        record = {'request_file': 'gone.json', 'prompt': 'phobosvanilla, A steel crate of parts. Draw it in exactly the art style.'}
        self.assertEqual(lora_experiment.subject_for(record, 'crate'), 'A steel crate of parts')


class ExportBackgroundTests(unittest.TestCase):
    def setUp(self):
        try:
            from PIL import Image
        except ImportError:
            self.skipTest('needs Pillow')
        import export_sprite
        self.white_to_alpha = export_sprite.white_to_alpha
        # White around a dark ring, with white inside the ring.
        self.image = Image.new('RGB', (9, 9), (255, 255, 255))
        for x in range(2, 7):
            for y in range(2, 7):
                self.image.putpixel((x, y), (10, 10, 10))
        self.image.putpixel((4, 4), (255, 255, 255))

    def test_white_inside_the_object_stays_solid(self):
        result = self.white_to_alpha(self.image)
        self.assertEqual(result.getpixel((0, 0))[3], 0)
        self.assertEqual(result.getpixel((4, 4))[3], 255)
        self.assertEqual(result.getpixel((3, 3))[3], 255)

    def test_all_white_clears_it_too(self):
        result = self.white_to_alpha(self.image, all_white=True)
        self.assertEqual(result.getpixel((0, 0))[3], 0)
        self.assertEqual(result.getpixel((4, 4))[3], 0)
        self.assertEqual(result.getpixel((3, 3))[3], 255)

    def test_a_named_hole_clears_background_the_object_encloses(self):
        # A trailer's drawbar frame, 12 Nov 2026: background inside a closed shape, cleared only where named.
        result = self.white_to_alpha(self.image, holes=[(4, 4)])
        self.assertEqual(result.getpixel((4, 4))[3], 0)
        self.assertEqual(result.getpixel((3, 3))[3], 255)
        self.assertEqual(result.getpixel((0, 0))[3], 0)

    def test_a_turning_part_is_centred_on_its_hub(self):
        # The microwave dish's head, 3 Dec 2026: the game turns a picture about its middle, so the hub must be there.
        import export_sprite
        cut = self.white_to_alpha(self.image)  # The object is x and y 2 to 6.
        sprite = export_sprite.centre_on(cut, (4, 6), margin_fraction=0)
        self.assertEqual(sprite.size, (6, 8))
        self.assertEqual(sprite.getpixel((3, 4)), cut.getpixel((4, 6)))
        self.assertEqual(sprite.getpixel((3, 5))[3], 0, 'below the hub there is nothing')

    def ai_case(self):
        """A dark frame enclosing two white rooms side by side: the left is background showing through (the cargo hook's opening, owner,
        12 Nov 2026), the right is white paint (a bed sheet). The AI's mask calls the left background and the right object."""
        from PIL import Image
        image = Image.new('RGB', (13, 7), (255, 255, 255))
        for x in range(1, 12):
            for y in range(1, 6):
                image.putpixel((x, y), (10, 10, 10))
        for y in range(2, 5):
            for x in (2, 3, 4):
                image.putpixel((x, y), (255, 255, 255))
            for x in (8, 9, 10):
                image.putpixel((x, y), (250, 250, 250))
        mask = Image.new('L', (13, 7), 255)
        for y in range(2, 5):
            for x in (2, 3, 4):
                mask.putpixel((x, y), 0)
        return image, mask

    def test_the_ai_clears_enclosed_background_and_keeps_white_paint(self):
        image, mask = self.ai_case()
        result = self.white_to_alpha(image, background=mask)
        self.assertEqual(result.getpixel((3, 3))[3], 0, 'the hook opening clears')
        self.assertEqual(result.getpixel((9, 3))[3], 255, 'the sheet stays')
        self.assertEqual(result.getpixel((6, 3))[3], 255, 'the dark frame stays')
        self.assertEqual(result.getpixel((0, 0))[3], 0, 'the outside still clears')

    def test_without_the_ai_enclosed_white_stays_as_before(self):
        image, _ = self.ai_case()
        result = self.white_to_alpha(image)
        self.assertEqual(result.getpixel((3, 3))[3], 255)

    def test_white_joined_to_white_paint_is_one_patch_and_stays(self):
        # The two rooms joined by a white corridor are one white patch the AI is sure of only in part: when unsure, the white stays,
        # and the sheet is never cleared.
        image, mask = self.ai_case()
        for x in (5, 6, 7):
            image.putpixel((x, 3), (252, 252, 252))
        result = self.white_to_alpha(image, background=mask)
        self.assertEqual(result.getpixel((9, 3))[3], 255)
        self.assertEqual(result.getpixel((3, 3))[3], 255)

    def test_pale_shading_does_not_join_an_opening_to_the_object(self):
        # Pale metal (whiteness 220, under the 235 threshold) between the opening and the sheet does not make them one patch.
        image, mask = self.ai_case()
        for x in (5, 6, 7):
            image.putpixel((x, 3), (220, 220, 220))
        result = self.white_to_alpha(image, background=mask)
        self.assertEqual(result.getpixel((3, 3))[3], 0)
        self.assertEqual(result.getpixel((9, 3))[3], 255)

    def test_a_patch_the_ai_is_unsure_of_is_left_whole(self):
        # The Diagnose clipboard's paper, 12 Nov 2026: the AI was sure of only part of a white patch and cleared blotches. A patch is
        # cleared whole or not at all.
        image, mask = self.ai_case()
        mask.putpixel((2, 2), 255)
        mask.putpixel((3, 2), 255)
        result = self.white_to_alpha(image, background=mask)
        self.assertEqual(result.getpixel((3, 3))[3], 255, 'two of nine pixels unsure: the whole patch stays')
        self.assertEqual(result.getpixel((4, 4))[3], 255)
        self.assertEqual(result.getpixel((0, 0))[3], 0, 'the outside still clears')

    def soft_outline_case(self):
        """One row of a house-model icon, 23 Nov 2026: white background, an outline fading to black over four pixels, then pale paint.
        The AI's mask fades in step with the outline and is sure of the paint. 400 pixels wide, so the rim reaches four pixels in."""
        from PIL import Image
        row = [(255, 255, 255)] * 3 + [(218, 218, 218), (194, 194, 194), (164, 164, 164), (131, 131, 131)] + [(5, 5, 5)] * 3 \
            + [(200, 200, 200)] * 390
        sure = [0] * 3 + [10, 32, 87, 165] + [255] * 3 + [255] * 390
        image = Image.new('RGB', (len(row), 3))
        mask = Image.new('L', (len(row), 3))
        for y in range(3):
            for x, (colour, value) in enumerate(zip(row, sure)):
                image.putpixel((x, y), colour)
                mask.putpixel((x, y), value)
        return image, mask

    def test_a_soft_outline_fades_as_the_ai_sees_it(self):
        # The owner, 23 Nov 2026: "white dithering around all of these". The grey middle of the fade stayed solid and became a pale rim.
        image, mask = self.soft_outline_case()
        result = self.white_to_alpha(image, background=mask)
        self.assertEqual(result.getpixel((5, 1)), (0, 0, 0, 87), 'mid-grey turns see-through and dark, not solid and pale')
        self.assertEqual(result.getpixel((4, 1))[3], 32)
        self.assertLess(max(result.getpixel((6, 1))[:3]), 100, 'the white is taken out of its colour')
        self.assertEqual(result.getpixel((8, 1)), (5, 5, 5, 255), 'the outline itself stays')
        self.assertEqual(result.getpixel((11, 1)), (200, 200, 200, 255), 'pale paint the AI is sure of stays solid')

    def test_without_the_ai_a_soft_outline_is_cut_as_before(self):
        image, _ = self.soft_outline_case()
        result = self.white_to_alpha(image)
        self.assertEqual(result.getpixel((5, 1))[3], 255)

    def test_a_soft_edge_loses_the_white_it_was_mixed_with(self):
        import export_sprite
        # A fifth of a dark red object (40, 0, 0) over white shows as (212, 204, 204); with alpha 51 the red comes back exactly.
        self.assertEqual(export_sprite.unmixed(212, 51), 40)
        self.assertEqual(export_sprite.unmixed(204, 51), 0)
        self.assertEqual(export_sprite.unmixed(200, 255), 200, 'an opaque pixel is untouched')
        self.assertEqual(export_sprite.unmixed(255, 0), 255, 'a clear pixel is left alone')

    def test_a_silhouette_is_white_with_opacity_from_darkness(self):
        import export_sprite
        self.image.putpixel((2, 2), (135, 135, 135))  # A grey edge pixel, half way between solid and clear.
        result = export_sprite.silhouette(self.image)
        self.assertEqual(result.getpixel((3, 3)), (255, 255, 255, 255))
        self.assertEqual(result.getpixel((0, 0))[3], 0)
        self.assertEqual(result.getpixel((4, 4))[3], 0, 'white inside the shape becomes a hole')
        self.assertTrue(0 < result.getpixel((2, 2))[3] < 255, 'an edge stays soft')

    def ring(self, hole_colour):
        """A dark ring on the generator's white, its hole painted hole_colour: 40 x 40, the hole 12 x 12 (9% of the picture)."""
        from PIL import Image, ImageDraw
        image = Image.new('RGB', (40, 40), (254, 254, 254))
        draw = ImageDraw.Draw(image)
        draw.rectangle((8, 8, 31, 31), fill=(20, 20, 20))
        draw.rectangle((14, 14, 25, 25), fill=hole_colour)
        return image

    def test_background_white_left_in_a_hole_is_found(self):
        # 21 Nov 2026: the clutch kit's centre hole, and the run-flat tyres' since 12 Nov, showed white over the ground.
        import export_sprite
        image = self.ring((254, 254, 254))
        left = export_sprite.white_left(image, self.white_to_alpha(image))
        self.assertEqual(len(left), 1)
        self.assertEqual(left[0]['flat'], 1.0)
        self.assertIn('background left behind', export_sprite.white_left_warning(left))

    def test_shaded_white_paint_is_not_taken_for_background(self):
        import export_sprite
        image = self.ring((240, 242, 238))  # Off-white, as a cel-shaded white part is drawn.
        self.assertEqual(export_sprite.white_left(image, self.white_to_alpha(image)), [])

    def test_a_cleared_hole_leaves_nothing_to_warn_of(self):
        import export_sprite
        image = self.ring((254, 254, 254))
        self.assertEqual(export_sprite.white_left(image, self.white_to_alpha(image, all_white=True)), [])

    def test_a_speck_is_too_small_to_warn_of(self):
        import export_sprite
        from PIL import ImageDraw
        image = self.ring((20, 20, 20))
        ImageDraw.Draw(image).point((20, 20), fill=(254, 254, 254))  # One pixel of 1,600: under WHITE_LEFT_SHARE.
        self.assertEqual(export_sprite.white_left(image, self.white_to_alpha(image)), [])


class RequestFileTests(unittest.TestCase):
    def test_every_baseline_image_exists(self):
        import pathlib
        import review_page
        generated = pathlib.Path(ROOT) / 'assets' / 'phobos-medical' / 'generated'
        baselines = review_page.baselines_for(generated)
        self.assertIn('oxygen-concentrator', baselines)
        for subject, entry in baselines.items():
            self.assertTrue((generated / entry['src']).is_file(), subject)

    def test_the_stand_in_reference_is_kept_off_main_and_archived(self):
        # Our reference drawings are not on main (owner, 7 Nov 2026): assets/*/references/ is ignored, and the art-references
        # branch keeps each one under drawings/. A clean checkout of main (CI) has neither the file nor that branch; the test
        # once asked for the file itself and failed there on every commit, skipping every .NET step after it.
        import json
        import subprocess
        with open(os.path.join(ROOT, 'assets', 'phobos-medical', 'requests', 'first-batch.json'), encoding='utf-8') as file:
            subject = next(r for r in json.load(file) if r['name'] == 'oxygen-concentrator-from-stand-in')
        reference = subject['references'][0]
        self.assertRegex(reference, r'^assets/[^/]+/references/')
        self.assertIs(subject['lora_comparison'], False)
        git = ['git', '-c', 'core.fsmonitor=false']
        branch = subprocess.run(git + ['rev-parse', '--verify', '--quiet', 'origin/art-references'], cwd=ROOT,
                                capture_output=True, check=False)
        if branch.returncode != 0:
            self.skipTest('this checkout has no art-references branch (a clean checkout of main)')
        archived = subprocess.run(git + ['cat-file', '-e', 'origin/art-references:drawings/' + os.path.basename(reference)],
                                  cwd=ROOT, capture_output=True, check=False)
        self.assertEqual(archived.returncode, 0, 'the art-references branch should keep ' + os.path.basename(reference))

    def test_the_medical_requests_build_valid_graphs_with_no_server(self):
        spec = importlib.util.spec_from_file_location('generate_art_for_requests', os.path.join(ROOT, 'scripts', 'generate-art.py'))
        art = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(art)
        for name in ('first-batch.json', 'test-run.json'):
            graphs = art.preview_graphs(os.path.join(ROOT, 'assets', 'phobos-medical', 'requests', name))
            self.assertTrue(graphs)


class ArtRunLoadsTests(unittest.TestCase):
    def test_the_runner_imports_and_needs_a_stop_time(self):
        spec = importlib.util.spec_from_file_location('art_run', os.path.join(ROOT, 'scripts', 'art-run.py'))
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        with self.assertRaises(SystemExit):
            stderr, sys.stderr = sys.stderr, open(os.devnull, 'w')
            try:
                module.main(['generate', 'nothing.json'])
            finally:
                sys.stderr.close()
                sys.stderr = stderr


class NightSafeCopiesTests(unittest.TestCase):
    """21 Nov 2026: every night ends with safe copies of what cannot be made again; a failure is a line, never the night's."""

    def setUp(self):
        from unittest import mock
        spec = importlib.util.spec_from_file_location('art_run_night', os.path.join(ROOT, 'scripts', 'art-run.py'))
        self.art_run = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(self.art_run)
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.plan = os.path.join(self.folder.name, 'night.json')
        with open(self.plan, 'w', encoding='utf-8') as handle:
            json.dump([{'run': ['scripts/settings.py']}], handle)
        self.commands = []
        for name, value in (('run_step', self.fake_step), ('stay_awake', lambda on: None)):
            patch = mock.patch.object(self.art_run, name, value)
            patch.start()
            self.addCleanup(patch.stop)

    def fake_step(self, command):
        self.commands.append(command)
        return 1, 'K:/copies/_safe-copies/runs/x.json'

    def night(self, *extra):
        with open(os.devnull, 'w', encoding='utf-8') as quiet:
            stdout, sys.stdout = sys.stdout, quiet
            try:
                code = self.art_run.main(['night', self.plan, '--stop-at', '23:59', *extra])
            finally:
                sys.stdout = stdout
        summaries = [n for n in os.listdir(self.folder.name) if n.startswith('night-')]
        with open(os.path.join(self.folder.name, summaries[0]), encoding='utf-8') as handle:
            return code, handle.read()

    def test_the_night_ends_with_safe_copies_and_a_failure_does_not_fail_it(self):
        code, summary = self.night()
        self.assertEqual(code, 0)
        self.assertEqual(len(self.commands), 2)
        # Kit 1.71.0: one run of every list on the games list (this repository's, every game's, the notes), then every copy
        # checked (22 Nov 2026).
        self.assertEqual(self.commands[1], self.art_run.SAFE_COPIES)
        self.assertTrue(self.commands[1][1].endswith('safe-copies.py'))
        self.assertEqual(self.commands[1][2:], ['run-all', '--verify'])
        self.assertIn('| safe copies of everything |', summary)
        self.assertIn('problems, exit code 1', summary)

    def test_no_safe_copies_skips_them(self):
        code, summary = self.night('--no-safe-copies')
        self.assertEqual(len(self.commands), 1)
        self.assertNotIn(self.art_run.SAFE_COPIES, self.commands)
        self.assertNotIn('safe copies', summary)


if __name__ == '__main__':
    unittest.main()


class PreviewTests(unittest.TestCase):
    def setUp(self):
        try:
            from PIL import Image
        except ImportError:
            self.skipTest('needs Pillow')
        import make_preview
        self.make_preview = make_preview
        self.Image = Image

    def test_any_background_becomes_a_640_by_360_preview(self):
        for size in ((1280, 720), (1024, 1536), (2000, 500)):
            preview = self.make_preview.make_preview(self.Image.new('RGB', size, (200, 200, 200)), 'Water Tap', 'A line')
            self.assertEqual(preview.size, (640, 360))

    def test_the_lower_part_is_darkened_for_the_text_and_the_top_is_not(self):
        preview = self.make_preview.make_preview(self.Image.new('RGB', (1280, 720), (200, 200, 200)), 'X')
        self.assertEqual(preview.getpixel((630, 10)), (200, 200, 200))
        self.assertLess(preview.getpixel((630, 355))[0], 60)


class RetrainTests(unittest.TestCase):
    def test_settings_come_only_from_the_options_given(self):
        args = lora_experiment.argparse.Namespace(steps=2500, lr=None, resolutions='768,1024')
        self.assertEqual(lora_experiment.settings_from(args), {'steps': 2500, 'resolutions': [768, 1024]})

    def test_the_new_settings_reach_the_training_config(self):
        config = lora_experiment.training_config('v2', 'd', 'o', 't', {'steps': 2500, 'resolutions': [768, 1024]})
        process = config['config']['process'][0]
        self.assertEqual(process['train']['steps'], 2500)
        self.assertEqual(process['datasets'][0]['resolution'], [768, 1024])
        self.assertEqual(process['train']['lr'], lora_experiment.TRAINING['lr'])
