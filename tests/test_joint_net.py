"""The words of the research net (Radio 0.176.0; docs/development/radio-data-links.md, DL77) can always be put together.

As with the letters (test_joint_letters.py), the game's grammar gives up on a text when a [symbol] has no line that fits, and says so only
in the log. So every part of an evening is checked in every state a voice can be in, for each manner and for one with no words of its own.
"""

import itertools
import re
import unittest
import xml.etree.ElementTree as ET

from test_joint_letters import DEFS, RADIO, SERVICES, Grammar, fits, packs, told

NET = RADIO / 'JointNet.xml'
CODE = SERVICES / 'JointNetWords.cs'
COMMON = 'PhobosRadio_NetWords'
ONLY_IF = {name: ('has' + name.capitalize(), 'true') for name in ('field', 'project', 'thing', 'colonist', 'other')}
# Parts in a manner's own words, and the fewest lines of each that may fit whatever the weather and however well they know the colony.
OWN = {'goodEvening': 4, 'hello': 5, 'remark': 6, 'wanted': 4, 'answer': 3, 'goodNight': 4}
# The colony's own word is told only who speaks, from where and on what.
OURS = {'colonist', 'home', 'project'}
TRUE_FALSE = ('true', 'false')


def states():
    """What a voice can be: work shared with the colony has a project; a project of their own has a field; who calls is heard clearly and names a project."""
    for along, known, faint, withus, colonist, field, project, thing, other in itertools.product('012', *[TRUE_FALSE] * 8):
        if withus == 'true' and project == 'false' or withus == 'false' and colonist == 'true' or thing == 'true' and project == 'false':
            continue
        if withus == 'false' and project == 'true' and field == 'false':
            continue
        yield dict(along=along, known=known, faint=faint, withUs=withus, hasColonist=colonist, hasField=field, hasProject=project, hasThing=thing, hasOther=other,
                   calls='false', sameField='false', cold='false', hot='false')


class JointNet(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.packs = packs(NET)
        cls.facts, cls.questions = told(CODE)
        cls.parts = set(re.findall(r'"(r_\w+)"', CODE.read_text(encoding='utf-8')))
        cls.manners = {manner.findtext('defName'): (manner.findtext('netWords'), manner.findtext('elder') == 'true')
                       for manner in ET.parse(DEFS).getroot().iter('Phobos.Radio.JointMannerDef')}

    def test_every_manner_with_a_radio_has_words_of_its_own(self):
        for manner, (words, elder) in self.manners.items():
            # An elder's town keeps no radio, so an elder is never heard.
            self.assertEqual(elder, words is None, manner)
            if words:
                self.assertIn(words, self.packs, manner)
                for part, least in OWN.items():
                    fit = [1 for word, asks, _ in self.packs[words] if word == part and not asks]
                    self.assertGreaterEqual(len(fit), least, f'{manner}: {part}')
        self.assertEqual({COMMON} | {words for words, _ in self.manners.values() if words}, set(self.packs))

    def test_lines_ask_and_use_only_what_the_voice_is_told(self):
        for pack, rules in self.packs.items():
            ours = [rule for rule in rules if rule[0] == 'r_ours']
            self.check_lines(pack, [rule for rule in rules if rule not in ours and rule[0] not in ('wanted', 'answer')], self.questions, ONLY_IF)
            # Who wants somebody, or answers, always has a project to name.
            self.check_lines(pack, [rule for rule in rules if rule[0] in ('wanted', 'answer')], self.questions, {k: v for k, v in ONLY_IF.items() if k != 'project'})
            for _, asks, text in ours:
                self.assertFalse(asks, text)
                self.assertLessEqual(set(re.findall(r'\[(\w+)\]', text)), OURS, text)

    def test_every_voice_can_be_put_together(self):
        self.assertEqual({'r_keeps', 'r_turn', 'r_wanted', 'r_answer', 'r_closes', 'r_ours'}, self.parts)
        # A player's own mod may add a manner with no words for the net: the common ones must do by themselves.
        for who, own in [('nobody in particular', [])] + [(manner, self.packs[words]) for manner, (words, _) in self.manners.items() if words]:
            rules = self.packs[COMMON] + own
            for state in states():
                self.assertEqual(set(state), self.questions)
                for root in ('r_keeps', 'r_turn', 'r_closes'):
                    self.check_resolves(who, root, rules, self.facts, state)
                for same in TRUE_FALSE if state['hasOther'] == 'true' else ('false',):
                    self.check_resolves(who, 'r_turn', rules, self.facts, dict(state, sameField=same))
                if state['hasProject'] == 'true' and state['withUs'] == 'false' and state['faint'] == 'false':
                    for root in ('r_turn', 'r_wanted', 'r_answer'):
                        self.check_resolves(who, root, rules, self.facts, dict(state, calls='true'))
            self.check_resolves(who, 'r_ours', rules, OURS, {})

    def test_who_wants_or_answers_names_the_project(self):
        for pack, rules in self.packs.items():
            for word, _, text in rules:
                if word in ('wanted', 'answer', 'r_ours'):
                    self.assertIn('[project]', text, f'{pack}: {word}')

    def test_a_town_is_never_at_a_loss_for_what_it_is_working_on(self):
        for state in states():
            lines = [text for word, asks, text in self.packs[COMMON] if word == 'work' and fits(asks, state)]
            self.assertGreaterEqual(len(lines), 3, state)

    def test_a_faint_voice_loses_part_of_what_it_said(self):
        for root in ('r_keeps', 'r_turn'):
            for word, asks, text in self.packs[COMMON]:
                if word == root:
                    self.assertEqual(('faint', '==', 'true') in asks, '[lost]' in text, text)


if __name__ == '__main__':
    unittest.main()
