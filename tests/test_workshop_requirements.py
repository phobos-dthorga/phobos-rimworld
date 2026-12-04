"""What a mod tells the game it needs, and what it tells Steam, agree (the owner's first uploads, 5 Dec 2026).

PhobosRadioFramework's About.xml named the framework and the Workshop catalogue did not, so Steam was never told. And once a mod of ours
is on the Workshop, the others' About.xml must link to its page, or the game's mod list sends a player who lacks it to GitHub.
"""
import json
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def abouts():
    return {path.parents[1].name: ET.parse(path).getroot() for path in sorted((ROOT / 'mods').glob('*/About/About.xml'))}


class WorkshopRequirements(unittest.TestCase):
    def setUp(self):
        self.abouts = abouts()
        self.catalogue = json.loads((ROOT / 'config/workshop-publishing.json').read_text(encoding='utf-8'))['mods']
        self.ids = {about.findtext('packageId').strip().lower(): mod for mod, about in self.abouts.items()}

    def needs(self, mod):
        """[(our mod, its entry in this mod's dependencies)]."""
        return [(self.ids[entry.findtext('packageId').strip().lower()], entry)
                for entry in self.abouts[mod].findall('modDependencies/li')
                if entry.findtext('packageId').strip().lower() in self.ids]

    def test_the_catalogue_lists_what_about_lists(self):
        for mod in self.abouts:
            with self.subTest(mod):
                self.assertEqual(sorted(self.catalogue[mod]['requires']), sorted(other for other, _ in self.needs(mod)))

    def test_a_mod_of_ours_on_the_workshop_is_linked_to(self):
        for mod in self.abouts:
            for other, entry in self.needs(mod):
                number = self.catalogue[other].get('itemId')
                with self.subTest(mod, needs=other):
                    if number:
                        self.assertTrue((entry.findtext('steamWorkshopUrl') or '').endswith(number))


if __name__ == '__main__':
    unittest.main()
