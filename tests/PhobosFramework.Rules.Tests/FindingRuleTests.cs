using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class FindingRuleTests
{
    static readonly FindingFigures F = FindingFigures.Default;

    [Fact]
    public void TwoEqualSourcesAreThreeDecibelsLouder() => Assert.Equal(143.01, FindingRule.AddPowers(140, 140), 2);

    [Fact]
    public void NothingIsSilence() => Assert.True(double.IsNegativeInfinity(FindingRule.AddPowers(Array.Empty<double>())));

    [Fact]
    public void SpreadingIsSphericalToTheDepthThenCylindrical()
    {
        Assert.Equal(46.02, FindingRule.SpreadingLoss(200, 200), 2);
        Assert.Equal(46.02 + 10, FindingRule.SpreadingLoss(2000, 200), 2);
    }

    [Fact]
    public void WhoeverKnowsHerSoundHearsHerTwiceAsFarThenFourTimes()
    {
        double plain = 110, known = FindingRule.AsHeard(plain, soundKnown: true, F);
        Assert.Equal(plain, FindingRule.AsHeard(plain, soundKnown: false, F));
        Assert.Equal(plain + F.knownSoundDb, known);
        // Within the water's depth the sound spreads as a sphere, beyond it as a cylinder.
        Assert.Equal(2, FindingRule.HeardWithin(known, 80, 15, 10, 4000) / FindingRule.HeardWithin(plain, 80, 15, 10, 4000), 1);
        Assert.Equal(4, FindingRule.HeardWithin(known, 80, 15, 10, 20) / FindingRule.HeardWithin(plain, 80, 15, 10, 20), 1);
    }

    [Fact]
    public void ASilentHullIsSilentToWhoeverKnowsHer() => Assert.True(double.IsNegativeInfinity(FindingRule.AsHeard(double.NegativeInfinity, soundKnown: true, F)));

    [Fact]
    public void ReachIsTheInverseOfSpreading()
    {
        double loss = FindingRule.SpreadingLoss(160_000, 200);
        Assert.Equal(160_000, FindingRule.ReachFor(loss, 200), 0);
        Assert.Equal(150, FindingRule.ReachFor(FindingRule.SpreadingLoss(150, 200), 200), 6);
    }

    [Fact]
    public void TheRecordsWorkedExampleHoldsAboutFiveTiles()
    {
        // 140 dB at best speed, 15 dB of gain, a 10 dB threshold, a 70 dB sea, in water 200 m deep: about 160 km (the record's worked example).
        double reach = FindingRule.HeardWithin(140, 70, 15, 10, 200);
        Assert.InRange(reach, 150_000, 170_000);
    }

    [Fact]
    public void RiggedForQuietHalfAKilometre()
    {
        // The same boat at 115 dB can lose only 50 dB: about half a kilometre.
        Assert.InRange(FindingRule.HeardWithin(115, 70, 15, 10, 200), 300, 600);
    }

    // Her generators (100 dB at a metre, a hull that keeps in 40) put 121.5 dB into the water: louder than her creep by far, lost in her best speed.
    [Fact]
    public void HerMachinesDecideHowLoudSheIsOnceSheIsSlow()
    {
        double machines = FindingRule.InWater(60, F);
        Assert.Equal(121.5, machines, 6);
        double silence = double.NegativeInfinity;
        Assert.Equal(machines, FindingRule.SourceLevel(130, 0.1, false, false, silence, machines, F), 1);
        Assert.InRange(FindingRule.SourceLevel(130, 1, false, false, silence, machines, F), 130.1, 131);
        // Rigging for quiet and lying on the bottom take nothing off machines left running.
        Assert.Equal(machines, FindingRule.SourceLevel(130, 0.1, true, true, silence, machines, F), 1);
    }

    [Fact]
    public void NoMachineRunningChangesNothing()
    {
        double silence = double.NegativeInfinity;
        Assert.True(double.IsNegativeInfinity(FindingRule.InWater(0, F)));
        Assert.Equal(FindingRule.SourceLevel(130, 0.5, false, false, silence, F), FindingRule.SourceLevel(130, 0.5, false, false, silence, FindingRule.InWater(0, F), F), 9);
    }

    // Ten decibels of rafting: heard about a tenth as far, once the sound spreads like a cylinder.
    [Fact]
    public void RaftingHerMachinesCutsHowFarSheIsHeardToATenth()
    {
        double as_built = FindingRule.HeardWithin(121.5, 60, 15, 10, 200), rafted = FindingRule.HeardWithin(111.5, 60, 15, 10, 200);
        Assert.InRange(as_built, 20_000, 25_000);
        Assert.Equal(as_built / 10, rafted, 0);
    }

    [Fact]
    public void TheLayerDeepensWithTheSeaAndTheColdAndIsCapped()
    {
        Assert.Equal(30, FindingRule.LayerDepth(0, false, 500, F));
        Assert.Equal(80, FindingRule.LayerDepth(2, true, 500, F));
        Assert.Equal(150, FindingRule.LayerDepth(20, true, 500, F));
    }

    [Fact]
    public void ShallowSeaHasNoLayer() => Assert.True(double.IsNaN(FindingRule.LayerDepth(0, false, 25, F)));

    [Fact]
    public void BelowTheLayerCostsItsLoss()
    {
        double above = FindingRule.TransmissionLoss(1000, 300, 0, 18, 30, F);
        double below = FindingRule.TransmissionLoss(1000, 300, 0, 200, 30, F);
        Assert.Equal(F.layerLossDb, below - above, 6);
    }

    [Fact]
    public void TheSeaIsLouderInAGale() => Assert.True(FindingRule.SeaNoise(5, 0, null, Array.Empty<double>(), F) > FindingRule.SeaNoise(0, 0, null, Array.Empty<double>(), F));

    [Fact]
    public void AShipNearRaisesTheSea() => Assert.True(FindingRule.SeaNoise(0, 0, null, new[] { 80.0 }, F) > 79.9);

    [Fact]
    public void IceCracksLouderInTheCold() => Assert.True(FindingRule.SeaNoise(0, 0, 30, Array.Empty<double>(), F) > FindingRule.SeaNoise(0, 0, 2, Array.Empty<double>(), F));

    [Fact]
    public void HalfSpeedIsEighteenDecibelsQuieter() => Assert.Equal(140 - 18.06, FindingRule.SourceLevel(140, 0.5, false, false, double.NegativeInfinity, F), 2);

    [Fact]
    public void BelowCreepTheNoiseStopsFalling() => Assert.Equal(FindingRule.SourceLevel(140, 0.1, false, false, double.NegativeInfinity, F), FindingRule.SourceLevel(140, 0, false, false, double.NegativeInfinity, F), 6);

    [Fact]
    public void QuietAndSettledTakeTheirDrops() =>
        Assert.Equal(80 - F.quietDropDb - F.settledDropDb, FindingRule.SourceLevel(140, 0.1, true, true, double.NegativeInfinity, F), 6);

    [Fact]
    public void ALoudMomentDrownsTheBoat() => Assert.True(FindingRule.SourceLevel(140, 0.1, true, false, 180, F) > 179.9);

    [Fact]
    public void SkillLowersTheThreshold() => Assert.True(FindingRule.Threshold(14, 12, 1, F) < FindingRule.Threshold(14, 0, 1, F));

    [Fact]
    public void TheDeafHearNothing() => Assert.True(double.IsPositiveInfinity(FindingRule.Threshold(14, 20, 0, F)));

    [Fact]
    public void HeardOnlyAboveZero()
    {
        Assert.False(FindingRule.Heard(FindingRule.SignalExcess(100, 50, 60, 10, 0)));
        Assert.True(FindingRule.Heard(FindingRule.SignalExcess(100, 49, 60, 10, 0)));
    }

    [Fact]
    public void AHunterPingsOnlyWhenItsDoubtHasLastedAndSomethingIsNear()
    {
        Assert.False(FindingRule.PingsNow(2, 3, true));
        Assert.False(FindingRule.PingsNow(5, 3, false));
        Assert.True(FindingRule.PingsNow(3, 3, true));
    }

    [Fact]
    public void ExposureBuildsThenFades()
    {
        double e = FindingRule.ExposureAfter(0, 0.6, 0.5);
        e = FindingRule.ExposureAfter(e, 0.6, 0.5);
        Assert.True(FindingRule.Seen(e));
        Assert.Equal(0.5, FindingRule.ExposureAfter(1, 0, 0.5), 6);
    }

    [Fact]
    public void EyesSeeNothingOfADeepHull() => Assert.Equal(0, FindingRule.SightGain(1, 0, 25, 1, true, 3, 1, shallowEnough: false));

    [Fact]
    public void IceGrowsWithTheRootOfTheCold() => Assert.Equal(2 * FindingRule.IceThickness(100, 0.025), FindingRule.IceThickness(400, 0.025), 6);

    [Fact]
    public void FloodingGrowsWithTheRootOfDepth()
    {
        Assert.Equal(2, FindingRule.FloodFactor(200, 50), 6);
        Assert.Equal(0, FindingRule.FloodFactor(0, 50));
    }

    [Fact]
    public void SkillNarrowsABearing() => Assert.True(FindingRule.BearingError(20, F) < FindingRule.BearingError(0, F));

    [Theory]
    [InlineData(FoundBy.SeenGoingDown, true)]
    [InlineData(FoundBy.Hit, true)]
    [InlineData(FoundBy.Pinged, true)]
    [InlineData(FoundBy.OwnPing, true)]
    [InlineData(FoundBy.Told, true)]
    [InlineData(FoundBy.Sight, false)]
    [InlineData(FoundBy.Heard, false)]
    public void TheCrewKnowsOnlyWhatACrewCouldKnow(FoundBy way, bool knows) => Assert.Equal(knows, FindingRule.CrewKnows(way));

    [Fact]
    public void AMastIsSeenFurtherThanAHull()
    {
        Assert.Equal(3570 * (Math.Sqrt(10) + Math.Sqrt(15)), FindingRule.HorizonMetres(10, 15), 6);
        Assert.True(FindingRule.HorizonMetres(10, 15) > FindingRule.HorizonMetres(10, 0));
        Assert.True(FindingRule.HorizonMetres(10, 15) < 30000);
    }

    [Fact]
    public void ColdIsSummedBackToTheLastThaw() => Assert.Equal(30, FindingRule.FreezingDegreeDays(new double[] { -10, -15, -5, 2, -40 }, F), 6);

    [Fact]
    public void IceThatNeverThawsStopsGrowing()
    {
        var always = new double[1000];
        System.Array.Fill(always, -20.0);
        Assert.Equal(F.iceLongestDays * 20, FindingRule.FreezingDegreeDays(always, F), 6);
    }

    [Fact]
    public void AThawedSeaHasNoIce() => Assert.Equal(0, FindingRule.IceThickness(FindingRule.FreezingDegreeDays(new double[] { 3, -20 }, F), F.iceMetresPerRootDegreeDay));

    [Fact]
    public void A_LongPolarWinterGrowsIceAHullMayNotBreak()
    {
        double winter = FindingRule.IceThickness(FindingRule.FreezingDegreeDays(System.Linq.Enumerable.Repeat(-30.0, 240), F), F.iceMetresPerRootDegreeDay);
        Assert.InRange(winter, 2.5, 3.0);
        Assert.False(FindingRule.BreaksThrough(winter, 2.0));
        Assert.True(FindingRule.BreaksThrough(winter, 3.0));
    }

    [Fact]
    public void ALoudMomentStandsOutOverAQuietBoat()
    {
        double quiet = FindingRule.SourceLevel(130, 0.1, false, false, double.NegativeInfinity, F);
        double loud = FindingRule.SourceLevel(130, 0.1, false, false, FindingRule.LoudMomentDb(LoudMoment.BreakingIce, F), F);
        Assert.True(loud >= F.breakingIceDb && loud > quiet + 30);
        Assert.True(FindingRule.LoudMomentDb(LoudMoment.Launch, F) > FindingRule.LoudMomentDb(LoudMoment.Ping, F));
    }
}
