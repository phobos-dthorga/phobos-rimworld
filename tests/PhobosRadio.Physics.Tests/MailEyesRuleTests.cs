using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Others reading the mail, and letters that are not what they say (Radio 0.197.0).</summary>
public class MailEyesRuleTests
{
    [Fact]
    public void A_beam_and_a_pair_of_hands_are_never_overheard()
    {
        for (int listeners = 0; listeners < 6; listeners++) Assert.Equal(0, MailEyesRule.ReadChance(MailAir.Narrow, listeners));
        Assert.Equal(0, MailEyesRule.ReadChance(MailAir.Open, 0));
    }

    [Fact]
    public void More_listeners_read_more_up_to_a_few()
    {
        Assert.Equal(MailEyesRule.OneListener, MailEyesRule.ReadChance(MailAir.Open, 1), 9);
        Assert.True(MailEyesRule.ReadChance(MailAir.Open, 2) > MailEyesRule.ReadChance(MailAir.Open, 1));
        Assert.Equal(MailEyesRule.ReadChance(MailAir.Open, MailEyesRule.MostListeners), MailEyesRule.ReadChance(MailAir.Open, 50), 9);
        Assert.True(MailEyesRule.ReadChance(MailAir.Open, 50) < 0.5);
        Assert.True(MailEyesRule.ReadChance(MailAir.Satellite, 2) < MailEyesRule.ReadChance(MailAir.Open, 2));
    }

    [Fact]
    public void Few_hands_and_bad_news_bring_them()
    {
        Assert.True(MailEyesRule.HomeDraw(2, false) > MailEyesRule.HomeDraw(6, false));
        Assert.True(MailEyesRule.HomeDraw(6, false) > MailEyesRule.HomeDraw(20, false));
        Assert.Equal(0, MailEyesRule.HomeDraw(20, false));
        Assert.True(MailEyesRule.HomeDraw(20, true) > 0);
        Assert.True(MailEyesRule.HomeDraw(1, true) <= 1);
    }

    [Fact]
    public void A_report_is_of_use_once_they_can_be_there_and_until_it_is_stale()
    {
        Assert.False(MailEyesRule.Fresh(0));
        Assert.False(MailEyesRule.Fresh(MailEyesRule.RoadHoursLeast - 0.1));
        Assert.True(MailEyesRule.Fresh(MailEyesRule.RoadHoursLeast));
        Assert.True(MailEyesRule.Fresh(MailEyesRule.RoadHoursOver));
        Assert.False(MailEyesRule.Fresh(MailEyesRule.RoadHoursOver + 0.1));
    }

    [Fact]
    public void They_look_where_the_report_said()
    {
        // Still near the camp it wrote from.
        Assert.True(MailEyesRule.Finds(4, null, 0));
        // Gone on, and it had said nothing of where to.
        Assert.False(MailEyesRule.Finds(25, null, 0));
        // Farther on the way it said: 25 of 60 tiles done.
        Assert.True(MailEyesRule.Finds(25, 60, 36));
        // Turned aside, or turned back.
        Assert.False(MailEyesRule.Finds(25, 60, 58));
        Assert.False(MailEyesRule.Finds(25, 60, 80));
    }

    [Fact]
    public void Nobody_is_sure_to_see_through_a_letter()
    {
        Assert.Equal(0.25, MailEyesRule.NoticeChance(0), 9);
        Assert.Equal(0.60, MailEyesRule.NoticeChance(10), 9);
        Assert.Equal(0.95, MailEyesRule.NoticeChance(20), 9);
        Assert.Equal(0.95, MailEyesRule.NoticeChance(40), 9);
    }
}
