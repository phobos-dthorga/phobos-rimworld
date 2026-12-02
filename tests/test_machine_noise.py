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
        rules = {**RULES, 'ourTags': {'Coil': {'kind': 'clicks', 'why': 'its sparks'}}}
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


class RulesFile(unittest.TestCase):
    def test_the_games_rules_read_from_the_radios_def_and_patches(self):
        rules = noise.load_rules()
        self.assertTrue(rules['function'])
        for rule in rules['function']:
            self.assertTrue(rule.get('comp') or rule.get('thingClass') or rule.get('things'), rule)
            self.assertIn(rule['kind'], ('steady hash', 'clicks', 'whistles'), rule)
            self.assertTrue(rule['why'], rule)
        for group, rule in rules['groups'].items():
            self.assertTrue(rule['kind'] and rule['why'], group)
        self.assertEqual(rules['ourTags']['PPCTeslaCoil']['kind'], 'clicks')
        self.assertEqual(rules['ourTags']['Battery']['kind'], 'steady hash')
        self.assertIn(rules['named'], noise.rule_names(rules))


if __name__ == '__main__':
    unittest.main()
