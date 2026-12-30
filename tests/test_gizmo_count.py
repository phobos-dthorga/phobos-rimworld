"""The button count (scripts/gizmo-count.py): what it reads of a made-up source tree and made-up Defs."""
import importlib.util
import io
from pathlib import Path
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location("gizmo_count", ROOT / "scripts" / "gizmo-count.py")
count = importlib.util.module_from_spec(SPEC)
sys.modules["gizmo_count"] = count
SPEC.loader.exec_module(count)

COMP = '''namespace Made.Up;

public class CompMadeUp : ThingComp
{
    private sealed class Kept
    {
        public int number;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in MadeUpButtons.For(this)) yield return gizmo;
        if (Prefs.DevMode)
        {
            yield return new Command_Action
            {
                defaultLabel = "DEV: fill",
            };
        }
    }
}
'''

BUTTONS = '''namespace Made.Up;

internal static class MadeUpButtons
{
    internal static IEnumerable<Gizmo> For(CompMadeUp comp)
    {
        // A comment naming new Command_Action is not a button.
        if (comp.HasLamp)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "MadeUp_Lamp".Translate(),
                isActive = () => comp.LampOn,
            };
        }
        foreach (string tape in comp.Tapes)
        {
            yield return new Command_Action
            {
                defaultLabel = "MadeUp_Play".Translate(tape),
                action = () => Find.WindowStack.Add(new FloatMenu(Options(tape))),
            };
        }
        if (comp.Running) yield return Stop(comp);
    }

    private static Command_Action Stop(CompMadeUp comp)
    {
        return new Command_Action
        {
            defaultLabel = "MadeUp_Stop".Translate(),
            action = comp.Stop,
        };
    }

    internal static Gizmo Orphan()
    {
        return new Command_Action { defaultLabel = "MadeUp_Orphan".Translate() };
    }
}
'''

KEYED = '''<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <MadeUp_Lamp>Lamp</MadeUp_Lamp>
  <MadeUp_Play>Play {0}</MadeUp_Play>
  <MadeUp_Stop>Stop the tape</MadeUp_Stop>
</LanguageData>
'''

DEFS = '''<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <Made.LoadoutDef Name="MadeUpBase">
    <defName>MadeUpLoadout_Base</defName>
    <loads>
      <li>
        <name>lights</name>
        <label>lights</label>
        <toggle>true</toggle>
      </li>
      <li>
        <name>ignition</name>
        <label>ignition</label>
      </li>
    </loads>
  </Made.LoadoutDef>
  <Made.LoadoutDef ParentName="MadeUpBase">
    <defName>MadeUpLoadout_Truck</defName>
    <loads>
      <li>
        <name>winch</name>
        <label>winch</label>
        <toggle>true</toggle>
        <available Class="Made.When_Fitted" />
      </li>
    </loads>
  </Made.LoadoutDef>
</Defs>
'''


class GizmoCount(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        root = Path(self.folder.name)
        (root / "src" / "Made").mkdir(parents=True)
        (root / "src" / "Made" / "CompMadeUp.cs").write_text(COMP, encoding="utf-8")
        (root / "src" / "Made" / "MadeUpButtons.cs").write_text(BUTTONS, encoding="utf-8")
        keyed = root / "mods" / "Made" / "Languages" / "English" / "Keyed"
        keyed.mkdir(parents=True)
        (keyed / "Made.xml").write_text(KEYED, encoding="utf-8")
        (root / "mods" / "Made" / "Defs").mkdir()
        (root / "mods" / "Made" / "Defs" / "Loadouts.xml").write_text(DEFS, encoding="utf-8")
        self.src, self.mods = root / "src", root / "mods"
        self.data = count.read_source(self.src, count.english(self.mods))

    def tearDown(self):
        self.folder.cleanup()

    def site(self, label):
        return next(site for site in self.data["sites"] if site["label"] == label)

    def test_every_button_is_found_once_and_a_comment_is_not_one(self):
        self.assertEqual(sorted(site["label"] for site in self.data["sites"]),
                         ["DEV: fill", "Lamp", "MadeUp_Orphan", "Play {0}", "Stop the tape"])

    def test_kinds(self):
        self.assertEqual(self.site("Lamp")["kind"], "switch")
        self.assertEqual(self.site("Play {0}")["kind"], "menu")
        self.assertEqual(self.site("Stop the tape")["kind"], "stop")
        self.assertEqual(self.site("DEV: fill")["kind"], "dev-only")

    def test_a_button_made_in_a_loop_is_one_per_item(self):
        self.assertTrue(self.site("Play {0}")["perItem"])
        self.assertFalse(self.site("Lamp")["perItem"])

    def test_the_nearest_condition_is_kept(self):
        self.assertEqual(self.site("Lamp")["condition"], "comp.HasLamp")

    def test_a_host_reaches_buttons_through_other_button_methods_and_a_nested_class_is_not_the_host(self):
        found = count.hosts(self.data)
        self.assertEqual([host["host"] for host in found], ["CompMadeUp"])
        self.assertEqual(sorted(site["label"] for site in found[0]["buttons"]), ["DEV: fill", "Lamp", "Play {0}", "Stop the tape"])
        self.assertEqual(found[0]["count"], 3, "the dev-only button is not counted")
        self.assertEqual(found[0]["perItem"], 1)

    def test_a_loadout_takes_its_parents_switches_and_only_switches(self):
        found = count.read_loads(self.mods)
        mine = count.vehicle_loads(found, "MadeUpLoadout_Truck")
        self.assertEqual([(load["name"], load["available"]) for load in mine], [("winch", "When_Fitted"), ("lights", "")])

    def test_the_reports_print(self):
        for arguments in (["totals"], ["list", "--over", "1"], ["host", "MadeUp"], ["loads"], ["loads", "--loadout", "MadeUpLoadout_Truck"]):
            out = io.StringIO()
            self.assertEqual(count.main(arguments + ["--src", str(self.src), "--mods", str(self.mods)], out), 0, arguments)
            self.assertIn("#", out.getvalue())


if __name__ == "__main__":
    unittest.main()
