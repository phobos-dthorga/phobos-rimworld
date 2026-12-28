"""The mail example mod (examples/DthorgaMailExample) is whole, and the guide's examples are its files (docs/development/radio-care-mail.md, CL44).

docs/modding/mail-and-data.md marks each example with the file it is from. Every one must stand in that file word for word, so the guide cannot go out of date
unseen; the gate builds the example's code, and this looks at what only the game would find at load: names, classes, texts and words that cannot be put together.
"""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests import test_pen_letters as pen, test_town_boards as boards, test_world_letters as world
from tests.test_joint_letters import PAPER_ONLY_IF, PAPERS_CODE, SYMBOL, Grammar, told

ROOT = Path(__file__).resolve().parents[1]
EXAMPLE = ROOT / 'examples' / 'DthorgaMailExample'
GUIDE = ROOT / 'docs' / 'modding' / 'mail-and-data.md'
PREFIX = 'DthorgaMailExample'
DEFS = {path.name: ET.parse(path).getroot() for path in sorted((EXAMPLE / 'Defs').glob('*.xml'))}
SOURCE = {path.name: path.read_text(encoding='utf-8') for path in sorted((EXAMPLE / 'Source').glob('*.cs'))}
MARK = re.compile(r'<!-- from (examples/\S+) -->\n+```(?:xml|csharp)\n(.*?)\n```', re.S)
# Elements whose text is the name of a Def.
NAMES = ('words', 'section', 'mail', 'letterThought', 'opinionThought', 'lostThought', 'folder', 'kind')


def lines(text):
    return [line.strip() for line in text.splitlines() if line.strip()]


def inside(part, whole):
    return any(whole[i:i + len(part)] == part for i in range(len(whole) - len(part) + 1))


def own_lines(pack):
    """A pack's lines without those it takes in from ours, as the other tests read them."""
    alone = ET.fromstring(ET.tostring(pack))
    for include in alone.findall('include'):
        alone.remove(include)
    defs = ET.Element('Defs')
    defs.append(alone)
    return world.packs(defs)[0][pack.findtext('defName')]


class TheGuide(unittest.TestCase):
    def setUp(self):
        self.shown = MARK.findall(GUIDE.read_text(encoding='utf-8'))

    def test_every_example_marked_is_in_its_file_word_for_word(self):
        for name, text in self.shown:
            whole = lines((ROOT / name).read_text(encoding='utf-8'))
            # A line that is only "..." leaves something out.
            for part in re.split(r'^\s*\.\.\.\s*$', text, flags=re.M):
                self.assertTrue(inside(lines(part), whole), f'{name} no longer has:\n{part}')

    def test_every_file_of_the_example_is_shown(self):
        self.assertEqual(set(DEFS) | set(SOURCE), {Path(name).name for name, _ in self.shown})


