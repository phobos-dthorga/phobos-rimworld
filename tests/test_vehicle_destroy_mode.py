"""A vehicle's comp asks ``VehicleAccess.ModeOf`` before it reads how the vehicle was destroyed.

Vehicle Framework's ``VehiclePawn.Destroy`` hands on only two modes, "vanish" and "killed": every other one (taken apart, refunded,
cancelled) becomes "vanish" before ``Pawn.Destroy`` runs, so a comp's ``PostDestroy`` and ``PostDeSpawn`` never hear
``DestroyMode.Deconstruct``. The audit of 28 Dec 2026 found three comps that set things down "when deconstructed" and so never did:
an aircraft's hung stores were destroyed with it, a pitched camp was struck into a vehicle about to be gone, and a set-out trailer
lost what it held. Our prefix on ``VehiclePawn.Destroy`` now keeps the mode asked for, and ``VehicleAccess.ModeOf`` gives it back;
this test refuses a vehicle comp that reads one of the hidden modes in those two methods without asking it.

That check cannot see a comp that never reads the mode at all, and those were the worse ones (the follow-up of 29 Dec 2026): the game
does not set down or destroy what a comp's ThingOwner holds, so a comp that does nothing leaves it in neither place, and one that
destroys it in every mode destroys it when she is taken apart too. A sling's load came down where it was lifted or was destroyed, a
trailer still on the tow bar was destroyed with whoever rode in it, a tank's whole load went without a word, and cartridges and
waiting ammunition were destroyed. So the second check here: **every comp on a vehicle that holds things says what becomes of them
when she is destroyed**, by asking ``VehicleAccess.ModeOf`` in one of its ending methods, or by a line in ``SETS_DOWN`` naming the
code that sets them down whatever the mode, which this test then holds to the source.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
# Every assembly that is loaded only with Vehicle Framework, so whose comps may sit on a vehicle.
FOLDERS = ('PhobosFramework.Vehicles', 'PhobosFramework.Vehicles.Dmse', 'PhobosFramework.Vehicles.Hygiene', 'PhobosFramework.Vehicles.Outposts',
           'PhobosFramework.Vehicles.Pipes', 'PhobosFramework.Vehicles.Rimefeller', 'PhobosRadio.Vehicles', 'PhobosSubmarines', 'PhobosFarming')
# "Will replace" is left out: a gravship lifting a parked vehicle de-spawns it with that mode directly, never through Destroy,
# so PostDeSpawn hears it truly.
HIDDEN = re.compile(r'DestroyMode\.(Deconstruct|Refund|Cancel|FailConstruction|KillFinalizeLeavingsOnly|QuestLogic)\b')
METHOD = re.compile(r'override\s+void\s+(PostDestroy|PostDeSpawn)\s*\(')
ASK = 'VehicleAccess.ModeOf('
# Comps of a building, which the game destroys itself and tells the truth: the file, and why.
BUILDINGS = {
    'src/PhobosFramework.Vehicles/Service/VehicleHulls.cs': "a hull is a VehicleBuilding, deconstructed by the game's own job",
}

# ---- The second check: a comp that holds things ----

# A comp's class, with what it lists after its name (its base and interfaces; a partial class lists them in any of its files).
CLASS = re.compile(r'\bclass\s+(Comp\w+)\b([^{;]*)\{')
# The interfaces that mean "this holds things or people": the game's, and a room that closes (its ledger holds a room's things).
HOLDS = re.compile(r'\b(IThingHolder|IPhobosRoomHost)\b')
# Comps that hold goods as numbers, which no interface shows: the file, and what it holds.
HOLDS_AS_NUMBERS = {
    'CompPhobosTank': 'a liquid load, in litres by compartment',
    'CompPhobosBulkHold': 'loose goods, by count',
}
# Every method a vehicle's comp hears of her end in: the game's two, and Vehicle Framework's own two, which it calls first.
ENDING = re.compile(r'override\s+void\s+(PostDestroy|PostDeSpawn|OnDestroy|OnDeSpawn)\s*\(')
# Holders that set down what they hold whatever the mode, so need not ask for it: the file and the code that does it (held to the
# source below, so a line here cannot outlive the code), and why that is right.
SETS_DOWN = {
    'CompPhobosHold': ('src/PhobosFramework.Vehicles/Hold/CompPhobosHold.cs', 'VehicleHolds.PutOutOrKeep(vehicle, parent.Position, previousMap',
                       'every vehicle aboard is stood beside her, or waits at a depot, however she ends on a map'),
    'CompPhobosSling': ('src/PhobosFramework.Vehicles/Sling/CompPhobosSling.cs', 'VehicleHolds.PutOutOrKeep(vehicle, under, previousMap',
                        'the load comes down where she was, however she ends on a map'),
    'CompPhobosHitch': ('src/PhobosFramework.Vehicles/Hitch/CompPhobosHitch.cs', 'if (Vehicle.Spawned) SetDownAsLost(lost);',
                        'a trailer still on the tow bar is set down beside her, however she ends on a map'),
    'CompPhobosToolArm': ('src/PhobosFramework.Vehicles/Dig/CompPhobosToolArm.cs', 'tool.TryDropAll(Vehicle.PositionHeld, previousMap',
                          'the tool and the rack are put down where she stood'),
    'CompPhobosWorkStore': ('src/PhobosFramework.Vehicles/Systems/CompPhobosWorkStore.cs', 'held.TryDropAll(Vehicle.Position, previousMap',
                            'what is laid out beside her is left where it stood'),
    'CompPhobosBulkHold': ('src/PhobosFramework.Vehicles/Tanks/CompPhobosBulkHold.cs', 'BulkPour.Spill(this, Vehicle.Position, previousMap)',
                           'the goods spill where she stood, and what cannot lie there is named as lost'),
    'CompPhobosVehicleCabin': ('src/PhobosFramework.Vehicles/Cabins/CompPhobosVehicleCabin.cs', 'VehicleCabins.Evacuate(this, previousMap, parent.Position);',
                               'everyone and everything in the cabin is set ashore, open or closed'),
    'CompPhobosHullRooms': ('src/PhobosFramework.Vehicles/Hulls/HullRooms.cs', 'HullRooms.HostGone(this, previousMap, parent.Position);',
                            'every room of hers, open or closed, is set ashore'),
    'CompPhobosLitter': ('src/PhobosFramework.Vehicles/Litter/CompPhobosLitter.cs', 'if (!Flying) SetDown(map, Vehicle.Position',
                         'the patients are set down as she leaves a map; only one destroyed in flight takes them with her'),
    'CompPhobosFlight': ('src/PhobosFramework.Vehicles/Flight/FlightPatches.cs', 'CompPhobosFlight.OnDestroying(__instance);',
                         'whoever is on her ropes or hoist falls before she is gone: the prefix on her Destroy lets them go'),
    'CompPhobosHatch': ('src/PhobosFramework.Vehicles/Bridges/Hatch.cs', 'public ThingOwner GetDirectlyHeldThings() => proxy ??= new HatchProxy(this);',
                        'it holds nothing itself: each thing put in goes straight across to the room behind, which its host sets ashore'),
}


def block(text, start):
    """The text from the brace at ``start`` to the brace that closes it."""
    depth, at = 0, start
    while at < len(text):
        if text[at] == '{':
            depth += 1
        elif text[at] == '}':
            depth -= 1
            if depth == 0:
                break
        at += 1
    return text[start:at + 1]


def bodies(text, method=METHOD):
    """Each PostDestroy or PostDeSpawn override in this source, as (name, body), by matching its braces."""
    found = []
    for match in method.finditer(text):
        start = text.find('{', match.end())
        if start >= 0:
            found.append((match.group(1), block(text, start)))
    return found


def sources(root):
    return {path.relative_to(root).as_posix(): path.read_text(encoding='utf-8-sig')
            for folder in FOLDERS for path in sorted((root / 'src' / folder).rglob('*.cs')) if '/obj/' not in path.as_posix()}


def holders(texts):
    """Each comp that holds things, with the bodies of its ending methods across every file of it (a partial class has several)."""
    listed, ends = {}, {}
    for text in texts.values():
        for match in CLASS.finditer(text):
            name = match.group(1)
            listed[name] = listed.get(name, '') + ' ' + match.group(2)
            ends.setdefault(name, []).extend(body for _, body in bodies(block(text, match.end() - 1), ENDING))
    return {name: ends[name] for name, after in listed.items() if HOLDS.search(after) or name in HOLDS_AS_NUMBERS}


def holder_faults(texts, sets_down):
    wrong = []
    found = holders(texts)
    for name, ends in sorted(found.items()):
        if name not in sets_down and not any(ASK in body for body in ends):
            wrong.append(f'{name} holds things, and no ending method of it asks {ASK[:-1]}: say what becomes of them when her vehicle is '
                         'taken apart, or list the code that sets them down in SETS_DOWN')
    for name, (file, code, _) in sorted(sets_down.items()):
        if name not in found:
            wrong.append(f'{name} is listed in SETS_DOWN, and is no longer a comp that holds things')
        elif code not in texts.get(file, ''):
            wrong.append(f'{name} is listed in SETS_DOWN by code that {file} no longer has: {code}')
    return wrong


def faults(root):
    wrong = []
    for folder in FOLDERS:
        for path in sorted((root / 'src' / folder).rglob('*.cs')):
            name = path.relative_to(root).as_posix()
            if name in BUILDINGS or '/obj/' in name:
                continue
            for method, body in bodies(path.read_text(encoding='utf-8-sig'), ENDING):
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

    def test_every_holder_says_what_becomes_of_its_load(self):
        texts = sources(ROOT)
        self.assertEqual([], holder_faults(texts, SETS_DOWN))
        # The comps the follow-up fixed are found, so the check reads the right place.
        for name in ('CompPhobosTank', 'CompPhobosDispensers', 'CompPhobosGunLoading', 'CompPhobosStores', 'CompPhobosSling', 'CompPhobosHitch'):
            self.assertIn(name, holders(texts))

    def test_the_holder_check_finds_one_with_no_handling(self):
        silent = {'src/Kettles/CompKettle.cs': 'public sealed partial class CompKettle : VehicleComp\n{\n    int boiled;\n}\n',
                  'src/Kettles/CompKettle.Held.cs': 'public sealed partial class CompKettle : IThingHolder\n{\n    ThingOwner<Thing> held;\n}\n'}
        self.assertEqual(1, len(holder_faults(silent, {})))
        # One that destroys in every mode is found too: it never asks.
        burns = dict(silent)
        burns['src/Kettles/CompKettle.cs'] = ('public sealed partial class CompKettle : VehicleComp\n{\n    public override void PostDestroy(DestroyMode mode, Map '
                                             'previousMap)\n    {\n        held.ClearAndDestroyContents();\n    }\n}\n')
        self.assertEqual(1, len(holder_faults(burns, {})))
        asks = {name: text.replace('held.ClearAndDestroyContents();', 'if (VehicleAccess.ModeOf(Vehicle, mode) == DestroyMode.Deconstruct) held.TryDropAll();')
                for name, text in burns.items()}
        self.assertEqual([], holder_faults(asks, {}))
        # A line in the table must name code that is there, and a comp that still holds things.
        self.assertEqual(1, len(holder_faults(silent, {'CompKettle': ('src/Kettles/CompKettle.cs', 'held.TryDropAll(', 'x')})))
        self.assertEqual([], holder_faults(silent, {'CompKettle': ('src/Kettles/CompKettle.cs', 'int boiled;', 'x')}))
        self.assertEqual(1, len(holder_faults(asks, {'CompTeapot': ('src/Kettles/CompKettle.cs', 'int boiled;', 'x')})))


if __name__ == '__main__':
    unittest.main()
