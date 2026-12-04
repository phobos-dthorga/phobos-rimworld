using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class StoresRuleTests
{
    [Fact]
    public void FoodIsCountedInDaysForEverybody()
    {
        Assert.Equal(10, StoresRule.DaysOfFood(80, 5), 6);
        Assert.True(double.IsPositiveInfinity(StoresRule.DaysOfFood(80, 0)));
    }

    [Fact]
    public void OnlyWhatGoesDownIsGoing()
    {
        Assert.Equal(0, StoresRule.GoingADay(300, 200, 7));
        Assert.Equal(0, StoresRule.GoingADay(300, null, 7));
        Assert.Equal(10, StoresRule.GoingADay(130, 200, 7), 6);
    }

    [Fact]
    public void LowByItsFloorOrByItsRate()
    {
        Assert.True(StoresRule.Low(90, 100, 0));
        Assert.False(StoresRule.Low(110, 100, 0));
        // 110 at 20 a day last five days and a half.
        Assert.True(StoresRule.Low(110, 100, 20));
        Assert.False(StoresRule.Low(1000, 100, 20));
    }

    [Theory]
    [InlineData(50, 100, 0, 200)]
    [InlineData(130, 100, 20, 200)]
    [InlineData(0, 5, 0, 10)]
    [InlineData(4000, 100, 20, 0)]
    public void ItAsksForARoundFigure(int have, int floor, double going, int ask) => Assert.Equal(ask, StoresRule.Ask(have, floor, going));

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 5)]
    [InlineData(170, 200)]
    [InlineData(501, 1000)]
    public void RoundsUp(int amount, int round) => Assert.Equal(round, StoresRule.RoundUp(amount));
}
