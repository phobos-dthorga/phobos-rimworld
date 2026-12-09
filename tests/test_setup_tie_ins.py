"""The setup wizard's tie-in lines and the tie-in register agree (Framework 0.571.0; the owner's choice of 10 Dec 2026).

The wizard's "What we found" step shows a PhobosTieInDef line for another author's mod only when it matters: we fix a fault in it,
we change how it plays, or ours steps back for it ("only the ones that matter": otherwise "a huge dump of info on the player";
docs/development/first-load-setup-wizard.md). Which of the other tie-ins change how a mod plays is a judgement, so only two rules
are checked here:

- every package ID a line names is in docs/development/tie-in-register.md, so a line never speaks of a tie-in nobody recorded;
- every row the register marks **fault** has a line in its mod, so a player always hears that we fix something in their mod.
"""
import re
import sys
import unittest
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'tests'))
from test_tie_in_register import REGISTER, MODS, conditional_folders, mod_names, top  # noqa: E402

TIE_IN = re.compile(r'<Phobos\.Framework\.Setup\.PhobosTieInDef>(.*?)</Phobos\.Framework\.Setup\.PhobosTieInDef>', re.S)
IDS = re.compile(r'<packageIds>(.*?)</packageIds>', re.S)
LI = re.compile(r'<li>\s*([^<\s]+)\s*</li>')


def lines_by_mod():
    """{our mod's folder name: [the package IDs of each line, lower case]}."""
    found = defaultdict(list)
    for path in MODS.rglob('*.xml'):
        text = path.read_text(encoding='utf-8')
        for body in TIE_IN.findall(text):
            ids = IDS.search(body)
            found[path.relative_to(MODS).parts[0]].append({i.lower() for i in LI.findall(ids.group(1))} if ids else set())
    return found


class SetupTieInTests(unittest.TestCase):
    def setUp(self):
        self.register = REGISTER.read_text(encoding='utf-8')
        self.lines = lines_by_mod()

    def test_every_line_names_mods_in_the_register(self):
        known = self.register.lower()
        # Our own mods may be named too (a line that holds only beside D'thorga Medical); the register lists other authors' mods.
        missing = sorted(f'{mod}: {i}' for mod, lines in self.lines.items() for ids in lines for i in ids
                         if i not in known and not i.startswith('phobosdthorga.'))
        self.assertEqual([], missing, 'a tie-in line names a mod the register does not: add its row to the register, or correct the ID')

    def test_every_fault_we_fix_has_a_line(self):
        folders = {name: folder for name, folder in mod_names().items()}
        missing = []
        for chunk in re.split(r'^## ', self.register, flags=re.M)[1:]:
            title, _, body = chunk.partition('\n')
            mod = folders.get(title.strip())
            if mod is None:
                continue
            _, conditions = conditional_folders(mod)
            ids_of = defaultdict(set)
            for folder, cond in conditions:
                for _, group in cond:
                    ids_of[top(folder)].update(i.lower() for i in group)
            ours = self.lines.get(mod.name, [])
            for row in body.splitlines():
                if '**fault**' not in row:
                    continue
                for where in {top(p.rstrip('/')) for p in re.findall(r'`(Mods/[^`]+)`', row)}:
                    wanted = ids_of.get(where, set())
                    if wanted and not any(ids & wanted for ids in ours):
                        missing.append(f'{mod.name}: {where} ({", ".join(sorted(wanted))})')
        self.assertEqual([], sorted(set(missing)),
                         'we fix a fault in these mods but the setup wizard says nothing: add a PhobosTieInDef line in the tie-in\'s folder')


if __name__ == '__main__':
    unittest.main()
