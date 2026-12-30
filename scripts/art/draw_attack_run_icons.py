"""Draw the attack run buttons' icons by script: each kind of run, break off, the run's choices and the map view switch; and the picture
an unexploded bomblet lies as.

    python scripts/art/draw_attack_run_icons.py                  draw them to the art working folder
    python scripts/art/draw_attack_run_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 23 Dec 2026, for the owner to revise; docs/development/aircraft-attack-runs.md, slice ar-s1): buttons only,
drawn the same way as the quiet switch's and the systems schematic's, with no graphics card, the same files every time. Shapes come from
icon_shapes.py. The six kinds of slice ar-s2 were added on 28 Dec 2026, each showing the weapon itself, so they are told apart at a glance; the one that points an aircraft coming down, the same day; the heavy bomb and the fuel drums on 29 Dec 2026.
The unexploded bomblet is a stand-in: it lies in the world, where the final picture is the owner's to pick.
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

STEEL = (150, 156, 162)   # the aircraft
ROUND = (226, 170, 64)    # a muted amber: where rounds land
PATH = (120, 196, 220)    # a muted sky blue: the way she flies
STRIKE = (204, 72, 60)    # a muted red: stopped
BOMB = (104, 116, 92)     # a muted olive: what she lets go of
FIRE = (222, 112, 48)     # a muted orange: flame
EARTH = (110, 86, 62)     # a muted brown: the ground

RECORD = """# {name}

{standin}**Drawn by script, no image generator** ({when}), by `scripts/art/draw_attack_run_icons.py`: {what}, drawn at eight times and shrunk
to {size} x {size} px with Lanczos. Drawn by script as the agent's choice, for the owner to revise, to match the other flight buttons drawn so
(the quiet switch, the systems schematic). The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded
corners). No game or other author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""

WHAT = {
    'GunLine': "an attack run's button for a gun line (AR1, AR19), an aircraft seen from above at the lower left with a row of three amber "
               "shell strikes walking away from its nose",
    'BombCradle': "the C-27J's bomb cradle fit in her upgrade tree (RB23 of docs/development/ramp-bombs.md), a great bomb lying in two saddles on a beam with "
                  "rollers beneath",
    'BreakOff': "the Break off button of an attack run (AR12), the row of shell strikes struck through in red and the aircraft's path "
                "turning away from it",
    'RunSettings': "the button for an attack run's choices (AR11, AR19), a short dense row of shell strikes above a long thin one, and "
                   "an arrow coming round again",
    'RunLines': "the map view switch that shows attack runs under way (AR5), a run's line with the bar where the guns open and the "
                "cells its rounds land on",
    'RunRockets': "an attack run's button for rockets (AR20), two rockets side by side flying up and right on their flames",
    'RunBombs': "an attack run's button for plain bombs (AR21), a pair of bombs falling nose down",
    'RunFire': "an attack run's button for fire bombs (AR22), a bomb above a front of flame",
    'RunCluster': "an attack run's button for cluster bombs (AR23), a case open in two halves over an oval of bomblets",
    'RunGuided': "an attack run's button for guided bombs (AR24), a bomb falling into a red aiming ring",
    'RunSeeker': "an attack run's button for missiles that follow a radar (AR25), a missile flying at a dish that is transmitting",
    'RunHeavy': "an attack run's button for a heavy bomb (RB14 of docs/development/ramp-bombs.md), one great bomb falling nose down beneath its small "
                "parachute",
    'RunDrums': "an attack run's button for pallets of fuel drums (RB32 of docs/development/ramp-bombs.md), two drums on a pallet over a front of flame",
    'RunGlideBombs': "the AC-130U's button for her small guided bombs (GS24 of docs/development/aircraft/vehicle-ac130u.md), a slim bomb gliding on its unfolded "
                     "wings toward a red aiming ring",
    'RunRampMissiles': "the AC-130U's button for her ramp missiles (GS25 of docs/development/aircraft/vehicle-ac130u.md), a missile on its flame turning after a "
                       "target that moves",
    'PointDown': "the Put down over here button of an aircraft that is coming down (AR37), its nose lowered toward the ground and its way there",
    'UnexplodedBomblet': "a bomblet from a cluster bomb that did not go off (AR23), a small round bomb with its tail ribbon, half dug into the "
                         "earth",
}

