"""The towns' notice boards and their everyday letters (Radio 0.590.0) say only what is so, and every notice can always be put together.

What is so of a town is worked out in TownTruths: each truth has a topic and the facts it tells. A line about that topic may use those facts and no other, on the board and in a letter alike; the
game's grammar would give up on it, and say so only in the log. A small notice claims nothing, so it is told nothing.
"""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_joint_letters import SYMBOL, Grammar
from tests.test_world_letters import COMMON, packs, read

ROOT = Path(__file__).resolve().parents[1]
RADIO = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Radio'
BOARDS = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'Boards'
KEYED = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Languages' / 'English' / 'Keyed'
# What TownBoards.Words tells every notice, and a letter's own words tell every letter.
FACTS = {'town', 'faction', 'season'}
LETTER_FACTS = FACTS | {'writer', 'home'}
# What a fact can say, where a line asks for one: only these are asked about.
SAID = {'price': ('low', 'usual', 'high')}
# The most words a notice has, once its names are in it: a card holds four lines.
MOST = 40


def truths():
    """Every topic that is so of a town, with the facts TownTruths tells of it."""
    code = (BOARDS / 'TownTruths.cs').read_text(encoding='utf-8')
    names = dict(re.findall(r'\b(\w+) = "(\w+)"', code[code.index('public const string'):code.index('public static readonly string[] Topics')]))
    listed = re.search(r'string\[\] Topics = \{ ([^}]*) \}', code)[1].split(', ')
    assert set(listed) == set(names), 'a topic is not in the list'
    found = {name: set() for name in names.values()}
    for line in code.splitlines():
        if match := re.search(r'\bAdd\((\w+), ', line):
            if match[1] in names:
                found[names[match[1]]] |= set(re.findall(r'\("(\w+)", ', line))
    goods = set(re.findall(r'\("(\w+)", ', code[code.index('add(spare ? Spare : Short'):code.index('static string Silver')]))
    found['spare'] = found['short'] = goods
    return found


