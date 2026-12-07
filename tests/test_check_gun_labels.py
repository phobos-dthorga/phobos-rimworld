"""Offline checks for scripts/check-gun-labels.py: a gun button that names its calibre passes, one that does not is caught.

Every mod below is synthetic; nothing reads or writes the RimWorld installation.
"""
import importlib.util
import os
import tempfile
import unittest
from pathlib import Path

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
spec = importlib.util.spec_from_file_location('check_gun_labels', os.path.join(ROOT, 'scripts/check-gun-labels.py'))
guns = importlib.util.module_from_spec(spec)
spec.loader.exec_module(guns)


def turret(name, label):
    return f'<Vehicles.VehicleTurretDef><defName>{name}</defName><label>{label}</label></Vehicles.VehicleTurretDef>'


def upgrade(name, gizmo=None):
    g = f'<gizmoLabel>{gizmo}</gizmoLabel>' if gizmo is not None else ''
    return (f'<Vehicles.UpgradeTreeDef><defName>T</defName><nodes><li><upgrades><li Class="Vehicles.TurretUpgrade"><turrets>'
            f'<li><key>K</key><def>{name}</def>{g}</li></turrets></li></upgrades></li></nodes></Vehicles.UpgradeTreeDef>')


class GunLabelTests(unittest.TestCase):
    def check(self, *defs):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp) / 'mods' / 'Test' / 'Defs'
            folder.mkdir(parents=True)
            (folder / 'Guns.xml').write_text('<Defs>' + ''.join(defs) + '</Defs>', encoding='utf-8')
            return guns.problems(Path(tmp))

    def test_calibres_players_read_pass(self):
        for label in ('Ramp gun, 7.62 mm', 'Ramp gun, .50', 'Port minigun (7.62x51mm NATO)', 'Side gun, 30 mm', 'Launcher, 40mm'):
            with self.subTest(label=label):
                self.assertEqual(self.check(turret('PhobosGun', 'gun'), upgrade('PhobosGun', label)), [])

    def test_button_without_calibre_is_caught(self):
        found = self.check(turret('PhobosGun', 'ramp gun'), upgrade('PhobosGun', 'Ramp gun'))
        self.assertEqual(len(found), 1)
        self.assertIn('"Ramp gun"', found[0])

    def test_turret_label_is_read_when_no_gizmo_label(self):
        self.assertEqual(self.check(turret('PhobosGun', 'belly minigun, 7.62 mm'), upgrade('PhobosGun')), [])
        self.assertEqual(len(self.check(turret('PhobosGun', 'belly minigun'), upgrade('PhobosGun'))), 1)

    def test_unplaced_turret_label_is_checked(self):
        self.assertEqual(len(self.check(turret('PhobosGun', 'side gun'))), 1)

    def test_another_authors_turret_is_left_alone(self):
        self.assertEqual(self.check(upgrade('OtherAuthorGun', 'Gun')), [])

    def test_ignored_turret_passes(self):
        name = next(iter(guns.IGNORED))
        self.assertEqual(self.check(turret(name, 'smoke discharger'), upgrade(name, 'Smoke dischargers')), [])


if __name__ == '__main__':
    unittest.main()
