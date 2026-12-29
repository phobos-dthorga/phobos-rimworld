"""The temperatures a crew acts on are the fuel system's own.

ColdFuelRule.cs (docs/development/airmanship.md, AM5) works out what a crew does about cold fuel outside the game, so it holds the fuel's
freezing point, where it is solid and where it counts as near freezing as constants. The fuel itself is the engine fuel system's, in
Systems_EngineFeed.xml: its "near freezing" stage and its freezing curve. This holds the two together, so a changed figure in one is not
left behind in the other.
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RULE = ROOT / 'src' / 'PhobosFramework.Vehicles' / 'Rules' / 'ColdFuelRule.cs'
SYSTEM = ROOT / 'mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/Systems_EngineFeed.xml'


def constant(name):
    match = re.search(rf'\b{name} = (-?[\d.]+)', RULE.read_text(encoding='utf-8'))
    assert match, name
    return float(match.group(1))


def quantity(name):
    for each in ET.parse(SYSTEM).getroot().iter('li'):
        if each.findtext('name') == name:
            return each
    raise AssertionError(name)


class ColdFuelFigures(unittest.TestCase):
    def test_near_freezing_is_the_stage(self):
        stages = {stage.findtext('label'): stage for stage in quantity('fuelTemperature').find('stages')}
        self.assertEqual(float(stages['near freezing'].findtext('to')), constant('NearFreezingCelsius'))

    def test_the_freezing_curve(self):
        points = [tuple(float(part) for part in point.text.strip('()').split(',')) for point in quantity('fuelFrozen').iter('points').__next__()]
        self.assertEqual({frozen: celsius for celsius, frozen in points}, {1.0: constant('SolidCelsius'), 0.0: constant('FreezesCelsius')})


if __name__ == '__main__':
    unittest.main()
