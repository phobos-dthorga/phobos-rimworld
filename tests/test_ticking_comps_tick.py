"""A comp that ticks needs a thing that ticks.

Radio Framework 0.109.0's Yagi beam had a rotator that turned in CompTickRare, on an antenna whose base says
tickerType Never: the game never called it, the beam stayed at north for a month of game time, and nothing reported a
fault (docs/development/radio-hf-planet.md). This reads every ThingDef of ours, with its parents', and every comp class
of ours, and fails when a comp overrides a tick the Def's tickerType never gives.
"""

from __future__ import annotations

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
# Classes at the start of a line: a class inside another (the Yagi's Heard) belongs to its outer one's body.
CLASS = re.compile(r"(?m)^(?:\w+ )*class\s+(\w+)(?:<[^>]*>)?\s*(?:\([^)]*\))?\s*:\s*([\w.]+)")
COMP_CLASS = re.compile(r"compClass\s*=\s*typeof\((\w+)\)")
TICKS = {
    "CompTick": {"Normal"},
    "CompTickInterval": {"Normal"},
    "CompTickRare": {"Rare"},
    "CompTickLong": {"Long"},
}

# Comps whose tick does nothing unless their properties say so: the radio's is a station's only, and a set that stands for a far
# station, a relay or a vehicle's radio is never on a map.
ONLY_WITH = {"CompRadio": "isStation"}


def comp_ticks() -> tuple[dict[str, str], dict[str, set[str]]]:
    """Each properties class to its comp class, and each comp class to the ticks it or its bases override."""
    bases: dict[str, str] = {}
    own: dict[str, set[str]] = {}
    comp_of: dict[str, str] = {}
    for path in sorted((ROOT / "src").rglob("*.cs")):
        if "obj" in path.parts or "bin" in path.parts:
            continue
        text = path.read_text(encoding="utf-8-sig")
        found = list(CLASS.finditer(text))
        for index, match in enumerate(found):
            name, base = match.group(1), match.group(2).split(".")[-1]
            body = text[match.end(): found[index + 1].start() if index + 1 < len(found) else len(text)]
            bases[name] = base
            own[name] = {tick for tick in TICKS if re.search(rf"override\s+void\s+{tick}\s*\(", body)}
            comp = COMP_CLASS.search(body)
            if comp:
                comp_of[name] = comp.group(1)

    def ticks(name: str) -> set[str]:
        all_of: set[str] = set()
        while name in own:
            all_of |= own[name]
            if bases[name] == name:  # Net : Net<Stretch>, two classes of one name; followed by name alone, it never ends.
                break
            name = bases[name]
        return all_of

    return comp_of, {name: ticks(name) for name in own}


def thing_defs() -> list[tuple[Path, ET.Element]]:
    """Every ThingDef in our mods' Defs, abstract ones too."""
    defs = []
    for path in sorted((ROOT / "mods").glob("*/**/Defs/**/*.xml")):
        for node in ET.parse(path).getroot():
            if node.tag == "ThingDef":
                defs.append((path, node))
    return defs


class TickingCompsTick(unittest.TestCase):
    def test_every_comp_that_ticks_is_on_a_thing_that_ticks(self) -> None:
        comp_of, ticks = comp_ticks()
        self.assertIn("CompTickRare", ticks["CompYagi"], "the reader no longer finds the Yagi's tick")
        defs = thing_defs()
        named = {node.get("Name"): node for _, node in defs if node.get("Name")}
        wrong = []
        for path, node in defs:
            if node.get("Abstract", "").lower() == "true":
                continue
            ticker, comps, parent, cut = None, [], node, False
            while parent is not None:
                if ticker is None and parent.find("tickerType") is not None:
                    ticker = (parent.findtext("tickerType") or "").strip()
                holder = parent.find("comps")
                if holder is not None and not cut:
                    comps += list(holder)
                    cut = holder.get("Inherit", "").lower() == "false"
                above = parent.get("ParentName")
                # A parent of the game's own is not read: what it says is unknown, so the Def is left alone.
                if above and above not in named:
                    ticker = ticker or "?"
                parent = named.get(above) if above else None
            ticker = ticker or "Never"
            if ticker == "?":
                continue
            for properties in comps:
                comp = comp_of.get(properties.get("Class", "").split(".")[-1], "")
                if comp in ONLY_WITH and (properties.findtext(ONLY_WITH[comp]) or "").strip().lower() != "true":
                    continue
                needs = ticks.get(comp, set())
                if needs and not any(ticker in TICKS[tick] for tick in needs):
                    wrong.append(f"{node.findtext('defName')} ({path.relative_to(ROOT)}): {comp} overrides {', '.join(sorted(needs))}, "
                                 f"but its tickerType is {ticker}")
        self.assertEqual([], wrong)


if __name__ == "__main__":
    unittest.main()
