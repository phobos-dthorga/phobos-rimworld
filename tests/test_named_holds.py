"""A hold of another mod's that our engine model weighs must be named in full and unloaded only on the ground.

The C-130 and C-295 (fault HD1, ``docs/development/c130-airdrops-beside-ours.md``) keep the vehicle in a comp that exists in two copies,
of which the game runs one. Three things hold together, and each alone would be a fault:

* both loadouts name both copies, or the vehicle weighs nothing with one of them;
* ``VehicleHolds.UnloadRefusal`` asks ``OnMapFlight``, which knows other mods' flights, or Unload works in the air;
* ``Powertrain.MaxGrossKg`` reads the cargo room from the stat handler, past the patch that takes the held vehicle off it, or the
  vehicle counts twice.

Their drops on the world map (the owner's card ``hd-world-drops``) hold together the same way: behind the player's setting, from both
copies of the bay, with the loadmaster kept aboard, and never with a flight of ours, which would put "Airdrop on" beside their author's own.
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
AIRDROPS = ROOT / 'mods/PhobosVehicles/Mods/C130Hercules/Patches/Airdrop_C130Hercules.xml'
LOADOUTS = ROOT / 'mods/PhobosVehicles/Mods/C130Hercules/Defs/Loadouts_C130Hercules.xml'
BAYS = {'VTOLSupplemental.Roles.CompVehicleBay', 'C130Hercules.CompVehicleBay'}


def body(path, start):
    """The source from a member's signature to the next blank line."""
    text = (ROOT / path).read_text(encoding='utf-8-sig')
    found = re.search(re.escape(start) + r'.*?(?=\n\s*\n)', text, flags=re.S)
    return found.group(0) if found else ''


class NamedHolds(unittest.TestCase):
    def test_both_aircraft_name_both_copies_of_the_bay(self):
        loadouts = [d for d in ET.parse(LOADOUTS).getroot() if d.tag.endswith('PhobosVehicleLoadoutDef')]
        self.assertEqual(len(loadouts), 2)
        for loadout in loadouts:
            named = {li.text for li in loadout.findall('heldMassComps/li')}
            self.assertEqual(named, BAYS, loadout.findtext('defName'))

    def test_unloading_asks_every_flight(self):
        code = body('src/PhobosFramework.Vehicles/Hold/VehicleHolds.cs', 'public static string? UnloadRefusal(')
        self.assertIn('OnMapFlight.Airborne(carrier)', code)

    def test_the_heaviest_weight_reads_past_the_hold_patch(self):
        code = body('src/PhobosFramework.Vehicles/Systems/Powertrain.cs', 'public double MaxGrossKg()')
        self.assertIn('statHandler.GetStatValue(VehicleStatDefOf.CargoCapacity)', code)

    def test_world_drops_are_behind_the_setting_and_keep_the_crew(self):
        root = ET.parse(AIRDROPS).getroot()
        extensions = root.findall(".//li[@Class='Phobos.VehicleSystems.PhobosAirdropExtension']")
        self.assertEqual(len(extensions), 2)
        for extension in extensions:
            self.assertEqual(extension.findtext('onlyWithStockSetting'), 'true')
            self.assertEqual({li.text for li in extension.findall('holdComps/li')}, BAYS)
            self.assertIn('Loadmaster', {li.text for li in extension.findall('crewRoles/li')})
            self.assertIsNone(extension.find('lapesKg'))
        self.assertFalse([li for li in root.iter('li') if 'CompProperties_PhobosFlight' in li.get('Class', '')])

    def test_every_drop_asks_the_same_rule_for_a_held_vehicle(self):
        for path in ('Airdrop/Airdrop.cs', 'Airdrop/AirdropArrival.cs', 'Flight/CompPhobosFlight.Drop.cs'):
            text = (ROOT / 'src/PhobosFramework.Vehicles' / path).read_text(encoding='utf-8-sig')
            self.assertIn('MayDrop(', text, path)

    def test_jumpers_leave_out_the_crew_stations(self):
        code = body('src/PhobosFramework.Vehicles/Airdrop/Airdrop.cs', 'public static IEnumerable<Pawn> Jumpers(')
        self.assertIn('crewRoles', code)
        self.assertIn('crew.Contains(handler.role.key)', code)


if __name__ == '__main__':
    unittest.main()
