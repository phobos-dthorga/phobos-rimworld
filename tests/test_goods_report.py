"""scripts/goods-report.py: the families' Def file reads as the rules expect, and the patched Defs are read as the framework reads the game.

Synthetic Defs only; nothing reads the owner's game, and the program (tools/GoodsReport) is not run here: the rule tests hold the rules.
"""
import importlib.util
from pathlib import Path
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts'))
SPEC = importlib.util.spec_from_file_location('goods_report', ROOT / 'scripts' / 'goods-report.py')
gr = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(gr)
gr._modkit.ensure()   # the kit's merge of parents, as the script's main does
CARGO = {'Food', 'Raw', 'Made', 'Medicine', 'Weapons'}

DEFS = '''<Defs>
  <ThingCategoryDef><defName>Root</defName></ThingCategoryDef>
  <ThingCategoryDef><defName>Manufactured</defName><parent>Root</parent></ThingCategoryDef>
  <ThingCategoryDef><defName>ResourcesRaw</defName><parent>Root</parent></ThingCategoryDef>
  <ThingDef Name="ResourceBase" Abstract="True"><category>Item</category><thingCategories><li>ResourcesRaw</li></thingCategories></ThingDef>
  <ThingDef ParentName="ResourceBase"><defName>Steel</defName><stuffProps><categories><li>Metallic</li></categories></stuffProps>
    <smallVolume>false</smallVolume><statBases><MarketValue>2</MarketValue><Mass>0.5</Mass></statBases></ThingDef>
  <ThingDef ParentName="ResourceBase"><defName>Gold</defName><stuffProps><categories><li>Metallic</li></categories></stuffProps>
    <smallVolume>true</smallVolume><statBases><MarketValue>10</MarketValue></statBases></ThingDef>
  <ThingDef><defName>Chemfuel</defName><category>Item</category><thingCategories><li>Manufactured</li></thingCategories>
    <statBases><MarketValue>2.3</MarketValue></statBases></ThingDef>
  <ThingDef><defName>Payload</defName><category>Item</category><thingCategories><li>Manufactured</li></thingCategories>
    <statBases><MarketValue>500</MarketValue></statBases></ThingDef>
  <ThingDef><defName>Shell</defName><category>Item</category><thingCategories><li>Manufactured</li></thingCategories>
    <statBases><MarketValue>40</MarketValue></statBases></ThingDef>
  <ThingDef><defName>Modded</defName><category>Item</category><thingCategories><li>Manufactured</li></thingCategories>
    <modExtensions><li Class="Phobos.Framework.WorldMap.PhobosGoodsFamilyExtension"><family>PhobosGoods_Weapons</family></li></modExtensions>
    <statBases><MarketValue>40</MarketValue></statBases></ThingDef>
  <ThingDef><defName>Untraded</defName><category>Item</category><tradeability>None</tradeability></ThingDef>
  <ThingDef><defName>Corpse_Thing</defName><category>Item</category><thingClass>Corpse</thingClass></ThingDef>
  <ThingDef><defName>Wall</defName><category>Building</category></ThingDef>
  <ThingDef><defName>Generator</defName><category>Building</category><minifiedDef>MinifiedThing</minifiedDef>
    <comps>
      <li Class="CompProperties_Power"><compClass>CompPowerPlant</compClass></li>
      <li Class="CompProperties_Refuelable"><fuelFilter><thingDefs><li>Chemfuel</li></thingDefs></fuelFilter></li>
    </comps>
    <costList><Steel>50</Steel></costList><statBases><WorkToBuild>1000</WorkToBuild></statBases></ThingDef>
  <ThingDef><defName>Launcher</defName><category>Building</category>
    <comps><li Class="CompProperties_Refuelable"><fuelFilter><thingDefs><li>Payload</li></thingDefs></fuelFilter></li></comps></ThingDef>
  <ThingDef><defName>Knife</defName><category>Item</category><stuffCategories><li>Metallic</li></stuffCategories><costStuffCount>20</costStuffCount>
    <recipeMaker><recipeUsers><li>Smithy</li></recipeUsers></recipeMaker><statBases><WorkToMake>2000</WorkToMake></statBases></ThingDef>
  <Vehicles.VehicleTurretDef><defName>Gun</defName><ammunition><thingDefs><li>Shell</li></thingDefs></ammunition></Vehicles.VehicleTurretDef>
</Defs>'''


class GoodsReportTests(unittest.TestCase):
    def test_the_families_file_has_twenty_one_families_each_naming_a_cargo_kind(self):
        families = gr.read_families()
        self.assertEqual(len(families), 21)
        self.assertEqual(len({f['key'] for f in families}), 21)
        for family in families:
            self.assertIn(family['cargo'], CARGO, family['key'])
        # The twenty every world has share out a town's whole output and needs; boats, there only with D'thorga Vehicles, are a hundredth on top.
        boats = [f for f in families if f['key'] == 'PhobosGoods_BoatParts']
        self.assertEqual([(f['makeShare'], f['needShare']) for f in boats], [(0.01, 0.01)])
        for share in ('makeShare', 'needShare'):
            self.assertAlmostEqual(sum(f[share] for f in families if f not in boats), 1.0, places=6)
        self.assertEqual(sum(f['fuels'] for f in families), 1)
        self.assertEqual(sum(f['explosives'] for f in families), 1)
        self.assertEqual(sum(f['buildings'] for f in families), 1)

    def world(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        dump = Path(folder.name) / 'PatchedDefs.xml'
        dump.write_text(DEFS, encoding='utf-8')
        jf = gr._patched_defs()
        return gr.World(jf.Defs(dump), jf, gr.read_families())

    def test_goods_are_traded_items_and_buildings_that_pack_up(self):
        payload = self.world().input()
        names = {g['name'] for g in payload['goods']}
        self.assertIn('Steel', names)
        self.assertIn('Generator', names)
        for name in ('Untraded', 'Corpse_Thing', 'Wall', 'Launcher'):
            self.assertNotIn(name, names)

    def test_a_fuel_is_what_a_power_plant_burns_not_what_a_launcher_loads(self):
        goods = {g['name']: g for g in self.world().input()['goods']}
        self.assertTrue(goods['Chemfuel']['fuel'])
        self.assertFalse(goods['Payload']['fuel'])
        self.assertTrue(goods['Shell']['explosive'])
        self.assertFalse(goods['Payload']['explosive'])
        self.assertEqual(goods['Modded']['extension'], 'PhobosGoods_Weapons')
        self.assertEqual(goods['Steel']['categories'], ['ResourcesRaw'])
        self.assertEqual(goods['Knife']['benches'], ['Smithy'])

    def test_a_made_of_stuff_recipe_takes_the_stand_in_its_worth_is_reckoned_with(self):
        world = self.world()
        payload = world.input()
        knife = next(r for r in payload['recipes'] if r['product'] == 'Knife')
        self.assertEqual(knife['inputs'], [{'allowed': ['Steel'], 'count': 20.0, 'getter': 'volume'}])
        # 20 steel at 2 silver and 2000 ticks of work at the game's value for work.
        self.assertAlmostEqual(payload['things']['Knife']['worth'], 20 * 2 + 2000 * gr.VALUE_PER_WORK)
        generator = next(r for r in payload['recipes'] if r['product'] == 'Generator')
        self.assertEqual(generator['inputs'], [{'allowed': ['Steel'], 'count': 50.0, 'getter': 'units'}])
        self.assertEqual(payload['things']['Gold']['volume'], gr.SMALL_VOLUME)


if __name__ == '__main__':
    unittest.main()
