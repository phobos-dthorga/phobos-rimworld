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
}
