using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class BoatReserveRuleTests
{
    [Fact]
    public void PropulsionGoesByTheCubeOfSpeed()
    {
        Assert.Equal(10000.0, BoatReserveRule.PropulsionWatts(10000, 1), 6);
        Assert.Equal(1250.0, BoatReserveRule.PropulsionWatts(10000, 0.5), 6);
        Assert.Equal(10.0, BoatReserveRule.PropulsionWatts(10000, 0.1), 6);
    }

    [Fact]
    public void SlowerBuysAMuchLongerSilence()
    {
        // 10,000 Wd of charge, a 1,000 W hotel load, 10,000 W at her best: at best 21.8 hours, at creep 238.
        double fast = BoatReserveRule.HoursLeft(10000, 1000, BoatReserveRule.PropulsionWatts(10000, 1), 0);
        double creep = BoatReserveRule.HoursLeft(10000, 1000, BoatReserveRule.PropulsionWatts(10000, 0.1), 0);
        Assert.Equal(10000 * 24 / 11000.0, fast, 6);
        Assert.True(creep > fast * 10);
    }

    [Fact]
    public void ABurningPlantRunsOnlySurfacedOrSnorkelling()
    {
        Assert.True(BoatReserveRule.PlantRuns(plantNeedsAir: false, surfaced: false, mastsAllowed: false, snorkelUp: false));
        Assert.True(BoatReserveRule.PlantRuns(true, surfaced: true, mastsAllowed: true, snorkelUp: false));
        Assert.True(BoatReserveRule.PlantRuns(true, surfaced: false, mastsAllowed: true, snorkelUp: true));
        Assert.False(BoatReserveRule.PlantRuns(true, surfaced: false, mastsAllowed: false, snorkelUp: true));
    }

    [Fact]
    public void ComfortsGoFirstAndTheAirPlantNeverWhileAnyoneBreathes()
    {
        int depth = BoatReserveRule.Depth(0.3, charging: false, previousDepth: 0);
        Assert.Equal(LoadOut.ShedForCharge, BoatReserveRule.Out(new BoatLoad(BoatReserveRule.ComfortRank), depth, quiet: false));
        Assert.Equal(LoadOut.On, BoatReserveRule.Out(new BoatLoad(BoatReserveRule.SpeedRank), depth, quiet: false));
        int flat = BoatReserveRule.Depth(0.05, charging: false, previousDepth: depth);
        Assert.Equal(LoadOut.On, BoatReserveRule.Out(new BoatLoad(BoatReserveRule.ComfortRank, KeptWhileUsed: true, InUse: true), flat, quiet: false));
        Assert.Equal(LoadOut.ShedForCharge, BoatReserveRule.Out(new BoatLoad(BoatReserveRule.ComfortRank, KeptWhileUsed: true, InUse: false), flat, quiet: false));
    }

    [Fact]
    public void RigForQuietShedsByNoiseAndHoldsCreep()
    {
        Assert.Equal(LoadOut.RiggedForQuiet, BoatReserveRule.Out(new BoatLoad(0, QuietRank: 1), 0, quiet: true));
        Assert.Equal(LoadOut.On, BoatReserveRule.Out(new BoatLoad(0, QuietRank: 0), 0, quiet: true));
        Assert.Equal(0.1, BoatReserveRule.SpeedCap(0, quiet: true, creepShare: 0.1), 6);
        Assert.Equal(1.0, BoatReserveRule.SpeedCap(0, quiet: false, creepShare: 0.1), 6);
        Assert.Equal(0.1, BoatReserveRule.SpeedCap(BoatReserveRule.Ranks, quiet: false, creepShare: 0.1), 6);
    }

    [Fact]
    public void AtTheFloorSheRisesUnlessToldToStayDown()
    {
        Assert.True(BoatReserveRule.MustRiseToCharge(0.05, charging: false, stayDown: false));
        Assert.False(BoatReserveRule.MustRiseToCharge(0.05, charging: false, stayDown: true));
        Assert.False(BoatReserveRule.MustRiseToCharge(0.05, charging: true, stayDown: false));
        Assert.Equal(0.25, BoatReserveRule.Indiscretion(6, 24), 6);
    }

    [Fact]
    public void HerPlantHoldsASpeedOfItsOwnOnceSpeedIsShed()
    {
        // 1,000 W over the hotel load against a best of 8,000 W: the cube root of an eighth, a half.
        Assert.Equal(0.5, BoatReserveRule.SustainedShare(3_000, 2_000, 8_000), 6);
        Assert.Equal(0.0, BoatReserveRule.SustainedShare(1_000, 2_000, 8_000));
        Assert.Equal(1.0, BoatReserveRule.SustainedShare(50_000, 0, 8_000));
        Assert.Equal(0.5, BoatReserveRule.SpeedCap(BoatReserveRule.Ranks, quiet: false, creepShare: 0.1, sustainedShare: 0.5), 6);
        Assert.Equal(0.1, BoatReserveRule.SpeedCap(BoatReserveRule.Ranks, quiet: false, creepShare: 0.1, sustainedShare: 0.05), 6);
        Assert.Equal(0.1, BoatReserveRule.SpeedCap(0, quiet: true, creepShare: 0.1, sustainedShare: 0.9), 6);
        Assert.Equal(1.0, BoatReserveRule.SpeedCap(0, quiet: false, creepShare: 0.1, sustainedShare: 0.0), 6);
    }

    [Fact]
    public void AClosedPlantRoomIsSummedForTheHoursItCouldBreathe()
    {
        Assert.Equal(1.0, BoatReserveRule.WakeShare(burnsAir: false, breathedHours: 0, shutHours: 48));
        Assert.Equal(0.25, BoatReserveRule.WakeShare(burnsAir: true, breathedHours: 12, shutHours: 48), 6);
        Assert.Equal(0.0, BoatReserveRule.WakeShare(burnsAir: true, breathedHours: 12, shutHours: 0));
        Assert.Equal(1.0, BoatReserveRule.WakeShare(burnsAir: true, breathedHours: 60, shutHours: 48));
        var hours = new[] { new SpellHour(10, 0, 0.5), new SpellHour(10, 0, 0.5, 0.5) };
        var woken = BoatReserveRule.WakeHours(hours, 0.25);
        Assert.Equal(0.25, woken[0].Weight, 6);
        Assert.Equal(0.125, woken[1].Weight, 6);
        Assert.Equal(10, woken[1].Temperature);
    }
}
