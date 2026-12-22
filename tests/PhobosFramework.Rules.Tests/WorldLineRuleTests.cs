using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What holds for anything laid across the world map (Framework 0.853.0): its wear, the work of rough ground, and what it joins.</summary>
public class WorldLineRuleTests
{
    [Fact]
    public void Age_rain_and_trees_bring_a_stretch_down_sooner()
    {
        double fresh = WorldLineRule.FallChance(0.0004, 0, 1000, false);
        Assert.Equal(0.0004, fresh, 9);
        Assert.True(WorldLineRule.FallChance(0.0004, 2, 1000, false) > fresh);
        Assert.True(WorldLineRule.FallChance(0.0004, 0, 3000, false) > fresh);
        Assert.Equal(2 * fresh, WorldLineRule.FallChance(0.0004, 0, 1000, true), 9);
        Assert.Equal(0, WorldLineRule.FallChance(0, 5, 3000, true));
        Assert.InRange(WorldLineRule.FallChance(5, 5, 9000, true), 1, 1);
    }

    [Fact]
    public void Places_on_one_line_are_one_net()
    {
        Dictionary<int, int> nets = WorldLineRule.Nets(new[] { (1, 2), (3, 2), (7, 8) });
        Assert.Equal(nets[1], nets[3]);
        Assert.NotEqual(nets[1], nets[7]);
        Assert.False(nets.ContainsKey(5));
    }

    [Fact]
    public void Rough_ground_is_more_work_and_never_less()
    {
        Assert.Equal(1, WorldLineRule.WorkFactor(0));
        Assert.Equal(1, WorldLineRule.WorkFactor(-1));
        for (int steep = 0; steep < 3; steep++) Assert.True(WorldLineRule.WorkFactor(steep + 1) > WorldLineRule.WorkFactor(steep));
    }
}
