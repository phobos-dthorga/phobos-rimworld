"""Damage pictures for our vehicles, made free from the bulk tanker's own damage masters (our art, generated 8 Nov 2026): a different crop of
the marks for each place, fitted there with export_vehicle.py overlay --marks (darkness only), then clipped to the vehicle's own outline so
no mark hangs over empty ground. Crops are new files; the masters are never changed. The generator set, drill rig, tipper, survey truck and
Seabed Crawler first (12 Nov 2026); D'thorga Farming's tractors, combine, implements and chaser bin, and the bowsers, field kitchen and
flatbed trailer, on 17 Dec 2026 (docs/development/damage-marks.md, Next 1), with cracks over the glass of those whose glass shows from above.

    python assets/phobos-vehicles/export_damage.py [NAME ...]

With names (a texture such as Combine_DamageCab, or a body such as Combine), only those are made again.
"""
import json
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageChops

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'scripts' / 'art'))
import art_paths  # noqa: E402

GEN = Path('assets/phobos-vehicles/generated')
DERIVED = GEN / 'derived-2026-11-12'
EXPORT = GEN / 'export'
MOD = Path('mods/PhobosVehicles/Textures/Phobos/Vehicles')
FARM = Path('mods/PhobosFarming/Common/Textures/Phobos/Farming')
FARM_RECORDS = Path('assets/records/PhobosFarming/Common/Textures/Phobos/Farming')
BODY_MARKS = GEN / 'bulk-tanker-damage-body/bulk-tanker-damage-body-1.png'
TANK_MARKS = GEN / 'bulk-tanker-damage-tank/bulk-tanker-damage-tank-1.png'
GLASS_MASTER = Path('assets/vehicle-systems/generated/cracked-windscreen/cracked-windscreen-1.png')
FACINGS = ('north', 'east', 'south')
HALF_CANVAS = (640, 640)  # the T400's halves, each on a 5 x 5 picture (export_farming.py's HALF_DRAW at 128 px a cell)

# Where a body's pictures live and the transform it was exported with, when that is not MOD/<body> and EXPORT/<body>.transform.json.
# A T400 half was cut from the whole tractor's export, so its transform is worked out from that (half_transform).
BODIES = {
    'TractorT60': (FARM / 'TractorT60', FARM / 'TractorT60/TractorT60.transform.json'),
    'TractorT60F': (FARM / 'TractorT60F', FARM / 'TractorT60F/TractorT60F.transform.json'),
    'TractorT130': (FARM / 'TractorT130', FARM / 'TractorT130/TractorT130.transform.json'),
    'TractorT130RC': (FARM / 'TractorT130RC', FARM / 'TractorT130RC/TractorT130RC.transform.json'),
    'TractorT400Front': (FARM / 'TractorT400', ('TractorT400', 'Front')),
    'TractorT400Rear': (FARM / 'TractorT400', ('TractorT400', 'Rear')),
    'TractorT400BFront': (FARM / 'TractorT400B', ('TractorT400B', 'Front')),
    'TractorT400BRear': (FARM / 'TractorT400B', ('TractorT400B', 'Rear')),
    'Combine': (FARM / 'Combine', FARM / 'Combine/Combine.transform.json'),
    'ChaserBin': (FARM / 'ChaserBin', FARM / 'ChaserBin/ChaserBin.transform.json'),
    'Plough': (FARM / 'Plough', FARM / 'Plough/Plough.transform.json'),
    'Cultivator': (FARM / 'Cultivator', FARM / 'Cultivator/Cultivator.transform.json'),
    'CultivatorLight': (FARM / 'CultivatorLight', FARM / 'CultivatorLight/CultivatorLight.transform.json'),
    'SeedDrill': (FARM / 'SeedDrill', FARM / 'SeedDrill/SeedDrill.transform.json'),
    'PintleBowser': (MOD / 'PintleBowser', EXPORT / 'PintleBowser.transform.json'),
    'BillyFieldKitchen': (MOD / 'FieldKitchen', EXPORT / 'BillyFieldKitchen.transform.json'),
    'FlatbedTrailer': (MOD / 'FlatbedTrailer', EXPORT / 'FlatbedTrailer.transform.json'),
}

