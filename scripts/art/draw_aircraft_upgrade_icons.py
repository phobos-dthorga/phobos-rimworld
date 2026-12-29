"""Draw the icons of our aircraft's upgrades and tank protection that are drawn by script.

    python scripts/art/draw_aircraft_upgrade_icons.py                  draw them to the art working folder
    python scripts/art/draw_aircraft_upgrade_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 29 Dec 2026, for the owner to revise; docs/development/aircraft-protection.md, slices gp-s4 and gp-s2): icons only, drawn the
same way as the attack runs' and the bomb cradle's, with no graphics card, the same files every time. Shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

STEEL = (150, 156, 162)   # the fin, and the control column
CABLE = (120, 196, 220)   # a muted sky blue: the cables
PULLEY = (226, 170, 64)   # a muted amber: the pulleys
GRIP = (92, 98, 106)      # a darker steel: the wheel's grips
FUEL = (206, 126, 48)     # a muted orange: the fuel in the tank
GAS = (150, 206, 226)     # a pale blue: the nitrogen over it

RECORD = """# {name}

**Drawn by script, no image generator** ({when}), by `scripts/art/draw_aircraft_upgrade_icons.py`: {what}, drawn at eight times and shrunk
to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the other aircraft icons drawn so (the
attack runs', the bomb cradle's). The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No game or
other author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""

WHAT = {
    'ManualReversion': "the C-27J's cable controls in her upgrade tree (GP17 of docs/development/aircraft-protection.md), a pilot's control column whose "
                       "two cables run round pulleys to the tail's rudder",
    'FuelTankInerting': "the nitrogen inerting system in the fittings window (GP15 of docs/development/aircraft-protection.md), a filter canister whose "
                        "pipe fills the space above the fuel in a tank cut open to show both",
}
WHEN = {'ManualReversion': '29 Dec 2026', 'FuelTankInerting': '29 Dec 2026'}


def manual_reversion():
    big, d = shapes.canvas()
    s = shapes.SCALE
    # The two cables: from the column's foot round the pulleys, and up to the rudder.
    shapes.pipe(d, [(32, 86), (66, 86), (106, 62)], CABLE, width=5)
    shapes.pipe(d, [(32, 112), (84, 112), (112, 66)], CABLE, width=5)
    # The tail from its side: the fixed fin, swept back, and the rudder hinged behind it.
    for grow, colour in ((shapes.OUTLINE_PX, shapes.OUTLINE), (0, shapes.shade(STEEL, 0))):
        fin = [(60 - grow * 1.5, 66 + grow), (86 - grow, 8 - grow), (100 + grow * 0.4, 8 - grow), (100 + grow * 0.4, 66 + grow)]
        d.polygon([(x * s, y * s) for x, y in fin], fill=colour)
    d.polygon([(x * s, y * s) for x, y in [(60, 66), (86, 8), (90, 8), (68, 66)]], fill=shapes.shade(STEEL, 30))
    shapes.block(d, (98, 4, 122, 72), PULLEY)
    # The pulleys, where the cables turn.
    shapes.disc(d, (66, 86), 11, STEEL)
    shapes.disc(d, (84, 111), 11, STEEL)
    # The control column, and its wheel: two grips joined by a bar, with its hub.
    shapes.pipe(d, [(32, 114), (32, 40)], STEEL, width=11)
    shapes.pipe(d, [(11, 40), (53, 40)], GRIP, width=9)
    shapes.pipe(d, [(11, 40), (11, 16)], GRIP, width=9)
    shapes.pipe(d, [(53, 40), (53, 16)], GRIP, width=9)
    shapes.disc(d, (32, 40), 10, PULLEY)
    return big


def fuel_tank_inerting():
    big, d = shapes.canvas()
    s = shapes.SCALE
    # The tank, cut open: nitrogen above, fuel below.
    d.rounded_rectangle((6 * s, 58 * s, 122 * s, 124 * s), radius=16 * s, fill=shapes.OUTLINE)
    d.rounded_rectangle((11 * s, 63 * s, 117 * s, 119 * s), radius=12 * s, fill=shapes.shade(STEEL, 0))
    d.rounded_rectangle((18 * s, 69 * s, 110 * s, 113 * s), radius=7 * s, fill=shapes.OUTLINE)
    d.rounded_rectangle((22 * s, 73 * s, 106 * s, 109 * s), radius=4 * s, fill=shapes.shade(FUEL, 0))
    d.rounded_rectangle((22 * s, 73 * s, 106 * s, 93 * s), radius=4 * s, fill=shapes.shade(GAS, 0))
    d.rectangle((22 * s, 86 * s, 106 * s, 93 * s), fill=shapes.shade(GAS, 0))
    d.rectangle((22 * s, 91 * s, 106 * s, 95 * s), fill=shapes.OUTLINE)
    # The pipe down from the filter, ending in the gas.
    shapes.pipe(d, [(84, 22), (108, 22), (108, 44), (64, 44), (64, 66)], GAS, width=7)
    shapes.arrowhead(d, (64, 86), (0, 1), 13, GAS)
    # The filter: a canister on its side with two bands and its air inlet.
    shapes.pipe(d, [(4, 22), (24, 22)], GRIP, width=7)
    d.rounded_rectangle((14 * s, 4 * s, 92 * s, 40 * s), radius=12 * s, fill=shapes.OUTLINE)
    d.rounded_rectangle((19 * s, 9 * s, 87 * s, 35 * s), radius=8 * s, fill=shapes.shade(STEEL, 0))
    d.rounded_rectangle((19 * s, 9 * s, 87 * s, 18 * s), radius=8 * s, fill=shapes.shade(STEEL, 32))
    for x in (33, 66):
        d.rectangle((x * s, 7 * s, (x + 8) * s, 37 * s), fill=shapes.OUTLINE)
        d.rectangle(((x + 2) * s, 9 * s, (x + 6) * s, 35 * s), fill=shapes.shade(PULLEY, 0))
    return big


ICONS = {'ManualReversion': manual_reversion, 'FuelTankInerting': fuel_tank_inerting}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    parser.add_argument('--only', choices=sorted(ICONS), help='draw this one alone')
    args = parser.parse_args(argv)
    for name, draw in ICONS.items():
        if args.only and args.only != name:
            continue
        record = RECORD.format(name=name, what=WHAT[name], when=WHEN[name])
        shapes.ship(draw(), art_paths.work('aircraft-upgrade-icons'), name, art_paths, record, args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
