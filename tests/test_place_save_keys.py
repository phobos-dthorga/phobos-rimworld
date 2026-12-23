"""What places on the world map save loads as before (world industry slice 4, piece 3: docs/development/world-industry-slice-4.md, "Saves and removal").

D'thorga Industry 0.4.0 saves its places in its own record, GameComponent_PhobosIndustryPlaces: one item a place, each value under its own key, so a save
check can read a place's town. The marks on the world map are never saved: their Def says so, and they are made again after a load, so a save holds no
world object of ours. Saves name the class, its keys and each place's keys, so none may ever be renamed. This reads the C# and XML as text and holds them.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PLACES = ROOT / 'src' / 'PhobosIndustry' / 'Places'
BOOK = PLACES / 'GameComponent_PhobosIndustryPlaces.cs'
MARK = PLACES / 'WorldObject_PhobosIndustryPlace.cs'
DEFS = ROOT / 'mods' / 'PhobosIndustry' / 'Common' / 'Defs' / 'Phobos' / 'Industry'
SETTINGS = ROOT / 'src' / 'PhobosIndustry' / 'IndustryMod.cs'
LOOK = re.compile(r'Scribe_\w+\.Look\(\s*ref\s+\w+!?\s*,\s*"(\w+)"')

# Industry 0.4.0. A new key is added here; one released is never taken out or renamed.
BOOK_KEYS = {'PhobosIndustryPlaces_Places', 'PhobosIndustryPlaces_ClosedQuadrum', 'PhobosIndustryPlaces_ClosedCount'}
PLACE_KEYS = {'PhobosIndustryPlace_' + name for name in (
    'Kind', 'Tile', 'Town', 'Family', 'Ground', 'Digs', 'Stage', 'StageSince', 'Founded', 'Deposit', 'Worked', 'Left', 'Was', 'Why')}


def class_body(text, declaration):
    """The text of a class from its declaration to the next type declared at the file's top level."""
    start = text.index(declaration)
    following = re.search(r'(?m)^(?:\[[^\]]+\]\s*)?(?:public |internal |static |sealed )*(?:class|enum|interface|readonly record struct|record) ', text[start + len(declaration):])
    return text[start:start + len(declaration) + following.start()] if following else text[start:]


class PlaceSaveKeys(unittest.TestCase):
    def test_the_classes_a_save_names_are_still_there_with_their_keys(self):
        text = BOOK.read_text(encoding='utf-8')
        self.assertRegex(text, r'(?m)^namespace\s+Phobos\.Industry\.Places\s*;')
        place = class_body(text, 'public sealed class IndustryPlace : IExposable')
        book = class_body(text, 'public sealed class GameComponent_PhobosIndustryPlaces : GameComponent')
        self.assertEqual(PLACE_KEYS, set(LOOK.findall(place)))
        self.assertEqual(BOOK_KEYS, set(LOOK.findall(book)))

    def test_the_mark_on_the_world_map_is_never_saved(self):
        defs = (DEFS / 'WorldObjects.xml').read_text(encoding='utf-8')
        body = re.search(r'<WorldObjectDef>(.*?)</WorldObjectDef>', defs, re.S).group(1)
        self.assertIn('<defName>PhobosIndustry_Place</defName>', body)
        self.assertIn('<worldObjectClass>Phobos.Industry.Places.WorldObject_PhobosIndustryPlace</worldObjectClass>', body)
        self.assertIn('<saved>false</saved>', body)
        # No picture of the game's or anybody else's stands in for a kind's own (assets/AGENTS.md).
        self.assertNotIn('<texture>', body)
        self.assertNotIn('<expandingIconTexture>', body)
        mark = MARK.read_text(encoding='utf-8')
        self.assertRegex(mark, r'public class WorldObject_PhobosIndustryPlace\s*:\s*WorldObject\b')
        self.assertEqual([], LOOK.findall(mark), 'the mark saves nothing: its place is kept by the book')

    def test_the_mark_does_no_work_on_the_tick(self):
        # The game calls every world object each tick: ours overrides nothing there, and its Def gives it no parts that tick.
        mark = MARK.read_text(encoding='utf-8')
        self.assertNotRegex(mark, r'override\s+\w+\s+Tick(?:Interval)?\s*\(')
        self.assertNotIn('<comps>', (DEFS / 'WorldObjects.xml').read_text(encoding='utf-8'))
        book = BOOK.read_text(encoding='utf-8')
        self.assertNotRegex(book, r'override\s+void\s+GameComponent(?:Tick|Update|OnGUI)\s*\(')

    def test_nothing_is_opened_before_the_land_is_known(self):
        # After a load territory is not worked out yet (Territory.WorkedOutAt is -1) and every tile answers "nobody's".
        book = BOOK.read_text(encoding='utf-8')
        opens = book[book.index('public PlaceOpened Open('):]
        self.assertLess(opens.index('Territory.WorkedOutAt < 0'), opens.index('Territory.TownAt('))
        self.assertLess(opens.index('Territory.TownAt('), opens.index('new IndustryPlace'))

    def test_the_cap_setting_keeps_its_key_and_its_default(self):
        text = SETTINGS.read_text(encoding='utf-8')
        self.assertIn('PhobosIndustry_PlacesOnMap', LOOK.findall(text))
        self.assertRegex(text, r'PlacesMost\s*=\s*100\b')
        self.assertRegex(text, r'Look\(ref placesOnMap, "PhobosIndustry_PlacesOnMap", 40\)')


if __name__ == '__main__':
    unittest.main()
