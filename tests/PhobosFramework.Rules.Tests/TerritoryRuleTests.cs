using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class TerritoryRuleTests
{
    /// <summary>The steps before TE18 (the joins, the closing, the pockets and the sea), for their own tests; TE18's have <see cref="Sharing"/>.</summary>
    static readonly TerritoryFigures F = new() { fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 };
    /// <summary>The sharing of gaps (TE18) and every step before it, without TE19's enclosed ground and narrow sea; TE19's have <see cref="Enclosing"/>.</summary>
    static readonly TerritoryFigures Sharing = new() { encloseGround = false, narrowSeaWidth = 0 };
    /// <summary>Every step, TE19 included, as the game runs.</summary>
    static readonly TerritoryFigures Enclosing = new();
    /// <summary>The closing alone, without the join, for the closing's own tests.</summary>
    static readonly TerritoryFigures Closing = new() { joinSteps = 0, fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 };

    /// <summary>A line of nodes, each beside the one before and after: land unless named as water or impassable.</summary>
    static TerritoryGraph Line(int count, float cost = 1f, IEnumerable<int>? water = null, IEnumerable<int>? blocked = null, Dictionary<int, float>? costs = null)
    {
        var beside = new List<int[]>();
        for (int n = 0; n < count; n++)
            beside.Add(new[] { n - 1, n + 1 }.Where(x => x >= 0 && x < count).ToArray());
        var ground = Enumerable.Repeat(TerritoryGround.Land, count).ToArray();
        foreach (int w in water ?? Enumerable.Empty<int>()) ground[w] = TerritoryGround.Water;
        foreach (int b in blocked ?? Enumerable.Empty<int>()) ground[b] = TerritoryGround.Impassable;
        float[] cost2 = Enumerable.Repeat(cost, count).ToArray();
        foreach (KeyValuePair<int, float> c in costs ?? new Dictionary<int, float>()) cost2[c.Key] = c.Value;
        return TerritoryGraph.From(beside, cost2, ground);
    }

    static TerritorySeed Seed(int node, int holder, float reach, int age = 0, int? owner = null) => new(node, holder, owner ?? holder, age, reach);

    [Fact]
    public void ATownHoldsTheLandWithinItsReachAndNoMore()
    {
        // A long line, so the wild land each side is far bigger than a pocket (a short end, touching only this town's land, would be filled).
        TerritoryMap map = TerritoryRule.Spread(Line(80), new[] { Seed(40, 1, 4f) }, F);
        Assert.Equal(9, map.AreaOf(1));
        Assert.Equal(1, map.HolderAt(36));
        Assert.Equal(1, map.HolderAt(44));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(35));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(45));
    }

    [Fact]
    public void HardGroundBeyondTheFirstStepsShortensTheReach()
    {
        // Steps 1 to 3 cost one each over any ground; the fourth, into ground costing 2, would cost 5 against a reach of 4.
        TerritoryMap map = TerritoryRule.Spread(Line(80, cost: 2f), new[] { Seed(40, 1, 4f) }, F);
        Assert.Equal(1, map.HolderAt(43));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(44));
    }

    [Fact]
    public void ImpassableGroundIsNeverClaimedAndStopsTheSpread()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(20, blocked: new[] { 12 }), new[] { Seed(10, 1, 6f) }, F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(12));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(13));
        Assert.Equal(1, map.HolderAt(11));
    }

    [Fact]
    public void WhereTwoClaimsMeetTheCheaperWins()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(21), new[] { Seed(4, 1, 8f), Seed(12, 2, 8f) }, F);
        Assert.Equal(1, map.HolderAt(7));
        Assert.Equal(2, map.HolderAt(9));
        Assert.Equal(1, map.Border(1, 2));
    }

    [Fact]
    public void ATieGoesToTheOlderTown()
    {
        // Node 8 is four steps from both.
        TerritoryMap older = TerritoryRule.Spread(Line(17), new[] { Seed(4, 1, 8f, age: 5), Seed(12, 2, 8f, age: 3) }, F);
        Assert.Equal(2, older.HolderAt(8));
        TerritoryMap younger = TerritoryRule.Spread(Line(17), new[] { Seed(4, 1, 8f, age: 3), Seed(12, 2, 8f, age: 5) }, F);
        Assert.Equal(1, younger.HolderAt(8));
    }

    [Fact]
    public void CoastalWaterGoesToTheCoastsHolderAndOpenSeaToNobody()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(12, water: new[] { 6, 7, 8, 9, 10, 11 }), new[] { Seed(3, 1, 3f) }, F);
        Assert.Equal(1, map.HolderAt(6));
        Assert.Equal(1, map.HolderAt(7));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(8));
    }

    [Fact]
    public void LandAcrossTheSeaIsNotReachedByLand()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(12, water: new[] { 5 }), new[] { Seed(3, 1, 6f) }, F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(6));
        Assert.Equal(1, map.HolderAt(5));
    }

    [Fact]
    public void ASmallPocketInsideOneHoldersLandIsTheirs()
    {
        // A ring of six nodes and a centre node 6 beside all of them; the centre is costly, so no seed reaches it, but it sits inside holder 1's land.
        var beside = new List<int[]>
        {
            new[] { 1, 5, 6 }, new[] { 0, 2, 6 }, new[] { 1, 3, 6 }, new[] { 2, 4, 6 }, new[] { 3, 5, 6 }, new[] { 4, 0, 6 }, new[] { 0, 1, 2, 3, 4, 5 },
        };
        float[] cost = { 1, 1, 1, 1, 1, 1, 50 };
        var ground = Enumerable.Repeat(TerritoryGround.Land, 7).ToArray();
        var figures = new TerritoryFigures { flatSteps = 0, fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 };
        TerritoryMap map = TerritoryRule.Spread(TerritoryGraph.From(beside, cost, ground), new[] { Seed(0, 1, 3f) }, figures);
        Assert.Equal(1, map.HolderAt(6));
        Assert.Equal(7, map.AreaOf(1));
    }

    [Fact]
    public void ASliverBetweenTwoHoldersStaysABorder()
    {
        // Node 8 lies between two towns whose reach just misses it.
        TerritoryMap map = TerritoryRule.Spread(Line(17), new[] { Seed(4, 1, 3f), Seed(12, 2, 3f) }, F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(8));
    }

    /// <summary>A grid of nodes, each beside the four around it; node (x, y) is y * width + x. Land unless named impassable or water.</summary>
    static TerritoryGraph Grid(int width, int height, IEnumerable<int>? blocked = null, IEnumerable<int>? water = null)
    {
        var beside = new List<int[]>();
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var next = new List<int>();
                if (x > 0) next.Add(y * width + x - 1);
                if (x < width - 1) next.Add(y * width + x + 1);
                if (y > 0) next.Add((y - 1) * width + x);
                if (y < height - 1) next.Add((y + 1) * width + x);
                beside.Add(next.ToArray());
            }
        var ground = Enumerable.Repeat(TerritoryGround.Land, width * height).ToArray();
        foreach (int b in blocked ?? Enumerable.Empty<int>()) ground[b] = TerritoryGround.Impassable;
        foreach (int w in water ?? Enumerable.Empty<int>()) ground[w] = TerritoryGround.Water;
        return TerritoryGraph.From(beside, Enumerable.Repeat(1f, width * height).ToArray(), ground);
    }

    const int W = 41;
    static int At(int x, int y) => y * W + x;

    /// <summary>
    /// Two bands of land, each a row of towns from x 13 to 27 reaching one step: one on row 1 (land on rows 0 to 2), one on the given row.
    /// Between them a strip of nobody's land, open at both ends to wild land far bigger than a pocket.
    /// </summary>
    static TerritorySeed[] Bands(int secondRow, int secondHolder = 1, int? secondOwner = null)
    {
        var seeds = new List<TerritorySeed>();
        for (int x = 13; x <= 27; x++) seeds.Add(Seed(At(x, 1), 1, 1f, age: x));
        for (int x = 13; x <= 27; x++) seeds.Add(Seed(At(x, secondRow), secondHolder, 1f, age: 100 + x, owner: secondOwner));
        return seeds.ToArray();
    }

    [Fact]
    public void TheGapBetweenTwoPiecesOfOneHoldersLandIsTheirs()
    {
        // Rows 3 to 5 lie between the bands; the strip is 45 tiles, too big for a pocket, so only the closing fills it.
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 9), Bands(7), F);
        Assert.Equal(1, map.HolderAt(At(20, 4)));
        Assert.Equal(1, map.HolderAt(At(20, 3)));
        Assert.Equal(1, map.HolderAt(At(20, 5)));
    }

    [Fact]
    public void OpenWildLandBeyondTheGapStaysNobodys()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 9), Bands(7), Closing);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(0, 4)));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(40, 4)));
        // The ends of the gap, open to the wild, are shrunk back.
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(13, 4)));
    }

    [Fact]
    public void AGapWiderThanTheClosingStaysNobodys()
    {
        // Rows 3 to 9 between the bands: the middle row is four steps from each, beyond the three the closing grows.
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 13), Bands(11), Closing);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 6)));
    }

    [Fact]
    public void TheGapBetweenTwoHoldersStaysABorder()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 9), Bands(7, secondHolder: 2), F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 3)));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 4)));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 5)));
    }

    [Fact]
    public void ATownHeldUntilThePeaceIsNotJoinedToItsHoldersOwnLand()
    {
        // The second band is held by 1 but owned by 2: the holder's own land and the held land stay apart.
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 9), Bands(7, secondHolder: 1, secondOwner: 2), F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 4)));
    }

    [Fact]
    public void ImpassableGroundInAGapIsNeverFilledAndDoesNotStopTheRest()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 9, blocked: new[] { At(20, 4) }), Bands(7), F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 4)));
        Assert.Equal(1, map.HolderAt(At(20, 3)));
        Assert.Equal(1, map.HolderAt(At(21, 4)));
    }

    [Fact]
    public void NoClosingLeavesTheGapOpen()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 9), Bands(7), new TerritoryFigures { closeSteps = 0, joinSteps = 0, fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 });
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 4)));
    }

    [Fact]
    public void TheClosingGivesAFilledTileToTheTownNearestIt()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 9), Bands(7), F);
        Assert.Equal(At(20, 1), map.SeedAt(At(20, 3))!.Value.Node);
        Assert.Equal(At(20, 7), map.SeedAt(At(20, 5))!.Value.Node);
    }

    [Fact]
    public void TheRestOfAStretchTooBigForAPocketIsNeverTakenForOne()
    {
        // Nodes 3 to 10 are nobody's, between two pieces of holder 1's land. The first look, from node 3, gives up at five nodes; a second, from node
        // 10, must not take the three it has left for a pocket of its own (as it did before 0.699.0).
        var figures = new TerritoryFigures { closeSteps = 0, gapMost = 4, joinSteps = 0, fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 };
        TerritoryMap map = TerritoryRule.Spread(Line(14), new[] { Seed(1, 1, 1f), Seed(12, 1, 1f, age: 1) }, figures);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(9));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(10));
    }

    [Fact]
    public void ASmallStretchTouchingOnlyOneHoldersLandIsTheirs()
    {
        // The six nodes past the town's land, at the end of a short line, touch nothing else: like the tip of a peninsula, they are its holder's.
        TerritoryMap map = TerritoryRule.Spread(Line(20), new[] { Seed(10, 1, 4f) }, F);
        Assert.Equal(1, map.HolderAt(0));
        Assert.Equal(1, map.HolderAt(19));
    }

    /// <summary>Two towns of one holder on a wide grid, 14 steps apart along row 10, each reaching 4: far too wide a gap for the closing.</summary>
    static TerritorySeed[] TwoTowns(int secondHolder = 1, int? secondOwner = null) =>
        new[] { Seed(At(13, 10), 1, 4f, age: 1), Seed(At(27, 10), secondHolder, 4f, age: 2, owner: secondOwner) };

    [Fact]
    public void TwoNearTownsOfOneFactionAreJoined()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), TwoTowns(), F);
        Assert.Equal(TerritoryMap.Nobody, TerritoryRule.Spread(Grid(W, 21), TwoTowns(), new TerritoryFigures { joinSteps = 0, fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 }).HolderAt(At(20, 10)));
        Assert.Equal(1, map.HolderAt(At(20, 10)));
        Assert.Equal(1, map.HolderAt(At(20, 12)));
    }

    [Fact]
    public void TheJoinGoesToTheNearerTown()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), TwoTowns(), F);
        Assert.Equal(At(13, 10), map.SeedAt(At(19, 10))!.Value.Node);
        Assert.Equal(At(27, 10), map.SeedAt(At(21, 10))!.Value.Node);
    }

    [Fact]
    public void TheJoinIsALensNotEverythingAround()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), TwoTowns(), F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 0)));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(5, 10)));
    }

    [Fact]
    public void TownsFurtherApartThanTheJoinAreNotJoined()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), TwoTowns(), new TerritoryFigures { joinSteps = 13, fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 });
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 10)));
    }

    [Fact]
    public void TownsOfTwoFactionsAreNeverJoined()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), TwoTowns(secondHolder: 2), F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 10)));
    }

    [Fact]
    public void ATownHeldUntilThePeaceIsNeverJoined()
    {
        // The owner's card of 15 Dec 2026: held towns stay apart from their holder's own.
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), TwoTowns(secondHolder: 1, secondOwner: 2), F);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 10)));
    }

    [Fact]
    public void TheJoinNeverCrossesImpassableGroundOrAnothersLand()
    {
        // A wall of impassable ground at x 20, from top to bottom: the two towns cannot reach each other.
        var wall = Enumerable.Range(0, 21).Select(y => At(20, y)).ToArray();
        TerritoryMap walled = TerritoryRule.Spread(Grid(W, 21, blocked: wall), TwoTowns(), F);
        Assert.Equal(TerritoryMap.Nobody, walled.HolderAt(At(19, 10)));
        Assert.Equal(TerritoryMap.Nobody, walled.HolderAt(At(21, 10)));
    }

    [Fact]
    public void WhereTwoFactionsJoinsMeetTheGroundStaysABorder()
    {
        // Holder 1's towns on row 6 and holder 2's on row 14, both pairs 14 apart: row 10 lies in both lenses, so nobody holds it.
        TerritorySeed[] seeds =
        {
            Seed(At(13, 6), 1, 2f, age: 1), Seed(At(27, 6), 1, 2f, age: 2), Seed(At(13, 14), 2, 2f, age: 3), Seed(At(27, 14), 2, 2f, age: 4),
        };
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), seeds, new TerritoryFigures { joinWiden = 1f, fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 });
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 10)));
        Assert.Equal(1, map.HolderAt(At(20, 6)));
        Assert.Equal(2, map.HolderAt(At(20, 14)));
    }

    [Fact]
    public void LandFollowsItsTownsHolderAndRemembersItsOwner()
    {
        TerritoryMap map = TerritoryRule.Spread(Line(10), new[] { Seed(5, holder: 2, reach: 2f, owner: 1) }, F);
        Assert.Equal(2, map.HolderAt(5));
        Assert.True(map.SeedAt(5)!.Value.Occupied);
        Assert.Equal(1, map.SeedAt(5)!.Value.Owner);
    }

    // ---- Whose land a holder's own land would be without it (the fault-read of 16 Dec 2026, D2) ----

    [Fact]
    public void AHomeOnAnothersLandReadsAsTheirsBeneath()
    {
        // A town of faction 2 at 30 reaching 8; a home of the colony (1) at 34, inside that reach. The home holds its own tile in the land as worked
        // out; without it, faction 2 would.
        TerritorySeed[] seeds = { Seed(30, 2, 8f, age: 1), Seed(34, 1, 4f, age: 9) };
        TerritoryMap land = TerritoryRule.Spread(Line(80), seeds, F);
        Assert.Equal(1, land.HolderAt(34));
        TerritoryBeneath beneath = TerritoryRule.Beneath(Line(80), seeds, land, 1, F);
        Assert.True(beneath.Covers(34));
        Assert.Equal(0, beneath.SeedAt(34));
        Assert.Equal(2, land.Seeds[beneath.SeedAt(34)].Holder);
    }

    [Fact]
    public void AHomeInTheWildHasNobodyBeneath()
    {
        TerritorySeed[] seeds = { Seed(10, 2, 4f, age: 1), Seed(60, 1, 4f, age: 9) };
        TerritoryMap land = TerritoryRule.Spread(Line(80), seeds, F);
        TerritoryBeneath beneath = TerritoryRule.Beneath(Line(80), seeds, land, 1, F);
        Assert.True(beneath.Covers(60));
        Assert.Equal(TerritoryMap.Nobody, beneath.SeedAt(60));
    }

    [Fact]
    public void BeneathCoversOnlyTheHoldersOwnLand()
    {
        TerritorySeed[] seeds = { Seed(30, 2, 8f, age: 1), Seed(34, 1, 4f, age: 9) };
        TerritoryMap land = TerritoryRule.Spread(Line(80), seeds, F);
        TerritoryBeneath beneath = TerritoryRule.Beneath(Line(80), seeds, land, 1, F);
        Assert.False(beneath.Covers(30));
        Assert.All(beneath.Under.Keys, node => Assert.Equal(1, land.HolderAt(node)));
    }

    [Fact]
    public void AHolderWithNoLandOfItsOwnHasNothingBeneath()
    {
        // Faction 1 holds a town of faction 2's until the peace, and nothing of its own: nothing is worked out again.
        TerritorySeed[] seeds = { Seed(30, holder: 1, reach: 4f, owner: 2) };
        TerritoryMap land = TerritoryRule.Spread(Line(80), seeds, F);
        Assert.Same(TerritoryBeneath.None, TerritoryRule.Beneath(Line(80), seeds, land, 1, F));
    }

    [Fact]
    public void ATownTheHolderTookStaysInBeneath()
    {
        // The colony (1) holds faction 2's town at 30 until the peace; a home of its own at 34. Beneath the home is the taken town's land.
        TerritorySeed[] seeds = { Seed(30, holder: 1, reach: 8f, age: 1, owner: 2), Seed(34, 1, 4f, age: 9) };
        TerritoryMap land = TerritoryRule.Spread(Line(80), seeds, F);
        TerritoryBeneath beneath = TerritoryRule.Beneath(Line(80), seeds, land, 1, F);
        Assert.Equal(0, beneath.SeedAt(34));
        Assert.Equal(2, land.Seeds[beneath.SeedAt(34)].Owner);
    }

    [Fact]
    public void TheSameWorldAlwaysGivesTheSameLand()
    {
        TerritorySeed[] seeds = { Seed(3, 1, 6f, age: 2), Seed(9, 2, 5f, age: 1), Seed(15, 3, 7f, age: 3) };
        TerritoryMap first = TerritoryRule.Spread(Line(20, costs: new Dictionary<int, float> { [6] = 1.5f, [12] = 3f }), seeds, F);
        TerritoryMap second = TerritoryRule.Spread(Line(20, costs: new Dictionary<int, float> { [6] = 1.5f, [12] = 3f }), seeds, F);
        Assert.Equal(first.SeedOf, second.SeedOf);
    }

    [Theory]
    [InlineData(100, 100, 0)]
    [InlineData(199, 100, 0)]
    [InlineData(200, 100, 1)]
    [InlineData(400, 100, 2)]
    [InlineData(1600, 100, 2)]
    [InlineData(50, 100, -1)]
    [InlineData(51, 100, 0)]
    [InlineData(10, 100, -2)]
    [InlineData(0, 100, -2)]
    [InlineData(100, 0, 0)]
    public void PeopleAddAStepForEachDoubling(double now, double usual, int steps) => Assert.Equal(steps, TerritoryRule.PeopleSteps(now, usual, F));

    [Fact]
    public void ReachIsTheSizesBaseAndItsPeoplesSteps()
    {
        Assert.Equal(F.villageReach, TerritoryRule.Reach(0, 100, 100, F));
        Assert.Equal(F.townReach + 1, TerritoryRule.Reach(1, 200, 100, F));
        Assert.Equal(F.largeTownReach, TerritoryRule.Reach(2, 100, 100, F));
        Assert.Equal(F.cityReach - 2, TerritoryRule.Reach(3, 10, 100, F));
        Assert.Equal(F.cityReach, TerritoryRule.Reach(9, 100, 100, F));
    }

    [Fact]
    public void ReachIsNeverBelowOneStep()
    {
        var tiny = new TerritoryFigures { villageReach = 1f, encloseGround = false, narrowSeaWidth = 0 };
        Assert.Equal(1f, TerritoryRule.Reach(0, 1, 100, tiny));
    }

    [Theory]
    [InlineData(100, 110, 1)]
    [InlineData(100, 109, 0)]
    [InlineData(100, 90, -1)]
    [InlineData(100, 91, 0)]
    [InlineData(0, 50, 0)]
    [InlineData(50, 0, 0)]
    public void OnlyATenthOrMoreIsNews(int before, int now, int news) => Assert.Equal(news, TerritoryRule.NewsWorthy(before, now, F));

    // ---- A town's own land, for a place on it (Framework 0.875.0) ----

    [Fact]
    public void ATownsOwnLandIsGivenNearestFirstAndOnlyItsOwn()
    {
        TerritorySeed[] seeds = { new(3, 1, 1, 1, 3f), new(9, 1, 1, 2, 3f) };
        TerritoryGraph graph = Line(13, water: new[] { 4 });
        TerritoryMap map = TerritoryRule.Spread(graph, seeds, F);
        var land = new List<(int Node, int Steps)>();
        TerritoryRule.LandOf(graph, map, 0, 12, land);
        Assert.Equal((3, 0), land[0]);
        Assert.All(land, one => Assert.True(map.SeedOf[one.Node] == 0 && graph.Ground[one.Node] == TerritoryGround.Land && one.Steps == System.Math.Abs(one.Node - 3)));
        Assert.Equal(land.Select(static one => one.Steps).OrderBy(static s => s), land.Select(static one => one.Steps));
        // Water it holds is never given, and another town's land is not its own, though the same people hold both.
        Assert.DoesNotContain(land, static one => one.Node is 4 or 9);
        TerritoryRule.LandOf(graph, map, 0, 1, land);
        Assert.All(land, static one => Assert.True(one.Steps <= 1));
    }

    // ---- TE18, sharing the gap (the owner's go of 18 Dec 2026) ----

    /// <summary>
    /// Two towns on row 10 of a 41 by 21 grid, at x 5 and x 35, each reaching 4: 30 apart, beyond the join's 20, so their land (x 1 to 9 and 31 to
    /// 39 along the row) leaves a gap of 21 tiles that only the sharing fills. The first is the older.
    /// </summary>
    static TerritorySeed[] FarTowns(int secondHolder = 1, int? secondOwner = null, bool firstSworn = false, bool secondSworn = false) =>
        new[]
        {
            new TerritorySeed(At(5, 10), 1, 1, 1, 4f, firstSworn),
            new TerritorySeed(At(35, 10), secondHolder, secondOwner ?? secondHolder, 2, 4f, secondSworn),
        };

    [Fact]
    public void TheGapBetweenTwoFarTownsOfOneFactionCloses()
    {
        Assert.Equal(TerritoryMap.Nobody, TerritoryRule.Spread(Grid(W, 21), FarTowns(), new TerritoryFigures { fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 }).HolderAt(At(20, 10)));
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), FarTowns(), Sharing);
        Assert.Equal(1, map.HolderAt(At(20, 10)));
        Assert.Equal(1, map.HolderAt(At(20, 14)));
    }

    [Fact]
    public void TheGapBetweenTwoFactionsIsSharedToALineHalfway()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), FarTowns(secondHolder: 2), Sharing);
        Assert.Equal(1, map.HolderAt(At(19, 10)));
        Assert.Equal(2, map.HolderAt(At(21, 10)));
        Assert.True(map.Border(1, 2) > 0);
    }

    [Fact]
    public void ATileExactlyHalfwayGoesToTheOlderTown()
    {
        // At(20, 10) is 11 steps from both pieces' edges.
        Assert.Equal(1, TerritoryRule.Spread(Grid(W, 21), FarTowns(secondHolder: 2), Sharing).HolderAt(At(20, 10)));
        TerritorySeed[] younger = FarTowns(secondHolder: 2);
        younger[0] = younger[0] with { Age = 3 };
        Assert.Equal(2, TerritoryRule.Spread(Grid(W, 21), younger, Sharing).HolderAt(At(20, 10)));
    }

    [Fact]
    public void AFilledTileNamesTheTownWhoseLandReachedIt()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), FarTowns(), Sharing);
        Assert.Equal(At(5, 10), map.SeedAt(At(15, 10))!.Value.Node);
        Assert.Equal(At(35, 10), map.SeedAt(At(25, 10))!.Value.Node);
    }

    [Fact]
    public void ATownHeldUntilThePeaceSharesTheGapWithItsHolderNeverClosesIt()
    {
        // Held by 1, owned by 2: both sides are holder 1's, but the gap is shared between two pieces, each tile to its own side's town.
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), FarTowns(secondHolder: 1, secondOwner: 2), Sharing);
        Assert.Equal(At(5, 10), map.SeedAt(At(19, 10))!.Value.Node);
        Assert.Equal(At(35, 10), map.SeedAt(At(21, 10))!.Value.Node);
        Assert.Equal(2, map.SeedAt(At(21, 10))!.Value.Owner);
    }

    [Fact]
    public void ASwornEnemyIsNeverGrownAndItsNeighbourTakesTheWholeGap()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), FarTowns(secondHolder: 2, secondSworn: true), Sharing);
        Assert.Equal(1, map.HolderAt(At(21, 10)));
        Assert.Equal(1, map.HolderAt(At(30, 10)));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(40, 10)));
        TerritoryMap bare = TerritoryRule.Spread(Grid(W, 21), FarTowns(secondHolder: 2, secondSworn: true), new TerritoryFigures { fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 });
        Assert.Equal(bare.AreaOf(2), map.AreaOf(2));
    }

    [Fact]
    public void AGapBetweenTwoSwornEnemiesStaysNobodys()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), FarTowns(secondHolder: 2, firstSworn: true, secondSworn: true), Sharing);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(15, 10)));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(25, 10)));
    }

    [Fact]
    public void AGapWiderThanTheFillStaysNobodys()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), FarTowns(), new TerritoryFigures { fillWidth = 20, encloseGround = false, narrowSeaWidth = 0 });
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 10)));
    }

    [Fact]
    public void TheFringeAndTheWildBeyondStayNobodys()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21), FarTowns(secondHolder: 2), Sharing);
        // Behind each town, near one piece only, and far from both, across the top of the gap.
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(0, 10)));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(40, 10)));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 0)));
    }

    [Fact]
    public void TheSharingNeverCrossesImpassableGround()
    {
        var wall = Enumerable.Range(0, 21).Select(y => At(20, y)).ToArray();
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21, blocked: wall), FarTowns(secondHolder: 2), Sharing);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(19, 10)));
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(21, 10)));
    }

    // ---- TE19, enclosed ground and water (the owner's card te-fill-ground of 18 Dec 2026) ----

    /// <summary>A short ridge of impassable ground, x 19 to 21 on row 8, two rows above a town at (20, 10) reaching 8: every land tile round it is the town's.</summary>
    static readonly int[] Ridge = { At(19, 8), At(20, 8), At(21, 8) };

    [Fact]
    public void ImpassableGroundInsideOneFactionsLandIsTheirs()
    {
        TerritorySeed[] town = { new(At(20, 10), 1, 1, 1, 8f) };
        Assert.Equal(TerritoryMap.Nobody, TerritoryRule.Spread(Grid(W, 21, blocked: Ridge), town, Sharing).HolderAt(At(20, 8)));
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21, blocked: Ridge), town, Enclosing);
        Assert.All(Ridge, node => Assert.Equal(1, map.HolderAt(node)));
        // It names the town whose land is beside it, so the inspect line can say whose it is.
        Assert.Equal(At(20, 10), map.SeedAt(At(20, 8))!.Value.Node);
    }

    [Fact]
    public void ImpassableGroundTouchingNobodysLandStaysNobodys()
    {
        // A ridge up the middle from row 8 to the top edge, whose far end lies in the wild beyond the town's reach.
        int[] range = Enumerable.Range(0, 9).Select(y => At(20, y)).ToArray();
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21, blocked: range), new[] { new TerritorySeed(At(20, 10), 1, 1, 1, 8f) }, Enclosing);
        Assert.All(range, node => Assert.Equal(TerritoryMap.Nobody, map.HolderAt(node)));
    }

    [Fact]
    public void ImpassableGroundBetweenTwoFactionsStaysNobodys()
    {
        // Two towns' land meeting at the ridge's column: its land neighbours are both factions'.
        int[] ridge = { At(20, 9), At(20, 10), At(20, 11) };
        TerritorySeed[] towns = { new(At(12, 10), 1, 1, 1, 9f), new(At(28, 10), 2, 2, 2, 9f) };
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21, blocked: ridge), towns, Enclosing);
        Assert.All(ridge, node => Assert.Equal(TerritoryMap.Nobody, map.HolderAt(node)));
    }

    [Fact]
    public void ASwornEnemyIsNeverGivenEnclosedGround()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21, blocked: Ridge), new[] { new TerritorySeed(At(20, 10), 1, 1, 1, 8f, Sworn: true) }, Enclosing);
        Assert.Equal(1, map.HolderAt(At(20, 10)));
        Assert.All(Ridge, node => Assert.Equal(TerritoryMap.Nobody, map.HolderAt(node)));
    }

    [Fact]
    public void ALakeInsideOneFactionsLandIsTheirs()
    {
        // A lake of three by three, x 19 to 21 and rows 9 to 11, inside the land of a town at (14, 10) reaching 14.
        int[] lake = (from x in Enumerable.Range(19, 3) from y in Enumerable.Range(9, 3) select At(x, y)).ToArray();
        TerritorySeed[] town = { new(At(14, 10), 1, 1, 1, 14f) };
        // Without TE19 only the coastal two tiles are held; the lake's middle is three from every shore.
        Assert.Equal(TerritoryMap.Nobody, TerritoryRule.Spread(Grid(W, 21, water: lake), town, new TerritoryFigures { encloseGround = false, narrowSeaWidth = 0, seaTiles = 1 }).HolderAt(At(20, 10)));
        TerritoryMap map = TerritoryRule.Spread(Grid(W, 21, water: lake), town, new TerritoryFigures { narrowSeaWidth = 0, seaTiles = 1 });
        Assert.All(lake, node => Assert.Equal(1, map.HolderAt(node)));
    }

    /// <summary>The height of the narrow sea's map: on a shorter one TE5's closing fills the wild corners up to the water, and the strait would be a lake.</summary>
    const int Tall = 41;

    /// <summary>A strait from the top edge to the bottom of a map <see cref="Tall"/> high, x from <paramref name="left"/> to <paramref name="right"/>, splitting the land in two.</summary>
    static int[] Strait(int left, int right) => (from x in Enumerable.Range(left, right - left + 1) from y in Enumerable.Range(0, Tall) select At(x, y)).ToArray();

    /// <summary>
    /// A town either side of the strait, at (10, 20) and (30, 20), each reaching 10: their coasts are held rows 17 to 23, and the wild land beyond
    /// runs along the top and bottom edges, too large to be a pocket, so the strait is open at both ends, not a lake.
    /// </summary>
    static TerritorySeed[] Shores(int secondHolder = 1, bool sworn = false) =>
        new[] { new TerritorySeed(At(10, 20), 1, 1, 1, 10f, sworn), new TerritorySeed(At(30, 20), secondHolder, secondHolder, 2, 10f, sworn) };

    [Fact]
    public void NarrowSeaBetweenTwoShoresOfOneFactionIsTheirs()
    {
        // Five tiles across: the middle, x 20, is three from both shores, past the coastal water's two. On row 20, the coast's middle, it is held;
        // towards the coast's ends it is shrunk back.
        Assert.Equal(TerritoryMap.Nobody, TerritoryRule.Spread(Grid(W, Tall, water: Strait(18, 22)), Shores(), Sharing).HolderAt(At(20, 20)));
        TerritoryMap map = TerritoryRule.Spread(Grid(W, Tall, water: Strait(18, 22)), Shores(), Enclosing);
        Assert.Equal(1, map.HolderAt(At(20, 20)));
        // The strait's ends lie off wild coasts, and stay nobody's.
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 0)));
    }

    [Fact]
    public void SeaWiderThanTheNarrowWidthStaysNobodys()
    {
        // Seven across, x 17 to 23: the middle is four from both shores.
        TerritoryMap map = TerritoryRule.Spread(Grid(W, Tall, water: Strait(17, 23)), Shores(), Enclosing);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 20)));
    }

    [Fact]
    public void NarrowSeaBetweenTwoFactionsStaysNobodys()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, Tall, water: Strait(18, 22)), Shores(secondHolder: 2), Enclosing);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 20)));
    }

    [Fact]
    public void ASwornEnemyIsNeverGivenNarrowSea()
    {
        TerritoryMap map = TerritoryRule.Spread(Grid(W, Tall, water: Strait(18, 22)), Shores(sworn: true), Enclosing);
        Assert.Equal(TerritoryMap.Nobody, map.HolderAt(At(20, 20)));
    }
}
