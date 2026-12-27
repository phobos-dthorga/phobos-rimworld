"""The machine noise report's four layers (scripts/machine-noise.py; docs/development/radio-machine-noise.md, row MN1).

Synthetic Defs and classes written for these tests; the real rules file is read for its shape only.
"""
from collections import Counter
import importlib.util
import json
import os
import unittest
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
spec = importlib.util.spec_from_file_location('machine_noise', os.path.join(ROOT, 'scripts/machine-noise.py'))
noise = importlib.util.module_from_spec(spec)
spec.loader.exec_module(noise)
colony = noise.colony_noise
noise._modkit.ensure()   # the kit's report shapes, as the script's main does

BASES = {
    'Verse.ThingComp': None,
    'RimWorld.CompPower': 'Verse.ThingComp',
    'RimWorld.CompPowerTrader': 'RimWorld.CompPower',
    'RimWorld.CompPowerTransmitter': 'RimWorld.CompPower',
    'RimWorld.CompPowerBattery': 'RimWorld.CompPower',
    'RimWorld.CompPowerPlant': 'RimWorld.CompPowerTrader',
    'RimWorld.CompPowerPlantSolar': 'RimWorld.CompPowerPlant',
    'SomeMod.CompBrightPanel': 'RimWorld.CompPowerPlantSolar',
    'RimWorld.CompRefuelable': 'Verse.ThingComp',
    'Verse.CompProperties': None,
    'RimWorld.CompProperties_Power': 'Verse.CompProperties',
    'RimWorld.CompProperties_Battery': 'RimWorld.CompProperties_Power',
    'RimWorld.CompProperties_Refuelable': 'Verse.CompProperties',
    'Verse.Building': None,
    'RimWorld.Building_WorkTable': 'Verse.Building',
    'Phobos.Radio.RadioNoiseExtension': None,
}
RULES = {
    'named': 'Phobos.Radio.RadioNoiseExtension',
    'machines': ['RimWorld.CompPowerTrader', 'RimWorld.CompPowerBattery'],
    'power': 'RimWorld.CompProperties_Power',
    'defaultComps': {'RimWorld.CompProperties_Battery': 'RimWorld.CompPowerBattery',
                     'RimWorld.CompProperties_Refuelable': 'RimWorld.CompRefuelable'},
    'function': [
        {'comp': 'RimWorld.CompPowerPlantSolar', 'kind': 'steady hash', 'why': 'an inverter'},
        {'comp': 'RimWorld.CompPowerPlant', 'with': 'RimWorld.CompRefuelable', 'kind': 'clicks', 'why': 'ignition'},
        {'comp': 'RimWorld.CompPowerBattery', 'kind': 'steady hash', 'why': 'a charge controller'},
        {'comp': 'RimWorld.CompPowerTrader', 'group': 'Temperature', 'kind': 'quiet', 'why': 'a heater'},
        {'thingClass': 'RimWorld.Building_WorkTable', 'kind': 'clicks', 'why': 'motors'},
    ],
    'groups': {'Joy': {'kind': 'whistles', 'why': 'screens'}},
    'stray': {'kind': 'steady hash', 'why': 'unknown electronics'},
}


def thing(def_name, comps='', group=None, thing_class=None, extensions=''):
    parts = [f'<ThingDef><defName>{def_name}</defName><label>{def_name.lower()}</label>']
    if thing_class:
        parts.append(f'<thingClass>{thing_class}</thingClass>')
    if group:
        parts.append(f'<designationCategory>{group}</designationCategory>')
    if comps:
        parts.append(f'<comps>{comps}</comps>')
    if extensions:
        parts.append(f'<modExtensions>{extensions}</modExtensions>')
    return ET.fromstring(''.join(parts) + '</ThingDef>')


def power(comp_class, watts):
    return f'<li Class="CompProperties_Power"><compClass>{comp_class}</compClass><basePowerConsumption>{watts}</basePowerConsumption></li>'


