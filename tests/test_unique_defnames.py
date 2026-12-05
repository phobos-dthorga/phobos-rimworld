"""No mod of ours defines two Defs of one type under one name.

The game keeps the first and skips the other with an error ("Mod PhobosDthorga.RadioFramework has multiple RimWorld.ThoughtDefs named
PhobosRadio_HeardTheDead. Skipping."), so whatever named the second gets the first instead. The first night's start-up check found that
one on 6 Dec 2026 (GR1, docs/development/game-runs.md): a memorial tape's thought shared its name with a ghost call's. This test reads
each mod's Defs as text: the folders always loaded (Common and 1.7) against each other, and each other folder against them. Two
other folders may each define the same name, as alternatives for different mod lists.
"""
from collections import defaultdict
import unittest
from pathlib import Path
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[1]
ALWAYS = ('Common', '1.7')


def defs_in(folder):
    """{(type, defName): [file]} for every Def under folder's Defs folders."""
    found = defaultdict(list)
    for path in sorted(folder.rglob('*.xml')):
        if 'Defs' not in path.relative_to(folder).parts:
            continue
        try:
            root = ElementTree.parse(path).getroot()
        except ElementTree.ParseError:
            continue
        if root.tag != 'Defs':
            continue
        for element in root:
            name = element.findtext('defName')
            if name and element.get('Abstract', '').lower() != 'true':
                found[(element.tag, name.strip())].append(path)
    return found


class UniqueDefNames(unittest.TestCase):
    def test_no_mod_defines_one_name_twice(self):
        problems = []
        for mod in sorted(p for p in (ROOT / 'mods').iterdir() if (p / 'About' / 'About.xml').is_file()):
            always = defaultdict(list)
            for name in ALWAYS:
                if (mod / name).is_dir():
                    for key, files in defs_in(mod / name).items():
                        always[key] += files
            problems += [f'{mod.name}: {kind} {name} in {", ".join(str(f.relative_to(ROOT)) for f in files)}'
                         for (kind, name), files in always.items() if len(files) > 1]
            for other in sorted(p for p in mod.iterdir() if p.is_dir() and p.name not in ALWAYS and p.name not in ('About', 'Textures')):
                for key, files in defs_in(other).items():
                    if len(files) > 1 or key in always:
                        problems.append(f'{mod.name}: {key[0]} {key[1]} in '
                                        + ', '.join(str(f.relative_to(ROOT)) for f in always.get(key, []) + files))
        self.assertEqual(problems, [], 'Defs sharing a name in one mod (the game skips all but the first):\n' + '\n'.join(problems))


if __name__ == '__main__':
    unittest.main()
