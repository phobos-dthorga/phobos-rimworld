"""The dead a closed room holds are aged only once they lie on a map.

A body that dries out completely may drop what it carries where it lies: Altered Carbon 2 drops the person's neural stack there. Off the map
that place is nowhere, and the person was lost with no message (docs/development/altered-carbon-tie-ins.md, SV38; Framework 0.914.1). So a room
set ashore ages its goods first (``SettleUp.SpoilGoods``), sets everything down, and only then ages its dead (``SpoilBodies``), and nothing
ages all a ledger holds at once while it holds it (``Spoil``). This reads our C# as text.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LEDGERS = ROOT / 'src/PhobosFramework.Vehicles/Rooms/RoomLedgers.cs'
HELD = re.compile(r'\bSpoil\s*\(\s*[\w.!?]*\bHeld\b')
SET_DOWN = re.compile(r'\b(?:GenPlace\.TryPlaceThing|GenSpawn\.Spawn|TryDropAll)\s*\(')


def code(text):
    """The text with its comments gone."""
    return re.sub(r'//[^\n]*', '', re.sub(r'/\*.*?\*/', '', text, flags=re.S))


def set_ashore(text):
    """The body of SetAshore, up to the next member at its own indent."""
    match = re.search(r'\bvoid SetAshore\([^)]*\)\s*\n    \{(.*?)\n    \}', code(text), re.S)
    return match.group(1) if match else ''


def ages_its_dead_last(body):
    goods, dead = body.find('SpoilGoods('), body.find('SpoilBodies(')
    down = [match.start() for match in SET_DOWN.finditer(body)]
    return bool(down) and 0 <= goods < min(down) and dead > max(down)


class BodiesAgedOnAMap(unittest.TestCase):
    def test_a_room_set_ashore_ages_its_dead_last(self):
        body = set_ashore(LEDGERS.read_text(encoding='utf-8'))
        self.assertTrue(body, 'RoomLedgers.SetAshore was not found: has it moved?')
        self.assertTrue(ages_its_dead_last(body), 'SetAshore must age goods, set everything down, then age the dead')

    def test_nothing_ages_all_a_ledger_holds_at_once(self):
        found = []
        for path in (ROOT / 'src').rglob('*.cs'):
            if 'obj' in path.parts:
                continue
            text = path.read_text(encoding='utf-8')
            if HELD.search(text) and HELD.search(code(text)):
                found.append(path.relative_to(ROOT).as_posix())
        self.assertEqual([], found, 'Use SettleUp.SpoilGoods, then SpoilBodies once the bodies are set down')

    def test_the_check_sees_the_fault_it_was_written_for(self):
        # The shape of SetAshore before Framework 0.914.1.
        fault = 'Settling.SettleUp.Spoil(ledger.Held.ToList(), ticks); GenPlace.TryPlaceThing(put, near, map, ThingPlaceMode.Near)'
        self.assertTrue(HELD.search(fault))
        self.assertFalse(ages_its_dead_last(fault))
        self.assertFalse(ages_its_dead_last('SpoilGoods(a, t); SpoilBodies(b, t); GenPlace.TryPlaceThing(put, near, map)'))


if __name__ == '__main__':
    unittest.main()
