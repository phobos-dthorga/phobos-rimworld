"""The words of what the world writes of its own accord (Radio 0.196.0) can always be put together, and say only what is so.

The game's grammar gives up on a text when a [symbol] has no line that fits, and says so only in the log. So every symbol is checked here against everything a letter can be about,
however it ended, as tests/test_joint_letters.py does for a researcher's. A stranger's letter must also read the same whether it is true or not.
"""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_joint_letters import ASK, RULE, SYMBOL, Grammar, fits

ROOT = Path(__file__).resolve().parents[1]
DEFS = [ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Radio' / name for name in ('WorldMail.xml', 'LongAffairs.xml')]
SERVICES = ROOT / 'src' / 'PhobosRadio' / 'Services'
COMMON = 'PhobosRadio_WorldLetter'
# How often a line is taken beside its fellows, which is no question.
WEIGHT = re.compile(r'^\s*p=\d+(\.\d+)?\s*$')
# What WorldPost.Words tells every letter, and what it may be asked.
FACTS = {'writer', 'home', 'town', 'faction', 'season'}
QUESTIONS = {'topic', 'outcome', 'friend', 'helped'}
MET = ['healed', 'freed', 'traded']
# How each ends, by its worker, and which of its parts are written then.
ENDS = {'WorldLetterQuarrel': ('Backed', 'Peace', 'Failed', 'Out')}
# What a worker settles for itself, beside the Def's own topics.
TOPICS = {'WorldLetterKin': ['family', 'partner'], 'WorldLetterAstray': ['prices', 'lead', 'nothing'], 'WorldLetterMet': MET, 'WorldLetterJoin': MET}
# Written before anybody knows how it ends: nothing here may ask.
FIRST = ('r_subject', 'r_letter', 'r_againsubject', 'r_again')
# What any letter that waits for something may write itself (Radio 0.588.0): none of ours does, and the example mod's does.
LATER = {'r_latersubject', 'r_later'}


def read():
    """The Defs of every letter of the world's, as one, however many files they are in."""
    root = ET.Element('Defs')
    for path in DEFS:
        root.extend(ET.parse(path).getroot())
    return root


def packs(root):
    """Every pack's own lines, and those of the packs it takes in."""
    own, takes = {}, {}
    for pack in root.iter('RulePackDef'):
        name, rules = pack.findtext('defName'), []
        for line in pack.findall('rulePack/rulesStrings/li'):
            match = RULE.match(line.text)
            assert match, 'not a rule: ' + line.text
            asks = []
            for part in filter(None, (match['asks'] or '').split(',')):
                if WEIGHT.match(part):
                    continue
                asked = ASK.match(part)
                assert asked, 'not a question: ' + line.text
                asks.append(asked.groups())
            rules.append((match['word'], asks, match['text']))
        own[name], takes[name] = rules, [each.text for each in pack.findall('include/li')]
    return own, {name: rules + [line for other in takes[name] for line in own[other]] for name, rules in own.items()}


class WorldLetters(Grammar):
    @classmethod
    def setUpClass(cls):
        root = read()
        cls.own, cls.packs = packs(root)
        cls.code = ''.join((SERVICES / name).read_text(encoding='utf-8') for name in ('WorldLetters.cs', 'WorldPost.cs', 'WorldMeetings.cs', 'PaperPromises.cs', 'OverHorizon/RadarNoise.cs',
                                                                                       'LongAffairs.cs', 'FriendsWhoLead.cs'))
        cls.letters = []
        for each in root.iter('Phobos.Radio.WorldLetterDef'):
            worker = each.findtext('workerClass').rsplit('.', 1)[-1]
            cls.letters.append({
                'name': each.findtext('defName'), 'worker': worker, 'words': each.findtext('words'), 'from': each.findtext('from'),
                'facts': {fact.text for fact in each.findall('facts/li')},
                'waits': each.findtext('waitsFor'), 'then': each.findtext('thenWrites'),
                'topics': TOPICS.get(worker) or [topic.text for topic in each.findall('topics/li')] or [''],
            })

    def roots(self, letter):
        return sorted({word for word, _, _ in self.packs[letter['words']] if word.startswith('r_')})

    def states(self, letter, root):
        ends = ENDS.get(letter['worker'], ('',)) if root not in FIRST else ('',)
        for topic, end, friend, helped in itertools.product(letter['topics'], ends, ('true', 'false'), ('true', 'false') if 'helper' in letter['facts'] else ('false',)):
            yield dict(topic=topic, outcome=end, friend=friend, helped=helped)

    def test_every_letter_has_its_words_and_its_worker(self):
        self.assertGreaterEqual(len(self.letters), 18)
        for letter in self.letters:
            self.assertIn(letter['words'], self.packs, letter['name'])
            self.assertIn('class ' + letter['worker'] + ' ', self.code, letter['name'])
            self.assertLessEqual({'r_subject', 'r_letter'}, set(self.roots(letter)), letter['name'])

    def test_every_part_is_written_and_every_part_that_is_written_is_there(self):
        written = set(re.findall(r'"(r_\w+)"', self.code))
        there = {root for letter in self.letters for root in self.roots(letter)}
        self.assertEqual(written - LATER, there)

    def test_what_waits_for_something_says_what_comes_of_it(self):
        """A letter that waits names a fact there is, and another letter with the same topics, or writes again itself; and a worker of its own may do something else with it."""
        facts = {each.findtext('defName'): each.findtext('workerClass').rsplit('.', 1)[-1] for path in DEFS for each in ET.parse(path).getroot().iter('Phobos.Radio.WorldFactDef')}
        code = (SERVICES / 'WorldFacts.cs').read_text(encoding='utf-8')
        for name, worker in facts.items():
            self.assertIn('class ' + worker + ' ', code, name)
        by_name = {letter['name']: letter for letter in self.letters}
        waiting = [letter for letter in self.letters if letter['waits']]
        self.assertGreaterEqual(len(waiting), 2)
        for letter in waiting:
            self.assertIn(letter['waits'], facts, letter['name'])
            if letter['then']:
                self.assertEqual(letter['topics'], by_name[letter['then']]['topics'], letter['name'])
            elif not LATER <= set(self.roots(letter)):
                self.assertRegex(self.code, r'class ' + letter['worker'] + r' [\s\S]*?override bool ComesTrue', letter['name'])

    def test_every_fact_is_told_by_a_worker(self):
        told = set(re.findall(r'Say\(affair, "(\w+)"', self.code))
        for letter in self.letters:
            self.assertLessEqual(letter['facts'], told, letter['name'])

    def test_lines_ask_and_use_only_what_the_letter_is_told(self):
        for letter in self.letters:
            words = self.packs[letter['words']] + self.packs[COMMON]
            known = FACTS | letter['facts'] | {word for word, _, _ in words}
            for word, asks, text in words:
                self.assertLessEqual({name for name, _, _ in asks}, QUESTIONS, f'{letter["name"]}: {text}')
                for symbol in SYMBOL.findall(text):
                    self.assertIn(symbol, known, f'{letter["name"]}: {text}')
                if '[helper]' in text:
                    self.assertIn(('helped', '==', 'true'), asks, f'{letter["name"]}: {text}')
                for name, _, value in asks:
                    if name == 'topic':
                        self.assertIn(value, letter['topics'], f'{letter["name"]}: {text}')

    def test_every_letter_can_be_put_together(self):
        for letter in self.letters:
            rules = self.packs[letter['words']] + self.packs[COMMON]
            for root in self.roots(letter):
                for state in self.states(letter, root):
                    facts = FACTS | letter['facts'] - (set() if state['helped'] == 'true' else {'helper'})
                    self.check_resolves(letter['name'], root, rules, facts, state)

    def test_a_strangers_letter_does_not_give_itself_away(self):
        for letter in self.letters:
            if letter['from'] != 'Stranger':
                continue
            for word, asks, text in self.packs[letter['words']]:
                if word in FIRST or not word.startswith('r_'):
                    self.assertFalse({name for name, _, _ in asks} - {'topic'}, f'{letter["name"]}: {text}')

    def test_every_letter_that_may_be_false_tells_the_season_and_nothing_after_it_does(self):
        """A false one may have it wrong (Radio 0.197.0), so it must be there to be seen; what the town itself writes later is written in another season."""
        rules = self.own[next(letter['words'] for letter in self.letters if letter['worker'] == 'WorldLetterMeeting')]
        for word, _, text in rules:
            self.assertEqual('[season]' in text, word == 'why', text)
        self.assertTrue(all('[why]' in text for word, _, text in rules if word == 'r_letter'))

    def test_no_two_letters_read_alike(self):
        for letter in self.letters:
            rules = self.packs[letter['words']] + self.packs[COMMON]
            for state in self.states(letter, 'r_letter'):
                ways, open_, seen = 1, ['r_letter'], set()
                while open_:
                    symbol = open_.pop()
                    if symbol in seen:
                        continue
                    seen.add(symbol)
                    lines = [text for word, asks, text in rules if word == symbol and fits(asks, state)]
                    ways *= max(1, len(lines))
                    for text in lines:
                        open_ += SYMBOL.findall(text)
                self.assertGreaterEqual(ways, 2 if letter['worker'] == 'WorldLetterAstray' else 6, f'{letter["name"]}: {state}')


if __name__ == '__main__':
    unittest.main()
