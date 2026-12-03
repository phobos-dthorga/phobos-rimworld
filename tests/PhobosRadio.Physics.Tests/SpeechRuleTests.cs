using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Voice by the words that get through (Radio 0.177.0): the measurements the rule is fitted to, and what it does to calls and advice.</summary>
public class SpeechRuleTests
{
    /// <summary>A single sound heard rightly, which is what the modified rhyme test scores (its six words differ in one sound): the rule without the
    /// syllable's three sounds and without context.</summary>
    static double Sound(double marginDb)
    {
        double words = SpeechRule.Words(marginDb);
        return System.Math.Cbrt(1.0 - System.Math.Pow(1.0 - words, 1.0 / SpeechRule.Context));
    }

    /// <summary>NTIA TR-13-495, 12.5 kHz analogue FM: table 5 with no noise; table 13 at 9.0 dB in 8.0 kHz, which is 7.1 dB in our 12.5 kHz, 4.9 dB short
    /// of the 12 dB our mode needs.</summary>
    [Theory]
    [InlineData(30.0, 0.907)]
    [InlineData(-4.9, 0.590)]
    public void MeasuredFm(double marginDb, double heard) => Assert.Equal(heard, Sound(marginDb), 0.01);

    /// <summary>ITU-R F.339-8, table 1: single sideband just usable at 47 dB-Hz, 90% of sentences understood; 13.2 dB in our 2.4 kHz, where it needs 10.</summary>
    [Fact]
    public void MeasuredSingleSideband()
    {
        double marginDb = 47.0 - 10.0 * System.Math.Log10(2400.0) - 10.0;
        Assert.Equal(3.2, marginDb, 0.05);
        Assert.Equal(0.90, SpeechRule.Words(marginDb), 0.005);
    }

    [Theory]
    [InlineData(-16.0, 0.0)]
    [InlineData(-10.0, 0.18)]
    [InlineData(0.0, 0.81)]
    [InlineData(6.0, 0.95)]
    [InlineData(14.0, 0.99)]
    [InlineData(60.0, 0.99)]
    public void WordsByMargin(double marginDb, double words) => Assert.Equal(words, SpeechRule.Words(marginDb), 0.01);

    [Fact]
    public void MoreSignalIsNeverWorse()
    {
        for (double db = -20; db < 40; db += 0.5)
        {
            Assert.True(SpeechRule.Words(db + 0.5) >= SpeechRule.Words(db));
            Assert.True(SpeechRule.TimesOver(db + 0.5) <= SpeechRule.TimesOver(db));
            Assert.True(SpeechRule.Lost(db + 0.5, 8, 2) <= SpeechRule.Lost(db, 8, 2) + 1e-12);
        }
    }

    [Fact]
    public void NothingIsLostOnTheClearestLine()
    {
        foreach (double db in new[] { 14.0, 40.0, double.PositiveInfinity })
        {
            Assert.Equal(1.0, SpeechRule.Through(db), 9);
            Assert.Equal(1.0, SpeechRule.TimesOver(db), 9);
            Assert.Equal(0.0, SpeechRule.Lost(db, 8, 2), 9);
            Assert.Equal(0.5, SpeechRule.AdviceShare(db, 0.5, 0.0), 9);
            Assert.Equal(0.77, SpeechRule.WorkPace(0.77, db), 9);
            Assert.Equal(0, SpeechRule.ExtraTicks(db, 1250));
        }
    }

    /// <summary>The weakest line that still counts mishears about as often as the owner's card for a marginal one (one in four), and one hop away said once
    /// loses about half, as before.</summary>
    [Fact]
    public void TheWeakestLineIsAsBadAsItWas()
    {
        Assert.InRange(SpeechRule.Lost(0.0, 8, 2), 0.20, 0.27);
        Assert.InRange(SpeechRule.Lost(0.0, 3, 1), 0.40, 0.50);
        Assert.InRange(SpeechRule.Lost(6.0, 8, 2), 0.005, 0.03);
    }

    /// <summary>The share of a skill gap: past the owner's quarter on the weakest line, the owner's half on the clearest, and an aid on top.</summary>
    [Fact]
    public void AdviceFollowsTheWords()
    {
        Assert.InRange(SpeechRule.AdviceShare(0.0, 0.5, 0.0), 0.32, 0.35);
        Assert.InRange(SpeechRule.AdviceShare(6.0, 0.5, 0.0), 0.45, 0.48);
        Assert.Equal(1.0, SpeechRule.AdviceShare(30.0, 0.9, 0.5), 9);
    }

    [Fact]
    public void WorkSlowsAsStepsAreSaidAgain()
    {
        double weakest = SpeechRule.WorkPace(0.77, 0.0);
        Assert.InRange(weakest, 0.66, 0.71);
        Assert.Equal(1.0, SpeechRule.WorkPace(1.0, 0.0));
    }

    /// <summary>A trader costs 10 on the clearest line and the console's 15 on the weakest; nothing ever costs more than at the console.</summary>
    [Fact]
    public void APriceIsTheirPatience()
    {
        Assert.Equal(10, SpeechRule.Price(20.0, 10.0, 15));
        Assert.Equal(11, SpeechRule.Price(6.0, 10.0, 15));
        Assert.Equal(15, SpeechRule.Price(0.0, 10.0, 15));
        Assert.Equal(15, SpeechRule.Price(-12.0, 10.0, 15));
        Assert.Equal(25, SpeechRule.Price(0.0, 20.0, 25));
    }

    [Fact]
    public void TheWorseLinkDecidesAndMorseIsNotSpeech()
    {
        Assert.Equal(3.0, SpeechRule.Worse(double.PositiveInfinity, 3.0));
        Assert.True(double.IsNaN(SpeechRule.Worse(double.NaN, 3.0)));
        Assert.True(double.IsNaN(SpeechRule.Worse(3.0, double.NaN)));
    }
}