# The day each was drawn where it was not the first, 23 Dec 2026; the size where it is not a button's; and those that only stand in.
WHEN = {name: '28 Dec 2026' for name in ('RunRockets', 'RunBombs', 'RunFire', 'RunCluster', 'RunGuided', 'RunSeeker', 'PointDown', 'UnexplodedBomblet')}
WHEN['RunHeavy'] = WHEN['BombCradle'] = WHEN['RunDrums'] = '29 Dec 2026'
WHEN['RunGlideBombs'] = WHEN['RunRampMissiles'] = '30 Dec 2026'
# Those that are another mod's, and ship with --only: the C-27J's fit and the AC-130U's weapons in D'thorga Vehicles.
ELSEWHERE = {'BombCradle', 'RunGlideBombs', 'RunRampMissiles'}
SIZES = {'UnexplodedBomblet': 64}
STAND_INS = {'UnexplodedBomblet'}


def aircraft(d, nose, size=1.0, down=False):
    """An aircraft seen from above, pointing up and right (down and right with <down>), its nose at <nose>: a body, swept wings and a tail."""
    nx, ny = nose

    def p(along, aside):
        # along: back from the nose down the body; aside: to its right. The body runs down and left at 45 degrees.
        k = 0.7071 * size
        return (nx - along * k + aside * k, ny - (along + aside) * k if down else ny + (along + aside) * k)

    shapes.pipe(d, [p(44, -26), p(22, 0), p(44, 26)], STEEL, width=int(9 * size))     # the wings
    shapes.pipe(d, [p(62, -11), p(56, 0), p(62, 11)], STEEL, width=int(6 * size))     # the tail
    shapes.pipe(d, [p(6, 0), p(60, 0)], STEEL, width=int(12 * size))                  # the body


def strikes(d, points, radius=9):
    for point in points:
        shapes.disc(d, point, radius, ROUND)


def gun_line():
    big, d = shapes.canvas()
    strikes(d, [(76, 52), (94, 34), (112, 16)])
    aircraft(d, (66, 62), size=0.85)
    return big


def break_off():
    big, d = shapes.canvas()
    strikes(d, [(78, 50), (94, 34), (110, 18)])
    shapes.pipe(d, [(70, 20), (118, 62)], STRIKE, width=6)
    # Her path: in from the lower left, then turning away to the upper left.
    shapes.pipe(d, [(14, 114), (44, 84), (44, 44), (30, 26)], PATH, width=7)
    shapes.arrowhead(d, (22, 14), (-8, -12), 16, PATH)
    return big


def run_settings():
    big, d = shapes.canvas()
    strikes(d, [(18, 26), (38, 26), (58, 26), (78, 26)], radius=9)           # short and dense
    strikes(d, [(18, 62), (58, 62), (98, 62)], radius=9)                      # long and thin
    # Round again: a turn back on itself.
    shapes.pipe(d, [(22, 106), (92, 106), (106, 96), (106, 94)], PATH, width=7)
    shapes.arrowhead(d, (106, 78), (0, -1), 16, PATH)
    return big


def run_lines():
    big, d = shapes.canvas()
    # The cells the rounds land on, along the line.
    for x, y in ((62, 38), (82, 18)):
        shapes.block(d, (x, y, x + 26, y + 26), ROUND)
    # The line she flies, and the bar across it where the guns open.
    shapes.pipe(d, [(12, 116), (58, 70)], PATH, width=7)
    shapes.pipe(d, [(30, 62), (66, 98)], PATH, width=7)
    return big


def bomb(d, nose, degrees, length=70, width=20, fill=BOMB, flame=0):
    """A bomb or a rocket, its nose at <nose>, flying the way <degrees> points (0 up, clockwise): body, tail fins and, with <flame>, its fire."""
    a = math.radians(degrees)
    ux, uy = math.sin(a), -math.cos(a)

    def p(back, aside):
        return (nose[0] - ux * back - uy * aside, nose[1] - uy * back + ux * aside)

    if flame:
        shapes.arrowhead(d, p(length + flame + 6, 0), (-ux, -uy), flame + 6, FIRE)
    shapes.pipe(d, [p(length - 4, -width * 0.8), p(length - 18, 0), p(length - 4, width * 0.8)], STEEL, width=6)    # the fins
    shapes.pipe(d, [p(width * 0.5 + 4, 0), p(length - 10, 0)], fill, width=width)                                   # the body
    shapes.pipe(d, [p(20, 0), p(24, 0)], ROUND, width=max(4, width - 10))                                           # its band


def flames(d, box, tongues):
    """A front of flame along the foot of <box>, each tongue as high as its share."""
    left, top, right, foot = box
    step = (right - left) / len(tongues)
    for grow, colour in ((shapes.OUTLINE_PX, shapes.OUTLINE), (0, shapes.shade(FIRE, 0)), (-6, shapes.shade(ROUND, 20))):
        points = [(left - grow, foot + max(0, grow))]
        for i, share in enumerate(tongues):
            x = left + step * i
            high = (foot - top) * share * (1 if grow >= 0 else 0.6)
            points += [(x + step * 0.1 - grow, foot - high * 0.45), (x + step * 0.55, foot - high - grow * 1.4), (x + step * 0.95 + grow, foot - high * 0.35)]
        points.append((right + grow, foot + max(0, grow)))
        d.polygon([(x * shapes.SCALE, y * shapes.SCALE) for x, y in points], fill=colour)


