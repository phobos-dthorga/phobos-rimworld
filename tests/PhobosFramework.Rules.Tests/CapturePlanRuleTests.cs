using System;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

public class CapturePlanRuleTests
{
    [Fact]
    public void Each_section_gets_one_line_in_the_order_of_names_and_the_shared_line_is_never_one()
    {
        Assert.Equal(new[] { "a", "b" }, CapturePlanRule.Chosen(new[] { "b", "a", "b", "", CapturePlanRule.Others, new string('x', 300) }, 10));
        Assert.Equal(3, CapturePlanRule.Chosen(Enumerable.Range(0, 50).Select(n => "s" + n), 3).Count);
    }

    [Fact]
    public void Everything_together_fits_what_the_recorder_takes() =>
        Assert.True(CapturePlanRule.MostSections + CapturePlanRule.MostCounts + 10 <= 256);

    [Fact]
    public void Files_sort_by_when_they_began() =>
        Assert.Equal("20261224-170905-totals.json", CapturePlanRule.FileName(new DateTime(2026, 12, 24, 17, 9, 5), false));

    [Fact]
    public void Its_own_cost_is_a_share_of_the_time_it_ran()
    {
        Assert.Equal(0.02, CapturePlanRule.OwnShare(1000, 2, 100000), 9);
        Assert.Equal(0, CapturePlanRule.OwnShare(1000, 2, 0));
    }
}
