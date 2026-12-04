using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What a counsellor sends back and what it is worth (Radio 0.222.0; docs/development/radio-care-mail.md, CL24 to CL27).</summary>
public class TherapyRuleTests
{
    static TherapyForm Choose(double? voice, double? video, bool crisis = false, double? left = null, TherapyForm most = TherapyForm.Video, TherapyForm least = TherapyForm.Letter) =>
        TherapyFormRule.Choose(most, least, voice, video, crisis, left);

    [Fact]
    public void TheBestThatComesInTime()
    {
        Assert.Equal(TherapyForm.Video, Choose(1, 20));
        Assert.Equal(TherapyForm.Voice, Choose(1, 30));
        Assert.Equal(TherapyForm.Letter, Choose(13, 30));
        // A small limit: HF never carries a video, so nothing is known of when it would come.
        Assert.Equal(TherapyForm.Voice, Choose(3, null));
        Assert.Equal(TherapyForm.Letter, Choose(null, null));
    }

    [Fact]
    public void InACrisisItMayTakeTwiceAsLong_ButNeverLongerThanTheBreakdownHas()
    {
        Assert.Equal(TherapyForm.Video, Choose(1, 40, crisis: true));
        Assert.Equal(TherapyForm.Voice, Choose(5, 40, crisis: true, left: 10));
        Assert.Equal(TherapyForm.Letter, Choose(5, 40, crisis: true, left: 4));
    }

    [Fact]
    public void ThePlayersLimitHolds_AndATapeIsNeverALetter()
    {
        Assert.Equal(TherapyForm.Voice, Choose(1, 1, most: TherapyForm.Voice));
        Assert.Equal(TherapyForm.Letter, Choose(1, 1, most: TherapyForm.Letter));
        Assert.Equal(TherapyForm.Voice, Choose(60, null, least: TherapyForm.Voice));
    }

    [Fact]
    public void SkillCountsMoreThanTrust()
    {
        Assert.Equal(0f, TherapyRule.Quality(0, 0f));
        Assert.Equal(1f, TherapyRule.Quality(20, 1f), 4);
        Assert.True(TherapyRule.Quality(20, 0f) > TherapyRule.Quality(0, 1f));
        Assert.Equal(1f, TherapyRule.Quality(99, 9f), 4);
    }

    [Fact]
    public void AVideoFromTheBestGivesAboutTen_AndALetterFromNobodyTwo()
    {
        Assert.Equal(10.5f, TherapyRule.Mood(1f, 1.75f, 1f), 3);
        Assert.Equal(2f, TherapyRule.Mood(0f, 1f, 1f), 3);
        Assert.Equal(1.2f, TherapyRule.Mood(1f, 1f, 0.2f), 3);
    }

    [Theory]
    [InlineData(0f, 1f, 0f, 0.03f)]
    [InlineData(1f, 1f, 0f, 0.15f)]
    [InlineData(1f, 1.75f, 0f, 0.2625f)]
    [InlineData(1f, 1f, 1f, 0.30f)]
    public void ABreakthroughsChance(float quality, float kind, float kindness, float chance) =>
        Assert.Equal(chance, TherapyRule.Breakthrough(quality, kind, 1f, kindness, again: false, violent: false), 4);

    [Fact]
    public void ItIsNeverMoreThanFourInTen() =>
        Assert.Equal(TherapyRule.MostBreakthrough, TherapyRule.Breakthrough(1f, 1.75f, 1f, 1f, again: false, violent: false), 4);

    [Fact]
    public void HeardBeforeItIsHalf_AndNoStorytellerHelps()
    {
        float first = TherapyRule.Breakthrough(1f, 1f, 1f, 0f, again: false, violent: false);
        Assert.Equal(first / 2f, TherapyRule.Breakthrough(1f, 1f, 1f, 1f, again: true, violent: false), 4);
        Assert.Equal(first / 2f, TherapyRule.Breakthrough(1f, 1f, 1f, 0f, again: false, violent: true), 4);
    }

    [Fact]
    public void AComaIsShortenedByATenthToAQuarter_TimesTheForm()
    {
        Assert.Equal(0.10f, TherapyRule.Coma(0f, 1f, 1f), 4);
        Assert.Equal(0.25f, TherapyRule.Coma(1f, 1f, 1f), 4);
        Assert.InRange(TherapyRule.Coma(1f, 1.75f, 1f), 0.4f, 0.45f);
    }
}
