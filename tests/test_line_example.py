"""The world line example mod (examples/DthorgaLineExample) is whole, the guide's examples are its files (docs/modding/world-lines.md), and
every text a line can ask for is there, for a line written in XML and for the power lines.

The gate builds the example's code; this looks at what only the game would find at load or in play. A text is asked for by a short name
(WorldLineTexts), so the language check cannot see it: here every name the kit's code uses is looked up.
"""

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from tests.test_mail_example import MARK, inside, lines

ROOT = Path(__file__).resolve().parents[1]
EXAMPLE = ROOT / 'examples' / 'DthorgaLineExample'
GUIDE = ROOT / 'docs' / 'modding' / 'world-lines.md'
PREFIX = 'DthorgaLineExample'
KIT = ROOT / 'src' / 'PhobosFramework' / 'WorldLines'
KEYED_FOLDER = ROOT / 'mods' / 'PhobosFramework' / 'Common' / 'Languages' / 'English' / 'Keyed'
# What only a line written in XML asks for: the power lines have a window and a letter of their own.
XML_ONLY = {'Research', 'RunStands', 'TileSeenTo', 'TileSeenToValue', 'TileSeenToTip'}


def keyed(path):
    return {each.tag: each.text or '' for each in ET.parse(path).getroot()}


def blanks(text):
    return set(re.findall(r'\{(\w+)\}', text))


