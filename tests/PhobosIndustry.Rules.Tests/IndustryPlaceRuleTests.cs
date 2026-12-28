using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Places on the world map (Framework 0.866.0; IN24, IN25, IN29 and IN42 in docs/development/world-industry.md, slice 4 piece 1).</summary>
public class IndustryPlaceRuleTests
{
    static readonly IndustryPlaceFigures F = new();

    static readonly PlaceKindFigures Mine = new()
    {
        Key = "Mine", LeastYears = 5, MostYears = 15, Smoke = 0.01,
        Wants = new[] { new PlaceWant("metals", Of(("Ore", 1)), 0.1), new PlaceWant("stone", Of(("Stone", 0.5))) },
    };

    static readonly PlaceKindFigures Farm = new() { Key = "Farm", Wants = new[] { new PlaceWant("crops", Of(("Fields", 1))) } };

    static readonly List<GoodsFamilyFigures> Families = new() { new() { Key = "crops" }, new() { Key = "metals" }, new() { Key = "clothing" }, new() { Key = "stone" } };

    static Dictionary<string, double> Of(params (string Name, double Share)[] pairs) => pairs.ToDictionary(static p => p.Name, static p => p.Share);

    static Dictionary<string, double> Ore(double share) => Of(("Ore", share), ("Stone", 1));

    // ---- Where it may stand ----

    [Fact]
    public void TheBestGroundWinsAndDistanceTellsAgainstIt()
    {
        PlaceSite site = IndustryPlaceRule.Site(Mine, new PlaceTile[] { new(7, 2, Ore(0.6)), new(9, 4, Ore(1)) }, F);
        Assert.Equal((PlaceSiting.Found, 9, "metals"), (site.Why, site.Tile, site.Family));
        Assert.Equal(1 - 4 * 0.02, site.Score, 9);
        Assert.Equal(7, IndustryPlaceRule.Site(Mine, new PlaceTile[] { new(7, 2, Ore(0.95)), new(9, 12, Ore(1)) }, F).Tile);
    }

    [Fact]
    public void ATieFallsToTheLowerTileInAnyOrder()
    {
        PlaceTile a = new(5, 3, Ore(0.8)), b = new(11, 3, Ore(0.8));
        Assert.Equal(5, IndustryPlaceRule.Site(Mine, new[] { a, b }, F).Tile);
        Assert.Equal(5, IndustryPlaceRule.Site(Mine, new[] { b, a }, F).Tile);
    }

    [Theory]
    // The ore's share at each hilliness is the ground sheet's: flat 4, small hills 8, large hills 11 and mountains 15, over 15.
    [InlineData(GroundSheetRule.Flat, "stone")]
    [InlineData(GroundSheetRule.SmallHills, "metals")]
    [InlineData(GroundSheetRule.LargeHills, "metals")]
    [InlineData(GroundSheetRule.Mountainous, "metals")]
    public void AMineDigsStoneOnlyWhereTheOreIsPoor(int hills, string family) =>
        Assert.Equal(family, IndustryPlaceRule.Site(Mine, new PlaceTile[] { new(1, 0, Ore(GroundSheetRule.OreLumpsAt(hills) / GroundSheetRule.FullOre)) }, F).Family);

    [Fact]
    public void AShortageDecidesWhatItWorksFor()
    {
        var land = new PlaceTile[] { new(1, 1, Ore(0.9)) };
        Assert.Equal("stone", IndustryPlaceRule.Site(Mine, land, F, Of(("stone", 1), ("metals", 0.1))).Family);
        Assert.Equal(PlaceSiting.NotWorthIt, IndustryPlaceRule.Site(Mine, land, F, Of(("crops", 1))).Why);
    }

    [Fact]
    public void TheFirstReasonNoneWillDoIsKept()
    {
        Assert.Equal(PlaceSiting.NoLand, IndustryPlaceRule.Site(Mine, Array.Empty<PlaceTile>(), F).Why);
        Assert.Equal(PlaceSiting.NoLand, IndustryPlaceRule.Site(Mine, new PlaceTile[] { new(1, 13, Ore(1)) }, F).Why);
        Assert.Equal(PlaceSiting.AllTaken, IndustryPlaceRule.Site(Mine, new PlaceTile[] { new(1, 1, Ore(1), true), new(2, 1, Of()) }, F).Why);
        PlaceSite none = IndustryPlaceRule.Site(Farm, new PlaceTile[] { new(1, 1, Of(("Fields", 0.29))) }, F);
        Assert.Equal((PlaceSiting.NoGround, -1), (none.Why, none.Tile));
        Assert.Equal(PlaceSiting.NotKnownYet, IndustryPlaceRule.Site(Farm, new PlaceTile[] { new(1, 1, Of()), new(2, 1, null) }, F).Why);
        // A taken tile's sheet is not worth waiting for.
        Assert.Equal(PlaceSiting.NoGround, IndustryPlaceRule.Site(Farm, new PlaceTile[] { new(1, 1, Of()), new(2, 1, null, true) }, F).Why);
        Assert.Equal(PlaceSiting.Found, IndustryPlaceRule.Site(Farm, new PlaceTile[] { new(1, 1, Of(("Fields", 1))), new(2, 1, null) }, F).Why);
    }

