"""The framework homes check (scripts/framework-homes.py): what it refuses of a file new to D'thorga Framework's core, on a made-up
tree, and that the real table names only homes that exist."""
import importlib.util
import json
from pathlib import Path
import sys
import unittest

ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location("framework_homes", ROOT / "scripts" / "framework-homes.py")
homes = importlib.util.module_from_spec(SPEC)
sys.modules["framework_homes"] = homes
SPEC.loader.exec_module(homes)


class Files:
    """A tree made of a dict, with the three calls the tool makes."""

    def __init__(self, files):
        self.files = files

    def glob(self, *patterns):
        compiled = [homes.tree.compile_glob(pattern) for pattern in patterns]
        return sorted(name for name in self.files if any(pattern.match(name) for pattern in compiled))

    def read_text(self, name, encoding="utf-8"):
        return self.files[name]

    def is_file(self, name):
        return name in self.files


def core_file(namespace, name, body=""):
    return f"namespace Phobos.Framework.{namespace}\n{{\n    public static class {name} {{ {body} }}\n}}\n"


def user(namespace, name):
    return f"using Phobos.Framework.{namespace};\nnamespace Other\n{{\n    class Uses {{ object o = typeof({name}); }}\n}}\n"


def table(**folders):
    return {
        "core": "src/PhobosFramework", "source": "src", "coreMod": "PhobosFramework",
        "families": {"vehicle part": ["PhobosFramework.Vehicles"], "PhobosRadioFramework": ["PhobosRadio"]},
        "coreModParts": {"VehicleFramework": "vehicle part"},
        "needs": {"PhobosIndustry": ["PhobosRadioFramework"]},
        "folders": {name: {"home": home} for name, home in folders.items()},
        "baseline": [], "shared": [],
    }


def problems(files, the_table):
    tree = Files(files)
    return homes.check(tree, the_table, homes.Reading(tree, the_table))


