using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

public class StepRuleTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(2.5, 2, 0.5)]
    [InlineData(4, 3, 0)]     // past the last of three: the last
    public void One_figure_holds_the_step_and_how_far_it_is(double at, int step, double share)
    {
        Assert.Equal(step, StepRule.StepOf(at, 3));
        Assert.Equal(share, StepRule.Share(at), 9);
    }

    [Fact]
    public void Nothing_runs_until_somebody_starts_it() => Assert.Equal(0, StepRule.After(0, 5, 1, true, true, 3));

    [Fact]
    public void A_step_stands_still_while_what_it_needs_does_not_hold() => Assert.Equal(2.4, StepRule.After(2.4, 1, 2, false, true, 3));

    [Fact]
    public void A_step_whose_time_is_done_waits_for_what_ends_it_and_never_reads_as_the_next()
    {
        double at = StepRule.After(1.9, 10, 1, true, false, 3);
        Assert.Equal(1, StepRule.StepOf(at, 3));
        Assert.Equal(2, StepRule.After(at, 0.1, 1, true, true, 3));
    }

    [Fact]
    public void A_step_with_no_least_time_ends_as_soon_as_it_may() => Assert.Equal(3, StepRule.After(2, 0.1, 0, true, true, 3));

    /// <summary>A kiln: charge (an hour), heat (until 200 degrees), hold (two hours), cool (until 60), then clean, which wants water.</summary>
    [Fact]
    public void A_whole_run_goes_through_its_steps_in_order_and_cleans_its_dirt()
    {
        double at = 1, heat = 20, dirt = 0;
        bool water = false;
        var seen = new List<int>();
        for (int look = 0; look < 400 && at > 0; look++)
        {
            int step = StepRule.StepOf(at, 5);
            if (seen.Count == 0 || seen[^1] != step) seen.Add(step);
            if (step == 2) heat += 10;
            if (step == 3) dirt += 0.02;
            if (step == 4) heat -= 10;
            if (step == 5 && water) dirt = System.Math.Max(0, dirt - 0.1);
            if (look == 300) water = true;
            at = StepRule.After(at, 0.1, step is 1 ? 1 : step is 3 ? 2 : 0, step != 5 || water,
                step switch { 2 => heat >= 200, 4 => heat <= 60, 5 => dirt <= 0, _ => true }, 5);
            if (look == 299) Assert.Equal(5, StepRule.StepOf(at, 5));   // it waits for its water, however long
        }
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, seen);
        Assert.Equal(0, at);
        Assert.Equal(0, dirt);
    }
}
