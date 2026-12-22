"""What towns' purses for works save loads as before (world industry slice 3, piece 3: docs/development/world-industry-slice-3.md, "Saves and
removal").

Signals and Society 0.532.0 saves each town's purse as one line, "ID:silver", on its own component, GameComponent_PhobosWorksPurses, with the
economy's quadrum it last filled for. Saves name the class and keys, so none may ever be renamed. This test reads the C# as text and holds:

- the class a save names is still declared, by that name, in that namespace;
- it saves exactly its keys;
- it never writes into the radio savings (TownSavings), which stay apart (the owner, card wi3-purse).
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PURSE = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'LivingEconomy' / 'WorksPurse.cs'
LOOK = re.compile(r'Scribe_\w+\.Look\(\s*ref\s+\w+\s*,\s*"(\w+)"')

# Signals and Society 0.532.0, with PhobosWorksPurses_Given added in 0.543.0. Never to change.
KEYS = {'PhobosWorksPurses_Lines', 'PhobosWorksPurses_FilledFor', 'PhobosWorksPurses_Given'}


class WorksPurseSaveKeys(unittest.TestCase):
    def setUp(self):
        self.text = PURSE.read_text(encoding='utf-8')

    def test_the_class_a_save_names_is_still_there(self):
        self.assertRegex(self.text, r'(?m)^namespace\s+Phobos\.Radio\.Services\s*;')
        self.assertRegex(self.text, r'public sealed class GameComponent_PhobosWorksPurses\s*:\s*GameComponent\b')

    def test_it_saves_exactly_its_keys(self):
        self.assertEqual(KEYS, set(LOOK.findall(self.text)))

    def test_it_never_touches_the_radio_savings(self):
        code = re.sub(r'//[^\n]*', '', self.text)
        self.assertNotRegex(code, r'TownSavings\.\w+\(')


if __name__ == '__main__':
    unittest.main()
