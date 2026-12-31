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
# 0.5.0: Closed, Shut, Holder, and the last place each town closed. 0.6.0: Gave and Could. 0.7.0: Idle. 0.10.0: Stock and Stripped.
BOOK_KEYS = {'PhobosIndustryPlaces_Places', 'PhobosIndustryPlaces_ClosedQuadrum', 'PhobosIndustryPlaces_ClosedCount', 'PhobosIndustryPlaces_Closed'}
CLOSED_KEYS = {'PhobosIndustryClosed_' + name for name in ('Town', 'What', 'Why', 'When')}
# Why a place is shut is saved by these names (PlaceLand), and the choices by theirs, in the initiative kit's ledger.
SHUT_NAMES = ['Kept', 'Passes', 'Held', 'Nobodys', 'Colonys']
CHOICES = {'PhobosPlaceChoice_' + name: 'PhobosPlace_' + name for name in ('Mine', 'Farm', 'Mill', 'SalvageYard')}
PLACE_KEYS = {'PhobosIndustryPlace_' + name for name in (
    'Kind', 'Tile', 'Town', 'Family', 'Ground', 'Digs', 'Stage', 'StageSince', 'Founded', 'Deposit', 'Worked', 'Left', 'Was', 'Why', 'Shut', 'Holder', 'Gave', 'Could', 'Idle', 'Stock', 'Stripped')}
