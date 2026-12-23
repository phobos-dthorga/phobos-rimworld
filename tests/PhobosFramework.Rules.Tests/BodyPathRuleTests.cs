using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class BodyPathRuleTests
{
    const int Stroke = 150;
    const float Drive = 1f / 3f;

    [Fact]
    public void A_stroke_starts_forward_ends_its_drive_back_and_comes_forward_again()
    {
        Assert.Equal(0f, BodyPathRule.Along(0, Stroke, Drive), 3);
        Assert.Equal(1f, BodyPathRule.Along(50, Stroke, Drive), 3);
        Assert.Equal(0.5f, BodyPathRule.Along(100, Stroke, Drive), 3);
        Assert.Equal(0f, BodyPathRule.Along(150, Stroke, Drive), 3);
    }

    [Fact]
    public void The_drive_is_quicker_than_the_recovery_and_no_tick_jumps()
    {
        float fastestOut = 0f, fastestBack = 0f;
        for (int tick = 0; tick < Stroke; tick++)
        {
            float step = BodyPathRule.Along(tick + 1, Stroke, Drive) - BodyPathRule.Along(tick, Stroke, Drive);
            fastestOut = System.Math.Max(fastestOut, step);
            fastestBack = System.Math.Max(fastestBack, -step);
        }
        Assert.InRange(fastestOut / fastestBack, 1.9f, 2.1f);
        Assert.True(fastestOut < 0.04f, "a body never jumps between two ticks");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void With_no_stroke_the_body_stays_where_it_is(int stroke) => Assert.Equal(0f, BodyPathRule.Along(77, stroke, Drive));

    [Fact]
    public void Getting_on_goes_from_the_floor_to_the_seat_once()
    {
        Assert.Equal(0f, BodyPathRule.GettingOn(-90000, 40));
        Assert.Equal(0.5f, BodyPathRule.GettingOn(20, 40), 3);
        Assert.Equal(1f, BodyPathRule.GettingOn(5000, 40), 3);
        Assert.Equal(1f, BodyPathRule.GettingOn(0, 0));
    }
}
