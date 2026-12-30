"""The picture example mod (examples/DthorgaPictureExample) is whole, has no code and its script's pictures, and the guide (docs/modding/picture-layouts.md)
shows its files word for word and tells of every field, so the page cannot fall behind the layouts unseen (HM82 to HM86 of
docs/development/machines-and-chemistry/huge-pictures.md). What the game's own start-up check would say of the layout is asked of its XML here too.
"""

import re
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from PIL import Image, ImageChops

from tests.test_mail_example import MARK, inside, lines

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'scripts' / 'art'))
import compose_picture_layout as layouts  # noqa: E402
import draw_picture_example as example  # noqa: E402

EXAMPLE = ROOT / 'examples' / 'DthorgaPictureExample'
TEXTURES = EXAMPLE / 'Textures' / 'DthorgaPictureExample'
GUIDE = (ROOT / 'docs' / 'modding' / 'picture-layouts.md').read_text(encoding='utf-8')
CODE = (ROOT / 'src' / 'PhobosFramework' / 'Upgrades' / 'PictureLayout.cs').read_text(encoding='utf-8')
DEFS = {path.name: ET.parse(path).getroot() for path in sorted((EXAMPLE / 'Defs').glob('*.xml'))}
KILN, LAYOUT = layouts.building(DEFS['Kiln.xml'], example.NAME)
FRAME = DEFS['KilnFrame.xml'].find('ThingDef')


def fields(name):
    """The public fields of a class: what its XML may hold."""
    body = re.search(r'public class ' + name + r'\b[^{]*\{(.*?)^\}', CODE, re.S | re.M).group(1)
    return set(re.findall(r'^    (?:\[\w+\] )?public (?!override|class|static|const|bool \w+\()[\w<>?.]+ (\w+)(?: = [^>\n]*)?;', body, re.M))


class TheGuide(unittest.TestCase):
    def test_every_example_marked_is_in_its_file_word_for_word(self):
        shown = MARK.findall(GUIDE)
        self.assertEqual({Path(name).name for name, _ in shown}, set(DEFS))
        for name, text in shown:
            self.assertTrue(inside(lines(text), lines((ROOT / name).read_text(encoding='utf-8'))), f'{name} no longer has:\n{text}')

    def test_every_field_is_told_of(self):
        for name, least in (('PhobosPictureLayoutExtension', 7), ('PhobosPicturePart', 3), ('PhobosPicturePiece', 12)):
            found = fields(name)
            self.assertGreaterEqual(len(found), least, name)
            self.assertEqual({field for field in found if f'`{field}`' not in GUIDE}, set(), name)

    def test_it_is_listed_with_the_guides(self):
        self.assertIn('picture-layouts.md', (ROOT / 'docs' / 'modding' / 'README.md').read_text(encoding='utf-8'))
        self.assertIn('docs/modding/picture-layouts.md', (ROOT / 'config' / 'reference-site.json').read_text(encoding='utf-8'))


class TheMod(unittest.TestCase):
    def test_it_has_no_code_and_every_name_is_its_own(self):
        for path in EXAMPLE.rglob('*'):
            self.assertNotIn(path.suffix, ('.cs', '.csproj', '.dll'), path.relative_to(ROOT).as_posix())
        for root in DEFS.values():
            for each in root.iter('defName'):
                self.assertTrue(each.text.startswith('DthorgaPictureExample_'), each.text)

    def test_every_region_lies_on_the_sheet_with_a_gap_and_at_one_scale(self):
        with Image.open(TEXTURES / 'KilnParts.png') as sheet:
            self.assertEqual(sheet.size, layouts.numbers(LAYOUT.findtext('sheetSize')))
            wide, tall = sheet.size
        boxes = {}
        for part in LAYOUT.findall('parts/li'):
            left, top, w, h = layouts.numbers(part.findtext('region'))
            self.assertTrue(left >= 0 and top >= 0 and left + w <= wide and top + h <= tall, part.findtext('name'))
            self.assertEqual({w / layouts.numbers(part.findtext('size'))[0], h / layouts.numbers(part.findtext('size'))[1]}, {64}, part.findtext('name'))
            boxes[part.findtext('name')] = (left, top, left + w, top + h)
        for name, (left, top, right, low) in boxes.items():
            for other, box in boxes.items():
                if other != name:
                    self.assertTrue(left - 16 >= box[2] or box[0] - 16 >= right or top - 16 >= box[3] or box[1] - 16 >= low, f'{name} and {other}')

    def test_every_piece_names_a_part_and_the_whole_keeps_within_its_draw_size(self):
        names = {part.findtext('name') for part in LAYOUT.findall('parts/li')}
        self.assertEqual({piece.findtext('part') for piece in LAYOUT.findall('pieces/li')}, names)
        wide, tall = layouts.numbers(KILN.findtext('graphicData/drawSize'))
        for state in ('idle', 'working'):
            for part, x, z, w, h, angle in layouts.placed(LAYOUT, when=state, fitted=['DthorgaPictureExample_Chimney']):
                if not angle:
                    self.assertTrue(abs(x) + w / 2 <= wide / 2 and abs(z) + h / 2 <= tall / 2, part.findtext('name'))

    def test_the_frame_shows_the_kiln_it_becomes_and_has_every_stage_asked_for(self):
        stages = FRAME.findall('modExtensions/li/stages/li')
        self.assertEqual(max(int(piece.findtext('stage', '0')) for piece in LAYOUT.findall('pieces/li')), len(stages))
        self.assertEqual({FRAME.findtext('modExtensions/li/sameAs'), FRAME.findtext('modExtensions/li/becomes')}, {example.NAME})
        self.assertEqual((FRAME.findtext('size'), FRAME.findtext('graphicData/drawSize')), (KILN.findtext('size'), KILN.findtext('graphicData/drawSize')))

    def test_one_more_piece_stands_with_each_stage(self):
        shown = [len(list(layouts.placed(LAYOUT, stage=stage))) for stage in range(4)]
        self.assertEqual(shown, [0, 3, 11, 14])
        lit = [part.findtext('name') for part, *_ in layouts.placed(LAYOUT, when='working', fitted=['DthorgaPictureExample_Chimney'])]
        self.assertEqual((lit[0], len(lit)), ('chimney', 15))
        self.assertTrue('hoodLit' in lit and 'hoodCold' not in lit)

    def test_its_pictures_are_what_its_script_draws(self):
        sheet = example.sheet(LAYOUT)
        with tempfile.TemporaryDirectory() as folder:
            for name, drawn in (('KilnParts.png', sheet), ('KilnWhole.png', layouts.compose(KILN, LAYOUT, sheet, 64))):
                drawn.save(Path(folder) / name)
                with Image.open(TEXTURES / name) as kept, Image.open(Path(folder) / name) as made:
                    self.assertEqual(kept.size, made.size)
                    # Another version of the drawing library may round an edge otherwise; a part moved or redrawn differs by far more.
                    self.assertLessEqual(sum(ImageChops.difference(kept, made).convert('L').histogram()[41:]), 60, name)


if __name__ == '__main__':
    unittest.main()