class NewCoreFiles(unittest.TestCase):
    def test_one_mod_alone_is_refused_and_named(self):
        found = problems({
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
        }, table(Sky="core"))
        self.assertEqual(len(found), 1)
        self.assertIn("only PhobosRadioFramework uses it", found[0])

    def test_two_mods_pass(self):
        found = problems({
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
            "src/PhobosFramework.Vehicles/Uses.cs": user("Sky", "Stars"),
        }, table(Sky="core"))
        self.assertEqual(found, [])

    def test_a_tie_in_counts_as_its_mod(self):
        found = problems({
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
            "src/PhobosRadio.Vehicles/Uses.cs": user("Sky", "Stars"),
        }, table(Sky="core"))
        self.assertEqual(len(found), 1)

    def test_a_mod_that_needs_the_other_is_not_a_second_user(self):
        found = problems({
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
            "src/PhobosIndustry/Uses.cs": user("Sky", "Stars"),
        }, table(Sky="core"))
        self.assertEqual(len(found), 1)
        self.assertIn("only PhobosRadioFramework uses it", found[0])

    def test_xml_naming_the_class_in_full_is_a_use(self):
        found = problems({
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
            "mods/PhobosChemistry/Defs/A.xml": '<li Class="Phobos.Framework.Sky.Stars" />',
            "mods/PhobosFramework/Defs/Own.xml": '<li Class="Phobos.Framework.Sky.Stars" />',
        }, table(Sky="core"))
        self.assertEqual(found, [])

    def test_the_cores_own_xml_is_no_second_user(self):
        found = problems({
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
            "mods/PhobosFramework/Defs/Own.xml": '<li Class="Phobos.Framework.Sky.Stars" />',
        }, table(Sky="core"))
        self.assertEqual(len(found), 1)

    def test_a_folder_bound_for_a_mod_takes_no_new_file(self):
        found = problems({
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
            "src/PhobosFramework.Vehicles/Uses.cs": user("Sky", "Stars"),
        }, table(Sky="PhobosRadioFramework"))
        self.assertEqual(len(found), 1)
        self.assertIn("belongs to PhobosRadioFramework", found[0])

    def test_a_folder_bound_for_a_mod_says_what_becomes_of_the_cores_own_defs(self):
        files = {
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
            "mods/PhobosFramework/Common/Defs/Hall.xml": '<li Class="Phobos.Framework.Sky.Stars" />',
        }
        the_table = {**table(Sky="PhobosRadioFramework"), "baseline": ["Sky/Stars.cs"]}
        found = problems(files, the_table)
        self.assertEqual(len(found), 1)
        self.assertIn("the core's own Defs name its classes (Hall.xml)", found[0])
        the_table["folders"]["Sky"]["coreDefs"] = "the owner's card decides"
        self.assertEqual(problems(files, the_table), [])
        # A folder whose home is the core has nothing to say: its Defs stay where its code is.
        self.assertEqual(problems(files, {**table(Sky="core"), "baseline": ["Sky/Stars.cs"]}), [])

    def test_a_tie_in_folders_xml_is_not_the_cores_own(self):
        tree = Files({
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Cabins.xml": '<li Class="Phobos.Framework.Sky.Stars" />',
        })
        reading = homes.Reading(tree, table(Sky="vehicle part"))
        self.assertEqual(reading.folder_core_defs("Sky"), [])
        self.assertEqual(dict(reading.users["Sky/Stars.cs"]), {"vehicle part": 1})

    def test_a_helper_of_a_folder_bound_for_a_mod_is_that_mods(self):
        found = problems({
            "src/PhobosFramework/Rules/StarRule.cs": core_file("Rules", "StarRule"),
            "src/PhobosFramework/Sky/Stars.cs": "using Phobos.Framework.Rules;\n" + core_file("Sky", "Stars", "object o = typeof(StarRule);"),
        }, {**table(Sky="PhobosRadioFramework", Rules="core"), "baseline": ["Sky/Stars.cs"]})
        self.assertEqual(len(found), 1)
        self.assertIn("only PhobosRadioFramework uses it", found[0])

    def test_what_every_player_pays_for_needs_a_reason(self):
        files = {
            "src/PhobosFramework/Sky/Stars.cs": "namespace Phobos.Framework.Sky\n{\n    public class Stars : GameComponent { }\n}\n",
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
            "src/PhobosFramework.Vehicles/Uses.cs": user("Sky", "Stars"),
        }
        found = problems(files, table(Sky="core"))
        self.assertEqual(len(found), 1)
        self.assertIn("every player pays for it", found[0])
        allowed = table(Sky="core")
        allowed["shared"] = [{"path": "Sky/Stars.cs", "mods": ["PhobosRadioFramework", "vehicle part"], "why": "both read the sky"}]
        self.assertEqual(problems(files, allowed), [])

    def test_the_baseline_is_left_alone_and_a_gone_file_is_reported(self):
        files = {
            "src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars"),
            "src/PhobosRadio/Uses.cs": user("Sky", "Stars"),
        }
        kept = table(Sky="core")
        kept["baseline"] = ["Sky/Stars.cs"]
        self.assertEqual(problems(files, kept), [])
        kept["baseline"].append("Sky/Gone.cs")
        found = problems(files, kept)
        self.assertEqual(len(found), 1)
        self.assertIn("check --write", found[0])

    def test_a_folder_with_no_row_is_refused(self):
        found = problems({"src/PhobosFramework/Sky/Stars.cs": core_file("Sky", "Stars")}, {**table(), "baseline": ["Sky/Stars.cs"]})
        self.assertEqual(len(found), 1)
        self.assertIn("has no row", found[0])


class TheRealTable(unittest.TestCase):
    def test_every_home_is_the_core_a_mod_or_a_part(self):
        real = json.loads((ROOT / homes.TABLE).read_text(encoding="utf-8"))
        allowed = {homes.CORE} | set(real["families"]) | {path.name for path in (ROOT / "mods").iterdir() if path.is_dir()}
        for folder, row in real["folders"].items():
            self.assertIn(row["home"], allowed, folder)
            self.assertTrue(row.get("why"), f"{folder} says no reason")
        self.assertEqual(real["baseline"], sorted(set(real["baseline"])))
        for row in real["shared"]:
            self.assertTrue(row.get("why") and row.get("mods"), row.get("path"))


if __name__ == "__main__":
    unittest.main()