    [Fact]
    public void ASearchTileByTileAnswersAsTheListDoesAndSaysWhenItWentByRoughGround()
    {
        var land = new PlaceTile[] { new(9, 4, Ore(1), Rough: true), new(7, 2, Ore(0.6)), new(3, 1, Ore(1), true) };
        var search = new PlaceSearch(Mine, F);
        foreach (PlaceTile tile in land) search.Look(tile.Tile, tile.Distance, tile.Yields, tile.Taken, tile.Rough);
        Assert.Equal(IndustryPlaceRule.Site(Mine, land, F), search.Best);
        Assert.Equal((9, true), (search.Best.Tile, search.Best.Rough));
        Assert.False(IndustryPlaceRule.Site(Mine, land.Skip(1), F).Rough);
    }

    // ---- Who is short of it ----

    // A miners' town with plenty of metal, and farmers near with much food to spare and hardly any metal.
    static HallMarket Market()
    {
        var families = new List<GoodsFamilyFigures> { new() { Key = "crops", MakeShare = 0.9, NeedShare = 0.5 }, new() { Key = "metals", MakeShare = 0.1, NeedShare = 0.5 } };
        var worth = new Dictionary<string, double> { ["crops"] = 1, ["metals"] = 2 };
        var world = new IndustryWorld();
        IndustryTownFacts Town(string key, double x, int people) => new() { Key = key, Faction = key, X = x, Output = 4000, People = people, Place = 1, Tech = 4, Ground = new[] { 1.0, 1.0 } };
        world.SumTowns(new[] { Town("farmers", 0, 100), Town("crowded", 5, 4000) }, families, worth, 0, new GoodsTownFigures());
        world.UpdatePartners(static (_, _) => false, null, 0, new IndustryDealFigures());
        return new HallMarket(world, worth, new IndustryDealFigures());
    }

    [Fact]
    public void ATownIsWorthAPlaceByWhatIsWantedNearAndWhatItCanSpareForIt()
    {
        HallMarket market = Market();
        PlaceLack lack = IndustryPlaceRule.LackOf("farmers", Mine, "metals", 4000, market, F);
        Assert.InRange(lack.Share, 0.5, 1.0);
        Assert.Equal("crowded", lack.Buyer);
        // It moves output and adds none, so a town with nothing to spare gains nothing by one, however short it is.
        Assert.True(market.Lack("crowded", "metals") > 0);
        Assert.Equal(0.0, market.FreeBut("crowded", "metals"));
        Assert.Equal(0.0, IndustryPlaceRule.LackOf("crowded", Mine, "metals", 4000, market, F).Share);
        Assert.Equal(0.0, IndustryPlaceRule.LackOf("farmers", Mine, "metals", 0, market, F).Share);
    }

    [Fact]
    public void ATownOpensOnePlaceAFamilyAndNoMoreThanItsMost()
    {
        HallMarket market = Market();
        Assert.Equal(new[] { "metals", "stone" }, IndustryPlaceRule.Lacks("farmers", Mine, 4000, Array.Empty<string>(), market, F).Keys.Order());
        Assert.Equal(new[] { "stone" }, IndustryPlaceRule.Lacks("farmers", Mine, 4000, new[] { "metals" }, market, F).Keys);
        Assert.Empty(IndustryPlaceRule.Lacks("farmers", Mine, 4000, new[] { "crops", "salvage" }, market, F));
        Assert.True(F.mostATown * Mine.MovesMost >= F.movedMost, "a town with its most places may move all it is allowed to");
    }

    // ---- When its land changes hands ----

    [Theory]
    [InlineData(5, false, false, 5, PlaceLand.Kept)]
    [InlineData(6, false, false, 5, PlaceLand.Passes)]
    [InlineData(6, false, false, TerritoryMap.Nobody, PlaceLand.Passes)]
    [InlineData(6, true, false, 5, PlaceLand.Held)]
    [InlineData(6, true, true, 5, PlaceLand.Held)]
    [InlineData(1, false, true, 5, PlaceLand.Colonys)]
    [InlineData(TerritoryMap.Nobody, false, false, 5, PlaceLand.Nobodys)]
    [InlineData(TerritoryMap.Nobody, false, false, TerritoryMap.Nobody, PlaceLand.Nobodys)]
    public void APlaceGoesWithItsLand(int holder, bool occupied, bool colony, int ownHolder, PlaceLand becomes) =>
        Assert.Equal(becomes, IndustryPlaceRule.LandUnder(holder, occupied, colony, ownHolder));

    // ---- What it gives ----

    [Fact]
    public void WhatItMovesFollowsItsGroundItsDepthAndItsWork()
    {
        Assert.Equal(8000 * 0.08 * 0.6, IndustryPlaceRule.Gives(Mine, 0.6, 8000, 1, 1), 6);
        Assert.Equal(8000 * 0.08 * 0.6 * 0.75, IndustryPlaceRule.Gives(Mine, 0.6, 8000, 0.75, 1), 6);
        Assert.Equal(0, IndustryPlaceRule.Gives(Mine, 0.6, 8000, 1, 0));
        Assert.Equal(0, IndustryPlaceRule.Gives(Mine, double.NaN, 8000, 1, 1));
    }

    [Fact]
    public void OutputIsMovedNeverMade()
    {
        double[] makes = { 500, 100, 400, 0 }, basket = { 400, 200, 100, 0 };
        PlacesMoved moved = IndustryPlaceRule.Move(makes, basket, null, new[] { new PlaceGift("metals", 80) }, Families, F);
        Assert.Equal(1000, moved.Makes.Sum(), 6);
        Assert.Equal(80, moved.Moved[0], 6);
        Assert.Equal(180, moved.Makes[1], 6);
        // 100 of crops and 300 of clothing to spare: each gives in proportion.
        Assert.Equal(480, moved.Makes[0], 6);
        Assert.Equal(340, moved.Makes[2], 6);
        Assert.Equal(500, makes[0]);
    }

