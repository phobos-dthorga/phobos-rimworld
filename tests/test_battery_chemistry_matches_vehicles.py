"""The storage battery chemistries carry the vehicles' house battery figures.

D'thorga Framework 0.389.0 gave buildings a standby battery (Phobos.Framework.Power.CompPhobosStandbyBattery; first the radio's stations,
docs/development/radio-hf-upgrades.md). The owner asked for it "as lifelike as our vehicle sim code is", so it uses the vehicles' house
battery model. The vehicles' battery is XML for their system engine (Systems_HouseBattery.xml, Systems_HouseBatteryLithium.xml), the
stations' is a chemistry Def (Common/Defs/PhobosBatteries.xml) read by the game-free StorageBatteryRule. This test holds the two to the
same figures, so a change to one that leaves the other behind fails the gate.

Not compared: the vehicles' charging from the alternator and shore power, which a building does not have; the frost threshold and crack
rate, which the vehicles express as a stage and a part's damage (checked against their comment-stated figures below).
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SYSTEMS = ROOT / 'mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems'
CHEMISTRIES = ROOT / 'mods/PhobosFramework/Common/Defs/PhobosBatteries.xml'


def points(element):
    """A curve's (x, y) points, as floats."""
    out = []
    for li in element.findall('points/li') if element.find('points') is not None else element.findall('curve/points/li'):
        x, y = (float(v) for v in re.findall(r'-?[\d.]+', li.text))
        out.append((x, y))
    return out


def chemistry(def_name):
    for d in ET.parse(CHEMISTRIES).getroot():
        if d.findtext('defName') == def_name:
            return d
    raise AssertionError(f'{def_name} is not in {CHEMISTRIES.name}')


def system(file_name):
    return ET.parse(SYSTEMS / file_name).getroot()[0]


def flow(system_def, name):
    for li in system_def.findall('flows/li'):
        if li.findtext('name') == name:
            return li
    raise AssertionError(f'flow {name} is missing')


def quantity_curve(element, quantity):
    """The curve of the input reading a quantity, within a flow or a derived quantity."""
    for li in element.iter('li'):
        if li.findtext('quantity') == quantity and li.find('curve') is not None:
            return points(li)
    raise AssertionError(f'no curve on {quantity}')


class LeadAcidMatchesTests(unittest.TestCase):
    def setUp(self):
        self.vehicle = system('Systems_HouseBattery.xml')
        self.station = chemistry('PhobosFramework_BatteryLeadAcid')

    def test_size_and_cut_off(self):
        self.assertEqual(float(self.vehicle.findtext('parameters/houseAmpHours')), float(self.station.findtext('ampHours')))
        self.assertEqual(float(self.vehicle.findtext('parameters/houseCutoff')), float(self.station.findtext('cutoff')))

    def test_low_warning(self):
        charge = next(q for q in self.vehicle.findall('quantities/li') if q.findtext('name') == 'houseCharge')
        self.assertEqual(float(charge.findtext('stages/li/to')), float(self.station.findtext('lowWarning')))

    def test_self_discharge(self):
        self.assertEqual(float(flow(self.vehicle, 'houseSelfDischarge').findtext('factor')),
                         float(self.station.findtext('selfDischargePerHour')))

    def test_charge_taper(self):
        taper = quantity_curve(flow(self.vehicle, 'houseShoreCharging'), 'houseCharge')
        self.assertEqual(taper[-2], (float(self.station.findtext('taperFrom')), 1.0))

    def test_frost(self):
        frost = next(q for q in self.vehicle.findall('quantities/li') if q.findtext('name') == 'houseFrost')
        ambient = next(li for li in frost.findall('derivedFrom/li') if li.get('Class', '').endswith(('Input_Ambient', 'Input_BatteryTemperature')))
        self.assertEqual(points(ambient), points(self.station.find('frostByCelsius')))
        self.assertEqual(quantity_curve(frost, 'houseCharge'), points(self.station.find('frostByCharge')))
        self.assertEqual(float(frost.findtext('stages/li/from')), float(self.station.findtext('frostThreshold')))

    def test_wear(self):
        cycle = flow(self.vehicle, 'houseCycleWear')
        self.assertEqual(float(cycle.findtext('factor')), float(self.station.findtext('cycleWearPerCapacity')))
        self.assertEqual(quantity_curve(cycle, 'houseCharge'), points(self.station.find('depthMultiplier')))
        sulfation = flow(self.vehicle, 'houseSulfation')
        self.assertEqual(float(sulfation.findtext('factor')), float(self.station.findtext('sulfationPerHour')))
        self.assertEqual(quantity_curve(sulfation, 'houseCharge'), points(self.station.find('sulfationByCharge')))


class LithiumMatchesTests(unittest.TestCase):
    def setUp(self):
        self.vehicle = system('Systems_HouseBatteryLithium.xml')
        self.station = chemistry('PhobosFramework_BatteryLithium')

    def test_size_cut_off_and_self_discharge(self):
        self.assertEqual(float(self.vehicle.findtext('parameters/houseAmpHours')), float(self.station.findtext('ampHours')))
        self.assertEqual(float(self.vehicle.findtext('parameters/houseCutoff')), float(self.station.findtext('cutoff')))
        self.assertEqual(float(flow(self.vehicle, 'houseSelfDischarge').findtext('factor')),
                         float(self.station.findtext('selfDischargePerHour')))

    def test_charge_taper_and_cold(self):
        shore = flow(self.vehicle, 'houseShoreCharging')
        self.assertEqual(quantity_curve(shore, 'houseCharge')[-2], (float(self.station.findtext('taperFrom')), 1.0))
        ambient = next(li for li in shore.iter('li') if li.get('Class', '').endswith(('Input_Ambient', 'Input_BatteryTemperature')))
        self.assertEqual(points(ambient), [(float(self.station.findtext('chargeStopCelsius')), 0.0),
                                           (float(self.station.findtext('chargeFullCelsius')), 1.0)])

    def test_never_freezes_or_wears(self):
        self.assertNotIn('houseFrost', [q.findtext('name') for q in self.vehicle.findall('quantities/li')])
        self.assertIsNone(self.station.find('freezes'))
        self.assertIsNone(self.station.find('wears'))


if __name__ == '__main__':
    unittest.main()
