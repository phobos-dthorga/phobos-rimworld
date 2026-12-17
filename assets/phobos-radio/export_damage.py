"""Damage marks for the HF wire antennas' standing parts (Framework 0.752.0, Signals and Society 0.507.0: the owner's pick of 17 Dec 2026,
"our own marks at the masts and feed point", docs/development/damage-marks.md), made free from the bulk tanker's own damage masters (our
art, generated 8 Nov 2026), as the tank farm's and the vehicles' were. Each part gets a picture the size of its own, marks at the same size
in cells as on the tanker, clipped to the part's outline, so a mark can never fall on the ground: the game's own scratches lay in a row on
the grass beneath the wire, and are turned off for these antennas. Crops are new files; the masters are never changed.

    python assets/phobos-radio/export_damage.py                write the pictures
    python assets/phobos-radio/export_damage.py --preview PNG  also a sheet of each laid on its part, for a look

Each part's outline is its own picture's alpha, shrunk by a few pixels so the hair-thin guy wires drop out and only the solid parts take
marks; a mast's marks keep to its lower part, the footing and the pole above it, where a raid's shots land. The shares and the crops'
starting points are agent placements, 17 Dec 2026, for the owner to revise.
"""
import argparse
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'scripts' / 'art'))
from export_vehicle import clip_marks, damage_marks  # noqa: E402

THINGS = Path('mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things')
PARTS = THINGS / 'HfParts'
SKY_GEAR = THINGS / 'SkyGear'
TANK_MARKS = Path('assets/phobos-vehicles/generated/bulk-tanker-damage-tank/bulk-tanker-damage-tank-1.png')
PIXELS_PER_CELL = 128  # Every HF part is drawn at 128 picture pixels a cell (Building_PhobosDipole's MastCells, TunerCells and feed width).
SOFT_EDGE = 1.2  # How softly a mark fades at the part's edge, picture pixels [A].

# (folder, part, pixels a cell it is drawn at, pixels shrunk off its outline, share of its height from the top below which marks may
# fall, where the marks' crop starts: a point, or for a small part the share of its outline the marks should cover, found by densest())
PART_LIST = [
    (PARTS, 'HfMastPole', PIXELS_PER_CELL, 7, 0.40, (0, 0)),
    (PARTS, 'HfMastTelescopic', PIXELS_PER_CELL, 7, 0.45, (300, 200)),
    (PARTS, 'HfMastLattice', PIXELS_PER_CELL, 3, 0.40, (100, 500)),
    (PARTS, 'HfAutoTuner', PIXELS_PER_CELL, 3, 0.0, 0.12),
    (PARTS, 'HfFeed', PIXELS_PER_CELL, 1, 0.0, 0.15),
    # The tracking beams' open stands (batch 2 of damage-marks.md's Next, Signals and Society 0.510.0): struts on the grass, where the
    # game's scratches fell between them, so they are off and these lie on the feet, hub and box. Each picture is the whole stand, drawn
    # 256 px across its footprint (2 and 3 cells); the head turns above it, drawn by the sky mount.
    (SKY_GEAR, 'TrackingBeamStand', 128, 5, 0.0, 0.30),
    (SKY_GEAR, 'TrackingBeamHeavyStand', 256 / 3, 4, 0.0, 0.30),
]


def part_mask(picture, shrink, below):
    """The part's solid outline as an L mask: its alpha, shrunk so thin wires drop out, cut to the share below `below`, softened."""
    alpha = picture.getchannel('A').point(lambda a: 255 if a > 128 else 0)
    if shrink > 0:
        # Shrunk by a blur kept only where nearly whole: a line narrower than about the shrink fades below the bar and drops out. (Pillow's
        # MinFilter divides by zero on this machine's Python 3.14 build.)
        alpha = alpha.filter(ImageFilter.BoxBlur(shrink / 2)).point(lambda a: 255 if a > 240 else 0)
    if below > 0:
        cut = Image.new('L', picture.size, 0)
        ImageDraw.Draw(cut).rectangle((0, round(picture.height * below), picture.width, picture.height), fill=255)
        alpha = ImageChops.multiply(alpha, cut)
    return alpha.filter(ImageFilter.GaussianBlur(SOFT_EDGE))


def covered(clipped, mask):
    """The share of the part's outline its marks cover, each pixel by its opacity."""
    whole = sum(i * c for i, c in enumerate(mask.histogram()))
    return sum(i * c for i, c in enumerate(clipped.getchannel('A').histogram())) / whole if whole else 0.0


def densest(marks, mask, box, goal, step=16):
    """For a small part, where in the marks to start so they cover nearest `goal` of its outline: a fixed start on so small a crop
    mostly lands on bare master."""
    best, best_gap = (0, 0), None
    for y in range(0, max(1, marks.height - box[3]), step):
        for x in range(0, max(1, marks.width - box[2]), step):
            gap = abs(covered(clip_marks(marks, mask, box, (x, y)), mask) - goal)
            if best_gap is None or gap < best_gap:
                best, best_gap = (x, y), gap
    return best


def export(folder, name, pixels_per_cell, shrink, below, start):
    picture = Image.open(folder / f'{name}.png').convert('RGBA')
    marks = damage_marks(TANK_MARKS, 1, pixels_per_cell=pixels_per_cell)
    box = (0, 0, picture.width, picture.height)
    mask = part_mask(picture, shrink, below)
    if isinstance(start, float):
        start = densest(marks, mask, box, start)
    clipped = clip_marks(marks, mask, box, start)
    print(f'{name}: marks from {start}, covering {covered(clipped, mask):.0%} of its outline')
    out = folder / f'{name}_Damage.png'
    clipped.save(out)
    print('wrote', out)
    return picture, clipped


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--preview', metavar='PNG', help='also write a sheet of each laid on its part to this file, outside the repository')
    args = parser.parse_args()
    made = [export(*part) for part in PART_LIST]
    if args.preview:
        height = 640
        laid = []
        for picture, marks in made:
            both = picture.copy()
            both.alpha_composite(marks)
            scale = min(height / picture.height, 12)
            size = (max(1, round(picture.width * scale)), round(picture.height * scale))
            laid += [picture.resize(size, Image.NEAREST), both.resize(size, Image.NEAREST)]
        sheet = Image.new('RGBA', (sum(p.width + 16 for p in laid), height), (96, 110, 70, 255))
        x = 0
        for p in laid:
            sheet.alpha_composite(p, (x, 0))
            x += p.width + 16
        sheet.convert('RGB').save(args.preview)
        print('wrote', args.preview)


if __name__ == '__main__':
    main()