class TownBoards(Grammar):
    @classmethod
    def setUpClass(cls):
        root = ET.parse(RADIO / 'Boards.xml').getroot()
        cls.truths = truths()
        cls.code = (BOARDS / 'BoardWorkers.cs').read_text(encoding='utf-8')
        _, cls.packs = packs(root)
        cls.sections = {each.findtext('defName'): int(each.findtext('order')) for each in root.iter('Phobos.Radio.BoardSectionDef')}
        cls.notices = []
        for each in root.iter('Phobos.Radio.BoardNoticeDef'):
            of = lambda name: [item.text for item in each.findall(name + '/li')]
            worker = each.findtext('workerClass').rsplit('.', 1)[-1]
            cls.notices.append(dict(name=each.findtext('defName'), worker=worker, section=each.findtext('section'), words=each.findtext('words'), facts=set(of('facts')),
                                    topics=of('topics') or of('events') or ['']))

    def told(self, notice, topic):
        """What a notice's worker tells it of one topic."""
        if notice['worker'] == 'BoardOwnNews':
            return self.truths[topic]
        start = self.code.index('class ' + notice['worker'] + ' ')
        body = self.code[start:self.code.find('\npublic class ', start) if '\npublic class ' in self.code[start:] else len(self.code)]
        return set(re.findall(r'\["(\w+)"\] = ', body))

    def test_what_is_so_of_a_town_is_told_on_the_boards(self):
        self.assertGreaterEqual(len(self.truths), 16)
        self.assertEqual({'count', 'other'}, self.truths['guests'])
        self.assertEqual({'goods', 'weight', 'price'}, self.truths['short'])
        told = {topic for notice in self.notices if notice['worker'] == 'BoardOwnNews' for topic in notice['topics']}
        self.assertEqual(set(self.truths), told)

    def test_every_notice_has_its_section_and_its_worker(self):
        self.assertGreaterEqual(len(self.notices), 11)
        self.assertEqual(len(self.sections), len(set(self.sections.values())))
        for notice in self.notices:
            self.assertIn(notice['section'], self.sections, notice['name'])
            self.assertIn('class ' + notice['worker'] + ' ', self.code, notice['name'])
            self.assertEqual(notice['facts'], set().union(*(self.told(notice, topic) for topic in notice['topics'])), notice['name'])
        self.assertEqual(set(self.sections), {notice['section'] for notice in self.notices})

    def test_a_small_notice_claims_nothing(self):
        for notice in self.notices:
            if notice['worker'] == 'BoardSmallNotice':
                self.assertFalse(set(notice['topics']) & set(self.truths), notice['name'])
                self.assertFalse(notice['facts'], notice['name'])

    def test_every_notice_can_be_put_together(self):
        for notice in self.notices:
            rules = self.packs[notice['words']]
            asked = {name for _, asks, _ in rules for name, _, _ in asks} - {'topic'}
            self.assertLessEqual(asked, set(SAID), notice['name'])
            for name, _, value in (ask for _, asks, _ in rules for ask in asks):
                self.assertIn(value, notice['topics'] if name == 'topic' else SAID[name], notice['name'])
            for topic in notice['topics']:
                for said in itertools.product(*(SAID[name] for name in sorted(asked))):
                    self.check_resolves(notice['name'], 'r_notice', rules, FACTS | self.told(notice, topic), dict(zip(sorted(asked), said), topic=topic))

    def test_every_topic_has_its_own_words_and_none_is_long(self):
        for notice in self.notices:
            rules = [(asks, text) for word, asks, text in self.packs[notice['words']] if word == 'r_notice']
            for topic in notice['topics']:
                ways = [text for asks, text in rules if ('topic', '==', topic) in asks or not topic or len(notice['topics']) == 1 and not asks]
                self.assertGreaterEqual(len(ways), 2, f'{notice["name"]}: {topic}')
            for _, text in rules:
                self.assertLessEqual(len(SYMBOL.sub('x', text).split()), MOST, text)

    def test_a_letter_of_everyday_news_tells_only_what_is_so(self):
        """The same truths, by letter: whatever a topic is not told, no line about it may use. Any other topic of its is small talk."""
        root = read()
        _, words = packs(root)
        letter = next(each for each in root.iter('Phobos.Radio.WorldLetterDef') if each.findtext('workerClass').endswith('.WorldLetterTrueNews'))
        rules = words[letter.findtext('words')] + words[COMMON]
        topics = [each.text for each in letter.findall('topics/li')]
        self.assertGreaterEqual(len(set(topics) & set(self.truths)), 15)
        self.assertGreaterEqual(len(set(topics) - set(self.truths)), 4)
        for topic in topics:
            for start in ('r_subject', 'r_letter'):
                self.check_resolves('everyday news', start, rules, LETTER_FACTS | {'who', 'whom'} | self.truths.get(topic, set()), dict(topic=topic, friend='true', helped='false', outcome=''))
        code = (ROOT / 'src' / 'PhobosRadio' / 'Services' / 'WorldLetters.cs').read_text(encoding='utf-8')
        told = set(re.findall(r'Say\(affair, "(\w+)", Of\("\1"\)\)', code))
        self.assertEqual(set().union(*(self.truths[topic] for topic in topics if topic in self.truths)) - {'price'}, told)

    def test_no_words_of_ours_claim_a_birth_or_a_wedding(self):
        """Nobody counts them in the world's towns, so nothing the colony hears may tell of one."""
        claims = re.compile(r'\b(was born|is born|were born|new baby|got married|were married|wedding was|gave birth)\b', re.I)
        for path in (RADIO / 'Boards.xml', RADIO / 'WorldMail.xml', RADIO / 'RadioWorld.xml'):
            for line in path.read_text(encoding='utf-8').splitlines():
                self.assertIsNone(claims.search(line), f'{path.name}: {line.strip()}')


if __name__ == '__main__':
    unittest.main()
