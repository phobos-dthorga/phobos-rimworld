"""Draw the F-35B Lightning II's plan from above with Pillow, as the layout reference of our own for her paid body
(docs/development/vehicle-f35b.md, "Art"). Modelled on draw_ac130u_plan.py.

No image generator, photograph, drawing or other author's art is involved: every shape is placed from a published dimension or,
where none was read, from an approximate figure marked as such below. The plans are references only and are never shipped.

    python assets/phobos-vehicles/draw_f35b_plan.py

It writes to assets/phobos-vehicles/references/ (kept off main; drawn again by this script):
  f35b-plan.png          the bare airframe, every door shut, no stores and no pilot: the reference a service is given
  f35b-plan-check.png    the same with her footprint, her eleven stations as her Def places them, and a five-metre bar; never sent
  f35b-plan.record.json  the figures used and each file's SHA-256

Published [P] by Lockheed Martin (product card and fast facts, read by web search on 30 Dec 2026): length 15.6 m, span 10.7 m,
tailplane 6.65 m across, wing area 42.7 m2. Everything else is approximate, by eye from general knowledge of the aircraft, and is for
layout only: the body's width along its length, where the wing sits, its sweep and chords (which come to the published area), the
canopy, the lift fan's doors, the fins and the nozzle.
"""
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'assets/phobos-vehicles/references'
WIDTH, HEIGHT = 1920, 2560        # 3:4, a shape Nano Banana Pro offers; she is 0.69 as wide as long.
FILL = 0.92                       # Her length as a share of the canvas height.
LENGTH, SPAN, TAILPLANE_SPAN, WING_AREA = 15.6, 10.7, 6.65, 42.7   # Published.
SCALE = FILL * HEIGHT / LENGTH    # Pixels a metre.
CELLS_A_METRE = 1.175             # The fleet's scale.

# Approximate, for layout only (metres; "back" is behind the nose; "half" is out from the centre line).
FOREBODY = [(0.0, 0.0), (0.4, 0.14), (1.0, 0.33), (1.8, 0.58), (2.8, 0.83), (4.0, 1.02), (4.6, 1.08)]
BODY = [(4.6, 1.08), (4.75, 1.72), (6.0, 1.86), (9.5, 1.86), (11.4, 1.70), (12.6, 1.42), (13.4, 1.15), (14.0, 0.86)]
RADOME = 1.8                      # The dark nose cap ends here.
CANOPY = (2.5, 5.0, 0.52)         # Front, rear, half width.
FAN_DOOR = (5.35, 7.15, 0.72)     # The lift fan's one big door, shut, hinged at its rear edge.
SMALL_DOORS = (7.35, 8.55, 0.55)  # The two small intake doors behind it, side by side, shut.
WING_ROOT_LE, ROOT_CHORD, TIP_CHORD, TIP_SWEEP = 5.45, 6.40, 1.58, 3.80   # At the centre line; the chords come to the published area.
FLAP_FROM, FLAP_TO, FLAP_DEPTH = 1.95, 4.75, 0.95
TAIL_ROOT, TAIL_LE, TAIL_ROOT_CHORD, TAIL_TIP_CHORD, TAIL_SWEEP = 1.25, 11.95, LENGTH - 11.95, 1.55, 1.75
FIN = [(9.9, 1.32), (12.0, 2.18), (13.55, 2.42), (13.3, 1.95), (13.0, 1.42)]   # One fin, leaning outward: front, tip front, tip rear, back.
NOZZLE = (13.55, 15.0, 0.62, 0.50)   # Front, rear, half width at each.
FOOTPRINT = (3, 7)
STATIONS = {'outer rail': (5.5, -1.2), 'middle pylon': (4.2, -0.7), 'inner pylon': (2.8, -0.2), 'bay roof': (1.1, 0.4), 'bay door': (0.8, 1.4),
            'centreline': (0, -0.4)}   # In cells from her middle, as her Def places them (mods-in-progress).

OUTLINE = (24, 24, 26, 255)
PANEL = (176, 181, 186, 255)
WINGS = (168, 173, 179, 255)
DARKER = (142, 147, 154, 255)
NOSE_CAP = (112, 117, 123, 255)
METAL = (96, 98, 102, 255)
GLASS = (84, 78, 62, 255)         # Her real canopy has a dark golden tint.
WHITE = (255, 255, 255, 255)
MARK = (214, 60, 44, 255)
LINE = 8


def at(half, back):
    top = (HEIGHT - LENGTH * SCALE) / 2
    return WIDTH / 2 + half * SCALE, top + back * SCALE


def shape(draw, points, fill, line=LINE):
    draw.polygon(points, fill=fill)
    draw.line(points + points[:2], fill=OUTLINE, width=line, joint='curve')


def mirrored(draw, outline, fill, line=LINE):
    """A shape symmetric about the centre line, from (back, half) pairs down its right side."""
    right = [at(half, back) for back, half in outline]
    shape(draw, right + [(WIDTH - x, y) for x, y in reversed(right)], fill, line)


def both_sides(draw, corners, fill):
    """One shape on each side, from (back, half) corners of the right one."""
    for side in (-1, 1):
        shape(draw, [at(side * half, back) for back, half in corners], fill)


def wing_edges(half):
    share = half / (SPAN / 2)
    front = WING_ROOT_LE + TIP_SWEEP * share
    return front, front + ROOT_CHORD + (TIP_CHORD - ROOT_CHORD) * share


