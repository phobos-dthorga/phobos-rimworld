using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The antenna's match and the tuner (Radio 0.97.0; docs/development/radio-hf-upgrades.md).</summary>
public class TunerRuleTests
{
    [Fact]
    public void AMatchedAntennaReflectsNothing()
    {
        Assert.Equal(0, TunerRule.Reflection(1), 9);
        Assert.Equal(0, TunerRule.MismatchLossDb(1), 9);
        Assert.Equal(1.5, TunerRule.MismatchedLineLossDb(1.5, 1), 9);
    }

    [Theory]
    [InlineData(2, 1.0 / 9)]     // |Γ| = 1/3
    [InlineData(3, 0.25)]        // |Γ| = 1/2
    public void TheReflectedShareFollowsTheSwr(double swr, double share) => Assert.Equal(share, TunerRule.ReflectedShare(swr), 9);

    [Fact]
    public void AMismatchRaisesTheCableLossMoreOnALossierCable()
    {
        // 3:1 on 1 dB of cable: about 1.5 dB in all (the ARRL Antenna Book's chart reads about half a decibel more).
        double light = TunerRule.MismatchedLineLossDb(1, 3);
        Assert.InRange(light, 1.4, 1.7);
        Assert.True(TunerRule.MismatchedLineLossDb(3, 3) - 3 > 0);
        // Lossless cable: the tuner at the set recovers everything.
        Assert.Equal(0, TunerRule.MismatchedLineLossDb(0, 3), 9);
    }

    [Fact]
    public void BeyondTheSetsTunerTheReflectedPowerIsLostToo()
    {
        double tuned = TunerRule.FeedLossDb(1, 2.5, 3, false, 0.5);
        double untuned = TunerRule.FeedLossDb(1, 6, 3, false, 0.5);
        Assert.True(untuned > TunerRule.MismatchedLineLossDb(1, 6) + 2.5);   // 6:1 loses about 2.9 dB to reflection
        Assert.True(tuned < 1.5);
        // No tuner at all: even 2.5:1 costs its reflection.
        Assert.True(TunerRule.FeedLossDb(1, 2.5, 0, false, 0.5) > tuned + 0.8);
    }

    [Fact]
    public void ATunerAtTheAntennaPaysOnlyItsOwnLoss() =>
        Assert.Equal(1.5, TunerRule.FeedLossDb(1, 12, 3, true, 0.5), 9);

    /// <summary>
    /// Slice 24 of the 6 Dec 2026 round (FDP4): a vehicle whip's authored SWRs, behind a set with no tuner, lose about what the old flat
    /// 3 dB said on average, most on the longest waves; behind a 10:1 tuner under a decibel wherever it matches, and the mismatch again
    /// where it does not.
    /// </summary>
    [Fact]
    public void AVehicleWhipLosesAboutWhatTheFlatFigureSaidOnAverage()
    {
        double[] whip = { 15, 9, 6, 5, 4.5, 4, 3.5, 3, 2.5 };
        double sum = 0, previous = double.MaxValue;
        foreach (double swr in whip)
        {
            double untuned = TunerRule.FeedLossDb(0.2, swr, 0, false, 0);
            Assert.True(untuned <= previous);
            previous = untuned;
            sum += untuned;
            double tuned = TunerRule.FeedLossDb(0.2, swr, 10, false, 0);
            if (swr <= 10) Assert.InRange(tuned, 0.2, 1.0);
            else Assert.True(tuned > 5.0);
        }
        Assert.InRange(sum / whip.Length, 2.5, 4.0);
    }

    [Fact]
    public void AnAntennaThatTunesItselfPaysOnlyItsCableAndItsOwnTuner() =>
        Assert.Equal(0.7, TunerRule.FeedLossDb(0.2, 15, 0, true, 0.5), 9);
}
