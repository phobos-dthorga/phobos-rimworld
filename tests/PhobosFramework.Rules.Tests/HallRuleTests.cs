using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Halls inside towns (Framework 0.860.0; IN9, IN11 to IN16 in docs/development/world-industry.md, slice 3 piece 4).</summary>
public class HallRuleTests
{
    static readonly GoodsTownFigures Town = new();
    static readonly IndustryDealFigures Deals = new();
    static readonly HallFigures F = new();
    static readonly Func<string, string, bool> Peace = (_, _) => false;

    // Hides from the land, leather from hides and salt.
    static List<GoodsFamilyFigures> Families() => new()
    {
        new() { Key = "hides", MakeShare = 0.6, NeedShare = 0.1, GroundYields = new() { "Herds" } },
        new() { Key = "salt", MakeShare = 0.2, NeedShare = 0.1, GroundYields = new() { "Pans" } },
        new() { Key = "leather", MakeShare = 0.2, NeedShare = 0.8 },
    };

    static readonly Dictionary<string, double> Worth = new() { ["hides"] = 2.0, ["salt"] = 1.0, ["leather"] = 5.0 };

    static HallKindFigures Tannery(double goods = 200, int cost = 200) => new()
    {
        Key = "Tannery", Family = "leather", Goods = new[] { goods, goods * 2.4, goods * 4.8 }, Cost = new[] { cost, cost * 2, cost * 4 },
        Row = HallRule.RowOf("leather", null, 0.25, new Dictionary<string, double> { ["hides"] = 0.8, ["salt"] = 0.2 }),
    };

    static HallState Hall(double met, double sold, int quadrums = 3, HallSize size = HallSize.Small)
    {
        var hall = new HallState { Kind = "Tannery", Size = size, Opened = 4 };
        for (int i = 0; i < quadrums; i++) hall.Ran(new HallRun { Met = met, Sold = sold, Lacks = "hides" });
        return hall;
    }

    [Fact]
    public void AKindsRowLeavesOutItsOwnGoodsAndMakesUpTheRest()
    {
        var measured = new GoodsInputRow { Family = "leather", WorkShare = 0.3 };
        measured.Shares["leather"] = 0.5;
        measured.Shares["hides"] = 0.3;
        measured.Shares["salt"] = 0.2;
        GoodsInputRow row = HallRule.RowOf("leather", measured)!;
        Assert.False(row.Shares.ContainsKey("leather"));
        Assert.Equal(0.6, row.Shares["hides"], 6);
        Assert.Equal(0.4, row.Shares["salt"], 6);
        Assert.Equal(0.3, row.WorkShare, 6);
        Assert.Equal(0.15, HallRule.RowOf("leather", measured, 0.15)!.WorkShare, 6);
        Assert.Null(HallRule.RowOf("leather", null));
        Assert.Null(HallRule.RowOf("leather", null, 0.2));
        Assert.Null(HallRule.RowOf("leather", null, 0.2, new Dictionary<string, double> { ["leather"] = 1.0 }));
    }

    [Fact]
    public void OnlyItsWorkIsNewWorthAndItIsHeldToAShareOfTheTowns()
    {
        double[] plenty = { 1e6, 1e6, 0 }, none = { 0, 0, 0 };
        HallsRun run = HallRule.Run(new[] { new HallAt(Tannery(), HallSize.Small) }, 10_000, plenty, none, Families(), Town);
        // Goods worth 200, a quarter of it work: the rest left the families it was made from.
        Assert.Equal(50, run.Work, 4);
        Assert.Equal(200, run.Made[2], 4);
        Assert.Equal(run.Made.Sum() - run.Used.Sum(), run.Work, 4);
        HallsRun capped = HallRule.Run(new[] { new HallAt(Tannery(100_000), HallSize.Large) }, 1000, plenty, none, Families(), Town);
        Assert.Equal(Town.HallCap * 1000, capped.Work, 4);
    }

    [Fact]
    public void PeopleComeFirstAndWhatItLacksIsNamed()
    {
        // 120 of hides wanted: 160 in the town, of which its people need 100.
        HallsRun run = HallRule.Run(new[] { new HallAt(Tannery(), HallSize.Small) }, 10_000, new double[] { 160, 1000, 0 }, new double[] { 100, 0, 0 }, Families(), Town);
        Assert.Equal("hides", run.Runs[0].Lacks);
        Assert.InRange(run.Runs[0].Met, 0.5, 0.7);
        Assert.Equal(60, run.Used[0], 4);
        HallsRun empty = HallRule.Run(new[] { new HallAt(Tannery(), HallSize.Small) }, 10_000, new double[3], new double[3], Families(), Town);
        Assert.Equal(0, empty.Work);
        Assert.Equal(0, empty.Runs[0].Met);
    }

    [Fact]
    public void WhatSoldIsTheHallsOwnShare()
    {
        Assert.Equal(1.0, HallRule.Sold(100, 0, 50, 0));
        Assert.Equal(0.5, HallRule.Sold(200, 100, 150, 0), 6);
        Assert.Equal(1.0, HallRule.Sold(200, 100, 150, 50), 6);
        Assert.Equal(0.0, HallRule.Sold(200, 100, 20, 0), 6);
    }

    static (IndustryWorld World, HallMarket Market) Two(string wars = "")
    {
        var world = new IndustryWorld();
        double[] herds = GoodsTownRule.GroundFactors(Families(), new Dictionary<string, double> { ["Herds"] = 1.0, ["Pans"] = 1.0 }, Town);
        IndustryTownFacts Facts(string key, double x, double output, int people) =>
            new() { Key = key, Faction = key + wars, X = x, Output = output, People = people, Place = 1, Tech = 4, Ground = herds };
        world.SumTowns(new[] { Facts("herders", 0, 4000, 40), Facts("evene", 5, 1000, 200) }, Families(), Worth, 0, Town);
        world.UpdatePartners(wars.Length > 0 ? (a, b) => a != b : Peace, null, 0, Deals);
        return (world, new HallMarket(world, Worth, Deals));
    }

