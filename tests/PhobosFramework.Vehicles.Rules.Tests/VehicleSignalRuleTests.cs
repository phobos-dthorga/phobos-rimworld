using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class VehicleSignalRuleTests
{
    [Theory]
    [InlineData(0, 1, 0)]       // due north
    [InlineData(1, 0, 90)]      // due east
    [InlineData(0, -1, 180)]
    [InlineData(-1, 0, -90)]    // due west
    public void BearingIsClockwiseFromNorth(double dx, double dz, double expected) =>
        Assert.Equal(expected, VehicleSignalRule.Bearing(dx, dz), 6);

    [Fact]
    public void NoBearingToItself() => Assert.True(double.IsNaN(VehicleSignalRule.Bearing(0, 0)));

    [Theory]
    [InlineData(350, 10, 20)]
    [InlineData(10, 350, -20)]
    [InlineData(0, 180, 180)]
    [InlineData(90, 0, -90)]
    public void TurnIsSignedAndShortest(double from, double to, double expected) =>
        Assert.Equal(expected, VehicleSignalRule.Turn(from, to), 6);

    [Theory]
    [InlineData(0, 60, 0, 1)]       // a turn of 60 degrees to the right lights the right
    [InlineData(0, -50, 0, -1)]     // and to the left, the left
    [InlineData(0, 30, 0, 0)]       // a bend of 30 lights nothing
    [InlineData(0, 30, 1, 1)]       // but keeps a lit one lit while still turning that way
    [InlineData(0, 10, 1, 0)]       // and puts it out once nearly straight
    [InlineData(0, -30, 1, 0)]      // a lit right never carries over to a left bend
    public void IndicatorLightsOnATurnAndCancelsAfter(double heading, double ahead, int was, int expected) =>
        Assert.Equal(expected, VehicleSignalRule.IndicatorSide(heading, ahead, was, 45, 15));

    [Fact]
    public void NoWayAheadPutsTheIndicatorOut() => Assert.Equal(0, VehicleSignalRule.IndicatorSide(0, double.NaN, 1, 45, 15));

    [Theory]
    [InlineData(true, false, false, false, false, false, true)]    // a fault that stops it
    [InlineData(false, true, false, false, false, false, true)]    // a dry tank
    [InlineData(false, false, true, true, false, false, true)]     // will not start, with someone trying
    [InlineData(false, false, true, false, false, false, false)]   // will not start, parked and empty: not on its way anywhere
    [InlineData(true, false, false, false, true, false, false)]    // under a roof: a workshop
    [InlineData(true, false, false, false, false, true, false)]    // a trailer
    [InlineData(false, false, false, true, false, false, false)]   // nothing wrong
    public void BrokenDown(bool cannotMove, bool dry, bool wontStart, bool crewed, bool roofed, bool trailer, bool expected) =>
        Assert.Equal(expected, VehicleSignalRule.BrokenDown(cannotMove, dry, wontStart, crewed, roofed, trailer));

    [Theory]
    [InlineData(true, 0, 1)]
    [InlineData(true, 75, 0.5)]
    [InlineData(true, 150, 0)]
    [InlineData(true, 200, 0)]
    [InlineData(false, 10, 0)]      // cruising low: no pool
    public void LandingPoolFadesWithHeight(bool nearGround, double metres, double expected) =>
        Assert.Equal(expected, VehicleSignalRule.LandingPool(nearGround, metres, 150), 6);

    [Theory]
    [InlineData(true, false, false, 0, 0)]
    [InlineData(true, true, false, 0, 100)]
    [InlineData(true, false, true, 0, 400)]
    [InlineData(true, true, true, 1.5, 700)]    // burning outweighs failed, thicker with a bigger fire
    [InlineData(false, true, true, 1, 0)]       // on the ground the fault's own signs show
    public void EngineSmoke(bool airborne, bool failed, bool burning, double size, double expected) =>
        Assert.Equal(expected, VehicleSignalRule.EngineSmoke(airborne, failed, burning, size, 100, 400, 200), 6);

    [Theory]
    [InlineData(0.6, true, 20, 0)]       // too dry
    [InlineData(0.7, true, 20, 0)]       // just at the line
    [InlineData(0.85, true, 20, 0.5)]
    [InlineData(1.0, true, 20, 1)]
    [InlineData(1.0, false, 20, 0)]      // cruising
    [InlineData(1.0, true, 80, 0)]       // too high
    public void VorticesNeedDampAirLowAndSlow(double humidity, bool nearGround, double metres, double expected) =>
        Assert.Equal(expected, VehicleSignalRule.Vortices(humidity, 0.7, nearGround, metres, 60), 6);

    [Theory]
    [InlineData(0, 2, 0, 2)]
    [InlineData(1, 2, 1, 2)]
    [InlineData(2, 2, 0, 0)]
    [InlineData(2, 0, 0, 0)]
    public void NewlyLitEngines(int before, int now, int from, int to) =>
        Assert.Equal((from, to), VehicleSignalRule.NewlyLit(before, now));
}
