"""Every attack run kind names a fuel phase, and every flight profile read by our own flight lists it.

The run kit (docs/development/aircraft-attack-runs.md, AR13) says a run has its own fuel phase, so a run at high power costs its real fuel.
In the game a profile that does not list the phase flies the run as forward flight, which is right for another author's profile and a
mistake in ours: this test refuses a kind with no phase, and a profile of ours on our own flight's reader that leaves a kind's phase out.
It also holds what is let go on a run (slice ar-s2) to a kind that lets things go, and every such kind to a picture of its own and to
something to fly it with: a test load for the Framework's kinds, and for a kind another mod brings, a store in that mod (Framework 0.1013.0).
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
STORE = 'Phobos.VehicleSystems.PhobosStoreExtension'
GUN_LINE = 'GunLine'            # PhobosAttackRunKindDef.shape's default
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


def shapes() -> dict[str, str]:
    """Each run kind's defName and what it puts on the ground."""
    found: dict[str, str] = {}
    for path in xml_files():
        text = path.read_text(encoding='utf-8')
        if KIND in text:
            for node in ET.fromstring(text).iter(KIND):
                found[node.findtext('defName') or ''] = (node.findtext('shape') or GUN_LINE).strip()
    return found


def stores() -> dict[str, ET.Element]:
    """Each thing an aircraft lets go of on a run: its defName and its extension."""
    found: dict[str, ET.Element] = {}
    for path in xml_files():
        text = path.read_text(encoding='utf-8')
        if STORE not in text:
            continue
        for thing in ET.fromstring(text).iter('ThingDef'):
            for node in thing.findall('modExtensions/li'):
                if node.get('Class') == STORE:
                    found[thing.findtext('defName') or ''] = node
    return found


def homes() -> dict[str, Path]:
    """Each run kind's defName and the file it is in."""
    return {node.findtext('defName') or '': path for path in xml_files() if KIND in path.read_text(encoding='utf-8')
            for node in ET.fromstring(path.read_text(encoding='utf-8')).iter(KIND)}


def store_homes() -> list[tuple[Path, ET.Element]]:
    """Each store's file and its extension."""
    return [(path, node) for path in xml_files() if STORE in path.read_text(encoding='utf-8')
            for node in ET.fromstring(path.read_text(encoding='utf-8')).iter('li') if node.get('Class') == STORE]


def mod_of(path: Path) -> str:
    return path.relative_to(ROOT / 'mods').parts[0]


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

    def test_every_store_names_a_kind_that_lets_things_go(self):
        known = shapes()
        self.assertTrue(stores(), 'no store was found: the test loads should be')
        self.assertEqual([], sorted(name for name, node in stores().items() if known.get(node.findtext('kind') or '', GUN_LINE) == GUN_LINE))

    def test_every_kind_of_run_can_be_flown_with_a_test_load(self):
        """The dev action hangs these, so each kind can be seen before an aircraft carries stores of its own."""
        flown = {node.findtext('kind') for name, node in stores().items() if name.startswith('PhobosTestStore_')}
        lets_go = {kind for kind, shape in shapes().items() if shape != GUN_LINE}
        framework = {kind for kind, path in homes().items() if 'PhobosFramework' in path.parts}
        self.assertEqual([], sorted((lets_go & framework) - flown))
        # A kind that comes with a weapon of its own needs no test load: the weapon is there from the first.
        carried = {(node.findtext('kind'), mod_of(path)) for path, node in store_homes()}
        self.assertEqual([], sorted(kind for kind in lets_go - framework if (kind, mod_of(homes()[kind])) not in carried))

    def test_every_kind_has_its_own_button_picture(self):
        pictures = [(node.findtext('iconPath') or '', mod_of(path)) for path in xml_files() if KIND in path.read_text(encoding='utf-8')
                    for node in ET.fromstring(path.read_text(encoding='utf-8')).iter(KIND)]
        self.assertEqual(len(pictures), len({picture for picture, _ in pictures}), 'two kinds share a picture')
        folders = {'PhobosFramework': 'Mods/VehicleFramework/Common/Textures'}
        self.assertEqual([], [picture for picture, mod in pictures
                              if not (ROOT / 'mods' / mod / folders.get(mod, 'Textures') / f'{picture}.png').is_file()])


if __name__ == '__main__':
    unittest.main()