class Layers(unittest.TestCase):
    def setUp(self):
        self.types = noise.Types(BASES)
        self.unknown = Counter()

    def classify(self, node):
        return noise.classify(node, self.types, RULES, self.unknown)

    def test_a_named_tag_comes_first(self):
        found = self.classify(thing('Gen', power('CompPowerPlantSolar', -1700),
                                    extensions='<li Class="Phobos.Radio.RadioNoiseExtension"/>'))
        self.assertEqual(found['layer'], 'named')

    def test_a_machine_our_patches_tag_is_named_though_the_patched_file_predates_it(self):
        rules = {**RULES, 'ourTags': {'Coil': noise.tag_fields(ET.fromstring('<li><kind>Clicks</kind><why>its sparks</why></li>'))}}
        found = noise.classify(thing('Coil', power('CompPowerTrader', 200), 'SomeModsTab'), self.types, rules, self.unknown)
        self.assertEqual((found['layer'], found['kind'], found['why']), ('named', 'clicks', 'its sparks'))

    def test_a_rule_by_name_and_a_rule_for_small_machines_only(self):
        rules = {**RULES, 'function': [{'things': ['Radar'], 'kind': 'clicks', 'why': 'pulses'},
                                       {'comp': 'RimWorld.CompPowerTrader', 'mostWatts': 120.0, 'kind': 'steady hash', 'why': 'a lamp', 'rest': 'Mostly'}]}
        found = [noise.classify(thing(name, power('CompPowerTrader', watts), 'Joy'), self.types, rules, self.unknown)
                 for name, watts in (('Radar', 900), ('Lamp', 30), ('Fridge', 400))]
        self.assertEqual([(m['layer'], m['why'], m.get('rest')) for m in found],
                         [('function', 'pulses', None), ('function', 'a lamp', 'Mostly'), ('group', 'screens', None)])

    def test_a_def_with_no_name_is_left_out(self):
        self.assertIsNone(self.classify(ET.fromstring('<ThingDef><comps>' + power('CompPowerTrader', 5) + '</comps></ThingDef>')))

    def test_a_mods_class_built_on_a_known_one_is_caught_by_function(self):
        found = self.classify(thing('Panel', power('SomeMod.CompBrightPanel', -900)))
        self.assertEqual((found['layer'], found['kind'], found['watts'], found['power']), ('function', 'steady hash', 900.0, 'makes'))

    def test_a_rule_with_a_second_comp_and_a_comp_named_only_by_its_properties(self):
        fuelled = thing('Engine', power('CompPowerPlant', -1000) + '<li Class="CompProperties_Refuelable"/>')
        self.assertEqual(self.classify(fuelled)['why'], 'ignition')
        battery = self.classify(thing('Cell', '<li Class="CompProperties_Battery"/>'))
        self.assertEqual((battery['layer'], battery['why'], battery['watts']), ('function', 'a charge controller', None))

    def test_a_rule_with_a_group_holds_only_in_that_group(self):
        self.assertEqual(self.classify(thing('Heater', power('CompPowerTrader', 175), 'Temperature'))['kind'], 'quiet')
        self.assertEqual(self.classify(thing('Lamp', power('CompPowerTrader', 30), 'Joy'))['layer'], 'group')

    def test_the_thing_class_then_the_group_then_a_stray(self):
        self.assertEqual(self.classify(thing('Bench', power('CompPowerTrader', 250), 'Production',
                                             'Building_WorkTable'))['why'], 'motors')
        self.assertEqual(self.classify(thing('Telly', power('CompPowerTrader', 330), 'Joy'))['kind'], 'whistles')
        stray = self.classify(thing('Gadget', power('CompPowerTrader', 80), 'SomeModsTab'))
        self.assertEqual((stray['layer'], stray['kind'], stray['watts'], stray['power']), ('stray', 'steady hash', 80.0, 'draws'))

    def test_a_conduit_and_an_unpowered_thing_are_no_machines(self):
        self.assertIsNone(self.classify(thing('Conduit', power('CompPowerTransmitter', 0), 'Power')))
        self.assertIsNone(self.classify(thing('Chair', group='Furniture')))

    def test_class_names_no_assembly_defines_are_counted(self):
        found = self.classify(thing('Odd', power('CompPowerTrader', 10) + '<li Class="Elsewhere.CompProperties_Odd"/>',
                                    thing_class='Elsewhere.Building_Odd'))
        self.assertEqual(found['layer'], 'stray')
        self.assertEqual(self.unknown, Counter({'Elsewhere.CompProperties_Odd': 1, 'Elsewhere.Building_Odd': 1}))

    def test_a_short_name_prefers_the_games_namespaces(self):
        types = noise.Types({'SomeMod.CompPowerTrader': None, 'RimWorld.CompPowerTrader': None})
        self.assertEqual(types.full('CompPowerTrader'), 'RimWorld.CompPowerTrader')
        self.assertIsNone(types.full('Other.CompPowerTrader'))


