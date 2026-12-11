"""The satellite kit example mod (examples/DthorgaSatelliteExample) is whole, needs no radio, and the guide's examples are its files
(docs/modding/satellite-kit.md).

The guide marks each example with the file it is from, and every one must stand in that file word for word, so the guide cannot go out of date
unseen. The gate builds the example's code; this looks at what only the game would find at load: names, classes, the Defs that name each other,
and texts.
"""

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_mail_example import MARK, inside, lines

ROOT = Path(__file__).resolve().parents[1]
EXAMPLE = ROOT / 'examples' / 'DthorgaSatelliteExample'
GUIDE = ROOT / 'docs' / 'modding' / 'satellite-kit.md'
PREFIX = 'DthorgaSatelliteExample'
DEFS = {path.name: ET.parse(path).getroot() for path in sorted((EXAMPLE / 'Defs').glob('*.xml'))}
SOURCE = {path.name: path.read_text(encoding='utf-8') for path in sorted((EXAMPLE / 'Source').glob('*.cs'))}
KEYED = {each.tag: each.text or '' for path in (EXAMPLE / 'Languages' / 'English' / 'Keyed').glob('*.xml') for each in ET.parse(path).getroot()}
CODE = '\n'.join(SOURCE.values())
KIND_TAG = 'Phobos.Framework.Space.PhobosSpaceKindDef'


def defs(tag):
    return [each for root in DEFS.values() for each in root if each.tag == tag]


def named(tag, name):
    found = [each for each in defs(tag) if each.findtext('defName') == name]
    return found[0] if len(found) == 1 else None


def classes_deriving(base):
    """The example's classes that derive from base, by their full names."""
    space = re.search(r'^namespace (\S+);', CODE, re.M).group(1)
    return {space + '.' + name for name in re.findall(r'\bclass (\w+) : ' + base + r'\b', CODE)}


class TheGuide(unittest.TestCase):
    def setUp(self):
        self.shown = MARK.findall(GUIDE.read_text(encoding='utf-8'))

    def test_every_example_marked_is_in_its_file_word_for_word(self):
        self.assertGreaterEqual(len(self.shown), 7)
        for name, text in self.shown:
            whole = lines((ROOT / name).read_text(encoding='utf-8'))
            for part in re.split(r'^\s*\.\.\.\s*$', text, flags=re.M):
                self.assertTrue(inside(lines(part), whole), f'{name} no longer has:\n{part}')

    def test_every_def_and_class_file_is_shown(self):
        self.assertLessEqual(set(DEFS) | set(SOURCE), {Path(name).name for name, _ in self.shown})

    def test_it_is_listed_with_the_guides(self):
        self.assertIn('satellite-kit.md', (ROOT / 'docs' / 'modding' / 'README.md').read_text(encoding='utf-8'))
        self.assertIn('docs/modding/satellite-kit.md', (ROOT / 'config' / 'reference-site.json').read_text(encoding='utf-8'))


class TheMod(unittest.TestCase):
    def test_it_needs_no_radio(self):
        """Its point: the kit needs no radio. Nothing in it names D'thorga Radio Framework, its namespace, its Defs or its assembly."""
        for path in EXAMPLE.rglob('*'):
            if path.is_file() and path.suffix in ('.xml', '.cs', '.csproj'):
                text = path.read_text(encoding='utf-8')
                self.assertNotRegex(text, r'PhobosRadio|Phobos\.Radio|RadioFramework', path.relative_to(ROOT).as_posix())
        references = re.findall(r'<Reference Include="([^"]+)"', (EXAMPLE / 'Source' / f'{PREFIX}.csproj').read_text(encoding='utf-8'))
        self.assertEqual(['PhobosFramework'], references)

    def test_every_name_is_its_own(self):
        for name in (each.text for root in DEFS.values() for each in root.iter('defName')):
            self.assertTrue(name.startswith(PREFIX + '_'), name)

    def test_the_item_goes_up_as_the_kind_and_the_kind_as_its_world_object(self):
        kinds = defs(KIND_TAG)
        self.assertEqual(len(kinds), 1)
        payloads = [each for root in DEFS.values() for each in root.iter('li')
                    if each.get('Class') == 'Phobos.Framework.Space.PhobosSpacePayload']
        self.assertEqual([kinds[0].findtext('defName')], [each.findtext('kind') for each in payloads])
        world = named('WorldObjectDef', kinds[0].findtext('worldObject'))
        self.assertIsNotNone(world, 'the kind names a world object the example does not have')
        self.assertIn(world.findtext('worldObjectClass'), classes_deriving('WorldObject_PhobosSpaceThing'))
        self.assertGreater(float(kinds[0].findtext('heightMetres')), 0)

    def test_every_part_is_a_class_of_its_own(self):
        parts = [each.get('Class') for each in defs('WorldObjectDef')[0].find('comps')]
        self.assertTrue(parts)
        self.assertLessEqual(set(parts), classes_deriving('WorldObjectCompProperties'))

    def test_the_pad_takes_the_beacon_as_fuel_and_launches_it(self):
        pads = [each for each in defs('ThingDef') if each.find('comps') is not None]
        self.assertEqual(len(pads), 1)
        comps = pads[0].find('comps')
        fuel = [each for each in comps if each.get('Class') == 'CompProperties_Refuelable']
        self.assertEqual(len(fuel), 1)
        payload_items = [each.findtext('defName') for each in defs('ThingDef') if each.find('modExtensions') is not None]
        self.assertEqual(payload_items, [each.text for each in fuel[0].find('fuelFilter').iter('li')])
        self.assertEqual('1', fuel[0].findtext('fuelCapacity'))
        self.assertEqual('0', fuel[0].findtext('fuelConsumptionRate'))
        launchers = [each for each in comps if each.get('Class') in classes_deriving('CompProperties_PhobosLauncher')]
        self.assertEqual(len(launchers), 1)
        self.assertIn(launchers[0].findtext('defaultPayload'), payload_items)

    def test_the_load_is_saved_under_a_name_of_its_own(self):
        self.assertRegex(CODE, r'saveKey = "' + PREFIX + r'_\w+";')

    def test_every_text_the_code_shows_is_written_and_every_one_written_is_shown(self):
        self.assertEqual(set(KEYED), set(re.findall(r'"(' + PREFIX + r'_\w+)"', CODE)) - set(re.findall(r'saveKey = "(\w+)"', CODE)))

    def test_every_blank_a_text_has_is_filled(self):
        self.assertEqual({blank for text in KEYED.values() for blank in re.findall(r'\{(\w+)\}', text)},
                         set(re.findall(r'\.Named\("(\w+)"\)', CODE)))


if __name__ == '__main__':
    unittest.main()