    [Fact]
    public void ItTakesNeitherWhatPeopleNeedNorWhatIsPromised()
    {
        double[] makes = { 500, 100, 400, 0 }, basket = { 500, 200, 300, 0 }, promised = { 0, 0, 70, 0 };
        PlacesMoved moved = IndustryPlaceRule.Move(makes, basket, promised, new[] { new PlaceGift("metals", 60), new PlaceGift("stone", 30) }, Families, F);
        Assert.Equal(new[] { 20.0, 10.0 }, moved.Moved.Select(static m => Math.Round(m, 6)));
        Assert.Equal(370, moved.Makes[2], 6);
        PlacesMoved nothing = IndustryPlaceRule.Move(makes, makes, null, new[] { new PlaceGift("metals", 60) }, Families, F);
        Assert.Equal(makes, nothing.Makes);
        Assert.Equal(0, nothing.Moved[0]);
    }

    [Fact]
    public void ATownsPlacesAreHeldTogetherAndNeverTakeFromEachOther()
    {
        double[] makes = { 400, 100, 500, 0 }, none = new double[4];
        PlacesMoved moved = IndustryPlaceRule.Move(makes, none, null, new[] { new PlaceGift("metals", 300), new PlaceGift("crops", 100), new PlaceGift("gone", 50) }, Families, F);
        Assert.Equal(150, moved.Moved.Sum(), 6);
        Assert.Equal(0, moved.Moved[2]);
        Assert.Equal(1000, moved.Makes.Sum(), 6);
        Assert.Equal(350, moved.Makes[2], 6);
        Assert.True(moved.Makes[0] > 400 && moved.Makes[1] > 100);
    }

    [Fact]
    public void AShutPlaceAsksForNothingAndItsFamilyMayBeTakenFrom()
    {
        double[] makes = { 500, 100, 400, 0 }, none = new double[4];
        PlacesMoved moved = IndustryPlaceRule.Move(makes, none, null, new[] { new PlaceGift("metals", 80), new PlaceGift("crops", 0) }, Families, F);
        Assert.Equal(80, moved.Moved[0], 6);
        Assert.True(moved.Makes[0] < 500, "a farm that is shut keeps no crops back");
    }

    [Fact]
    public void ATownsSumsMoveItsPlacesPartAndNoSilverComesFromNothing()
    {
        var families = new List<GoodsFamilyFigures> { new() { Key = "crops", MakeShare = 0.9, NeedShare = 0.5 }, new() { Key = "metals", MakeShare = 0.1, NeedShare = 0.5 } };
        var worth = new Dictionary<string, double> { ["crops"] = 1, ["metals"] = 2 };
        IndustryTownFacts Town(params PlaceAt[] places) => new() { Key = "farmers", Faction = "f", Output = 4000, People = 100, Place = 1, Tech = 4, Ground = new[] { 1.0, 1.0 }, Places = places };
        IndustryTownSums Sums(params PlaceAt[] places)
        {
            var world = new IndustryWorld();
            world.SumTowns(new[] { Town(places) }, families, worth, 0, new GoodsTownFigures(), true, F);
            return world.Sums["farmers"];
        }
        var mine = new PlaceAt(Mine, 7, "metals", 0.5, 40, 0, 1.0);
        IndustryTownSums before = Sums(), after = Sums(mine);
        Assert.Empty(before.Places);
        PlaceRun run = Assert.Single(after.Places);
        Assert.Equal((7, "metals"), (run.Tile, run.Family));
        Assert.Equal(4000 * Mine.MovesMost * 0.5, run.Asked, 6);
        Assert.Equal(run.Asked, run.Moved, 6);
        Assert.Equal(before.Makes.Sum(), after.Makes.Sum(), 6);
        Assert.Equal(before.Makes[1] + run.Moved, after.Makes[1], 6);
        Assert.True(after.Met[1] >= before.Met[1]);
        Assert.Equal(before.Met[0], after.Met[0], 6);
        // Shut, it gives nothing, and its run says so.
        Assert.Equal(new PlaceRun(7, "metals", 0, 0), Assert.Single(Sums(mine with { Open = 0 }).Places));
    }

    [Fact]
    public void APlaceIsWeighedAsIfItsOwnGiftWereNotThere()
    {
        var families = new List<GoodsFamilyFigures> { new() { Key = "crops", MakeShare = 0.95, NeedShare = 0.5 }, new() { Key = "metals", MakeShare = 0.05, NeedShare = 0.5 } };
        var worth = new Dictionary<string, double> { ["crops"] = 1, ["metals"] = 2 };
        (HallMarket Market, IndustryTownSums Sums) World(params PlaceAt[] places)
        {
            var world = new IndustryWorld();
            world.SumTowns(new[] { new IndustryTownFacts { Key = "a", Faction = "f", Output = 4000, People = 80, Place = 1, Tech = 4, Ground = new[] { 1.0, 1.0 }, Places = places } },
                families, worth, 0, new GoodsTownFigures(), true, F);
            world.UpdatePartners(static (_, _) => false, null, 0, new IndustryDealFigures());
            return (new HallMarket(world, worth, new IndustryDealFigures()), world.Sums["a"]);
        }
        double without = IndustryPlaceRule.LackOf("a", Mine, "metals", 4000, World().Market, F).Share;
        (HallMarket market, IndustryTownSums sums) = World(new PlaceAt(Mine, 7, "metals", 1.0, 0, 0, 1.0));
        double gave = sums.Places[0].Moved;
        Assert.True(gave > 0 && without > 0);
        Assert.Equal(without, IndustryPlaceRule.LackOf("a", Mine, "metals", 4000, market, F, gave).Share, 6);
        Assert.True(IndustryPlaceRule.LackOf("a", Mine, "metals", 4000, market, F).Share < without);
    }

