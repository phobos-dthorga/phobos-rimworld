"""The machine example mod (examples/DthorgaMachineExample) is whole, has no code, and the guide (docs/modding/machines.md) shows its files word
for word and tells of every field and every building-only class there is, so the page cannot fall behind the machine model unseen.
"""

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_mail_example import MARK, inside, lines

ROOT = Path(__file__).resolve().parents[1]
EXAMPLE = ROOT / 'examples' / 'DthorgaMachineExample'
GUIDE = (ROOT / 'docs' / 'modding' / 'machines.md').read_text(encoding='utf-8')
MACHINES = ROOT / 'src' / 'PhobosFramework' / 'Machines'
PREFIX = 'DthorgaMachineExample'
DEFS = {path.name: ET.parse(path).getroot() for path in sorted((EXAMPLE / 'Defs').glob('*.xml'))}


def source(name):
    return (MACHINES / name).read_text(encoding='utf-8')


def fields(code, name):
    """The public fields of a class: what its XML may hold."""
    body = re.search(r'public class ' + name + r'\b[^{]*\{(.*?)^\}', code, re.S | re.M).group(1)
    return set(re.findall(r'^    (?:\[\w+\] )?public (?!override|class|static)[\w<>?.]+ (\w+)(?: = [^>\n]*)?;', body, re.M))


class TheGuide(unittest.TestCase):
    def test_every_example_marked_is_in_its_file_word_for_word(self):
        shown = MARK.findall(GUIDE)
        self.assertEqual({Path(name).name for name, _ in shown}, set(DEFS))
        for name, text in shown:
            whole = lines((ROOT / name).read_text(encoding='utf-8'))
            for part in re.split(r'^\s*\.\.\.\s*$', text, flags=re.M):
                self.assertTrue(inside(lines(part), whole), f'{name} no longer has:\n{part}')

    def test_every_field_is_told_of(self):
        code = source('BuildingMachineDefs.cs')
        for name, least in (('CompProperties_PhobosMachine', 10), ('MachineServiceSpec', 10)):
            found = fields(code, name)
            self.assertGreaterEqual(len(found), least, name)
            self.assertEqual({field for field in found if f'`{field}`' not in GUIDE}, set(), name)

    def test_every_class_only_a_building_has_is_told_of_and_every_class_told_of_exists(self):
        only = set(re.findall(r'public class ((?:Input|When|Effect)_\w+)', source('BuildingSchema.cs')))
        self.assertGreater(len(only), 9)
        for name in only:
            self.assertIn(f'`Phobos.Framework.Machines.{name}`', GUIDE)
        code = {path.name: path.read_text(encoding='utf-8') for path in MACHINES.glob('*.cs')}
        for name in set(re.findall(r'\b((?:Input|When|Effect)_\w+)', GUIDE)):
            home = [text for text in code.values() if re.search(r'public class ' + name + r'\b', text)]
            self.assertEqual(len(home), 1, name)
            namespace = re.search(r'^namespace ([\w.]+);', home[0], re.M).group(1)
            for given in re.findall(r'(Phobos\.[\w.]+)\.' + name + r'\b', GUIDE):
                self.assertEqual(given, namespace, name)

    def test_it_is_listed_with_the_guides(self):
        self.assertIn('machines.md', (ROOT / 'docs' / 'modding' / 'README.md').read_text(encoding='utf-8'))
        self.assertIn('docs/modding/machines.md', (ROOT / 'config' / 'reference-site.json').read_text(encoding='utf-8'))


class TheMod(unittest.TestCase):
    def test_it_has_no_code(self):
        """Its point: a machine needs no code."""
        for path in EXAMPLE.rglob('*'):
            self.assertNotIn(path.suffix, ('.cs', '.csproj', '.dll'), path.relative_to(ROOT).as_posix())

    def test_every_name_is_its_own_and_every_system_is_there(self):
        names = {each.text for root in DEFS.values() for each in root.iter('defName')}
        for name in names:
            self.assertTrue(name.startswith(PREFIX + '_'), name)
        self.assertLessEqual({each.text for each in DEFS['Generator.xml'].iterfind('.//systems/li')}, names)

    def test_every_reading_named_is_one_of_its_own(self):
        root = DEFS['EngineSystem.xml']
        readings = {each.text for each in root.iterfind('.//quantities/li/name')}
        self.assertEqual({each.text for each in root.iter('quantity')} - readings, set())
        parameters = {each.tag for each in root.find('.//parameters') if isinstance(each.tag, str)}
        self.assertEqual({each.text for each in root.iter('factorParameter')}, parameters)

    def test_every_message_has_its_words(self):
        keyed = {each.tag for each in ET.parse(EXAMPLE / 'Languages' / 'English' / 'Keyed' / (PREFIX + '.xml')).getroot() if isinstance(each.tag, str)}
        self.assertEqual({each.text for root in DEFS.values() for each in root.iter('message')}, keyed)


if __name__ == '__main__':
    unittest.main()
