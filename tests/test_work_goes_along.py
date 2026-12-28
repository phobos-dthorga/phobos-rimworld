"""Work under way on a building goes along with it when it is lifted to be set down again.

A gravship taking off, and one of our rooms that close, take each thing off its map with the game's own ``PreSwapMap`` and
``DeSpawn(DestroyMode.WillReplace)``, and set it down again as it was. A comp's ``PostDeSpawn`` that puts down what was brought for
work under way (an upgrade ordered, a service begun, mending, a queue of upgrades) made new stacks on the map being left, after the
lift had listed what goes: a gravship left them behind and the work began again from nothing where it landed, and a room refused its
first close over goods that were in neither place (the follow-up of 29 Dec 2026 to the audit of the day before; five comps did it).
``BuildingWorks.GoesAlong`` says whether a thing is being lifted so, and this test refuses a ``PostDeSpawn`` that puts such goods down
without asking it. The mode alone will not do: a building replaced by a blueprint leaves with "will replace" too.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
METHOD = re.compile(r'override\s+void\s+PostDeSpawn\s*\(')
# What puts brought goods down: a work's StopWork, an upgrade queue's Left, and the service's own PutDown.
PUTS_DOWN = re.compile(r'\.StopWork\(|\bQueue\.Left\(|\bBuildingWorks\.PutDown\(')
ASK = 'BuildingWorks.GoesAlong('


def bodies(text):
    """Each PostDeSpawn override in this source, by matching its braces."""
    found = []
    for match in METHOD.finditer(text):
        start = text.find('{', match.end())
        if start < 0:
            continue
        depth, at = 0, start
        while at < len(text):
            if text[at] == '{':
                depth += 1
            elif text[at] == '}':
                depth -= 1
                if depth == 0:
                    break
            at += 1
        found.append(text[start:at + 1])
    return found


def faults(texts):
    return [f'{name}: PostDeSpawn puts down what was brought for work under way without asking {ASK[:-1]}'
            for name, text in sorted(texts.items()) for body in bodies(text) if PUTS_DOWN.search(body) and ASK not in body]


class WorkGoesAlongTest(unittest.TestCase):
    def test_no_comp_puts_work_goods_down_under_a_lift(self):
        texts = {path.relative_to(ROOT).as_posix(): path.read_text(encoding='utf-8-sig')
                 for path in sorted((ROOT / 'src').rglob('*.cs')) if '/obj/' not in path.as_posix()}
        self.assertGreater(len(texts), 1000, 'this reads every C# file of ours: so few means it reads the wrong place')
        self.assertEqual([], faults(texts))
        # The five comps it was written for are read, so the check looks where they are.
        asking = [name for name, text in texts.items() if any(ASK in body for body in bodies(text))]
        self.assertGreaterEqual(len(asking), 5, asking)

    def test_the_check_finds_a_fault(self):
        source = 'public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)\n{\n    base.PostDeSpawn(map, mode);\n    service.StopWork(map);\n}\n'
        self.assertEqual(1, len(faults({'Kettle.cs': source})))
        self.assertEqual([], faults({'Kettle.cs': source.replace('service.StopWork', 'if (!BuildingWorks.GoesAlong(parent)) service.StopWork')}))
        self.assertEqual([], faults({'Kettle.cs': source.replace('service.StopWork(map);', 'registered = false;')}))


if __name__ == '__main__':
    unittest.main()
