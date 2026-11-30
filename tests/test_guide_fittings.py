"""Every vehicle fitting of ours has a row in the player guide's "Which part takes which fitting".

The owner asked for that section (30 Nov 2026) after twice finding fittings "missing" on the Busbar that were there under part names
they did not expect: the route kit under "sensor bar", the remote control kit under "control radio bay". A table written by hand goes
stale the day a fitting is added, so this test reads every PhobosVehicleFittingDef in our mods' XML and fails while its label is not
written in bold in that section of docs/player-guide/vehicle-workshop.md. It checks names only: what the guide says of each is still
read by eye.

For a next game: the check (every label of one kind of Def named in one section of one guide page) is game-free; what is RimWorld's is
the Def class name and the XML layout, which another game's mods would give as data.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
GUIDE = ROOT / 'docs' / 'player-guide' / 'vehicle-workshop.md'
SECTION = '### Which part takes which fitting'
FITTING = re.compile(r'<(Phobos\.VehicleSystems\.PhobosVehicleFittingDef)\b[^>]*>(.*?)</\1>', re.S)


def fitting_labels():
    """Each fitting's label by its defName, from every XML file under mods/ (abstract Defs, which have no label, are skipped)."""
    labels = {}
    for path in sorted((ROOT / 'mods').rglob('*.xml')):
        text = path.read_text(encoding='utf-8', errors='ignore')
        for match in FITTING.finditer(text):
            body = match.group(2)
            name = re.search(r'<defName>([^<]+)</defName>', body)
            label = re.search(r'<label>([^<]+)</label>', body)
            if name and label:
                labels[name.group(1)] = label.group(1).strip()
    return labels


def section_text():
    text = GUIDE.read_text(encoding='utf-8')
    start = text.index(SECTION)
    end = text.find('\n### ', start + len(SECTION))
    return text[start:end if end >= 0 else len(text)]


class GuideFittingsTests(unittest.TestCase):
    def test_fittings_are_found(self):
        self.assertGreater(len(fitting_labels()), 50, 'the reader found too few fittings: has the Def class or layout changed?')

    def test_every_fitting_has_a_row(self):
        named = {bold.lower() for bold in re.findall(r'\*\*([^*]+)\*\*', section_text())}
        missing = sorted(f'{label} ({name})' for name, label in fitting_labels().items() if label.lower() not in named)
        self.assertEqual([], missing, f'add each to "{SECTION[4:]}" in {GUIDE.relative_to(ROOT).as_posix()}, in bold, with its part')


if __name__ == '__main__':
    unittest.main()
