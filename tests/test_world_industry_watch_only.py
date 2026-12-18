"""World industry's slice 1 is "watch only" (docs/development/world-industry.md, slices; Signals and Society 0.518.0): nothing it runs may move a
price, a verdict, a trader's stock or a trip. This reads its code and refuses any call or write that could, so a later slice that means to move one
must take it out of this list on purpose, with the owner's go.

Slice 2's piece 6 (deals felt in towns' fortunes, Signals and Society 0.520.0; docs/development/world-industry-slice-2.md) lifts one line, on the
owner's go of 18 Dec 2026: the pass may hand what its deals did to each town to LivingEconomy.Felt, the one door to a town's verdict. Everything
else here still holds: the pass writes no measure, price, stock or trip itself."""
import os
import re
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# The code of the watch-only slice: the pass, its page, and the Framework's game-free sums it runs.
FILES = [
    'src/PhobosRadio/Services/LivingEconomy/WorldIndustry.cs',
    'src/PhobosRadio/UI/IndustryPage.cs',
    'src/PhobosFramework/Rules/IndustryWorldRule.cs',
    'src/PhobosFramework/Rules/IndustryDealRule.cs',
    'src/PhobosFramework/Rules/GoodsTownRule.cs',
]

# What would move the game: the economy's measures and verdicts, prices and the trade window, traders' stock, trips by road and sea, the
# colony's supply contracts and towns' savings, and anything placed on a map.
FORBIDDEN = {
    'a town\'s measures (EconomyPlace.now)': r'\.now\.',
    # GoodsUsual's own Turn (usual.Turn, and piece 6's broughtUsual.Turn) only learns a town's usual, kept by this slice; an EconomyPlace's Turn
    # would move a verdict.
    'a verdict or a turn of the economy': r'\.run\s*=|(?<![uU]sual)\.Turn\(|\.Close\(|\.CloseWorld\(|EconomyRule\.Step',
    'trade counted for a town': r'LivingEconomy\.(Traded|Arrived|SeaArrived|Robbed|Hit|NewOwner|Lost)\(|Partnered\(',
    'a price in the trade window': r'GetPriceFor|PriceFor\(|TradeSession|Tradeable\b',
    'a trader\'s stock': r'StockGenerator|ThingSetMaker|TraderKindDef|stockGenerators',
    'a trip by road or sea': r'GroundTraffic|GroundHabits|RoadTraveller|SeaCargo|SeaTrade|WorldObject_PhobosShip|Routes\b',
    'a supply contract or a town\'s savings': r'SupplyContracts\.|TownSavings',
    'anything placed on a map or the world': r'GenSpawn|\.Spawn\(|WorldObjectMaker|Find\.WorldObjects\.Add',
    'goodwill or a faction\'s relations': r'TryAffectGoodwillWith|SetRelation|GoodwillWith\(',
}


def code(path):
    """The file without its comments, so a doc line naming what it must not do is not counted."""
    with open(os.path.join(ROOT, path), encoding='utf-8') as handle:
        text = handle.read()
    text = re.sub(r'/\*.*?\*/', '', text, flags=re.S)
    return '\n'.join(line.split('//', 1)[0] for line in text.splitlines())


class WatchOnlyTests(unittest.TestCase):
    def test_nothing_the_slice_runs_moves_a_price_verdict_stock_or_trip(self):
        for path in FILES:
            body = code(path)
            for what, pattern in FORBIDDEN.items():
                with self.subTest(file=path, what=what):
                    found = re.search(pattern, body)
                    self.assertIsNone(found, f'{path} touches {what} ({found.group(0) if found else ""}): world industry slice 1 is watch '
                                             'only, so it may not; a later slice takes this line out on purpose.')

    def test_the_pass_only_reads_the_living_economy(self):
        # The members of LivingEconomy the pass may call: every one only reads (or, for Known, asks what the colony has heard), but for Felt, slice 2's
        # piece 6: the one door through which what the deals did reaches a town's fortunes.
        allowed = {'Counts', 'Of', 'KeyOf', 'PeopleOf', 'Known', 'F', 'Felt'}
        for path in FILES[:2]:
            used = set(re.findall(r'LivingEconomy\.(\w+)', code(path)))
            with self.subTest(file=path):
                self.assertLessEqual(used, allowed, f'{path} calls LivingEconomy.{sorted(used - allowed)}, which this slice does not allow.')

    def test_the_hook_is_one_call_after_the_economys_own_hour(self):
        body = code('src/PhobosRadio/Services/LivingEconomy/LivingEconomy.cs')
        self.assertRegex(body, r'LivingEconomy\.Hourly\(this\);\s*WorldIndustry\.Hourly\(this\);')


if __name__ == '__main__':
    unittest.main()
