"""scripts/attack-replay.py: what it adds to the attack plan replay of its own (docs/development/faction-attacks.md, FA123). Made-up
figures and our own Defs and code only; nothing here reads a save or the game, and the replay itself is tested in phobos-modkit."""
import importlib.util
import os
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def load(relative, name):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, relative))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


attack = load('scripts/attack-replay.py', 'attack_replay')


class OurFigures(unittest.TestCase):
    def test_the_defs_plan_figures_are_read(self):
        figures = attack.rule_figures()
        self.assertEqual(set(figures), set(attack.FIGURES))
        self.assertGreater(figures['ripeDays'], 0)
        self.assertGreater(figures['worldCap'], 0)

    def test_the_days_pass_tick_is_read_from_the_code(self):
        offset = attack.pass_offset()
        self.assertGreaterEqual(offset, 0)
        self.assertLess(offset, 60000)

    def test_every_figure_is_offered_on_the_what_if_page(self):
        import json
        with open(os.path.join(ROOT, 'config', 'replays.json'), encoding='utf-8') as file:
            entry = next(r for r in json.load(file)['replays'] if r['name'] == attack.REPLAY)
        self.assertEqual({figure['name'] for figure in entry['figures']}, set(attack.FIGURES))


class SavedLists(unittest.TestCase):
    def test_a_saved_list_is_read_item_by_item(self):
        rows = [('threats/li/id', '1'), ('threats/li/incidentDef', 'RaidEnemy'), ('threats/li/home', 'True'),
                ('threats/li/id', '2'), ('threats/li/incidentDef', 'ManhunterPack'), ('threats/li/stats/li/x', 'not this')]
        found = attack.items(rows, 'id')
        self.assertEqual([item['id'] for item in found], ['1', '2'])
        self.assertEqual(found[0]['incidentDef'], 'RaidEnemy')
        self.assertNotIn('x', found[1])


class Totals(unittest.TestCase):
    def test_shares_and_means_are_worked_out_from_the_sums(self):
        series = {name: [0, 0] for name in attack.SERIES}
        series['raids'] = [3, 1]
        series['raids from a plan'] = [1, 1]
        series['days from gathering to raid'] = [10, 20]
        series['days ripe before the raid'] = [None, 4]
        found = attack.totals({'whole': {'series': series}})
        self.assertEqual(found['share'], 50)
        self.assertEqual(found['warning'], 15)
        self.assertEqual(found['waited'], 2)

    def test_no_raid_gives_no_share(self):
        found = attack.totals({'whole': {'series': {}}})
        self.assertEqual((found['share'], found['warning']), (0, 0))

    def test_quadrums_are_named_from_the_first_year(self):
        self.assertEqual(attack.period_names(1, 4, 5500), ['Jugust 5500', 'Septober 5500', 'Decembary 5500', 'Aprimay 5501'])


if __name__ == '__main__':
    unittest.main()
