"""Places that sleep, PS12 and PS13 (docs/development/places-that-sleep.md): config/place-rest.json lists how each mod's per-map work stands
down on a resting map. A row that says "tie-in" names, in "skips", the method our own patch skips there; this holds that every such method is
patched in src/PhobosFramework/Places, and that every row says how it stands down in one of the ways the table's "about" allows."""
import json
import os
import re
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE = os.path.join(ROOT, "config", "place-rest.json")
PLACES = os.path.join(ROOT, "src", "PhobosFramework", "Places")
WAYS = {"nothing", "harmless", "tie-in", "blocks", "left-to-it"}


def places_code():
    text = []
    for name in sorted(os.listdir(PLACES)):
        if name.endswith(".cs"):
            with open(os.path.join(PLACES, name), encoding="utf-8") as f:
                text.append(f.read())
    return "\n".join(text)


class PlaceRestTableTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with open(TABLE, encoding="utf-8") as f:
            cls.table = json.load(f)
        cls.code = places_code()

    def test_every_row_says_how_it_stands_down(self):
        for row in self.table["mods"]:
            with self.subTest(mod=row["mod"], target=row.get("target")):
                self.assertIn(row["standsDown"], WAYS)

    def test_every_tie_in_names_what_it_skips(self):
        for row in self.table["mods"]:
            with self.subTest(mod=row["mod"]):
                if row["standsDown"] == "tie-in":
                    self.assertRegex(row.get("skips") or "", r"^[\w.]+:\w+$")
                else:
                    self.assertFalse(row.get("skips"), "only a tie-in names a method it skips")

    def test_every_skip_is_patched_in_the_places_code(self):
        for row in self.table["mods"]:
            if row["standsDown"] != "tie-in":
                continue
            type_name, method = row["skips"].split(":")
            with self.subTest(skips=row["skips"]):
                # Found by name: the type's full name in quotes, and the method's name in quotes beside it.
                self.assertIn('"' + type_name + '"', self.code, "the type is looked up by its full name")
                self.assertRegex(self.code, re.escape('"' + type_name + '"') + r"[^;]*\"" + re.escape(method) + '"',
                                 "the method is found on that type by its name")

    def test_no_row_blocks_resting_yet(self):
        # A blocking mod would need a refusal reason of its own (RestWait); none was found in M4, so there is none.
        self.assertFalse([row["mod"] for row in self.table["mods"] if row["standsDown"] == "blocks"])


if __name__ == "__main__":
    unittest.main()
