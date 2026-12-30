"""The plant engine and phobos-modkit know the same kinds of atom, by the same figures (Framework 0.1018.0, fc-s18).

The game cannot read the kit, so each holds the table: Nuclide.cs in D'thorga Plants' rules, and NUCLIDES in the kit's substances.py, which
the gate's "substances" step weighs our formulas with. A weight or a share changed in one alone fails here.
"""
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'external/phobos-modkit/python'))

from phobos_modkit.substances import NUCLIDES  # noqa: E402

RULES = ROOT / 'src/PhobosFramework.Plants/Rules/Nuclide.cs'
ROW = re.compile(r'new Nuclide\("(\w+)", (\d+), (\d+), ([\d.]+), ([\d.]+)\)')


class NuclideTables(unittest.TestCase):
    def test_the_game_and_the_kit_hold_the_same_table(self):
        rows = {nucleons + element: (int(protons), int(nucleons), float(weight), float(share))
                for element, protons, nucleons, weight, share in ROW.findall(RULES.read_text(encoding='utf-8'))}
        self.assertEqual(rows, NUCLIDES)


if __name__ == '__main__':
    unittest.main()
