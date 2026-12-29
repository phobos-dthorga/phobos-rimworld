"""Draw the AC-130U Spooky II's plan from above with Pillow, as the layout reference of our own for her paid body
(docs/development/vehicle-ac130u.md, GS34). Modelled on draw_c27j_plan.py.

No image generator, photograph, drawing or other author's art is involved: every shape is placed from a published dimension or,
where none was read, from an approximate figure marked as such below. The plans are references only and are never shipped.

    python assets/phobos-vehicles/draw_ac130u_plan.py

It writes to assets/phobos-vehicles/references/ (kept off main; drawn again by this script):
  ac130u-plan.png         the bare airframe, nacelles ending in bare spinners, no propellers and no guns: the reference a service is given
  ac130u-plan-check.png   the same with the propellers (edge on), the three guns' places, the footprint and a five-metre bar; never sent
  ac130u-plan.record.json the figures used and each file's SHA-256

Published (sources in docs/development/vehicle-ac130u.md, read 29 Dec 2026): length 97 ft 9 in and span 132 ft 7 in (FAS, [S]);
tailplane 52 ft 8 in across (GlobalSecurity, C-130H specifications, [S]); wing area 1,745 sq ft and four-blade propellers 13 ft 6 in
across (Wikipedia, C-130, [S]). Everything else is approximate, by eye from general knowledge of the aircraft, and is for layout only:
the fuselage's width, where the wing sits and its chords (which come to the published area), the engines' and tanks' places, the gear
fairings, the tail's chords, and where the guns stand.
"""
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'assets/phobos-vehicles/references'
WIDTH, HEIGHT = 2560, 1920        # 4:3, the shape Nano Banana Pro offers nearest the aircraft's span to length (1.356).
FILL = 0.92                       # The span as a share of the canvas width.
FOOT = 0.3048
LENGTH = 97.75 * FOOT             # Published.
SPAN = (132 + 7 / 12) * FOOT      # Published.
TAILPLANE_SPAN = (52 + 8 / 12) * FOOT  # Published.
PROPELLER = 13.5 * FOOT           # Published: four blades.
WING_AREA = 1745 * FOOT * FOOT    # Published; the wing below is checked against it.
SCALE = FILL * WIDTH / SPAN       # Pixels a metre.
CELLS_A_METRE = 1.175             # The Osprey's and the C-27J's scale (card gs-scale, 29 Dec 2026).

# Approximate, for layout only (metres; "back" is behind the nose).
FUSELAGE_WIDTH = 4.3
NOSE_ROUND = 3.4                  # The nose rounds over its first metres.
RADOME = 1.7                      # The dark nose cap over the strike radar ends here.
GLAZING = (2.1, 3.7)              # The cockpit glazing, front and rear.
WING_LE = 10.0                    # The wing's leading edge at the root.
CENTRE_HALF = 5.6                 # The constant-chord centre section reaches this far out, then the outer panels taper.
ROOT_CHORD, TIP_CHORD = 4.88, 2.5
TIP_SWEEP = 0.58                  # How far back the tip's leading edge sits: the quarter-chord line is straight.
ENGINES_AT = (4.95, 10.2)         # Each engine's centre line from the aircraft's.
NACELLE_WIDTH, NACELLE_FRONT, NACELLE_REAR = 1.3, 6.6, 12.4
SPINNER, HUB = 0.75, 0.85         # The spinner cone's length and base; the propeller plane is at its base.
EXHAUST = (0.75, 0.55)            # A short dark exhaust behind the wing's trailing edge: width, and how far it shows.
TANK_AT, TANK_WIDTH, TANK_FRONT, TANK_REAR = 7.6, 1.15, 7.9, 15.4   # The fixed fuel tank under each wing, between the engines.
GEAR_FAIRING = (10.4, 17.8, 0.75)  # The main gear fairings: front, rear, and how far each bulges out past the fuselage side.
TAPER_FROM = 18.6                 # The rear fuselage narrows from here, over the loading ramp.
TAIL_END_WIDTH = 1.1
RAMP = (19.0, 24.0)               # The closed ramp's outline across the rear fuselage.
FIN = (20.6, LENGTH - 0.1, 0.5)   # The fin seen from above: front of its fillet, rear and thickness.
TAILPLANE_LE, TAILPLANE_ROOT_CHORD, TAILPLANE_TIP_CHORD, TAILPLANE_SWEEP = 24.2, 4.2, 2.0, 1.4
GUNS = {'25 mm': (5.6, 1.1), '40 mm': (16.9, 1.7), '105 mm': (18.7, 2.2)}   # How far back, and how far each barrel stands out.
FOOTPRINT = (5, 15)               # The Def's planned size in cells (GS2).

