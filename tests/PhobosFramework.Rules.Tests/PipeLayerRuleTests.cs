using System.Collections.Generic;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class PipeLayerRuleTests
{
    // Rocket kerosene is one substance and loads first; chemfuel is three.
    static readonly PipeGoodBeside Kerosene = new(Order: 0, Substances: 1, Takes: true, Covers: true, Gives: false);
    static readonly PipeGoodBeside Chemfuel = new(Order: 1, Substances: 3, Takes: true, Covers: true, Gives: false);

    [Fact]
    public void A_tank_of_kerosene_joins_the_narrowest_pipe_that_covers_it()
    {
        Assert.Equal(1, PipeLayerRule.HolderJoins(new[] { Chemfuel, Kerosene }, holds: true));
        // A pipe of what it does not hold all of is never joined while it holds anything.
        Assert.Equal(0, PipeLayerRule.HolderJoins(new[] { Chemfuel, Kerosene with { Covers = false } }, holds: true));
        Assert.Equal(-1, PipeLayerRule.HolderJoins(new[] { Kerosene with { Covers = false } }, holds: true));
    }

    [Fact]
    public void An_empty_tank_joins_the_pipe_with_something_to_give_else_the_first_good()
    {
        Assert.Equal(0, PipeLayerRule.HolderJoins(new[] { Kerosene, Chemfuel }, holds: false));
        Assert.Equal(1, PipeLayerRule.HolderJoins(new[] { Kerosene, Chemfuel with { Gives = true } }, holds: false));
        Assert.Equal(1, PipeLayerRule.HolderJoins(new[] { Chemfuel, Kerosene }, holds: false));
    }

    [Fact]
    public void A_tank_never_joins_a_good_it_may_not_take()
    {
        Assert.Equal(1, PipeLayerRule.HolderJoins(new[] { Kerosene with { Takes = false, Gives = true }, Chemfuel }, holds: false));
        Assert.Equal(-1, PipeLayerRule.HolderJoins(new[] { Kerosene with { Takes = false } }, holds: false));
        Assert.Equal(-1, PipeLayerRule.HolderJoins(new PipeGoodBeside[0], holds: false));
    }

    [Fact]
    public void An_old_run_carried_what_its_stores_named_else_what_its_holders_held()
    {
        Assert.Equal("hydrogen", PipeLayerRule.OldRunCarried(new HashSet<string> { "hydrogen" }, new HashSet<string> { "nitrogen" }));
        Assert.Equal("nitrogen", PipeLayerRule.OldRunCarried(new HashSet<string>(), new HashSet<string> { "nitrogen" }));
        // Two goods at once: nothing flowed, so it carried nothing.
        Assert.Null(PipeLayerRule.OldRunCarried(new HashSet<string> { "hydrogen", "ammonia" }, new HashSet<string>()));
        Assert.Null(PipeLayerRule.OldRunCarried(new HashSet<string>(), new HashSet<string>()));
    }

    [Fact]
    public void Every_good_of_every_kind_has_a_height_of_its_own_inside_one_altitude_step()
    {
        var heights = new HashSet<float>();
        // Gas, liquid, heated and heat mains (Framework 0.1027.0).
        for (int kind = 0; kind < 4; kind++)
        {
            for (int good = 0; good < PipeLayerRule.GoodsPerKind; good++)
            {
                float lift = PipeLayerRule.Lift(kind, good);
                Assert.True(lift > 0f && lift < 1f, $"kind {kind}, good {good}: {lift}");
                Assert.True(heights.Add(lift), $"kind {kind}, good {good} shares a height");
            }
        }
        // A pipe that names no good, one of the single pipes of before, lies at the layer itself, below every good.
        Assert.Equal(0f, PipeLayerRule.Lift(1, null));
        // The same good is always at the same height, so the order of two goods on a cell never changes from cell to cell.
        Assert.Equal(PipeLayerRule.Lift(1, 3), PipeLayerRule.Lift(1, 3));
    }

    [Fact]
    public void One_good_under_a_machine_lies_in_the_middle_and_several_lie_side_by_side()
    {
        Assert.Equal(0f, PipeLayerRule.LaneOffset(0, 1));
        // Kerosene and liquid oxygen under a launch silo: one each side of the middle.
        Assert.Equal(-PipeLayerRule.LaneOffset(1, 2), PipeLayerRule.LaneOffset(0, 2), 5);
        Assert.True(PipeLayerRule.LaneOffset(1, 2) > 0.05f);
        // However many, they stay within the cell.
        for (int lanes = 2; lanes <= 6; lanes++)
        {
            float spread = PipeLayerRule.LaneOffset(lanes - 1, lanes) - PipeLayerRule.LaneOffset(0, lanes);
            Assert.True(spread <= PipeLayerRule.LanesWidest + 1e-5f, $"{lanes} lanes spread {spread}");
        }
    }
}
