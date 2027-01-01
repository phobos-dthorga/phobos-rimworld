"""The saved keys that config/works.json and the yard's save checks read (the strategic submarine's yard, YD30:
docs/development/strategic-submarine-yard.md).

A staged build saves how far it is under a prefix and an ending: the prefix is its owner's (a frame, a hull's last stages, her overhaul, a power
station, a radar site), the ending the shared work's (StagedWork, SiteBuild). This reads the C# as text, joins the two, and holds the file to them, so a
renamed key fails here instead of making the report read nothing. Saves hold these keys: none may ever be renamed.
"""
import json
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / 'src'
WORKS = json.loads((ROOT / 'config' / 'works.json').read_text(encoding='utf-8'))
CHECKS = {c['id']: c for c in json.loads((ROOT / 'config' / 'checks.json').read_text(encoding='utf-8'))['checks']}
STAGED, SITE = SRC / 'PhobosFramework' / 'Buildings' / 'StagedWork.cs', SRC / 'PhobosFramework.World' / 'WorldMap' / 'SiteBuild.cs'
YARD = SRC / 'PhobosFramework.Vehicles' / 'Hulls'
# A work beside a pit saves under PhobosPit and its own Key.
PIT_WORKS = SRC / 'PhobosIndustry' / 'Pits' / 'PitWork.cs'
# The work each entry reads: where its owner names the prefix, how, which shared work gives the endings, and what stands before the name, if anything.
OWNERS = {
    'blocks': (SRC / 'PhobosFramework' / 'Buildings' / 'StagedBuild.cs', r'work\.Expose\("(\w+)"\)', STAGED),
    'machinery': (YARD / 'HullYard.cs', r'work\.Expose\("(\w+)"\)', STAGED),
    'overhaul': (YARD / 'HullYard.Upkeep.cs', r'overhaul\.Expose\("(\w+)"\)', STAGED),
    'power': (SRC / 'PhobosRadio' / 'PowerLines' / 'PowerStation.cs', r'new SiteBuild\([^,]+, "(\w+)"\)', SITE),
    'radar': (SRC / 'PhobosRadio' / 'Services' / 'OverHorizon' / 'RadarSite.cs', r'new SiteBuild\([^,]+, "(\w+)"\)', SITE),
    'pit': (SRC / 'PhobosIndustry' / 'Pits' / 'WorldObject_PhobosPit.cs', r'new SiteBuild\([^,]+, "(\w+)"\)', SITE),
    'hall': (SRC / 'PhobosIndustry' / 'OwnHalls' / 'WorldObject_PhobosHall.cs', r'new SiteBuild\([^,]+, "(\w+)"\)', SITE),
    'great-works': (SRC / 'PhobosIndustry' / 'OwnHalls' / 'WorldObject_PhobosHall.cs', r'new SiteBuild\([^,]+, "(\w+)"\)', SITE),
    'town-hall': (SRC / 'PhobosIndustry' / 'OwnHalls' / 'WorldObject_PhobosHall.cs', r'new SiteBuild\([^,]+, "(\w+)"\)', SITE),
    'pit-press': (PIT_WORKS, r'(?s)class PitPress :.*?Key => "(\w+)"', SITE, 'PhobosPit'),
    'pit-power': (PIT_WORKS, r'(?s)class PitPower :.*?Key => "(\w+)"', SITE, 'PhobosPit'),
    'pit-gas': (PIT_WORKS, r'(?s)class PitGas :.*?Key => "(\w+)"', SITE, 'PhobosPit'),
    'pit-dredger': (PIT_WORKS, r'(?s)class PitDredger :.*?Key => "(\w+)"', SITE, 'PhobosPit'),
    'pit-teeth': (SRC / 'PhobosIndustry' / 'Pits' / 'WorldObject_PhobosPit.Dredger.cs', r'new SiteBuild\([^,]+, "(\w+)"\)', SITE),
}
SAVED = ('done', 'share', 'brought', 'paid')
# A key the owner saves by itself, where a shared one is not what counts: a town's people build a hall there, and their work is kept apart.
BY_ITSELF = {('town-hall', 'share'): SRC / 'PhobosIndustry' / 'OwnHalls' / 'WorldObject_PhobosHall.Town.cs'}
ENDING = re.compile(r'Scribe_\w+\.Look\(ref (\w+), saveAs \+ "(\w+)"')
FLAG = re.compile(r'Scribe_Values\.Look\(ref \w+, "(\w+)"')


class WorksSaveKeys(unittest.TestCase):
    def test_every_work_reads_the_keys_its_owner_saves(self):
        self.assertEqual(set(OWNERS), {w['id'] for w in WORKS['works']}, 'a work in config/works.json needs a row in OWNERS')
        for work in WORKS['works']:
            owner, prefix, shared, *before = OWNERS[work['id']]
            found = re.findall(prefix, owner.read_text(encoding='utf-8'))
            self.assertEqual(1, len(found), f'{owner.name} no longer names its prefix as this test reads it')
            endings = {field: ''.join(before) + found[0] + ending for field, ending in ENDING.findall(shared.read_text(encoding='utf-8'))}
            endings['share'] = endings.get('share') or endings.get('worked')
            for key in SAVED:
                if apart := BY_ITSELF.get((work['id'], key)):
                    self.assertIn(work['save'][key], FLAG.findall(apart.read_text(encoding='utf-8')), f"{work['id']}: {key}")
                    continue
                self.assertEqual(endings.get(key), work['save'].get(key), f"{work['id']}: {key}")

    def test_the_flags_a_hull_is_chosen_by_are_saved(self):
        files = [*YARD.glob('HullYard*.cs'), *(SRC / 'PhobosIndustry' / 'Pits').glob('WorldObject_PhobosPit*.cs')]
        saved = {key for file in files for key in FLAG.findall(file.read_text(encoding='utf-8'))}
        flags = {w['save']['when'] for w in WORKS['works'] if w['save'].get('when')}
        flags |= {path for check in ('hull-unbuilt-on-dock-water', 'hull-built-and-overhauled') for path in CHECKS[check]['read'].values()}
        self.assertEqual(set(), flags - saved)

    def test_the_wear_is_read_where_systems_keep_it(self):
        text = '\n'.join(p.read_text(encoding='utf-8') for p in (SRC / 'PhobosFramework.Vehicles').rglob('CompPhobosVehicleSystems*.cs'))
        for wear in WORKS['wear']:
            self.assertIn(f'"{wear["values"]}"', text)

    def test_the_checks_name_the_docks_own_water_and_gate(self):
        dock = ET.parse(ROOT / 'mods' / 'PhobosVehicles' / 'Defs' / 'Phobos' / 'Vehicles' / 'Harbour' / 'DryDock.xml').getroot()
        water = {e.text for e in dock.iter('waterTerrain')}
        gates = {e.findtext('defName') for e in dock.iter('ThingDef') if e.find('.//waterTerrain') is not None}
        counts = [c for check in CHECKS.values() for c in (check.get('counts') or {}).values()]
        self.assertEqual(water, {c['terrain'] for c in counts if 'terrain' in c})
        self.assertEqual(gates, {c['def'] for c in counts if 'def' in c})


if __name__ == '__main__':
    unittest.main()
