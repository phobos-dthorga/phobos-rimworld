"""The gate reads our built DLLs only once they are built: a check beside the builds met one half replaced, and failed at random or
passed on a DLL it never saw (28 Dec 2026)."""
import json
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
# What opens our DLLs, as a trace of every file each gate step opened showed. "Def check" opens them too, last in the builds' own lane.
READERS = ('scripts/check-vehicle-schemas.py', 'scripts/check-targets.py', 'python-tests')


class GateOrderTests(unittest.TestCase):
    def test_what_reads_our_dlls_runs_in_a_stage_after_the_builds(self):
        stages = json.loads((ROOT / 'config' / 'gate.json').read_text(encoding='utf-8'))['stages']
        last_build = max(i for i, stage in enumerate(stages) for step in stage['steps'] if step.get('holds') == 'build')
        readers = [(i, step['name']) for i, stage in enumerate(stages) for step in stage['steps'] if set(READERS) & set(step['run'])]
        self.assertGreaterEqual(len(readers), len(READERS))
        self.assertEqual([name for i, name in readers if i <= last_build], [], 'move these to the stage after the builds')

    def test_the_def_check_follows_every_build_in_their_lane(self):
        steps = json.loads((ROOT / 'config' / 'gate.json').read_text(encoding='utf-8'))['stages'][0]['steps']
        lane = [step['name'] for step in steps if step.get('lane') == 'dotnet']
        self.assertEqual(lane[-1], 'Def check')

    def test_debug_files_are_switched_off_where_the_sdk_heeds_it(self):
        """In Directory.Build.targets it comes too late: every build then compiles everything again and replaces every DLL."""
        self.assertIn('<DebugType>none</DebugType>', (ROOT / 'Directory.Build.props').read_text(encoding='utf-8'))
        self.assertNotIn('<DebugType>', (ROOT / 'Directory.Build.targets').read_text(encoding='utf-8'))


if __name__ == '__main__':
    unittest.main()