    [Fact]
    public void ATownBuildsWhereItHasTheMakingsAndSomebodyNearIsShort()
    {
        (_, HallMarket market) = Two();
        HallPlan plan = HallRule.Build("herders", 1, 4, null, Array.Empty<string>(), market, new[] { Tannery() }, Families(), 7, F);
        Assert.Equal("Tannery", plan.Kind!.Key);
        Assert.Equal("hides", plan.Spares);
        Assert.InRange(plan.Score, 0.35, 1.0);
        Assert.Equal(1.0, plan.Inputs, 6);
        // No room, no tech, too small a place, or one already: nothing to build.
        var harder = Tannery();
        (harder.LeastPlace, harder.LeastTech) = (2, 5);
        Assert.Null(HallRule.Build("herders", 1, 4, null, Array.Empty<string>(), market, new[] { harder }, Families(), 7, F).Kind);
        Assert.Null(HallRule.Build("herders", 1, 4, null, new[] { "Tannery" }, market, new[] { Tannery() }, Families(), 7, F).Kind);
        Assert.Null(HallRule.Build("herders", 0, 4, null, new[] { "Other" }, market, new[] { Tannery() }, Families(), 7, F).Kind);
    }

    [Fact]
    public void AKindThatNeedsWaterIsOnlyForATownThatHasIt()
    {
        (_, HallMarket market) = Two();
        HallKindFigures yard = Tannery();
        yard.NeedsWater = true;
        Assert.Null(HallRule.Build("herders", 1, 4, null, Array.Empty<string>(), market, new[] { yard }, Families(), 7, F, byWater: false).Kind);
        Assert.Equal("Tannery", HallRule.Build("herders", 1, 4, null, Array.Empty<string>(), market, new[] { yard }, Families(), 7, F, byWater: true).Kind!.Key);
        // And one that needs none is not held back by dry land.
        Assert.Equal("Tannery", HallRule.Build("herders", 1, 4, null, Array.Empty<string>(), market, new[] { Tannery() }, Families(), 7, F, byWater: false).Kind!.Key);
    }

    [Fact]
    public void WithoutItsMainInputItIsNotBuiltAndTheLackIsNamed()
    {
        (_, HallMarket market) = Two();
        HallKindFigures kind = Tannery();
        kind.Row = HallRule.RowOf("leather", null, 0.25, new Dictionary<string, double> { ["dye"] = 0.6, ["hides"] = 0.4 });
        var families = Families();
        families.Add(new GoodsFamilyFigures { Key = "dye" });
        HallPlan plan = HallRule.Weigh("herders", kind, null, market, families, F);
        Assert.Equal(0, plan.Inputs);
        Assert.Equal(0, plan.Score);
        Assert.Equal("dye", plan.Lacks);
    }

    [Fact]
    public void ANeighboursHallOfTheSameKindMakesItLessWorthWhile()
    {
        (IndustryWorld world, HallMarket alone) = Two();
        var shared = new HallMarket(world, Worth, Deals, new[] { ("evene", "Tannery") });
        double first = HallRule.Weigh("herders", Tannery(), null, alone, Families(), F).Score, second = HallRule.Weigh("herders", Tannery(), null, shared, Families(), F).Score;
        Assert.Equal(first * F.neighbourHas, second, 6);
    }

    [Fact]
    public void ItGrowsAfterThreeGoodQuadrumsAndClosesAfterThreeBad()
    {
        Assert.Equal(-1, HallRule.Grow(new[] { Hall(1, 1, 2) }, F));
        Assert.Equal(0, HallRule.Grow(new[] { Hall(1, 1) }, F));
        Assert.Equal(1, HallRule.Grow(new[] { Hall(0.92, 0.8), Hall(1, 1) }, F));
        Assert.Equal(-1, HallRule.Grow(new[] { Hall(1, 1, 4, HallSize.Large) }, F));
        Assert.Equal((0, HallClosing.Inputs), HallRule.Close(new[] { Hall(0.2, 1) }, F));
        Assert.Equal((0, HallClosing.Unsold), HallRule.Close(new[] { Hall(1, 0.1) }, F));
        Assert.Equal((-1, HallClosing.None), HallRule.Close(new[] { Hall(0.2, 0.1, 2) }, F));
        // One better quadrum starts the count again.
        HallState better = Hall(0.2, 1, 2);
        better.Ran(new HallRun { Met = 0.8 });
        better.Ran(new HallRun { Met = 0.2 });
        Assert.Equal(HallClosing.None, HallRule.Close(new[] { better }, F).Why);
    }

    [Fact]
    public void AStateReadsBackFromItsLine()
    {
        HallState hall = Hall(0.625, 0.5, 6, HallSize.Medium);
        Assert.Equal(HallState.Kept, hall.Met.Count);
        HallState back = HallState.Parse(hall.ToLine())!;
        Assert.Equal(hall.ToLine(), back.ToLine());
        Assert.Equal(0.625, back.LastMet!.Value, 6);
        Assert.Null(new HallState { Kind = "x" }.LastMet);
        Assert.Null(HallState.Parse("Tannery|Huge|3|||"));
        Assert.Null(HallState.Parse("nonsense"));
        Assert.Null(HallState.Parse(null));
    }
}
