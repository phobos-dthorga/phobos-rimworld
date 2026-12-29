"""The relight rule's figure for a battery too weak to turn a turbine is the turbine system's own (docs/development/airmanship.md, AM7).

RelightRule.cs is game-free, so it repeats the figure instead of reading the Def. This test holds the two together.
"""

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RULE = ROOT / "src/PhobosFramework.Vehicles/Rules/RelightRule.cs"
SYSTEM = ROOT / "mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/Systems_Turbine.xml"


class RelightFigureTests(unittest.TestCase):
    def test_too_weak_to_light_is_the_turbine_systems_own_figure(self):
        found = re.search(r"LeastStart = ([\d.]+);", RULE.read_text(encoding="utf-8-sig"))
        self.assertIsNotNone(found)
        weak = [
            float(stage.findtext("to"))
            for quantity in ET.parse(SYSTEM).getroot().iter("li")
            if quantity.findtext("name") == "turbineStart"
            for stage in quantity.iterfind("stages/li")
            if stage.findtext("label") == "too weak to light"
        ]
        self.assertTrue(weak)
        self.assertEqual({float(found.group(1))}, set(weak))


if __name__ == "__main__":
    unittest.main()
