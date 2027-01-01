using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class StackSootRuleTests
{
    [Fact]
    public void A_whole_units_smoke_grows_the_full_coat_in_its_days()
    {
        Assert.Equal(0.5, StackSootRule.Grown(0, 1, StackSootRule.FullDays / 2), 6);
        Assert.Equal(1, StackSootRule.Grown(0.9, 2, StackSootRule.FullDays), 6);
    }

    [Fact]
    public void A_scrubber_makes_it_ten_times_slower() =>
        Assert.Equal(StackSootRule.Grown(0, 1, 4), StackSootRule.Grown(0, 0.1, 40), 6);

    [Fact]
    public void A_cold_stack_grows_nothing() => Assert.Equal(0.4, StackSootRule.Grown(0.4, 0, 100), 6);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.09, 0)]
    [InlineData(0.1, 0.3)]
    [InlineData(0.3, 0.9)]
    [InlineData(1, 3)]
    public void What_it_costs_goes_by_whole_steps(double coat, double lossDb) => Assert.Equal(lossDb, StackSootRule.LossDb(coat), 6);

    [Theory]
    [InlineData(0.3, 0, true)]
    [InlineData(0.3, 0.1, false)]
    [InlineData(0.2, 0, false)]
    public void It_is_wiped_down_only_when_thick_and_cold(double coat, double smoke, bool clean) => Assert.Equal(clean, StackSootRule.ToClean(coat, smoke));

    /// <summary>HM426: what the height costs in cable, by the radio's own table: 60 m of plain coax and of half-inch hardline at 146 and 446 MHz.</summary>
    [Theory]
    [InlineData(8, 146, 4.8)]
    [InlineData(8, 446, 8.39)]
    [InlineData(2.65, 146, 1.59)]
    [InlineData(2.65, 446, 2.78)]
    public void The_cable_up_a_great_stack(double per100, double megahertz, double lossDb) => Assert.Equal(lossDb, Coax.LossDb(60, per100, 146, megahertz), 2);
}
