"""The words of joint research letters (Radio 0.160.0) can always be put together.

The game's grammar gives up on a letter when a [symbol] has no line that fits what happened, and says so only in the log. So every symbol
is checked here against every state a letter can be in, and each manner is held to the six lines a degree of trust that the mock-up found were
needed (docs/development/radio-data-links.md, J-F6).
"""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DEFS = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Radio' / 'JointResearch.xml'
CODE = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'JointLetters.cs'

RULE = re.compile(r'^(?P<word>[a-zA-Z0-9_/]+)(\((?P<asks>[^)]*)\))? *->(?P<text>.*)$', re.S)
ASK = re.compile(r'^\s*(\w+)\s*(==|!=)\s*(\w+)\s*$')
SYMBOL = re.compile(r'\[(\w+)\]')
COMMON = 'PhobosRadio_JointLetter'
TRUSTS = ('0', '1', '2')
# Facts that may be missing, and the question a line must ask before it uses one.
ONLY_IF = {'thing': ('hasThing', 'true'), 'colonist': ('hasColonist', 'true')}


def packs():
    out = {}
    for pack in ET.parse(DEFS).getroot().iter('RulePackDef'):
        rules = []
        for line in pack.iter('li'):
            match = RULE.match(line.text)
            assert match, 'not a rule: ' + line.text
            asks = []
            for part in filter(None, (match['asks'] or '').split(',')):
                asked = ASK.match(part)
                assert asked, 'not a question: ' + line.text
                asks.append(asked.groups())
            rules.append((match['word'], asks, match['text']))
        out[pack.findtext('defName')] = rules
    return out


def fits(asks, state):
    return all((state.get(name, '').lower() == value.lower()) == (how == '==') for name, how, value in asks)


class JointLetters(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.packs = packs()
        code = CODE.read_text(encoding='utf-8')
        cls.facts = set(re.findall(r'Fact\("(\w+)"', code))
        cls.questions = set(re.findall(r'Says\("(\w+)"', code)) | set(re.findall(r'Constants\["(\w+)"\]', code))
        cls.manners = {manner.findtext('defName'): manner.findtext('words') for manner in ET.parse(DEFS).getroot().iter('Phobos.Radio.JointMannerDef')}

    def test_every_manner_has_its_words(self):
        self.assertGreaterEqual(len(self.manners), 4)
        for manner, words in self.manners.items():
            self.assertIn(words, self.packs, manner)

    def test_lines_ask_only_what_the_letter_is_told(self):
        for pack, rules in self.packs.items():
            for word, asks, text in rules:
                for name, _, _ in asks:
                    self.assertIn(name, self.questions, f'{pack}: {word} asks about {name}')

    def test_a_fact_that_may_be_missing_is_asked_for_first(self):
        for pack, rules in self.packs.items():
            for word, asks, text in rules:
                for symbol in SYMBOL.findall(text):
                    if symbol in ONLY_IF:
                        name, value = ONLY_IF[symbol]
                        self.assertIn((name, '==', value), asks, f'{pack}: {text}')

    def test_every_letter_can_be_put_together(self):
        names = sorted(self.questions - {'trust'})
        for manner, words in self.manners.items():
            rules = self.packs[COMMON] + self.packs[words]
            for trust in TRUSTS:
                for values in itertools.product(('true', 'false'), repeat=len(names)):
                    state = dict(zip(names, values), trust=trust)
                    open_, seen = ['r_letter'], set()
                    while open_:
                        symbol = open_.pop()
                        if symbol in seen or symbol in self.facts:
                            continue
                        seen.add(symbol)
                        lines = [text for word, asks, text in rules if word == symbol and fits(asks, state)]
                        self.assertTrue(lines, f'{manner}: nothing for [{symbol}] when {state}')
                        for text in lines:
                            open_ += SYMBOL.findall(text)

    def test_six_openings_and_closings_for_each_degree_of_trust(self):
        for manner, words in self.manners.items():
            for trust in TRUSTS:
                for part in ('opening', 'closing'):
                    lines = [text for word, asks, text in self.packs[words] if word == part and fits(asks, {'trust': trust})]
                    self.assertGreaterEqual(len(lines), 6, f'{manner}: {part}, trust {trust}')

    def test_no_line_puts_a_or_an_before_a_name_it_does_not_know(self):
        for pack, rules in self.packs.items():
            for word, asks, text in rules:
                self.assertIsNone(re.search(r'\b[Aa]n? \[(thing|project|weather)\]', text), f'{pack}: {text}')


if __name__ == '__main__':
    unittest.main()
