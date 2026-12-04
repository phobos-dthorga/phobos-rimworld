"""A counsellor's letter can always be put together, in every state (Radio 0.222.0), and every text whose name is made in code is there.

The game's grammar gives up on a text when a [symbol] has no line that fits, and says so only in the log; so every state a letter can be in
is gone through here, as for tapes and joint research letters.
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
DEFS = MOD / 'Defs' / 'Radio' / 'Therapy.xml'
RULES = MOD / 'Defs' / 'Radio' / 'Tapes.xml'
KEYED = MOD / 'Languages' / 'English' / 'Keyed'
LETTERS = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'CareLetters.cs'
THERAPY = ROOT / 'src' / 'PhobosRadio' / 'Physics' / 'TherapyRule.cs'
STATES, SORTS = members(LETTERS, 'CareState'), members(LETTERS, 'CareSort')
YES = ('true', 'false')


class CounselWords(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.rules = packs(DEFS)['PhobosRadio_CounselWords']
        code = LETTERS.read_text(encoding='utf-8')
        cls.facts = set(re.findall(r'Rule_String\("(\w+)"', code))
        cls.questions = set(re.findall(r'Constants\["(\w+)"\]', code))

    def states(self):
        """Every state there can be: nobody is trusted who has not written before."""
        for state, sort, (trust, again), skilled, spoken in itertools.product(STATES, SORTS, (('0', 'false'), ('0', 'true'), ('1', 'true'), ('2', 'true')), YES, YES):
            yield {'state': state, 'sort': sort, 'trust': trust, 'again': again, 'skilled': skilled, 'spoken': spoken}

    def test_lines_ask_and_use_only_what_a_letter_is_told(self):
        self.assertEqual({'state', 'sort', 'trust', 'again', 'skilled', 'spoken'}, self.questions)
        self.assertEqual({'patient', 'counsellor', 'place', 'worst'}, self.facts)
        self.check_lines('PhobosRadio_CounselWords', self.rules, self.questions, {})

    def test_every_letter_can_be_put_together(self):
        for root in ('r_counsel', 'r_badday'):
            for asked in self.states():
                self.check_resolves(root, root, self.rules, self.facts, asked)

    def test_every_answer_asked_about_is_one_the_code_gives(self):
        given = {'state': STATES, 'sort': SORTS, 'trust': ('0', '1', '2'), 'again': YES, 'skilled': YES, 'spoken': YES}
        for _, asks, text in self.rules:
            for name, _, value in asks:
                self.assertIn(value, given[name], text)

    def test_a_memory_is_spoken_of_only_where_there_is_one(self):
        for keyword, asks, text in self.rules:
            if '[worst]' in text:
                self.assertTrue(any(name == 'sort' and value != 'None' for name, _, value in asks), keyword + ': ' + text)


class CareTexts(unittest.TestCase):
    """Texts whose names are put together in code, so nothing else can see one missing."""

    def test_every_state_and_form_has_its_words(self):
        english = (KEYED / 'PhobosRadio_Care.xml').read_text(encoding='utf-8')
        forms = members(THERAPY, 'TherapyForm')
        self.assertEqual(['Letter', 'Voice', 'Video'], forms)
        names = ['PhobosRadioCare_State' + state for state in STATES]
        for form in forms:
            names += [part + form for part in ('PhobosRadioCare_Subject', 'PhobosRadioCare_Note', 'PhobosRadioCare_Form', 'PhobosRadio_MostTherapy')] + ['PhobosRadio_MostTherapy' + form + 'Desc']
        for name in names:
            self.assertIn(f'<{name}>', english)


class CareDefs(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.kinds = {kind.findtext('defName'): kind for kind in ET.parse(DEFS).getroot().iter('Phobos.Radio.SatelliteMailDef')}
        cls.rules = ET.parse(RULES).getroot().find('Phobos.Radio.CareRulesDef')

    def test_a_tape_for_a_bad_day_is_never_smaller_than_a_voice(self):
        """Whether it can be asked for goes by its size, and a voice is the least that comes."""
        voice = self.rules.findtext('voiceKilobytes')
        tapes = [kind for kind in self.kinds.values() if kind.findtext('modExtensions/li/forBadDay') == 'true']
        self.assertEqual(2, len(tapes))
        for kind in tapes:
            self.assertEqual(voice, kind.findtext('replyKilobytes'))

    def test_a_tape_with_pictures_weighs_the_same_whoever_made_it(self):
        self.assertEqual(self.rules.findtext('videoKilobytes'), self.kinds['PhobosRadio_HomeVideo'].findtext('requestKilobytes'))

    def test_therapy_takes_no_place_from_other_mail(self):
        therapy = [kind for kind in self.kinds.values() if kind.findtext('workerClass').endswith('SatelliteMailTherapy')]
        self.assertEqual(4, len(therapy))
        for kind in therapy:
            self.assertEqual('true', kind.findtext('uncounted'))

    def test_no_memory_is_of_two_sorts(self):
        lists = {name: [each.text for each in self.rules.find(name)] for name in ('losses', 'pains', 'quarrels')}
        every = [name for names in lists.values() for name in names]
        self.assertEqual(len(every), len(set(every)))


if __name__ == '__main__':
    unittest.main()
