"""The news example mod (examples/DthorgaNewsExample) is whole, has no code, and the guide's examples are its files (docs/modding/news.md).

The guide marks each example with the file it is from, and every one must stand in that file word for word, so the guide cannot go out of date
unseen. The gate's "check examples/DthorgaNewsExample" step checks the Defs' fields against D'thorga Framework's classes; this looks at what that does not.
"""

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_mail_example import MARK, inside, lines

ROOT = Path(__file__).resolve().parents[1]
EXAMPLE = ROOT / 'examples' / 'DthorgaNewsExample'
GUIDE = ROOT / 'docs' / 'modding' / 'news.md'
PREFIX = 'DthorgaNewsExample'
NEWS_TAG = 'Phobos.Framework.News.PhobosNewsDef'
DEFS = {path.name: ET.parse(path).getroot() for path in sorted((EXAMPLE / 'Defs').glob('*.xml'))}


def news():
    return [each for root in DEFS.values() for each in root if each.tag == NEWS_TAG]


class TheGuide(unittest.TestCase):
    def setUp(self):
        self.shown = MARK.findall(GUIDE.read_text(encoding='utf-8'))

    def test_every_example_marked_is_in_its_file_word_for_word(self):
        self.assertGreaterEqual(len(self.shown), 5)
        for name, text in self.shown:
            whole = lines((ROOT / name).read_text(encoding='utf-8'))
            self.assertTrue(inside(lines(text), whole), f'{name} no longer has:\n{text}')

    def test_every_def_file_is_shown(self):
        self.assertLessEqual(set(DEFS), {Path(name).name for name, _ in self.shown})

    def test_every_field_of_the_def_is_in_its_table(self):
        source = (ROOT / 'src' / 'PhobosFramework' / 'News' / 'PhobosNewsDef.cs').read_text(encoding='utf-8')
        own = re.search(r'class PhobosNewsDef : Def\s*\{(.*?)\n    public override', source, re.S).group(1)
        fields = set(re.findall(r'public [\w<>?]+ (\w+)', own))
        table = GUIDE.read_text(encoding='utf-8').split('## Every field', 1)[1]
        for field in fields | {'defName', 'label', 'description'}:
            self.assertIn(f'| `{field}` |', table, field)

    def test_it_is_listed_with_the_guides(self):
        self.assertIn('news.md', (ROOT / 'docs' / 'modding' / 'README.md').read_text(encoding='utf-8'))
        self.assertIn('docs/modding/news.md', (ROOT / 'config' / 'reference-site.json').read_text(encoding='utf-8'))


class TheMod(unittest.TestCase):
    def test_it_has_no_code(self):
        """Its point: news needs no code. No source, no assembly, nothing to build."""
        for path in EXAMPLE.rglob('*'):
            self.assertNotIn(path.suffix, ('.cs', '.csproj', '.dll'), path.relative_to(ROOT).as_posix())

    def test_every_name_is_its_own(self):
        for each in news():
            self.assertTrue(each.findtext('defName').startswith(PREFIX + '_'), each.findtext('defName'))

    def test_it_shows_one_major_and_one_minor(self):
        majors = [each.findtext('major', 'true') for each in news()]
        self.assertEqual(['false', 'true'], sorted(majors))

    def test_links_are_web_addresses(self):
        for url in (each.text for root in DEFS.values() for each in root.iter('url')):
            self.assertRegex(url, r'^https?://')


if __name__ == '__main__':
    unittest.main()
