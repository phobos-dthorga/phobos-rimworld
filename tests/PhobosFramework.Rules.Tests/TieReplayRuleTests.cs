using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>MA62 of radio-mail-answers.md: a tie seen at a past moment.</summary>
public class TieReplayRuleTests
{
    static readonly long[] Letters = { 100, 200, 300, 400 };

    [Fact]
    public void BeforeItsFirstLetterATieIsNotShown()
    {
        Assert.False(TieReplayRule.At(Letters, 99, 1000).Shown);
        Assert.False(TieReplayRule.At(new long[0], 500, 1000).Shown);
    }

    [Fact]
    public void ItGrowsWithTheShareOfItsLettersPassed()
    {
        Assert.Equal(0.25f, TieReplayRule.At(Letters, 100, 1000).Share);
        Assert.Equal(0.5f, TieReplayRule.At(Letters, 250, 1000).Share);
        Assert.Equal(1f, TieReplayRule.At(Letters, 9999, 0).Share);
    }

    [Fact]
    public void ItGoesQuietAfterTheFadeWithNoLetter()
    {
        Assert.False(TieReplayRule.At(Letters, 450, 100).Faded);
        Assert.True(TieReplayRule.At(Letters, 501, 100).Faded);
        Assert.False(TieReplayRule.At(Letters, 5000, 0).Faded);
    }

    [Fact]
    public void StepsRunFromTheFirstAndEndNow()
    {
        Assert.Equal(new long[] { 0, 10, 20, 25 }, TieReplayRule.Steps(0, 25, 10));
        Assert.Equal(new long[] { 0, 10, 20 }, TieReplayRule.Steps(0, 20, 10));
        Assert.Equal(new long[] { 7 }, TieReplayRule.Steps(7, 7, 10));
    }
}
