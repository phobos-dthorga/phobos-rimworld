"""Draw the plans of the strategic submarine's first two build stages with Pillow, as layout references of our own for the paid pictures
(requests/hull-stages-paid.json; docs/development/strategic-submarine-yard.md, "Her stages"). Modelled on phobos-vehicles' draw_c27j_plan.py.

No image generator, photograph or other author's art is involved. The plans are references only and are never shipped.

    python assets/phobos-submarines/draw_stage_plans.py

It writes to assets/phobos-submarines/references/ (kept off main; drawn again by this script):
  hull-stage-1-plan.png     her keel blocks and one ring: the layout reference stage 1's request sends
  hull-stage-2-plan.png     her two long pressure hulls and the shorter one between them: stage 2's
  hull-stage-plans-check.png  both with her finished outline over them in red; to look at, never sent
  hull-stage-plans.record.json  the figures used and each file's SHA-256

Each plan has the canvas of her finished hull's original (hull-outside, try 1: 3840 by 1280, bow at the right), so a stage's picture can go
through the very transform that made her shipped picture, and each stage lies where the next one will. Everything drawn is checked to lie
inside her shipped outline: what a later stage covers must not stick out of it.

What is counted comes from her stage bills (HerParts.xml): six keel block sets of two; two of her eighteen pressure hull sections at stage 1,
the other sixteen and eight bulkhead rings at stage 2. The rings stand where her plan (HerPlan.xml) has its bulkheads: three across each
main hull, two in the middle. The hulls' widths are her plan's too (eight, five and eight cells). The rest is by eye, for layout only.
"""
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'assets/phobos-submarines/references'
SHIPPED = ROOT / 'mods/PhobosSubmarines/Common/Textures/Phobos/Submarines/Hull/Hull_north.png'
WIDTH, HEIGHT = 3840, 1280          # Her original's canvas: the most the service draws at 3 to 1.
SHARP = 2                           # Drawn at twice the size and brought down, for smooth edges.

# How ship_submarine_hull.py laid her original on her shipped canvas (its Hull.transform.json, 20 Dec 2026), after turning it bow up.
SCALE, OFFSET = 1.5126050420168067, (-344, 47)

MIDDLE = 649                        # Her centre line on the canvas.
BEAM = 774                          # Her casing's width amidships, outline included.
PLAN_WIDTHS = (8, 5, 8)             # Her plan's cells across: port hull, middle, starboard hull.
CASING_GAP, INNER_GAP = 26, 4        # What each main hull leaves to her casing on its outer side, and to the middle on its inner.
SECTIONS = 9                        # In each main hull.
FLAT = (900, 3402)                  # The main hulls' straight part, stern to bow.
STERN_END, BOW_END = 150, 150       # The rounded ends' depth.
RINGS_AT = (1, 4, 7)                # The section joints her plan's bulkheads fall nearest.
CENTRE_FLAT, CENTRE_ENDS = (960, 2440), 70  # The hull between them: her control room and what lies aft of it. Ahead of it the tubes will stand.
CENTRE_RINGS = (1420, 2440)
LAID_SECTIONS = (2, 4)              # The two sections stage 1 lays down, as joints from the stern: they rest on two sets of blocks.
STATIONS = 6                        # Sets of keel blocks, a block under each main hull.
BLOCK = (112, 300)                  # Along her and across her: a little wider than the hull on it, so its ends show.

OUTLINE, LINE = (12, 12, 14), 9
STEEL, STEEL_LIGHT, STEEL_DARK = (104, 115, 111), (128, 140, 135), (78, 87, 84)   # The grey-green of her structure's pieces.
RING = (142, 152, 147)
IRON, TIMBER, TIMBER_DARK = (72, 76, 80), (128, 92, 58), (96, 68, 42)
WHITE = (255, 255, 255)


def lanes():
    """Each hull's top and bottom on the canvas: port, middle, starboard."""
    cell = BEAM / sum(PLAN_WIDTHS)
    edge = MIDDLE - BEAM / 2
    port = (edge + CASING_GAP, edge + PLAN_WIDTHS[0] * cell - INNER_GAP)
    starboard = (2 * MIDDLE - port[1], 2 * MIDDLE - port[0])
    return port, (port[1] - LINE, starboard[0] + LINE), starboard


def joint(n):
    """A main hull's n-th section joint, 0 at the stern."""
    return FLAT[0] + n * (FLAT[1] - FLAT[0]) / SECTIONS


