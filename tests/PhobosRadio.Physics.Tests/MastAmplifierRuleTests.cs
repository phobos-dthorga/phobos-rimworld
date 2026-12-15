using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class MastAmplifierRuleTests
{
    [Fact]
    public void TwoRadiosThroughThreeDecibelsNeedAboutAHundredWatts()
    {
        // 25 W each through 3 dB: about 25 W more each, at half efficiency about 50 W each.
        Assert.Equal(99.5, MastAmplifierRule.WattsNeeded(25, 3, 2), 0);
        Assert.Equal(0, MastAmplifierRule.WattsNeeded(25, 0, 2));
        Assert.Equal(0, MastAmplifierRule.WattsNeeded(25, 3, 0));
    }

    [Fact]
    public void EnoughPowerMakesUpTheWholeLoss()
    {
        Assert.Equal(0, MastAmplifierRule.LossLeftDb(25, 3, 2, 150), 6);
        Assert.Equal(0, MastAmplifierRule.LossLeftDb(25, 3, 2, 99.6), 2);
    }

    [Fact]
    public void NoPowerLeavesTheLoss()
    {
        Assert.Equal(3, MastAmplifierRule.LossLeftDb(25, 3, 2, 0));
        Assert.Equal(0, MastAmplifierRule.LossLeftDb(25, 0, 2, 0));
    }

    [Fact]
    public void HalfThePowerMakesUpHalfThePowerLost()
    {
        double left = MastAmplifierRule.LossLeftDb(25, 3, 2, MastAmplifierRule.WattsNeeded(25, 3, 2) / 2);
        // Half of the lost half put back: three quarters of the power reaches the antenna, 1.25 dB short.
        Assert.Equal(1.25, left, 2);
        Assert.True(left > 0 && left < 3);
    }
}
