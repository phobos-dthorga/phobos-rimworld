"""Draws the flat plans that the rotary kiln's and the blast furnace's paid pictures are made to (huge-pictures.md, HM92).

    python assets/phobos-chemistry/draw_huge_plans.py

One plan for each unit, in plain shapes on white, and from it a plan of each part cut out at the same scale, so that parts bought apart still
belong to one whole. They go to the paid service as layout references with a named role, and are never shipped. Written to
assets/phobos-chemistry/references/ (ignored: this script draws them again). Places are in cells, from the upper left corner of the plan.
"""
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
OUT = HERE / 'references'
CELL = 128
INK = (20, 20, 22)
CONCRETE, STEEL, DARK, GREEN = (206, 202, 192), (150, 154, 158), (84, 88, 94), (78, 104, 78)
BRICK, CREAM, BRIGHT, BLACK, SAND = (158, 82, 58), (226, 206, 164), (200, 206, 212), (34, 34, 38), (196, 170, 120)


class Plan:
    def __init__(self, wide, high, cell=CELL):
        self.cell = cell
        self.picture = Image.new('RGB', (round(wide * cell), round(high * cell)), 'white')
        self.d = ImageDraw.Draw(self.picture)

    def _at(self, *cells):
        return [c * self.cell for c in cells]

    def box(self, x0, y0, x1, y1, colour, round_=0.0):
        self.d.rounded_rectangle(self._at(x0, y0, x1, y1), round_ * self.cell, fill=colour, outline=INK, width=5)

    def disc(self, x, y, r, colour):
        self.d.ellipse(self._at(x - r, y - r, x + r, y + r), fill=colour, outline=INK, width=5)

    def line(self, x0, y0, x1, y1, wide, colour):
        self.d.line(self._at(x0, y0, x1, y1), fill=INK, width=round(wide * self.cell) + 10)
        self.d.line(self._at(x0, y0, x1, y1), fill=colour, width=round(wide * self.cell))

    def save(self, name):
        OUT.mkdir(exist_ok=True)
        self.picture.save(OUT / f'{name}.png')
        print(OUT / f'{name}.png', self.picture.size)


# ---- The rotary kiln, 30 by 4, lying from left (cold end) to right (hot end). Its shell is 2.4 cells across, its middle 2 cells down.

def shell(p, x, y=0.8):
    p.box(x, y, x + 3, y + 2.4, STEEL)
    p.d.rectangle(p._at(x + 0.02, y + 0.45, x + 2.98, y + 1.0), fill=BRIGHT)


def tyre(p, x, y=0.0):
    p.box(x, y + 0.1, x + 1.6, y + 0.75, CONCRETE)
    p.box(x, y + 3.25, x + 1.6, y + 3.9, CONCRETE)
    p.box(x + 0.35, y + 0.3, x + 1.25, y + 0.7, DARK, 0.1)
    p.box(x + 0.35, y + 3.3, x + 1.25, y + 3.7, DARK, 0.1)
    p.box(x + 0.3, y + 0.55, x + 1.3, y + 3.45, BRIGHT)


def gear(p, x, y=0.0):
    p.box(x + 0.4, y + 0.5, x + 1.2, y + 3.0, DARK)
    for k in range(13):
        p.d.line(p._at(x + 0.42, y + 0.6 + k * 0.19, x + 1.18, y + 0.6 + k * 0.19), fill=INK, width=4)
    p.box(x, y + 2.95, x + 2.4, y + 3.95, CONCRETE)
    p.box(x + 0.4, y + 2.9, x + 1.2, y + 3.6, STEEL, 0.05)
    p.box(x + 1.35, y + 3.1, x + 2.3, y + 3.7, GREEN, 0.15)


def cold_end(p, x, y=0.0):
    p.box(x, y + 0.05, x + 4, y + 3.95, CONCRETE)
    p.box(x + 0.3, y + 0.4, x + 3.1, y + 3.6, BRICK)
    p.box(x + 3.1, y + 0.7, x + 4, y + 3.3, STEEL)
    p.disc(x + 1.2, y + 1.3, 0.7, STEEL)
    p.disc(x + 1.2, y + 1.3, 0.45, BLACK)
    p.box(x + 1.6, y + 2.3, x + 2.7, y + 3.3, GREEN)
    p.box(x + 1.8, y + 2.5, x + 2.5, y + 3.1, BLACK)


def hot_end(p, x, y=0.0):
    p.box(x, y + 0.05, x + 4, y + 3.95, CONCRETE)
    p.box(x, y + 0.6, x + 2.5, y + 3.4, STEEL)
    p.box(x + 0.4, y + 0.9, x + 2.2, y + 3.1, CREAM)
    p.line(x + 2.2, y + 2, x + 3.7, y + 2, 0.35, BRIGHT)
    p.disc(x + 3.3, y + 1.0, 0.45, DARK)
    p.box(x + 2.8, y + 2.7, x + 3.7, y + 3.5, GREEN)


KILN = [('shell', shell, 3, 2.4, dict(y=0)), ('tyre', tyre, 1.6, 4, {}), ('gear', gear, 2.4, 4, {}), ('cold-end', cold_end, 4, 4, {}), ('hot-end', hot_end, 4, 4, {})]


