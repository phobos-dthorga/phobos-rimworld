"""scripts/economy-replay.py: the history it hands the living economy's replay (docs/development/living-economy.md). Made-up
figures only; nothing here reads a save or the game, and the replay itself is tested in phobos-modkit."""
import importlib.util
import os
import unittest
from xml.etree import ElementTree

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def load(relative, name):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, relative))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


replay = load('scripts/economy-replay.py', 'economy_replay')

# A saved line as EconomyPlace.ToLine writes it: key | verdict | outputs | causes | real;ordinary;days;blight;pollution | ...
LINE = 't7|0;0;0|||1.4;2;2;2;0|0;0;0;0|0;0;0;0;0;0|-1;-1;-1;3||'


def place(number, faction_def='Outlander', real=(10.0, 12.0, 3.0), season=(10.0, 12.0, 4.0), days=(15, 15, 4), last=()):
    return {'id': number, 'name': f'Town {number}', 'factionName': 'The Union', 'factionDef': faction_def, 'real': list(real),
            'season': list(season), 'days': list(days), 'lastDays': [list(sample) for sample in last]}


def climate(places):
    return {'data': {'save': 'Made up.rws', 'game': {'ticksGame': 34 * 60000, 'gameStartAbsTick': 0, 'firstYear': 5500, 'hour': 'own'},
                     'quadrums': [{'index': i, 'label': label} for i, label in enumerate(('Aprimay 5500', 'Jugust 5500', 'Septober 5500'))],
                     'places': places}}


class SavedSums(unittest.TestCase):
    def test_a_towns_sums_are_read_from_its_line(self):
        self.assertEqual(replay.saved_sums([LINE, 'f3|0;0;0|', 'w|', 'tx|||', '']), {7: (1.4, 2.0, 2)})

    def test_the_check_sets_the_newest_days_against_the_save(self):
        # [tick, season degrees, real degrees, growth by the season, real growth]: the save's two days are the newest two.
        samples = [(0, 3, 3, 0.9, 0.9), (1, 6, 4, 1.0, 0.72), (2, 6, 4, 1.0, 0.7)]
        compared, agree = replay.check([place(7, last=samples), place(8, last=samples), place(9)], {7: (1.4, 2.0, 2), 8: (0.2, 2.0, 2),
                                                                                                 9: (1.0, 1.0, 2)})
        # Town 9 has fewer samples than the save has days, so it is left out; town 8 disagrees.
        self.assertEqual((compared, agree), (2, 1))

    def test_a_towns_people_are_read_from_its_middle_quadrum(self):
        self.assertEqual(replay.saved_people(['t7|0;0;0|900;2000;8000|||', 't8|0||', 'f3|0;0|900|', 't9|0|0;0;0|']), {7: 200})

    def test_a_towns_size_is_that_of_the_nearest_kind_for_its_tech(self):
        sizes = [replay.town_place(people, 4) for people in (20, 200, 1000, 100000)]
        self.assertEqual(sizes, sorted(sizes))
        self.assertEqual((sizes[0], sizes[-1]), (0, 3))

    def test_every_kind_of_hall_is_read_with_its_parents_figures(self):
        kinds = {kind['key']: kind for kind in replay.hall_kinds([{'family': 'PhobosGoods_Metals', 'workShare': 0.2, 'shares': {'PhobosGoods_Fuels': 1.0}}])}
        self.assertEqual(len(kinds), 18)
        for kind in kinds.values():
            self.assertEqual((len(kind['goods']), len(kind['cost'])), (3, 3))
        self.assertEqual(kinds['PhobosHall_Tannery']['inputs']['PhobosGoods_AnimalGoods'], 0.7)
        self.assertEqual(kinds['PhobosHall_Foundry']['measuredWork'], 0.2)


class Routes(unittest.TestCase):
    ROWS = [['PhobosRadio_GroundRoutes/li/faction', 'Faction_3'], ['PhobosRadio_GroundRoutes/li/fromTown', 'WorldObject_7'],
            ['PhobosRadio_GroundRoutes/li/toTown', 'WorldObject_8'], ['PhobosRadio_GroundRoutes/li/due', str(33 * 60000)],
            ['PhobosRadio_GroundRoutes/li/faction', 'Faction_3'], ['PhobosRadio_GroundRoutes/li/fromTown', 'WorldObject_8'],
            ['PhobosRadio_GroundRoutes/li/toTown', 'WorldObject_7'], ['PhobosRadio_GroundRoutes/li/due', '5'],
            ['PhobosRadio_GroundRoutes/li/ended', '99']]

    def test_a_standing_route_is_read_and_an_ended_one_left_out(self):
        self.assertEqual(replay.routes(self.ROWS), [{'every': 7, 'from': 7, 'to': 8, 'due': 33 * 60000}])

    def test_a_weekly_route_arrives_two_or_three_times_a_quadrum(self):
        game = {'ticksGame': 34 * 60000, 'gameStartAbsTick': 0}
        events = replay.arrivals(replay.routes(self.ROWS), {7: 't7', 8: 't8'}, game, 0, 2)
        # Due on day 33, so it came on days 5, 12, 19 and 26: twice in each of the first two quadrums.
        self.assertEqual(events, [{'period': 0, 'from': 't7', 'to': 't8', 'count': 2}, {'period': 1, 'from': 't7', 'to': 't8', 'count': 2}])
        self.assertEqual(replay.arrivals(replay.routes(self.ROWS), {7: 't7'}, game, 0, 2), [], 'both ends must be counted towns')


