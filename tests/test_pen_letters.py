"""What friends by letter write can always be put together (Radio 0.225.0), and every text and Def whose name is made in code is there.

The game's grammar gives up on a text when a [symbol] has no line that fits, and says so only in the log; so every state a letter can be in
is gone through here, as for counsellors' letters.
"""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from test_joint_letters import Grammar, packs
from test_tapes import members

ROOT = Path(__file__).resolve().parents[1]
MOD = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common'
DEFS, WORDS = MOD / 'Defs' / 'Radio' / 'PenPals.xml', MOD / 'Defs' / 'Radio' / 'PenPalWords.xml'
KEYED = MOD / 'Languages' / 'English' / 'Keyed'
LETTERS = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'PenPalLetters.cs'
WORKER = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'PenPalWorker.cs'
RULE = ROOT / 'src' / 'PhobosRadio' / 'Physics' / 'PenPalRule.cs'
EVENTS, LOVES, BUSY, MOODS = members(RULE, 'PenPalEvent'), members(RULE, 'PenPalLove'), members(RULE, 'MailBusy'), members(LETTERS, 'PenPalMood')
HOWS = ('stranger', 'healed', 'freed', 'traded', 'radio', 'visitor', 'family', 'partner', 'ours', 'twice')
STAGES, YES = ('0', '1', '2', '3'), ('true', 'false')
KIND = ET.parse(DEFS).getroot().find('Phobos.Framework.Correspondence.PhobosCorrespondenceDef')
EXTENSION = KIND.find('modExtensions/li')
TOPICS = [topic.findtext('name') for topic in EXTENSION.find('topics')] + ['loss', 'quiet']


