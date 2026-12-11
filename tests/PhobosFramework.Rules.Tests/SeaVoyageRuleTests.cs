using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The sea decides, living region LR42 (docs/development/living-region.md, section H).</summary>
public class SeaVoyageRuleTests
{
    [Fact]
    public void ACalmSeaIsSailed()
    {
        Assert.Equal(SeaChoice.Sail, SeaVoyageRule.Decide(inPort: true, tooRough: false, 0));
        Assert.Equal(SeaChoice.Sail, SeaVoyageRule.Decide(inPort: false, tooRough: false, 0.7));
    }

    [Fact]
    public void ARoughSeaKeepsHerInPort() => Assert.Equal(SeaChoice.Wait, SeaVoyageRule.Decide(inPort: true, tooRough: true, 0));

    [Fact]
    public void CaughtOutSheMakesForTheNearerPort()
    {
        Assert.Equal(SeaChoice.TurnBack, SeaVoyageRule.Decide(inPort: false, tooRough: true, 0.2));
        Assert.Equal(SeaChoice.PressOn, SeaVoyageRule.Decide(inPort: false, tooRough: true, 0.5));
        Assert.Equal(SeaChoice.PressOn, SeaVoyageRule.Decide(inPort: false, tooRough: true, 0.9));
    }

    [Fact]
    public void AShelteredHarbourRaisesTheLimitThereOnly()
    {
        Assert.Equal(4.0 + SeaVoyageRule.ShelteredMetres, SeaVoyageRule.LimitAt(4.0, true));
        Assert.Equal(4.0, SeaVoyageRule.LimitAt(4.0, false));
    }

    [Fact]
    public void ReadingsSpanTheLaneAhead()
    {
        Assert.Equal(new[] { 0, 2, 4, 6, 8, 10 }, SeaVoyageRule.Readings(11, 0));
        Assert.Equal(new[] { 3, 4, 5 }, SeaVoyageRule.Readings(6, 3));
        Assert.Equal(new[] { 5 }, SeaVoyageRule.Readings(6, 5));
        Assert.Empty(SeaVoyageRule.Readings(0, 0));
        Assert.True(SeaVoyageRule.Readings(61, 0).Count <= SeaVoyageRule.MostReadings);
        Assert.Equal(60, SeaVoyageRule.Readings(61, 0)[^1]);
    }

    [Fact]
    public void SheLooksAheadForHerTripWithinBounds()
    {
        Assert.Equal(SeaVoyageRule.HoursStep, SeaVoyageRule.HoursAhead(1));
        Assert.Equal(20, SeaVoyageRule.HoursAhead(19.5));
        Assert.Equal(SeaVoyageRule.MostHoursAhead, SeaVoyageRule.HoursAhead(500));
    }
}