class Inputs(unittest.TestCase):
    def test_a_history_is_made_longer_by_whole_years(self):
        found = {'periods': ['Aprimay 5500', 'Jugust 5500', 'Septober 5500', 'Decembary 5500', 'Aprimay 5501'], 'seasons': [0, 1, 2, 3, 0], 'notes': [],
                 'places': [{'key': 't7', 'measures': {'realGrowth': [1, 2, 3, 4, 5], 'people': 80}}],
                 'arrivals': [{'period': 1, 'from': 't7', 'to': 't8', 'count': 2}]}
        made = replay.longer(found, 3)
        self.assertEqual(made['seasons'], [0, 1, 2, 3] * 3, 'the seasons stay in step past the half year at its end')
        self.assertEqual(made['places'][0]['measures'], {'realGrowth': [1, 2, 3, 4, 5, 2, 3, 4, 1, 2, 3, 4], 'people': 80})
        self.assertEqual((made['periods'][4:6], made['periods'][-1]), (['Aprimay 5501', 'Jugust 5501'], 'Decembary 5502'))
        self.assertEqual([event['period'] for event in made['arrivals']], [1, 5, 9])
        self.assertEqual(len(made['notes']), 1, 'and it says so')
        self.assertEqual(len(found['periods']), 5, 'what was kept is not changed')
        with self.assertRaises(replay.ReplayInputsError):
            replay.longer({**found, 'periods': ['Aprimay 5500']}, 3)

    def test_the_history_holds_the_closed_quadrums_of_the_towns_the_game_counts(self):
        towns = [place(7), place(8), place(1, 'PlayerColony'), place(9)]
        found = replay.build_inputs(climate(towns), [LINE, LINE.replace('t7|', 't8|')], [], 'Made up.rws')
        self.assertEqual(found['periods'], ['Aprimay 5500', 'Jugust 5500'], 'the quadrum in progress is not closed')
        self.assertEqual([p['key'] for p in found['places']], ['t7', 't8'], 'the save\'s own list of towns decides')
        self.assertEqual(found['places'][0]['measures'], {'realGrowth': [10.0, 12.0], 'ordinaryGrowth': [10.0, 12.0], 'days': [15, 15]})
        self.assertEqual(found['places'][0]['group'], 'The Union')
        self.assertIn(['Save', 'Made up.rws'], found['facts'])

    def test_a_save_without_the_economy_counts_every_other_factions_settlement(self):
        found = replay.build_inputs(climate([place(7), place(1, 'PlayerColony')]), [], [], 'Old.rws')
        self.assertEqual([p['key'] for p in found['places']], ['t7'])
        self.assertTrue(any('without the living economy' in note for note in found['notes']))
        self.assertEqual(found['check'], {'compared': 0, 'agree': 0})


class Own(unittest.TestCase):
    """The owner's own figures (WI3): a patch of the rules Def's economy block, answered and never written here."""

    def test_a_kept_figure_is_answered_as_a_patch_that_reads_back(self):
        import tempfile
        with tempfile.TemporaryDirectory() as root:
            found = replay.own({'figures': {'frostLearn': 0.5, 'boomGap': 0.08}}, root)
            self.assertEqual(found['path'], 'own/PhobosRadioFramework/Common/Patches/OwnEconomyFigures.xml')
            self.assertFalse(os.path.exists(os.path.join(root, 'own')))
            self.assertIn('PatchOperationConditional', found['text'])
            self.assertIn('[defName="PhobosRadio_Rules"]/economy/frostLearn</xpath>', found['text'])
            self.assertEqual(replay.own_figures(found['text']), {'frostLearn': 0.5, 'boomGap': 0.08})
            path = os.path.join(root, *found['path'].split('/'))
            os.makedirs(os.path.dirname(path))
            with open(path, 'w', encoding='utf-8') as file:
                file.write(found['text'])
            again = replay.own({'figures': {}, 'remove': ['boomGap']}, root)
            self.assertEqual(again['figures'], {'frostLearn': 0.5})
            emptied = replay.own({'remove': ['frostLearn', 'boomGap']}, root)
            self.assertEqual((emptied['figures'], replay.own_figures(emptied['text'])), ({}, {}))
            self.assertIn('<Patch>\n</Patch>', emptied['text'])

    def test_a_name_that_is_no_figure_is_refused(self):
        with self.assertRaises(replay.ReplayInputsError):
            replay.own({'figures': {'a/b': 1}}, ROOT)


    def test_an_industry_figure_is_never_written_as_an_economy_figure(self):
        # The replay's industry figures are set as industry.NAME; the owner's own file holds economy figures only (Framework 0.772.0).
        with self.assertRaises(replay.ReplayInputsError):
            replay.own({'figures': {'industry.partnerTiles': 40}}, ROOT)


