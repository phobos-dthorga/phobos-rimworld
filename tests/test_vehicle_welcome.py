"""Every other author's vehicle we give systems to gets the rest of our welcome too, or says why not.

The owner, 22 Dec 2026, of a mod we had taken in five days before: an aircraft "sitting somewhere within our pre-existing mods that has not had
the full welcome". The C-130 and C-295 had their systems and parts bills, but no raid list and no place in the sky traffic, and
nothing noticed: scripts/vehicle-bindings.py checks what a vehicle carries, not the lists beside it. This reads the loadouts in
mods/PhobosVehicles/Mods/*/Defs, which name each vehicle, and asks that each is

- in a VehicleRaid list (mods/PhobosVehicles/Mods/VehicleRaidTied), for a land vehicle or an aircraft;
- and, for an aircraft, in the radio's sky traffic, in the cruise speed table, and built from a parts bill.

A vehicle left out on purpose is named below with the reason. It reads only our own files, so it holds with none of the mods installed.
Vehicles with no loadout of their own (Vanilla Vehicles Expanded's cars, which take the general one) are not seen here.

For a next game: the idea (each thing welcomed in one list is in the others) is game-free; the lists and their readers are RimWorld's.
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MODS = ROOT / 'mods'
LOADOUTS = MODS / 'PhobosVehicles' / 'Mods'
CRUISE = MODS / 'PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/AircraftCruise.xml'
SKY = MODS / 'PhobosRadioFramework/Common/Defs/Radio/SkyTraffic.xml'

# {the list: {a vehicle's defName, or its start with a *: why it is left out}}
LEFT_OUT = {
    'raid': {
        'VVE_Trawler': 'a boat: VehicleRaid leaves sea vehicles out',
        'VVE_Dinghy': 'a boat: VehicleRaid leaves sea vehicles out',
        'TOTR_*': 'needs rails',
    },
    'sky': {},
    'cruise': {'VVE_*': 'no real aircraft: the cruise table\'s own rule for the unlisted gives its speed'},
    'bill': {
        'VVE_*': 'its author already builds it from engine blocks and car parts',
        'RAH_*': 'its author already builds it from RimThunder\'s engines, tanks and transmissions',
    },
}


def left_out(kind, name):
    return any(name == key or (key.endswith('*') and name.startswith(key[:-1])) for key in LEFT_OUT[kind])


def vehicles():
    """{defName: whether it flies} for every vehicle a loadout of ours names, but our own."""
    found = {}
    for path in sorted(LOADOUTS.glob('*/Defs/**/*.xml')):
        for element in ET.parse(path).getroot():
            if not element.tag.endswith('PhobosVehicleLoadoutDef'):
                continue
            for li in element.findall('selector/vehicleDefs/li'):
                name = (li.text or '').strip()
                if name and not name.startswith('Phobos'):
                    found[name] = element.get('ParentName') == 'PhobosVehicleLoadoutAircraft'
    return found


def texts(paths, tag):
    return {(e.text or '').strip() for path in paths for e in ET.parse(path).getroot().iter(tag)}


class VehicleWelcomeTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.vehicles = vehicles()
        bills = set()
        for path in (MODS / 'PhobosPatches' / 'Mods').glob('*/Defs/*.xml'):
            bills |= {name for name in texts([path], 'target') if name.endswith('_Blueprint')}
            for element in ET.parse(path).getroot().iter('targets'):
                bills |= {(li.text or '').strip() for li in element.findall('li')}
        cls.lists = {
            'raid': {re.sub('_PawnKind$', '', name) for name in
                     texts((LOADOUTS / 'VehicleRaidTied').glob('*/NaturalRaidPresets/*.xml'), 'vehicleKindDefName')},
            'sky': {(li.text or '').strip() for e in ET.parse(SKY).getroot().iter('vehicles') for li in e.findall('li')},
            'cruise': texts([CRUISE], 'vehicle'),
            'bill': {re.sub('_Blueprint$', '', name) for name in bills},
        }

    def check(self, kind, fliers_only, fix):
        missing = [name for name, flies in sorted(self.vehicles.items())
                   if (flies or not fliers_only) and name not in self.lists[kind] and not left_out(kind, name)]
        self.assertEqual([], missing, fix + ', or give the reason in LEFT_OUT')

    def test_vehicles_were_found(self):
        self.assertGreater(sum(self.vehicles.values()), 15)
        for kind, names in self.lists.items():
            self.assertTrue(names, kind)

    def test_raids(self):
        self.check('raid', False, 'add the vehicle to its mod\'s list in Mods/VehicleRaidTied')

    def test_sky_traffic(self):
        self.check('sky', True, 'add the aircraft to a sort of flight in ' + SKY.name)

    def test_cruise(self):
        self.check('cruise', True, 'add the aircraft\'s real cruising speed to ' + CRUISE.name)

    def test_parts_bill(self):
        self.check('bill', True, 'give the aircraft a parts bill and a shell cost in D\'thorga Patches')

    def test_helicopter_weights(self):
        """A helicopter's hover is judged against its real weights (Framework 0.995.0): a loadout of ours for a real one gives them all."""
        wanted = ('emptyKilograms', 'fuelKilogramsFull', 'maxTakeoffKilograms', 'transmissionLimit', 'hoverPowerAtMaxGross')
        paths = sorted(LOADOUTS.glob('*/Defs/**/*.xml')) + sorted((MODS / 'PhobosVehicles/Defs').glob('Drivetrains_*.xml'))
        roots = [ET.parse(path).getroot() for path in paths]
        masses = {e.findtext('defName'): e.find('mass') for root in roots for e in root if e.tag.endswith('PhobosVehicleDrivetrainDef')}
        found, missing = 0, []
        for loadout in (e for root in roots for e in root if e.tag.endswith('PhobosVehicleLoadoutDef')):
            name = loadout.findtext('defName') or ''
            if loadout.findtext('flightProfile') not in ('PhobosFlightProfile_Helicopter', 'PhobosFlightProfile_StockRotorcraft') or '_VVE_' in name:
                continue
            found += 1
            given = [loadout.find('drivetrain/set'), masses.get(loadout.findtext('drivetrain/def'))]
            missing += [f'{name}: {tag}' for tag in wanted if not any(g is not None and g.findtext(tag) for g in given)]
        self.assertGreater(found, 10)
        self.assertEqual([], missing, 'give the helicopter its published weights and its own hover figure, as docs/development/vehicle-real-figures-design.md does')


if __name__ == '__main__':
    unittest.main()
