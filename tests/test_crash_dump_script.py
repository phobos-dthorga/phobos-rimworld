"""scripts/crash-dump.py: what it passes on to the kit's crash-dump, with RimWorld's Crashes folder (kit 1.203.0)."""
import importlib.util
import os
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]


def load(name, relative):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, relative))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


SCRIPT = load('crash_dump_script', 'scripts/crash-dump.py')


class ArgumentsTests(unittest.TestCase):
    def test_no_file_named_reads_rimworld_and_its_crashes_folder(self):
        self.assertEqual(SCRIPT.arguments([], 'C:/Crashes'), ['--program', 'RimWorld', '--also', 'C:/Crashes'])

    def test_without_a_crashes_folder_only_rimworlds_dumps(self):
        self.assertEqual(SCRIPT.arguments(['--list'], None), ['--program', 'RimWorld', '--list'])

    def test_an_options_value_is_not_a_file(self):
        self.assertEqual(SCRIPT.arguments(['--list', '--top', '3'], 'C:/Crashes')[:4], ['--program', 'RimWorld', '--also', 'C:/Crashes'])

    def test_a_file_named_is_passed_as_it_is(self):
        self.assertEqual(SCRIPT.arguments(['C:/a.zip', '--top', '30'], 'C:/Crashes'), ['C:/a.zip', '--top', '30'])

    def test_another_program_is_passed_as_it_is(self):
        self.assertEqual(SCRIPT.arguments(['--program', 'Other'], 'C:/Crashes'), ['--program', 'Other'])


if __name__ == '__main__':
    unittest.main()
