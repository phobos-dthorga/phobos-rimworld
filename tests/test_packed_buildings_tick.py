"""A packed building's comps go on ticking inside its crate, with no map.

D'thorga Water Tap's bottle tap counted the map's bottles in CompTickRare. Packed in a pack animal's load it had no map, and its error
stopped the animal (Water Tap 0.6.2; docs/modding/mistakes.md, "A building that ticks inside its crate"). This reads every ThingDef of ours
that packs up, with its parents', and fails when a comp of ours on it ticks without asking whether it stands on a map: in the tick itself,
or in what the tick calls, which is then listed here with where it asks.
"""

from __future__ import annotations

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
# Classes at the start of a line: one inside another belongs to its outer one's body.
CLASS = re.compile(r"(?m)^(?:\w+ )*class\s+(\w+)(?:<[^>]*>)?\s*(?:\([^)]*\))?\s*(?::\s*([\w.]+))?")
COMP_CLASS = re.compile(r"compClass\s*=\s*typeof\((\w+)\)")
TICK = re.compile(r"override\s+void\s+((?:Comp)?Tick(?:Rare|Long|Interval)?)\s*\(")
ASKS = re.compile(r"\bSpawned\b")

# Each of these ticks was read: where it asks, or why it needs no map.
ASKS_ELSEWHERE = {
    "Building_PhobosFieldStove": "it ends a sound, and reads no map",
    "CompMicrowaveDish": "LookAtRoof asks; LookAtPower returns with the power off, as it is in a crate",
    "CompPhobosBedMachine": "every Treat asks (BedsideTreatmentService.Supply, BurnCareService.Care, OxygenService.Supply)",
    "CompPhobosBurnWhenCold": "Burning asks",
    "CompPhobosComputerJobs": "Look asks",
    "CompPhobosDataPort": "its net is found through MapHeld, and may be null",
    "CompPhobosFeeder": "Feeders.Source asks, and Feeders.Look takes the null",
    "CompPhobosGasAlarm": "GasAlarmService.Working asks",
    "CompPhobosMachine": "Look asks",
    "CompPhobosNightLight": "Look asks; Lit is false without a map",
    "CompPhobosSurgerySound": "OperationUnderWay asks",
    "CompPhobosWorkLooks": "Look asks",
    "CompYagi": "it turns by what it heard, and reads no map",
}


def block(text: str, start: int) -> str:
    """From a declaration to the end of its body: the matching brace, or the semicolon of an arrow."""
    brace, arrow = text.find("{", start), text.find("=>", start)
    if brace == -1 or -1 < arrow < brace:
        return text[start: text.find(";", start) + 1]
    depth = 0
    for at in range(brace, len(text)):
        depth += {"{": 1, "}": -1}.get(text[at], 0)
        if depth == 0:
            return text[start: at + 1]
    return text[start:]


def code() -> tuple[dict[str, str], dict[str, str], dict[str, list[str]]]:
    """Each properties class to its comp class, each class to its base, and each class to the bodies of its ticks."""
    comp_of: dict[str, str] = {}
    bases: dict[str, str] = {}
    ticks: dict[str, list[str]] = {}
    for path in sorted((ROOT / "src").rglob("*.cs")):
        if "obj" in path.parts or "bin" in path.parts:
            continue
        text = path.read_text(encoding="utf-8-sig")
        if "Comp" not in text and "Tick" not in text:
            continue
        found = list(CLASS.finditer(text))
        for index, match in enumerate(found):
            body = text[match.end(): found[index + 1].start() if index + 1 < len(found) else len(text)]
            # A partial class is in several files: its base is named in one, and its ticks may be in another.
            bases[match.group(1)] = (match.group(2) or "").split(".")[-1] or bases.get(match.group(1), "")
            ticks.setdefault(match.group(1), []).extend(block(body, tick.start()) for tick in TICK.finditer(body))
            comp = COMP_CLASS.search(body)
            if comp:
                comp_of[match.group(1)] = comp.group(1)
    return comp_of, bases, ticks


def packable() -> dict[str, set[str]]:
    """Each thing, comp or properties class a packable ThingDef of ours names, to the Defs that name it."""
    things: list[ET.Element] = []
    named: dict[str, ET.Element] = {}
    for path in sorted((ROOT / "mods").rglob("*.xml")):
        if "Defs" not in path.parts:
            continue
        for node in ET.parse(path).getroot():
            if node.tag.endswith("ThingDef"):
                things.append(node)
                if node.get("Name"):
                    named[node.get("Name", "")] = node
    uses: dict[str, set[str]] = {}
    for node in things:
        name = node.findtext("defName")
        if node.get("Abstract") == "True" or not name:
            continue
        line, at = [], node
        while at is not None and at not in line:
            line.append(at)
            at = named.get(at.get("ParentName", ""))
        if not any(one.findtext("minifiedDef") for one in line):
            continue
        for one in line:
            classes = [item.get("Class") or item.findtext("compClass") for item in one.iterfind("comps/li")] + [one.findtext("thingClass")]
            for cls in classes:
                if cls:
                    uses.setdefault(cls.split(".")[-1], set()).add(name)
    return uses


class PackedBuildingsTick(unittest.TestCase):
    def test_every_tick_asks_whether_it_stands_on_a_map(self) -> None:
        comp_of, bases, ticks = code()
        uses = packable()
        self.assertGreater(len(uses), 20, "no packable Defs were read")
        silent: dict[str, set[str]] = {}
        for cls, defs in uses.items():
            at, seen = comp_of.get(cls, cls), set()
            while at in ticks and at not in seen:
                seen.add(at)
                if any(not ASKS.search(body) for body in ticks[at]):
                    silent.setdefault(at, set()).update(defs)
                at = bases[at]
        new = {name: sorted(defs) for name, defs in silent.items() if name not in ASKS_ELSEWHERE}
        self.assertEqual({}, new, "these tick in a crate, where parent.Map is null: start the tick with `if (!parent.Spawned) return;`, or say here where it asks")
        self.assertEqual([], sorted(set(ASKS_ELSEWHERE) - set(silent)), "listed here, and no longer needs it")


if __name__ == "__main__":
    unittest.main()
