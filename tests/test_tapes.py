"""The words on tapes can always be put together (Radio 0.221.0), and what old saves hold of folders and tapes keeps its names.

The game's grammar gives up on a text when a [symbol] has no line that fits, and says so only in the log; so every state a tape's words
can be in is gone through here, as for joint research letters.
"""

import itertools
import re
import unittest
from pathlib import Path

from test_joint_letters import Grammar, packs

ROOT = Path(__file__).resolve().parents[1]
DEFS = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Defs' / 'Radio' / 'Tapes.xml'
ENGLISH = ROOT / 'mods' / 'PhobosRadioFramework' / 'Common' / 'Languages' / 'English' / 'Keyed' / 'PhobosRadio_Tapes.xml'
RECORD = ROOT / 'src' / 'PhobosRadio' / 'Work' / 'RecordTape.cs'
FOLDER = ROOT / 'src' / 'PhobosRadio' / 'Things' / 'PaperFolder.cs'
ROUTES = ROOT / 'src' / 'PhobosFramework' / 'Rules' / 'TapeRouteRule.cs'
DEAD = ROOT / 'src' / 'PhobosFramework' / 'Rules' / 'KinTapeRule.cs'
KIN = ('partner', 'family', 'friend', 'all')


def members(path, name):
    """The values of an enum, in order, without their comments."""
    body = re.search(r'enum ' + name + r'\s*\{(.*?)\n?\}', path.read_text(encoding='utf-8'), re.S)[1]
    return re.findall(r'\w+', re.sub(r'//.*|=\s*\d+', '', body))


class TapeWords(Grammar):
    @classmethod
    def setUpClass(cls):
        cls.rules = packs(DEFS)['PhobosRadio_TapeWords']
        code = RECORD.read_text(encoding='utf-8')
        cls.facts = set(re.findall(r'Rule_String\("(\w+)"', code))
        cls.questions = set(re.findall(r'Constants\["(\w+)"\]', code))

    def test_lines_ask_and_use_only_what_a_tape_is_told(self):
        self.assertEqual({'kin', 'skilled'}, self.questions)
        self.check_lines('PhobosRadio_TapeWords', self.rules, self.questions, {})

    def test_every_tape_can_be_put_together(self):
        for kin, skilled in itertools.product(KIN, ('true', 'false')):
            self.check_resolves('a tape', 'r_tape', self.rules, self.facts, {'kin': kin, 'skilled': skilled})

    def test_every_kin_asked_about_is_one_the_code_gives(self):
        for _, asks, text in self.rules:
            for name, _, value in asks:
                self.assertIn(value, KIN if name == 'kin' else ('true', 'false'), text)


class TapeTexts(unittest.TestCase):
    """Texts whose names are put together in code, so nothing else can see one missing."""

    def test_every_way_a_tape_takes_has_its_words(self):
        english = ENGLISH.read_text(encoding='utf-8')
        ways = members(ROUTES, 'TapeRoute')
        self.assertIn('OwnRadio', ways)
        for way in ways:
            if way != 'None':
                self.assertIn(f'<PhobosRadioTapes_Way{way}>', english)

    def test_every_way_a_dead_voice_lands_has_its_words(self):
        english = ENGLISH.read_text(encoding='utf-8')
        lands = members(DEAD, 'DeadVoice')
        self.assertEqual(['Nothing', 'Comfort', 'TooSoon', 'Unwelcome'], lands)
        for land in lands:
            self.assertIn(f'<PhobosRadioTapes_Dead{land}>', english)
            self.assertIn(f'<PhobosRadioTapes_HeardDead{land}>', english)


class OldFolders(unittest.TestCase):
    """The manila folder shares its code with the tape wallet now, and an old save must not see the difference."""

    def test_the_folders_saved_names_are_unchanged(self):
        code = FOLDER.read_text(encoding='utf-8')
        for name in ('PhobosFolderPapers', 'PhobosFolderWanted', 'PhobosFolderName'):
            self.assertIn(f'"{name}"', code)

    def test_the_folder_and_its_old_job_are_still_there(self):
        papers = (DEFS.parent / 'JointPapers.xml').read_text(encoding='utf-8')
        self.assertIn('Phobos.Radio.PaperFolder', papers)
        self.assertIn('JobDriver_PhobosFilePaper', papers)


if __name__ == '__main__':
    unittest.main()
