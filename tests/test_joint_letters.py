"""The words of joint research letters (Radio 0.160.0), papers (0.161.0) and asks (0.165.0) can always be put together.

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
DEFS, PAPERS, FIELDS, ASKS = RADIO / 'JointResearch.xml', RADIO / 'JointPapers.xml', RADIO / 'JointFields.xml', RADIO / 'JointAsks.xml'
KINDS = RADIO / 'JointKinds.xml'
SERVICES = ROOT / 'src' / 'PhobosRadio' / 'Services'
CODE, PAPERS_CODE = SERVICES / 'JointLetters.cs', SERVICES / 'JointPapers.cs'
FIGURE_CODE = ROOT / 'src' / 'PhobosRadio' / 'Physics' / 'JointFigureRule.cs'

RULE = re.compile(r'^(?P<word>[a-zA-Z0-9_/]+)(\((?P<asks>[^)]*)\))? *->(?P<text>.*)$', re.S)
ASK = re.compile(r'^\s*(\w+)\s*(==|!=)\s*(\w+)\s*$')
SYMBOL = re.compile(r'\[(\w+)\]')
A_BEFORE = re.compile(r'\b[Aa]n? \[(thing|project|weather|field|measure|against|asked|gave|noted)\]')
COMMON = 'PhobosRadio_JointLetter'
CHECK = 'PhobosRadio_AskCheck'
TRUSTS = ('0', '1', '2')
# Facts that may be missing, and the question a line must ask before it uses one.
ONLY_IF = {'thing': ('hasThing', 'true'), 'colonist': ('hasColonist', 'true'), 'field': ('inField', 'true'), 'role': ('learnt', 'true'),
           'helper': ('hasHelper', 'true'), 'noted': ('hasNoted', 'true'), 'satellite': ('sky', 'true'), 'visitor': ('hasVisitor', 'true')}
# How a round went, whether the town keeps no radio, and whether somebody of the colony's was there: mail never reaches a town with none, and somebody reads what is read.
JOURNEYS = [dict(way=way, elder=elder, hasVisitor=visitor, sky=sky) for way, elder, visitor, sky in (
    ('mail', 'false', 'false', 'true'), ('mail', 'false', 'false', 'false'), ('voice', 'false', 'true', 'false'), ('voice', 'true', 'true', 'false'), ('road', 'false', 'false', 'false'),
    ('road', 'false', 'true', 'false'), ('road', 'true', 'false', 'false'), ('road', 'true', 'true', 'false'))]
# What an elder's letter, or any that did not come by mail, has no business speaking of; and what only one that came by satellite has (Radio 0.175.0).
MAIL_ONLY = re.compile(r'\b(megabytes?|operator|antenna)\b', re.I)
SKY_ONLY = re.compile(r'\bsatellites?\b', re.I)
# Facts a letter has only where it asks, or only where it thanks: no line but an ask's own, or a thanks', may use them.
OWN_SYMBOL = {'asked': 'ask', 'count': 'ask', 'gave': 'thanks', 'helper': 'thanks', 'noted': 'thanks'}
# The questions that change what a letter is made of. The others only choose among lines, so each is tried alone.
FRAME = ('notes', 'asks', 'again', 'done', 'hasPaper', 'hasThanks', 'hasColonist', 'learnt')
# What they write of their own accord (Radio 0.171.0): nothing has been sent, so no line of these may speak of the work done.
OWN_WORDS = ('hello', 'promise', 'quiet', 'shut', 'owed')
PAPER_ONLY_IF = {'thing': ('hasThing', 'true'), 'field': ('hasField', 'true'), 'measure': ('hasField', 'true'), 'against': ('hasField', 'true'), 'counted': ('real', 'true'),
                 'where': ('hasQuestion', 'true'), 'helped': ('hasHelp', 'true')}
FIGURES = 'PhobosRadio_JointPaperFigures'
PROMISES_CODE, SOURCES = SERVICES / 'PaperPromises.cs', RADIO / 'PaperFigures.xml'
QUESTIONS_CODE = ROOT / 'src' / 'PhobosRadio' / 'Physics' / 'OpenQuestionRule.cs'


def packs(path):
    out = {}
    for pack in ET.parse(path).getroot().iter('RulePackDef'):
        rules = []
        for line in pack.findall('rulePack/rulesStrings/li'):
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

    def check_resolves(self, who, root, rules, facts, state, memory=None):
        if memory is not None:
            self.walk_remembered(who, root, rules, facts, state, memory)
            return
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

    def walk_remembered(self, who, root, rules, facts, state, memory):
        """check_resolves for one set of rules over many states, with the same verdicts. Which lines of a word fit depends only on
        the questions that word's own lines ask, so the words each of its fitting lines leads to are worked out once for each answer
        to those questions, and kept in memory (one dict per set of rules). Walking all 280,920 states of the letters took 40 s."""
        if not memory:
            by_word = {}
            for word, asks, text in rules:
                by_word.setdefault(word, []).append((asks, SYMBOL.findall(text)))
            memory[None] = {word: (lines, sorted({name for asks, _ in lines for name, _, _ in asks})) for word, lines in by_word.items()}
        index = memory[None]
        open_, seen = [root], set()
        while open_:
            symbol = open_.pop()
            if symbol in seen or symbol in facts:
                continue
            seen.add(symbol)
            lines, asked = index.get(symbol, ([], []))
            key = (symbol, tuple(state.get(name, '') for name in asked))
            leads = memory.get(key)
            if leads is None:
                fitting = [symbols for asks, symbols in lines if fits(asks, state)]
                leads = memory[key] = [s for symbols in fitting for s in symbols] if fitting else False
            self.assertTrue(leads is not False, f'{who}: nothing for [{symbol}] when {state}')
            open_ += leads


class JointLetters(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.packs = packs(DEFS)
        cls.facts, cls.questions = told(CODE)
        cls.manners, cls.elders = {}, set()
        for manner in ET.parse(DEFS).getroot().iter('Phobos.Radio.JointMannerDef'):
            cls.manners[manner.findtext('defName')] = manner.findtext('words')
            if manner.findtext('elder') == 'true':
                cls.elders.add(manner.findtext('defName'))

    def journeys(self, manner):
        return [journey for journey in JOURNEYS if (journey['elder'] == 'true') == (manner in self.elders)]

    def test_every_manner_has_its_words(self):
        self.assertGreaterEqual(len(self.manners), 6)
        self.assertGreaterEqual(len(self.elders), 2)
        for manner, words in self.manners.items():
            self.assertIn(words, self.packs, manner)

    def test_lines_ask_and_use_only_what_the_letter_is_told(self):
        for pack, rules in self.packs.items():
            self.check_lines(pack, rules, self.questions, ONLY_IF)

    def test_every_letter_can_be_put_together(self):
        self.assertLessEqual(set(FRAME), self.questions)
        others = sorted(self.questions - {'trust'} - set(FRAME) - set(JOURNEYS[0]))
        ways = [dict.fromkeys(others, 'false'), dict.fromkeys(others, 'true')] + [dict(dict.fromkeys(others, 'false'), **{one: 'true'}) for one in others]
        for manner, words in self.manners.items():
            rules = self.packs[COMMON] + self.packs[words] + [('ask', [], ''), ('thanks', [], '')]
            memory = {}     # one manner's rules, so one memory of what each word leads to
            for trust, *values in itertools.product(TRUSTS, *[('true', 'false')] * len(FRAME)):
                for way, journey in itertools.product(ways, self.journeys(manner)):
                    self.check_resolves(manner, 'r_letter', rules, self.facts - set(OWN_SYMBOL), dict(way, trust=trust, **journey, **dict(zip(FRAME, values))), memory)

    def test_what_a_town_writes_of_its_own_accord_can_be_put_together(self):
        for root in ('r_first', 'r_quiet', 'r_shut'):
            self.assertIn(f'"{root}"', CODE.read_text(encoding='utf-8'))
        facts = self.facts - set(OWN_SYMBOL) - {'project', 'thing', 'field', 'satellite', 'visitor', 'role'}
        for manner, words in self.manners.items():
            rules = self.packs[COMMON] + self.packs[words] + [('ask', [], ''), ('thanks', [], '')]
            for trust, colonist, favour, root in itertools.product(TRUSTS, ('true', 'false'), ('true', 'false'), ('r_first', 'r_quiet', 'r_shut', 'r_letter')):
                for journey in self.journeys(manner):
                    state = dict.fromkeys(self.questions, 'false') | journey | dict(trust=trust, hasColonist=colonist, favour=favour, first=str(root == 'r_first').lower(), hasThanks=str(root == 'r_letter').lower())
                    self.check_resolves(manner, root, rules, facts, state)

    def test_there_is_enough_to_say_with_no_notes_in_it(self):
        for manner, words in self.manners.items():
            for trust, journey in itertools.product(TRUSTS, self.journeys(manner)):
                for part, least in (('opening', 4), ('closing', 4), ('remark', 3)):
                    lines = [text for word, asks, text in self.packs[words] if word == part and fits(asks, dict(journey, trust=trust, notes='false'))]
                    self.assertGreaterEqual(len(lines), least, f'{manner}: {part}, trust {trust}, {journey}')
                for part in ('hello', 'quiet', 'shut'):
                    self.assertGreaterEqual(len([1 for word, asks, _ in self.packs[words] if word == part and fits(asks, dict(journey, trust=trust))]), 3, f'{manner}: {part}, trust {trust}')
        for part, favour, least in (('promise', 'false', 6), ('owed', 'true', 6), ('owed', 'false', 3)):
            self.assertGreaterEqual(len([1 for word, asks, _ in self.packs[COMMON] if word == part and fits(asks, dict(favour=favour))]), least, part)

    def test_only_a_letter_with_notes_speaks_of_the_project(self):
        for pack, rules in self.packs.items():
            for word, _, text in rules:
                if word in OWN_WORDS + ('opening', 'closing', 'remark', 'after'):
                    self.assertNotIn('[project]', text, pack)
                if word in OWN_WORDS and word not in ('quiet', 'shut'):
                    self.assertNotIn('[time]', text, pack)

    def test_a_letter_asks_only_where_something_is_asked_and_thanks_only_where_something_was_given(self):
        rules = self.packs[COMMON]
        for word, asks, text in rules:
            if '[thanks]' in text:
                self.assertIn(('hasThanks', '==', 'true'), asks, text)
            if '[ask]' in text:
                self.assertTrue(('again', '==', 'false') in asks or word == 'r_first', text)
            if '[want]' in text:
                self.assertIn(('asks', '==', 'true'), asks, text)

    def test_six_openings_and_closings_for_each_degree_of_trust(self):
        for manner, words in self.manners.items():
            for trust, journey in itertools.product(TRUSTS, self.journeys(manner)):
                for part in ('opening', 'closing'):
                    lines = [text for word, asks, text in self.packs[words] if word == part and fits(asks, dict(journey, trust=trust, notes='true'))]
                    self.assertGreaterEqual(len(lines), 6, f'{manner}: {part}, trust {trust}, {journey}')

    def test_there_is_enough_to_say_however_a_round_went(self):
        for journey in JOURNEYS:
            for part, least in (('journey', 6), ('finding', 8), ('paper', 4), ('ending', 6)):
                state = dict(journey, hasPaper='true')
                lines = [text for word, asks, text in self.packs[COMMON] if word == part and fits([ask for ask in asks if ask[0] in state], state)]
                self.assertGreaterEqual(len(lines), least, f'{part}, {journey}')

    def test_only_a_letter_by_mail_speaks_of_satellites(self):
        for path in (DEFS, ASKS):
            for pack, rules in packs(path).items():
                if path == ASKS and any(pack.startswith('PhobosRadio_Ask' + kind) for kind in ('Radar', 'Soundings', 'Picture')):
                    continue
                for word, asks, text in rules:
                    if MAIL_ONLY.search(SYMBOL.sub('', text)):
                        self.assertTrue({('way', '==', 'mail'), ('sky', '==', 'true')} & set(asks), f'{pack}: {text}')
                    if SKY_ONLY.search(SYMBOL.sub('', text)):
                        self.assertIn(('sky', '==', 'true'), asks, f'{pack}: {text}')


class JointAsks(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.packs = packs(ASKS)
        cls.facts, cls.questions = told(CODE)
        cls.kinds = {kind.findtext('defName'): kind for kind in ET.parse(ASKS).getroot().iter('Phobos.Radio.JointAskDef')}
        cls.fields = {field.findtext('defName'): field for field in ET.parse(FIELDS).getroot().iter('Phobos.Radio.JointFieldDef')}

    def test_every_kind_is_complete(self):
        self.assertIn('PhobosRadio_AskBench', self.kinds)
        for name, kind in self.kinds.items():
            for part in ('label', 'description', 'workerClass', 'asksText', 'waitText', 'metText', 'words', 'thanks'):
                self.assertTrue(kind.findtext(part), f'{name}: {part}')
            for field in kind.findall('fields/li'):
                self.assertIn(field.text, self.fields, name)

    def test_a_town_with_no_radio_has_something_to_ask_for(self):
        without = {name for name, kind in self.kinds.items() if kind.findtext('needsRadio') != 'true'}
        self.assertLessEqual({'PhobosRadio_AskBench', 'PhobosRadio_AskWeather', 'PhobosRadio_AskSamples'}, without)
        self.assertNotIn('PhobosRadio_AskPicture', without)

    def test_figures_that_do_not_agree_are_never_asked_about_by_chance(self):
        self.assertEqual(('0', '0'), (self.kinds[CHECK].findtext('commonality'), self.kinds[CHECK].findtext('firstCommonality')))
        # What the colony knows is never the price of notes: a town asks to be taught only when it writes first.
        lesson = self.kinds['PhobosRadio_AskLesson']
        self.assertEqual('0', lesson.findtext('commonality'))
        self.assertGreater(float(lesson.findtext('firstCommonality')), 0)
        for _, _, text in self.packs[lesson.findtext('words')]:
            self.assertNotIn('[count]', text)

    def test_bench_work_is_always_there_to_fall_back_on(self):
        bench = self.kinds['PhobosRadio_AskBench']
        self.assertIsNone(bench.find('leastHoursSaved'))
        self.assertIsNone(bench.find('fields'))

    def test_every_kind_can_ask_and_thank_in_its_own_words(self):
        for name, kind in self.kinds.items():
            asking, thanking = self.packs[kind.findtext('words')], self.packs[kind.findtext('thanks')]
            self.assertEqual({'ask'}, {word for word, _, _ in asking}, name)
            self.assertEqual({'thanks'}, {word for word, _, _ in thanking}, name)
            # In return for notes, and of their own accord, by each way it can come.
            first = kind.findtext('firstCommonality')
            for journey in JOURNEYS:
                if journey['elder'] == 'true' and kind.findtext('needsRadio') == 'true':
                    continue
                if first != '0':
                    self.assertGreaterEqual(len([1 for _, asks, _ in asking if fits(asks, dict(journey, first='true'))]), 4, f'{name}, first, {journey}')
                if kind.findtext('commonality') != '0' or first == '0':
                    self.assertGreaterEqual(len([1 for _, asks, _ in asking if fits(asks, dict(journey, first='false'))]), 6, f'{name}, in return, {journey}')
            # Enough to thank with when nobody's name and nothing seen is known. Figures that did not agree were let stand, or either side's were right.
            for stood, ours in (('true', 'false'), ('false', 'true'), ('false', 'false')) if name == CHECK else (('false', 'false'),):
                self.assertGreaterEqual(len([1 for _, asks, _ in thanking if fits(asks, dict(stood=stood, ours=ours, hasHelper='false', hasNoted='false'))]), 3, f'{name}, {stood}, {ours}')
            for pack, rules in ((name + ' words', asking), (name + ' thanks', thanking)):
                self.check_lines(pack, rules, self.questions, ONLY_IF)

    def test_what_is_asked_and_given_is_named_only_in_its_own_lines(self):
        for path in (DEFS, ASKS):
            for pack, rules in packs(path).items():
                for word, _, text in rules:
                    for symbol in SYMBOL.findall(text):
                        self.assertEqual(OWN_SYMBOL.get(symbol, word), word, f'{pack}: {text}')
                        self.assertIn(symbol, self.facts | {w for w, _, _ in packs(DEFS)[COMMON]} | {'opening', 'remark', 'closing', 'hello', 'quiet', 'shut', 'ask', 'thanks'}, f'{pack}: {text}')


class JointPapers(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.packs = packs(PAPERS)
        cls.rules = cls.packs['PhobosRadio_JointPaperWords'] + cls.packs[FIGURES]
        cls.facts, cls.questions = told(PAPERS_CODE)
        cls.shapes = re.search(r'enum JointShape \{ ([^}]+) \}', FIGURE_CODE.read_text(encoding='utf-8'))[1].split(', ')

    def states(self):
        kinds = [(each.findtext('stage'), each.findtext('defName')) for each in ET.parse(KINDS).getroot().iter('Phobos.Radio.JointPaperKindDef') if each.find('words') is None]
        self.assertEqual(list('012'), [stage for stage, _ in kinds])
        for (stage, kind), thing, asked, helped, met, figure in itertools.product(kinds, *[('true', 'false')] * 4, self.figures()):
            if asked == 'false' or figure['hasField'] == 'true':    # a question is always in a field
                yield {'stage': stage, 'kind': kind, 'hasThing': thing, 'hasQuestion': asked, 'hasHelp': helped, 'met': met} | figure

    def figures(self):
        """A sketch of any shape but no rule at all; real measurements of any; and a paper in no field, whose shape nobody asks after."""
        yield {'hasField': 'false', 'real': 'false', 'shape': self.shapes[0]}
        for shape in self.shapes:
            if shape != 'NoRule':
                yield {'hasField': 'true', 'real': 'false', 'shape': shape}
            yield {'hasField': 'true', 'real': 'true', 'shape': shape}

    def test_lines_ask_and_use_only_what_the_paper_is_told(self):
        self.assertEqual({'stage', 'kind', 'shape', 'hasThing', 'hasField', 'real', 'hasQuestion', 'hasHelp', 'met'}, self.questions)
        self.check_lines('papers', self.rules, self.questions, PAPER_ONLY_IF)

    def test_an_open_question_is_named_and_so_is_everybody_who_helped(self):
        """Where there is one, the paper asks it and says for what kind of place, and thanks those who helped by name: neither is left to chance."""
        for word, needs, symbol in (('left', 'hasQuestion', 'where'), ('thanks', 'hasHelp', 'helped')):
            lines = [text for each, asks, text in self.rules if each == word and fits(asks, {needs: 'true', 'met': 'false'})]
            self.assertGreaterEqual(len(lines), 3, word)
            for text in lines:
                self.assertIn(f'[{symbol}]', text)

    def test_nobody_who_has_met_says_that_they_have_not(self):
        for _, asks, text in self.rules:
            if 'never met' in text:
                self.assertIn(('met', '==', 'false'), asks)

    def test_real_measurements_say_what_they_are_from_and_no_more_than_they_show(self):
        for shape in self.shapes:
            lines = [text for word, asks, text in self.rules if word == 'figure' and fits(asks, {'hasField': 'true', 'real': 'true', 'shape': shape})]
            self.assertGreaterEqual(len(lines), 3, shape)
            for text in lines:
                self.assertIn('[counted]', text)
        for word, asks, text in self.rules:
            if 'depends on' in text:
                self.assertIn(('real', '==', 'false'), asks, text)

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


class ReplyPapers(Grammar):
    """The paper that answers a question an earlier one left open (Radio 0.586.0)."""

    def test_a_reply_can_always_be_put_together(self):
        pack = packs(PAPERS)
        rules, figures = pack['PhobosRadio_ReplyPaperWords'], pack[FIGURES]
        code = PROMISES_CODE.read_text(encoding='utf-8')
        facts, questions = told(PAPERS_CODE)
        facts |= set(re.findall(r'told\.Fact\("(\w+)"', code))
        own = set(re.findall(r'told\.Asked\("(\w+)"', code))
        self.assertEqual({'question', 'stands'}, own)
        kinds = [each for each in re.search(r'enum OpenQuestion \{ ([^}]+) \}', QUESTIONS_CODE.read_text(encoding='utf-8'))[1].split(', ') if each != 'None']
        self.assertEqual(4, len(kinds))
        # A question is always in a field, and it always has a place.
        self.check_lines('reply', rules, questions | own, {'thing': ('hasThing', 'true')})
        shapes = re.search(r'enum JointShape \{ ([^}]+) \}', FIGURE_CODE.read_text(encoding='utf-8'))[1].split(', ')
        for question, stands, real, shape in itertools.product(kinds, ('true', 'false'), ('true', 'false'), shapes):
            if real == 'false' and shape == 'NoRule':
                continue
            state = {'question': question, 'stands': stands, 'real': real, 'shape': shape, 'hasField': 'true'}
            for root in ('r_title', 'r_summary'):
                self.check_resolves('reply', root, rules + figures, facts, state)
            titles = [text for word, asks, text in rules if word == 'r_title' and fits(asks, state)]
            self.assertGreaterEqual(len(titles), 5, state)
            for title in titles:
                self.assertIn('[project]', title)


class PaperFigures(unittest.TestCase):
    """Where a paper's figures come from (Radio 0.586.0)."""

    def test_every_field_but_two_has_something_real_to_show(self):
        fields = {field.findtext('defName') for field in ET.parse(FIELDS).getroot().iter('Phobos.Radio.JointFieldDef')}
        served, code = set(), (SERVICES / 'PaperFigures.cs').read_text(encoding='utf-8')
        for source in ET.parse(SOURCES).getroot().iter('Phobos.Radio.JointFigureSourceDef'):
            name = source.findtext('defName')
            self.assertIn('class ' + source.findtext('workerClass').rsplit('.', 1)[-1] + ' ', code, name)
            for field in source.findall('fields/li'):
                self.assertIn(field.text, fields, name)
                served.add(field.text)
            for part in ('measure', 'against', 'counted'):
                self.assertTrue(source.findtext(part), f'{name}: {part}')
            self.assertNotRegex(source.findtext('measure') + source.findtext('against') + source.findtext('counted'), r'\bdB\b|decibel', name)
        # What the player guide says has only a sketch.
        self.assertEqual({'PhobosRadio_FieldStrategic', 'PhobosRadio_FieldSpace'}, fields - served)


class JointWays(unittest.TestCase):
    def test_every_way_is_one_the_letters_are_tried_with(self):
        self.assertEqual({journey['way'] for journey in JOURNEYS}, {each.findtext('said') for each in ET.parse(KINDS).getroot().iter('Phobos.Radio.JointWayDef')})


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
