"""scripts/art-run.py's Stable Audio training files (the sound LoRA pilot, docs/development/sound-lora-pilot.md). Nothing runs."""
import importlib.util
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
_spec = importlib.util.spec_from_file_location('art_run_stable_audio', ROOT / 'scripts' / 'art-run.py')
art_run = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(art_run)


class StableAudioCommandTests(unittest.TestCase):
    def test_a_training_file_becomes_train_lora_with_its_settings(self):
        spec = {'trainer': 'stable-audio-3', 'model': 'small-sfx-base', 'data_dir': 'C:/sets/a/dataset', 'steps': 3000, 'rank': 16}
        command = art_run.stable_audio_command(Path('py.exe'), spec, Path('C:/sets/a'))
        self.assertEqual(command[1], 'scripts/train_lora.py')
        self.assertEqual(command[command.index('--model') + 1], 'small-sfx-base')
        self.assertEqual(command[command.index('--steps') + 1], '3000')
        self.assertEqual(Path(command[command.index('--save_dir') + 1]), Path('C:/sets/a/checkpoints'))

    def test_an_unknown_setting_does_not_pass(self):
        spec = {'trainer': 'stable-audio-3', 'data_dir': 'd', 'evil': '--rm'}
        self.assertNotIn('--evil', art_run.stable_audio_command(Path('py.exe'), spec, Path('f')))

    def test_a_file_without_the_trainer_is_refused(self):
        with self.assertRaises(ValueError):
            art_run.stable_audio_command(Path('py.exe'), {'data_dir': 'd'}, Path('f'))


if __name__ == '__main__':
    unittest.main()
