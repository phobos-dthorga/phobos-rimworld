"""Whether a town is occupied is asked of TownHolders.Occupied, never of OfOthers.

TownHolders.OfOthers says who has a town now: its occupier, or else its owner. So it answers for nearly every town, and "OfOthers(town) == null"
is never true. D'thorga Industry 0.2.0 to 0.4.0 asked it that way, and no town ever started a hall (fixed in 0.4.1).
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WRONG = re.compile(r'OfOthers\([^;{}]*?\)\s*(?:==|!=|is|is\s+not)\s*null\b')


class TownOccupiedQuestion(unittest.TestCase):
    def test_the_pattern_finds_the_fault_it_is_for(self):
        self.assertTrue(WRONG.search('LivingEconomy.Counts(actor.Town) && TownHolders.OfOthers(actor.Town) == null;'))
        self.assertTrue(WRONG.search('if (TownHolders.OfOthers(town) != null)'))
        self.assertFalse(WRONG.search('if (TownHolders.OfOthers(town) is not { } holder) continue;'))

    def test_no_code_asks_who_has_a_town_to_learn_whether_it_is_occupied(self):
        found = [str(path.relative_to(ROOT)) for path in (ROOT / 'src').rglob('*.cs') if 'obj' not in path.parts
                 and WRONG.search(path.read_text(encoding='utf-8-sig'))]
        self.assertEqual([], found, 'ask TownHolders.Occupied(town) instead')


if __name__ == '__main__':
    unittest.main()
