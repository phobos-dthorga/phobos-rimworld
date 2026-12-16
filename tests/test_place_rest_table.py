"""Places that sleep, PS12 and PS13 (docs/development/places-that-sleep.md): config/place-rest.json lists how each mod's per-map work stands
down on a resting map. A row that says "tie-in" names, in "skips", the method our own patch skips there; this holds that every such method is
patched in src/PhobosFramework/Places, and that every row says how it stands down in one of the ways the table's "about" allows. Its
"pocketMaps" list (fault-read B15) says which kinds of pocket map were read and may rest by themselves: the Framework's PocketRest.xml
ships exactly those, and every kind says what was read, when, and why."""
import json
import os
import re
import unittest
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE = os.path.join(ROOT, "config", "place-rest.json")
PLACES = os.path.join(ROOT, "src", "PhobosFramework", "Places")
WAYS = {"nothing", "harmless", "tie-in", "blocks", "left-to-it"}
POCKET_LIST = os.path.join(ROOT, "mods", "PhobosFramework", "Common", "Defs", "Phobos", "Framework", "PocketRest.xml")
POCKET_VERDICTS = {"rests", "never", "unread", "not-a-pocket-map"}


def shipped_pocket_kinds():
    """The (generator, package ID) pairs every PhobosPocketRestDef in the Framework's Defs lets rest."""
    root = ET.parse(POCKET_LIST).getroot()
    kinds = set()
    for list_def in root.iter("Phobos.Framework.Places.PhobosPocketRestDef"):
        for item in list_def.find("maps"):
            kinds.add((item.findtext("generator").strip(), item.findtext("mod").strip().lower()))
    return kinds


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

    # ---- Pocket maps that rest by themselves (fault-read B15, card places-pocket-rest) ----

    def test_every_pocket_kind_says_what_was_read(self):
        for kind in self.table["pocketMaps"]["kinds"]:
            with self.subTest(generator=kind["generator"]):
                self.assertIn(kind["verdict"], POCKET_VERDICTS)
                self.assertRegex(kind["read"], r"^\d{4}-\d{2}-\d{2}$")
                for field in ("mod", "packageId", "host", "source", "why"):
                    self.assertTrue(kind.get(field), field)

    def test_the_shipped_list_is_the_table_s_resting_kinds(self):
        rests = {(kind["generator"], kind["packageId"].lower()) for kind in self.table["pocketMaps"]["kinds"]
                 if kind["verdict"] == "rests"}
        for kind in self.table["pocketMaps"]["kinds"]:
            if kind["verdict"] == "rests":
                self.assertRegex(kind["generator"], r"^\w+$", "a listed kind names one map generator")
        self.assertEqual(rests, shipped_pocket_kinds(), "PocketRest.xml lists exactly the kinds the table says rest")

    def test_our_own_insides_never_rest_by_themselves(self):
        ours = {generator for generator, _ in shipped_pocket_kinds()}
        self.assertFalse(ours & {"PhobosVehicleCabinMap", "PhobosWalkInMap"})

    def test_no_row_blocks_resting_yet(self):
        # A blocking mod would need a refusal reason of its own (RestWait); none was found in M4, so there is none.
        self.assertFalse([row["mod"] for row in self.table["mods"] if row["standsDown"] == "blocks"])


if __name__ == "__main__":
    unittest.main()