class PenPalWords(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.rules = packs(WORDS)['PhobosRadio_PenPalWords']
        code = LETTERS.read_text(encoding='utf-8')
        cls.facts = set(re.findall(r'Rule_String\("(\w+)"', code))
        cls.questions = set(re.findall(r'Constants\["(\w+)"\]', code))
        cls.given = {'how': HOWS, 'first': YES, 'stage': STAGES, 'love': LOVES, 'mood': MOODS, 'heard': ['none'] + TOPICS + [event.lower() for event in EVENTS], 'topic': TOPICS,
                     'hasthing': YES, 'haswhom': YES, 'event': EVENTS}

    def state(self, **asked):
        return {name: asked.get(name, values[0]) for name, values in self.given.items()}

    def test_lines_ask_and_use_only_what_a_letter_is_told(self):
        self.assertEqual(set(self.given), self.questions)
        self.assertEqual({'reader', 'writer', 'place', 'season', 'thing', 'whom', 'news'}, self.facts)
        self.check_lines('PhobosRadio_PenPalWords', self.rules, self.questions, {'thing': ('hasthing', 'true'), 'whom': ('haswhom', 'true')})

    def test_every_answer_asked_about_is_one_the_code_gives(self):
        for _, asks, text in self.rules:
            for name, _, value in asks:
                self.assertIn(value, self.given[name], text)

    def test_every_letter_of_ours_can_be_put_together(self):
        for how in HOWS:
            for first, heard in itertools.product(YES, self.given['heard']):
                self.check_resolves('ours', 'r_ours', self.rules, self.facts, self.state(how=how, first=first, heard=heard))
        for topic, thing, whom, mood in itertools.product(TOPICS, YES, YES, MOODS):
            self.check_resolves('ours', 'r_ours', self.rules, self.facts, self.state(first='false', topic=topic, hasthing=thing, haswhom=whom, mood=mood))
        for stage, love in itertools.product(STAGES, LOVES):
            self.check_resolves('ours', 'r_ours', self.rules, self.facts, self.state(first='false', stage=stage, love=love))

    def test_every_letter_to_us_can_be_put_together(self):
        for how, first, event, heard in itertools.product(HOWS, YES, EVENTS, ['none'] + TOPICS):
            self.check_resolves('theirs', 'r_theirs', self.rules, self.facts, self.state(how=how, first=first, event=event, heard=heard))
        for stage, love, event in itertools.product(STAGES, LOVES, EVENTS):
            self.check_resolves('theirs', 'r_theirs', self.rules, self.facts, self.state(first='false', stage=stage, love=love, event=event))
            self.check_resolves('after a death', 'r_condoles', self.rules, self.facts, self.state(stage=stage, love=love, event=event))

    def test_every_topic_has_more_than_one_line_and_so_has_every_answer_to_it(self):
        plain = self.state(first='false')
        for topic in TOPICS:
            lines = [text for word, asks, text in self.rules if word == 'told' and ('topic', '==', topic) in asks]
            self.assertGreaterEqual(len(lines), 2, topic)
            self.assertTrue(any(all(name == 'topic' for name, _, _ in asks) for word, asks, _ in self.rules if word == 'told' and ('topic', '==', topic) in asks), topic)
            self.assertGreaterEqual(len([1 for word, asks, _ in self.rules if word == 'reply' and ('heard', '==', topic) in asks]), 2, topic)
        self.assertTrue(plain)

    def test_nothing_is_said_of_love_but_between_two_who_may(self):
        """The code gives love==None to everybody who may not, so a line about it must ask."""
        for word, asks, text in self.rules:
            if re.search(r'\bI love you\b|\bsweetheart|\bdarling\b|goodnight to you|, love,', text):
                self.assertIn(('love', '==', 'Sweethearts'), asks, word + ': ' + text)


class PenPalTexts(unittest.TestCase):
    """Texts whose names are put together in code, so nothing else can see one missing."""

    def test_every_event_and_choice_has_its_words(self):
        english = (KEYED / 'PhobosRadio_PenPals.xml').read_text(encoding='utf-8')
        for name in ['PhobosRadioPen_Subject' + event for event in EVENTS] + [f'PhobosRadio_MailBusy{busy}{part}' for busy in BUSY for part in ('', 'Desc')]:
            self.assertIn(f'<{name}>', english)


class PenPalDefs(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.thoughts = {thought.findtext('defName'): thought for thought in ET.parse(DEFS).getroot().iter('ThoughtDef')}

    def stages(self, field):
        return [float(stage.findtext('baseMoodEffect') or 0) for stage in self.thoughts[EXTENSION.findtext(field)].find('stages')]

    def test_there_is_a_mood_for_every_stage_and_one_for_sweethearts(self):
        moods = self.stages('letterThought')
        self.assertEqual(len(KIND.find('stages')) + 1, len(moods))
        self.assertEqual(sorted(moods), moods)
        for field, count in (('metThought', 2), ('lostThought', 2), ('quarrelThought', 2), ('comfortThought', 1)):
            self.assertEqual(count, len(self.stages(field)), field)

    def test_friends_take_no_place_from_other_mail(self):
        letter = next(kind for kind in ET.parse(DEFS).getroot().iter('Phobos.Radio.SatelliteMailDef') if kind.findtext('defName') == 'PhobosRadio_PenLetter')
        self.assertEqual('true', letter.findtext('uncounted'))

    def test_no_tale_belongs_to_two_topics(self):
        tales = [tale.text for tale in EXTENSION.iter('tales') for tale in tale]
        self.assertEqual(len(tales), len(set(tales)))

    def test_the_settings_words_give_the_defs_own_figures(self):
        english = ET.parse(KEYED / 'PhobosRadio_PenPals.xml').getroot()
        each, all_ = int(KIND.findtext('mostEach')), int(KIND.findtext('mostInAll'))
        normal = english.findtext('PhobosRadio_MailBusyNormalDesc')
        self.assertIn(f'{each} friends by letter for each person, {each + 1} for a sociable one, {all_} in all.', normal)
        lively = english.findtext('PhobosRadio_MailBusyLivelyDesc')
        self.assertIn(f'{each * 2} friends by letter for each person, {(each + 1) * 2} for a sociable one, {all_ * 2} in all.', lively)
        quiet = english.findtext('PhobosRadio_MailBusyQuietDesc')
        self.assertIn(f'{all_ // 2} in all.', quiet)

    def test_the_settings_words_give_the_budgets_own_figures(self):
        """One letter nobody asked for a day on Normal, a figure of MailBudgetRule's; half as often on Quiet, twice as often on Lively (slice rw-s1)."""
        english = ET.parse(KEYED / 'PhobosRadio_PenPals.xml').getroot()
        rule = (RULE.parent / 'MailBudgetRule.cs').read_text(encoding='utf-8')
        self.assertIn('NormalDays = 1.0;', rule)
        self.assertIn('Days(MailBusy busy) => NormalDays / PenPalRule.Share(busy);', rule)
        for choice, words in (('Quiet', 'At most a letter every 2 days'), ('Normal', 'At most a letter a day'), ('Lively', 'At most 2 letters a day')):
            self.assertTrue(english.findtext(f'PhobosRadio_MailBusy{choice}Desc').startswith(words), choice)

    def test_everybody_is_asked_about_love_by_our_own_rule_first(self):
        """Nobody under 18, and no counsellor: the one place that says so is asked wherever two become more than friends."""
        code = WORKER.read_text(encoding='utf-8')
        self.assertEqual(1, code.count('PenPalRule.MayLove('))
        self.assertIn('bool lovers = Rules.love && LoveOf(pair) == PenPalLove.Sweethearts && !LovePartnerRelationUtility.LovePartnerRelationExists(ours, other) && MayLove(ours, other);', code)
        self.assertIn('if (lovers) BecomeLovers(ours, other);', code)
        self.assertEqual(2, code.count('BecomeLovers('))


if __name__ == '__main__':
    unittest.main()
