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
}