    [Theory]
    [InlineData(100, 100, 1.0, false)]
    [InlineData(100, 25, 1.0, false)]
    [InlineData(100, 24, 1.0, true)]
    [InlineData(100, 100, 0.24, true)]
    [InlineData(0, 0, 1.0, false)]
    public void AQuadrumIsOfNoUseWithNobodyToSpareOrNobodyToWantIt(double asked, double moved, double used, bool idle) =>
        Assert.Equal(idle, IndustryPlaceRule.Idle(new PlaceRun(1, "metals", asked, moved, used), F));

    [Fact]
    public void WhatAPlaceGaveIsUsedAtHomeOrSoldOrLiesUnused()
    {
        var families = new List<GoodsFamilyFigures> { new() { Key = "crops", MakeShare = 0.9, NeedShare = 0.5 }, new() { Key = "metals", MakeShare = 0.1, NeedShare = 0.5 } };
        var worth = new Dictionary<string, double> { ["crops"] = 1, ["metals"] = 2 };
        double Used(int people)
        {
            var world = new IndustryWorld();
            world.SumTowns(new[] { new IndustryTownFacts { Key = "a", Faction = "f", Output = 4000, People = people, Place = 1, Tech = 4, Ground = new[] { 1.0, 1.0 },
                Places = new[] { new PlaceAt(Mine, 7, "metals", 1.0, 0, 0, 1.0) } } }, families, worth, 0, new GoodsTownFigures(), true, F);
            world.SellHalls(families, worth);
            return world.Sums["a"].Places[0].Used;
        }
        // It makes 400 of metal and its mine moves 320 more. 40 people want 200, so none of the mine's is used; 120 want 600, so 200 of it is; 200 want all.
        Assert.Equal(0.0, Used(40), 6);
        Assert.Equal(200.0 / 320.0, Used(120), 6);
        Assert.Equal(1.0, Used(200), 6);
    }

    // ---- How it runs down ----

    [Fact]
    public void ARicherDepositLastsLonger()
    {
        Assert.Equal(20, IndustryPlaceRule.Deposit(Mine, 0));
        Assert.Equal(40, IndustryPlaceRule.Deposit(Mine, 0.5));
        Assert.Equal(60, IndustryPlaceRule.Deposit(Mine, 1));
        Assert.Equal(0, IndustryPlaceRule.Deposit(Farm, 1));
    }

    [Fact]
    public void ItGivesALittleLessEachYearAndThreeQuartersInItsLast()
    {
        Assert.Equal(1, IndustryPlaceRule.Depth(20, 3, F), 9);
        Assert.Equal(1 - 0.25 / 4, IndustryPlaceRule.Depth(20, 4, F), 9);
        Assert.Equal(0.75, IndustryPlaceRule.Depth(20, 16, F), 9);
        Assert.Equal(0.75, IndustryPlaceRule.Depth(20, 19, F), 9);
        Assert.Equal(0, IndustryPlaceRule.Depth(20, 20, F));
        Assert.Equal(1, IndustryPlaceRule.Depth(0, 500, F));
        Assert.Equal(1, IndustryPlaceRule.Depth(4, 3, F));
        for (int size = 1; size <= 61; size++)
            for (int worked = 1; worked < size; worked++)
                Assert.InRange(IndustryPlaceRule.Depth(size, worked, F), 0.75, IndustryPlaceRule.Depth(size, worked - 1, F));
    }

    [Fact]
    public void ItsTownIsWarnedAYearAhead()
    {
        Assert.False(IndustryPlaceRule.Warns(20, 15, F));
        Assert.True(IndustryPlaceRule.Warns(20, 16, F));
        Assert.False(IndustryPlaceRule.WorkedOut(20, 19));
        Assert.True(IndustryPlaceRule.WorkedOut(20, 20));
        Assert.False(IndustryPlaceRule.Warns(0, 500, F));
        Assert.False(IndustryPlaceRule.WorkedOut(0, 500));
    }

    // ---- Where its smoke goes ----

    static readonly double[] Hexagon = { 30, 90, 150, 210, 270, 330 };

    [Fact]
    public void SmokeFallsDownwindAndNoneIsLost()
    {
        // A west wind: half stays, the rest goes east, most of it to the tile straight downwind.
        (double own, double[] parts) = IndustryPlaceRule.Drift(0.01, 270, Hexagon, F);
        Assert.Equal(0.005, own, 9);
        Assert.Equal(0.01, own + parts.Sum(), 9);
        Assert.True(parts[1] > parts[0] && parts[0] > 0);
        Assert.Equal(parts[0], parts[2], 9);
        Assert.Equal(new[] { 0.0, 0.0, 0.0 }, parts.Skip(3));
    }