OUTLINE = (24, 24, 26, 255)
PANEL = (190, 194, 198, 255)
DARKER = (150, 154, 160, 255)
NOSE_CAP = (92, 96, 102, 255)
GLASS = (70, 82, 96, 255)
WHITE = (255, 255, 255, 255)
MARK = (214, 124, 44, 255)
LINE = 8


def at(across, back):
    """Canvas pixels for a point `across` metres right of the centre line and `back` metres behind the nose."""
    top = (HEIGHT - LENGTH * SCALE) / 2
    return WIDTH / 2 + across * SCALE, top + back * SCALE


def box(draw, left, front, right, rear, fill, radius=0.25):
    (x0, y0), (x1, y1) = at(left, front), at(right, rear)
    draw.rounded_rectangle((x0, y0, x1, y1), radius=int(radius * SCALE), fill=fill, outline=OUTLINE, width=LINE)


def mirrored(draw, right_side, fill):
    """A shape symmetric about the centre line, from its right half (points from front to rear)."""
    left = [(WIDTH - x, y) for x, y in reversed(right_side)]
    draw.polygon(right_side + left, fill=fill, outline=OUTLINE, width=LINE)


def wing_edges(across):
    """The wing's leading and trailing edges, in metres behind the nose, `across` metres out."""
    share = max(0.0, (across - CENTRE_HALF) / (SPAN / 2 - CENTRE_HALF))
    front = WING_LE + TIP_SWEEP * share
    return front, front + ROOT_CHORD + (TIP_CHORD - ROOT_CHORD) * share


def nose_half(back):
    return FUSELAGE_WIDTH / 2 * (1 - (1 - min(back, NOSE_ROUND) / NOSE_ROUND) ** 2) ** 0.5