class IndustryInputsTests(unittest.TestCase):
    """World industry's part of the history (Framework 0.772.0): the families as the rules know them, with the ground yields that feed them."""

    def test_every_kind_of_place_a_town_opens_is_read_and_the_abandoned_one_is_not(self):
        kinds = {kind['key']: kind for kind in replay.place_kinds()}
        self.assertEqual(sorted(kinds), ['PhobosPlace_Farm', 'PhobosPlace_Mill', 'PhobosPlace_Mine', 'PhobosPlace_SalvageYard'])
        self.assertEqual({kind['movesMost'] for kind in kinds.values()}, {0.08})
        self.assertEqual((kinds['PhobosPlace_Mine']['leastYears'], kinds['PhobosPlace_Mine']['mostYears']), (5, 15))
        self.assertEqual((kinds['PhobosPlace_Farm']['leastYears'], kinds['PhobosPlace_Farm']['mostYears']), (0, 0))
        crops = kinds['PhobosPlace_Farm']['wants'][0]
        self.assertEqual((crops['family'], crops['yields']), ('PhobosGoods_Crops', {'Fields': 1, 'Fertile soil': 0.6, 'Irrigation': 0.8}))

    def test_the_grounds_features_are_read_with_what_they_give(self):
        features = replay.ground_features()
        self.assertEqual(features['MineralRich'], {'digging': 1.5, 'gives': []})
        self.assertEqual(features['ObsidianDeposits']['gives'], [{'yield': 'Obsidian', 'share': 1.0}])

    def test_a_biomes_trees_and_grazing_are_shares_of_its_plants(self):
        biome = ElementTree.fromstring('<BiomeDef><defName>Wood</defName><plantDensity>0.5</plantDensity><wildPlants><Oak>1</Oak><Grass>3</Grass></wildPlants></BiomeDef>')
        # The rose names the biome itself, and the cactus another; neither is a tree or eaten.
        plants = {'Oak': (True, False, {}), 'Grass': (False, True, {}), 'Rose': (False, False, {'Wood': 1.0}), 'Cactus': (False, False, {'Sand': 9.0})}
        self.assertEqual(replay.biome_plants(biome, plants), (0.1, 0.3))
        self.assertEqual(replay.biome_plants(ElementTree.fromstring('<BiomeDef><defName>Ice</defName></BiomeDef>'), plants), (0.0, 0.0))

    def test_the_land_around_a_town_is_counted_in_steps(self):
        class Line:
            def around(self, tile):
                return [beside for beside in (tile - 1, tile + 1) if 0 <= beside < 10]
        self.assertEqual(replay.steps_from(Line(), 1, 2), {1: 0, 0: 1, 2: 1, 3: 2})

    def test_the_replay_opens_places_at_the_games_own_cost_and_line(self):
        choices = ElementTree.parse(os.path.join(ROOT, 'mods/PhobosIndustry/Common/Defs/Phobos/Industry/PlaceChoices.xml')).getroot()
        base = next(e for e in choices if e.get('Name') == 'PhobosPlaceChoiceBase')
        with open(os.path.join(ROOT, 'tools/EconomyReplay/PlacesReplay.cs'), encoding='utf-8') as file:
            text = file.read()
        self.assertIn(f"cost = {base.findtext('cost')}", text)
        self.assertIn(f"line = {base.findtext('line')};", text)

    def test_the_families_carry_their_shares_and_ground_yields(self):
        goods = replay._script('goods-report.py', 'goods_report_for_test')
        found = replay.industry_families(goods, {'PhobosGoods_Metals': 4.0})
        families = {family['key']: family for family in found['families']}
        self.assertEqual(len(families), 21)
        self.assertEqual(families['PhobosGoods_Metals']['groundYields'], ['Ore'])
        self.assertEqual(families['PhobosGoods_Components']['groundYields'], [])
        self.assertEqual(found['worthPerKg'], {'PhobosGoods_Metals': 4.0})


if __name__ == '__main__':
    unittest.main()