STOCK_KEYS = {'PhobosIndustryStock_Things', 'PhobosIndustryStock_Made'}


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
        self.assertEqual(CLOSED_KEYS, set(LOOK.findall(class_body(text, 'public sealed class ClosedPlace : IExposable'))))

    def test_what_a_place_sells_keeps_its_keys(self):
        # 0.10.0: kept with its place, and only once a caravan has asked.
        text = (PLACES / 'PlaceTrade.cs').read_text(encoding='utf-8')
        self.assertEqual(STOCK_KEYS, set(LOOK.findall(class_body(text, 'public sealed class PlaceStock : IExposable'))))
        self.assertEqual(STOCK_KEYS, set(LOOK.findall(text)))

    def test_nobody_is_sent_to_trade_for_a_place(self):
        # Its trader kind is for the trade window alone: never a ship, never a faction's caravan.
        text = (DEFS / 'WorldObjects.xml').read_text(encoding='utf-8')
        body = re.search(r'<TraderKindDef>(.*?)</TraderKindDef>', text, re.S).group(1)
        self.assertIn('<commonality>0</commonality>', body)
        self.assertNotIn('<orbital>', body)

    def test_surveys_keep_their_keys(self):
        # 0.8.0: the tiles surveyed, and a survey under way, which its caravan saves.
        text = (PLACES / 'GroundSurvey.cs').read_text(encoding='utf-8')
        # 0.21.0: ground only looked at, one bit a tile; the resource sought and whether the map shows it; and estimates.
        self.assertEqual({'PhobosIndustrySurveys_Tiles', 'PhobosIndustrySurveys_Sought', 'PhobosIndustrySurveys_ShowSought',
                          'PhobosIndustrySurveys_Estimates', 'PhobosIndustrySurveys_Estimating', 'PhobosIndustrySurveys_Sold'}, set(LOOK.findall(class_body(text, 'public sealed class GameComponent_PhobosGroundSurveys : GameComponent'))))
        self.assertIn('LookByteArray(ref bits, "PhobosIndustrySurveys_Looked")', text)
        # 0.23.0: the estimate in the making, which surveys came on a town's sheet, and which were sold to whom.
        self.assertIn('LookByteArray(ref sheets, "PhobosIndustrySurveys_Bought")', text)
        prospecting = PLACES.parent / 'Prospecting'
        made = (prospecting / 'GroundEstimates.cs').read_text(encoding='utf-8')
        self.assertEqual({'resource', 'by', 'at'}, set(LOOK.findall(class_body(made, 'public sealed class GroundEstimates : IExposable'))))
        self.assertIn('LookByteArray(ref bytes, "made")', made)
        self.assertEqual({'resource', 'done', 'by'}, set(LOOK.findall(class_body(made, 'public sealed class EstimateWork : IExposable'))))
        sold = class_body((prospecting / 'SurveySheets.cs').read_text(encoding='utf-8'), 'public sealed class SoldTiles : IExposable')
        self.assertEqual({'faction'}, set(LOOK.findall(sold)))
        self.assertIn('LookByteArray(ref bits, "tiles")', sold)
        # 0.22.0: the order to survey an area, and what it holds.
        self.assertEqual({'PhobosIndustrySurvey_Since', 'PhobosIndustrySurvey_Tile', 'PhobosIndustrySurvey_Order'},
                         set(LOOK.findall(class_body(text, 'public partial class WorldObjectComp_PhobosGroundSurvey : WorldObjectComp'))))
        order = (PLACES.parent / 'Prospecting' / 'CaravanAreaSurvey.cs').read_text(encoding='utf-8')
        self.assertEqual({'PhobosSurveyArea_' + name for name in ('Centre', 'Radius', 'Seeks', 'Every', 'Home', 'Next', 'Seen', 'Surveyed', 'NoWay')},
                         set(LOOK.findall(class_body(order, 'public sealed class AreaOrder : IExposable'))))

    def test_why_a_place_is_shut_keeps_its_names(self):
        rule = (ROOT / 'src' / 'PhobosFramework' / 'Rules' / 'IndustryPlaceRule.cs').read_text(encoding='utf-8')
        body = re.sub(r'///.*', '', re.search(r'public enum PlaceLand\s*\{(.*?)\}', rule, re.S).group(1))
        self.assertEqual(SHUT_NAMES, re.findall(r'\w+', body))

    def test_every_kind_a_town_may_open_has_its_choice(self):
        # Without one no town would ever open the kind; the choice's stages are the kind's own, so none is written with it.
        text = (DEFS / 'PlaceChoices.xml').read_text(encoding='utf-8')
        found = {}
        for body in re.findall(r'<Phobos\.Framework\.Initiatives\.PhobosInitiativeDef ParentName="PhobosPlaceChoiceBase">(.*?)</Phobos\.', text, re.S):
            found[re.search(r'<defName>(\w+)<', body).group(1)] = re.search(r'<li Class="Phobos\.Industry\.PhobosPlaceChoice"><kind>(\w+)</kind>', body).group(1)
        self.assertEqual(CHOICES, found)
        self.assertNotIn('<stages>', text)
        kinds = (DEFS / 'PlaceKinds.xml').read_text(encoding='utf-8')
        opened = {re.search(r'<defName>(\w+)<', body).group(1) for body in re.findall(r'<Phobos\.Industry\.PhobosPlaceKindDef ParentName="PhobosPlaceKindBase">(.*?)</Phobos\.', kinds, re.S)}
        self.assertEqual(opened, set(found.values()))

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
        opens = book[book.index('public PlaceRefusal May('):]
        self.assertLess(opens.index('Territory.WorkedOutAt < 0'), opens.index('Territory.TownAt('))
        self.assertLess(opens.index('Territory.TownAt('), opens.index('new IndustryPlace'))
        self.assertIn('PlaceRefusal refusal = May(', opens[opens.index('public PlaceOpened Open('):opens.index('new IndustryPlace')])

    def test_no_place_shuts_or_moves_before_the_land_is_known(self):
        book = BOOK.read_text(encoding='utf-8')
        judged = book[book.index('internal void GoByTheLand()'):]
        self.assertLess(judged.index('Territory.WorkedOutAt < 0'), judged.index('Territory.HolderIdAt('))
        # The land's own signal calls it, and nothing else: not a load, not a tick.
        self.assertEqual(2, book.count('GoByTheLand()'))
        self.assertIn('Territory.WorkedOut += static () => GameComponent_PhobosIndustryPlaces.Current?.GoByTheLand();', book)

    def test_smoke_keeps_its_keys_and_its_line(self):
        text = (BOOK.parent / 'Smoke.cs').read_text(encoding='utf-8')
        self.assertRegex(text, r'public sealed class GameComponent_PhobosSmoke\s*:\s*GameComponent\b')
        self.assertEqual({'PhobosIndustrySmoke_Tiles', 'PhobosIndustrySmoke_Warned'}, set(LOOK.findall(text)))
        # The line's own form is held by the rules' tests (ASavesLineOfSmokeReadsBack). The game's own pollution call grows a map's by its whole figure
        # each time, and floods on from a full tile, so ours never uses it.
        self.assertNotRegex(text, r'\b(?:PolluteWorldAtTile|PolluteMapToPercent)\s*\(')
        settings = SETTINGS.read_text(encoding='utf-8')
        self.assertRegex(settings, r'Look\(ref pollute, "PhobosIndustry_Pollute", SmokeLevel\.Light\)')
        self.assertRegex(settings, r'Look\(ref smokeWarns, "PhobosIndustry_SmokeWarns", true\)')
        level = re.search(r'public enum SmokeLevel\s*\{(.*?)\n\}', settings, re.S).group(1)
        self.assertEqual(['Off', 'Light', 'Machines'], re.findall(r'(?m)^\s*(\w+),', level))

    def test_the_cap_setting_keeps_its_key_and_its_default(self):
        text = SETTINGS.read_text(encoding='utf-8')
        self.assertIn('PhobosIndustry_PlacesOnMap', LOOK.findall(text))
        self.assertRegex(text, r'PlacesMost\s*=\s*100\b')
        self.assertRegex(text, r'Look\(ref placesOnMap, "PhobosIndustry_PlacesOnMap", 40\)')


if __name__ == '__main__':
    unittest.main()
