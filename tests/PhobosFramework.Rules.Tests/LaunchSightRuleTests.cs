using System;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class LaunchSightRuleTests
{
    const double Km = 1500;
    static readonly double Minutes = BallisticRule.FlightMinutes(Km);

    /// <summary>A radar <paramref name="at"/> of the way along the ground track and <paramref name="off"/> tiles to one side of it.</summary>
    static double? Seen(double radarTiles, double at, double off, bool cruise = false, double km = Km)
    {
        double tiles = km / WorldScaleRule.KilometresPerTile;
        return LaunchSightRule.FirstSeen(radarTiles, km, Minutes, cruise, share => Math.Sqrt(Math.Pow((share - at) * tiles, 2) + off * off),
            share => cruise ? 0.05 : BallisticRule.HeightKm(km, share));
    }

    [Fact]
    public void ARadarNearTheLaunchSeesItClimb()
    {
        double? seen = Seen(10, 0, 5);
        Assert.NotNull(seen);
        Assert.InRange(seen!.Value, 0.0001, 0.2);
    }

    [Fact]
    public void WhileItBurnsItIsSeenFurtherThanItsWarhead()
    {
        // Five tiles off the track: the burning missile is in reach of a ten-tile radar, its warhead is not.
        Assert.NotNull(Seen(10, 0.05, 5));
        Assert.Null(Seen(10, 0.6, 5));
        Assert.NotNull(Seen(10, 0.6, 2));
    }

    [Fact]
    public void ADefendedTargetSeesTheWarheadComeDown() => Assert.NotNull(Seen(9, 1, 0));

    [Fact]
    public void FarFromItsPathNobodySeesIt()
    {
        Assert.Null(Seen(10, 0.5, 20));
        Assert.Null(Seen(0, 0, 0));
    }

    [Fact]
    public void ACruiseMissileGivesItsLaunchAwayOnlyNearby()
    {
        Assert.NotNull(Seen(10, 0, 0.5, cruise: true));
        Assert.Null(Seen(10, 0.5, 0, cruise: true));
        Assert.Null(Seen(10, 1, 0, cruise: true));
    }

    [Theory]
    [InlineData(true, true, LaidTo.Seen)]
    [InlineData(true, false, LaidTo.Seen)]
    [InlineData(false, true, LaidTo.Suspicion)]
    [InlineData(false, false, LaidTo.Nobody)]
    public void ItIsLaidByWhatWasSeenThenByWhatIsKnown(bool saw, bool knows, LaidTo laid) => Assert.Equal(laid, LaunchSightRule.Laid(saw, knows));
}
