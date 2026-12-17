"""Damage pictures for the tank farm's round stores (Framework 0.749.0, Chemistry 0.16.0: D'thorga Framework's shared damage marks), made
free from the bulk tanker's own damage masters (our art, generated 8 Nov 2026), as the vehicles' were (assets/phobos-vehicles/export_damage.py):
the marks at the same size in cells as on the tanker, a different crop of them for each tank, clipped to the tank's round shell so no hole
falls on its concrete pad, where the game's own scratches already go. Crops are new files; the masters are never changed.

    python assets/phobos-chemistry/export_damage.py            write the pictures
    python assets/phobos-chemistry/export_damage.py --preview PNG  also a sheet of each laid on its tank, for a look

Each shell is a circle measured by eye on the 512 px picture (agent placements, 17 Dec 2026, for the owner to revise): its centre and
radius in picture pixels, kept a little inside the shell's rim so a mark never hangs over the edge.
"""
import argparse
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'scripts' / 'art'))
from export_vehicle import clip_marks, damage_marks  # noqa: E402

TEXTURES = Path('mods/PhobosChemistry/Common/Textures/Phobos/Chemistry/Things')
TANK_MARKS = Path('assets/phobos-vehicles/generated/bulk-tanker-damage-tank/bulk-tanker-damage-tank-1.png')
RIM_INSET = 14  # Picture pixels kept clear inside the shell's rim [A].
SOFT_EDGE = 3  # How softly a mark fades at that edge, picture pixels [A].

# (picture, cells its picture is drawn across, shell centre x, centre y, radius in picture pixels, where the marks' crop starts)
TANKS = [
    ('FuelTank', 4.48, 250, 252, 192, (0, 0)),
    ('ColdSphere', 4.48, 255, 253, 186, (40, 380)),
    ('AsphaltTank', 4.48, 262, 243, 192, (20, 760)),
    ('BulkSilo', 3.36, 255, 254, 205, (60, 560)),
]


def shell_mask(size, centre_x, centre_y, radius):
    """The shell as an L mask the size of the picture: opaque inside the rim, fading over SOFT_EDGE pixels."""
    mask = Image.new('L', size, 0)
    inner = radius - RIM_INSET
    ImageDraw.Draw(mask).ellipse((centre_x - inner, centre_y - inner, centre_x + inner, centre_y + inner), fill=255)
    return mask.filter(ImageFilter.GaussianBlur(SOFT_EDGE))


def export(name, cells, centre_x, centre_y, radius, start):
    picture = Image.open(TEXTURES / f'{name}.png').convert('RGBA')
    pixels_per_cell = picture.width / cells
    marks = damage_marks(TANK_MARKS, 1, pixels_per_cell=pixels_per_cell)
    box = (centre_x - radius, centre_y - radius, centre_x + radius, centre_y + radius)
    clipped = clip_marks(marks, shell_mask(picture.size, centre_x, centre_y, radius), box, start)
    canvas = Image.new('RGBA', picture.size, (0, 0, 0, 0))
    canvas.paste(clipped, box[:2])
    out = TEXTURES / f'{name}_DamageShell.png'
    canvas.save(out)
    print('wrote', out)
    return picture, canvas


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--preview', metavar='PNG', help='also write a sheet of each laid on its tank to this file, outside the repository')
    args = parser.parse_args()
    made = [export(*tank) for tank in TANKS]
    if args.preview:
        sheet = Image.new('RGBA', (512 * len(made), 512), (70, 66, 60, 255))
        for i, (picture, marks) in enumerate(made):
            laid = picture.copy()
            laid.alpha_composite(marks)
            sheet.alpha_composite(laid, (512 * i, 0))
        sheet.convert('RGB').save(args.preview)
        print('wrote', args.preview)


if __name__ == '__main__':
    main()
