"""scripts/war-replay.py: what it adds to the war replay of its own (docs/development/territories.md, "The war replay"). Made-up figures
and our own Defs only; nothing here reads a save or the game, and the replay itself is tested in phobos-modkit."""
import importlib.util
import os
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def load(relative, name):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, relative))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


war = load('scripts/war-replay.py', 'war_replay')


class Periods(unittest.TestCase):
    def test_a_war_is_fought_from_the_quadrum_it_began_to_the_last_closed(self):
        names, first = war.period_names(900000 * 5 + 10, 900000 * 8 + 5, 5500)
        self.assertEqual(first, 5)
        self.assertEqual(names, ['Jugust 5501', 'Septober 5501', 'Decembary 5501'])


class TownKinds(unittest.TestCase):
    def test_our_kinds_are_read_with_their_sizes_and_tech_levels(self):
        kinds = {kind['name']: kind for kind in war.town_kinds()}
        self.assertIn('PhobosTown_Village', kinds)
        village = kinds['PhobosTown_Village']
        self.assertEqual(village['size'], 0)
        self.assertEqual(village['minTech'], war.TECH_LEVELS['Industrial'])
        self.assertGreater(village['commonality'], 0)
        self.assertTrue(any(kind['size'] == 3 for kind in kinds.values()))


class TerritoryFigures(unittest.TestCase):
    def test_the_territory_defs_figures_are_read(self):
        figures = war.territory_figures()
        self.assertIn('flatSteps', figures)
        self.assertIn('cityReach', figures)


class Totals(unittest.TestCase):
    def result(self, fronts, falls, held, words='goes on'):
        return {'whole': {'series': {'towns on fronts': fronts, 'falls': falls, 'held by the enemy': held}}, 'outcome': {'words': words}}

    def test_fronts_are_an_average_falls_a_sum_and_the_hold_the_last_quadrums(self):
        found = war.totals(self.result([10, 6, None], [3, 1, None], [3, 4, None]))
        self.assertEqual(found['towns on fronts'], 8)
        self.assertEqual(found['falls'], 4)
        self.assertEqual(found['held by the enemy'], 4)
        self.assertEqual(found['outcome'], 'goes on')

    def test_the_table_sets_both_rules_beside_the_war_as_it_stands(self):
        text = war.totals_text(war.totals(self.result([80], [20], [20])), war.totals(self.result([30], [10], [10], 'a ceasefire')), 156,
                               {'frontWildSteps': 20})
        self.assertIn('Fronts by land (frontWildSteps = 20)', text)
        self.assertIn('| Held by the enemy at the end | 20 | 10 | 156 |', text)
        self.assertIn('a ceasefire', text)


class Tension(unittest.TestCase):
    def test_each_pair_is_set_both_ways(self):
        answer = {'pairs': [{'a': 'North', 'b': 'South', 'facing': 12, 'edges': 30, 'old': 0.3, 'new': 0.15}],
                  'borderWeight': 0.3, 'borderFull': 12, 'borderEdgesFull': 60}
        text = war.tension_text(answer)
        self.assertIn('| North and South | 12 | 0.300 | 30 | 0.150 | -0.150 |', text)
        self.assertIn('Pairs meeting: 1 by facing towns, 1 by land.', text)


if __name__ == '__main__':
    unittest.main()
