"""scripts/art/sound_lora.py: the sound LoRA's comparison. No model, no graphics card, nothing made."""
import json
from pathlib import Path
import sys
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import sound_lora  # noqa: E402

SPEC = json.loads((ROOT / 'assets/phobos-sounds/lora/compare-aircraft-v1.json').read_text(encoding='utf-8'))


class JobTests(unittest.TestCase):
    def setUp(self):
        self.jobs = sound_lora.jobs(SPEC)

    def test_every_arm_gets_the_same_subjects_seeds_and_lengths(self):
        by_arm = {}
        for job in self.jobs:
            by_arm.setdefault(job['arm'], set()).add((job['subject'], job['seed'], job['seconds']))
        self.assertEqual(len(by_arm), len(SPEC['arms']))
        self.assertEqual(len({frozenset(each) for each in by_arm.values()}), 1)

    def test_the_trigger_is_there_only_with_the_lora(self):
        for job in self.jobs:
            self.assertEqual(job['prompt'].startswith(SPEC['trigger']), bool(job['strength']))

    def test_plain_sounds_come_before_the_lora_goes_on_each_model(self):
        for model in sound_lora.MODELS:
            strengths = [job['strength'] for job in self.jobs if job['model'] == model]
            self.assertEqual(strengths, sorted(strengths))
            self.assertEqual(strengths[0], 0)

    def test_every_file_name_is_its_own(self):
        self.assertEqual(len({job['file'] for job in self.jobs}), len(self.jobs))

    def test_a_record_names_the_lora_only_when_it_was_on(self):
        plain = next(job for job in self.jobs if not job['strength'])
        tuned = next(job for job in self.jobs if job['strength'])
        self.assertNotIn('lora', sound_lora.record(plain, SPEC, b''))
        self.assertEqual(sound_lora.record(tuned, SPEC, b'')['lora_trained_on'], SPEC['set'])


class TableTests(unittest.TestCase):
    def test_the_comb_counts_only_where_the_machine_has_one(self):
        reviewed = {'osprey-idle--a/x.flac': {'flags': []}, 'osprey-labour--a/x.flac': {'flags': [{'code': 'wrongcomb'}]},
                    'osprey-start--a/x.flac': {'flags': [{'code': 'whine'}]}}
        self.assertEqual(sound_lora.comb_table(SPEC, reviewed),
                         {'a': {'sounds': 3, 'other_flags': 1, 'with_comb': 2, 'comb_right': 1}})


if __name__ == '__main__':
    unittest.main()
