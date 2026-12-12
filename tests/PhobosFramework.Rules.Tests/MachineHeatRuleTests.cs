using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MachineHeatRuleTests
{
    static readonly MachineHeatFigures Figures = MachineHeatFigures.Computers;

    // The record's worked example (docs/development/computers-kit.md, "Heat for any machine"), as its mock-up runs it: a desktop of
    // 394 W in its parts on the 600 W supply at 85%, with the stock fan (0.12 °C a watt).
    const double DesktopParts = 394;
    const double StockFan = 0.12;

    [Fact]
    public void TheWallDrawsThePartsOverTheSupplysEfficiency()
    {
        Assert.Equal(394 / 0.85, MachineHeatRule.WallWatts(DesktopParts, 0.85), 6);
        Assert.Equal(492.5, MachineHeatRule.WallWatts(DesktopParts, 0.80), 6);
        // No efficiency, or a nonsense one, counts as whole rather than dividing by nothing.
        Assert.Equal(394, MachineHeatRule.WallWatts(DesktopParts, 0), 6);
        Assert.Equal(394, MachineHeatRule.WallWatts(DesktopParts, 1.5), 6);
        Assert.Equal(0, MachineHeatRule.WallWatts(-5, 0.85), 6);
    }

    [Fact]
    public void AllOfTheWallsDrawIsHeatAtARealWattsScale()
    {
        // The vanilla heater gives 21 heat a second; at its own scale that is 175 W, counted as a real heater 2,000 W.
        Assert.Equal(21, MachineHeatRule.HeatPerSecond(175, MachineHeatFigures.HeaterHeatPerWatt), 6);
        Assert.Equal(21, MachineHeatRule.HeatPerSecond(2000, MachineHeatFigures.RealHeatPerWatt), 6);
        // The example desktop's 464 W at the wall warms its room like about a quarter of the heater.
        var desktop = MachineHeatRule.Settle(21, DesktopParts, 0.85, StockFan, false, Figures);
        Assert.Equal(394 / 0.85 * 21 / 2000, desktop.HeatPerSecond, 6);
        Assert.InRange(desktop.HeatPerSecond / 21, 0.23, 0.24);
    }

    [Fact]
    public void TheDesktopRunsFullAtRoomTemperatureAndSlowsInAHotRoom()
    {
        var cool = MachineHeatRule.Settle(21, DesktopParts, 0.85, StockFan, false, Figures);
        Assert.Equal(68.28, cool.PartC, 6);
        Assert.Equal(1, cool.SpeedShare, 9);
        Assert.False(cool.StoppedForHeat);

        var hot = MachineHeatRule.Settle(40, DesktopParts, 0.85, StockFan, false, Figures);
        Assert.Equal(87.28, hot.PartC, 6);
        Assert.Equal(1 - 0.6 * 2.28 / 15, hot.SpeedShare, 9);
        Assert.False(hot.StoppedForHeat);
    }

    [Fact]
    public void AFullRackOnAStockFanNeverStartsAndOnALiquidLoopRuns()
    {
        // Two fast processors, two graphics cards, eight 8 GB memory parts, eight hard disks and a cable card: 843 W.
        const double rack = 2 * 125 + 2 * 250 + 8 * 3 + 8 * 8 + 5;
        Assert.False(MachineHeatRule.CanRun(21, rack, StockFan, Figures));
        Assert.False(MachineHeatRule.CanRun(0, rack, StockFan, Figures));
        Assert.True(MachineHeatRule.CanRun(21, rack, 0.05, Figures));
        Assert.Equal(21 + rack * 0.05, MachineHeatRule.PartTemperature(21, rack, 0.05), 6);
        Assert.True(MachineHeatRule.Settle(21, rack, 0.9, StockFan, false, Figures).StoppedForHeat);
    }

    [Fact]
    public void SpeedFallsInAStraightLineToFourTenthsThenStops()
    {
        Assert.Equal(1, MachineHeatRule.SpeedShare(85, Figures), 9);
        Assert.Equal(0.7, MachineHeatRule.SpeedShare(92.5, Figures), 9);
        Assert.Equal(0.4, MachineHeatRule.SpeedShare(100 - 1e-9, Figures), 6);
        Assert.Equal(0, MachineHeatRule.SpeedShare(100, Figures), 9);
    }

    [Fact]
    public void AStoppedMachineStartsAgainOnlyBelowItsRestartPoint()
    {
        Assert.False(MachineHeatRule.StoppedForHeat(false, 99.9, Figures));
        Assert.True(MachineHeatRule.StoppedForHeat(false, 100, Figures));
        Assert.True(MachineHeatRule.StoppedForHeat(true, 95, Figures));
        Assert.True(MachineHeatRule.StoppedForHeat(true, 90, Figures));
        Assert.False(MachineHeatRule.StoppedForHeat(true, 89.9, Figures));
        // A stopped machine settled in a room still too warm stays stopped, at no speed.
        var still = MachineHeatRule.Settle(50, DesktopParts, 0.85, StockFan, true, Figures);
        Assert.True(still.StoppedForHeat);
        Assert.Equal(0, still.SpeedShare, 9);
    }

    [Fact]
    public void WithSlowingOffAMachineWarmsItsRoomAndNeverSlowsOrStops()
    {
        var off = MachineHeatRule.Settle(50, DesktopParts, 0.85, StockFan, true, Figures, slowsWhenHot: false);
        Assert.False(off.StoppedForHeat);
        Assert.Equal(1, off.SpeedShare, 9);
        Assert.Equal(394 / 0.85 * 21 / 2000, off.HeatPerSecond, 6);
        Assert.True(MachineHeatRule.CanRun(50, 2000, StockFan, Figures, slowsWhenHot: false));
    }

    [Fact]
    public void TheWarmestRoomItCanRunInIsWhatWouldFixIt()
    {
        Assert.Equal(100 - 394 * 0.12, MachineHeatRule.WarmestRoomC(DesktopParts, StockFan, Figures), 6);
        Assert.Equal(double.PositiveInfinity, MachineHeatRule.WarmestRoomC(0, StockFan, Figures));
    }

    [Fact]
    public void ItIsSettledAgainOnlyForADegreeOrAChangedDraw()
    {
        Assert.True(MachineHeatRule.NeedsSettling(double.NaN, 21, 0, 394));
        Assert.False(MachineHeatRule.NeedsSettling(21, 21.9, 394, 394));
        Assert.True(MachineHeatRule.NeedsSettling(21, 22, 394, 394));
        Assert.True(MachineHeatRule.NeedsSettling(21, 21, 394, 131));
    }
}
