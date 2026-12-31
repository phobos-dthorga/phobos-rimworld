using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>The gas works beside a pit, and who gets its power first (D'thorga Industry 0.17.0; HM382 and HM383 in docs/development/world/open-cut.md).</summary>
public class PitGasRuleTests
{
    // As it ships: 800 kg a day, 0.45 kg of gas from a kilogram, or 0.5 of char with 0.1 of gas.
    static GasRun Gas(double fed = 5000, double hours = 1, double share = 1, double room = 120) => PitGasRule.Run(fed, 800, hours, share, 0, 0.45, 0, room);
    static GasRun Char(double fed = 5000, double hours = 1, double share = 1, double charRoom = 20000, double gasRoom = 120) => PitGasRule.Run(fed, 800, hours, share, 0.5, 0.1, charRoom, gasRoom);

    [Fact]
    public void ADayOfGasIsThreeHundredAndSixtyKilograms()
    {
        double gas = 0;
        for (int hour = 0; hour < 24; hour++) gas += Gas().Gas;
        Assert.Equal(360, gas, 6);
    }

    [Fact]
    public void RunForGasItWaitsForRoomAndWastesNone()
    {
        GasRun run = Gas(room: 4.5);
        Assert.Equal((10.0, 4.5, 0.0, 0.0), (System.Math.Round(run.Used, 6), System.Math.Round(run.Gas, 6), run.Char, System.Math.Round(run.Burnt, 6)));
        Assert.Equal(0, Gas(room: 0).Used);
    }

    [Fact]
    public void RunForCharItGoesOnWithNoRoomForTheGasAndBurnsThat()
    {
        GasRun run = Char(gasRoom: 0);
        Assert.Equal(0, run.Gas);
        Assert.True(run.Used > 0 && run.Burnt > 0);
        Assert.Equal(run.Used * 0.5, run.Char, 9);
        Assert.Equal(2, Char(charRoom: 1).Used, 6);
    }

    [Fact]
    public void LittlePowerMakesLittleAndNoneMakesNothing()
    {
        Assert.Equal(Gas().Used / 2, Gas(share: 0.5).Used, 9);
        Assert.Equal(0, Gas(share: 0).Used);
        Assert.Equal(3, Gas(fed: 3).Used, 9);
    }

    [Theory]
    [InlineData(24000, 4000, 4000, 0, 20000)]
    [InlineData(1000, 4000, 1000, 3000, 0)]
    [InlineData(0, 4000, 0, 4000, 0)]
    [InlineData(24000, 0, 0, 0, 24000)]
    public void ThePitsOwnWorksComeBeforeTheLines(double station, double wanted, double own, double from, double left) =>
        Assert.Equal(new PitCurrent(own, from, left), PitGasRule.Current(station, wanted));
}
