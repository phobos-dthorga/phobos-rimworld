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

    def test_a_switch_is_read_as_one_or_zero(self):
        figures = war.territory_figures()
        self.assertIn(figures['encloseGround'], (0.0, 1.0))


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


class Unheld(unittest.TestCase):
    def answer(self):
        return {'unheld': {
            'landTiles': 1000, 'impassableTiles': 50, 'held': 200, 'unheld': 800, 'fringe': 40, 'deep': 300, 'noTown': 10, 'fringeSteps': 10,
            'tableWidth': 30,
            'widths': [{'width': 10, 'withinOne': 100, 'betweenTwo': 50, 'betweenSworn': 5},
                       {'width': 40, 'withinOne': 300, 'betweenTwo': 150, 'betweenSworn': 20}],
            'factions': [{'name': 'North', 'sworn': False, 'tiles': 120, 'area': 90}],
            'pairs': [{'a': 'North', 'b': 'Raiders', 'sworn': True, 'tiles': 30}]}}

    def test_each_gap_width_says_what_filling_it_would_hold(self):
        text = war.land_text(self.answer())
        self.assertIn("held 200 (20.0%); nobody's 800 (80.0%)", text)
        self.assertIn('| 10 | 100 | 50 | 5 | 350 (35.0%) |', text)
        self.assertIn('| 40 | 300 | 150 | 20 | 650 (65.0%) |', text)
        self.assertIn('Beyond a 40-tile gap: 40 tiles within 10 steps', text)

    def test_factions_and_pairs_are_named_with_sworn_enemies_marked(self):
        text = war.land_text(self.answer())
        self.assertIn('| North | 120 | 90 |', text)
        self.assertIn('| North and Raiders (a sworn enemy) | 30 |', text)

    def test_near_towns_say_whether_their_land_meets_and_whether_land_joins_them(self):
        answer = self.answer()
        none = {'met': 0, 'apart': 0, 'noWay': 0}
        answer['neighbours'] = {'bands': [
            {'tiles': 10, 'kinds': {'one': {'met': 9, 'apart': 1, 'noWay': 0}, 'two': none, 'sworn': none}},
            {'tiles': 20, 'kinds': {'one': {'met': 5, 'apart': 4, 'noWay': 2}, 'two': {'met': 1, 'apart': 3, 'noWay': 1}, 'sworn': none}}]}
        text = war.land_text(answer)
        self.assertIn('| up to 10 | 9 | 1 / 0 | 0 | 0 / 0 | 0 | 0 / 0 |', text)
        self.assertIn('| 10 to 20 | 5 | 4 / 2 | 1 | 3 / 1 | 0 | 0 / 0 |', text)

    def test_the_outer_wild_before_the_sharing_says_how_much_is_still_nobodys(self):
        answer = self.answer()
        answer['unheld']['outer'] = {'heldBefore': 150, 'fringeBefore': 60, 'deepBefore': 320, 'fringeKept': 60, 'deepKept': 319, 'fillWidth': 30}
        text = war.land_text(answer)
        self.assertIn('Before the sharing of gaps (up to 30 tiles across), held 150 (15.0%): of its fringe, 60 of 60 tiles', text)
        self.assertIn('deep wild 319 of 320.', text)

    def test_enclosed_ground_and_water_are_counted_at_each_stage(self):
        answer = self.answer()
        answer['enclosed'] = {
            'encloseGround': True, 'narrowSeaWidth': 6, 'impassableTiles': 50, 'waterTiles': 400, 'areaBefore': 260, 'areaAfter': 300,
            'before': {'impassable': 0, 'water': 60}, 'enclosed': {'impassable': 20, 'water': 70}, 'after': {'impassable': 20, 'water': 80},
            'factions': [{'name': 'Esdio', 'impassable': 15, 'water': 12}],
            'stretches': {'open': {'stretches': 1, 'impassable': 5, 'water': 300}, 'one': {'stretches': 3, 'impassable': 20, 'water': 10}}}
        text = war.land_text(answer)
        self.assertIn("| One faction's land alone: held by TE19 | 3 | 20 | 10 |", text)
        self.assertIn('narrow sea up to 6 tiles across), of 50 impassable tiles and 400 of water', text)
        self.assertIn('| With enclosed ground (impassable ground, and lakes past the coastal tiles) | 20 | 70 |', text)
        self.assertIn('| With narrow sea too (adds straits and bays) | 20 | 80 |', text)
        self.assertIn('| Esdio | 15 | 12 |', text)

    def test_an_answer_without_the_figures_says_so(self):
        self.assertIn('no unheld-land figures', war.land_text({}))


if __name__ == '__main__':
    unittest.main()