# (body, texture, marks master, crop of it (left, top, right, bottom[, quarter turns]), fit box in the body master, textures whose outline
# clips it). A crop turned a quarter suits a wide box, as the masters are tall. Agent placements, 12 Nov 2026 and 17 Dec 2026, for the owner
# to revise: boxes set from each master on a grid, and every picture looked at laid on its vehicle.
DAMAGE = [
    ('GeneratorSet', 'GeneratorSet_DamageCab', BODY_MARKS, (0, 0, 768, 512), (150, 40, 600, 420), ['GeneratorSet']),
    ('GeneratorSet', 'GeneratorSet_DamageHousing', TANK_MARKS, (0, 512, 768, 1100), (210, 540, 560, 1110), ['GeneratorSet']),
    ('DrillRig', 'DrillRig_DamageCab', BODY_MARKS, (0, 512, 768, 1024), (300, 40, 720, 560), ['DrillRig']),
    ('DrillRig', 'DrillRig_DamagePowerUnit', TANK_MARKS, (0, 0, 768, 512), (340, 570, 690, 900), ['DrillRig']),
    ('DrillRig', 'DrillRig_DamageDeck', BODY_MARKS, (0, 0, 768, 1536), (250, 900, 760, 2000), ['DrillRig']),
    ('Tipper', 'Tipper_DamageCab', TANK_MARKS, (0, 1024, 768, 1536), (260, 30, 770, 700), ['Tipper']),
    ('Tipper', 'Tipper_DamageBody', TANK_MARKS, (0, 0, 768, 1536), (262, 712, 762, 2010), ['Tipper_Body', 'Tipper_RockBody', 'Tipper_BulkBody']),
    ('SurveyTruck', 'SurveyTruck_DamageCab', BODY_MARKS, (0, 1024, 768, 1536), (250, 120, 780, 720), ['SurveyTruck']),
    ('SurveyTruck', 'SurveyTruck_DamageCabin', TANK_MARKS, (0, 600, 768, 1100), (250, 730, 780, 1100), ['SurveyTruck']),
    ('SurveyTruck', 'SurveyTruck_DamageDeck', BODY_MARKS, (0, 400, 768, 1300), (240, 1100, 790, 1910), ['SurveyTruck']),
    ('SeabedCrawler', 'SeabedCrawler_DamageHull', TANK_MARKS, (0, 0, 768, 1536), (120, 60, 900, 1900),
     ['SeabedCrawler', 'SeabedCrawler_Research', 'SeabedCrawler_Sensor']),
    # D'thorga Farming's tractors: the bonnet and front axle (the chassis), and the cab with its fenders.
    ('TractorT60', 'TractorT60_DamageChassis', TANK_MARKS, (0, 0, 768, 800), (210, 151, 700, 640), ['TractorT60']),
    ('TractorT60', 'TractorT60_DamageCab', BODY_MARKS, (0, 700, 768, 1500), (180, 620, 740, 1240), ['TractorT60']),
    ('TractorT60F', 'TractorT60F_DamageChassis', BODY_MARKS, (0, 0, 768, 800), (150, 112, 750, 620), ['TractorT60F']),
    ('TractorT60F', 'TractorT60F_DamageCab', TANK_MARKS, (0, 700, 768, 1500), (130, 600, 770, 1240), ['TractorT60F']),
    ('TractorT130', 'TractorT130_DamageChassis', TANK_MARKS, (0, 300, 768, 1100), (150, 100, 880, 740), ['TractorT130']),
    ('TractorT130', 'TractorT130_DamageCab', BODY_MARKS, (0, 0, 768, 900), (130, 720, 900, 1560), ['TractorT130']),
    ('TractorT130RC', 'TractorT130RC_DamageChassis', BODY_MARKS, (0, 600, 768, 1400), (150, 80, 880, 760), ['TractorT130RC']),
    ('TractorT130RC', 'TractorT130RC_DamageCab', TANK_MARKS, (0, 800, 768, 1536), (130, 740, 900, 1560), ['TractorT130RC']),
    # The articulated T400: boxes in the whole tractor's master; each half keeps what falls on its own picture.
    ('TractorT400Front', 'TractorT400Front_DamageChassis', TANK_MARKS, (0, 0, 768, 768), (220, 74, 930, 700), ['TractorT400Front']),
    ('TractorT400Front', 'TractorT400Front_DamageCab', BODY_MARKS, (0, 500, 768, 1200), (150, 640, 1000, 1160), ['TractorT400Front']),
    ('TractorT400Rear', 'TractorT400Rear_DamageChassis', BODY_MARKS, (0, 0, 768, 1000), (130, 1160, 1020, 1953), ['TractorT400Rear']),
    ('TractorT400BFront', 'TractorT400BFront_DamageChassis', BODY_MARKS, (0, 300, 768, 1000), (220, 52, 930, 700), ['TractorT400BFront']),
    ('TractorT400BFront', 'TractorT400BFront_DamageCab', TANK_MARKS, (0, 600, 768, 1300), (150, 650, 1000, 1199), ['TractorT400BFront']),
    ('TractorT400BRear', 'TractorT400BRear_DamageChassis', TANK_MARKS, (0, 500, 768, 1536), (130, 1199, 1020, 1972), ['TractorT400BRear']),
    # The combine: cab, grain tank, and the engine deck at its back.
    ('Combine', 'Combine_DamageCab', TANK_MARKS, (0, 0, 768, 560), (560, 170, 960, 520), ['Combine']),
    ('Combine', 'Combine_DamageGrainTank', TANK_MARKS, (0, 560, 768, 1536), (548, 592, 965, 1272), ['Combine']),
    ('Combine', 'Combine_DamageChassis', BODY_MARKS, (0, 700, 768, 1536), (420, 1260, 1100, 1938), ['Combine']),
    # The chaser bin: its hopper, and the chassis under it with the drawbar and wheels.
    ('ChaserBin', 'ChaserBin_DamageHopper', TANK_MARKS, (0, 0, 768, 1536), (218, 344, 804, 1910), ['ChaserBin']),
    ('ChaserBin', 'ChaserBin_DamageChassis', BODY_MARKS, (0, 0, 768, 1536), (90, 52, 932, 1937), ['ChaserBin']),
    # The implements: each one's frame. The reversible plough's two sides are drawn one at a time, so its marks keep to what both share.
    ('Plough', 'Plough_DamageFrame', BODY_MARKS, (0, 0, 768, 1536), (333, 35, 708, 954), ['Plough', 'Plough_Turned']),
    ('Cultivator', 'Cultivator_DamageFrame', TANK_MARKS, (0, 0, 768, 700), (28, 33, 995, 977), ['Cultivator']),
    ('CultivatorLight', 'CultivatorLight_DamageFrame', TANK_MARKS, (0, 700, 768, 1400), (39, 20, 984, 958), ['CultivatorLight']),
    ('SeedDrill', 'SeedDrill_DamageHopper', BODY_MARKS, (0, 200, 768, 1100, 1), (100, 410, 722, 690), ['SeedDrill']),
    ('SeedDrill', 'SeedDrill_DamageFrame', TANK_MARKS, (0, 400, 768, 1300), (22, 25, 871, 1029), ['SeedDrill']),
    # The Pintle trailer, under the fuel, water and paste bowsers and the shower trailer alike: its tank and its chassis.
    ('PintleBowser', 'PintleBowser_DamageTank', BODY_MARKS, (0, 0, 768, 1536), (290, 310, 605, 1545), ['PintleBowser']),
    ('PintleBowser', 'PintleBowser_DamageChassis', TANK_MARKS, (0, 0, 768, 1536), (230, 260, 640, 1700), ['PintleBowser']),
    ('BillyFieldKitchen', 'BillyFieldKitchen_DamageBody', BODY_MARKS, (0, 0, 768, 1536), (250, 280, 665, 1690), ['BillyFieldKitchen']),
    ('BillyFieldKitchen', 'BillyFieldKitchen_DamageChassis', TANK_MARKS, (0, 0, 768, 1536), (200, 250, 700, 1726), ['BillyFieldKitchen']),
    ('FlatbedTrailer', 'FlatbedTrailer_DamageDeck', BODY_MARKS, (0, 0, 768, 1536), (229, 258, 543, 1490), ['FlatbedTrailer']),
    ('FlatbedTrailer', 'FlatbedTrailer_DamageChassis', TANK_MARKS, (0, 0, 768, 1536), (155, 40, 610, 1495), ['FlatbedTrailer']),
]

