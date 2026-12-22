using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class SlotSearchRuleTests
{
    [Fact]
    public void The_nearest_slot_that_sees_it_is_offered_on_either_side()
    {
        Assert.Equal(20f, SlotSearchRule.Nearest(0f, 5f, 60f, static slot => slot >= 18f));
        Assert.Equal(-35f, SlotSearchRule.Nearest(0f, 5f, 60f, static slot => slot <= -31f));
    }

    [Fact]
    public void From_one_end_of_the_reach_the_other_end_is_still_tried()
    {
        Assert.Equal(-60f, SlotSearchRule.Nearest(60f, 5f, 60f, static slot => slot <= -60f));
        Assert.Equal(60f, SlotSearchRule.Nearest(-60f, 5f, 60f, static slot => slot >= 60f));
    }

    [Fact]
    public void None_in_reach_is_none_and_none_past_the_reach_is_tried()
    {
        Assert.Null(SlotSearchRule.Nearest(0f, 5f, 60f, static slot =>
        {
            Assert.InRange(slot, -60f, 60f);
            return false;
        }));
        Assert.Null(SlotSearchRule.Nearest(0f, 5f, 60f, static slot => slot > 60f));
        Assert.Null(SlotSearchRule.Nearest(0f, 0f, 60f, static _ => true));
    }

    [Fact]
    public void Of_two_as_near_the_one_closer_to_the_launch_point_is_offered()
    {
        Assert.Equal(10f, SlotSearchRule.Nearest(20f, 5f, 60f, static slot => slot is 10f or 30f));
        Assert.Equal(-10f, SlotSearchRule.Nearest(-20f, 5f, 60f, static slot => slot is -10f or -30f));
    }
}
