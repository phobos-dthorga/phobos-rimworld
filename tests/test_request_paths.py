"""A picture request names where its pick ships and which pictures it goes by. When a mod's pictures move to another folder, a request
that still names the old one would ship its pick there again (ship_picks.py, cut_sheet.py and the Companion's bench.py all write to
ROOT / ships_as), and a request copied from it would go by a reference that is gone. So: a path in a request that names no file, while
another folder under mods/ holds a file of the same texture path (the same path after its Textures or Sounds folder), is refused.

A path that names no file anywhere is left alone: a request is written before its picture is, and only a pick makes the file. So is a
file of the same name under another texture path (UI/Smoke.png is not Schematic/Boiler/Smoke.png). The run records under generated/
are history and are never read.

Found on 28 Dec 2026, when the Framework's split had left 62 such lines in 17 requests. The fixtures are made by the test."""
import json
import re
import tempfile
import unittest
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MARKERS = ('Textures', 'Sounds')
# A value may carry words after its path ("...Tape.png, with a mask by script"): the path ends at its first ending.
PATH = re.compile(r'^(mods/.*?\.(?:png|jpe?g|webp|ogg|wav))(?![A-Za-z0-9_])')


def texture_path(path: str) -> str | None:
    """What the game calls the file: its folder kind and the path after its last Textures or Sounds folder. None outside both."""
    parts = path.split('/')
    for marker in MARKERS:
        if marker in parts:
            return f'{marker}:' + '/'.join(parts[len(parts) - parts[::-1].index(marker):]).lower()
    return None


def shipped(root: Path) -> tuple[set, dict]:
    """Every file under mods/, as written, and the files of each texture path. Encoded copies (.dds) are not the picture."""
    every, by_texture_path = set(), defaultdict(list)
    for file in (root / 'mods').rglob('*'):
        if file.is_file() and file.suffix.lower() != '.dds':
            path = file.relative_to(root).as_posix()
            every.add(path)
            if (key := texture_path(path)):
                by_texture_path[key].append(path)
    return every, by_texture_path


def requests(root: Path):
    """Each request file's name and what it holds, leaving out the run records under generated/."""
    for file in sorted((root / 'assets').glob('*/requests/**/*.json')):
        if 'generated' not in file.relative_to(root).parts:
            yield file.relative_to(root).as_posix(), json.loads(file.read_text(encoding='utf-8'))


def named(value, key=''):
    """Every path a request gives the art tools, with the key it is under: ships_as (an entry's, or a sheet's piece's), ships_tries'
    values, a part's "as", an export's target, and each reference, written as a string or as {"image": path}."""
    if isinstance(value, dict):
        for name, inner in value.items():
            if name == 'references' and isinstance(inner, list):
                for ref in inner:
                    if isinstance(ref := ref.get('image') if isinstance(ref, dict) else ref, str):
                        yield 'reference', ref
            elif name == 'ships_tries' and isinstance(inner, dict):
                yield from (('ships_tries', place) for place in inner.values() if isinstance(place, str))
            elif name == 'parts' and isinstance(inner, list):
                yield from (('parts.as', part['as']) for part in inner if isinstance(part, dict) and isinstance(part.get('as'), str))
            elif name == 'export' and isinstance(inner, dict) and isinstance(inner.get('target'), str):
                yield 'export.target', inner['target']
            elif name == 'ships_as' and isinstance(inner, str):
                yield 'ships_as', inner
            else:
                yield from named(inner, name)
    elif isinstance(value, list):
        for inner in value:
            yield from named(inner, key)


def moved(root: Path) -> tuple[list[str], int]:
    """A line for every path in a request that names no file while the file of that texture path is elsewhere under mods/, and how
    many paths under mods/ were read."""
    every, by_texture_path = shipped(root)
    found, read = [], 0
    for request, data in requests(root):
        for key, value in named(data):
            if not (match := PATH.match(value.replace('\\', '/'))):
                continue
            read += 1
            path = match.group(1)
            if path in every:
                continue
            now = [place for place in by_texture_path.get(texture_path(path) or '', ()) if Path(place).suffix.lower() == Path(path).suffix.lower()]
            if now:
                found.append(f'{request}: {key} names {path}, which is not there; it is now {" or ".join(now)}')
    return found, read


class RequestPathsTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)

    def write(self, path, content=b'x'):
        file = self.root / path
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_bytes(content if isinstance(content, bytes) else json.dumps(content).encode('utf-8'))

    def test_a_request_naming_a_moved_picture_is_refused_under_every_key(self):
        for name in ('Hall', 'Piece', 'Kept', 'Part', 'Style', 'Plain'):
            self.write(f'mods/Kettles/Mods/World/Common/Textures/Kettles/{name}.png')
        old = 'mods/Kettles/Common/Textures/Kettles'
        self.write('assets/kettles/requests/moved.json', [
            {'name': 'hall', 'references': [{'image': f'{old}/Style.png', 'role': 'style'}, f'{old}/Plain.png'],
             'art_plan': {'ships_as': f'{old}/Hall.png, with a mask by script', 'ships_tries': {'2': f'{old}/Kept.png'},
                          'pieces': [None, {'name': 'piece', 'ships_as': f'{old}/Piece.png', 'size': 64}],
                          'parts': [{'as': f'{old}/Part.png', 'keep': [0, 1], 'canvas': [0, 1]}]}}])
        found, read = moved(self.root)
        self.assertEqual(read, 6)
        self.assertEqual(sorted(line.split(': ', 1)[1].split(' names ')[0] for line in found),
                         ['parts.as', 'reference', 'reference', 'ships_as', 'ships_as', 'ships_tries'])
        self.assertIn(f'assets/kettles/requests/moved.json: ships_as names {old}/Hall.png, which is not there; it is now '
                      'mods/Kettles/Mods/World/Common/Textures/Kettles/Hall.png', found)

    def test_a_picture_not_made_yet_another_of_its_name_and_a_run_record_are_left_alone(self):
        self.write('mods/Kettles/Common/Textures/Kettles/Pot.png')
        self.write('mods/Kettles/Common/Textures/Kettles/Schematic/Smoke.png')
        self.write('mods/Kettles/Common/Textures/Kettles/Lid.dds')  # an encoded copy left behind is not the picture
        self.write('mods/Kettles/Common/Sounds/Kettles/UI/Whistle.ogg')
        self.write('assets/kettles/requests/fine.json', [
            {'name': 'pot', 'references': ['mods/Kettles/Common/Textures/Kettles/Pot.png', 'assets/kettles/references/sketch.png'],
             'art_plan': {'ships_as': 'mods/Kettles/Common/Textures/Kettles/Pot.png'}},
            {'name': 'smoke', 'art_plan': {'ships_as': 'mods/Kettles/Common/Textures/Kettles/UI/Smoke.png'}},       # not made yet; another Smoke.png
            {'name': 'lid', 'art_plan': {'ships_as': 'mods/Other/Common/Textures/Kettles/Lid.png'}},                 # only a .dds of that path
            {'name': 'whistle', 'art_plan': {'export': {'target': 'mods/Kettles/Common/Textures/Kettles/UI/Whistle.ogg'}}},  # a sound is no texture
            {'name': 'words', 'art_plan': {'ships_as': 'laid by script on mods/Kettles/Common/Textures/Kettles/Pot.png'}}])
        self.write('assets/kettles/requests/generated/run.json', [{'art_plan': {'ships_as': 'mods/Old/Common/Textures/Kettles/Pot.png'}}])
        self.write('assets/kettles/generated/pot/pot-1.json', {'art_plan': {'ships_as': 'mods/Old/Common/Textures/Kettles/Pot.png'}})
        self.assertEqual(moved(self.root), ([], 5))

    def test_no_request_names_a_picture_that_has_moved(self):
        found, read = moved(ROOT)
        self.assertGreater(read, 1000, 'the requests name thousands of paths under mods/: reading this few means the test reads the wrong place')
        self.assertEqual(found, [], f'{len(found)} paths in picture requests name a folder their picture has left; write the new place in the request '
                                    '(the run records under generated/ stay as they are):\n' + '\n'.join(found))


if __name__ == '__main__':
    unittest.main()