# A pipe and its pumps have texts of their own, in their own file: a power line shows none of them.
PIPE_FILES = ('WorldPipes.cs', 'CompPhobosLinePump.cs')
PIPE_CODE = '\n'.join((KIT / name).read_text(encoding='utf-8') for name in PIPE_FILES)
KIT_CODE = '\n'.join(path.read_text(encoding='utf-8') for path in sorted(KIT.glob('*.cs')) if path.name not in PIPE_FILES)
SHARED = keyed(KEYED_FOLDER / 'PhobosWorldLines.xml')
POWER = keyed(ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Languages' / 'English' / 'Keyed' / 'PhobosPowerLines.xml')
PIPES = keyed(KEYED_FOLDER / 'PhobosPipeLines.xml')
# Sentences that name no line at all, so every kind of line says them alike and a power line needs no copy.
ANY_LINE = {'FireHome', 'FireRained', 'NoShore', 'NeedsBoat', 'NeedsLandCrew', 'JobFlying'}


def asked():
    """Every short name the kit asks for."""
    names = set()
    for call in re.findall(r'(?:[Tt]exts\.|=>\s*)Of\((kind switch \{[^}]*\}|[^,;)]*)', KIT_CODE):
        names |= set(re.findall(r'"(\w+)"', call))
    return names


class TheGuide(unittest.TestCase):
    def test_every_example_marked_is_in_its_file_word_for_word(self):
        shown = MARK.findall(GUIDE.read_text(encoding='utf-8'))
        self.assertEqual({Path(name).name for name, _ in shown}, {'BellWire.xml', 'BellWireWorker.cs', 'DthorgaLineExample.xml'})
        for name, text in shown:
            whole = lines((ROOT / name).read_text(encoding='utf-8'))
            for part in re.split(r'^\s*\.\.\.\s*$', text, flags=re.M):
                self.assertTrue(inside(lines(part), whole), f'{name} no longer has:\n{part}')

    def test_every_field_of_the_line_is_told_of(self):
        code = (KIT / 'PhobosWorldLineDef.cs').read_text(encoding='utf-8')
        body = code[code.index('class PhobosWorldLineDef '):code.index('class PhobosWorldLineMaterialDef ')]
        fields = {name for names in re.findall(r'^    public [\w<>?]+ (\w+(?:, \w+)*)(?: = [^>\n]*)?;', body, re.M) for name in names.split(', ')}
        self.assertGreater(len(fields), 18)
        guide = GUIDE.read_text(encoding='utf-8')
        self.assertEqual({name for name in fields if f'`{name}`' not in guide}, set())


class TheMod(unittest.TestCase):
    def setUp(self):
        self.defs = ET.parse(EXAMPLE / 'Defs' / 'BellWire.xml').getroot()
        self.code = (EXAMPLE / 'Source' / 'BellWireWorker.cs').read_text(encoding='utf-8')
        self.keyed = keyed(EXAMPLE / 'Languages' / 'English' / 'Keyed' / 'DthorgaLineExample.xml')

    def test_every_name_is_its_own(self):
        for name in (each.text for each in self.defs.iter('defName')):
            self.assertTrue(name.startswith(PREFIX + '_'), name)

    def test_its_worker_and_its_line_are_there(self):
        self.assertEqual([each.text for each in self.defs.iter('workerClass')], [PREFIX + '.BellWireWorker'])
        self.assertIn('namespace ' + PREFIX + ';', self.code)
        self.assertIn('class BellWireWorker : WorldLineWorker', self.code)
        self.assertLessEqual({each.text for each in self.defs.iter('line')}, {each.text for each in self.defs.iter('defName')})

    def test_every_text_is_asked_for_by_its_code_or_is_one_of_the_kits(self):
        shown = set(re.findall(r'"(' + PREFIX + r'_\w+)"\.Translate', self.code))
        self.assertLessEqual(shown, set(self.keyed))
        self.assertLessEqual({key.removeprefix(PREFIX + '_') for key in set(self.keyed) - shown}, asked())


class TheTexts(unittest.TestCase):
    def test_the_kit_has_every_text_a_line_asks_for_and_no_other(self):
        names = asked()
        self.assertGreater(len(names), 50)
        # The alert is for every line together, and asked for by its whole key.
        self.assertEqual({key.removeprefix('PhobosLines_') for key in SHARED}, names | {'Alert', 'AlertText'})

    def test_pipes_have_every_text_they_ask_for_and_no_other(self):
        names = set(re.findall(r'(?:Of\(|=> )"((?:Pipe|Pump)[A-Z]\w+)"', PIPE_CODE))
        self.assertGreater(len(names), 25)
        self.assertEqual({key.removeprefix('PhobosLines_') for key in PIPES if key.startswith('PhobosLines_')}, names)
        self.assertEqual(set(PIPES) & set(SHARED), set())

    def test_a_sentence_every_line_shares_names_no_line(self):
        for name in ANY_LINE:
            self.assertNotRegex(SHARED['PhobosLines_' + name], r'(?i)LINE|wire|pipe', name)

    def test_the_power_lines_have_their_own_for_all_they_show(self):
        """Without one, a power line would suddenly speak in the kit's words."""
        self.assertEqual({name for name in asked() - XML_ONLY - ANY_LINE if 'PhobosLine_' + name not in POWER}, set())

    def test_a_text_asks_for_nothing_the_other_is_not_given(self):
        given = {'LINE', 'LINECAP'}
        for name in asked() - XML_ONLY - ANY_LINE - {'TileWireTip', 'RouteWire'}:
            self.assertEqual(blanks(SHARED['PhobosLines_' + name]) - given, blanks(POWER['PhobosLine_' + name]), name)


class TheSaves(unittest.TestCase):
    """A save of any version since Framework 0.455.0 holds these, so none may change (docs/development/world-lines.md, WL3)."""

    def test_the_saved_names_are_the_ones_power_lines_have_always_had(self):
        def saved(path):
            return set(re.findall(r'Scribe_\w+\.Look\(ref \w+, "(\w+)"', path.read_text(encoding='utf-8')))
        power = ROOT / 'src' / 'PhobosRadio' / 'PowerLines'
        self.assertEqual(saved(KIT / 'WorldStretch.cs'), {'PhobosLineA', 'PhobosLineB', 'PhobosLineWire', 'PhobosLineBuilt', 'PhobosLinePart', 'PhobosLineDown', 'PhobosLineTakeDown', 'PhobosLineTended'})
        self.assertEqual(saved(power / 'PowerSpan.cs') - {'PhobosLeaveTown', 'PhobosLeaveGiven', 'PhobosLeaveMinded'}, {'PhobosLineTappedBy', 'PhobosLineTapWatts'})
        self.assertEqual(saved(KIT / 'WorldLineNet.cs'), {'PhobosLineSpans', 'PhobosLineJobs', 'PhobosLinePlanned'})
        self.assertEqual(saved(power / 'WorldComponent_PhobosPowerLines.cs'), {'PhobosLineLeaves', 'PhobosLineContracts', 'PhobosPowerCable'})


if __name__ == '__main__':
    unittest.main()
