"""scripts/sea-replay.py: what it adds to the sea replay of its own (docs/development/living-region.md, "The sea replay"). Made-up
figures only; nothing here reads a save or the game, and the replay itself is tested in phobos-modkit."""
import importlib.util
import os
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def load(relative, name):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, relative))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


sea = load('scripts/sea-replay.py', 'sea_replay')


class StableHash(unittest.TestCase):
    def test_the_seed_is_the_games_sum(self):
        # GenText.StableStringHash: 23, then times 31 plus each character.
        self.assertEqual(sea.stable_hash(''), 23)
        self.assertEqual(sea.stable_hash('a'), 23 * 31 + 97)
        self.assertEqual(sea.stable_hash('ab'), (23 * 31 + 97) * 31 + 98)

    def test_it_wraps_as_a_32_bit_signed_number(self):
        value = sea.stable_hash('a long seed string that overflows')
        self.assertGreaterEqual(value, -(1 << 31))
        self.assertLess(value, 1 << 31)
        total = 23
        for character in 'a long seed string that overflows':
            total = total * 31 + ord(character)
        self.assertEqual(value % (1 << 32), total % (1 << 32))


class Pace(unittest.TestCase):
    def test_a_coaster_is_as_fast_as_the_rules_say(self):
        expected = 60000 / (3300 * sea.rule('radioTraderTravelFactor')) * sea.rule('seaTrafficPace')
        self.assertAlmostEqual(sea.tiles_per_day(), expected)


class Totals(unittest.TestCase):
    def result(self, caught, voyages):
        return {'whole': {'series': {'voyages': voyages, 'caught out': caught}}}

    def test_every_period_is_summed_and_missing_ones_count_nothing(self):
        found = sea.totals(self.result([1, None, 2], [10, 10, 10]))
        self.assertEqual(found['caught out'], 3)
        self.assertEqual(found['voyages'], 30)
        self.assertEqual(found['turned back'], 0)

    def test_the_table_gives_the_change_and_the_share(self):
        base, changed = sea.totals(self.result([1], [100])), sea.totals(self.result([8], [100]))
        text = sea.totals_text(base, changed, {'lookHours': 12})
        self.assertIn('With lookHours = 12', text)
        self.assertIn('| caught out | 1 | 8 | +7 (+700%) |', text)
        self.assertIn('| 1.00% | 8.00% |', text)

    def test_the_answer_is_read_from_the_envelope(self):
        self.assertEqual(sea._result({'data': {'result': {'x': 1}}}), {'x': 1})


if __name__ == '__main__':
    unittest.main()
