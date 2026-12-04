"""The words of children's talks with a ship's crew (Radio 0.182.0; docs/development/radio-orbit-gear.md, SG15) can always be put together.

As with the letters (test_joint_letters.py), the game's grammar gives up on a text when a [symbol] has no line that fits, and says so only
in the log. So every subject is checked in every state a talk can be in, and so is everything the code names.
"""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET

from test_joint_letters import RADIO, ROOT, SERVICES, SYMBOL, Grammar, fits, packs, told

SHIPS, RULES, CODE = RADIO / 'Ships.xml', RADIO / 'Rules.xml', SERVICES / 'ShipTalk.cs'
CARD_NOTES = 3
A_BEFORE = re.compile(r'\b[Aa]n? \[(cargo|land|weather)\]')


def states():
    for cargo, dark, space in itertools.product(('true', 'false'), repeat=3):
        yield dict(hasCargo=cargo, dark=dark, space=space)


class ShipTalk(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.rules = packs(SHIPS)['PhobosRadio_ShipTalk']
        cls.facts, cls.questions = told(CODE)
        cls.topics = [each.text for each in ET.parse(RULES).getroot().find('.//shipTalkTopics')]

    def test_lines_ask_and_use_only_what_the_talk_is_told(self):
        self.assertEqual({'child', 'ship', 'crew', 'home', 'weather', 'land', 'cargo'}, self.facts)
        self.check_lines('PhobosRadio_ShipTalk', self.rules, self.questions, {'cargo': ('hasCargo', 'true')})
        for word, _, text in self.rules:
            self.assertIsNone(A_BEFORE.search(text), text)
            self.assertLessEqual(set(SYMBOL.findall(text)), self.facts, word)

    def test_every_subject_has_questions_and_answers_whatever_is_so(self):
        self.assertGreaterEqual(len(self.topics), 10)
        self.assertEqual(len(self.topics), len(set(self.topics)))
        for state in states():
            self.assertEqual(set(state), self.questions)
            for root in ['hello', 'bye'] + [part + topic for topic in self.topics for part in ('q_', 'a_')]:
                self.check_resolves(root, root, self.rules, self.facts, state)
                fit = [text for word, asks, text in self.rules if word == root and fits(asks, state)]
                self.assertGreaterEqual(len(fit), 2, f'{root} when {state}')

    def test_no_line_is_for_a_subject_nobody_asks_about(self):
        self.assertEqual({'hello', 'bye'} | {part + topic for topic in self.topics for part in ('q_', 'a_')}, {word for word, _, _ in self.rules})

    def test_children_ask_and_crews_do_not_only_ask(self):
        for word, _, text in self.rules:
            if word.startswith('q_'):
                self.assertTrue(text.endswith('?'), text)

    def test_a_ships_card_has_its_notes(self):
        keyed = ET.parse(ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Languages' / 'English' / 'Keyed' / 'PhobosRadio_Ships.xml').getroot()
        for note in range(CARD_NOTES):
            self.assertTrue(keyed.findtext(f'PhobosRadioQsl_NoteShip{note}'))


if __name__ == '__main__':
    unittest.main()
