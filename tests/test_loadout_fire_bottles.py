"""A loadout that adds the fire suppression mounts itself uses the keys and roles the code reads, and cable controls are read by the flight
hydraulics (D'thorga Framework 0.976.0, Vehicles 0.191.0; docs/development/aircraft-protection.md, GP16 and GP17). A misspelt key fails
silently in the game: the bottle never discharges, or the cables do nothing. Reads our XML and one source file only.
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MODS = ROOT / 'mods'
SYSTEMS = MODS / 'PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems'
CODE = ROOT / 'src/PhobosFramework.Vehicles/Service/FireFighting.cs'
SPARTAN = MODS / 'PhobosVehicles/Defs/Phobos/Vehicles/C27J'
LINER = MODS / 'PhobosVehicles/Mods/CombatExtended/Patches/SpallLiner.xml'
STAT = 'Phobos_ManualReversion'


def constants():
    return dict(re.findall(r'const string (\w+) = "(\w+)";', CODE.read_text(encoding='utf-8')))


def added(root):
    """The parts a loadout, or a patch to one, adds: key to (role, add element)."""
    return {li.findtext('add/key'): (li.findtext('role'), li.find('add')) for li in root.iter('li') if li.find('add/key') is not None}


class LoadoutFireBottleTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.code = constants()
        cls.parts = added(ET.parse(SPARTAN / 'Vehicle_C27J.xml').getroot())

    def test_mounts_use_the_keys_and_roles_the_code_reads(self):
        for key, role in (('EngineSystemKey', 'EngineMountRole'), ('CrewSystemKey', 'CrewMountRole')):
            self.assertIn(self.code[key], self.parts)
            self.assertEqual(self.code[role], self.parts[self.code[key]][0])

    def test_mounts_come_after_every_part_a_save_already_has(self):
        liner = added(ET.parse(LINER).getroot())['PhobosSpallLiner'][1]
        orders = [int(add.findtext('lastOrder') or 0) for key, (_, add) in self.parts.items() if not key.startswith('PhobosSuppression')]
        before = max(orders + [int(liner.findtext('lastOrder'))])
        for key in (self.code['EngineSystemKey'], self.code['CrewSystemKey']):
            add = self.parts[key][1]
            self.assertEqual('true', add.findtext('last'))
            self.assertGreater(int(add.findtext('lastOrder')), before)

    def test_fittings_go_on_those_mounts(self):
        fittings = {d.findtext('defName'): [li.text for li in d.findall('roles/li')] for d in ET.parse(SYSTEMS / 'FireFighting.xml').getroot()}
        self.assertEqual([self.code['EngineMountRole']], fittings['PhobosFitting_SuppressionEngine'])
        self.assertEqual([self.code['CrewMountRole']], fittings['PhobosFitting_SuppressionCrew'])

    def test_cable_controls_turn_one_factor_off_and_the_other_on(self):
        tree = ET.parse(SPARTAN / 'UpgradeTree_C27J.xml').getroot()
        self.assertIn(STAT, [li.findtext('def') for li in tree.iter('li')])
        found = {}
        for effect in ET.parse(SYSTEMS / 'Systems_Avionics.xml').getroot().iter('li'):
            for li in effect.findall('when/conditions/li'):
                if li.findtext('stat') == STAT:
                    found[effect.findtext('factor')] = (effect.find('when').get('Class').split('.')[-1], li.findtext('invert') or 'false')
        self.assertEqual({'0.5': ('When_All', 'true'), '0.7': ('When_Any', 'false')}, found)


if __name__ == '__main__':
    unittest.main()