    [Fact]
    public void StraightAcrossTheWindTakesNone()
    {
        double[] parts = IndustryPlaceRule.Drift(0.01, 0, Hexagon, F).Neighbours;
        Assert.Equal(new[] { 0.0, 0.0 }, new[] { parts[1], parts[4] });
        Assert.Equal(parts[2], parts[3], 9);
    }

    [Fact]
    public void InACalmOrWithNobodyDownwindItStays()
    {
        Assert.Equal(0.01, IndustryPlaceRule.Drift(0.01, null, Hexagon, F).Own);
        Assert.Equal(0.01, IndustryPlaceRule.Drift(0.01, double.NaN, Hexagon, F).Own);
        Assert.Equal(0.01, IndustryPlaceRule.Drift(0.01, 270, new[] { 270.0, 0.0 }, F).Own);
        Assert.Equal(0.01, IndustryPlaceRule.Drift(0.01, 270, Array.Empty<double>(), F).Own);
    }

    static PlaceSmoke After(PlaceSmoke on, int years, double falls, double metals)
    {
        for (int i = 0; i < years * 4; i++) on = IndustryPlaceRule.Turn(on, falls, metals, F);
        return on;
    }

    [Fact]
    public void SootFadesAndMetalsStayAsTheRecordsTableSays()
    {
        double metals = Mine.Wants[0].MetalsShare;
        PlaceSmoke mine = After(default, 15, Mine.Smoke, metals);
        Assert.Equal(0.14, After(default, 5, Mine.Smoke, metals).All, 2);
        Assert.Equal(0.20, After(default, 10, Mine.Smoke, metals).All, 2);
        Assert.Equal(0.23, mine.All, 2);
        PlaceSmoke left = After(mine, 10, 0, 0);
        Assert.Equal(0.08, left.All, 2);
        Assert.Equal(0.06, left.Metals, 6);
        Assert.Equal(0.19, After(default, 15, 0.01, 0).All, 2);
        Assert.Equal(0.20, After(default, 50, 0.01, 0).All, 2);
    }

    [Fact]
    public void ACleanUpTakesHalfOfBothAndOursNeverOutlastsTheTiles()
    {
        PlaceSmoke clean = IndustryPlaceRule.CleanUp(new PlaceSmoke(0.2, 0.06), F);
        Assert.Equal(0.1, clean.Soot, 9);
        Assert.Equal(0.03, clean.Metals, 9);
        PlaceSmoke held = IndustryPlaceRule.Held(new PlaceSmoke(0.15, 0.05), 0.1);
        Assert.Equal(0.075, held.Soot, 9);
        Assert.Equal(0.025, held.Metals, 9);
        Assert.Equal(new PlaceSmoke(0.15, 0.05), IndustryPlaceRule.Held(new PlaceSmoke(0.15, 0.05), 0.5));
        Assert.Equal(0, IndustryPlaceRule.Held(new PlaceSmoke(0.15, 0.05), 0).All);
    }

    [Fact]
    public void FadingAndFallingAreAQuadrumBetweenThem()
    {
        var on = new PlaceSmoke(0.2, 0.05);
        Assert.Equal(IndustryPlaceRule.Turn(on, 0.01, 0.1, F), IndustryPlaceRule.Fall(IndustryPlaceRule.Fade(on, F), 0.01, 0.1));
        Assert.Equal(new PlaceSmoke(0.19, 0.05), IndustryPlaceRule.Fade(on, F));
    }

    [Fact]
    public void WhatIsNotOursOnATileIsLeftAloneAndItNeverHoldsMoreThanAll()
    {
        // 0.3 from a crashed ship, 0.1 ours that fades to 0.08.
        (double tile, PlaceSmoke ours) = IndustryPlaceRule.OnTile(0.4, new PlaceSmoke(0.1, 0), new PlaceSmoke(0.08, 0));
        Assert.Equal(0.38, tile, 9);
        Assert.Equal(0.08, ours.All, 9);
        (tile, ours) = IndustryPlaceRule.OnTile(0.99, default, new PlaceSmoke(0.03, 0.01));
        Assert.Equal(1.0, tile, 9);
        Assert.Equal(0.01, ours.All, 9);
        Assert.Equal(0.0025, ours.Metals, 9);
        Assert.Equal(0.0, IndustryPlaceRule.OnTile(0.1, new PlaceSmoke(0.1, 0), default).Tile, 9);
    }

    [Fact]
    public void SmokeCostsHarvestByTheEconomysOwnRule()
    {
        var on = new PlaceSmoke(0.15, 0.05);
        Assert.Equal(0.1, IndustryPlaceRule.HarvestLost(on), 6);
        float clean = EconomyRule.HarvestShare(10, 10, 15, 1f, 0f, new EconomyFigures()), smoked = EconomyRule.HarvestShare(10, 10, 15, 1f, 0.2f, new EconomyFigures());
        Assert.Equal(1.0 - IndustryPlaceRule.HarvestLost(on), smoked / clean, 5);
    }

    [Fact]
    public void ATownsHallsSmokeAsOneByTheWorkTheyDid()
    {
        // A foundry at full work and a mill at half of the same smoke: two thirds of it is the foundry's.
        (double smoke, double metals) = IndustryPlaceRule.Together(new[] { (0.01, 1.0, 0.1), (0.01, 0.5, 0.0) });
        Assert.Equal(0.015, smoke, 9);
        Assert.Equal(0.1 / 1.5, metals, 9);
        Assert.Equal((0.0, 0.0), IndustryPlaceRule.Together(new[] { (0.01, 0.0, 0.1) }));
    }