class TheMod(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ours = {name.text for mod in ('PhobosFramework', 'PhobosRadioFramework') for path in (ROOT / 'mods' / mod).rglob('Defs/**/*.xml') for name in ET.parse(path).getroot().iter('defName')}
        cls.own = {name.text for root in DEFS.values() for name in root.iter('defName')}
        cls.code = {PREFIX: '\n'.join(SOURCE.values()), 'Phobos': '\n'.join(
            path.read_text(encoding='utf-8') for folder in ('PhobosFramework', 'PhobosRadio') for path in (ROOT / 'src' / folder).rglob('*.cs') if 'obj' not in path.parts)}

    def test_every_name_is_its_own(self):
        for name in self.own:
            self.assertTrue(name.startswith(PREFIX + '_'), name)

    def test_every_def_it_names_is_there(self):
        named = {each.text for root in DEFS.values() for tag in NAMES for each in root.iter(tag)}
        named |= {each.text for root in DEFS.values() for path in ('.//include/li', './/kinds/li') for each in root.iterfind(path)}
        self.assertGreater(len(named), 8)
        self.assertEqual(set(), named - self.ours - self.own)

    def test_every_class_it_names_is_there(self):
        classes = {each.text for root in DEFS.values() for each in root.iter('workerClass')} | {each.get('Class') for root in DEFS.values() for each in root.iter('li') if each.get('Class')}
        classes |= {each.tag for root in DEFS.values() for each in root if '.' in each.tag}
        self.assertGreater(len(classes), 8)
        for name in classes:
            space, _, short = name.rpartition('.')
            code = self.code[space.split('.')[0]]
            self.assertRegex(code, r'\bclass ' + short + r'\b', name)
            self.assertIn('namespace ' + space + ';', code, name)

    def test_every_text_the_code_shows_is_written_and_every_one_written_is_shown(self):
        written = {each.tag for path in (EXAMPLE / 'Languages' / 'English' / 'Keyed').glob('*.xml') for each in ET.parse(path).getroot()}
        self.assertEqual(written, set(re.findall(r'"(' + PREFIX + r'_\w+)"\.Translate', self.code[PREFIX])))


class TheWords(Grammar):
    def test_the_watchers_letters_can_be_put_together(self):
        root, letters = DEFS['Friends_NoCode.xml'], pen.PenPalWords
        letters.setUpClass()
        topics = [each.text for each in root.iterfind('.//topics/li/name')] + ['loss', 'quiet']
        self.assertLessEqual(set(topics), set(pen.TOPICS))
        added, asked_for = own_lines(root.find('RulePackDef')), {word for word, _, _ in letters.rules}
        for word, asks, text in added:
            self.assertIn(word, asked_for, 'no letter asks for this line: ' + text)
            for name, _, value in asks:
                self.assertIn(value, letters.given[name], text)
        for topic, heard in itertools.product(topics, ['none'] + topics):
            self.check_resolves('watchers', 'r_ours', letters.rules + added, letters.facts, letters.state(letters, first='false', topic=topic, heard=heard))

    def test_the_outline_can_be_put_together(self):
        rules = own_lines(DEFS['Paper_NoCode.xml'].find('RulePackDef'))
        facts, questions = told(PAPERS_CODE)
        self.check_lines('outline', rules, questions, PAPER_ONLY_IF)
        for root, thing, field in itertools.product(('r_title', 'r_summary'), ('true', 'false'), ('true', 'false')):
            self.check_resolves('outline', root, rules, facts, dict(stage='0', kind='', shape='Climbs', hasThing=thing, hasField=field))

    def test_the_bets_letters_can_be_put_together(self):
        root = DEFS['LongAffair_NoCode.xml']
        self.assertIn(root.findtext('.//waitsFor'), {name.text for name in world.read().iter('defName')})
        rules = own_lines(root.find('RulePackDef'))
        parts = {word for word, _, _ in rules if word.startswith('r_')}
        self.assertEqual(parts, {'r_subject', 'r_letter', 'r_latersubject', 'r_later'})
        common = world.packs(world.read())[1][world.COMMON]
        for part, friend in itertools.product(parts, ('true', 'false')):
            self.check_resolves('the bet', part, rules + common, world.FACTS, dict(topic='', outcome='', friend=friend, helped='false'))

    def test_the_notices_can_be_put_together(self):
        root, true = DEFS['Notice_NoCode.xml'], boards.truths()
        packs = {pack.findtext('defName'): own_lines(pack) for pack in root.iter('RulePackDef')}
        notices = list(root.iter('Phobos.Radio.BoardNoticeDef'))
        self.assertEqual(len(notices), 2)
        for notice in notices:
            own = notice.findtext('workerClass').endswith('.BoardOwnNews')
            for topic in (each.text for each in notice.findall('topics/li')):
                self.assertEqual(own, topic in true, topic)
                self.check_resolves(notice.findtext('defName'), 'r_notice', packs[notice.findtext('words')], boards.FACTS | true.get(topic, set()), dict(topic=topic))

    def test_the_lost_mules_letters_can_be_put_together(self):
        root, code = DEFS['WorldLetter.xml'], SOURCE['LostMule.cs']
        facts = {each.text for each in root.iterfind('.//facts/li')}
        self.assertEqual(facts, set(re.findall(r'Say\(affair, "(\w+)"', code)))
        rules = own_lines(root.find('RulePackDef'))
        parts = {word for word, _, _ in rules if word.startswith('r_')}
        self.assertEqual(parts, {'r_subject', 'r_letter'} | set(re.findall(r'"(r_\w+)"', code)))
        self.assertLessEqual({word for word, _, _ in rules} - parts, {symbol for _, _, text in rules for symbol in SYMBOL.findall(text)})
        common = world.packs(world.read())[1][world.COMMON]
        for part, friend in itertools.product(parts, ('true', 'false')):
            self.check_resolves('lost mule', part, rules + common, world.FACTS | facts, dict(topic='', outcome='', friend=friend, helped='false'))


if __name__ == '__main__':
    unittest.main()
