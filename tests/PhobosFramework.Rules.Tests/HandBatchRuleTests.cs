using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What a chemist's skill and standing do to a batch begun by hand, and how a neutron source's dose falls (docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC58 and FC63 to FC65).</summary>
public class HandBatchRuleTests
{
    [Theory]
    [InlineData(6, 52)]
    [InlineData(7, 58)]
    [InlineData(8, 63)]
    [InlineData(10, 75)]
    [InlineData(20, 75)]
    public void A_better_chemist_gets_more(int skill, int gives) => Assert.Equal(gives, HandBatchRule.Gives(75, HandBatchRule.Share(skill), 1));

    [Fact]
    public void A_batch_that_stands_loses_nothing_for_six_hours_and_half_in_a_day_after()
    {
        (double stood, double kept) = (0, 1);
        void For(double hours, bool stands)
        {
            for (int i = 0; i < hours * 10; i++) (stood, kept) = HandBatchRule.Stand(stood, kept, 0.1, stands);
        }
        For(5.9, true);
        Assert.Equal(1, kept);
        For(12.1, true);
        Assert.InRange(kept, 0.74, 0.76);
        // It goes on, and the next halt has its own six hours; what is lost stays lost.
        For(1, false);
        Assert.Equal(0, stood);
        For(5.9, true);
        Assert.InRange(kept, 0.74, 0.76);
        For(100, true);
        Assert.Equal(HandBatchRule.LeastKept, kept, 9);
        Assert.Equal(37, HandBatchRule.Gives(75, 1, kept));
    }

    [Theory]
    [InlineData(0, 0, 0, false)]
    [InlineData(75, 0, 0, true)]
    [InlineData(75, 74, 0, true)]
    [InlineData(75, 75, 0, false)]
    [InlineData(150, 75, 75, false)]
    public void Another_batch_is_wanted_only_below_what_is_kept(int keep, int about, int coming, bool wanted) => Assert.Equal(wanted, HandBatchRule.Wanted(keep, about, coming));

    [Fact]
    public void A_dose_falls_with_distance_and_behind_stone()
    {
        Assert.Equal(0.05, NeutronDoseRule.Grays(0.05, 1, 1, 1), 9);
        // Right on top of it is no worse than beside it.
        Assert.Equal(0.05, NeutronDoseRule.Grays(0.05, 0, 1, 1), 9);
        Assert.Equal(0.05 / 16, NeutronDoseRule.Grays(0.05, 4, 1, 1), 9);
        Assert.Equal(0, NeutronDoseRule.Grays(0.05, NeutronDoseRule.Reach + 1, 1, 1));
        Assert.True(NeutronDoseRule.Passes(NeutronScreen.Stone) < NeutronDoseRule.Shielded);
        Assert.True(NeutronDoseRule.Passes(NeutronScreen.Wood) < NeutronDoseRule.Shielded);
        Assert.True(NeutronDoseRule.Passes(NeutronScreen.Metal) > NeutronDoseRule.Shielded);
    }
}
