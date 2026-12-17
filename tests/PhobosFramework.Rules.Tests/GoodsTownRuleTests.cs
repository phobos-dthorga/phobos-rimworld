using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What a town makes and needs by family (world industry IN11 to IN14), and only change from its usual counting (IN13).</summary>
public class GoodsTownRuleTests
{
    const int Village = 0, Town = 1, City = 3, Medieval = 3, Industrial = 4;

    static List<GoodsFamilyFigures> Families() => new()
    {
        new() { Key = "Crops", MakeShare = 0.5, NeedShare = 0.5, LeastPlace = Village },
        new() { Key = "Clothing", MakeShare = 0.3, NeedShare = 0.3, LeastPlace = Town },
        new() { Key = "Components", MakeShare = 0.2, NeedShare = 0.2, LeastPlace = City, LeastTech = Industrial },
    };

    static readonly GoodsTownFigures Figures = new();

    [Fact]
    public void ATownsMakesDivideItsPresentOutputExactly()
    {
        // Watch only: the families divide what the economy already says a town makes. No silver is added.
        double[] made = GoodsTownRule.Makes(1000, City, Industrial, Families(), Figures);
        Assert.Equal(1000, made.Sum(), 6);
        Assert.Equal(new[] { 500.0, 300.0, 200.0 }, made.Select(v => System.Math.Round(v, 6)));
        Assert.Equal(1000, GoodsTownRule.Makes(1000, Village, Medieval, Families(), Figures).Sum(), 6);
    }

    [Fact]
    public void BiggerPlacesMakeRarerGoods()
    {
        double[] village = GoodsTownRule.Makes(1000, Village, Industrial, Families(), Figures);
        double[] city = GoodsTownRule.Makes(1000, City, Industrial, Families(), Figures);
        Assert.True(village[2] / village.Sum() < city[2] / city.Sum());
        Assert.True(village[0] / village.Sum() > city[0] / city.Sum());
        Assert.Equal(1.0, GoodsTownRule.PlaceFactor(City, Town, Figures), 6);
        Assert.Equal(0.25 * 0.25 * 0.25, GoodsTownRule.PlaceFactor(Village, City, Figures), 6);
    }

    [Fact]
    public void ATownBelowAFamilysTechMakesNoneOfItAndWantsLess()
    {
        double[] made = GoodsTownRule.Makes(1000, City, Medieval, Families(), Figures);
        Assert.Equal(0.0, made[2], 6);
        double[] needs = GoodsTownRule.Needs(100, Medieval, Families(), Figures);
        Assert.Equal(100 * 10.0 * 0.2 * Figures.TechShortNeed, needs[2], 6);
        Assert.Equal(100 * 10.0 * 0.5, needs[0], 6);
    }

    [Fact]
    public void GroundShiftsTheShareButNotTheTotal()
    {
        double[] plain = GoodsTownRule.Makes(1000, City, Industrial, Families(), Figures);
        double[] rich = GoodsTownRule.Makes(1000, City, Industrial, Families(), Figures, ground: new[] { 2.0, 1.0, 1.0 });
        Assert.Equal(1000, rich.Sum(), 6);
        Assert.True(rich[0] > plain[0]);
        // Ground that rules out everything still leaves the town its output, by the ordinary shares.
        Assert.Equal(1000, GoodsTownRule.Makes(1000, City, Industrial, Families(), Figures, ground: new[] { 0.0, 0.0, 0.0 }).Sum(), 6);
    }

    [Fact]
    public void HallsAddOnlyTheirWorkAndNeverMoreThanTheCap()
    {
        double[] small = GoodsTownRule.Makes(1000, City, Industrial, Families(), Figures, hallWork: new[] { 0.0, 100.0, 0.0 });
        Assert.Equal(1100, small.Sum(), 6);
        double[] big = GoodsTownRule.Makes(1000, City, Industrial, Families(), Figures, hallWork: new[] { 0.0, 600.0, 400.0 });
        Assert.Equal(1000 * (1 + Figures.HallCap), big.Sum(), 6);
    }

    [Fact]
    public void AHallsInputsComeFromItsFamilysRowOfTheTable()
    {
        var row = new GoodsInputRow { Family = "Clothing", WorkShare = 0.2, Shares = { ["Crops"] = 0.75, [GoodsInputRule.Unsorted] = 0.25 } };
        double[] inputs = GoodsTownRule.HallInputs(100, row, Families());
        // Work of 100 at a fifth of the worth: a product of 500, of which 400 is inputs; three quarters of that are crops.
        Assert.Equal(new[] { 300.0, 0.0, 0.0 }, inputs.Select(v => System.Math.Round(v, 6)));
        Assert.Equal(new double[3], GoodsTownRule.HallInputs(100, null, Families()));
        double[] needs = GoodsTownRule.Needs(0, Industrial, Families(), Figures, inputs);
        Assert.Equal(300.0, needs[0], 6);
    }

    [Fact]
    public void TheShareMetIsHeldBetweenNothingAndAll()
    {
        double[] met = GoodsTownRule.Met(new[] { 50.0, 300.0, 0.0 }, new[] { 100.0, 100.0, 0.0 });
        Assert.Equal(new[] { 0.5, 1.0, 1.0 }, met);
    }

    [Fact]
    public void OnlyChangeFromTheUsualCountsAndTheFirstQuadrumSetsIt()
    {
        var usual = new GoodsUsual();
        var families = Families();
        // The day the mod is added: a town short of components is short as usual, and nothing counts.
        Assert.Equal(new double[3], usual.Turn(families, new[] { 1.0, 0.8, 0.3 }, Figures));
        double[] change = usual.Turn(families, new[] { 1.0, 0.6, 0.3 }, Figures);
        Assert.Equal(new[] { 0.0, -0.2, 0.0 }, change.Select(v => System.Math.Round(v, 6)));
        Assert.Equal(0.8 - 0.2 * Figures.UsualLearn, usual.Values["Clothing"], 6);
    }

    [Fact]
    public void AFamilyNewToTheListStartsFromItsFirstQuadrumAndTheUsualLoadsBack()
    {
        var usual = GoodsUsual.FromLists(new[] { "Crops", "Gone" }, new[] { 0.9, 0.5 });
        double[] change = usual.Turn(Families(), new[] { 0.7, 0.4, 0.4 }, Figures);
        Assert.Equal(-0.2, change[0], 6);
        Assert.Equal(0.0, change[1], 6);
        Assert.Equal(0.4, usual.Values["Clothing"], 6);
        // Lists of different lengths keep what pairs.
        Assert.Single(GoodsUsual.FromLists(new[] { "Crops", "Clothing" }, new[] { 0.5 }).Values);
    }
}