def airframe(draw):
    half = FUSELAGE_WIDTH / 2
    # Under the wing first: the two fixed fuel tanks and the short exhausts, of which only the ends show.
    for side in (-1, 1):
        x = side * TANK_AT
        box(draw, x - TANK_WIDTH / 2, TANK_FRONT, x + TANK_WIDTH / 2, TANK_REAR, DARKER, radius=TANK_WIDTH / 2)
        for engine in ENGINES_AT:
            rear = wing_edges(engine)[1]
            box(draw, side * engine - EXHAUST[0] / 2, rear - 0.6, side * engine + EXHAUST[0] / 2, rear + EXHAUST[1], NOSE_CAP, radius=0.15)
    # The wing, one piece across.
    points = (0, CENTRE_HALF, SPAN / 2)
    mirrored(draw, [at(x, wing_edges(x)[0]) for x in points] + [at(x, wing_edges(x)[1]) for x in reversed(points)], PANEL)
    # The main gear fairings bulge out from under the fuselage's sides, beneath and behind the wing.
    front, rear, bulge = GEAR_FAIRING
    box(draw, -half - bulge, wing_edges(0)[1] - 0.1, half + bulge, rear, DARKER, radius=0.7)
    # The fuselage: a broad rounded nose, a straight body, a rear narrowing over the ramp to the tail.
    right = [at(0, 0)] + [at(nose_half(NOSE_ROUND * step / 14), NOSE_ROUND * step / 14) for step in range(1, 15)]
    right += [at(half, TAPER_FROM), at(TAIL_END_WIDTH / 2, LENGTH - 0.7), at(TAIL_END_WIDTH * 0.3, LENGTH - 0.3)]
    mirrored(draw, right, PANEL)
    # The dark nose cap, the cockpit glazing, the ramp's outline, the wing's centre section over the roof.
    cap = [at(0, 0)] + [at(nose_half(RADOME * step / 10), RADOME * step / 10) for step in range(1, 11)] + [at(0, RADOME)]
    mirrored(draw, cap, NOSE_CAP)
    box(draw, -half * 0.78, GLAZING[0], half * 0.78, GLAZING[1], GLASS, radius=0.5)
    ramp = [at(half * 0.74, RAMP[0]), at(half * 0.42, RAMP[1])]
    draw.line(ramp + [(WIDTH - x, y) for x, y in reversed(ramp)] + ramp[:1], fill=OUTLINE, width=LINE // 2)
    box(draw, -half * 0.94, WING_LE + 0.05, half * 0.94, WING_LE + ROOT_CHORD - 0.05, PANEL, radius=0.3)
    # The four engines: a nacelle from well ahead of the wing to its middle, a bare spinner cone at its front.
    for x in [side * engine for side in (-1, 1) for engine in ENGINES_AT]:
        box(draw, x - NACELLE_WIDTH / 2, NACELLE_FRONT + SPINNER, x + NACELLE_WIDTH / 2, NACELLE_REAR, DARKER, radius=0.45)
        draw.polygon([at(x - HUB / 2, NACELLE_FRONT + SPINNER), at(x, NACELLE_FRONT), at(x + HUB / 2, NACELLE_FRONT + SPINNER)],
                     fill=PANEL, outline=OUTLINE, width=LINE)
    # The tail: the tailplane low on the fuselage's end, the tall fin over it along the centre line (not a T-tail).
    t = TAILPLANE_SPAN / 2
    root, tip = half * 0.24, TAILPLANE_LE + TAILPLANE_SWEEP
    for side in (-1, 1):
        draw.polygon([at(side * root, TAILPLANE_LE), at(side * t, tip), at(side * t, tip + TAILPLANE_TIP_CHORD),
                      at(side * root, TAILPLANE_LE + TAILPLANE_ROOT_CHORD)], fill=PANEL, outline=OUTLINE, width=LINE)
    fin_front, fin_rear, fin_thick = FIN
    box(draw, -fin_thick / 2, fin_front, fin_thick / 2, fin_rear, DARKER, radius=0.22)


def draw_plan(check):
    image = Image.new('RGBA', (WIDTH, HEIGHT), WHITE)
    draw = ImageDraw.Draw(image)
    airframe(draw)
    if check:
        for x in [side * engine for side in (-1, 1) for engine in ENGINES_AT]:
            # From straight above, a turboprop's propeller turns in an upright plane, so it shows edge on, as a line.
            y = NACELLE_FRONT + SPINNER
            draw.line((*at(x - PROPELLER / 2, y), *at(x + PROPELLER / 2, y)), fill=MARK, width=8)
        for back, reach in GUNS.values():
            draw.line((*at(-FUSELAGE_WIDTH / 2, back), *at(-FUSELAGE_WIDTH / 2 - reach, back)), fill=MARK, width=14)
        wide, long = (cells / CELLS_A_METRE for cells in FOOTPRINT)
        draw.rectangle((*at(-wide / 2, (LENGTH - long) / 2), *at(wide / 2, (LENGTH + long) / 2)), outline=MARK, width=5)
        x0, y0 = at(-SPAN / 2 + 1, LENGTH - 1)
        draw.line((x0, y0, x0 + 5 * SCALE, y0), fill=OUTLINE, width=6)   # Five metres.
    return image


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    drawn_area = 2 * CENTRE_HALF * ROOT_CHORD + (SPAN - 2 * CENTRE_HALF) * (ROOT_CHORD + TIP_CHORD) / 2
    record = {'made_by': 'assets/phobos-vehicles/draw_ac130u_plan.py (Pillow shapes; no generator, no photograph, no other art)',
              'pixels_a_metre': round(SCALE, 2),
              'published': {'length_m': round(LENGTH, 2), 'span_m': round(SPAN, 2), 'tailplane_span_m': round(TAILPLANE_SPAN, 2),
                            'propeller_m': round(PROPELLER, 2), 'wing_area_m2': round(WING_AREA, 1)},
              'approximate_for_layout_only': {'fuselage_width_m': FUSELAGE_WIDTH, 'wing_le_m': WING_LE, 'chords_m': [ROOT_CHORD, TIP_CHORD],
                                              'engines_at_m': ENGINES_AT, 'nacelle_m': [NACELLE_WIDTH, NACELLE_FRONT, NACELLE_REAR],
                                              'tank_m': [TANK_AT, TANK_WIDTH, TANK_FRONT, TANK_REAR], 'gear_fairing_m': GEAR_FAIRING,
                                              'guns_back_and_out_m': GUNS},
              'wing_area_drawn_m2': round(drawn_area, 1),
              'cells': {'across': round(SPAN * CELLS_A_METRE, 1), 'long': round(LENGTH * CELLS_A_METRE, 1)},
              'files': {}}
    for name, image in (('ac130u-plan.png', draw_plan(False)), ('ac130u-plan-check.png', draw_plan(True))):
        target = OUT / name
        image.convert('RGB').save(target)
        record['files'][name] = hashlib.sha256(target.read_bytes()).hexdigest()
        print(f'wrote {target.relative_to(ROOT).as_posix()}')
    print(f"{record['cells']['across']} x {record['cells']['long']} cells; wing {record['wing_area_drawn_m2']} m2 drawn, "
          f"{record['published']['wing_area_m2']} published")
    (OUT / 'ac130u-plan.record.json').write_text(json.dumps(record, indent=2), encoding='utf-8')


if __name__ == '__main__':
    main()
