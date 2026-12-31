using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What forging is worth and how long it takes (docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM313 to HM318).</summary>
public class ForgingTests
{
    [Theory]
    [InlineData(0f, ForgingStep.Heating)]
    [InlineData(0.3f, ForgingStep.Pressing)]
    [InlineData(0.55f, ForgingStep.HeatingAgain)]
    [InlineData(0.99f, ForgingStep.Finishing)]
    public void A_piece_is_heated_twice_and_pressed_twice(float done, ForgingStep step) => Assert.Equal(step, ForgingRule.Step(done));

    [Fact]
    public void A_great_piece_cools_for_a_day_and_a_small_one_for_a_night()
    {
        Assert.InRange(ForgingRule.CoolingHours(25f), 8f, 12f);
        Assert.InRange(ForgingRule.CoolingHours(190f), 24f, 48f);
        Assert.True(ForgingRule.RoomInPit(999f));
        Assert.False(ForgingRule.RoomInPit(1000f));
    }

    [Fact]
    public void Skill_decides_how_good_a_forging_is_and_never_whether_it_works()
    {
        Assert.Equal(ForgeMark.Forged, ForgedRule.Of(0));
        Assert.Equal(ForgeMark.Fine, ForgedRule.Of(ForgedRule.FineSkill));
        Assert.Equal(2f / 3f, ForgedRule.Wear(ForgeMark.Forged), 4);
        Assert.Equal(1f, ForgedRule.Wear(ForgeMark.None));
    }

    [Fact]
    public void A_machine_with_one_forged_part_of_two_gains_half_as_much()
    {
        Assert.Equal(1f, ForgedRule.Wear(0, 0, 2));
        Assert.Equal((2f / 3f + 1f) / 2f, ForgedRule.Wear(1, 0, 2), 4);
        Assert.Equal(ForgedRule.FineWear, ForgedRule.Wear(0, 2, 2), 4);
        Assert.Equal(ForgedRule.FineWear, ForgedRule.Wear(5, 9, 2), 4);
        Assert.Equal(1f, ForgedRule.Wear(1, 1, 0));
    }
}
