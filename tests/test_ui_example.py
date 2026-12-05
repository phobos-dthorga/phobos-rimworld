"""The UI kit example mod (examples/DthorgaUiExample) is whole, and the guide's examples are its files (docs/modding/ui-kit.md).

The guide marks each example with the file it is from, and every one must stand in that file word for word, so the guide cannot go out of date
unseen. The gate builds the example's code; this looks at what only the game would find at load: names, classes and texts.
"""

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_mail_example import MARK, inside, lines

ROOT = Path(__file__).resolve().parents[1]
EXAMPLE = ROOT / 'examples' / 'DthorgaUiExample'
GUIDE = ROOT / 'docs' / 'modding' / 'ui-kit.md'
PREFIX = 'DthorgaUiExample'
DEFS = {path.name: ET.parse(path).getroot() for path in sorted((EXAMPLE / 'Defs').glob('*.xml'))}
SOURCE = {path.name: path.read_text(encoding='utf-8') for path in sorted((EXAMPLE / 'Source').glob('*.cs'))}
KEYED = {each.tag: each.text or '' for path in (EXAMPLE / 'Languages' / 'English' / 'Keyed').glob('*.xml') for each in ET.parse(path).getroot()}
CODE = '\n'.join(SOURCE.values())
KIT_BASES = ('KitPanel', 'KitDialog', 'KitTab', 'KitWorldTab', 'KitMainTab')


class TheGuide(unittest.TestCase):
    def setUp(self):
        self.shown = MARK.findall(GUIDE.read_text(encoding='utf-8'))

    def test_every_example_marked_is_in_its_file_word_for_word(self):
        self.assertGreaterEqual(len(self.shown), 5)
        for name, text in self.shown:
            whole = lines((ROOT / name).read_text(encoding='utf-8'))
            for part in re.split(r'^\s*\.\.\.\s*$', text, flags=re.M):
                self.assertTrue(inside(lines(part), whole), f'{name} no longer has:\n{part}')

    def test_every_def_and_class_file_is_shown(self):
        self.assertLessEqual(set(DEFS) | set(SOURCE), {Path(name).name for name, _ in self.shown})


class TheMod(unittest.TestCase):
    def test_every_name_is_its_own(self):
        for name in (each.text for root in DEFS.values() for each in root.iter('defName')):
            self.assertTrue(name.startswith(PREFIX + '_'), name)

    def test_the_button_names_a_page_on_the_kit(self):
        pages = [each.text for root in DEFS.values() for each in root.iter('tabWindowClass')]
        self.assertEqual(len(pages), 1)
        space, _, short = pages[0].rpartition('.')
        self.assertRegex(CODE, r'\bclass ' + short + r' : KitMainTab\b')
        self.assertIn('namespace ' + space + ';', CODE)

    def test_every_screen_is_a_kit_kind(self):
        for name, text in SOURCE.items():
            for base in re.findall(r'\bclass \w+ : (\w+)', text):
                self.assertIn(base, KIT_BASES, name)

    def test_every_text_the_code_shows_is_written_and_every_one_written_is_shown(self):
        self.assertEqual(set(KEYED), set(re.findall(r'"(' + PREFIX + r'_\w+)"', CODE)))

    def test_every_blank_a_text_has_is_filled(self):
        self.assertEqual({blank for text in KEYED.values() for blank in re.findall(r'\{(\w+)\}', text)},
                         set(re.findall(r'\.Named\("(\w+)"\)', CODE)))


if __name__ == '__main__':
    unittest.main()
