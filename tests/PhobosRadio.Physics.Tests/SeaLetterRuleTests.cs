using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Letters to someone at sea (PE26 to PE29 of docs/development/strategic-submarine-people.md, slice sub-pe-s5).</summary>
public class SeaLetterRuleTests
{
    [Fact]
    public void A_letter_is_due_a_week_after_the_last()
    {
        Assert.False(SeaLetterRule.Due(6.9));
        Assert.True(SeaLetterRule.Due(7));
    }

    [Fact]
    public void Words_are_counted_between_spaces()
    {
        Assert.Equal(0, SeaLetterRule.Words("  "));
        Assert.Equal(4, SeaLetterRule.Words("All is well, love."));
        Assert.Equal(3, SeaLetterRule.Words(" a  b\nc "));
    }

    [Fact]
    public void A_letter_holds_sixty_words_and_the_rest_waits()
    {
        string ten = string.Join(" ", Enumerable.Repeat("word", 10));
        var chosen = SeaLetterRule.Fit("Dear one,", Enumerable.Repeat(ten, 8));
        Assert.Equal(5, chosen.Count);
        Assert.True(SeaLetterRule.Words("Dear one, " + string.Join(" ", chosen)) <= SeaLetterRule.MostWords);
        string long70 = string.Join(" ", Enumerable.Repeat("word", 70));
        Assert.Equal(new[] { "short news." }, SeaLetterRule.Fit("Hi", new[] { long70, "short news." }));
    }

    [Fact]
    public void Births_come_first_and_only_bad_news_is_held()
    {
        Assert.True(SeaLetterRule.Weight(SeaNews.Birth) > SeaLetterRule.Weight(SeaNews.RaidLivedThrough));
        Assert.True(SeaLetterRule.Weight(SeaNews.WorkDone) > SeaLetterRule.Weight(SeaNews.Quiet));
        Assert.True(SeaLetterRule.Held(SeaNews.Bad));
        Assert.False(SeaLetterRule.Held(SeaNews.Birth));
    }

    [Fact]
    public void Home_feels_the_silence_after_two_weeks_growing_to_a_limit()
    {
        Assert.Equal(-1, SeaLetterRule.NoWordStage(13.9));
        Assert.Equal(0, SeaLetterRule.NoWordStage(14));
        Assert.Equal(1, SeaLetterRule.NoWordStage(28));
        Assert.Equal(2, SeaLetterRule.NoWordStage(42));
        Assert.Equal(2, SeaLetterRule.NoWordStage(400));
    }
}