def airframe(draw):
    tip = SPAN / 2
    # The nozzle first, under everything; then the all-moving tailplanes, which reach past it; then the wing, one piece across.
    front, rear, wide, narrow = NOZZLE
    mirrored(draw, [(front, wide), (rear - 0.25, narrow + 0.03), (rear, narrow - 0.08)], METAL)
    both_sides(draw, [(TAIL_LE, TAIL_ROOT), (TAIL_LE + TAIL_SWEEP, TAILPLANE_SPAN / 2),
                      (TAIL_LE + TAIL_SWEEP + TAIL_TIP_CHORD, TAILPLANE_SPAN / 2), (LENGTH, TAIL_ROOT + 0.25), (LENGTH - 1.2, TAIL_ROOT)], WINGS)
    both_sides(draw, [(wing_edges(0)[0], 0), (wing_edges(tip)[0], tip), (wing_edges(tip)[1], tip), (wing_edges(0)[1], 0)], WINGS)
    for side in (-1, 1):          # The flap at each wing's back edge.
        inner, outer = wing_edges(FLAP_FROM)[1], wing_edges(FLAP_TO)[1]
        draw.line([at(side * FLAP_FROM, inner), at(side * FLAP_FROM, inner - FLAP_DEPTH), at(side * FLAP_TO, outer - FLAP_DEPTH * 0.7),
                   at(side * FLAP_TO, outer)], fill=OUTLINE, width=LINE // 2, joint='curve')
    # The body: a sharp nose widening to the shoulders over the two intakes, a flat broad back, narrowing to the nozzle.
    mirrored(draw, FOREBODY + BODY[1:], PANEL)
    both_sides(draw, [(4.6, 1.08), (4.75, 1.70), (5.05, 1.74), (4.95, 1.10)], OUTLINE)   # The dark mouths of the two intakes, seen edge on.
    cap = [point for point in FOREBODY if point[0] <= RADOME]
    mirrored(draw, cap, NOSE_CAP)
    # The canopy, one smooth bubble; behind it the lift fan's big door and two small doors, all shut.
    front, rear, half = CANOPY
    x0, y0 = at(-half, front)
    x1, y1 = at(half, rear)
    draw.ellipse((x0, y0, x1, y1), fill=GLASS, outline=OUTLINE, width=LINE)
    for front, rear, half in (FAN_DOOR, SMALL_DOORS):
        draw.rounded_rectangle((*at(-half, front), *at(half, rear)), radius=int(0.22 * SCALE), fill=DARKER, outline=OUTLINE, width=LINE // 2)
    draw.line((*at(0, SMALL_DOORS[0]), *at(0, SMALL_DOORS[1])), fill=OUTLINE, width=LINE // 2)
    both_sides(draw, [(back, half) for back, half in FIN], DARKER)


def draw_plan(check):
    image = Image.new('RGBA', (WIDTH, HEIGHT), WHITE)
    draw = ImageDraw.Draw(image)
    airframe(draw)
    if check:
        middle = LENGTH / 2
        wide, long = (cells / CELLS_A_METRE for cells in FOOTPRINT)
        draw.rectangle((*at(-wide / 2, middle - long / 2), *at(wide / 2, middle + long / 2)), outline=MARK, width=5)
        for aside, along in STATIONS.values():
            for side in (-1, 1):
                x, y = at(side * aside / CELLS_A_METRE, middle - along / CELLS_A_METRE)
                draw.ellipse((x - 14, y - 14, x + 14, y + 14), fill=MARK)
        x0, y0 = at(-SPAN / 2, LENGTH - 0.3)
        draw.line((x0, y0, x0 + 5 * SCALE, y0), fill=OUTLINE, width=6)
    return image


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    drawn_area = SPAN * (ROOT_CHORD + TIP_CHORD) / 2
    record = {'made_by': 'assets/phobos-vehicles/draw_f35b_plan.py (Pillow shapes; no generator, no photograph, no other art)',
              'pixels_a_metre': round(SCALE, 2),
              'published': {'length_m': LENGTH, 'span_m': SPAN, 'tailplane_span_m': TAILPLANE_SPAN, 'wing_area_m2': WING_AREA},
              'approximate_for_layout_only': {'body': FOREBODY + BODY, 'canopy': CANOPY, 'fan_door': FAN_DOOR, 'small_doors': SMALL_DOORS,
                                              'wing_root_le_m': WING_ROOT_LE, 'chords_m': [ROOT_CHORD, TIP_CHORD], 'tip_sweep_m': TIP_SWEEP,
                                              'fin': FIN, 'nozzle': NOZZLE},
              'wing_area_drawn_m2': round(drawn_area, 1),
              'cells': {'across': round(SPAN * CELLS_A_METRE, 1), 'long': round(LENGTH * CELLS_A_METRE, 1)},
              'files': {}}
    for name, image in (('f35b-plan.png', draw_plan(False)), ('f35b-plan-check.png', draw_plan(True))):
        target = OUT / name
        image.convert('RGB').save(target)
        record['files'][name] = hashlib.sha256(target.read_bytes()).hexdigest()
        print(f'wrote {target.relative_to(ROOT).as_posix()}')
    print(f"{record['cells']['across']} x {record['cells']['long']} cells; wing {record['wing_area_drawn_m2']} m2 drawn, {WING_AREA} published")
    (OUT / 'f35b-plan.record.json').write_text(json.dumps(record, indent=2), encoding='utf-8')


if __name__ == '__main__':
    main()
