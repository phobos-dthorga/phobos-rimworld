using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class IffRuleTests
{
    static IffLook Quiet(GuardReply reply = GuardReply.Unanswered) => new(false, false, reply, false, false, false);

    [Fact]
    public void AFriendThatHearsAnAnswerOnGuardHoldsItsFire()
    {
        IffLook look = Quiet(GuardReply.Answered) with { Armed = true, Closing = true };
        Assert.Equal(IffVerdict.Identified, IffRule.Judge(false, look));
        Assert.False(IffRule.Fires(false, look));
    }

    [Fact]
    public void ATransponderAnsweringEveryoneNamesItToFriendAndEnemyAlike()
    {
        IffLook look = Quiet(GuardReply.NoCall) with { AnswersEveryone = true, Closing = true };
        Assert.False(IffRule.Fires(false, look));
        Assert.True(IffRule.Fires(true, look));
    }

    [Theory]
    [InlineData(GuardReply.NoCall)]
    [InlineData(GuardReply.OutOfReach)]
    [InlineData(GuardReply.Drowned)]
    [InlineData(GuardReply.Unanswered)]
    public void AFriendThatCannotNameItFiresOnlyWhenItLooksHostile(GuardReply reply)
    {
        Assert.False(IffRule.Fires(false, Quiet(reply)));
        Assert.False(IffRule.Fires(false, Quiet(reply) with { Armed = true }));
        Assert.True(IffRule.Fires(false, Quiet(reply) with { Jamming = true }));
        Assert.True(IffRule.Fires(false, Quiet(reply) with { Closing = true }));
    }

    [Fact]
    public void AnEnemyIsNeverToldByTheCrewButKnowsTheRadarItHeard()
    {
        Assert.Equal(IffVerdict.UnknownHarmless, IffRule.Judge(true, Quiet(GuardReply.KeptSilent)));
        Assert.True(IffRule.Fires(true, Quiet(GuardReply.KeptSilent) with { RadarHeard = true }));
        // An answer on guard is something a crew gives only to a friend; to an enemy it would name nobody but the enemy it is.
        Assert.False(IffRule.Identifies(true, Quiet(GuardReply.Answered)));
    }

    [Theory]
    [InlineData(BluffAgainst.Industrial, false, false, 6)]
    [InlineData(BluffAgainst.Spacer, false, false, 10)]
    [InlineData(BluffAgainst.Ultra, false, false, 14)]
    [InlineData(BluffAgainst.Industrial, true, false, 9)]
    [InlineData(BluffAgainst.Industrial, true, true, 13)]
    [InlineData(BluffAgainst.Ultra, true, true, 21)]
    public void ABluffsBarRisesWithTheEnemysLevelAndWhatContradictsTheStory(BluffAgainst against, bool armed, bool closing, int bar)
    {
        Assert.Equal(bar, IffRule.BluffBar(against, armed, closing));
    }

    [Fact]
    public void ABluffIsBelievedAtTheBarAndNotBelow()
    {
        Assert.True(IffRule.Believes(new BluffLook(6, BluffAgainst.Industrial, false, false, false)));
        Assert.False(IffRule.Believes(new BluffLook(5, BluffAgainst.Industrial, false, false, false)));
    }

    [Fact]
    public void NothingIsBelievedOnceTheAircraftIsGivenAwayOrByOneWhoCannotTalkItThrough()
    {
        Assert.False(IffRule.Believes(new BluffLook(20, BluffAgainst.Industrial, false, false, true)));
        Assert.False(IffRule.Believes(new BluffLook(-1, BluffAgainst.Industrial, false, false, false)));
        // Past the best liar's reach: an armed aircraft coming in close to an ultra-tech air defence.
        Assert.False(IffRule.Believes(new BluffLook(20, BluffAgainst.Ultra, true, true, false)));
    }

    [Fact]
    public void AnArmedAircraftLooksHostileToAnEnemyButAQuietUnarmedOneSlipsPast()
    {
        Assert.True(IffRule.Fires(true, Quiet(GuardReply.KeptSilent) with { Armed = true }));
        Assert.False(IffRule.Fires(true, Quiet(GuardReply.KeptSilent)));
        Assert.True(IffRule.Fires(true, Quiet(GuardReply.KeptSilent) with { Closing = true }));
    }

    [Fact]
    public void AnAircraftClimbingAwayFromTheTownItLeftIsNotComingInClose()
    {
        // Just off the runway, and further at each look: close, but not coming in.
        Assert.False(IffRule.ComesClose(0.0, 0.2, 1.2));
        // Holding where it is.
        Assert.False(IffRule.ComesClose(0.5, 0.5, 1.2));
        // Coming in from outside, now inside the close share.
        Assert.True(IffRule.ComesClose(2.0, 1.0, 1.2));
        // Coming nearer, but not yet close.
        Assert.False(IffRule.ComesClose(3.0, 2.0, 1.2));
    }

    [Fact]
    public void AFriendThatKeepsTheFlightOnItsListsKnowsItButAnEnemyNeverDoes()
    {
        Assert.True(IffRule.KnownFriend(false, false, true));
        Assert.True(IffRule.KnownFriend(false, true, false));
        Assert.False(IffRule.KnownFriend(false, false, false));
        Assert.False(IffRule.KnownFriend(true, true, true));
    }
}
