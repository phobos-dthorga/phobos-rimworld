#!/usr/bin/env python3
"""check-gun-labels: every gun button of ours says its calibre (the owner's ask, 8 Dec 2026).

A vehicle gun's button shows the turret's `gizmoLabel` where the vehicle or the upgrade that adds it gives one, else the turret
Def's own label (Vehicle Framework). Players chose between guns they could not tell apart: the Osprey's two ramp guns both read
"Ramp gun". This reads every Vehicle Framework turret Def in our mods, and every place one is put on a vehicle (a vehicle's turret
list, an upgrade's turret list), and fails when the label a player sees names no calibre.

A turret that fires no projectile of a calibre (smoke dischargers, a jammer) is left out by naming it in IGNORED, with the reason.
"""
from __future__ import annotations

import argparse
import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

# A calibre as players read it: "7.62 mm", "7.62x51mm", ".50", "30 mm", "40mm", "12.7x108mm", ".50 cal", "20 gauge".
CALIBRE = re.compile(r"(\d+(\.\d+)?\s?(mm|x\d+)|(^|[\s(,])\.\d{2,3}\b|\d+\s?gauge|\bcal(ibre)?\b)", re.IGNORECASE)

# Turret Defs whose buttons need no calibre, each with its reason.
IGNORED: dict[str, str] = {
    "PhobosTurret_SmokeDischarger": "fires smoke grenades to hide the truck, not at a target: no calibre to choose by",
}


def turret_defs(files: list[Path]) -> dict[str, tuple[str, Path]]:
    """Every Vehicle Framework turret Def in the files: defName -> (label, file). Abstract parents are skipped."""
    found: dict[str, tuple[str, Path]] = {}
    for path in files:
        root = parse(path)
        if root is None:
            continue
        for node in root:
            if node.tag != "Vehicles.VehicleTurretDef" or node.get("Abstract", "").lower() == "true":
                continue
            name = (node.findtext("defName") or "").strip()
            if name:
                found[name] = ((node.findtext("label") or "").strip(), path)
    return found


def placements(files: list[Path]) -> list[tuple[str, str | None, Path]]:
    """Every place a turret is put on a vehicle: (turret defName, gizmoLabel or None, file).

    A turret entry is any list item with a <def> child naming a turret and sitting under a <turrets> list, as both a vehicle's
    CompProperties_VehicleTurrets and a TurretUpgrade write it."""
    out: list[tuple[str, str | None, Path]] = []
    for path in files:
        root = parse(path)
        if root is None:
            continue
        for turrets in root.iter("turrets"):
            for item in turrets.findall("li"):
                name = (item.findtext("def") or "").strip()
                if name:
                    label = item.findtext("gizmoLabel")
                    out.append((name, label.strip() if label is not None else None, path))
    return out


def parse(path: Path) -> ET.Element | None:
    try:
        return ET.parse(path).getroot()
    except ET.ParseError:
        return None  # the layout check reports broken XML; this one has nothing to read


def problems(root: Path) -> list[str]:
    files = sorted((root / "mods").glob("*/**/Defs/**/*.xml"))
    defs = turret_defs(files)
    found: list[str] = []
    placed: set[str] = set()
    for name, gizmo, path in placements(files):
        if name not in defs or name in IGNORED:
            continue  # another author's turret, or one named as needing no calibre
        placed.add(name)
        shown = gizmo if gizmo is not None else defs[name][0]
        if not CALIBRE.search(shown):
            where = "its gizmoLabel" if gizmo is not None else f"its turret's label ({defs[name][1].relative_to(root).as_posix()})"
            found.append(f"{path.relative_to(root).as_posix()}: {name}'s button reads \"{shown}\", with no calibre; put one in {where}")
    # A turret Def never placed still gets its own label checked: an author's vehicle may place it.
    for name, (label, path) in sorted(defs.items()):
        if name not in placed and name not in IGNORED and not CALIBRE.search(label):
            found.append(f"{path.relative_to(root).as_posix()}: {name}'s label \"{label}\" names no calibre")
    return found


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--root", type=Path, default=ROOT, help="the repository (default: this one)")
    args = parser.parse_args(argv)
    found = problems(args.root)
    for line in found:
        print(line)
    print(f"Gun labels: {len(found)} problem(s).")
    return 1 if found else 0


if __name__ == "__main__":
    sys.exit(main())
