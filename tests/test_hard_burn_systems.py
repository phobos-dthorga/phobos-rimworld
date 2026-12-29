"""Every surveillance radar and jammer of ours is a ship system aboard with Hard Burn, at the figure its own reach gives (hb-s2, HB10).

The figures in Mods/HardBurn are authored by one rule each (docs/development/hard-burn-review-2026-12-29.md, "hb-s2 as built"), so a radar or a
jammer added or changed later must have its operation there too, and the figure must follow.
"""
from __future__ import annotations

import math
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

MOD = Path(__file__).resolve().parents[1] / "mods" / "PhobosRadioFramework"
PATCH = MOD / "Mods" / "HardBurn" / "Patches" / "Phobos" / "Radio" / "HardBurnShipSystems.xml"
SYSTEM = "HardBurn.CompProperties_HBShipSystem"
RADAR = "Phobos.Radio.CompProperties_Radar"
JAMMER = "Phobos.Radio.CompProperties_Jammer"

# How far each sees a ten-pod drop, in km (docs/development/radar-and-air-defence.md): the reach its figure is worked out from.
SEES_KM = {"PhobosRadio_RadarGapFiller": 14, "PhobosRadio_RadarAirSearch": 71, "PhobosRadio_RadarLongRange": 314}
GAP_FILLER_SENSOR_KM = 6
STRENGTH_AT_ONE_KILOWATT = 0.7
RADAR_HEAT_PER_WATT = 250
JAMMER_HEAT_PER_WATT = 400


def buildings(comp: str) -> dict[str, ET.Element]:
    """{defName: its comp} for every building of ours that carries this comp."""
    found = {}
    for path in sorted(MOD.rglob("*.xml")):
        if "Defs" not in path.parts:
            continue
        for thing in ET.parse(path).getroot().iter("ThingDef"):
            for li in thing.findall("comps/li"):
                if li.get("Class") == comp:
                    found[thing.findtext("defName")] = thing
    return found


def patched() -> dict[str, ET.Element]:
    """{defName: the ship-system comp the patch gives it}."""
    found = {}
    for operation in ET.parse(PATCH).getroot().iter("Operation"):
        name = re.search(r'defName="([^"]+)"', operation.findtext("xpath")).group(1)
        found[name] = operation.find("value/li")
    return found


def draw(thing: ET.Element) -> float:
    return float(thing.findtext("comps/li/basePowerConsumption"))


class HardBurnSystemsTests(unittest.TestCase):
    def test_every_radar_and_jammer_has_one_and_nothing_else_does(self):
        self.assertEqual(set(patched()), set(buildings(RADAR)) | set(buildings(JAMMER)))
        self.assertEqual({comp.get("Class") for comp in patched().values()}, {SYSTEM})

    def test_a_radar_is_a_sensor_by_how_far_it_sees(self):
        for name, thing in buildings(RADAR).items():
            comp = patched()[name]
            self.assertEqual(comp.findtext("system"), "Sensors", name)
            expected = round(GAP_FILLER_SENSOR_KM * math.sqrt(SEES_KM[name] / SEES_KM["PhobosRadio_RadarGapFiller"]))
            self.assertEqual(float(comp.findtext("sensorKm")), expected, name)
            self.assertEqual(float(comp.findtext("heatWatts")), draw(thing) * RADAR_HEAT_PER_WATT, name)

    def test_a_jammer_is_countermeasures_by_the_watts_it_sends(self):
        for name, thing in buildings(JAMMER).items():
            comp = patched()[name]
            self.assertEqual(comp.findtext("system"), "ECM", name)
            watts = float(thing.findtext("comps/li/radiatedWatts"))
            self.assertAlmostEqual(float(comp.findtext("ecmStrength")), round(STRENGTH_AT_ONE_KILOWATT * math.sqrt(watts / 1000), 1), msg=name)
            self.assertEqual(float(comp.findtext("heatWatts")), draw(thing) * JAMMER_HEAT_PER_WATT, name)


if __name__ == "__main__":
    unittest.main()
