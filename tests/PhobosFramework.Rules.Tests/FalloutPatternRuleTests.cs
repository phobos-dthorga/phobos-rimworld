using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class FalloutPatternRuleTests
{
    // Drifting east (90 degrees clockwise from north) from (100, 100), with no patches unless a test asks for them.
    static FalloutShape East(double patchiness = 0, double everywhere = 0.03, double groundZero = 25) =>
        new(100, 100, 90, groundZero, 100, 12, 0.3, patchiness, 14, everywhere, 7);

    [Fact]
    public void GroundZeroTakesTheWholeRate() => Assert.Equal(1, FalloutPatternRule.Share(East(), 100, 100), 6);

    [Fact]
    public void DownwindIsHotterThanUpwind()
    {
        FalloutShape shape = East();
        double downwind = FalloutPatternRule.Share(shape, 160, 100);
        double upwind = FalloutPatternRule.Share(shape, 40, 100);
        Assert.True(downwind > 0.4, "60 cells down the axis keeps about half: " + downwind);
        Assert.Equal(0.03, upwind, 6);
    }

    [Fact]
    public void ThePlumeFallsAwayAlongAndAcrossItsAxis()
    {
        FalloutShape shape = East(groundZero: 0);
        Assert.True(FalloutPatternRule.Share(shape, 150, 100) > FalloutPatternRule.Share(shape, 200, 100));
        Assert.True(FalloutPatternRule.Share(shape, 150, 100) > FalloutPatternRule.Share(shape, 150, 120));
        // One plume length down the axis, about a third (1/e).
        Assert.Equal(System.Math.Exp(-1), FalloutPatternRule.Share(shape, 200, 100), 6);
    }

    [Fact]
    public void ThePlumeWidensDownwind()
    {
        FalloutShape shape = East(groundZero: 0, everywhere: 0);
        // At the same distance off the axis, the share relative to the axis is greater further downwind.
        double near = FalloutPatternRule.Share(shape, 120, 115) / FalloutPatternRule.Share(shape, 120, 100);
        double far = FalloutPatternRule.Share(shape, 220, 115) / FalloutPatternRule.Share(shape, 220, 100);
        Assert.True(far > near);
    }

    [Fact]
    public void TheHeadingIsClockwiseFromNorth()
    {
        var north = new FalloutShape(100, 100, 0, 0, 100, 12, 0.3, 0, 14, 0, 1);
        Assert.True(FalloutPatternRule.Share(north, 100, 150) > 0.5, "north is +z");
        Assert.Equal(0, FalloutPatternRule.Share(north, 100, 50), 6);
    }

    [Fact]
    public void PatchesStayWithinTheirBoundsAndRepeatForTheSameSeed()
    {
        FalloutShape shape = East(patchiness: 0.4);
        double most = FalloutPatternRule.Most(shape);
        for (int x = 0; x < 250; x += 7)
        {
            for (int z = 0; z < 250; z += 7)
            {
                double share = FalloutPatternRule.Share(shape, x, z);
                Assert.InRange(share, 0, most);
                Assert.Equal(share, FalloutPatternRule.Share(shape, x, z));
            }
        }
    }

    [Fact]
    public void PatchesMakeSomeGroundHotterAndSomeCooler()
    {
        FalloutShape plain = East(), patchy = East(patchiness: 0.4);
        bool hotter = false, cooler = false;
        for (int x = 110; x < 240; x += 3)
        {
            double ratio = FalloutPatternRule.Share(patchy, x, 100) / FalloutPatternRule.Share(plain, x, 100);
            hotter |= ratio > 1.1;
            cooler |= ratio < 0.9;
        }
        Assert.True(hotter && cooler);
    }

    [Fact]
    public void NoiseStaysBetweenMinusOneAndOne()
    {
        for (double x = -20; x < 20; x += 0.37)
        {
            Assert.InRange(FalloutPatternRule.Noise(x, x * 0.7, 42), -1, 1);
        }
    }

    [Fact]
    public void DriftingInHasNoGroundZero()
    {
        // Entering at the west edge, heading east: the edge holds the plume's head, nothing upwind of it.
        var drift = new FalloutShape(0, 125, 90, 0, 100, 24, 0.3, 0, 14, 0.03, 3);
        Assert.Equal(1, FalloutPatternRule.Share(drift, 0, 125), 6);
        Assert.True(FalloutPatternRule.Share(drift, 125, 125) < 0.5);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(44, 1)]
    [InlineData(90, 2)]
    [InlineData(180, 4)]
    [InlineData(270, 6)]
    [InlineData(338, 0)]
    [InlineData(-45, 7)]
    public void CompassPointsAreEighthsClockwiseFromNorth(double heading, int point) =>
        Assert.Equal(point, FalloutPatternRule.CompassPoint(heading));
}

public class FalloutLifetimeTests
{
    [Fact]
    public void AFallLiesUntilItsRateIsNegligible()
    {
        double hours = FalloutRule.HoursUntil(FalloutRule.NegligibleGraysPerHour, 1.5);
        Assert.Equal(FalloutRule.NegligibleGraysPerHour, FalloutRule.RateAt(hours, 1.5), 9);
        // The strike's 1.5 Gy an hour at the first hour lies for years of game time, not the 10 to 30 days it had.
        Assert.True(hours / 24 > 300);
    }

    [Fact]
    public void AWeakFallLiesLessLong() =>
        Assert.True(FalloutRule.HoursUntil(FalloutRule.NegligibleGraysPerHour, 0.3) < FalloutRule.HoursUntil(FalloutRule.NegligibleGraysPerHour, 1.5));

    [Fact]
    public void AFallAlreadyNegligibleEndsAfterItsFirstHour() => Assert.Equal(1, FalloutRule.HoursUntil(FalloutRule.NegligibleGraysPerHour, 1e-6));
}
