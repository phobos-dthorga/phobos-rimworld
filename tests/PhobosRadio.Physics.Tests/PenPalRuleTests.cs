using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Friends by letter (Radio 0.225.0; docs/development/radio-care-mail.md, CL36 to CL39).</summary>
public class PenPalRuleTests
{
    const double Never = double.PositiveInfinity;
    static readonly PenPalNow Dear = new(PenPalRule.Dearest, false, false, true, true, 0f, Never, Never, Never);

    static PenPalEvent[] Over(PenPalNow now) => Enumerable.Range(0, 1000).Select(i => PenPalRule.Event(now, i / 1000.0)).Distinct().ToArray();

    // ---- Nobody under 18 is ever a sweetheart ----

    [Fact]
    public void NobodyUnder18IsEverMoreThanAFriend()
    {
        for (float young = 0f; young < 18f; young += 0.25f)
            for (float other = 0f; other <= 90f; other += 0.5f)
            {
                Assert.False(PenPalRule.MayLove(young, other, counsels: false));
                Assert.False(PenPalRule.MayLove(other, young, counsels: false));
            }
        Assert.False(PenPalRule.MayLove(17.99f, 18f, counsels: false));
        Assert.True(PenPalRule.MayLove(18f, 18f, counsels: false));
    }

    [Fact]
    public void NeverWithACounsellor() => Assert.False(PenPalRule.MayLove(40f, 40f, counsels: true));

    [Fact]
    public void WhoMayNotLoveNeverDoes_AndStopsAtOnce()
    {
        foreach (PenPalLove was in new[] { PenPalLove.None, PenPalLove.Courting, PenPalLove.Sweethearts })
            Assert.Equal(PenPalLove.None, PenPalRule.Love(was, may: false, stage: 3, chance: 1.0, draw: 0.0));
    }

    [Fact]
    public void LoveComesOneStepAtATime_ByTheGamesOwnChance_AndNotBetweenStrangers()
    {
        Assert.Equal(PenPalLove.None, PenPalRule.Love(PenPalLove.None, true, 0, 1.0, 0.0));
        Assert.Equal(PenPalLove.Courting, PenPalRule.Love(PenPalLove.None, true, 1, 0.3, 0.2));
        Assert.Equal(PenPalLove.Sweethearts, PenPalRule.Love(PenPalLove.Courting, true, 1, 0.3, 0.2));
        Assert.Equal(PenPalLove.Courting, PenPalRule.Love(PenPalLove.Courting, true, 1, 0.3, 0.3));
        Assert.Equal(PenPalLove.None, PenPalRule.Love(PenPalLove.None, true, 3, 0.0, 0.0));
        Assert.Equal(PenPalLove.Sweethearts, PenPalRule.Love(PenPalLove.Sweethearts, true, 3, 1.0, 0.0));
    }

    [Fact]
    public void TheYoungWriteToTheYoung_OrToFamily_AndNeverToAStranger()
    {
        Assert.True(PenPalRule.Fits(10f, 12f, family: false, stranger: false));
        Assert.False(PenPalRule.Fits(10f, 12f, family: false, stranger: true));
        Assert.False(PenPalRule.Fits(10f, 30f, family: false, stranger: false));
        Assert.False(PenPalRule.Fits(30f, 10f, family: false, stranger: false));
        Assert.True(PenPalRule.Fits(10f, 60f, family: true, stranger: false));
        Assert.True(PenPalRule.Fits(30f, 60f, family: false, stranger: true));
    }

    // ---- How many ----

    [Fact]
    public void ASociableOneHasRoomForOneMore_AndNoLimitStaysNone()
    {
        Assert.Equal(2, PenPalRule.MostFor(2, sociable: false));
        Assert.Equal(3, PenPalRule.MostFor(2, sociable: true));
        Assert.Equal(0, PenPalRule.MostFor(0, sociable: true));
    }

    [Fact]
    public void QuietIsHalf_AndLivelyDouble()
    {
        Assert.Equal(0.5f, PenPalRule.Share(MailBusy.Quiet));
        Assert.Equal(1f, PenPalRule.Share(MailBusy.Normal));
        Assert.Equal(2f, PenPalRule.Share(MailBusy.Lively));
        Assert.Equal(2 * PenPalRule.SeekChance(5, 1f), PenPalRule.SeekChance(5, 2f), 9);
        Assert.Equal(0.0, PenPalRule.SeekChance(0, 2f));
    }

    [Fact]
    public void OneOfTenPeopleLooksForAFriendAboutEveryTwoDays() => Assert.Equal(0.5, PenPalRule.SeekChance(10, 1f) * 24.0, 9);

    [Fact]
    public void AnAnswerTakesTwoToFourDays()
    {
        Assert.Equal(2.0, PenPalRule.AnswerDays(2, 4, 0.0, 1f), 6);
        Assert.Equal(4.0, PenPalRule.AnswerDays(2, 4, 1.0, 1f), 6);
    }

    // ---- Turns ----

    [Fact]
    public void ALetterGoesThereAndAnotherBack()
    {
        PenPalTurn turn = PenPalRule.Sent(PenPalTurn.Ours);
        Assert.Equal(PenPalTurn.OursOnTheWay, turn);
        Assert.Equal(turn, PenPalRule.Sent(turn));
        turn = PenPalRule.Sent(PenPalRule.Read(fromOurs: true));
        Assert.Equal(PenPalTurn.TheirsOnTheWay, turn);
        Assert.Equal(PenPalTurn.Ours, PenPalRule.Read(fromOurs: false));
    }

