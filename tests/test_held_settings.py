"""A setting of ours that another mod holds (src/PhobosRadio/HeldSettings.cs) is not asked by the setup wizard beside that mod.

The settings window greys such a setting out by itself; the wizard's question is a Def, so it names the other mod under ``unlessMods``.
Without that the wizard would offer a choice that changes nothing.
"""
from __future__ import annotations

import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
HELD = ROOT / "src" / "PhobosRadio" / "HeldSettings.cs"
QUESTIONS = ROOT / "mods" / "PhobosRadioFramework" / "Common" / "Defs"
QUESTION = "Phobos.Framework.Setup.PhobosSetupQuestionDef"


def held_settings() -> list[tuple[str, str]]:
    """Each held setting's ID and the package ID of the mod that holds it."""
    code = HELD.read_text(encoding="utf-8")
    mods = dict(re.findall(r'const string (\w+) = "([^"]+)";', code))
    return [(setting, mods[mod]) for setting, mod in re.findall(r'HeldSetting \w+ = new\("([^"]+)", (\w+),', code)]


def questions() -> list[ET.Element]:
    return [q for path in sorted(QUESTIONS.rglob("*.xml")) for q in ET.parse(path).getroot().iter(QUESTION)]


class HeldSettingsTests(unittest.TestCase):
    def test_the_list_is_read(self):
        self.assertIn(("radio.orbitalHomesCircle", "cjessop.hardburnoverhaul"), held_settings())

    def test_the_wizard_never_asks_a_setting_another_mod_holds(self):
        for setting, mod in held_settings():
            for question in questions():
                named = {node.text for node in question.iter("setting")}
                if setting not in named:
                    continue
                unless = {(li.text or "").lower() for li in question.findall("unlessMods/li")}
                self.assertIn(mod.lower(), unless, f"{question.findtext('defName')} asks {setting}, which {mod} holds")


if __name__ == "__main__":
    unittest.main()