class TagsAndComps(unittest.TestCase):
    TAG = '<li Class="Phobos.Radio.RadioNoiseExtension">{}</li>'

    def setUp(self):
        self.types = noise.Types({**BASES, 'SomeMod.CompProperties_Glow': 'Verse.CompProperties', 'SomeMod.CompGlow': 'Verse.ThingComp',
                                  'SomeMod.CompProperties_Tank': 'RimWorld.CompProperties_Battery', 'SomeMod.CompProperties_Odd': 'Verse.CompProperties',
                                  'SomeMod.CompProperties_Fake': 'Verse.CompProperties', 'SomeMod.CompFake': None})

    def tagged(self, fields, comps=power('CompPowerPlantSolar', -1700)):
        return noise.classify(thing('Gen', comps, extensions=self.TAG.format(fields)), self.types, RULES, Counter())

    def test_a_tags_fields_fall_through_to_the_layer_below(self):
        found = self.tagged('<noiseDbmAt1m>-80</noiseDbmAt1m>')
        self.assertEqual((found['layer'], found['kind'], found['why'], found['level']), ('named', 'steady hash', 'an inverter', -80.0))
        found = self.tagged('<kind>Whistles</kind><why>its computer</why><computerNoise>true</computerNoise><noiseWhen>Always</noiseWhen>')
        self.assertEqual((found['kind'], found['why'], found['computer'], found['when'], found.get('level')), ('whistles', 'its computer', True, 'Always', None))

    def test_a_silent_tag_makes_no_noise(self):
        self.assertEqual(self.tagged('<silent>true</silent>')['kind'], 'quiet')

    def test_a_comp_set_in_a_constructor_is_told_by_its_name_or_its_base(self):
        unseen = Counter()
        node = thing('Thing', ''.join(f'<li Class="SomeMod.CompProperties_{name}"/>' for name in ('Glow', 'Tank', 'Odd', 'Fake')))
        found = {props: comp for props, comp, _li in noise.comps_of(node, self.types, RULES, Counter(), unseen)}
        self.assertEqual(found, {'SomeMod.CompProperties_Glow': 'SomeMod.CompGlow', 'SomeMod.CompProperties_Tank': 'RimWorld.CompPowerBattery',
                                 'SomeMod.CompProperties_Odd': None, 'SomeMod.CompProperties_Fake': None})   # CompFake is no comp
        self.assertEqual(unseen, Counter({'SomeMod.CompProperties_Odd': 1, 'SomeMod.CompProperties_Fake': 1}))


