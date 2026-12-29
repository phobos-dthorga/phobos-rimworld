"""The checks that keep the design records sorted (30 Dec 2026, docs/development/archive/records-sorted.md): a record sits in its
subject's folder, is listed once, keeps its name for good, and opens with one short status line."""
from pathlib import Path
import importlib.util
import json
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]


def load(name):
    spec = importlib.util.spec_from_file_location(name.replace("-", "_"), ROOT / "scripts" / f"{name}.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


index = load("check-doc-index")
status = load("check-doc-status")
STATUS = "# A record\n\n**Status (30 Dec 2026):** design only.\n"


class DocIndexTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name).resolve()
        self.write("docs/development/README.md", "- [Building](building.md): living.\n- [Radio](radio/README.md): one.\n"
                                                 "- [Archive](archive/README.md): finished.\n")
        self.write("docs/development/building.md", "# Building\n")
        self.write("docs/development/radio/README.md", "- [Masts](masts.md) (1 Dec 2026): masts. Built.\n")
        self.write("docs/development/radio/masts.md", STATUS)
        self.write("docs/development/archive/README.md", "- [Old](old.md): an old one,\n  told on two lines.\n")
        self.write("docs/development/archive/old.md", "# Old\n")
        self.write("config/moved-records.json", json.dumps({"records": {"gone": {"now": "docs/development/radio/masts.md", "part": "gone"}}}))

    def write(self, name, text):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8")

    def faults(self):
        return "\n".join(index.check(self.root))

    def test_a_sorted_tree_has_no_faults(self):
        self.assertEqual("", self.faults())

    def test_a_loose_record_is_refused(self):
        self.write("docs/development/loose.md", STATUS)
        self.assertIn("loose.md: a record belongs in its subject's folder", self.faults())

    def test_an_unlisted_record_and_an_unlisted_folder_are_refused(self):
        self.write("docs/development/radio/new.md", STATUS)
        self.write("docs/development/space/README.md", "- [Orbit](orbit.md): one.\n")
        self.write("docs/development/space/orbit.md", STATUS)
        self.assertIn("radio/README.md: new.md is not listed", self.faults())
        self.assertIn("the folder space/ is not listed", self.faults())

    def test_two_records_never_share_a_name(self):
        self.write("docs/development/archive/masts.md", "# Masts\n")
        self.write("docs/development/archive/README.md", "- [Old](old.md)\n- [Masts](masts.md)\n")
        self.assertIn("masts: two records share this name", self.faults())

    def test_a_merged_name_still_leads_somewhere(self):
        self.assertEqual("docs/development/radio/masts.md#gone", index.find(self.root, "docs/development/gone.md"))
        self.assertEqual("docs/development/archive/old.md", index.find(self.root, "old"))
        self.assertIsNone(index.find(self.root, "never-was"))

    def test_code_may_name_a_record_by_an_older_path_but_config_may_not(self):
        self.write("src/A.cs", "// docs/development/masts.md, docs/development/gone.md\n")
        self.write("src/B.cs", "// docs/development/lost.md\n")
        self.write("config/a.json", '{"record": "docs/development/masts.md"}')
        subprocess.run(["git", "init", "-q"], cwd=self.root, check=True, stdin=subprocess.DEVNULL)
        subprocess.run(["git", "-c", "core.fsmonitor=false", "add", "-A"], cwd=self.root, check=True, stdin=subprocess.DEVNULL)
        faults = self.faults()
        self.assertNotIn("src/A.cs", faults)
        self.assertIn("src/B.cs: names docs/development/lost.md", faults)
        self.assertIn("config/a.json: docs/development/masts.md is not there", faults)
        self.assertIn("now: docs/development/radio/masts.md", faults)


class DocStatusTests(unittest.TestCase):
    def test_a_short_status_passes_and_a_long_or_missing_one_does_not(self):
        self.assertEqual([], status.status_problems("a.md", STATUS))
        self.assertIn("no **Status (date):** line", status.status_problems("a.md", "# A record\n\nWords.\n")[0])
        long = "# A record\n\n**Status (30 Dec 2026):** " + "word " * 100 + "\n\n## More\n"
        self.assertIn("most 90", status.status_problems("a.md", long)[0])

    def test_a_long_story_below_the_opening_is_no_fault(self):
        self.assertEqual([], status.status_problems("a.md", STATUS + "\n## Status until 30 Dec 2026\n\n**Status (1 Dec 2026):** " + "word " * 300))


if __name__ == "__main__":
    unittest.main()
