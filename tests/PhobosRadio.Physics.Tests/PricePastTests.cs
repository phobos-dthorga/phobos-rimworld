using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A town's earlier lists of prices (Radio 0.216.0; docs/development/history-views.md, HV5).</summary>
public class PricePastTests
{
    [Fact]
    public void EachListAddsAPointToWhatIsOnIt()
    {
        var past = new PricePast();
        past.Add(100, 900, new[] { ("Steel", 1.9, 400), ("Cloth", 1.5, 20) });
        past.Add(500, 340, new[] { ("Steel", 2.0, 75) });
        Assert.Equal(2, past.Lists.Count);
        Assert.Equal(new[] { 900.0, 340.0 }, past.Lists.Select(static list => list.Price));
        Assert.Equal(new PriceAt(500, 2.0, 75), past.Of("Steel")[1]);
        Assert.Single(past.Of("Cloth"));
        Assert.Empty(past.Of("Jade"));
        Assert.Equal(2, past.Things);
    }

    [Fact]
    public void AListThatHadNoneOfItSaysNought()
    {
        var past = new PricePast();
        past.Add(100, 900, new[] { ("Cloth", 1.5, 20) });
        past.Add(500, 340, new[] { ("Steel", 2.0, 75) });
        Assert.Equal(new[] { 20, 0 }, past.OnEach("Cloth").Select(static at => at.Count));
        Assert.True(double.IsNaN(past.OnEach("Cloth")[1].Price));
    }

    [Fact]
    public void AListWrittenAgainTheSameDayTakesThePlaceOfTheLast()
    {
        var past = new PricePast();
        past.Add(100, 900, new[] { ("Steel", 1.9, 400), ("Cloth", 1.5, 20) });
        past.Add(105, 800, new[] { ("Steel", 1.9, 300) });
        Assert.Single(past.Lists);
        Assert.Equal(300, past.Of("Steel").Single().Count);
        Assert.Empty(past.Of("Cloth"));
        past.Add(50, 1, new[] { ("Steel", 9.0, 1) });
        Assert.Equal(300, past.Of("Steel").Single().Count);
    }

    [Fact]
    public void OnlyTheLastTwelveListsAreKept()
    {
        var past = new PricePast();
        for (int i = 0; i < 20; i++) past.Add(i * 100, i, i == 0 ? new[] { ("Old", 1.0, 1) } : new[] { ("Steel", 2.0, i) });
        Assert.Equal(PricePast.MostLists, past.Lists.Count);
        Assert.Equal(800, past.Lists[0].Hour);
        Assert.Empty(past.Of("Old"));
    }

    [Fact]
    public void WhatWasLongestOnNoListGoesFirst()
    {
        var past = new PricePast();
        past.Add(0, 1, new[] { ("Old", 1.0, 1) });
        past.Add(100, 1, Enumerable.Range(0, PricePast.MostThings).Select(static i => ("Thing" + i, 1.0, 1)));
        Assert.Equal(PricePast.MostThings, past.Things);
        Assert.Empty(past.Of("Old"));
        Assert.Equal(2, past.Lists.Count);
    }

    [Theory]
    [InlineData(1.0, 1.0, PriceTurn.Same)]
    [InlineData(1.0, 1.02, PriceTurn.Same)]
    [InlineData(1.0, 1.10, PriceTurn.Dearer)]
    [InlineData(1.0, 0.90, PriceTurn.Cheaper)]
    public void APriceTurnsWhenItIsWellOffItsMean(double before, double now, PriceTurn turn)
    {
        var past = new PricePast();
        past.Add(0, 1, new[] { ("Steel", before, 1) });
        Assert.Equal(PriceTurn.Same, past.Turn("Steel"));
        past.Add(100, 1, new[] { ("Steel", now, 1) });
        Assert.Equal(turn, past.Turn("Steel"));
    }

    [Fact]
    public void ItComesBackFromTheSaveAsItWas()
    {
        var past = new PricePast();
        past.Add(100, 900, new[] { ("Steel", 1.9, 400), ("Cloth", 1.5, 20) });
        past.Add(500, 340, new[] { ("Steel", 2000.25, 75) });
        PricePast back = PricePast.Read(past.Write());
        Assert.Equal(past.Write(), back.Write());
        Assert.Equal(past.Of("Steel"), back.Of("Steel"));
        Assert.Equal(past.Lists, back.Lists);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Steel")]
    [InlineData("Steel x:1:2,,: 5:5:5")]
    public void WhatIsSpoiledIsLeftOut(string? text) => Assert.Empty(PricePast.Read(text).Of("Steel"));
}