class ColonyReport(unittest.TestCase):
    """The colony report's reading of a save (synthetic things), up to what it hands the game's own sums; those have their own tests in C#."""
    SETTINGS = {'metresPerCell': 1.0, 'gentler': False, 'depth': 'Everything', 'terminalNoise': True}

    def setUp(self):
        self.rules_node = next(child for child in ET.parse(noise.RULES).getroot() if child.tag.endswith('RadioMachineNoiseDef'))
        self.machines = {name: {'def': name, 'layer': layer, 'kind': kind, 'why': why, 'watts': watts, **more} for name, layer, kind, why, watts, more in (
            ('Bench', 'function', 'clicks', 'motors', 250.0, {'rest': 'Unattended'}), ('SunLamp', 'named', 'steady hash', 'its ballast', 2900.0, {'level': -72.0}),
            ('Gadget', 'stray', 'steady hash', 'unknown electronics', 80.0, {}), ('Cell', 'function', 'steady hash', 'a charge controller', None, {'battery': True}),
            ('PhobosRadio_Jammer', 'group', 'steady hash', 'its power supply', 4000.0, {}), ('Dish', 'function', 'quiet', 'its gear is shielded', 600.0, {}),
            ('Desk', 'named', 'whistles', 'its computer', 150.0, {'computer': True, 'level': -97.0}))}
        self.facts = {'Bench': {'hitPoints': 200, 'idle': 50.0}, 'PhobosRadio_Jammer': {'standby': 0.1}, 'Dish': {'antenna': {'band': 'B', 'extraDb': 3.0}, 'telescope': {'shieldDb': 10.0}}}

    def handed(self, *things, **settings):
        found = {'things': [{'def': name, 'x': 1, 'z': 2, 'hitPoints': hp, 'text': text} for name, hp, text in things], 'size': (10, 20)}
        return colony.colony_input(found, self.machines, self.facts, self.rules_node, 0.67, {**self.SETTINGS, **settings}, {'B': 440.0})

    def test_each_machine_is_handed_over_as_the_game_would_count_it(self):
        payload, _things, _ears, _idle = self.handed(('Bench', 50, ''), ('SunLamp', 100, ''), ('Gadget', 100, ''), ('Cell', 100, ''))
        bench, lamp, gadget, cell = payload['machines']
        self.assertEqual((bench['watts'], bench['atRest'], bench['sound'], bench['category']), (50.0, True, 0.25, 'Workbenches, factories and farms'))
        self.assertEqual((lamp['fixed'], lamp['sound'], lamp['category']), (-72.0, None, 'Sun lamps'))
        self.assertEqual((gadget['perWatt'], gadget['cap']), (-122.0, -97.0))   # a stray's own low figures, not its kind's
        self.assertEqual(cell['watts'], 5.0)

    def test_a_machine_that_is_off_or_broken_is_silent_and_listed(self):
        payload, _things, _ears, idle = self.handed(('Gadget', 1, '<switchOn>False</switchOn>'), ('Gadget', 1, '<brokenDown>True</brokenDown><powerOn>False</powerOn>'))
        self.assertEqual(payload['machines'], [])
        self.assertEqual(idle, [('Gadget', 'switched off'), ('Gadget', 'broken down')])

    def test_a_jammer_stands_by_until_it_sends(self):
        payload, *_ = self.handed(('PhobosRadio_Jammer', 1, ''), ('PhobosRadio_Jammer', 1, '<PhobosJammerSending>True</PhobosJammerSending>'))
        self.assertEqual([m['watts'] for m in payload['machines']], [400.0, 4000.0])

    def test_a_quiet_antenna_listens_and_makes_no_noise(self):
        payload, *_ = self.handed(('Dish', 1, ''))
        self.assertEqual(payload['machines'], [])
        self.assertEqual(payload['ears'], [{'name': 'Dish', 'x': 1, 'z': 2, 'mhz': 440.0, 'extraDb': 3.0, 'shield': 10.0}])

    def test_a_dish_with_shielded_gear_makes_no_noise_by_its_own_power(self):
        # Radio 0.564.0: only an amplifier on top of it does, and a save holds no live watts.
        types = noise.Types({**BASES, 'Phobos.Radio.CompMicrowaveDish': 'Verse.ThingComp', 'Phobos.Radio.CompProperties_MicrowaveDish': 'Verse.CompProperties'})
        node = thing('PhobosRadio_MicrowaveDish', power('CompPowerTrader', 80) + '<li Class="Phobos.Radio.CompProperties_MicrowaveDish"/>', 'PhobosRadio_Architect')
        self.machines['PhobosRadio_MicrowaveDish'] = noise.classify(node, types, noise.load_rules(), Counter())
        self.assertTrue(self.machines['PhobosRadio_MicrowaveDish']['shielded'])
        self.assertEqual(self.handed(('PhobosRadio_MicrowaveDish', 1, ''))[0]['machines'], [])

    def test_the_players_settings_leave_layers_out(self):
        things = (('Bench', 1, ''), ('SunLamp', 1, ''), ('Gadget', 1, ''), ('Desk', 1, ''))
        self.assertEqual([m['name'] for m in self.handed(*things, depth='NamedOnly')[0]['machines']], ['SunLamp', 'Desk'])
        self.assertEqual([m['name'] for m in self.handed(*things, terminalNoise=False)[0]['machines']], ['Bench', 'SunLamp', 'Gadget'])

    def test_our_own_defs_give_the_bands_the_cures_and_the_fade(self):
        self.assertEqual(colony.band_centres()['PhobosRadio_VHF'], 146.0)
        labels, stations = colony.cures()
        self.assertEqual(labels['PhobosRadio_UpgradeNoiseCanceller'], 'noise canceller')
        self.assertIn('PhobosRadio_HfStation', stations)
        self.assertTrue(0 < colony.fade_start() < 1)

    def test_a_defs_facts_and_a_things_saved_words(self):
        node = ET.fromstring('<ThingDef><label>dish</label><statBases><MaxHitPoints>300</MaxHitPoints></statBases></ThingDef>')
        antenna = ET.fromstring('<li><bands><li>B</li></bands><noiseExtraDb>3</noiseExtraDb></li>')
        self.assertEqual(colony.facts_of(node, [(colony.ANTENNA, None, antenna)]), {'label': 'dish', 'hitPoints': 300.0, 'antenna': {'band': 'B', 'extraDb': 3.0}})
        stuffed = ET.fromstring('<ThingDef><stuffCategories><li>Metallic</li></stuffCategories></ThingDef>')
        self.assertIsNone(colony.facts_of(stuffed, [])['hitPoints'])
        self.assertEqual(colony.saved_upgrades('<a/><PhobosUpgradesFitted><li>One</li><li>Two</li></PhobosUpgradesFitted>'), ['One', 'Two'])

    def test_the_report_reads_and_warns_of_an_antenna_that_hears_itself(self):
        payload, _things, ears, idle = self.handed(('Gadget', 1, ''), ('Dish', 1, ''), ('Gadget', 1, '<switchOn>False</switchOn>'))
        answer = {'levels': [-100.0], 'sources': 1, 'map': {'tenthsDbm': [-120.0] * 9, 'quietShare': 0.4, 'quietDbm': -127.0},
                  'ears': [{'dbm': -99.0, 'referenceDbm': -99.0, 'ownShare': 0.9, 'withoutOwnDbm': -110.0, 'loudest': [{'machine': 0, 'cells': 0.0, 'share': 1.0}],
                            'categories': {'Strays nothing knows': 1.0}, 'kelvin': 500.0}]}
        self.machines['Gadget']['group'] = 'SomeModsTab'
        report = colony.build({'save': 'A.rws', 'things': [], 'size': (10, 20), 'otherMaps': 0}, payload, answer, ears, idle, self.machines, self.facts, {}, set(),
                              self.SETTINGS, 25, {'save': 'B.rws', 'sources': 3, 'types': {'Gadget': 4}})
        from phobos_modkit.report import render_markdown
        text = render_markdown(report, str)
        for words in ('hears itself: 90%', '500 K: too much', 'Since B.rws', '-3 machines', 'SomeModsTab', 'switched off'):
            self.assertIn(words, text)


