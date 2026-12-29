using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>The heaviest an aircraft is built to be (Framework 0.995.0).</summary>
public class TakeoffWeightRuleTests
{
    [Fact]
    public void A_published_figure_is_the_heaviest_whatever_the_rest_adds_up_to() =>
        Assert.Equal(12000, TakeoffWeightRule.Heaviest(12000, 8500, 250, 40, 1500, 180, 700));

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(0)]
    public void Without_one_everything_it_can_carry_counts(double given) =>
        Assert.Equal(8500 + 250 + 40 + 1500 + 180 + 700, TakeoffWeightRule.Heaviest(given, 8500, 250, 40, 1500, 180, 700));

    [Fact]
    public void An_armed_and_crewed_helicopter_with_no_figure_is_never_past_its_heaviest()
    {
        double rounds = TakeoffWeightRule.RoundsKg(300, 0.8, 1) + TakeoffWeightRule.RoundsKg(16, 47, 1), crew = 2 * 60;
        double heaviest = TakeoffWeightRule.Heaviest(double.NaN, 5000, 120, 0, 900, crew, rounds);
        Assert.True(5000 + 120 + 900 + crew + rounds <= heaviest);
    }

    [Fact]
    public void A_fitted_kit_takes_from_the_cargo_and_leaves_the_heaviest_alone() =>
        Assert.Equal(TakeoffWeightRule.Heaviest(double.NaN, 5000, 500, 0, 900, 0, 0), TakeoffWeightRule.Heaviest(double.NaN, 5000, 380, 120, 900, 0, 0));

    [Fact]
    public void Rounds_weigh_by_the_goods_they_take()
    {
        Assert.Equal(0, TakeoffWeightRule.RoundsKg(0, 5, 1));
        Assert.Equal(60, TakeoffWeightRule.RoundsKg(120, 0.5, 1), 6);
        Assert.Equal(15, TakeoffWeightRule.RoundsKg(300, 0.5, 0.1), 6);
        // A gun whose author left the figure at nothing: a hundredth of a good a round.
        Assert.Equal(1.5, TakeoffWeightRule.RoundsKg(300, 0.5, 0), 6);
    }
}
