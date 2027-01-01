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


PART = "src/PhobosFramework.Vehicles/"
PART_XML = "mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/"


def part_file(name, body="", kind="class"):
    return f"namespace Phobos.VehicleSystems\n{{\n    public {kind} {name} {{ {body} }}\n}}\n"


def defs_xml(*each):
    return "<Defs>" + "".join(each) + "</Defs>"


def a_def(kind, name, body=""):
    return f"<{kind}><defName>{name}</defName>{body}</{kind}>"


class ThePartsOwnDefs(unittest.TestCase):
    """framework-homes.py defs: whose a part's Defs and code are, with its own Defs read (slice fh-s10)."""

    RULES = {"offered": {"LoadoutDef": {}, "FittingDef": {"roles": "partRoles/li/role"}}, "byThemselves": ["WorkGiverDef"]}

    def read(self, files):
        tree = Files(files)
        the_table = {**table(), "parts": {"vehicle part": {"path": "src/PhobosFramework.Vehicles"}}}
        reading = homes.Reading(tree, the_table, "vehicle part")
        return homes._framework_defs.Defs(tree, reading, self.RULES, homes.strip, homes.family_of, homes.OWN)

    def test_code_a_def_of_the_part_names_is_the_mods_that_alone_names_the_def(self):
        read = self.read({
            PART + "Systems/Boiler.cs": part_file("Boiler"),
            PART_XML + "Systems.xml": defs_xml(a_def("SystemDef", "Phobos_Boiler", "<worker>Phobos.VehicleSystems.Boiler</worker>")),
            "mods/PhobosVehicles/Defs/Train.xml": defs_xml(a_def("LoadoutDef", "Train", "<def>Phobos_Boiler</def>")),
        })
        row = read.report()["mods"]["PhobosVehicles"]
        self.assertEqual([each["name"] for each in row["defs"]], ["Phobos_Boiler"])
        self.assertEqual([each["file"] for each in row["alone"]], ["Systems/Boiler.cs"])

    def test_what_a_loadout_for_any_vehicle_names_stays(self):
        read = self.read({
            PART_XML + "Systems.xml": defs_xml(a_def("SystemDef", "Phobos_Cooling"), a_def("LoadoutDef", "Phobos_Land", "<def>Phobos_Cooling</def>")),
            "mods/PhobosVehicles/Defs/Truck.xml": defs_xml(a_def("LoadoutDef", "Truck", "<def>Phobos_Cooling</def>")),
        })
        self.assertEqual(read.report()["mods"], {})
        self.assertEqual(read.explain("Phobos_Cooling")[0]["byData"], "offered to everything it suits")

    def test_a_fitting_is_the_mods_that_alone_gives_the_role_it_needs(self):
        role = "<partRoles><li><role>{}</role></li></partRoles>"
        read = self.read({
            PART_XML + "Fittings.xml": defs_xml(a_def("FittingDef", "Phobos_Galley", "<roles><li>GalleyBay</li></roles>"),
                                                a_def("FittingDef", "Phobos_Radiator", "<roles><li>Radiator</li></roles>"),
                                                a_def("FittingDef", "Phobos_Hoist", "<roles><li>HoistMount</li></roles>"),
                                                a_def("LoadoutDef", "Phobos_Land", role.format("Radiator"))),
            "mods/PhobosVehicles/Defs/Hercules.xml": defs_xml(a_def("LoadoutDef", "Hercules", role.format("GalleyBay"))),
            "mods/PhobosVehicles/Patches/Huey.xml": "<Patch><Operation><xpath>Defs/LoadoutDef/partRoles</xpath><value><li><role>HoistMount</role>"
                                                    "</li></value></Operation></Patch>",
        })
        self.assertEqual([each["name"] for each in read.report()["mods"]["PhobosVehicles"]["defs"]], ["Phobos_Galley", "Phobos_Hoist"])

    def test_shared_code_that_names_it_is_counted_and_what_goes_along_is_named(self):
        read = self.read({
            PART + "Systems/Sonar.cs": part_file("Sonar", "object o = typeof(SonarRule); string job = \"Phobos_Listen\";"),
            PART + "Rules/SonarRule.cs": part_file("SonarRule"),
            PART + "Systems/Conditions.cs": part_file("Conditions", "object o = typeof(Sonar);"),
            PART_XML + "Jobs.xml": defs_xml(a_def("JobDef", "Phobos_Listen")),
            "mods/PhobosVehicles/Defs/Boat.xml": defs_xml(a_def("ThingDef", "Boat", '<li Class="Phobos.VehicleSystems.Sonar" />')),
            "src/PhobosRadio/Uses.cs": "using Phobos.VehicleSystems;\nnamespace Other\n{\n    class Uses { object o = typeof(Conditions); }\n}\n",
        })
        row = read.report()["mods"]["PhobosVehicles"]
        self.assertEqual(row["alone"], [])
        self.assertEqual([(each["file"], each["calledBy"]) for each in row["byData"]], [("Systems/Sonar.cs", ["Systems/Conditions.cs"])])
        self.assertEqual([each["file"] for each in row["along"]], ["Rules/SonarRule.cs"])
        self.assertEqual([each["name"] for each in row["defsAlong"]], ["Phobos_Listen"])

    def test_a_class_in_several_files_is_one_and_never_calls_itself(self):
        read = self.read({
            PART + "Dig/DigRun.cs": part_file("DigRun", "void A() { }", "partial class"),
            PART + "Dig/DigRun.Orders.cs": part_file("DigRun", "DigRun other;", "partial class"),
            "mods/PhobosVehicles/Defs/Digger.xml": defs_xml(a_def("ThingDef", "Digger", '<li Class="Phobos.VehicleSystems.DigRun" />')),
        })
        alone = read.report()["mods"]["PhobosVehicles"]["alone"]
        self.assertEqual([(each["file"], each["files"]) for each in alone], [("Dig/DigRun.cs", 2)])

    def test_words_a_player_reads_name_nothing_and_a_build_menu_keeps(self):
        read = self.read({
            PART_XML + "Things.xml": defs_xml(a_def("ThingDef", "Phobos_Bench", "<designationCategory>Production</designationCategory>"),
                                              a_def("SoundDef", "Phobos_Hum")),
            "mods/PhobosVehicles/Defs/Uses.xml": defs_xml(a_def("ThingDef", "Uses", "<description>Phobos_Hum</description><at>Phobos_Bench</at>")),
        })
        self.assertEqual(read.report()["mods"], {})
        self.assertEqual(read.explain("Phobos_Hum")[0]["byData"], "works with nobody naming it")
        self.assertEqual(read.explain("Phobos_Bench")[0]["byData"], "on the build menu, or made at a bench")


class TheRealTable(unittest.TestCase):
    def test_every_kind_of_def_the_table_sorts_is_one_a_part_has(self):
        real = json.loads((ROOT / homes.TABLE).read_text(encoding="utf-8"))
        rules = real["parts"]["vehicle part"]["defs"]
        text = "".join(path.read_text(encoding="utf-8-sig") for path in
                       (ROOT / "mods/PhobosFramework/Mods/VehicleFramework/Common/Defs").rglob("*.xml"))
        for kind in [*rules["offered"], *rules["byThemselves"]]:
            self.assertRegex(text, rf"<(?:[\w.]+\.)?{kind}[ >]", f"{kind} is in the table, and the part has no such Def")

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