    [Fact]
    public void ASavesLineOfSmokeReadsBack()
    {
        var had = new Dictionary<int, PlaceSmoke> { [12345] = new(0.18765, 0.0123), [7] = new(0.0005, 0) };
        string text = SmokeBook.ToText(had);
        Assert.Equal("12345:18765:1230;7:50:0;", text);
        Assert.Equal(had, SmokeBook.Parse(text, out int dropped));
        Assert.Equal(0, dropped);
        Assert.Single(SmokeBook.Parse("5:10:0;rubbish;6:1;-3:1:1;", out dropped));
        Assert.Equal(3, dropped);
        Assert.Empty(SmokeBook.Parse(null, out _));
    }

    // ---- The cap (Framework 0.868.0; piece 3; the owner's cards wi4-cap-full and wi4-near-share) ----

    static List<PlaceStanding> Standing(int near, int far, double score = 0.5)
    {
        var standing = new List<PlaceStanding>();
        for (int i = 0; i < near; i++) standing.Add(new PlaceStanding(100 + i, true, score, false));
        for (int i = 0; i < far; i++) standing.Add(new PlaceStanding(200 + i, false, score, false));
        return standing;
    }

    [Fact]
    public void AQuarterOfTheCapIsKeptForTownsNearAColony()
    {
        Assert.Equal(10, IndustryPlaceRule.Kept(40, F));
        Assert.Equal(20, IndustryPlaceRule.Kept(80, F));
        Assert.Equal(5, IndustryPlaceRule.Kept(20, F));
        Assert.Equal(0, IndustryPlaceRule.Kept(1, F));
        Assert.Equal(0, IndustryPlaceRule.Kept(0, F));
        Assert.Equal(0, IndustryPlaceRule.Kept(-3, F));
    }

    [Fact]
    public void ThereIsRoomBelowTheCapButFarTownsShareOnlyTheirPart()
    {
        Assert.Equal(PlaceRoom.Free, IndustryPlaceRule.Room(40, Standing(0, 29), near: false, 0.4, 0, F).Room);
        // Thirty far places stand: the other ten are kept, so a far town's waits on a better score, and a near town's goes in.
        Assert.Equal(PlaceRoom.NotBetter, IndustryPlaceRule.Room(40, Standing(0, 30), near: false, 0.5, 0, F).Room);
        Assert.Equal(PlaceRoom.Free, IndustryPlaceRule.Room(40, Standing(0, 30), near: true, 0.1, 0, F).Room);
        // A near town may take any free spot, past the ten kept for it.
        Assert.Equal(PlaceRoom.Free, IndustryPlaceRule.Room(40, Standing(15, 20), near: true, 0.1, 0, F).Room);
    }

    [Fact]
    public void ACapOfNoneOpensNoneAndASmallCapKeepsNoneForNearTowns()
    {
        Assert.Equal(PlaceRoom.None, IndustryPlaceRule.Room(0, Standing(0, 0), near: true, 1, 0, F).Room);
        Assert.Equal(PlaceRoom.Free, IndustryPlaceRule.Room(1, Standing(0, 0), near: false, 0.4, 0, F).Room);
        Assert.Equal(PlaceRoom.Free, IndustryPlaceRule.Room(1, Standing(0, 0), near: true, 0.4, 0, F).Room);
        // All of the cap kept for near towns: a far town has no spot at all.
        var allKept = new IndustryPlaceFigures { nearShare = 1 };
        Assert.Equal(PlaceRoom.None, IndustryPlaceRule.Room(4, Standing(0, 0), near: false, 1, 0, allKept).Room);
    }