# Cracks over the glass (assets/vehicle-systems/lay_cracked_glass.py, the one tool every vehicle's glass uses), for the closed cabs whose
# glass shows from above: (body, where along its length the glass is looked for, or None for the front). The T60s' roofs cover theirs.
GLASS = [
    ('Combine', None),
    ('TractorT130', (0.3, 0.97)),
    ('TractorT130RC', (0.3, 0.97)),
    ('TractorT400Front', (0.3, 0.97)),
    ('TractorT400BFront', (0.3, 0.97)),
]


def opaque_box(image):
    return image.getchannel('A').point(lambda alpha: 255 if alpha >= 128 else 0).getbbox()


def half_transform(whole, half):
    """A T400 half's transform, worked out from the whole tractor's export as export_farming.py cut it: the whole picture cut at its pivot,
    the half cropped to what it shows and centred on its own canvas. Checked against the shipped half before it is used."""
    work = art_paths.work('farming-export', whole)
    transform = json.loads((work / f'{whole}.transform.json').read_text(encoding='utf-8'))
    pivot = json.loads((FARM_RECORDS / whole / f'{whole}{half}.export.json').read_text(encoding='utf-8'))['cut_row_on_whole']
    texture = Image.open(work / f'{whole}_north.png').convert('RGBA')
    cut = (0, 0, texture.width, pivot) if half == 'Front' else (0, pivot, texture.width, texture.height)
    piece = texture.crop(cut)
    content = opaque_box(piece)
    piece = piece.crop(content)
    at = ((HALF_CANVAS[0] - piece.width) // 2, (HALF_CANVAS[1] - piece.height) // 2)
    shipped = Image.open(FARM / whole / f'{whole}{half}_north.png').convert('RGBA')
    placed = Image.new('RGBA', HALF_CANVAS, (0, 0, 0, 0))
    placed.alpha_composite(piece, at)
    # Where the half sits, not every edge pixel: the shipped half's pale rim was cleaned after the cut (bake_paint.py), about 1.5 % of its
    # pixels, all on its edge (measured 17 Dec 2026).
    if opaque_box(placed) != opaque_box(shipped):
        raise SystemExit(f'{whole}{half}: the whole export no longer cuts to the shipped half')
    offset = (transform['offset'][0] + at[0] - content[0], transform['offset'][1] + at[1] - content[1] - cut[1])
    target = DERIVED / f'{whole}{half}.transform.json'
    DERIVED.mkdir(parents=True, exist_ok=True)
    target.write_text(json.dumps({**transform, 'offset': list(offset), 'canvas': list(HALF_CANVAS)}, indent=2), encoding='utf-8')
    return target


def body(name):
    """A body's texture folder and transform."""
    out, like = BODIES.get(name, (MOD / name, EXPORT / f'{name}.transform.json'))
    return out, (half_transform(*like) if isinstance(like, tuple) else like)


def cropped(master, box):
    """A crop of a marks master, as a new file, turned a quarter as many times as its fifth figure says."""
    DERIVED.mkdir(parents=True, exist_ok=True)
    target = DERIVED / f'{master.stem}-crop-{"-".join(map(str, box))}.png'
    if not target.exists():
        image = Image.open(master).convert('RGB').crop(box[:4])
        for _ in range(box[4] if len(box) > 4 else 0):
            image = image.transpose(Image.ROTATE_90)
        image.save(target)
    return target


def on_canvas(part, like):
    size = tuple(json.loads(Path(like).read_text(encoding='utf-8'))['master_size'])
    target = DERIVED / f'{part.stem}-on-{size[0]}x{size[1]}.png'
    if not target.exists():
        image = Image.open(part).convert('RGB')
        if image.width > size[0] or image.height > size[1]:
            image.thumbnail(size, Image.LANCZOS)
        canvas = Image.new('RGB', size, (255, 255, 255))
        canvas.paste(image, ((size[0] - image.width) // 2, (size[1] - image.height) // 2))
        canvas.save(target)
    return target


def clip(path, outlines):
    """Keeps only what falls inside every outline (the body, or each body a slot can show)."""
    image = Image.open(path).convert('RGBA')
    alpha = image.getchannel('A')
    for outline in outlines:
        alpha = ImageChops.multiply(alpha, Image.open(outline).convert('RGBA').getchannel('A'))
    image.putalpha(alpha)
    image.save(path)


def wanted(only, *names):
    return not only or any(name in only for name in names)


def main():
    only = set(sys.argv[1:])
    for vehicle, name, master, crop, box, clips in DAMAGE:
        if not wanted(only, vehicle, name):
            continue
        out, like = body(vehicle)
        part = on_canvas(cropped(master, crop), like)
        result = subprocess.run([sys.executable, 'scripts/art/export_vehicle.py', 'overlay', str(part), '--like', str(like), '--out', str(out),
                                 '--name', name, '--fit', *map(str, box), '--marks'], capture_output=True, text=True)
        if result.returncode:
            raise SystemExit(f'{name}: {result.stderr.strip().splitlines()[-1]}')
        for facing in FACINGS:
            clip(out / f'{name}_{facing}.png', [out / f'{c}_{facing}.png' for c in clips])
        for extra in out.glob(f'{name}.*'):
            if extra.suffix == '.json':
                extra.unlink()
        print('wrote', name)
    for vehicle, within in GLASS:
        name = f'{vehicle}_DamageGlass'
        if not wanted(only, vehicle, name):
            continue
        out = body(vehicle)[0]
        command = [sys.executable, 'assets/vehicle-systems/lay_cracked_glass.py', str(GLASS_MASTER), str(out / f'{vehicle}_north.png'), str(out / name)]
        result = subprocess.run(command + ([str(share) for share in within] if within else []), capture_output=True, text=True)
        if result.returncode:
            raise SystemExit(f'{name}: {(result.stderr or result.stdout).strip().splitlines()[-1]}')
        print('wrote', name)


if __name__ == '__main__':
    main()
