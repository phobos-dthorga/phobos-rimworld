"""A vehicle's comp asks ``VehicleAccess.ModeOf`` before it reads how the vehicle was destroyed.

Vehicle Framework's ``VehiclePawn.Destroy`` hands on only two modes, "vanish" and "killed": every other one (taken apart, refunded,
cancelled) becomes "vanish" before ``Pawn.Destroy`` runs, so a comp's ``PostDestroy`` and ``PostDeSpawn`` never hear
``DestroyMode.Deconstruct``. The audit of 28 Dec 2026 found three comps that set things down "when deconstructed" and so never did:
an aircraft's hung stores were destroyed with it, a pitched camp was struck into a vehicle about to be gone, and a set-out trailer
lost what it held. Our prefix on ``VehiclePawn.Destroy`` now keeps the mode asked for, and ``VehicleAccess.ModeOf`` gives it back;
this test refuses a vehicle comp that reads one of the hidden modes in those two methods without asking it.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
# Every assembly that is loaded only with Vehicle Framework, so whose comps may sit on a vehicle.
FOLDERS = ('PhobosFramework.Vehicles', 'PhobosRadio.Vehicles', 'PhobosSubmarines', 'PhobosFarming')
# "Will replace" is left out: a gravship lifting a parked vehicle de-spawns it with that mode directly, never through Destroy,
# so PostDeSpawn hears it truly.
HIDDEN = re.compile(r'DestroyMode\.(Deconstruct|Refund|Cancel|FailConstruction|KillFinalizeLeavingsOnly|QuestLogic)\b')
METHOD = re.compile(r'override\s+void\s+(PostDestroy|PostDeSpawn)\s*\(')
ASK = 'VehicleAccess.ModeOf('
# Comps of a building, which the game destroys itself and tells the truth: the file, and why.
BUILDINGS = {
    'src/PhobosFramework.Vehicles/Service/VehicleHulls.cs': "a hull is a VehicleBuilding, deconstructed by the game's own job",
}


def bodies(text):
    """Each PostDestroy or PostDeSpawn override in this source, as (name, body), by matching its braces."""
    found = []
    for match in METHOD.finditer(text):
        start = text.find('{', match.end())
        if start < 0:
            continue
        depth, at = 0, start
        while at < len(text):
            if text[at] == '{':
                depth += 1
            elif text[at] == '}':
                depth -= 1
                if depth == 0:
                    break
            at += 1
        found.append((match.group(1), text[start:at + 1]))
    return found


def faults(root):
    wrong = []
    for folder in FOLDERS:
        for path in sorted((root / 'src' / folder).rglob('*.cs')):
            name = path.relative_to(root).as_posix()
            if name in BUILDINGS or '/obj/' in name:
                continue
            for method, body in bodies(path.read_text(encoding='utf-8-sig')):
                if HIDDEN.search(body) and ASK not in body:
                    wrong.append(f'{name}: {method} reads a mode Vehicle Framework hides, without {ASK[:-1]}')
    return wrong


class VehicleDestroyModeTest(unittest.TestCase):
    def test_vehicle_comps_ask_for_the_mode(self):
        self.assertEqual([], faults(ROOT))

    def test_the_mode_is_kept_while_a_vehicle_is_destroyed(self):
        patches = (ROOT / 'src/PhobosFramework.Vehicles/Flight/FlightPatches.cs').read_text(encoding='utf-8-sig')
        self.assertIn('VehicleAccess.DestroyingAs[__instance] = mode;', patches)
        self.assertIn('VehicleAccess.DestroyingAs.Remove(__instance);', patches)

    def test_the_listed_buildings_still_exist(self):
        for name in BUILDINGS:
            self.assertTrue((ROOT / name).is_file(), name)

    def test_the_check_finds_a_fault(self):
        source = 'public override void PostDestroy(DestroyMode mode, Map previousMap)\n{\n    if (mode == DestroyMode.Deconstruct) { Drop(); }\n}\n'
        self.assertTrue(any(HIDDEN.search(body) and ASK not in body for _, body in bodies(source)))
        asked = source.replace('if (mode', 'mode = VehicleAccess.ModeOf(Vehicle, mode);\n    if (mode')
        self.assertFalse(any(HIDDEN.search(body) and ASK not in body for _, body in bodies(asked)))


if __name__ == '__main__':
    unittest.main()
