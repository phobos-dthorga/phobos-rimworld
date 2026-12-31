using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Heavy parts, the gang that rolls them, and heavy stages (docs/development/machines-and-chemistry/heavy-lifts.md, HM240 to HM248).</summary>
public class HeavyPartRuleTests
{
    static float Rolled(int strength, int ticks) =>
        HeavyPartRule.Rolled(strength, HeavyPartRule.Gang, HeavyPartRule.MostHands, HeavyPartRule.TicksPerCell, ticks);

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Fewer_than_a_gang_move_nothing(int strength) => Assert.Equal(0f, Rolled(strength, 100000));

    [Fact]
    public void A_gang_moves_it_a_cell_in_the_written_time_and_twice_as_many_in_half()
    {
        Assert.Equal(1f, Rolled(4, HeavyPartRule.TicksPerCell), 4);
        Assert.Equal(2f, Rolled(8, HeavyPartRule.TicksPerCell), 4);
        Assert.Equal(Rolled(8, 60), Rolled(20, 60));
    }

    [Fact]
    public void The_hours_told_are_those_the_roll_takes()
    {
        float hours = HeavyPartRule.Hours(50, 4, HeavyPartRule.Gang, HeavyPartRule.MostHands, HeavyPartRule.TicksPerCell, 2500);
        Assert.Equal(50f, Rolled(4, (int)(hours * 2500)), 2);
    }

    [Fact]
    public void Only_a_heavy_stage_with_no_crane_costs_more()
    {
        Assert.Equal(4f, HeavyPartRule.PersonDays(4f, heavy: false, crane: false));
        Assert.Equal(4f, HeavyPartRule.PersonDays(4f, heavy: true, crane: true));
        Assert.Equal(10f, HeavyPartRule.PersonDays(4f, heavy: true, crane: false));
        Assert.Equal(0, HeavyPartRule.Wood(heavy: false, crane: false, begun: false));
        Assert.Equal(0, HeavyPartRule.Wood(heavy: true, crane: true, begun: false));
        Assert.Equal(HeavyPartRule.JacksWood, HeavyPartRule.Wood(heavy: true, crane: false, begun: false));
    }

    [Fact]
    public void Once_the_jacks_stand_no_more_wood_is_asked() => Assert.Equal(0, HeavyPartRule.Wood(heavy: true, crane: false, begun: true));
}
