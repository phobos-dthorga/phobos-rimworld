"""Every attack run kind names a fuel phase, and every flight profile read by our own flight lists it.

The run kit (docs/development/aircraft-attack-runs.md, AR13) says a run has its own fuel phase, so a run at high power costs its real fuel.
In the game a profile that does not list the phase flies the run as forward flight, which is right for another author's profile and a
mistake in ours: this test refuses a kind with no phase, and a profile of ours on our own flight's reader that leaves a kind's phase out.
"""
from __future__ import annotations

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
KIND = 'Phobos.VehicleSystems.PhobosAttackRunKindDef'
PROFILE = 'Phobos.VehicleSystems.PhobosVehicleFlightProfileDef'
EXTENSION = 'Phobos.VehicleSystems.PhobosAttackRunExtension'
OWN_READERS = ('Phobos.VehicleSystems.PhaseReader_OwnFlight', 'Phobos.VehicleSystems.PhaseReader_OwnFlightOr')
DEFAULT_PHASE = 'AttackRun'   # PhobosAttackRunKindDef.fuelPhase's default


def xml_files():
    return sorted(path for path in (ROOT / 'mods').rglob('*.xml') if 'Languages' not in path.parts)


def kinds() -> dict[str, str]:
    """Each run kind's defName and its fuel phase."""
    found: dict[str, str] = {}
    for path in xml_files():
        text = path.read_text(encoding='utf-8')
        if KIND not in text:
            continue
        for node in ET.fromstring(text).iter(KIND):
            phase = node.findtext('fuelPhase')
            found[node.findtext('defName') or ''] = DEFAULT_PHASE if phase is None else phase.strip()
    return found


def own_flight_profiles() -> dict[str, set[str]]:
    """Each flight profile of ours read by our own flight, with its phases, after our own patches that replace its reader or phases."""
    phases: dict[str, set[str]] = {}
    own: set[str] = set()
    for path in xml_files():
        text = path.read_text(encoding='utf-8')
        if 'PhobosVehicleFlightProfileDef' not in text:
            continue
        root = ET.fromstring(text)
        for node in root.iter(PROFILE):
            name = node.findtext('defName') or ''
            phases[name] = {li.findtext('phase') or '' for li in node.findall('phases/li')}
            reader = node.find('reader')
            if reader is not None and reader.get('Class') in OWN_READERS:
                own.add(name)
        for operation in root.iter('Operation'):
            xpath = operation.findtext('xpath') or ''
            match = re.search(r'PhobosVehicleFlightProfileDef\[defName="([^"]+)"\]/(reader|phases)$', xpath)
            if not match:
                continue
            name, what = match.groups()
            value = operation.find('value')
            if value is None:
                continue
            if what == 'reader' and value.find('reader') is not None and value.find('reader').get('Class') in OWN_READERS:
                own.add(name)
            if what == 'phases':
                phases[name] = {li.findtext('phase') or '' for li in value.findall('phases/li')}
    return {name: phases.get(name, set()) for name in own}


class AttackRunKindTests(unittest.TestCase):
    def test_there_is_a_kind_and_a_profile_to_hold(self):
        self.assertTrue(kinds(), 'no attack run kind was found: the test reads nothing')
        self.assertGreaterEqual(len(own_flight_profiles()), 3, 'the Osprey, the C-27J and the stock rotorcraft profile fly on our flight')

    def test_every_kind_names_its_fuel_phase(self):
        self.assertEqual([], [name for name, phase in kinds().items() if not phase], 'run kinds with an empty fuelPhase')

    def test_every_profile_on_our_flight_lists_each_kinds_phase(self):
        missing = [f'{profile} lacks {phase} (kind {kind})'
                   for kind, phase in sorted(kinds().items())
                   for profile, listed in sorted(own_flight_profiles().items()) if phase not in listed]
        self.assertEqual([], missing, 'give the profile the phase, e.g. <li><phase>AttackRun</phase><label>on an attack run</label>'
                                      '<demand>0.8</demand></li>')

    def test_every_weapon_names_a_kind_that_exists(self):
        named = set()
        for path in xml_files():
            text = path.read_text(encoding='utf-8')
            if EXTENSION not in text:
                continue
            for node in ET.fromstring(text).iter('li'):
                if node.get('Class') == EXTENSION:
                    named.add((node.findtext('kind') or '', path.name))
        self.assertTrue(named, 'no weapon names a run kind: the practice gun should')
        known = kinds()
        self.assertEqual([], sorted(f'{kind} in {name}' for kind, name in named if kind not in known))


if __name__ == '__main__':
    unittest.main()
