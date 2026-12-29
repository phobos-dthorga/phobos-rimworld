"""Raiders bring the AC-130U Spooky II only if the player switches her on (the owner, 29 Dec 2026, card gs-raiders-fly-her).

Four things could put her in a raider's hands without that: our own raid flights, which take any aircraft whose Def carries a
PhobosRaiderAircraftExtension; VehicleRaid Framework's lists; the sky's traffic; and Vehicle Framework's own raids, which pick a
vehicle by its category (docs/development/vehicle-ac130u.md, GS30). None of them names her. VehicleRaid's templates are not lists: the
game never loads one, so an entry there is the switch the owner asked for, once it is written (slice gs-s8).
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MODS = ROOT / 'mods'
HER = 'Phobos_AC130U'
DEF = MODS / 'PhobosVehicles/Defs/Phobos/Vehicles/AC130U/Vehicle_AC130U.xml'
# The aircraft of ours raiders already fly: each search below must find it, or it is looking in the wrong place.
SPARTAN = 'Phobos_C27J'


def text(path):
    return re.sub(r'<!--.*?-->', '', path.read_text(encoding='utf-8-sig'), flags=re.S)


def files_naming(word, paths):
    # Anywhere in a name: the lists name an aircraft by its PawnKindDef, the Def's name with an ending of its own.
    return [str(p.relative_to(ROOT)) for p in paths if word in text(p)]


class NotRaided(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.xml = sorted(MODS.rglob('*.xml'))

    def test_no_raid_flight_extension(self):
        with_extension = [p for p in self.xml if 'PhobosRaiderAircraftExtension' in text(p)]
        self.assertTrue(files_naming(SPARTAN, with_extension), 'the Spartan carries the extension, so this search is broken')
        self.assertEqual([], files_naming(HER, with_extension))

    def test_in_no_list_vehicleraid_loads(self):
        lists = [p for p in self.xml if 'NaturalRaidPresets' in p.parts]
        self.assertTrue(files_naming(SPARTAN, lists), 'the Spartan is in the lists, so this search is broken')
        self.assertEqual([], files_naming(HER, lists))

    def test_not_in_the_skys_traffic(self):
        traffic = [p for p in self.xml if p.name == 'SkyTraffic.xml']
        self.assertTrue(traffic)
        self.assertEqual([], files_naming(HER, traffic))

    def test_not_a_combat_vehicle_to_vehicle_framework(self):
        category = re.search(r'<vehicleCategory>\s*(\w+)\s*</vehicleCategory>', text(DEF))
        self.assertIsNotNone(category)
        self.assertNotIn('Combat', category.group(1))


if __name__ == '__main__':
    unittest.main()