class RulesFile(unittest.TestCase):
    def test_the_games_rules_read_from_the_radios_def_and_patches(self):
        rules = noise.load_rules()
        self.assertTrue(rules['function'])
        for rule in rules['function']:
            self.assertTrue(rule.get('comp') or rule.get('thingClass') or rule.get('things'), rule)
            self.assertIn(rule['kind'], ('steady hash', 'clicks', 'whistles', 'quiet'), rule)
            self.assertTrue(rule['why'], rule)
        for group, rule in rules['groups'].items():
            self.assertTrue(rule['kind'] and rule['why'], group)
        self.assertEqual(rules['ourTags']['PPCTeslaCoil']['kind'], 'clicks')
        self.assertEqual(rules['ourTags']['Battery']['kind'], 'steady hash')
        self.assertEqual(rules['ourTags']['PPCTeslaCoil']['level'], -45.0)
        self.assertIn(rules['named'], noise.rule_names(rules))

    def test_what_listens_is_quiet_and_a_radar_is_not(self):
        # Radio 0.563.1: a great dish heard its own power supply. A radar has an antenna's comp beside its own at most, so it must be asked first.
        types = noise.Types({**BASES, **{f'Phobos.Radio.{name}': base for name, base in (
            ('CompRadar', 'Verse.ThingComp'), ('CompAntenna', 'Verse.ThingComp'), ('CompTelescope', 'Verse.ThingComp'),
            ('CompProperties_Radar', 'Verse.CompProperties'), ('CompProperties_Antenna', 'Verse.CompProperties'), ('CompProperties_Telescope', 'Verse.CompProperties'))}})
        rules = noise.load_rules()

        def kind(*comps):
            node = thing('Thing', power('CompPowerTrader', 600) + ''.join(f'<li Class="Phobos.Radio.CompProperties_{c}"/>' for c in comps), 'PhobosRadio_Architect')
            return noise.classify(node, types, rules, Counter())['kind']
        self.assertEqual([kind('Telescope'), kind('Telescope', 'Antenna'), kind('Antenna'), kind('Radar'), kind('Radar', 'Antenna'), kind()],
                         ['quiet', 'quiet', 'quiet', 'clicks', 'clicks', 'steady hash'])

    def test_a_plant_that_takes_fuel_and_has_no_ignition_is_no_engine(self):
        rules, types = noise.load_rules(), noise.Types(BASES)
        for name, why in (('ShipWallSmallColdNnclearGeneratorCabin', "a reactor's generator"), ('RefuseUltraGenerator', "a steam turbine's generator"),
                          ('SomeonesEngine', "an engine's ignition")):
            node = thing(name, power('CompPowerPlant', -1000) + '<li Class="CompProperties_Refuelable"/>')
            self.assertEqual(noise.classify(node, types, rules, Counter())['why'], why)

    def test_a_weapon_that_waits_for_missiles_rests(self):
        rests = {name: rule.get('rest') for rule in noise.load_rules()['function'] for name in rule.get('things', ())}
        self.assertEqual((rests['IRBM_CIWS_Guns'], rests['IRBM_CIWS_Laser']), ('Mostly', 'Mostly'))

    def test_every_cause_of_noise_has_one_category_in_the_colony_report(self):
        # A new rule's words need a category too, or its machines land in "Anything else".
        rules = noise.load_rules()
        titles = [title for title, _test in colony.CATEGORIES]
        self.assertEqual(len(titles), len(set(titles)))
        whys = [why for _title, test in colony.CATEGORIES for why in test.get('whys', ())]
        self.assertEqual(len(whys), len(set(whys)))
        causes = {rule['why'] for rule in [*rules['function'], *rules['groups'].values()] if rule['kind'] != 'quiet'}
        causes |= {tag['why'] for tag in rules['ourTags'].values() if tag['why'] and not tag['silent']} | {rules['stray']['why']}
        self.assertEqual(causes - set(whys), set())


if __name__ == '__main__':
    unittest.main()
