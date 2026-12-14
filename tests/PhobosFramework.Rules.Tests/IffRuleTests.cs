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

    [Fact]
    public void AnArmedAircraftLooksHostileToAnEnemyButAQuietUnarmedOneSlipsPast()
    {
        Assert.True(IffRule.Fires(true, Quiet(GuardReply.KeptSilent) with { Armed = true }));
        Assert.False(IffRule.Fires(true, Quiet(GuardReply.KeptSilent)));
        Assert.True(IffRule.Fires(true, Quiet(GuardReply.KeptSilent) with { Closing = true }));
    }
}