def ring(d, centre, radius, colour, width=7):
    s = shapes.SCALE
    for w, c in ((width + shapes.OUTLINE_PX * 1.6, shapes.OUTLINE), (width, shapes.shade(colour, 0))):
        r = (radius + w / 2) * s
        d.ellipse((centre[0] * s - r, centre[1] * s - r, centre[0] * s + r, centre[1] * s + r), outline=c, width=int(w * s))


def run_rockets():
    big, d = shapes.canvas()
    bomb(d, (86, 12), 45, length=62, width=15, flame=16)
    bomb(d, (118, 44), 45, length=62, width=15, flame=16)
    return big


def run_bombs():
    big, d = shapes.canvas()
    bomb(d, (38, 94), 180, length=78, width=24)
    bomb(d, (90, 118), 180, length=78, width=24)
    return big


def run_fire():
    big, d = shapes.canvas()
    flames(d, (12, 58, 116, 116), [0.55, 0.8, 1.0, 0.8, 0.5])
    bomb(d, (72, 62), 135, length=66, width=20)
    return big


def run_cluster():
    big, d = shapes.canvas()
    shapes.pipe(d, [(24, 40), (48, 16)], BOMB, width=17)        # the case, open in two halves
    shapes.pipe(d, [(80, 16), (104, 40)], BOMB, width=17)
    for at in ((64, 46), (42, 68), (86, 68), (64, 82), (22, 94), (106, 94), (44, 108), (84, 108)):
        shapes.disc(d, at, 10, ROUND)
    return big


def run_guided():
    big, d = shapes.canvas()
    ring(d, (84, 84), 28, STRIKE)
    for a, b in (((84, 42), (84, 50)), ((84, 118), (84, 122)), ((118, 84), (122, 84)), ((46, 84), (50, 84))):
        shapes.pipe(d, [a, b], STRIKE, width=6)
    bomb(d, (84, 84), 135, length=88, width=20)
    return big


def run_glide_bombs():
    big, d = shapes.canvas()
    ring(d, (98, 98), 19, STRIKE, width=6)
    # Its wings, folded out across its back, then the bomb over them.
    shapes.pipe(d, [(22, 78), (46, 46), (78, 22)], STEEL, width=11)
    bomb(d, (90, 90), 135, length=98, width=15)
    return big


def run_ramp_missiles():
    big, d = shapes.canvas()
    # What it is after, and the way that went.
    for at in ((58, 24), (78, 21)):
        shapes.disc(d, at, 6, PATH)
    ring(d, (102, 26), 13, STRIKE, width=6)
    bomb(d, (90, 46), 40, length=72, width=17, flame=20)
    return big


def run_seeker():
    big, d = shapes.canvas()
    # The dish at the lower right, looking up and left, and what it sends.
    shapes.pipe(d, [(104, 118), (104, 100)], STEEL, width=9)
    shapes.pipe(d, [(84, 102), (90, 108), (100, 104), (110, 94), (114, 84), (108, 78)], STEEL, width=8)
    for r in (22, 36):
        s = shapes.SCALE
        box = tuple(v * s for v in (98 - r, 92 - r, 98 + r, 92 + r))
        d.arc(box, 195, 255, fill=shapes.OUTLINE, width=11 * s)
        d.arc(box, 197, 253, fill=shapes.shade(PATH, 0), width=6 * s)
    bomb(d, (62, 58), 135, length=62, width=16, flame=14)
    return big


def run_heavy():
    big, d = shapes.canvas()
    s = shapes.SCALE
    # The small parachute it is drawn out by, its cords, and the bomb, larger than any other button's: fins, a blunt body, a pointed nose, a band.
    for x in (36, 92):
        shapes.pipe(d, [(x, 32), (64, 60)], STEEL, width=4)
    d.chord((24 * s, 2 * s, 104 * s, 66 * s), 180, 360, fill=shapes.OUTLINE)
    d.chord((30 * s, 8 * s, 98 * s, 54 * s), 180, 360, fill=shapes.shade(PATH, 0))
    shapes.pipe(d, [(34, 58), (50, 68), (78, 68), (94, 58)], STEEL, width=8)
    for grow, colour in ((shapes.OUTLINE_PX, shapes.OUTLINE), (0, shapes.shade(BOMB, 0))):
        points = [(46 - grow, 58 - grow), (82 + grow, 58 - grow), (82 + grow, 98), (72 + grow * 0.7, 114), (64, 121 + grow * 0.7), (56 - grow * 0.7, 114), (46 - grow, 98)]
        d.polygon([(x * s, y * s) for x, y in points], fill=colour)
    d.rectangle((46 * s, 84 * s, 82 * s, 92 * s), fill=shapes.shade(ROUND, 0))
    return big


