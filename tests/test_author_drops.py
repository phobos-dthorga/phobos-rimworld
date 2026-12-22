"""Our wind and landings on the C-130's own airdrops: both copies of the author's code, and nothing of his beyond them.

``src/PhobosFramework.Vehicles/Service/AuthorDrops.cs`` (``docs/development/c130-airdrops-beside-ours.md``, "Our rules on his drops")
hooks private code by name. ``scripts/check-targets.py`` says whether the names still exist; this holds what it cannot see:

* both copies are named member for member, since either may be the one that runs;
* a landing method he stops overriding is never taken from the game's own skyfaller, which would hook every skyfaller;
* a load of another kind built on his (his ejection seats' canopy) is left alone, and the setting starts off.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CODE = (ROOT / 'src/PhobosFramework.Vehicles/Service/AuthorDrops.cs').read_text(encoding='utf-8-sig')
SETTINGS = (ROOT / 'src/PhobosFramework.Vehicles/VehicleSystemsMod.cs').read_text(encoding='utf-8-sig')


class AuthorDrops(unittest.TestCase):
    def test_both_copies_are_named_alike(self):
        named = {space: sorted(re.findall(r'"' + re.escape(space) + r'\.(\w+(?::\w+)?)"', CODE))
                 for space in ('VTOLSupplemental.Roles', 'C130Hercules')}
        self.assertEqual(len(named['C130Hercules']), 7)
        self.assertEqual(named['VTOLSupplemental.Roles'], named['C130Hercules'])

    def test_a_landing_he_no_longer_overrides_is_not_taken_from_the_game(self):
        self.assertIn('person?.DeclaringType is not { Name: "Skyfaller_Parachute" }', CODE)
        self.assertIn('vehicle?.DeclaringType is not { Name: "Skyfaller_VehicleDrop" }', CODE)

    def test_only_his_own_drops_land_by_our_rules(self):
        self.assertIn('load.GetType() != landing.DeclaringType', CODE)

    def test_the_setting_starts_off(self):
        self.assertRegex(SETTINGS, r'public bool authorDropsOurRules;')
        self.assertIn('"PhobosVehicleSystems_AuthorDropsOurRules", false)', SETTINGS)


if __name__ == '__main__':
    unittest.main()
