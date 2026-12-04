"""Parts we add to vehicles: how often Combat Extended hits them, beside how often Vehicle Framework does."""
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
# A weight given by hand may sit a little under the inverse (the radiator's 2, the belt's 4); this far under is the wrong way round.
NEAR = 0.75


class HitWeights(unittest.TestCase):
    def test_no_hand_given_weight_turns_a_rarely_hit_part_into_a_favourite(self):
        """Vehicle Framework hits a bigger weight more; Combat Extended a smaller one. Until 4 Dec 2026 the radio bays were
        0.05 and 2, which under Combat Extended made them nearly the first part inside to be hit (the owner's Mongoose lost
        every radio in one fight). Leave hitWeightCE out and hitWeight is inverted."""
        wrong, seen = [], 0
        for path in sorted((ROOT / 'mods').rglob('*.xml')):
            text = path.read_text(encoding='utf-8-sig')
            if '<hitWeightCE>' not in text:
                continue
            for part in ET.fromstring(text).iter():
                given = part.find('hitWeightCE')
                if given is None:
                    continue
                seen += 1
                weight = float(part.findtext('hitWeight', '0.3'))
                if float(given.text) < NEAR / weight:
                    wrong.append(f"{path.relative_to(ROOT)}: {part.findtext('key')} has hitWeight {weight} and hitWeightCE {given.text}")
        self.assertGreater(seen, 0)
        self.assertEqual(wrong, [])


if __name__ == '__main__':
    unittest.main()
