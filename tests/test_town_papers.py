"""The towns' own newspapers (Radio 0.617.0) can always be put together, say only what they are told, and every slant names real topics.

A paper prints what TownTruths and the boards know of a town, and what the colony did (TownPaperWriter's deeds). A line may use the facts of its topic and no other: the game's grammar would give up on
it, and say so only in the log. A paper leaves out and never lies, so a topic its slant leaves out has a line for the colony's reader to say so.
"""

import itertools
import unittest
import xml.etree.ElementTree as ET

from tests.test_joint_letters import SYMBOL, Grammar
from tests.test_town_boards import FACTS, KEYED, MOST, RADIO, SAID, truths
from tests.test_world_letters import packs

# What befalls other towns, by GazetteKind's names, and what the board tells of it.
OTHERS = {name: {'other', 'count'} for name in ('TownFallen', 'TownHit', 'Nuclear', 'NewOwner', 'PeopleLost')}
# What the colony did, as TownPaperWriter.Deed tells it.
DEED = {'colony', 'place', 'who', 'count'}
DEEDS = {'attacklost': DEED, 'raidbeaten': DEED, 'struckby': DEED}
ASKED = {'attacklost': {'many': ('none', 'one', 'some')}, 'raidbeaten': {'many': ('none', 'one', 'some')},
         'struckby': {'many': ('none', 'one', 'some'), 'mine': ('yes', 'no')}, 'spare': SAID, 'short': SAID}
# Printed in words from elsewhere: a happening's own line, the colony's own paper, the war news, and the boards' words.
ELSEWHERE = {'helped', 'reprint', 'war', 'camp', 'word'}


class TownPapers(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.root = ET.parse(RADIO / 'TownPapers.xml').getroot()
        _, cls.packs = packs(cls.root)
        cls.rules = cls.root.find('Phobos.Radio.PhobosTownPaperRulesDef')
        cls.facts = truths() | OTHERS | DEEDS | {'quiet': set()}
        cls.lines = cls.packs[cls.rules.findtext('words')]
        cls.slants = list(cls.root.iter('Phobos.Radio.PhobosPaperSlantDef'))

    def of(self, node, name):
        return [each.text for each in node.findall(name + '/li')]

    def test_every_topic_can_be_printed_with_what_it_is_told(self):
        self.assertEqual(set(self.of(self.rules, 'says')), set(self.facts) - set(DEEDS) - {'quiet'})
        for topic, facts in self.facts.items():
            asks = ASKED.get(topic, {})
            for said in itertools.product(*asks.values()):
                self.check_resolves('a town\'s paper', 'r_story', self.lines, FACTS | facts, dict(zip(asks, said), topic=topic))

    def test_no_line_asks_what_it_is_not_told_and_none_is_long(self):
        for word, asks, text in self.lines:
            topic = next((value for name, _, value in asks if name == 'topic'), None)
            self.assertIn(topic, self.facts if word == 'r_story' else (None,), text)
            for name, _, value in asks:
                known = {'topic': self.facts, 'price': SAID['price']}.get(name) or ASKED[topic][name]
                self.assertIn(value, known, text)
            self.assertLessEqual(len(SYMBOL.sub('x', text).split()), MOST, text)
        self.assertGreaterEqual(len({text for _, _, text in self.packs[self.rules.findtext('names')]}), 10)

    def test_the_order_and_the_slants_name_every_topic_there_is(self):
        topics = set(self.facts) - {'quiet'} | ELSEWHERE
        order = self.of(self.rules, 'gravest')
        self.assertEqual(sorted(topics), sorted(order))
        self.assertGreaterEqual(len(self.slants), 6)
        self.assertEqual(len(self.slants), len({slant.findtext('order') for slant in self.slants}))
        for slant in self.slants:
            self.assertLessEqual(set(self.of(slant, 'leads') + self.of(slant, 'leavesOut')), topics, slant.findtext('defName'))
            self.assertTrue(all(meme.get('MayRequire') for meme in slant.findall('memes/li')), slant.findtext('defName'))

    def test_what_a_slant_leaves_out_our_reader_can_miss(self):
        said = {each.tag for each in ET.parse(KEYED / 'PhobosRadio_TownPapers.xml').getroot()}
        for topic in {topic for slant in self.slants for topic in self.of(slant, 'leavesOut')}:
            self.assertIn('PhobosPaper_Missing_' + topic, said)


if __name__ == '__main__':
    unittest.main()
