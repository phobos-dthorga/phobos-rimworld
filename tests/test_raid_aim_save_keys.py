"""What a planned raid's aim saves loads as before (FA18's aim, slice 3 of docs/development/faction-attacks.md; the owner's card fa-plan-aim).

Signals and Society 0.494.0 sends a planned raid's raiders to the stores their people saw, with a lord job saved with the map, and keeps where the
stores were in the detail of the knowledge kit's fact "carried home by its raiders". Saves name the lord job's class and keys, and hold the detail's
numbers in order, so none may change. Since 0.573.0 raiders who go first for a great work a satellite pictured (card yd-raid-first) have a lord job of their
own, which saves what their raid does next inside it. This test reads the C# as text and holds:

- each lord job's class is declared by that name, in that namespace, and saves exactly its keys;
- what a store held is still saved by the same numbers;
- a fact's detail keeps the riches first, then two numbers for each store.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
AIMS = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'RaidAims.cs'
WORKS = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'GreatWorkAim.cs'
RULE = ROOT / 'src' / 'PhobosFramework.World' / 'Rules' / 'StorePlaceRule.cs'
LOOK = re.compile(r'Scribe_\w+\.Look\(\s*ref\s+\w+\s*,\s*"(\w+)"')

# Signals and Society 0.494.0, Framework 0.716.0. Never to change.
LORD_KEYS = {'PhobosFaction', 'PhobosCell', 'PhobosHeld',
             'PhobosAssault'}  # the raid's own assault, added by the fault-read of 16 Dec 2026 (E2): a key added, none changed
# Signals and Society 0.573.0. Never to change.
WORK_KEYS = {'PhobosFaction', 'PhobosWorks', 'PhobosProgress', 'PhobosNext'}
HELD = {'None': 0, 'Food': 1, 'Fuel': 2, 'Riches': 4, 'Richest': 8}


def class_body(text, name):
    start = re.search(r'class\s+' + name + r'\b', text).start()
    depth, i = 0, text.index('{', start)
    for j in range(i, len(text)):
        depth += {'{': 1, '}': -1}.get(text[j], 0)
        if depth == 0:
            return text[i:j + 1]
    raise AssertionError(f'{name} has no end')


class RaidAimSaveKeys(unittest.TestCase):
    def setUp(self):
        self.aims = AIMS.read_text(encoding='utf-8')
        self.works = WORKS.read_text(encoding='utf-8')
        self.rule = RULE.read_text(encoding='utf-8')

    def test_the_lord_job_a_map_saves_is_still_there(self):
        self.assertRegex(self.aims, r'(?m)^namespace\s+Phobos\.Radio\.Services\s*;')
        self.assertRegex(self.aims, r'public class LordJob_PhobosForStores\s*:\s*LordJob\b')

    def test_the_lord_job_saves_exactly_its_keys(self):
        self.assertEqual(LORD_KEYS, set(LOOK.findall(class_body(self.aims, 'LordJob_PhobosForStores'))))

    def test_the_lord_job_for_a_great_work_is_still_there_and_saves_exactly_its_keys(self):
        self.assertRegex(self.works, r'(?m)^namespace\s+Phobos\.Radio\.Services\s*;')
        self.assertRegex(self.works, r'public class LordJob_PhobosForGreatWork\s*:\s*LordJob\b')
        self.assertEqual(WORK_KEYS, set(LOOK.findall(class_body(self.works, 'LordJob_PhobosForGreatWork'))))

    def test_raiders_leave_a_great_work_in_the_end(self):
        """It cannot be wrecked, so without the time limit they would stay at it for ever."""
        self.assertRegex(class_body(self.works, 'LordJob_PhobosForGreatWork'), r'Trigger_TicksPassed\(MostHours \* GenDate\.TicksPerHour\)')

    def test_what_a_store_held_keeps_its_numbers(self):
        body = re.search(r'enum\s+StoreHeld\s*\{(.*?)\}', self.rule, re.S).group(1)
        found = dict(re.findall(r'(?m)^\s*(\w+)\s*=\s*(\d+)\s*,', re.sub(r'///[^\n]*', '', body)))
        self.assertEqual(HELD, {name: int(value) for name, value in found.items()})

    def test_the_detail_keeps_the_riches_first(self):
        self.assertRegex(self.rule, r'public const int RichesFigures = 2;')
        self.assertRegex(self.rule, r'new List<int> \{ stored, built \}')


if __name__ == '__main__':
    unittest.main()
