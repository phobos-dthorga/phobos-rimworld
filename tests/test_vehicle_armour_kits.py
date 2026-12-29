"""Our vehicles' armour kits and raid lists name things that exist (D'thorga Framework 0.975.0, Vehicles 0.190.0;
docs/development/aircraft-protection.md, GP10 and GP23). A misspelt key fails silently in the game: the glass stays ordinary, or VehicleRaid
Framework leaves the upgrade out with a warning. Reads our XML only.
"""
import importlib.util
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MODS = ROOT / 'mods'
GLASS = MODS / 'PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/Glass.xml'
RAID = MODS / 'PhobosVehicles/Mods/VehicleRaid'
LISTS = ('vehicleEntries', 'settlementVehicleEntries', 'outpostVehicleEntries', 'ambushVehicleEntries')
BARE, PROTECTED = 'Phobos_C27J_PawnKind', 'Phobos_C27J_Protected_PawnKind'

spec = importlib.util.spec_from_file_location('check_upgrade_trees', ROOT / 'scripts/check-upgrade-trees.py')
trees = importlib.util.module_from_spec(spec)
spec.loader.exec_module(trees)


def entries():
    """Every entry of our own raid lists: the faction, the list, the pawn kind and the element."""
    for path in sorted((RAID / 'NaturalRaidPresets').glob('*.xml')):
        for faction in ET.parse(path).getroot().iter('factionConfigs'):
            for config in faction.findall('li'):
                for name in LISTS:
                    for entry in config.findall(f'{name}/li'):
                        yield config.findtext('factionDefName'), name, entry.findtext('vehicleKindDefName'), entry


class VehicleArmourKitTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.trees = trees.gather(MODS)
        cls.vehicles = {vehicle.name: vehicle.tree for vehicle in trees.vehicles(MODS)}
        cls.kinds = {f'{name}_PawnKind': name for name in cls.vehicles}
        for path in sorted((RAID / 'Defs').glob('*.xml')):
            for kind in ET.parse(path).getroot().iter('PawnKindDef'):
                cls.kinds[kind.findtext('defName')] = kind.findtext('race')

    def test_armoured_glass_nodes_exist(self):
        keys = [li.text for li in ET.parse(GLASS).getroot().iter('armouredCabNodes') for li in li.findall('li')]
        self.assertIn('ArmouredGlazing', keys)
        ours = {node for tree in self.trees.values() for node in tree.nodes}
        self.assertEqual([], [key for key in keys if key not in ours], 'Glass.xml names a node no upgrade tree of ours has')

    def test_raid_lists_name_our_vehicles_and_their_upgrades(self):
        found = 0
        for faction, name, kind, entry in entries():
            with self.subTest(faction=faction, list=name, kind=kind):
                self.assertIn(self.kinds.get(kind), self.vehicles, 'no vehicle of ours has this pawn kind')
                tree = self.trees.get(self.vehicles[self.kinds[kind]])
                for loadout in entry.findall('upgradeLoadouts/li'):
                    keys = [li.text for li in loadout.findall('nodeKeys/li')]
                    self.assertEqual([], [key for key in keys if key not in tree.nodes], 'no such upgrade on it')
                    for key in keys:
                        found += 1
                        node = tree.nodes[key]
                        self.assertEqual([], [need for need in node.prereqs if need not in keys], f'{key} needs these in the loadout too')
                        self.assertEqual([], [other for other in node.excludes if other in keys], f'{key} cannot go with these')
        self.assertGreater(found, 0)

    def test_one_entry_for_each_kind_in_a_list(self):
        seen = [(faction, name, kind) for faction, name, kind, _ in entries()]
        self.assertEqual([], sorted({row for row in seen if seen.count(row) > 1}), 'VehicleRaid reads only the first entry of a kind')

    def test_the_protected_spartan_comes_in_richer_raids_only(self):
        found = {(faction, name, kind): entry for faction, name, kind, entry in entries()}
        protected = [key for key in found if key[2] == PROTECTED]
        self.assertTrue(protected)
        for faction, name, kind in protected:
            self.assertEqual('vehicleEntries', name, 'raids alone')
            bare = found[(faction, name, BARE)]
            for figure in ('minRaidPoints', 'combatPowerOverride'):
                self.assertGreater(float(found[(faction, name, kind)].findtext(figure)), float(bare.findtext(figure)), figure)


if __name__ == '__main__':
    unittest.main()
