using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class BingoRuleTests
{
    [Fact]
    public void EachCallerKeepsItsFigures()
    {
        // UA7 only gathers them: rounds exactly (the owner's 1.0), the way home 15%, a hold 15% and two tiles.
        Assert.Equal(1.0, BingoRule.Round.Margin);
        Assert.Equal(0, BingoRule.Round.ReserveTiles);
        Assert.Equal(1.15, BingoRule.Return.Margin);
        Assert.Equal(0, BingoRule.Return.ReserveTiles);
        Assert.Equal(1.15, BingoRule.Hold.Margin);
        Assert.Equal(2, BingoRule.Hold.ReserveTiles);
        Assert.Equal(RoundRule.FuelMargin, BingoRule.Round.Margin);
    }

    [Fact]
    public void EnoughIsTheMarginOverEveryLeg()
    {
        Assert.True(BingoRule.Round.Enough(100, 100));
        Assert.False(BingoRule.Round.Enough(99, 100));
        Assert.True(BingoRule.Return.Enough(115.1, 100));
        Assert.False(BingoRule.Return.Enough(114, 100));
        Assert.True(BingoRule.Return.Enough(230.1, 100, legs: 2));
        Assert.False(BingoRule.Return.Enough(229, 100, legs: 2));
        // One that burns nothing always has.
        Assert.True(BingoRule.Hold.Enough(0, 0));
    }

    [Fact]
    public void AHoldAsksForItsReserveTiles()
    {
        Assert.Equal(7, BingoRule.Hold.Tiles(5));
        Assert.Equal(5, BingoRule.Return.Tiles(5));
    }

    [Fact]
    public void BingoTurnsAtTheMarginNotAbove()
    {
        // The hold's look kept station while fuel was strictly above the need; at it, it turns.
        Assert.False(BingoRule.Hold.Bingo(116, 100));
        Assert.True(BingoRule.Hold.Bingo(114.9, 100));
        Assert.True(new BingoRule(1.0, 0).Bingo(100, 100));
        Assert.True(BingoRule.Hold.Bingo(10, 100));
    }

    [Fact]
    public void RoundRuleStillTakesAnotherMargin()
    {
        Assert.False(RoundRule.HasFuelFor(110, 100, 1.15));
        Assert.True(RoundRule.HasFuelFor(115.1, 100, 1.15));
    }
}
