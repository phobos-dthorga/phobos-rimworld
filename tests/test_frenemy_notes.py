"""A frenemy's note can always be put together, in every state (Radio 0.226.0), and the Defs agree with the code that reads them."""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from test_joint_letters import Grammar, packs
from test_tapes import members

ROOT = Path(__file__).resolve().parents[1]
RADIO = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Radio'
DEFS, FRIENDS = RADIO / 'Frenemies.xml', RADIO / 'PenPals.xml'
LETTERS = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'FrenemyLetters.cs'
NOTES = members(ROOT / 'src' / 'PhobosRadio' / 'Physics' / 'FrenemyRule.cs', 'FrenemyNote')
YES = ('true', 'false')


def kind(path):
    return ET.parse(path).getroot().find('Phobos.Framework.Correspondence.PhobosCorrespondenceDef')


EXTENSION = kind(DEFS).find('modExtensions/li')
TOPICS = [topic.findtext('name') for topic in EXTENSION.find('topics')] + ['quiet']


class FrenemyWords(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.rules = packs(DEFS)['PhobosRadio_FrenemyWords']
        code = LETTERS.read_text(encoding='utf-8')
        cls.facts = set(re.findall(r'Rule_String\("(\w+)"', code))
        cls.questions = set(re.findall(r'Constants\["(\w+)"\]', code))
        cls.given = {'note': NOTES, 'before': ['None'] + NOTES, 'near': YES, 'about': TOPICS, 'hasthing': YES, 'haswhom': YES}

    def test_lines_ask_and_use_only_what_a_note_is_told(self):
        self.assertEqual(set(self.given), self.questions)
        self.assertEqual({'reader', 'writer', 'thing', 'whom'}, self.facts)
        self.check_lines('PhobosRadio_FrenemyWords', self.rules, self.questions, {'thing': ('hasthing', 'true'), 'whom': ('haswhom', 'true')})
        for _, asks, text in self.rules:
            for name, _, value in asks:
                self.assertIn(value, self.given[name], text)

    def test_every_note_can_be_put_together(self):
        names = list(self.given)
        for values in itertools.product(*self.given.values()):
            self.check_resolves('a note', 'r_note', self.rules, self.facts, dict(zip(names, values)))

    def test_there_is_a_choice_of_words_however_little_there_is_to_tell(self):
        plain = {'near': 'true', 'about': 'quiet', 'hasthing': 'false', 'haswhom': 'false'}
        for word in ('barb', 'good', 'dare', 'kind', 'grumble', 'thanks'):
            lines = [text for name, asks, text in self.rules if name == word and all(plain.get(asked) == value for asked, _, value in asks)]
            self.assertGreaterEqual(len(lines), 4, word)


class FrenemyDefs(unittest.TestCase):
    def test_the_moods_stand_in_the_order_of_the_code(self):
        thought = next(each for each in ET.parse(DEFS).getroot().iter('ThoughtDef') if each.findtext('defName') == EXTENSION.findtext('letterThought'))
        moods = [float(stage.findtext('baseMoodEffect')) for stage in thought.find('stages')]
        self.assertEqual(len(NOTES), len(moods))
        self.assertEqual(['Barb'], [note for note, mood in zip(NOTES, moods) if mood < 0])

    def test_each_kind_names_the_other_for_what_may_become_of_them(self):
        self.assertEqual(kind(FRIENDS).findtext('defName'), EXTENSION.findtext('friends'))
        self.assertEqual(kind(DEFS).findtext('defName'), kind(FRIENDS).findtext('modExtensions/li/fallsTo'))

    def test_they_tease_only_about_what_friends_write_about(self):
        friends = {topic.findtext('name'): [tale.text for tale in topic.find('tales')] for topic in kind(FRIENDS).find('modExtensions/li/topics')}
        for topic in EXTENSION.find('topics'):
            self.assertEqual(friends[topic.findtext('name')], [tale.text for tale in topic.find('tales')])

    def test_love_strangers_and_joining_are_not_for_them(self):
        for part in ('love', 'strangers', 'joins'):
            self.assertEqual('false', EXTENSION.findtext(part))


if __name__ == '__main__':
    unittest.main()
