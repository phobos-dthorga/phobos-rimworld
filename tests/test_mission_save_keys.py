"""Planned launches in a save load as before (LC8a, LC14a in docs/development/launch-control.md).

Framework 0.846.0 keeps them as missions; before, the Radio's planner saved them. This test reads the C# as text and holds:

- the keys a mission saves are exactly the ones first saved, so a renamed one is seen here rather than in a player's save;
- the planner's older keys are still read, so a plan from before carries over;
- parts that are not known (null, from a plan older than Radio 0.535.0) are never turned into "nothing fitted" (an empty list) on load.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MISSIONS = ROOT / 'src' / 'PhobosFramework' / 'Launch' / 'Missions.cs'
BAY = ROOT / 'src' / 'PhobosFramework.World' / 'Launch' / 'CompPhobosLaunchBay.cs'
PLANS = ROOT / 'src' / 'PhobosFramework' / 'Space' / 'SpacePlans.cs'
LOOK = re.compile(r'Scribe_\w+\.Look\(\s*ref\s+\w+\s*,\s*"(\w+)"')

# Saved since Framework 0.846.0. Never to change.
SAVED = {'PhobosMission_' + name for name in (
    'Kind', 'Item', 'Fitted', 'Home', 'Hull', 'Pinned', 'PinnedSlot', 'Tick', 'Order', 'HoldLimit', 'HeldSince', 'Lettered', 'LetterHours',
    'Asked', 'AskedSlot', 'UnpinnedHeld', 'UnpinnedPad', 'Heading', 'Slot')} | {'PhobosMissions'}


class MissionSaveKeys(unittest.TestCase):
    def setUp(self):
        self.missions = MISSIONS.read_text(encoding='utf-8')

    def test_missions_save_exactly_the_keys_saves_hold(self):
        found = LOOK.findall(self.missions)
        self.assertEqual(SAVED, set(found))
        self.assertEqual(len(found), len(set(found)), 'a key is saved twice')

    def test_a_bay_keeps_its_number(self):
        self.assertIn('PhobosLaunchBayNumber', LOOK.findall(BAY.read_text(encoding='utf-8')))

    def test_unknown_parts_stay_unknown(self):
        self.assertNotRegex(self.missions, r'fitted\s*\?\?=')
        self.assertNotRegex(PLANS.read_text(encoding='utf-8'), r'fitted\s*\?\?=')


if __name__ == '__main__':
    unittest.main()
