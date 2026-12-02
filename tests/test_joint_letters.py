"""The words of joint research letters (Radio 0.160.0) and papers (0.161.0) can always be put together.

The game's grammar gives up on a text when a [symbol] has no line that fits what happened, and says so only in the log. So every symbol
is checked here against every state a letter or a paper can be in, and each manner is held to the six lines a degree of trust that the
mock-up found were needed (docs/development/radio-data-links.md, J-F6).
"""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RADIO = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Radio'
DEFS, PAPERS, FIELDS = RADIO / 'JointResearch.xml', RADIO / 'JointPapers.xml', RADIO / 'JointFields.xml'
SERVICES = ROOT / 'src' / 'PhobosRadio' / 'Services'
CODE, PAPERS_CODE = SERVICES / 'JointLetters.cs', SERVICES / 'JointPapers.cs'
FIGURE_CODE = ROOT / 'src' / 'PhobosRadio' / 'Physics' / 'JointFigureRule.cs'

RULE = re.compile(r'^(?P<word>[a-zA-Z0-9_/]+)(\((?P<asks>[^)]*)\))? *->(?P<text>.*)$', re.S)
ASK = re.compile(r'^\s*(\w+)\s*(==|!=)\s*(\w+)\s*$')
SYMBOL = re.compile(r'\[(\w+)\]')
A_BEFORE = re.compile(r'\b[Aa]n? \[(thing|project|weather|field|measure|against)\]')
COMMON = 'PhobosRadio_JointLetter'
TRUSTS = ('0', '1', '2')
# Facts that may be missing, and the question a line must ask before it uses one.
ONLY_IF = {'thing': ('hasThing', 'true'), 'colonist': ('hasColonist', 'true'), 'field': ('inField', 'true')}
PAPER_ONLY_IF = {'thing': ('hasThing', 'true'), 'field': ('hasField', 'true'), 'measure': ('hasField', 'true'), 'against': ('hasField', 'true')}


def packs(path):
    out = {}
    for pack in ET.parse(path).getroot().iter('RulePackDef'):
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


def told(path):
    """What the code tells the grammar: the facts a line may use, and the questions it may ask."""
    code = path.read_text(encoding='utf-8')
    return set(re.findall(r'Fact\("(\w+)"', code)), set(re.findall(r'Says\("(\w+)"', code)) | set(re.findall(r'Constants\["(\w+)"\]', code))


class Grammar(unittest.TestCase):
    def check_lines(self, pack, rules, questions, only_if):
        for word, asks, text in rules:
            for name, _, _ in asks:
                self.assertIn(name, questions, f'{pack}: {word} asks about {name}')
            for symbol in SYMBOL.findall(text):
                if symbol in only_if:
                    name, value = only_if[symbol]
                    self.assertIn((name, '==', value), asks, f'{pack}: {text}')
            # A name it does not know may need the other one, or neither.
            self.assertIsNone(A_BEFORE.search(text), f'{pack}: {text}')

    def check_resolves(self, who, root, rules, facts, state):
        open_, seen = [root], set()
        while open_:
            symbol = open_.pop()
            if symbol in seen or symbol in facts:
                continue
            seen.add(symbol)
            lines = [text for word, asks, text in rules if word == symbol and fits(asks, state)]
            self.assertTrue(lines, f'{who}: nothing for [{symbol}] when {state}')
            for text in lines:
                open_ += SYMBOL.findall(text)


class JointLetters(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.packs = packs(DEFS)
        cls.facts, cls.questions = told(CODE)
        cls.manners = {manner.findtext('defName'): manner.findtext('words') for manner in ET.parse(DEFS).getroot().iter('Phobos.Radio.JointMannerDef')}

    def test_every_manner_has_its_words(self):
        self.assertGreaterEqual(len(self.manners), 4)
        for manner, words in self.manners.items():
            self.assertIn(words, self.packs, manner)

    def test_lines_ask_and_use_only_what_the_letter_is_told(self):
        for pack, rules in self.packs.items():
            self.check_lines(pack, rules, self.questions, ONLY_IF)

    def test_every_letter_can_be_put_together(self):
        names = sorted(self.questions - {'trust'})
        for manner, words in self.manners.items():
            rules = self.packs[COMMON] + self.packs[words]
            for trust in TRUSTS:
                for values in itertools.product(('true', 'false'), repeat=len(names)):
                    self.check_resolves(manner, 'r_letter', rules, self.facts, dict(zip(names, values), trust=trust))

    def test_six_openings_and_closings_for_each_degree_of_trust(self):
        for manner, words in self.manners.items():
            for trust in TRUSTS:
                for part in ('opening', 'closing'):
                    lines = [text for word, asks, text in self.packs[words] if word == part and fits(asks, {'trust': trust})]
                    self.assertGreaterEqual(len(lines), 6, f'{manner}: {part}, trust {trust}')


class JointPapers(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.rules = packs(PAPERS)['PhobosRadio_JointPaperWords']
        cls.facts, cls.questions = told(PAPERS_CODE)
        cls.shapes = re.search(r'enum JointShape \{ ([^}]+) \}', FIGURE_CODE.read_text(encoding='utf-8'))[1].split(', ')

    def states(self):
        for stage, shape, thing, field in itertools.product('012', self.shapes, ('true', 'false'), ('true', 'false')):
            yield {'stage': stage, 'shape': shape, 'hasThing': thing, 'hasField': field}

    def test_lines_ask_and_use_only_what_the_paper_is_told(self):
        self.assertEqual({'stage', 'shape', 'hasThing', 'hasField'}, self.questions)
        self.check_lines('papers', self.rules, self.questions, PAPER_ONLY_IF)

    def test_every_paper_can_be_put_together(self):
        for state in self.states():
            for root in ('r_title', 'r_summary'):
                self.check_resolves('papers', root, self.rules, self.facts, state)

    def test_every_paper_has_five_titles_to_choose_from_and_each_names_its_project(self):
        for state in self.states():
            titles = [text for word, asks, text in self.rules if word == 'r_title' and fits(asks, state)]
            self.assertGreaterEqual(len(titles), 5, state)
            for title in titles:
                self.assertIn('[project]', title)

    def test_a_question_about_the_figure_names_a_shape_it_can_have(self):
        for word, asks, text in self.rules:
            for name, _, value in asks:
                if name == 'shape':
                    self.assertIn(value, self.shapes, text)


class JointFields(unittest.TestCase):
    def test_every_field_can_be_told_and_drawn(self):
        fields = list(ET.parse(FIELDS).getroot().iter('Phobos.Radio.JointFieldDef'))
        self.assertGreaterEqual(len(fields), 8)
        orders = [field.findtext('order') for field in fields]
        self.assertEqual(len(orders), len(set(orders)), 'two fields in one place')
        for field in fields:
            name = field.findtext('defName')
            for part in ('label', 'description', 'iconThing'):
                self.assertTrue(field.findtext(part), f'{name}: {part}')
            for part in ('measures', 'against'):
                self.assertGreaterEqual(len(field.findall(part + '/li')), 3, f'{name}: {part}')
            self.assertTrue(field.findall('tests/li'), name)


if __name__ == '__main__':
    unittest.main()
