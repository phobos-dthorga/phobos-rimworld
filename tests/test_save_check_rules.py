"""The save checks of ``config/checks.json`` read what our Defs save, and row 27's reads a camp and nothing else.

A rule names a saved history by the system and the quantity (``PhobosVehicleSystems_History_<system>_<quantity>``). A hidden
quantity saves none unless its Def says ``keepHistory``, and a rule on one that is not saved finds nothing for ever, with no error.

Row 27's rule once took a vehicle left parked on the world map, its night heater switched on and burning nothing, for a caravan's
camp (28 Dec 2026, docs/development/test-automation.md).
"""
import base64
import json
import re
import struct
import sys
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts'))
import _modkit  # noqa: E402  (the shared tools' import path)

_modkit.ensure()
from phobos_modkit import checks  # noqa: E402
from phobos_modkit.games.rimworld import save_checks  # noqa: E402

CHECKS = ROOT / 'config' / 'checks.json'
HISTORY = 'PhobosVehicleSystems_History_'
SYSTEM = 'Phobos.VehicleSystems.PhobosVehicleSystemDef'


def saved_histories():
    """Every history our system Defs save, as its key: system and quantity."""
    found = set()
    for path in (ROOT / 'mods').rglob('Defs/**/*.xml'):
        text = path.read_text(encoding='utf-8-sig')
        if SYSTEM not in text:
            continue
        for system in ET.fromstring(text).iter(SYSTEM):
            for quantity in system.findall('quantities/li'):
                if quantity.findtext('hidden') != 'true' or quantity.findtext('keepHistory') == 'true':
                    found.add(f"{system.findtext('defName')}_{quantity.findtext('name')}")
    return found


def series(values, low, high):
    """A history as the game saves it: 16-bit numbers over the quantity's range, oldest first."""
    return base64.b64encode(b''.join(struct.pack('<H', round((v - low) / (high - low) * 65535)) for v in values)).decode()


class SavedHistories(unittest.TestCase):
    def test_every_history_a_rule_reads_is_saved(self):
        saved = saved_histories()
        self.assertIn('PhobosVehicleSystem_Cooling_coolantTemperature', saved)
        read = {path for rule in json.loads(CHECKS.read_text(encoding='utf-8'))['checks'] for path in rule.get('read', {}).values()
                if isinstance(path, str) and path.startswith(HISTORY) and not re.search(r'[*?]', path)}
        self.assertEqual([], sorted(path for path in read if path[len(HISTORY):] not in saved),
                         'config/checks.json reads histories no Def saves: name the quantity as its system Def does, or give a hidden one keepHistory')


class CampedNightHeater(unittest.TestCase):
    def setUp(self):
        self.rule = next(c for c in checks.load_checks(CHECKS, 'save', save_checks.KINDS) if c.id == 'camp-night-heater-coolant')

    def figures(self, burning, coolant=33.0, quantity='Cabin_nightHeaterRunning', player=True):
        saved = [('PhobosVehicleSystems_Loads[nightHeater]', 'True'),
                 (HISTORY + 'PhobosVehicleSystem_Cooling_coolantTemperature', series([coolant] * 240, -60, 200))]
        if burning is not None:
            saved.append((HISTORY + 'PhobosVehicleSystem_' + quantity, series(burning, 0, 1)))
        values = save_checks.read_values(saved, self.rule.read)
        values['ofPlayer'] = player
        return [note.figures for note in checks.judge(self.rule, [checks.Row('truck', 'truck', values)]).noted]

    def test_a_caravan_is_looked_for_among_the_worlds_pawns(self):
        self.assertEqual('world pawn', self.rule.select['place'])

    def test_two_hours_of_burning_count(self):
        self.assertEqual([{'coolant': 33.0, 'lowest4h': 33.0}], self.figures([0] * 220 + [1] * 20))

    def test_an_open_vehicles_heater_counts_too(self):
        self.assertEqual(1, len(self.figures([1] * 240, quantity='Cooling_engineHeaterBurning')))

    def test_a_heater_switched_on_but_not_burning_does_not(self):
        self.assertEqual([], self.figures([0] * 240, coolant=14.7))
        self.assertEqual([], self.figures(None, coolant=14.7))     # a save from before the history was kept

    def test_a_camp_just_begun_ended_or_barely_saved_does_not(self):
        self.assertEqual([], self.figures([0] * 221 + [1] * 19))
        self.assertEqual([], self.figures([1] * 239 + [0]))
        self.assertEqual([], self.figures([1] * 19))

    def test_another_factions_vehicle_does_not(self):
        self.assertEqual([], self.figures([1] * 240, player=False))


if __name__ == '__main__':
    unittest.main()
