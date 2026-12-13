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

    [Fact]
    public void ByHerselfSheSeesOnlyHerOwnLook()
    {
        // LR52: a long trip is read only as far as she can see, a short one only as long as it lasts.
        Assert.Equal(SeaVoyageRule.OwnLookHours, SeaVoyageRule.HoursAhead(40, SeaVoyageRule.OwnLookHours));
        Assert.Equal(8, SeaVoyageRule.HoursAhead(7.2, SeaVoyageRule.OwnLookHours));
        Assert.Equal(SeaVoyageRule.HoursStep, SeaVoyageRule.HoursAhead(40, 1));
        Assert.Equal(SeaVoyageRule.MostHoursAhead, SeaVoyageRule.HoursAhead(500, 1000));
    }

    [Fact]
    public void AForecastReadsFurtherOnlyWhereItSeesFurther()
    {
        Assert.Equal(SeaVoyageRule.OwnLookHours, SeaVoyageRule.LookHours(0));
        Assert.Equal(SeaVoyageRule.OwnLookHours, SeaVoyageRule.LookHours(6));
        Assert.Equal(24, SeaVoyageRule.LookHours(24));
        Assert.Equal(SeaVoyageRule.MostHoursAhead, SeaVoyageRule.LookHours(96));
    }

    [Fact]
    public void AForecastHoldsHerOnlyWhereHerOwnEyesWouldHaveSailed()
    {
        Assert.True(SeaVoyageRule.ForecastHeld(inPort: true, roughByOwnLook: false, roughByForecast: true));
        Assert.False(SeaVoyageRule.ForecastHeld(inPort: true, roughByOwnLook: true, roughByForecast: true));
        Assert.False(SeaVoyageRule.ForecastHeld(inPort: true, roughByOwnLook: false, roughByForecast: false));
        Assert.False(SeaVoyageRule.ForecastHeld(inPort: false, roughByOwnLook: false, roughByForecast: true));
    }

    [Fact]
    public void TheRadarWarnsOnlyAnOutwardShipAtSeaWithRoughSeaAhead()
    {
        // LR66: in port she hears the forecast (LR52); homeward she is already making for shelter.
        Assert.True(SeaVoyageRule.RadarWarns(inPort: false, homeward: false, roughSeen: true));
        Assert.False(SeaVoyageRule.RadarWarns(inPort: true, homeward: false, roughSeen: true));
        Assert.False(SeaVoyageRule.RadarWarns(inPort: false, homeward: true, roughSeen: true));
        Assert.False(SeaVoyageRule.RadarWarns(inPort: false, homeward: false, roughSeen: false));
    }

    [Fact]
    public void TheRadarsFiguresAreTheOwnersCards()
    {
        // Card D: half NAVTEX's 400 nautical miles at 30 km a tile; card E: the warning reads as far as her own look, so a warned look agrees.
        Assert.Equal(12, SeaVoyageRule.RadarTiles);
        Assert.InRange(400 * 1.852 / 2 / WorldScaleRule.KilometresPerTile, SeaVoyageRule.RadarTiles - 0.5, SeaVoyageRule.RadarTiles + 0.5);
        Assert.Equal(SeaVoyageRule.OwnLookHours, SeaVoyageRule.WarningAheadHours);
        Assert.InRange(SeaVoyageRule.RadarLookHours, 1, SeaVoyageRule.AtSeaLookHours - 1);
    }
}
