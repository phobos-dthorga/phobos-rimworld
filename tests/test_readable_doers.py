"""Every book comp we write names its reading outcomes, even when there are none (Framework 0.534.1).

The game's readable comp (`CompReadable.InitializeDoers`) asks `Props.doers.Empty()`, which throws on a missing list; the game then drops
the comp, and logs one error per item on every load. Our tapes went without it from Framework 0.466.0: an empty `<doers />` is enough.
"""

import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BOOK_COMPS = {'CompProperties_Book', 'CompProperties_Readable'}


class ReadableDoers(unittest.TestCase):
    def test_every_book_comp_has_a_doers_list(self):
        missing = []
        for path in sorted((ROOT / 'mods').rglob('*.xml')):
            try:
                tree = ET.parse(path)
            except ET.ParseError:
                continue
            for li in tree.iter('li'):
                if li.get('Class') in BOOK_COMPS and li.find('doers') is None:
                    missing.append(str(path.relative_to(ROOT)))
        self.assertEqual([], missing, 'a CompProperties_Book without <doers> (an empty <doers /> will do)')


if __name__ == '__main__':
    unittest.main()