    [Fact]
    public void WhoeverLostALetterWritesAgain_AndNobodyElse()
    {
        Assert.Equal(PenPalTurn.Ours, PenPalRule.Lost(PenPalTurn.OursOnTheWay));
        Assert.Equal(PenPalTurn.Theirs, PenPalRule.Lost(PenPalTurn.TheirsOnTheWay));
        Assert.Equal(PenPalTurn.Ours, PenPalRule.Lost(PenPalTurn.Ours));
        Assert.Equal(PenPalTurn.Theirs, PenPalRule.Lost(PenPalTurn.Theirs));
    }

    // ---- What a letter brings ----

    [Fact]
    public void MostLettersAreOnlyLetters() => Assert.InRange(Enumerable.Range(0, 1000).Count(i => PenPalRule.Event(Dear, i / 1000.0) == PenPalEvent.News), 550, 700);

    [Fact]
    public void ALossIsAnsweredBeforeAnythingElse() => Assert.Equal(new[] { PenPalEvent.Comfort }, Over(Dear with { Grieves = true }));

    [Fact]
    public void AfterAQuarrelTheyMakeUpOrPart()
    {
        Assert.Equal(new[] { PenPalEvent.MakesUp, PenPalEvent.Parts }, Over(Dear with { Quarrelled = true, Stage = 0 }));
        Assert.Equal(new[] { PenPalEvent.MakesUp }, Over(Dear with { Quarrelled = true, Compatibility = 1f }));
    }

    [Fact]
    public void NobodyAsksToStayTwiceIn60Days_NorWithoutBeingDear_NorWhereTheyCannotCome()
    {
        Assert.Contains(PenPalEvent.Joins, Over(Dear));
        Assert.DoesNotContain(PenPalEvent.Joins, Over(Dear with { DaysSinceAsked = 59.9 }));
        Assert.Contains(PenPalEvent.Joins, Over(Dear with { DaysSinceAsked = 60.0 }));
        Assert.DoesNotContain(PenPalEvent.Joins, Over(Dear with { Stage = 2 }));
        Assert.DoesNotContain(PenPalEvent.Joins, Over(Dear with { MayJoin = false }));
        Assert.DoesNotContain(PenPalEvent.Joins, Over(Dear with { CanMeet = false }));
    }

    [Fact]
    public void GiftsAndVisitsKeepTheirDistance()
    {
        Assert.DoesNotContain(PenPalEvent.Gift, Over(Dear with { DaysSinceGift = 19.0 }));
        PenPalEvent[] lately = Over(Dear with { DaysSinceVisit = 29.0 }), far = Over(Dear with { CanMeet = false }), fresh = Over(Dear with { Stage = 0 });
        foreach (PenPalEvent[] each in new[] { lately, far, fresh })
        {
            Assert.DoesNotContain(PenPalEvent.Visits, each);
            Assert.DoesNotContain(PenPalEvent.Invites, each);
        }
        Assert.DoesNotContain(PenPalEvent.Gift, fresh);
    }

    [Fact]
    public void TwoWhoGetOnPerfectlyNeverQuarrel() => Assert.DoesNotContain(PenPalEvent.Quarrel, Over(Dear with { Compatibility = 1f }));

    // ---- How close ----

    [Fact]
    public void ASweetheartsLetterIsWorthMoreThanAnyFriends()
    {
        Assert.Equal(PenPalRule.Dearest + 1, PenPalRule.MoodStage(1, PenPalLove.Sweethearts));
        Assert.Equal(2, PenPalRule.MoodStage(2, PenPalLove.Courting));
        Assert.Equal(PenPalRule.Dearest, PenPalRule.MoodStage(9, PenPalLove.None));
    }

    [Fact]
    public void WhoKnowsEachOtherAlreadyDoesNotBeginAsStrangers()
    {
        Assert.Equal(0f, PenPalRule.FirstTrust("stranger", 0));
        Assert.True(PenPalRule.FirstTrust("healed", 0) < PenPalRule.FirstTrust("visitor", 0));
        Assert.True(PenPalRule.FirstTrust("radio", 0) < PenPalRule.FirstTrust("radio", 1));
        Assert.True(PenPalRule.FirstTrust("radio", 1) < PenPalRule.FirstTrust("radio", 2));
        Assert.True(PenPalRule.FirstTrust("family", 0) < PenPalRule.FirstTrust("partner", 0));
    }

    // ---- PG14: one far person is never shared by many of ours ----

    [Fact]
    public void OneFarPersonIsWrittenToByAFewOfOursAtMost()
    {
        Assert.True(PenPalRule.RoomForOneMore(0));
        Assert.True(PenPalRule.RoomForOneMore(PenPalRule.MostOursEach - 1));
        Assert.False(PenPalRule.RoomForOneMore(PenPalRule.MostOursEach));
        // The owner's colony had ten of its people writing to one.
        Assert.False(PenPalRule.RoomForOneMore(10));
    }

    [Fact]
    public void TwoWhoNeverWriteLoseTouchNoSoonerThanALetterIsGivenUp()
    {
        Assert.True(PenPalRule.QuietDays >= PenPalRule.GiveUpDays);
    }
}
