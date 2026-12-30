using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>How a gunship's shells find their target (GS14).</summary>
public class RangingRuleTests
{
    [Fact]
    public void The_first_shell_is_wide_and_a_measured_one_less_so()
    {
        Assert.Equal(RangingRule.Guessed, RangingRule.Accuracy(false, 0.0), 6);
        Assert.Equal(RangingRule.Measured, RangingRule.Accuracy(true, 0.0), 6);
        Assert.True(RangingRule.Measured > RangingRule.Guessed);
    }

    [Fact]
    public void A_radar_puts_the_second_shell_on_the_target()
    {
        double corrected = RangingRule.After(0.0, radarFollows: true, seenToLand: false);
        Assert.Equal(1.0, RangingRule.Accuracy(false, corrected), 6);
    }

    [Fact]
    public void By_eye_it_takes_four()
    {
        double corrected = 0.0, last = RangingRule.Accuracy(false, 0.0);
        for (int shell = 1; shell <= 4; shell++)
        {
            Assert.True(last < 1.0);
            corrected = RangingRule.After(corrected, false, true);
            double now = RangingRule.Accuracy(false, corrected);
            Assert.True(now > last);
            last = now;
        }
        Assert.Equal(1.0, last, 6);
    }

    [Fact]
    public void Nobody_sees_it_land_and_nothing_is_learned() => Assert.Equal(0.25, RangingRule.After(0.25, false, false), 6);

    [Fact]
    public void It_is_never_better_than_the_gun() => Assert.Equal(1.0, RangingRule.Accuracy(true, RangingRule.After(0.9, true, true)), 6);

    [Theory]
    [InlineData(0.0, true)]
    [InlineData(4.0, true)]
    [InlineData(4.5, false)]
    public void A_target_that_runs_is_found_again(double moved, bool holds) => Assert.Equal(holds, RangingRule.Holds(moved));
}
