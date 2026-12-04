using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class AirDefenceRuleTests
{
    [Fact]
    public void AnEnvelopeHasAFloorAndACeilingOfRangeAndHeight()
    {
        Assert.True(AirDefenceRule.InEnvelope(3000, 500, 500, 7000, 0, 3000));
        Assert.False(AirDefenceRule.InEnvelope(300, 100, 500, 7000, 0, 3000));   // too close to arm
        Assert.False(AirDefenceRule.InEnvelope(8000, 500, 500, 7000, 0, 3000));  // too far
        Assert.False(AirDefenceRule.InEnvelope(5000, 4000, 500, 7000, 0, 3000)); // too high
    }

    [Fact]
    public void TheWindowIsTheWayInBetweenTheFarAndNearEdges()
    {
        // At 0 m height: from 50 km in, a 2-40 km envelope covers 38 km of the way.
        Assert.Equal(38000, AirDefenceRule.WindowMetres(50000, 0, 2000, 40000, 0, 13000), 0);
        // First seen only 10 km out: 8 km of it.
        Assert.Equal(8000, AirDefenceRule.WindowMetres(10000, 0, 2000, 40000, 0, 13000), 0);
        // Above its ceiling: none.
        Assert.Equal(0, AirDefenceRule.WindowMetres(50000, 20000, 2000, 40000, 0, 13000));
    }

    [Fact]
    public void ShotsAreLimitedByChannelsTimeAndMissiles()
    {
        Assert.Equal(3, AirDefenceRule.ShotsInWindow(1000, 500, 1, 10));  // one channel, shoot-look-shoot twice more
        Assert.Equal(6, AirDefenceRule.ShotsInWindow(1000, 500, 2, 10));
        Assert.Equal(4, AirDefenceRule.ShotsInWindow(1000, 500, 2, 4));   // out of missiles
        Assert.Equal(0, AirDefenceRule.ShotsInWindow(0, 500, 2, 4));
    }

    [Fact]
    public void AHitIsNeverCertainNorHopeless()
    {
        Assert.Equal(0.98, AirDefenceRule.HitChance(0.9, 1, 1, 0.2), 6);
        Assert.Equal(0.02, AirDefenceRule.HitChance(0.5, 0, 1, 0), 6);
        Assert.Equal(0.35, AirDefenceRule.HitChance(0.7, 0.5, 1, 0), 6);
    }

    [Fact]
    public void HitsThinARaidButNeverBelowNothing()
    {
        Assert.Equal(820, AirDefenceRule.PointsAfterHits(1000, 2, 1, 90), 6);
        Assert.Equal(0, AirDefenceRule.PointsAfterHits(100, 5, 1, 90), 6);
    }

    /// <summary>Radio 0.192.0 (RU31): the rails are filled first, then the rack, two missiles to a place.</summary>
    [Theory]
    [InlineData(3, 4, 3, 0)]
    [InlineData(5, 4, 4, 1)]
    [InlineData(6, 4, 4, 1)]
    [InlineData(8, 4, 4, 2)]
    public void TheRackFillsAfterTheRails(int held, int rails, int onRails, int places)
    {
        Assert.Equal(onRails, AirDefenceRule.OnRails(held, rails));
        Assert.Equal(places, AirDefenceRule.FilledRackPlaces(held, rails, 2, 2));
    }
}
