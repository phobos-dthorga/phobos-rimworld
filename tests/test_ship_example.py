"""The ship example mod (examples/DthorgaShipExample) is whole, has no code, and the guide (docs/modding/ships-in-a-dock.md) shows its files word for word
and tells of every field a dock, a frame and a ship built in one have, so the page cannot fall behind the contract unseen (YD32 to YD34 of
docs/development/strategic-submarine-yard.md). What the game's own start-up check would say of the Defs we ship is asked of their XML here too.
"""

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_mail_example import MARK, inside, lines

ROOT = Path(__file__).resolve().parents[1]
EXAMPLE = ROOT / 'examples' / 'DthorgaShipExample'
GUIDE = (ROOT / 'docs' / 'modding' / 'ships-in-a-dock.md').read_text(encoding='utf-8')
PREFIX = 'DthorgaShipExample'
DEFS = {path.name: ET.parse(path).getroot() for path in sorted((EXAMPLE / 'Defs').glob('*.xml'))}
SUBMARINES = ROOT / 'mods' / 'PhobosSubmarines' / 'Common' / 'Defs' / 'Phobos' / 'Submarines'
# The classes a modder writes, with the file each is in and what in that class is not the contract's.
CLASSES = (
    ('PhobosDryDockExtension', 'src/PhobosFramework.Vehicles/Harbour/DryDock.cs', None),
    ('PhobosDockBuiltExtension', 'src/PhobosFramework.Vehicles/Harbour/DockContract.cs', None),
    ('PhobosStagedBuildExtension', 'src/PhobosFramework/Buildings/StagedBuild.cs', None),
    ('PhobosMapStage', 'src/PhobosFramework/Buildings/StagedBuild.cs', None),
    ('SiteStage', 'src/PhobosFramework/WorldMap/CaravanHands.cs', None),
    ('PhobosNoticedWorkExtension', 'src/PhobosFramework.World/Buildings/NoticedWorks.cs', None),
    # What comes after this line is a submarine's upkeep, which the guide only points at.
    ('CompProperties_PhobosHullYard', 'src/PhobosFramework.Vehicles/Hulls/HullYard.cs', '// ---- Keeping her'),
)


def fields(name, path, until):
    """The public fields of a class: what its XML may hold. One line may declare several."""
    code = (ROOT / path).read_text(encoding='utf-8')
    body = re.search(r'public class ' + name + r'\b[^{]*\{(.*?)^\}', code, re.S | re.M).group(1)
    if until:
        body = body.split(until)[0]
    found = set()
    for declared in re.findall(r'^    (?:\[\w+\] )?public (?!override|class|static|const)[\w<>?.]+ (\w[^(){}>\n]*?(?:new\(\))?);', body, re.M):
        found |= {part.split('=')[0].strip() for part in declared.split(',')}
    return found


def size(node):
    return re.sub(r'\s', '', node.findtext('size'))


def extension(node, name):
    return node.find(f"modExtensions/li[@Class='{name}']")


class TheGuide(unittest.TestCase):
    def test_every_example_marked_is_in_its_file_word_for_word(self):
        shown = MARK.findall(GUIDE)
        self.assertEqual({Path(name).name for name, _ in shown}, set(DEFS))
        for name, text in shown:
            whole = lines((ROOT / name).read_text(encoding='utf-8'))
            for part in re.split(r'^\s*\.\.\.\s*$', text, flags=re.M):
                self.assertTrue(inside(lines(part), whole), f'{name} no longer has:\n{part}')

    def test_every_field_is_told_of(self):
        least = {'PhobosDryDockExtension': 9, 'PhobosStagedBuildExtension': 7, 'SiteStage': 6, 'CompProperties_PhobosHullYard': 6}
        for name, path, until in CLASSES:
            found = fields(name, path, until)
            self.assertGreaterEqual(len(found), least.get(name, 2), name)
            self.assertEqual({field for field in found if f'`{field}`' not in GUIDE}, set(), name)

    def test_every_button_it_quotes_is_there(self):
        code = ''.join((ROOT / path).read_text(encoding='utf-8') for path in {path for _, path, _ in CLASSES})
        for label in re.findall(r'\*\*(DEV:[^*]+)\*\*', GUIDE):
            self.assertIn('"' + ' '.join(label.split()), code)

    def test_it_is_listed_with_the_guides(self):
        self.assertIn('ships-in-a-dock.md', (ROOT / 'docs' / 'modding' / 'README.md').read_text(encoding='utf-8'))
        self.assertIn('docs/modding/ships-in-a-dock.md', (ROOT / 'config' / 'reference-site.json').read_text(encoding='utf-8'))


