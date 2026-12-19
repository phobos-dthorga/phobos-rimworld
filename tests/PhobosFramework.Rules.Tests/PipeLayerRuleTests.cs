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
}
