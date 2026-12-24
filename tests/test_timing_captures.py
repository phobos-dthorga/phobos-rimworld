"""scripts/timing-captures.py: which captures are kept, which one a name means, and how Phobos Scope is asked."""
import contextlib
from datetime import datetime
import importlib.util
import io
import json
import os
from pathlib import Path
import tempfile
import types
import unittest
import unittest.mock

ROOT = Path(__file__).resolve().parents[1]


def load(name, relative):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, relative))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


captures = load('timing_captures', 'scripts/timing-captures.py')


def capture(folder, name, framework='0.901.0'):
    (Path(folder) / name).write_text(json.dumps({'end_tick': 3000, 'clock_frequency_hz': 100, 'stop_reason': 'duration_limit',
                                                 'metadata': [{'key': 'phobosdthorga.framework', 'value': framework}, {'key': 'maps', 'value': '1'}]}), encoding='utf-8')


class TimingCaptures(unittest.TestCase):
    def setUp(self):
        self.held = tempfile.TemporaryDirectory()
        self.addCleanup(self.held.cleanup)
        self.folder = self.held.name
        captures.REPORTS = Path(self.folder) / 'reports'
        self.asked = []

    def ran(self, command, **_):
        self.asked.append([str(part) for part in command])
        return types.SimpleNamespace(returncode=0)

    def say(self, *arguments):
        out, err = io.StringIO(), io.StringIO()
        with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
            code = captures.main(['--folder', self.folder, *arguments], run=self.ran, now=lambda: datetime(2026, 12, 24, 20, 0, 0))
        return code, out.getvalue() + err.getvalue()

    def test_none_kept_says_how_to_make_one(self):
        code, said = self.say('read')
        self.assertEqual(code, 1)
        self.assertIn('start a timing capture', said)

    def test_the_list_is_newest_first_with_its_versions(self):
        capture(self.folder, '20261224-100000-totals.json', '0.899.0')
        capture(self.folder, '20261225-100000-totals.json')
        code, said = self.say()
        self.assertEqual(code, 0)
        self.assertLess(said.index('20261225'), said.index('20261224'))
        self.assertIn('| 30 s | 0.901.0 | 1 | duration_limit |', said)

    def test_read_takes_the_newest_and_compare_the_two_named(self):
        capture(self.folder, '20261224-100000-totals.json')
        capture(self.folder, '20261225-100000-totals.json')
        with unittest.mock.patch.object(captures, 'SCOPE', Path(self.folder)):
            (Path(self.folder) / 'Cargo.toml').write_text('', encoding='utf-8')
            self.assertEqual(self.say('read')[0], 0)
            self.assertEqual(self.say('compare', '20261224', '20261225')[0], 0)
            self.assertEqual(self.say('compare', '2026', '20261225')[0], 1)
        self.assertIn('analyse', self.asked[0])
        self.assertTrue(any(part.endswith('20261225-100000-totals.json') for part in self.asked[0]))
        self.assertEqual(self.asked[1][self.asked[1].index('compare') + 1:][:2],
                         [str(Path(self.folder) / '20261224-100000-totals.json'), str(Path(self.folder) / '20261225-100000-totals.json')])
        self.assertEqual(len(self.asked), 2)


if __name__ == '__main__':
    unittest.main()
