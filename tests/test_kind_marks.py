"""The marks of the kinds of satellite we ship (LC76 in docs/development/launch-control.md) cannot be mistaken for one another.

Each kind names its own shape and letter in its Def, so a slip there would reach players unseen: the rule keeps what a Def asks for. This test
reads the Defs and refuses:

- a kind of ours with no shape or no letter;
- two kinds with one outline (a shape, with or without its bar);
- two letters that mirror or look alike, by the rule's own list.
"""
import re
import unittest
import xml.etree.ElementTree as ElementTree
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RULE = ROOT / 'src' / 'PhobosFramework' / 'Rules' / 'KindMarkRule.cs'
KIND = 'Phobos.Framework.Space.PhobosSpaceKindDef'


def kinds():
    """Each shipped kind's Def name, outline and letter."""
    found = {}
    for path in sorted((ROOT / 'mods').glob('*/Common/**/Defs/**/*.xml')):
        if KIND not in path.read_text(encoding='utf-8-sig'):
            continue
        for node in ElementTree.parse(path).getroot().iter(KIND):
            if node.get('Abstract', '').lower() == 'true':
                continue
            found[node.findtext('defName')] = ((node.findtext('markShape'), node.findtext('markBar') == 'true'), node.findtext('markLetter'))
    return found


class KindMarksTests(unittest.TestCase):
    def setUp(self):
        self.kinds = kinds()
        source = RULE.read_text(encoding='utf-8')
        self.alike = re.findall(r'"([A-Z]+)"', re.search(r'Alike = new\[\] {([^}]*)}', source).group(1))
        self.shapes = set(re.findall(r'\w+', re.search(r'enum KindShape {([^}]*)}', source).group(1)))

    def test_the_kinds_are_read(self):
        self.assertGreaterEqual(len(self.kinds), 8)
        self.assertGreaterEqual(len(self.alike), 5)

    def test_each_kind_names_a_shape_and_one_capital(self):
        for name, ((shape, _), letter) in self.kinds.items():
            self.assertIn(shape, self.shapes, name)
            self.assertRegex(letter or '', r'^[A-Z]$', name)

    def test_no_two_share_an_outline(self):
        outlines = [outline for outline, _ in self.kinds.values()]
        self.assertEqual(len(outlines), len(set(outlines)), self.kinds)

    def test_no_two_letters_are_mistaken_for_each_other(self):
        letters = [letter for _, letter in self.kinds.values()]
        self.assertEqual(len(letters), len(set(letters)), self.kinds)
        for group in self.alike:
            self.assertLessEqual(len(set(group) & set(letters)), 1, f'{group}: {self.kinds}')


if __name__ == '__main__':
    unittest.main()