class TheMod(unittest.TestCase):
    def test_it_has_no_code(self):
        """Its point: a ship built in a dock needs no code."""
        for path in EXAMPLE.rglob('*'):
            self.assertNotIn(path.suffix, ('.cs', '.csproj', '.dll'), path.relative_to(ROOT).as_posix())

    def test_every_name_is_its_own(self):
        for root in DEFS.values():
            for each in root.iter('defName'):
                self.assertTrue(each.text.startswith(PREFIX + '_'), each.text)


class TheContract(unittest.TestCase):
    """The example's ship and ours: named by the ship, one size, off the build menu, and with the stages counted rightly where they are written."""

    def check(self, ship, frame, blueprint):
        built = extension(ship, 'Phobos.VehicleSystems.PhobosDockBuiltExtension')
        self.assertEqual(built.findtext('frame'), frame.findtext('defName'))
        self.assertEqual(size(ship), size(frame))
        self.assertEqual(frame.get('ParentName'), 'PhobosStagedFrameBase')
        self.assertIsNone(frame.find('designationCategory'))
        self.assertEqual(blueprint.findtext('thingToSpawn'), ship.findtext('defName'))
        self.assertEqual(blueprint.find('designationCategory').get('Inherit'), 'False')
        self.assertIsNone(blueprint.findtext('designationCategory') or None)
        stages = extension(frame, 'Phobos.Framework.Buildings.PhobosStagedBuildExtension')
        last = ship.find("comps/li[@Class='Phobos.VehicleSystems.CompProperties_PhobosHullYard']")
        self.assertIn(stages.findtext('becomes'), (None, ship.findtext('defName')))
        self.assertIn(stages.findtext('stagesAfter'), (None, str(len(last.findall('stages/li')))))
        self.assertIn(last.findtext('stagesBefore'), (None, str(len(stages.findall('stages/li')))))
        for stage in stages.findall('stages/li') + last.findall('stages/li'):
            self.assertTrue(len(stage.find('cost')), stage.findtext('label'))

    def test_the_example_barge(self):
        self.check(DEFS['Barge.xml'].find('Vehicles.VehicleDef'), DEFS['BargeFrame.xml'].find('ThingDef'), DEFS['Barge.xml'].find('Vehicles.VehicleBuildDef'))

    def test_the_strategic_submarine(self):
        her = ET.parse(SUBMARINES / 'Her.xml').getroot()
        frames = ET.parse(SUBMARINES / 'HerStages.xml').getroot()
        ship = next(each for each in her.iter('Vehicles.VehicleDef') if extension(each, 'Phobos.VehicleSystems.PhobosDockBuiltExtension') is not None)
        frame = next(each for each in frames.iter('ThingDef') if each.findtext('defName') == extension(ship, 'Phobos.VehicleSystems.PhobosDockBuiltExtension').findtext('frame'))
        blueprint = next(each for each in her.iter('Vehicles.VehicleBuildDef') if each.findtext('thingToSpawn') == ship.findtext('defName'))
        self.check(ship, frame, blueprint)

    def test_the_example_dock_takes_the_barge_and_not_the_submarine(self):
        dock = extension(DEFS['SmallDock.xml'].find('ThingDef'), 'Phobos.VehicleSystems.PhobosDryDockExtension')
        beam, length = map(int, size(DEFS['Barge.xml'].find('Vehicles.VehicleDef')).strip('()').split(','))
        wide, deep = map(int, size(DEFS['SmallDock.xml'].find('ThingDef')).strip('()').split(','))
        self.assertLessEqual(beam, int(dock.findtext('largestBeam')))
        self.assertLessEqual(length, int(dock.findtext('largestLength')))
        self.assertLessEqual(int(dock.findtext('largestBeam')), wide)
        self.assertLessEqual(int(dock.findtext('largestLength')), int(dock.findtext('basinLength')) - deep)


if __name__ == '__main__':
    unittest.main()
