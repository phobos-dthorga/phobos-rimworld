"""The words of letters between home and the road (Radio 0.189.0) can always be put together, and say only what is so.

The game's grammar gives up on a text when a [symbol] has no line that fits, and says so only in the log. So every symbol is checked here against every state
a letter can be in, as tests/test_joint_letters.py does for a researcher's.
"""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_joint_letters import Grammar, fits, packs, told

ROOT = Path(__file__).resolve().parents[1]
DEFS = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Radio' / 'Road.xml'
CODE = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'RoadLetters.cs'
COMMON = 'PhobosRadio_OwnLetter'
ONLY_IF = {'companion': ('hasCompanion', 'true'), 'vehicle': ('hasVehicle', 'true'), 'town': ('lent', 'true')}
KINS = ('partner', 'family', 'friend', 'all')
PARTS = ('greeting', 'mind', 'closing')
# Only who writes from away tells of the journey, and only home tells of home.
AWAY, HOME = ('news', 'detail'), ('homenews', 'outside', 'wait', 'thanks')


class RoadLetters(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.packs = packs(DEFS)
        cls.facts, cls.questions = told(CODE)
        cls.manners = {each.findtext('defName'): each.findtext('words') for each in ET.parse(DEFS).getroot().iter('Phobos.Radio.LetterMannerDef')}

    def states(self):
        free = sorted(self.questions - {'kin'})
        for kin in KINS:
            for values in itertools.product(('true', 'false'), repeat=len(free)):
                yield dict(zip(free, values), kin=kin)

    def test_every_manner_has_its_words_and_one_is_for_anybody(self):
        self.assertGreaterEqual(len(self.manners), 8)
        for manner, words in self.manners.items():
            self.assertIn(words, self.packs, manner)
        anybody = [each for each in ET.parse(DEFS).getroot().iter('Phobos.Radio.LetterMannerDef') if each.find('traits') is None]
        self.assertGreaterEqual(len(anybody), 2)

    def test_lines_ask_and_use_only_what_the_letter_is_told(self):
        for pack, rules in self.packs.items():
            self.check_lines(pack, rules, self.questions, ONLY_IF)
            words = {word for word, _, _ in rules}
            for _, _, text in rules:
                for symbol in re.findall(r'\[(\w+)\]', text):
                    self.assertTrue(symbol in self.facts or symbol in words or symbol in PARTS, f'{pack}: [{symbol}] in {text}')

    def test_a_manners_lines_serve_both_ways(self):
        for manner, words in self.manners.items():
            for word, asks, text in self.packs[words]:
                self.assertIn(word, PARTS, manner)
                self.assertFalse({name for name, _, _ in asks} - {'kin', 'low'}, f'{manner}: {text}')
                self.assertFalse({'[place]', '[days]', '[weather]', '[home]'} & set(re.findall(r'\[\w+\]', text)), f'{manner}: {text}')
                if '[reader]' in text:
                    self.assertIn(('kin', '!=', 'all'), asks, f'{manner}: {text}')

    def test_every_letter_can_be_put_together(self):
        def known(state):
            return self.facts - {symbol for symbol, (name, value) in ONLY_IF.items() if state[name] != value} - ({'reader'} if state['kin'] == 'all' else set())
        # The shared parts in every state, and then each manner's own, which ask about two things only.
        for state in self.states():
            for root in ('r_home', 'r_road'):
                self.check_resolves(root, root, self.packs[COMMON], known(state) | set(PARTS), state)
        for manner, words in self.manners.items():
            for kin, low, part in itertools.product(KINS, ('true', 'false'), PARTS):
                state = dict.fromkeys(self.questions, 'false') | dict(kin=kin, low=low)
                self.check_resolves(manner, part, self.packs[words], known(state), state)

    def test_what_is_wrong_goes_first(self):
        for word, asks, text in self.packs[COMMON]:
            if word != 'detail':
                continue
            asked = {name: value for name, _, value in asks}
            self.assertIn('hurt', asked, text)
            self.assertTrue(asked['hurt'] == 'true' or 'hungry' in asked, text)

    def test_there_is_enough_to_say(self):
        quiet = dict.fromkeys(self.questions, 'false')
        for manner, words in self.manners.items():
            for kin in KINS:
                for part, least in (('greeting', 3), ('mind', 5), ('closing', 5)):
                    self.assertGreaterEqual(len([1 for word, asks, _ in self.packs[words] if word == part and fits(asks, dict(quiet, kin=kin))]), least, f'{manner}: {part}, {kin}')
        for kin in KINS:
            for part, least in (('news', 4), ('detail', 5), ('dear', 5), ('homenews', 6), ('outside', 3), ('thanks', 5), ('wait', 5)):
                self.assertGreaterEqual(len([1 for word, asks, _ in self.packs[COMMON] if word == part and fits(asks, dict(quiet, kin=kin))]), least, f'{part}, {kin}')


if __name__ == '__main__':
    unittest.main()