    [Fact]
    public void AtTheCapTheWeakestMakesWayOnlyForOneAQuarterBetter()
    {
        List<PlaceStanding> standing = Standing(10, 29);
        standing.Add(new PlaceStanding(77, false, 0.4, false));
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 77), IndustryPlaceRule.Room(40, standing, near: false, 0.5, 0, F));
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 77), IndustryPlaceRule.Room(40, standing, near: false, 0.9, 0, F));
        // 0.49 is not a quarter more than 0.4, so the two never swap back and forth.
        Assert.Equal(PlaceRoom.NotBetter, IndustryPlaceRule.Room(40, standing, near: false, 0.49, 0, F).Room);
        Assert.Equal(PlaceRoom.NotBetter, IndustryPlaceRule.Room(40, standing, near: false, 0.4, 0, F).Room);
        // A weakest worth nothing still makes way only for one worth something.
        standing[^1] = new PlaceStanding(77, false, 0, false);
        Assert.Equal(PlaceRoom.NotBetter, IndustryPlaceRule.Room(40, standing, near: false, 0, 0, F).Room);
        Assert.Equal(PlaceRoom.MakesWay, IndustryPlaceRule.Room(40, standing, near: false, 0.01, 0, F).Room);
    }

    static List<PlaceStanding> OfKinds(int near, int far, int farms, double score = 0.5)
    {
        List<PlaceStanding> standing = Standing(near, far, score);
        for (int i = 0; i < standing.Count; i++) standing[i] = standing[i] with { Kind = standing.Count - i <= farms ? "Farm" : "Mine" };
        return standing;
    }

    [Fact]
    public void NoKindTakesMoreThanItsShareOfTheCap()
    {
        Assert.Equal(12, IndustryPlaceRule.KindMost(40, F));
        Assert.Equal(1, IndustryPlaceRule.KindMost(1, F));
        Assert.Equal(0, IndustryPlaceRule.KindMost(0, F));
        Assert.Equal(40, IndustryPlaceRule.KindMost(40, new IndustryPlaceFigures { kindShare = 1 }));
        // Eleven farms: a twelfth has a free spot. Twelve: a thirteenth has none, though the world is half empty; a mill still does.
        Assert.Equal(PlaceRoom.Free, IndustryPlaceRule.Room(40, OfKinds(0, 20, 11), false, 0.5, 0, F, "Farm").Room);
        Assert.Equal(PlaceRoom.NotBetter, IndustryPlaceRule.Room(40, OfKinds(0, 20, 12), false, 0.5, 0, F, "Farm").Room);
        Assert.Equal(PlaceRoom.Free, IndustryPlaceRule.Room(40, OfKinds(0, 20, 12), false, 0.4, 0, F, "Mill").Room);
        // A better farm takes the weakest farm's spot, never the weaker mine's.
        List<PlaceStanding> standing = OfKinds(0, 20, 12);
        standing[0] = standing[0] with { Score = 0.1 };
        standing[^1] = standing[^1] with { Score = 0.3 };
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, standing[^1].Tile), IndustryPlaceRule.Room(40, standing, false, 0.9, 0, F, "Farm"));
        Assert.Equal(PlaceRoom.ClosedEnough, IndustryPlaceRule.Room(40, standing, false, 0.9, F.closingsAQuadrum, F, "Farm").Room);
        // An abandoned farm is no farm a town works, so it does not count.
        standing[^1] = standing[^1] with { Abandoned = true };
        Assert.Equal(PlaceRoom.Free, IndustryPlaceRule.Room(40, standing, false, 0.5, 0, F, "Farm").Room);
    }

    [Fact]
    public void AFarTownsFarmNeverTakesANearTownsSpot()
    {
        // All twelve farms are near towns': a far town's better one waits, and a near town's takes the weakest.
        var standing = new List<PlaceStanding>();
        for (int i = 0; i < 12; i++) standing.Add(new PlaceStanding(100 + i, true, 0.2, false, "Farm"));
        Assert.Equal(PlaceRoom.NotBetter, IndustryPlaceRule.Room(40, standing, near: false, 0.9, 0, F, "Farm").Room);
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 100), IndustryPlaceRule.Room(40, standing, near: true, 0.9, 0, F, "Farm"));
    }

    [Fact]
    public void WeakestMakesWayWithinEachPart()
    {
        // Full: ten near, thirty far. The weakest of all is a near town's, but a far town's new place closes a far one.
        List<PlaceStanding> standing = Standing(9, 29);
        standing.Add(new PlaceStanding(11, true, 0.1, false));
        standing.Add(new PlaceStanding(22, false, 0.3, false));
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 22), IndustryPlaceRule.Room(40, standing, near: false, 0.6, 0, F));
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 11), IndustryPlaceRule.Room(40, standing, near: true, 0.6, 0, F));
        // Far towns holding more than their thirty (the colony moved, or the cap was lowered): a near town's new place closes a far one.
        List<PlaceStanding> farOver = Standing(5, 34);
        farOver.Add(new PlaceStanding(22, false, 0.3, false));
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 22), IndustryPlaceRule.Room(40, farOver, near: true, 0.6, 0, F));
        // Near towns holding more than their ten while far towns have room: a far town's new place closes a near one.
        List<PlaceStanding> nearOver = Standing(19, 20);
        nearOver.Add(new PlaceStanding(11, true, 0.1, false));
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 11), IndustryPlaceRule.Room(40, nearOver, near: false, 0.6, 0, F));
    }

    [Fact]
    public void AnAbandonedPlaceGoesFirstAndATieFallsToTheLowerTile()
    {
        List<PlaceStanding> standing = Standing(10, 28);
        standing.Add(new PlaceStanding(300, false, 0.05, false));
        standing.Add(new PlaceStanding(301, false, 0.9, true));
        // The abandoned one goes for any new place, however poor, though a worked one is weaker by its score.
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 301), IndustryPlaceRule.Room(40, standing, near: false, 0.01, 0, F));
        List<PlaceStanding> tied = Standing(10, 30, 0.2);
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 200), IndustryPlaceRule.Room(40, tied, near: false, 0.5, 0, F));
    }

    [Fact]
    public void AtMostTwoMakeWayInAQuadrum()
    {
        List<PlaceStanding> standing = Standing(10, 30, 0.2);
        Assert.Equal(PlaceRoom.MakesWay, IndustryPlaceRule.Room(40, standing, near: false, 0.9, 1, F).Room);
        Assert.Equal(PlaceRoom.ClosedEnough, IndustryPlaceRule.Room(40, standing, near: false, 0.9, 2, F).Room);
        // Free room is never held back by it.
        Assert.Equal(PlaceRoom.Free, IndustryPlaceRule.Room(40, Standing(0, 3), near: false, 0.9, 2, F).Room);
    }

    [Fact]
    public void OverALoweredCapOneClosesForOneAndNoneOtherwise()
    {
        // Forty stand and the cap is now twenty: nothing closes by itself, and a better place still takes the weakest's spot, one for one.
        List<PlaceStanding> standing = Standing(10, 29);
        standing.Add(new PlaceStanding(77, false, 0.1, false));
        Assert.Equal(new PlaceRoomFor(PlaceRoom.MakesWay, 77), IndustryPlaceRule.Room(20, standing, near: false, 0.6, 0, F));
        Assert.Equal(PlaceRoom.NotBetter, IndustryPlaceRule.Room(20, standing, near: false, 0.11, 0, F).Room);
    }

    [Fact]
    public void AStandingPlaceIsWorthItsGroundItsDepthAndItsTownsLack()
    {
        Assert.Equal(0.6, IndustryPlaceRule.Standing(0.6, 1, 1), 9);
        Assert.Equal(0.6 * 0.75 * 0.5, IndustryPlaceRule.Standing(0.6, 0.75, 0.5), 9);
        Assert.Equal(0, IndustryPlaceRule.Standing(0.6, 0, 1));
        Assert.Equal(0, IndustryPlaceRule.Standing(double.NaN, 1, 1));
        Assert.Equal(1, IndustryPlaceRule.Standing(4, 2, 9));
    }

    [Fact]
    public void APlaceIsNamedAfterTheYieldItsGroundIsCountedBy()
    {
        // Ore in the hills: counted by the ore. Flat land: by the stone, at half.
        Assert.Equal("Ore", IndustryPlaceRule.Leading(Mine.Wants[0], Ore(0.8)));
        Assert.Equal("Stone", IndustryPlaceRule.Leading(Mine.Wants[1], Ore(0.1)));
        Assert.Null(IndustryPlaceRule.Leading(Farm.Wants[0], Ore(0.8)));
        var either = new PlaceWant("stone", Of(("Stone", 0.5), ("Obsidian", 0.5)));
        Assert.Equal("Obsidian", IndustryPlaceRule.Leading(either, Of(("Stone", 1), ("Obsidian", 1))));
    }

    [Fact]
    public void APlaceSellsWhatItGaveUpToAMost()
    {
        Assert.Equal(635, IndustryPlaceRule.StockWorth(635, F), 9);
        Assert.Equal(2000, IndustryPlaceRule.StockWorth(9000, F), 9);
        // Before its first quadrum its figure is -1: it has nothing to sell.
        Assert.Equal(0, IndustryPlaceRule.StockWorth(-1, F));
        Assert.Equal(0, IndustryPlaceRule.StockWorth(double.NaN, F));
    }

    [Fact]
    public void AStockIsSharedByWeightAndNeverComesToMoreThanItsWorth()
    {
        Assert.Equal(new[] { 100, 10 }, IndustryPlaceRule.Counts(400, new[] { (2.0, 1.0), (20.0, 1.0) }));
        // Dearer than its part of 100, and still within what is left of the whole: there is one.
        Assert.Equal(new[] { 25, 1 }, IndustryPlaceRule.Counts(200, new[] { (4.0, 1.0), (100.5 - 1.0, 0.98) }));
        // Dearer than everything that is left: none.
        Assert.Equal(new[] { 25, 0 }, IndustryPlaceRule.Counts(200, new[] { (4.0, 1.0), (150.0, 1.0) }));
        Assert.Equal(new[] { 0, 0, 5 }, IndustryPlaceRule.Counts(10, new[] { (0.0, 1.0), (2.0, 0.0), (2.0, 1.0) }));
        Assert.Empty(IndustryPlaceRule.Counts(100, Array.Empty<(double, double)>()));
        foreach (double worth in new[] { 0.0, 1.0, 37.5, 635.0, 2000.0 })
        {
            var goods = new[] { (1.9, 0.6), (32.0, 0.25), (1.2, 0.15) };
            int[] counts = IndustryPlaceRule.Counts(worth, goods);
            Assert.True(counts.Select((count, i) => count * goods[i].Item1).Sum() <= worth + 1e-6);
        }
    }

    [Fact]
    public void WhatIsLeftOfAPlaceFallsAwayOverItsYearAndIsTakenOnce()
    {
        Assert.Equal(1, IndustryPlaceRule.LeftNow(0, 1, stripped: false), 9);
        Assert.Equal(0.5, IndustryPlaceRule.LeftNow(0.5, 1, stripped: false), 9);
        Assert.Equal(0, IndustryPlaceRule.LeftNow(3, 1, stripped: false));
        Assert.Equal(0, IndustryPlaceRule.LeftNow(0, 1, stripped: true));
        Assert.Equal(0, IndustryPlaceRule.LeftNow(0, 0, stripped: false));
        Assert.Equal(180, IndustryPlaceRule.StripWorth(600, 1, F), 9);
        Assert.Equal(90, IndustryPlaceRule.StripWorth(600, 0.5, F), 9);
    }

    [Fact]
    public void AnEmptyPlaceIsSalvageForATownThatTakesIt()
    {
        Dictionary<string, double> ground = Of(("Salvage", 0.2), ("Ore", 0.7));
        Assert.Equal(0.6, IndustryPlaceRule.WithLeft(ground, 1, F)["Salvage"], 9);
        Assert.Equal(0.7, IndustryPlaceRule.WithLeft(ground, 1, F)["Ore"], 9);
        // Never less than the ground gives by itself, and the ground's own yields are left as they were.
        Assert.Equal(0.2, IndustryPlaceRule.WithLeft(ground, 0.1, F)["Salvage"], 9);
        Assert.Equal(0.2, ground["Salvage"], 9);
        // Half its year gone, there is just enough for a yard; later there is not.
        Assert.True(IndustryPlaceRule.WithLeft(Of(), 0.5, F)["Salvage"] >= F.leastGround);
        Assert.True(IndustryPlaceRule.WithLeft(Of(), 0.45, F)["Salvage"] < F.leastGround);
    }
}
