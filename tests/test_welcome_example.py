"""The welcome kit's example mod (examples/DthorgaWelcomeExample) is whole, its news is what the kit makes of its changelog, and the
guide's examples are its files (docs/modding/welcome-kit.md).

The guide marks each example with the file it is from, and every one must stand in that file word for word. The news is checked by the
same one file a modder downloads (the kit's dthorga-welcome.py, bundled here as the reference site bundles it), run alone. The gate's
"check examples/DthorgaWelcomeExample" step checks the Defs' fields against D'thorga Framework's classes, and its build step the code; this looks at what
those do not.
"""

import io
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_mail_example import MARK, inside, lines

ROOT = Path(__file__).resolve().parents[1]
KIT = ROOT / 'external' / 'phobos-modkit' / 'python'
if str(KIT) not in sys.path:
    sys.path.insert(0, str(KIT))   # the pinned kit's bundle command, as scripts/reference-site.py reaches it
EXAMPLE = ROOT / 'examples' / 'DthorgaWelcomeExample'
GUIDE = ROOT / 'docs' / 'modding' / 'welcome-kit.md'
PREFIX = 'DthorgaWelcomeExample'
SCRIPT = ROOT / 'external' / 'phobos-modkit' / 'bundles' / 'dthorga-welcome.py'
NEWS = ['news', '--changelog', 'CHANGELOG.md', '--prefix', PREFIX + '_News', '--out', 'Defs/News.xml']
DEFS = {path.name: ET.parse(path).getroot() for path in sorted((EXAMPLE / 'Defs').glob('*.xml'))}
SOURCE = {path.name: path.read_text(encoding='utf-8') for path in sorted((EXAMPLE / 'Source').glob('*.cs'))}
KEYED = ET.parse(EXAMPLE / 'Languages' / 'English' / 'Keyed' / 'DthorgaWelcomeExample.xml').getroot()


def defs(tag):
    return [each for root in DEFS.values() for each in root if each.tag == 'Phobos.Framework.' + tag]


class TheGuide(unittest.TestCase):
    def setUp(self):
        self.shown = MARK.findall(GUIDE.read_text(encoding='utf-8'))

    def test_every_example_marked_is_in_its_file_word_for_word(self):
        self.assertGreaterEqual(len(self.shown), 7)
        for name, text in self.shown:
            whole = lines((ROOT / name).read_text(encoding='utf-8'))
            self.assertTrue(inside(lines(text), whole), f'{name} no longer has:\n{text}')

    def test_every_def_file_is_shown(self):
        self.assertLessEqual(set(DEFS), {Path(name).name for name, _ in self.shown})

    def test_the_command_the_guide_and_readme_give_is_the_one_checked_here(self):
        command = 'python dthorga-welcome.py ' + ' '.join(NEWS)
        for page in (GUIDE, EXAMPLE / 'README.md'):
            self.assertIn(command, page.read_text(encoding='utf-8'), f'{page.name} gives another command')

    def test_the_download_is_published_on_the_reference_site(self):
        settings = (ROOT / 'config' / 'reference-site.json').read_text(encoding='utf-8')
        self.assertIn(SCRIPT.relative_to(ROOT).as_posix(), settings)
        self.assertIn('docs/modding/welcome-kit.md', settings)


class TheNews(unittest.TestCase):
    """The committed news is what the downloaded file makes of the changelog now: run alone, isolated from this repository and the kit."""

    def test_the_downloaded_file_finds_the_news_current(self):
        from phobos_modkit.bundle_cli import main as bundle
        temp = Path(tempfile.mkdtemp())
        try:
            one = temp / 'dthorga-welcome.py'
            self.assertEqual(bundle([str(SCRIPT), '--python', '3.10', '--out', str(one)], out=io.StringIO()), 0)
            alone = subprocess.run([sys.executable, '-I', str(one)] + NEWS + ['--check'], cwd=str(EXAMPLE), capture_output=True,
                                   text=True, stdin=subprocess.DEVNULL)
            self.assertEqual(alone.stderr, '')
            self.assertEqual(alone.returncode, 0, 'Defs/News.xml is out of date: make it again as README.md says\n' + alone.stdout)
        finally:
            shutil.rmtree(temp, ignore_errors=True)

    def test_the_newest_page_has_its_headline_and_a_tab_for_modders(self):
        news = {each.findtext('version'): each for each in defs('News.PhobosNewsDef')}
        self.assertEqual(set(news), {'1.0.0', '1.1.0'})
        newest = news['1.1.0']
        self.assertEqual(newest.findtext('label'), 'Your colonists are greeted when a new colony lands')
        self.assertIsNotNone(newest.find('modderSections'))
        self.assertIsNone(news['1.0.0'].find('modderSections'))


class TheMod(unittest.TestCase):
    def test_every_def_carries_the_prefix(self):
        for root in DEFS.values():
            for each in root:
                self.assertTrue(each.findtext('defName', '').startswith(PREFIX + '_'), each.findtext('defName'))

    def test_the_question_names_the_setting_the_code_registers(self):
        (question,) = defs('Setup.PhobosSetupQuestionDef')
        registered = re.search(r'GreetingId = "([^"]+)"', SOURCE['WelcomeExampleMod.cs']).group(1)
        self.assertEqual(question.findtext('setting'), registered)
        self.assertIn('SetupSettings.Tick(GreetingId', SOURCE['WelcomeExampleMod.cs'])

    def test_the_features_join_the_card(self):
        (card,) = defs('Setup.PhobosSetupPageDef')
        (features,) = defs('Setup.PhobosSetupFeaturesDef')
        self.assertEqual(features.findtext('card'), card.findtext('defName'))
        self.assertTrue(all(li.findtext('label') for li in features.find('features')))

    def test_every_first_step_uses_each_name_it_gives(self):
        (first,) = defs('Setup.PhobosFirstStepsDef')
        for step in first.find('steps'):
            text = step.findtext('text')
            for name in step.find('names'):
                self.assertIn('{' + name.findtext('key') + '}', text)
                self.assertTrue(name.findtext('thing') or name.findtext('research'))

    def test_every_key_the_code_translates_has_its_english(self):
        keys = {each.tag for each in KEYED}
        used = {key for text in SOURCE.values() for key in re.findall(r'"(\w+)"\.Translate\(', text)}
        self.assertTrue(used)
        self.assertLessEqual(used, keys)
        self.assertTrue(all(key.startswith(PREFIX + '_') for key in keys))


if __name__ == '__main__':
    unittest.main()