def run_drums():
    big, d = shapes.canvas()
    flames(d, (10, 74, 118, 118), [0.6, 0.9, 1.0, 0.85, 0.6])
    # The pallet, and two drums on it with their hoops.
    shapes.pipe(d, [(18, 72), (110, 72)], EARTH, width=10)
    for left in (24, 68):
        shapes.block(d, (left, 14, left + 36, 64), STRIKE)
        for y in (30, 48):
            shapes.pipe(d, [(left + 3, y), (left + 33, y)], STEEL, width=3)
    return big


def bomb_cradle():
    big, d = shapes.canvas()
    s = shapes.SCALE
    # The bomb lying on its side in the cradle: tail fins, a long body with a band, a blunt nose.
    shapes.pipe(d, [(18, 30), (30, 48), (18, 66)], STEEL, width=8)
    for grow, colour in ((shapes.OUTLINE_PX, shapes.OUTLINE), (0, shapes.shade(BOMB, 0))):
        points = [(22 - grow, 32 - grow), (92, 32 - grow), (108 + grow * 0.7, 40), (116 + grow, 48), (108 + grow * 0.7, 56), (92, 64 + grow), (22 - grow, 64 + grow)]
        d.polygon([(x * s, y * s) for x, y in points], fill=colour)
    d.rectangle((78 * s, 32 * s, 86 * s, 64 * s), fill=shapes.shade(ROUND, 0))
    # Two saddles, the beam they stand on, and the rollers beneath it.
    for x in (36, 92):
        shapes.block(d, (x - 9, 60, x + 9, 86), STEEL)
    shapes.pipe(d, [(16, 88), (112, 88)], STEEL, width=14)
    for x in (22, 43, 64, 85, 106):
        shapes.disc(d, (x, 107), 9, PATH)
    return big


def point_down():
    big, d = shapes.canvas()
    shapes.block(d, (8, 100, 120, 120), EARTH)                                     # the ground
    shapes.pipe(d, [(68, 64), (84, 80)], PATH, width=7)                            # the way down to it
    shapes.arrowhead(d, (98, 94), (12, 12), 18, PATH)
    aircraft(d, (60, 56), size=0.82, down=True)
    return big


def unexploded_bomblet():
    big, d = shapes.canvas()
    shapes.pipe(d, [(72, 40), (88, 24), (84, 10), (102, 8)], STRIKE, width=8)     # its ribbon
    shapes.disc(d, (58, 62), 32, BOMB)
    shapes.pipe(d, [(38, 52), (78, 74)], ROUND, width=7)                           # its band
    # The earth it lies in, over its lower part.
    s = shapes.SCALE
    d.ellipse((14 * s, 76 * s, 112 * s, 116 * s), fill=shapes.OUTLINE)
    d.ellipse((19 * s, 81 * s, 107 * s, 111 * s), fill=shapes.shade(EARTH, 0))
    return big


ICONS = {'GunLine': gun_line, 'BreakOff': break_off, 'RunSettings': run_settings, 'RunLines': run_lines, 'RunRockets': run_rockets,
         'RunBombs': run_bombs, 'RunFire': run_fire, 'RunCluster': run_cluster, 'RunGuided': run_guided, 'RunSeeker': run_seeker, 'RunHeavy': run_heavy,
         'RunDrums': run_drums,
         'RunGlideBombs': run_glide_bombs, 'RunRampMissiles': run_ramp_missiles, 'BombCradle': bomb_cradle, 'PointDown': point_down, 'UnexplodedBomblet': unexploded_bomblet}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    parser.add_argument('--only', choices=sorted(ICONS), help='draw this one alone')
    args = parser.parse_args(argv)
    for name, draw in ICONS.items():
        if args.only != name if args.only else args.ship and name in ELSEWHERE:
            continue
        size = SIZES.get(name, shapes.SIZE)
        standin = "**A stand-in**, until the owner picks a picture for it.\n\n" if name in STAND_INS else ''
        record = RECORD.format(name=name, what=WHAT[name], when=WHEN.get(name, '23 Dec 2026'), size=size, standin=standin)
        shapes.ship(draw(), art_paths.work('attack-run-icons'), name, art_paths, record, args.ship, size=(size, size))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
