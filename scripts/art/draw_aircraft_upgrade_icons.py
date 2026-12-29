"""Draw the icons of our aircraft's upgrades and tank protection that are drawn by script, and the titanium plate two of them are made of.

    python scripts/art/draw_aircraft_upgrade_icons.py                  draw them to the art working folder
    python scripts/art/draw_aircraft_upgrade_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 29 Dec 2026, for the owner to revise; docs/development/aircraft-protection.md, slices gp-s4, gp-s2 and gp-s7): icons only,
drawn the same way as the attack runs' and the bomb cradle's, with no graphics card, the same files every time. The titanium plate is the one thing here
that lies in the world, where the rule is a paid picture: it is drawn until the owner answers the card gp-titanium-pictures. Shapes come from icon_shapes.py.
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
TITANIUM = (160, 168, 184)  # a cool grey: titanium plate
SEAT = (96, 108, 78)      # a drab green: the seat in the tub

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
    'TitaniumTubs': "the C-27J's titanium tubs in her upgrade tree (GP19 of docs/development/aircraft-protection.md), a pilot's seat standing in a thick "
                    "welded tub, with a round stopped against its side",
    'HeavyEngineGuards': "the C-27J's heavy engine guards in her upgrade tree (GP19 of docs/development/aircraft-protection.md), a turboprop engine from its "
                         "side with a thick bolted plate cupped beneath it",
    'TitaniumPlate': "the titanium armour plate (GP19 of docs/development/aircraft-protection.md), two bevelled plates lying one on the other, seen from above",
}
WHEN = {'ManualReversion': '29 Dec 2026', 'FuelTankInerting': '29 Dec 2026', 'TitaniumTubs': '30 Dec 2026', 'HeavyEngineGuards': '30 Dec 2026',
        'TitaniumPlate': '30 Dec 2026'}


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


def polygon(d, points, fill, grow=None):
    """A filled shape with the icons' outline round it. <grow> is the same shape's outer edge; without one its edge is drawn thick."""
    s = shapes.SCALE
    scaled = [(x * s, y * s) for x, y in points]
    if grow:
        d.polygon([(x * s, y * s) for x, y in grow], fill=shapes.OUTLINE)
    else:
        d.line(scaled + scaled[:2], fill=shapes.OUTLINE, width=shapes.OUTLINE_PX * 2 * s, joint='curve')
    d.polygon(scaled, fill=shapes.shade(fill, 0))


def titanium_tubs():
    big, d = shapes.canvas()
    s = shapes.SCALE
    # The seat standing in the tub: headrest, back and cushion.
    shapes.block(d, (50, 6, 78, 26), SEAT)
    shapes.block(d, (44, 22, 84, 84), SEAT)
    shapes.block(d, (38, 76, 90, 98), SEAT)
    # The tub cut open: a thick floor and two thick sides leaning out, one shape.
    tub = [(8, 44), (27, 44), (34, 96), (94, 96), (101, 44), (120, 44), (110, 121), (18, 121)]
    polygon(d, tub, TITANIUM)
    d.polygon([(x * s, y * s) for x, y in [(8, 44), (15, 44), (24, 121), (18, 121)]], fill=shapes.shade(TITANIUM, 34))
    d.polygon([(x * s, y * s) for x, y in [(114, 44), (120, 44), (110, 121), (103, 121)]], fill=shapes.shade(TITANIUM, -30))
    # The weld beads where the floor meets each side.
    for x0, y0, x1, y1 in ((20, 121, 34, 96), (108, 121, 94, 96)):
        for step in range(5):
            t = (step + 0.5) / 5
            shapes.disc(d, (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t), 4, PULLEY, lit=False)
    return big


def heavy_engine_guards():
    big, d = shapes.canvas()
    s = shapes.SCALE
    # The propeller, edge on, and its spinner.
    shapes.block(d, (14, 4, 28, 96), GRIP)
    shapes.disc(d, (17, 50), 14, PULLEY)
    # The engine's pod, tapering to its exhaust.
    pod = [(27, 28), (88, 28), (120, 42), (120, 58), (88, 72), (27, 72)]
    polygon(d, pod, STEEL)
    d.polygon([(x * s, y * s) for x, y in [(27, 28), (88, 28), (120, 42), (120, 46), (86, 40), (27, 40)]], fill=shapes.shade(STEEL, 34))
    for x in (46, 70):
        d.rectangle((x * s, 28 * s, (x + 3) * s, 72 * s), fill=shapes.OUTLINE)
    # The plate cupped beneath it: thick, with its bolts.
    plate = [(32, 80), (92, 80), (118, 68), (122, 88), (98, 118), (38, 118), (28, 104)]
    polygon(d, plate, TITANIUM)
    d.polygon([(x * s, y * s) for x, y in [(32, 80), (92, 80), (118, 68), (119, 74), (94, 88), (31, 88)]], fill=shapes.shade(TITANIUM, 36))
    for centre in ((45, 103), (68, 103), (91, 103)):
        shapes.disc(d, centre, 8, PULLEY)
    return big


def titanium_plate():
    big, d = shapes.canvas()
    s = shapes.SCALE

    def plate(x, y, size, light):
        d.rounded_rectangle((x * s, y * s, (x + size) * s, (y + size) * s), radius=9 * s, fill=shapes.OUTLINE)
        x, y, size = x + 4, y + 4, size - 8
        cut = 11
        inner = [(x + cut, y + cut), (x + size - cut, y + cut), (x + size - cut, y + size - cut), (x + cut, y + size - cut)]
        outer = [(x, y), (x + size, y), (x + size, y + size), (x, y + size)]
        # The four bevels, lit from the upper left, and the face between them.
        for i, amount in enumerate((44, -22, -40, 24)):
            j = (i + 1) % 4
            d.polygon([(px * s, py * s) for px, py in (outer[i], outer[j], inner[j], inner[i])], fill=shapes.shade(TITANIUM, amount + light))
        d.polygon([(px * s, py * s) for px, py in inner], fill=shapes.shade(TITANIUM, light))
        return x + cut, y + cut, size - 2 * cut

    plate(24, 24, 100, -26)
    x, y, size = plate(4, 4, 100, 0)
    # Two bands of light across the face, and a bolt hole in each corner.
    for left, width in ((0.20, 0.13), (0.42, 0.05)):
        a, b, lean = x + size * (left + 0.30), x + size * (left + 0.30 + width), size * 0.30
        d.polygon([(a * s, y * s), (b * s, y * s), ((b - lean) * s, (y + size) * s), ((a - lean) * s, (y + size) * s)], fill=shapes.shade(TITANIUM, 26))
    for cx in (x + 8, x + size - 8):
        for cy in (y + 8, y + size - 8):
            r = 5 * s
            d.ellipse((cx * s - r, cy * s - r, cx * s + r, cy * s + r), fill=shapes.OUTLINE)
    return big


ICONS = {'ManualReversion': manual_reversion, 'FuelTankInerting': fuel_tank_inerting, 'TitaniumTubs': titanium_tubs,
         'HeavyEngineGuards': heavy_engine_guards, 'TitaniumPlate': titanium_plate}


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
