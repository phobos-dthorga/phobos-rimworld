"""What towns' halls save loads as before (world industry slice 3, piece 4: docs/development/world-industry-slice-3.md, "Saves and removal").

D'thorga Industry 0.2.0 saves its halls as one line each, "town ID|kind|size|opened|met|sold|lacks|why", on GameComponent_PhobosHalls, and Signals
and Society 0.543.0 saves which towns had halls, so that removing Industry starts no hard times. Saves name the class, its keys, the kinds'
defNames, the choices' defNames and their stages' keys, so none may ever be renamed. This reads the C# and XML as text and holds them.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
HALLS = ROOT / 'src' / 'PhobosIndustry' / 'Halls' / 'GameComponent_PhobosHalls.cs'
WORLD = ROOT / 'src' / 'PhobosRadio' / 'Services' / 'LivingEconomy' / 'WorldIndustry.cs'
DEFS = ROOT / 'mods' / 'PhobosIndustry' / 'Common' / 'Defs' / 'Phobos' / 'Industry'
LOOK = re.compile(r'Scribe_\w+\.Look\(\s*ref\s+\w+!?\s*,\s*"(\w+)"')

# Industry 0.2.0. A new kind or choice is added here; one released is never taken out or renamed.
KINDS = {'PhobosHall_' + name for name in (
    'PreservingHouse', 'Brewhouse', 'MasonsYard', 'Joinery', 'Tannery', 'WeavingMill', 'Foundry', 'FuelWorks', 'ChemicalWorks', 'TailorsHall',
    'Apothecary', 'Armoury', 'Gunsmith', 'MachineShop', 'EngineeringWorks', 'ComponentWorks', 'ProstheticsWorkshop',
    'Shipyard')}
CHOICES = {'PhobosHallChoice_Build': ['plans', 'builds'], 'PhobosHallChoice_Grow': ['builds'], 'PhobosHallChoice_Close': ['winds'],
           # Industry 0.7.0: a place's closing stands with a hall's.
           'PhobosPlaceChoice_Close': ['winds'],
           # Industry 0.9.0: a town cleans the ground its smoke spoiled.
           'PhobosPlaceChoice_CleanUp': ['cleans']}


class HallSaveKeys(unittest.TestCase):
    def test_the_class_a_save_names_is_still_there_with_its_key(self):
        text = HALLS.read_text(encoding='utf-8')
        self.assertRegex(text, r'(?m)^namespace\s+Phobos\.Industry\.Halls\s*;')
        self.assertRegex(text, r'public sealed class GameComponent_PhobosHalls\s*:\s*GameComponent\b')
        self.assertEqual({'PhobosHalls_Lines'}, set(LOOK.findall(text)))

    def test_the_towns_with_halls_are_saved_by_signals_and_society(self):
        self.assertIn('PhobosIndustry_HallTowns', LOOK.findall(WORLD.read_text(encoding='utf-8')))

    def test_the_kinds_and_choices_a_save_names_are_still_there(self):
        kinds = re.findall(r'<defName>(\w+)</defName>', (DEFS / 'HallKinds.xml').read_text(encoding='utf-8'))
        self.assertEqual(KINDS, set(kinds))
        found = {}
        for body in re.findall(r'<Phobos\.Framework\.Initiatives\.PhobosInitiativeDef>(.*?)</Phobos\.', (DEFS / 'HallChoices.xml').read_text(encoding='utf-8'), re.S):
            found[re.search(r'<defName>(\w+)<', body).group(1)] = re.findall(r'<key>(\w+)</key>', body)
        self.assertEqual(CHOICES, found)


if __name__ == '__main__':
    unittest.main()
