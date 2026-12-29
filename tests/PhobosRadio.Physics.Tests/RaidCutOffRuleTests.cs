using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class RaidCutOffRuleTests
{
    static RaidCutOff Of(double share, bool plan, bool flees = true) => RaidCutOffRule.Of(share, plan, flees, 0.85, 0.4);

    [Theory]
    // A colony that can take it: the call home is all they lose.
    [InlineData(1.25, true, false, false)]
    [InlineData(0.85, false, false, false)]
    // In between: their plan, or with none, their will to go on.
    [InlineData(0.6, true, true, false)]
    [InlineData(0.6, false, false, true)]
    // One that has fared badly: both.
    [InlineData(0.1, true, true, true)]
    [InlineData(0.0, false, false, true)]
    public void TheStorytellersSayDecides(double share, bool plan, bool planLost, bool sooner) => Assert.Equal(new RaidCutOff(planLost, sooner), Of(share, plan));

    [Fact]
    public void ThoseWhoNeverRunDoNotGiveUpSooner()
    {
        Assert.Equal(new RaidCutOff(true, false), Of(0.0, true, flees: false));
        Assert.Equal(default, Of(0.6, false, flees: false));
    }

    [Fact]
    public void TheyRunATenthSooner()
    {
        Assert.False(RaidCutOffRule.RunsNow(10, 3, 0.5, 0.1));
        Assert.True(RaidCutOffRule.RunsNow(10, 4, 0.5, 0.1));
        Assert.False(RaidCutOffRule.RunsNow(10, 4, 0.5, 0.0));
        // Never before anybody is lost, whatever the figures.
        Assert.False(RaidCutOffRule.RunsNow(10, 0, 0.1, 0.5));
        Assert.False(RaidCutOffRule.RunsNow(0, 0, 0.5, 0.1));
    }
}
