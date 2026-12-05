"""The identity example mod (examples/DthorgaIdentityExample) is whole, and the guide's examples are its files (docs/modding/identity-cards.md).

The guide marks each example with the file it is from, and every one must stand in that file word for word, so the guide cannot go out of date
unseen. The gate builds the example's code; this looks at what only the game would find at load: names, classes and texts.
"""

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_mail_example import MARK, inside, lines

ROOT = Path(__file__).resolve().parents[1]
EXAMPLE = ROOT / 'examples' / 'DthorgaIdentityExample'
GUIDE = ROOT / 'docs' / 'modding' / 'identity-cards.md'
PREFIX = 'DthorgaIdentityExample'
DEFS = {path.name: ET.parse(path).getroot() for path in sorted((EXAMPLE / 'Defs').glob('*.xml'))}
SOURCE = {path.name: path.read_text(encoding='utf-8') for path in sorted((EXAMPLE / 'Source').glob('*.cs'))}
KEYED = {each.tag: each.text or '' for path in (EXAMPLE / 'Languages' / 'English' / 'Keyed').glob('*.xml') for each in ET.parse(path).getroot()}
CODE = '\n'.join(SOURCE.values())


class TheGuide(unittest.TestCase):
    def setUp(self):
        self.shown = MARK.findall(GUIDE.read_text(encoding='utf-8'))

    def test_every_example_marked_is_in_its_file_word_for_word(self):
        self.assertGreater(len(self.shown), 5)
        for name, text in self.shown:
            whole = lines((ROOT / name).read_text(encoding='utf-8'))
            # A line that is only "..." leaves something out.
            for part in re.split(r'^\s*\.\.\.\s*$', text, flags=re.M):
                self.assertTrue(inside(lines(part), whole), f'{name} no longer has:\n{part}')

    def test_every_def_and_class_file_is_shown(self):
        self.assertLessEqual(set(DEFS) | set(SOURCE), {Path(name).name for name, _ in self.shown})


class TheMod(unittest.TestCase):
    def test_every_name_is_its_own(self):
        for name in (each.text for root in DEFS.values() for each in root.iter('defName')):
            self.assertTrue(name.startswith(PREFIX + '_'), name)

    def test_every_worker_it_names_is_there(self):
        workers = [each.text for root in DEFS.values() for each in root.iter('workerClass')]
        self.assertEqual(len(workers), 2)
        for name in workers:
            space, _, short = name.rpartition('.')
            self.assertRegex(CODE, r'\bclass ' + short + r' : PhobosIdentityCardWorker\b', name)
            self.assertIn('namespace ' + space + ';', CODE, name)

    def test_every_text_the_code_shows_is_written_and_every_one_written_is_shown(self):
        self.assertEqual(set(KEYED), set(re.findall(r'"(' + PREFIX + r'_\w+)"\.Translate', CODE)))

    def test_every_blank_a_text_has_is_filled(self):
        self.assertEqual({blank for text in KEYED.values() for blank in re.findall(r'\{(\w+)\}', text)}, set(re.findall(r'\.Named\("(\w+)"\)', CODE)))

    def test_every_picture_key_starts_with_the_mods_name(self):
        keys = re.findall(r'"([^"]*):" \+ pawn\.thingIDNumber', CODE)
        self.assertEqual(len(keys), 2)
        for key in keys:
            self.assertTrue(key.startswith(PREFIX + '.'), key)


if __name__ == '__main__':
    unittest.main()