def kiln():
    p = Plan(30, 4, 96)
    for k in range(8):
        shell(p, 3.2 + k * 3)
    for x in (6, 14.2, 22.4):
        tyre(p, x)
    gear(p, 16.6)
    cold_end(p, 0)
    hot_end(p, 26)
    p.save('kiln-plan')
    for name, draw, wide, high, more in KILN:
        part = Plan(wide + 0.4, high + 0.4, 256)
        shifted = Plan(wide, high, 256)
        draw(shifted, 0, **more)
        part.picture.paste(shifted.picture, (51, 51))
        part.save(f'kiln-{name}')


# ---- The blast furnace, 16 by 12: three stoves (9 by 4) above, the cast house (8 by 6) lower left, the furnace with its skip (8 by 8) right.

def stove(p, x, y):
    p.box(x + 0.02, y + 0.02, x + 2.98, y + 3.98, CONCRETE)
    p.disc(x + 1.5, y + 1.65, 1.35, DARK)
    p.disc(x + 1.5, y + 1.65, 0.95, STEEL)
    p.disc(x + 1.5, y + 1.65, 0.3, BRIGHT)
    p.line(x + 1.5, y + 2.95, x + 1.5, y + 3.98, 0.5, CREAM)


def main_pipe(p, x, y, wide=3):
    p.box(x, y, x + wide, y + 0.8, CREAM)
    p.box(x + wide / 2 - 0.12, y - 0.08, x + wide / 2 + 0.12, y + 0.88, STEEL)


def furnace(p, x, y):
    p.box(x + 0.02, y + 0.02, x + 7.98, y + 7.98, CONCRETE)
    p.disc(x + 3.6, y + 4, 3.3, CREAM)
    p.disc(x + 3.6, y + 4, 2.6, DARK)
    p.disc(x + 3.6, y + 4, 1.7, STEEL)
    p.disc(x + 3.6, y + 4, 0.9, BRIGHT)
    p.disc(x + 3.6, y + 4, 0.45, BLACK)
    for k, (dx, dy) in enumerate(((-1.6, -1.6), (1.6, -1.6), (-1.6, 1.6), (1.6, 1.6))):
        p.disc(x + 3.6 + dx * 0.85, y + 4 + dy * 0.85, 0.3, STEEL)


def skip(p, x, y):
    p.box(x, y, x + 4.6, y + 1.5, DARK)
    for k in range(9):
        p.d.line(p._at(x + 0.3 + k * 0.5, y + 0.1, x + 0.3 + k * 0.5, y + 1.4), fill=INK, width=4)
    p.line(x, y + 0.35, x + 4.6, y + 0.35, 0.1, BRIGHT)
    p.line(x, y + 1.15, x + 4.6, y + 1.15, 0.1, BRIGHT)
    p.box(x + 2.6, y + 0.15, x + 3.8, y + 1.35, BRICK)


def dust_catcher(p, x, y):
    p.box(x + 0.02, y + 0.02, x + 3.48, y + 3.48, CONCRETE)
    p.disc(x + 1.75, y + 1.75, 1.4, GREEN)
    p.disc(x + 1.75, y + 1.75, 0.8, STEEL)


def downcomer(p, x, y):
    p.box(x, y, x + 1, y + 3.6, STEEL)
    for k in (0.1, 1.7, 3.2):
        p.box(x - 0.1, y + k, x + 1.1, y + k + 0.25, DARK)


def cast_house(p, x, y):
    p.box(x + 0.02, y + 0.02, x + 7.98, y + 5.98, BRICK)
    p.box(x + 0.35, y + 0.35, x + 7.98, y + 5.65, SAND)
    p.line(x + 1.6, y + 2, x + 7.98, y + 2, 0.45, DARK)
    p.line(x + 4.4, y + 2, x + 4.4, y + 4.9, 0.35, DARK)
    for k in range(4):
        p.box(x + 0.8, y + 2.6 + k * 0.7, x + 3.6, y + 3.1 + k * 0.7, DARK)
    p.box(x + 5.2, y + 3.4, x + 7.4, y + 5.2, BLACK)


def blast_furnace():
    p = Plan(16, 12, 128)
    for k in range(3):
        stove(p, k * 3, 0)
    furnace(p, 8, 4)
    cast_house(p, 0, 6)
    dust_catcher(p, 10, 0.2)
    downcomer(p, 11.3, 2.6)
    for k in range(3):
        main_pipe(p, k * 3, 4.6)
    skip(p, 11.4, 7.25)
    p.save('blast-furnace-plan')
    for name, draw, wide, high in (('stove', stove, 3, 4), ('furnace', furnace, 8, 8), ('skip', skip, 4.6, 1.5), ('dust-catcher', dust_catcher, 3.5, 3.5),
                                   ('downcomer', downcomer, 1.2, 3.6), ('main', main_pipe, 3, 0.96), ('cast-house', cast_house, 8, 6)):
        part = Plan(wide, high, 160)
        draw(part, 0.1 if name == 'downcomer' else 0, 0.08 if name == 'main' else 0)
        part.save(f'blast-furnace-{name}')


if __name__ == '__main__':
    kiln()
    blast_furnace()
