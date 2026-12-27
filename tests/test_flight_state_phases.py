"""Every state our flight can be in names what the engines are doing in it (docs/development/vehicle-f35b.md, JT7).

Before Framework 0.918.0 a state nobody had listed burned fuel as a hover without a word. This reads the states and the table in the source, so a
state added without its fuel phase is refused here rather than found in play.
"""
from __future__ import annotations

import re
import unittest
from pathlib import Path

SOURCE = Path(__file__).resolve().parent.parent / 'src' / 'PhobosFramework.Vehicles' / 'Flight' / 'CompPhobosFlight.cs'


def states(text: str) -> list[str]:
    body = re.search(r'enum FlightState\s*\{(.*?)\n\}', text, re.S)
    return re.findall(r'^\s*([A-Z]\w+),', body.group(1), re.M) if body else []


def named(text: str) -> list[str]:
    body = re.search(r'static string\? FuelPhase\(FlightState state\)\s*\{(.*?)\n    \}', text, re.S)
    return re.findall(r'case FlightState\.(\w+): return ', body.group(1)) if body else []


class FlightStatePhasesTest(unittest.TestCase):
    def setUp(self):
        self.text = SOURCE.read_text(encoding='utf-8')

    def test_every_state_names_its_fuel_phase(self):
        found = states(self.text)
        self.assertGreater(len(found), 8, 'the states could not be read from the source')
        self.assertEqual(sorted(found), sorted(named(self.text)), 'a flight state with no fuel phase, or one named twice, in FlightStates.FuelPhase')

    def test_a_state_left_out_is_seen(self):
        less = re.sub(r'\n\s*case FlightState\.Orbit: return [^\n]*', '', self.text)
        self.assertNotIn('Orbit', named(less))


if __name__ == '__main__':
    unittest.main()
