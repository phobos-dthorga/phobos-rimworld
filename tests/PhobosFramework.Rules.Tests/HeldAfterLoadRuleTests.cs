using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class HeldAfterLoadRuleTests
{
    [Fact]
    public void OurUnaskedNewsWaitsWhileSettling()
    {
        Assert.True(HeldAfterLoadRule.Holds(settling: true, ours: true, askedFor: false, "NegativeEvent"));
        Assert.True(HeldAfterLoadRule.Holds(settling: true, ours: true, askedFor: false, "CautionInput"));
        Assert.True(HeldAfterLoadRule.Holds(settling: true, ours: true, askedFor: false, "NeutralEvent"));
    }

    [Fact]
    public void NothingWaitsOnceSettledOrFromAnotherMod()
    {
        Assert.False(HeldAfterLoadRule.Holds(settling: false, ours: true, askedFor: false, "NegativeEvent"));
        Assert.False(HeldAfterLoadRule.Holds(settling: true, ours: false, askedFor: false, "NegativeEvent"));
    }

    [Fact]
    public void AClickAThreatOrARefusalNeverWaits()
    {
        Assert.False(HeldAfterLoadRule.Holds(settling: true, ours: true, askedFor: true, "NegativeEvent"));
        Assert.False(HeldAfterLoadRule.Holds(settling: true, ours: true, askedFor: false, "ThreatBig"));
        Assert.False(HeldAfterLoadRule.Holds(settling: true, ours: true, askedFor: false, "ThreatSmall"));
        Assert.False(HeldAfterLoadRule.Holds(settling: true, ours: true, askedFor: false, "RejectInput"));
        Assert.False(HeldAfterLoadRule.Holds(settling: true, ours: true, askedFor: false, "SilentInput"));
    }

    [Fact]
    public void OneIsShownAsItWasAndMoreAreSummedUp()
    {
        Assert.Equal(HeldRelease.Nothing, HeldAfterLoadRule.After(0));
        Assert.Equal(HeldRelease.AsItWas, HeldAfterLoadRule.After(1));
        Assert.Equal(HeldRelease.Summary, HeldAfterLoadRule.After(2));
        Assert.Equal(HeldRelease.Summary, HeldAfterLoadRule.After(40));
    }

    [Fact]
    public void TheHourCoversAVehiclesLongLook()
    {
        // A long look comes every 2000 ticks and a rare look every 250: both must come round inside the hour.
        Assert.True(HeldAfterLoadRule.SettleTicks >= 2000 + 250);
    }
}