class Plan:
    def __init__(self):
        self.image = Image.new('RGB', (WIDTH * SHARP, HEIGHT * SHARP), WHITE)
        self.draw = ImageDraw.Draw(self.image)

    @staticmethod
    def _up(box):
        return [round(v * SHARP) for v in box]

    def box(self, box, fill, line=LINE, radius=6):
        self.draw.rounded_rectangle(self._up(box), radius * SHARP, fill=fill, outline=OUTLINE, width=line * SHARP)

    def strip(self, box, fill):
        self.draw.rectangle(self._up(box), fill=fill)

    def rule(self, x0, y0, x1, y1, width=5, fill=OUTLINE):
        self.draw.line(self._up((x0, y0, x1, y1)), fill=fill, width=width * SHARP)

    def round_end(self, x, lane, depth, fill):
        """A hull's rounded end, `depth` long, drawn whole: the barrel laid over it covers its inner half."""
        self.draw.ellipse(self._up((x - depth, lane[0], x + depth, lane[1])), fill=fill, outline=OUTLINE, width=LINE * SHARP)

    def barrel(self, x0, x1, lane):
        """A round hull lying along the canvas, lit from the top edge: a lighter band above its middle, a darker one along its lower side."""
        top, bottom = lane
        deep = bottom - top
        self.box((x0, top, x1, bottom), STEEL, radius=2)
        self.strip((x0 + LINE, top + 0.22 * deep, x1 - LINE, top + 0.44 * deep), STEEL_LIGHT)
        self.strip((x0 + LINE, top + 0.80 * deep, x1 - LINE, bottom - LINE), STEEL_DARK)

    def ring(self, x, lane, half=17, out=5):
        self.box((x - half, lane[0] - out, x + half, lane[1] + out), RING, radius=4)

    def block(self, x, y):
        """A keel block: a steel box with a cap of three thick timbers across her."""
        half_along, half_across = BLOCK[0] / 2, BLOCK[1] / 2
        self.box((x - half_along, y - half_across, x + half_along, y + half_across), IRON)
        cap = (x - half_along + 16, y - half_across + 26, x + half_along - 16, y + half_across - 26)
        self.box(cap, TIMBER, line=6, radius=3)
        third = (cap[2] - cap[0]) / 3
        for n in (1, 2):
            self.rule(cap[0] + n * third, cap[1], cap[0] + n * third, cap[3], fill=TIMBER_DARK)

    def blocks(self):
        port, _, starboard = lanes()
        for n in range(STATIONS):
            x = FLAT[0] + (n + 0.5) * (FLAT[1] - FLAT[0]) / STATIONS
            for lane in (port, starboard):
                self.block(x, sum(lane) / 2)

    def done(self):
        return self.image.resize((WIDTH, HEIGHT), Image.LANCZOS)


def stage_one():
    plan = Plan()
    plan.blocks()
    port, _, _ = lanes()
    first, last = LAID_SECTIONS
    plan.barrel(joint(first), joint(last), port)
    plan.rule(joint(first + 1), port[0], joint(first + 1), port[1])
    for x, inwards in ((joint(first), 1), (joint(last), -1)):  # The bare cut rims, waiting for the next sections.
        plan.box((min(x, x + inwards * 26), port[0], max(x, x + inwards * 26), port[1]), RING, radius=2)
    return plan.done()


def stage_two():
    plan = Plan()
    plan.blocks()
    port, middle, starboard = lanes()
    for x in CENTRE_FLAT:
        plan.round_end(x, middle, CENTRE_ENDS, STEEL)
    plan.barrel(*CENTRE_FLAT, middle)
    for x in CENTRE_RINGS:
        plan.ring(x, middle, out=0)
    for lane in (port, starboard):
        plan.round_end(FLAT[0], lane, STERN_END, STEEL)
        plan.round_end(FLAT[1], lane, BOW_END, STEEL)
        plan.barrel(*FLAT, lane)
        for n in range(1, SECTIONS):
            if n in RINGS_AT:
                plan.ring(joint(n), lane)
            else:
                plan.rule(joint(n), lane[0], joint(n), lane[1])
    return plan.done()


def her_shape():
    """Her finished shape on the plans' canvas, white where she is, read back from her shipped picture."""
    shipped = Image.open(SHIPPED).getchannel('A')
    # Image.transform asks where each canvas point lies on the shipped picture: across her is its x, along her from the bow its y.
    back = (0, SCALE, OFFSET[0], -SCALE, 0, SCALE * (WIDTH - 1) + OFFSET[1])
    return shipped.transform((WIDTH, HEIGHT), Image.AFFINE, back, Image.BILINEAR).point(lambda a: 255 if a > 127 else 0)


def sticks_out(plan, shape):
    """How many of a plan's drawn pixels lie outside her finished shape."""
    from PIL import ImageChops
    drawn = plan.convert('L').point(lambda v: 255 if v < 250 else 0)
    return ImageChops.subtract(drawn, shape).histogram()[255]


def main():
    from PIL import ImageChops, ImageFilter
    OUT.mkdir(parents=True, exist_ok=True)
    shape = her_shape()
    edge = ImageChops.subtract(shape.filter(ImageFilter.MaxFilter(7)), shape)
    plans = {'hull-stage-1-plan.png': stage_one(), 'hull-stage-2-plan.png': stage_two()}
    check = Image.new('RGB', (WIDTH, HEIGHT * len(plans)), WHITE)
    for n, (name, plan) in enumerate(plans.items()):
        if out := sticks_out(plan, shape):
            raise SystemExit(f'{name}: {out} pixels lie outside her finished outline, so the next stages would not cover them')
        plan.save(OUT / name, optimize=True)
        seen = plan.copy()
        seen.paste((210, 40, 40), mask=edge)
        check.paste(seen, (0, n * HEIGHT))
    check.save(OUT / 'hull-stage-plans-check.png', optimize=True)
    record = {
        'made_by': 'assets/phobos-submarines/draw_stage_plans.py (Pillow shapes; no generator, no photograph, no other art)',
        'canvas': [WIDTH, HEIGHT],
        'counted': {'keel_blocks': STATIONS * 2, 'sections_a_hull': SECTIONS, 'sections_at_stage_1': LAID_SECTIONS[1] - LAID_SECTIONS[0],
                    'bulkhead_rings': 2 * len(RINGS_AT) + len(CENTRE_RINGS)},
        'measured_against': SHIPPED.relative_to(ROOT).as_posix(),
        'files': {name: hashlib.sha256((OUT / name).read_bytes()).hexdigest() for name in (*plans, 'hull-stage-plans-check.png')},
    }
    (OUT / 'hull-stage-plans.record.json').write_text(json.dumps(record, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(record, indent=2))


if __name__ == '__main__':
    main()
