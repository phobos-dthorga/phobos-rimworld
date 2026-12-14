"""Every mod's Workshop page gives its setup card a list of what it does (the welcome kit, phobos-modkit 1.244.0; mods/AGENTS.md).

The bullets under a page's [h2]What it does[/h2] that open in bold become the card's features, each bold lead one short line, and are
generated into the mod at every install and upload. So a page with no such list gives a card with nothing on it, and a long lead
crowds the card: this holds both, through the kit's own reader of the page.
"""
import json
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
KIT = ROOT / 'external' / 'phobos-modkit' / 'python'
if str(KIT) not in sys.path:
    sys.path.insert(0, str(KIT))

from phobos_modkit.welcome import features  # noqa: E402

LONGEST_LEAD = 48   # characters a bold lead may run to before it wraps on the card (agent's limit, 14 Dec 2026)


class WhatItDoes(unittest.TestCase):
    def setUp(self):
        self.mods = sorted(json.loads((ROOT / 'config/workshop-publishing.json').read_text(encoding='utf-8'))['mods'])

    def test_every_page_lists_features_with_short_leads(self):
        self.assertTrue(self.mods)
        for mod in self.mods:
            with self.subTest(mod):
                page = ROOT / 'workshop' / mod / 'page.bbcode'
                found = features.features(page.read_text(encoding='utf-8-sig'))
                self.assertTrue(found, f'{page.relative_to(ROOT)} has no bullets with a bold lead under [h2]What it does[/h2]')
                for feature in found:
                    self.assertLessEqual(len(feature.label), LONGEST_LEAD, f'{mod}: shorten the bold lead "{feature.label}"')


if __name__ == '__main__':
    unittest.main()
