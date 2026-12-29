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

    /// <summary>Framework 0.978.0 (docs/development/signals-intelligence.md, SI61).</summary>
    [Fact]
    public void A_gathered_headline_names_only_what_there_was_some_of()
    {
        Assert.Equal("Recon: 14 pictures read. Changes at 2 places, 3 places seen for the first time.",
            NoticeRule.Headline("Recon: 14 pictures read.", new[] { (2, "changes at 2 places"), (3, "3 places seen for the first time"), (0, "0 groups on the move followed") }));
        Assert.Equal("Recon: 14 pictures read. 1 place seen for the first time.",
            NoticeRule.Headline("Recon: 14 pictures read.", new[] { (0, "changes at 0 places"), (1, "1 place seen for the first time") }));
        Assert.Equal("Recon: 14 pictures read.", NoticeRule.Headline("Recon: 14 pictures read.", new[] { (0, "changes at 0 places") }));
    }

    [Fact]
    public void One_of_a_thing_has_words_of_its_own()
    {
        Assert.Equal("Read_One", NoticeRule.KeyFor("Read_", 1));
        Assert.Equal("Read_", NoticeRule.KeyFor("Read_", 0));
        Assert.Equal("Read_", NoticeRule.KeyFor("Read_", 2));
    }

    /// <summary>Framework 0.978.0 (SI63): the sum the mail makes for each kind, 849 unread reports and one pinned among them.</summary>
    [Fact]
    public void Reports_of_a_kind_come_down_to_the_latest_fifty_and_the_pinned()
    {
        var pinned = new bool[850];
        pinned[3] = true;
        System.Collections.Generic.List<int> go = MailboxRule.BeforeTheLast(pinned, NoticeRule.KeptOfAKind);
        Assert.Equal(799, go.Count);
        Assert.DoesNotContain(3, go);
        Assert.DoesNotContain(800, go);
        Assert.Contains(799, go);
    }
}
