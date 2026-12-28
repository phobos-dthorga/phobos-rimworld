"""A stage's message or letter asks only for what its one caller names: {VEHICLE}, {MACHINE} and {SYSTEM}.

The words a machine's stage says (``Effect_Message`` and ``Effect_Letter`` in our Defs) are keys chosen in XML, so the check that
holds a translated key's placeholders to its C# call cannot read them. On 28 Dec 2026 the shared hydraulics body's texts said
``{MACHINE}`` while the vehicles' "need attention" alert named only ``{VEHICLE}`` and ``{SYSTEM}``: a vehicle low on hydraulic fluid
broke the alert ("Could not resolve symbol MACHINE"), and test row 2214 was taken back. All three callers now fill the words in one
place, ``MachineAttention.Words``; this test holds the texts to the three names that place gives, and to having an English entry.
"""
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
EFFECTS = {'Effect_Message': ('message', 'hotAirMessage'), 'Effect_Letter': ('label', 'text', 'hotAirText')}
NAMED = {'VEHICLE', 'MACHINE', 'SYSTEM'}
PLACEHOLDER = re.compile(r'\{([A-Za-z0-9]+)(?:_[A-Za-z0-9_]+)?\}')
WORDS_CALL = 'key.Translate(machineLabel.Named("VEHICLE"), machineLabel.Named("MACHINE"), systemLabel.Named("SYSTEM"))'


def stage_keys(root):
    """Every key a message or letter effect names in this parsed Def file, with the element it was found in."""
    found = []
    for element in root.iter('li'):
        kind = element.get('Class', '').rsplit('.', 1)[-1]
        for child in EFFECTS.get(kind, ()):
            key = (element.findtext(child) or '').strip()
            if key:
                found.append((key, f'{kind}/{child}'))
    return found


def unnamed(text):
    """The placeholders in a text that the one caller does not fill."""
    return sorted({match.group(1) for match in PLACEHOLDER.finditer(text)} - NAMED)


def english_texts():
    texts = {}
    for path in sorted((ROOT / 'mods').rglob('Languages/English/Keyed/*.xml')):
        for entry in ET.parse(path).getroot():
            texts[entry.tag] = entry.text or ''
    return texts


class StageWordsPlaceholders(unittest.TestCase):
    def test_every_stage_text_asks_only_for_what_its_caller_names(self):
        texts = english_texts()
        problems = []
        for path in sorted((ROOT / 'mods').rglob('*.xml')):
            relative = path.relative_to(ROOT).as_posix()
            if '/Defs/' not in relative:
                continue
            try:
                root = ET.parse(path).getroot()
            except ET.ParseError:
                continue
            for key, where in stage_keys(root):
                if key not in texts:
                    problems.append(f'{relative}: {where} names {key}, which has no English entry')
                    continue
                for name in unnamed(texts[key]):
                    problems.append(f'{relative}: {where} names {key}, whose text asks for {{{name}}}')
        self.assertEqual([], problems, 'A stage text may ask only for {VEHICLE}, {MACHINE} and {SYSTEM}:\n' + '\n'.join(problems))

    def test_the_one_caller_still_names_those_three(self):
        source = (ROOT / 'src/PhobosFramework/Machines/MachineNotices.cs').read_text(encoding='utf-8')
        self.assertIn(WORDS_CALL, source, 'MachineAttention.Words changed what it names: change NAMED in this test with it.')

    def test_nothing_else_fills_a_stage_text_in_its_own_way(self):
        problems = []
        for path in sorted((ROOT / 'src').rglob('*.cs')):
            relative = path.relative_to(ROOT).as_posix()
            if '/obj/' in relative or '/bin/' in relative:
                continue
            for number, line in enumerate(path.read_text(encoding='utf-8').splitlines(), 1):
                if re.search(r'\b(said|effect)\.(message|hotAirMessage|text|hotAirText)\.Translate\(', line):
                    problems.append(f'{relative}:{number}')
        self.assertEqual([], problems, 'Fill a stage text through MachineAttention.Words:\n' + '\n'.join(problems))

    def test_the_check_sees_the_fault_it_was_written_for(self):
        self.assertEqual([], unnamed('The {MACHINE} is low on hydraulic fluid.'))
        self.assertEqual(['PAWN'], unnamed('{PAWN_nameDef} hears the {VEHICLE} knock.'))
        sample = ET.fromstring('<Defs><li Class="Phobos.VehicleSystems.Effect_Message"><message>PhobosX_Low</message></li></Defs>')
        self.assertEqual([('PhobosX_Low', 'Effect_Message/message')], stage_keys(sample))


if __name__ == '__main__':
    unittest.main()
