"""near_copy.py: every picture is compared with the textures it is given, quickly and to the same figures, a check with nothing to compare
with never reads as a clean one, and a picture the mods already ship is reported and never marked. No game art: the test draws them all."""
import hashlib
import json
import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import near_copy  # noqa: E402
import sort_rules  # noqa: E402


def tank(path, size=256, lean=0):
    """A barrel on legs, on white; `lean` moves its fittings, so two of them are different things."""
    path.parent.mkdir(parents=True, exist_ok=True)
    picture = Image.new('RGB', (size, size), 'white')
    draw, u = ImageDraw.Draw(picture), size / 16
    draw.rectangle((3 * u, 4 * u, 13 * u, 11 * u), fill=(90, 60, 50), outline=(20, 20, 20), width=3)
    draw.ellipse(((5 + lean) * u, 5 * u, (8 + lean) * u, 8 * u), fill=(200, 190, 60))
    draw.line((4 * u, 11 * u, 4 * u, 14 * u), fill=(30, 30, 30), width=5)
    draw.line((12 * u, 11 * u, 12 * u, 14 * u), fill=(30, 30, 30), width=5)
    picture.save(path)
    return path


def sword(path, size=256):
    """Nothing like a tank: a thin slanting line."""
    path.parent.mkdir(parents=True, exist_ok=True)
    picture = Image.new('RGB', (size, size), 'white')
    ImageDraw.Draw(picture).line((size // 8, size // 8, size // 5, size * 7 // 8), fill=(60, 70, 160), width=7)
    picture.save(path)
    return path


def one_by_one(first, second):
    """The comparison written out window by window, as it was until 29 Dec 2026: what the quick one must come to."""
    side, window = near_copy.COMPARE_SIZE, near_copy.WINDOW
    a, b = (np.asarray(near_copy.flattened_gray(path).resize((side, side), Image.LANCZOS), dtype=np.float64) for path in (first, second))
    values = []
    for y in range(0, side, window):
        for x in range(0, side, window):
            p, q = a[y:y + window, x:x + window], b[y:y + window, x:x + window]
            if min(p.min(), q.min()) >= sort_rules.BLANK_LEVEL:
                continue
            covariance = ((p - p.mean()) * (q - q.mean())).mean()
            values.append(((2 * p.mean() * q.mean() + near_copy.C1) * (2 * covariance + near_copy.C2)) /
                          ((p.mean() ** 2 + q.mean() ** 2 + near_copy.C1) * (p.var() + q.var() + near_copy.C2)))
    return sum(values) / len(values)


class NearCopyTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name).resolve()
        self.textures, self.generated, self.records = (self.root / name for name in ('references', 'generated', 'records'))
        self.records.mkdir()
        tank(self.textures / 'set' / 'GameTank.png', 64)
        sword(self.textures / 'set' / 'GameSword.png', 64)

    def tried(self, name, draw, record=None):
        picture = draw(self.generated / 'thing' / f'{name}.png')
        picture.with_suffix('.json').write_text(json.dumps({'seed': 1, **(record or {})}), encoding='utf-8')
        return picture

    def compare(self, *sources):
        return near_copy.compare(self.generated, *(sources or (self.textures,)), only=['thing'], records=self.records)

    def test_the_quick_comparison_gives_the_plain_ones_figures(self):
        first, second = tank(self.root / 'a.png'), tank(self.root / 'b.png', 64, lean=2)
        for one, other in ((first, second), (first, sword(self.root / 'c.png'))):
            quick = near_copy.ssim(near_copy.prepared(one).windows, near_copy.prepared(other).windows)
            self.assertAlmostEqual(quick, one_by_one(one, other), places=12)

    def test_a_copy_of_a_texture_is_flagged_and_another_thing_is_not(self):
        copy, clean = self.tried('thing-1', tank), self.tried('thing-2', sword)
        os.remove(self.textures / 'set' / 'GameSword.png')
        report = self.compare()
        self.assertEqual({(entry['output'], entry['source']) for entry in report['flagged']}, {('thing-1.png', 'GameTank.png')})
        near_copy.mark(report, self.generated, ['thing'])
        self.assertEqual([bool(sort_rules.flagged_in_record(p)) for p in (copy, clean)], [True, False])

    def test_the_report_says_how_many_pictures_each_folder_gave(self):
        self.tried('thing-1', tank)
        report = self.compare(self.textures, self.root / 'mistyped')
        self.assertEqual([entry['pictures'] for entry in report['compared_with']], [2, 0])

    def test_a_folder_and_one_inside_it_are_compared_once(self):
        self.tried('thing-1', tank)
        report = self.compare(self.textures / 'set', self.textures)
        self.assertEqual(len(report['flagged']), 1)
        self.assertEqual([entry['pictures'] for entry in report['compared_with']], [2, 2])

    def test_nothing_to_compare_with_is_never_a_clean_answer(self):
        self.tried('thing-1', tank)
        with self.assertRaises(near_copy.NothingToCompare):
            self.compare(self.root / 'not-here')
        done = subprocess.run([sys.executable, str(ROOT / 'scripts/art/near_copy.py'), '--only', 'thing', str(self.generated), str(self.root / 'not-here')],
                              capture_output=True, text=True, check=False)
        self.assertEqual(done.returncode, near_copy.NOTHING_TO_COMPARE)
        self.assertIn('no picture to compare with', done.stderr)
        self.assertFalse((self.generated / 'near-copy.json').exists(), 'the runner reads a missing report as a check that did not run')

    def test_a_picture_the_mods_ship_is_reported_and_never_marked(self):
        """The owner, 29 Dec 2026: "Don't re-flag pictures already shipped without telling me"."""
        shipped, waiting = self.tried('thing-1', tank), self.tried('thing-2', lambda path: tank(path, 257))
        before = shipped.with_suffix('.json').read_bytes()
        (self.records / 'Mod').mkdir()
        (self.records / 'Mod' / 'Thing.record.md').write_text(f'- Master: SHA-256 `{hashlib.sha256(shipped.read_bytes()).hexdigest()}`\n', encoding='utf-8')
        report = self.compare()
        self.assertEqual([[entry['output'] for entry in report[key]] for key in ('flagged', 'already_shipped')], [['thing-2.png'], ['thing-1.png']])
        near_copy.mark(report, self.generated, ['thing'])
        self.assertEqual(shipped.with_suffix('.json').read_bytes(), before)
        self.assertTrue(sort_rules.flagged_in_record(waiting))

    def test_a_mark_against_a_picture_not_compared_this_time_stays(self):
        """A run with a folder named by hand may flag a try; the next run of its folder, without that folder, must not clear it."""
        old = {'source': 'Elsewhere.png', 'hash_distance': 3, 'ssim': 0.7}
        gone = {'source': 'GameTank.png', 'hash_distance': 3, 'ssim': 0.7}
        picture = self.tried('thing-1', sword, {'near_copy_flags': [old, gone]})
        os.remove(self.textures / 'set' / 'GameSword.png')
        near_copy.mark(self.compare(), self.generated, ['thing'])
        self.assertEqual(sort_rules.flagged_in_record(picture), [old])


if __name__ == '__main__':
    unittest.main()
