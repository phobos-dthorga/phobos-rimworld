using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>The notice layer's rules (Framework 0.646.0; docs/development/notices.md).</summary>
public class NoticeRuleTests
{
    [Fact]
    public void A_written_loudness_reads_by_name_and_anything_else_is_as_the_grade_says()
    {
        Assert.Equal(MailTelling.Letter, NoticeRule.Parse("Letter"));
        Assert.Equal(MailTelling.Message, NoticeRule.Parse(" message "));
        Assert.Null(NoticeRule.Parse(""));
        Assert.Null(NoticeRule.Parse(null));
        Assert.Null(NoticeRule.Parse("Shout"));
        Assert.Null(NoticeRule.Parse("7"));
    }

    [Fact]
    public void A_routine_notice_is_a_quiet_line_and_an_urgent_one_tells_as_mail_does()
    {
        Assert.Equal(MailTelling.Message, NoticeRule.Usual(null, MailGrade.Routine));
        Assert.Equal(MailTelling.Letter, NoticeRule.Usual(null, MailGrade.Priority));
        Assert.Equal(MailTelling.PopUp, NoticeRule.Usual(null, MailGrade.Flash));
        Assert.Equal(MailTelling.InboxOnly, NoticeRule.Usual(MailTelling.InboxOnly, MailGrade.Flash));
    }

    [Fact]
    public void A_quiet_line_and_the_inbox_alone_light_no_lamp()
    {
        Assert.False(MailboxRule.Lit(MailTelling.Message));
        Assert.False(MailboxRule.Lit(MailTelling.InboxOnly));
        Assert.True(MailboxRule.Lit(MailTelling.Lamp));
        Assert.True(MailboxRule.Lit(MailTelling.Letter));
    }

    [Fact]
    public void A_sender_key_tells_a_notice_from_one_who_writes()
    {
        Assert.True(NoticeRule.IsNotice("notice:PhobosComputing_StoreFull", out string kind));
        Assert.Equal("PhobosComputing_StoreFull", kind);
        Assert.False(NoticeRule.IsNotice("Place_12", out kind));
        Assert.Equal("", kind);
    }
}
