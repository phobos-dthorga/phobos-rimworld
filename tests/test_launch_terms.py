"""Launch control's one table of terms (LC65 and LC83 in docs/development/launch-control.md) is whole.

The keys are chosen at run time by the Radio's display mode, so ``scripts/check-mod-layout.py``, which reads literal ``"Key".Translate(`` calls,
cannot see one that is missing. This test reads the table and the language file and refuses:

- a term whose three names are not ``PhobosLaunchTerm_NAME_Plain``, ``_Operator`` and ``_Engineer``;
- a name with no English text, or a text no term asks for;
- three names of one term that do not take the same placeholders;
- an explained word the guide's page "Reading launch control" does not list in the same words as its tip.
"""
import re
import unittest
import xml.etree.ElementTree as ElementTree
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TABLE = ROOT / 'src' / 'PhobosRadio' / 'Space' / 'LaunchTerms.cs'
TEXTS = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Languages' / 'English' / 'Keyed' / 'PhobosRadio_LaunchTerms.xml'
GUIDE = ROOT / 'docs' / 'player-guide' / 'reading-launch-control.md'
MODES = ('Plain', 'Operator', 'Engineer')
TERM = re.compile(r'new\("(\w+)", "(\w+)", "(\w+)"\)')
EXPLAINED = re.compile(r'KitDefinedTerm \w+ = new\(new\([^)]*\), "(\w+)_Explained"\)')


class LaunchTermsTests(unittest.TestCase):
    def setUp(self):
        table = TABLE.read_text(encoding='utf-8')
        self.terms = TERM.findall(table)
        self.explained = EXPLAINED.findall(table)
        self.texts = {node.tag: node.text or '' for node in ElementTree.parse(TEXTS).getroot()}

    def test_the_table_is_read(self):
        self.assertGreater(len(self.terms), 5)

    def test_each_term_names_its_three_modes(self):
        for names in self.terms:
            stem = names[0].rsplit('_', 1)[0]
            self.assertEqual(tuple(f'{stem}_{mode}' for mode in MODES), names)

    def test_every_name_has_a_text_and_every_text_a_term(self):
        asked = {name for names in self.terms for name in names} | {f'{stem}_Explained' for stem in self.explained}
        self.assertEqual(asked, set(self.texts))
        self.assertEqual([], [name for name, text in self.texts.items() if not text.strip()])

    def test_the_three_names_take_the_same_placeholders(self):
        for names in self.terms:
            taken = [set(re.findall(r'{(\w+)}', self.texts.get(name, ''))) for name in names]
            self.assertTrue(taken[0] == taken[1] == taken[2], f'{names[0]}: {taken}')

    def test_each_explained_word_is_in_the_table(self):
        self.assertGreater(len(self.explained), 5)
        for stem in self.explained:
            self.assertIn(stem, {names[0].rsplit('_', 1)[0] for names in self.terms})

    def test_the_guide_lists_each_explained_word_as_the_tips_say_it(self):
        lines = GUIDE.read_text(encoding='utf-8').splitlines()
        for stem in self.explained:
            cells = [self.texts[f'{stem}_{mode}'] for mode in MODES] + [self.texts[f'{stem}_Explained']]
            row = '| ' + ' | '.join(cell[0].upper() + cell[1:] for cell in cells) + ' |'
            self.assertIn(row, lines, f'{GUIDE.name}, under "What the words mean", needs this row:\n{row}')


if __name__ == '__main__':
    unittest.main()
