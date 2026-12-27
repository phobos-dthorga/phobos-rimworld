using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>The narrow link between jets and the wide link home (JS14): how far each reaches, how far each is heard, and who shares with whom.</summary>
public class DataLinkRuleTests
{
    /// <summary>The F-35B's own two, as her Def gives them.</summary>
    static readonly DataLinkFigures Narrow = new(2, 18, -10, 15000, 10e6, 5, 10), Wide = new(200, 3, 3, 1060, 3e6, 6, 8);

    [Fact]
    public void The_narrow_link_reaches_about_four_tiles_and_is_heard_only_from_close_by()
    {
        Assert.InRange(DataLinkRule.ReachMetres(Narrow), 110e3, 140e3);
        Assert.InRange(DataLinkRule.HeardMetres(Narrow), 1.5e3, 3e3);
    }

    [Fact]
    public void The_wide_link_reaches_and_is_heard_past_the_horizon_of_a_jet_at_cruise()
    {
        double horizon = PathLossRule.RadioHorizonMetres(9000, 15);
        Assert.InRange(horizon, 380e3, 430e3);
        Assert.True(DataLinkRule.ReachMetres(Wide) > horizon);
        Assert.True(DataLinkRule.HeardMetres(Wide) > horizon);
    }

    [Fact]
    public void At_its_reach_a_link_has_nothing_to_spare()
    {
        Assert.Equal(0.0, DataLinkRule.SpareDb(Narrow, Narrow, DataLinkRule.ReachMetres(Narrow)), 6);
        Assert.True(DataLinkRule.SpareDb(Narrow, Narrow, 2 * DataLinkRule.ReachMetres(Narrow)) < -6.0);
    }

    [Fact]
    public void The_worse_way_decides()
    {
        DataLinkFigures weak = Wide with { Watts = 2 };
        double metres = 200e3;
        Assert.Equal(DataLinkRule.SpareDb(weak, Wide, metres), DataLinkRule.BothWaysDb(Wide, weak, metres), 6);
        Assert.Equal(DataLinkRule.BothWaysDb(weak, Wide, metres), DataLinkRule.BothWaysDb(Wide, weak, metres), 6);
    }

    [Fact]
    public void Two_kinds_never_talk() => Assert.True(double.IsNegativeInfinity(DataLinkRule.BothWaysDb(Narrow, Wide, 1000)));

    [Fact]
    public void What_a_net_knows_goes_through_as_many_as_it_takes()
    {
        // 0-1-2 in a chain, 3 alone, 4-5 a pair.
        int[] net = DataLinkRule.Nets(6, static (i, j) => (i, j) is (0, 1) or (1, 2) or (4, 5));
        Assert.Equal(new[] { 0, 0, 0, 3, 4, 4 }, net);
    }

    [Fact]
    public void Two_nets_that_meet_late_are_one()
    {
        int[] net = DataLinkRule.Nets(4, static (i, j) => (i, j) is (0, 1) or (2, 3) or (1, 3));
        Assert.Equal(new[] { 0, 0, 0, 0 }, net);
        Assert.Empty(DataLinkRule.Nets(0, static (_, _) => true));
    }
}
