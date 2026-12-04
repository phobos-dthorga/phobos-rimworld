using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What kind of town a place is, and how many live there (Framework 0.446.0).</summary>
public class TownKindRuleTests
{
    static readonly string[] None = Array.Empty<string>();
    static readonly List<TownKindChoice> Kinds = new()
    {
        new TownKindChoice(0, 3, 6, new[] { "Vicus" }),
        new TownKindChoice(4, 7, 5, None),
        new TownKindChoice(4, 7, 1, new[] { "Metropolis" }),
        new TownKindChoice(4, 7, 0, new[] { "Mountain" }),
    };

    [Fact]
    public void A_plan_decides_whatever_the_level_and_however_rare()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            Assert.Equal(0, TownKindRule.Pick(seed, 4, "Vicus", Kinds));
            Assert.Equal(3, TownKindRule.Pick(seed, 4, "Mountain", Kinds));
        }
    }

    [Fact]
    public void With_no_plan_or_one_nobody_names_a_town_is_drawn_among_its_level()
    {
        foreach (string? plan in new[] { null, "", "SomebodyElses" })
        {
            var drawn = Enumerable.Range(0, 2000).Select(seed => TownKindRule.Pick(seed, 4, plan, Kinds)).ToList();
            Assert.All(drawn, static at => Assert.InRange(at, 1, 2));
            Assert.InRange(drawn.Count(static at => at == 1) / 2000.0, 0.76, 0.9);
        }
        Assert.Equal(-1, TownKindRule.Pick(1, 9, null, Kinds));
    }

    [Fact]
    public void The_same_town_is_always_the_same()
    {
        for (int seed = -20; seed < 20; seed++)
        {
            Assert.Equal(TownKindRule.Pick(seed, 5, null, Kinds), TownKindRule.Pick(seed, 5, null, Kinds));
            Assert.Equal(TownKindRule.People(seed, 900), TownKindRule.People(seed, 900));
        }
    }

    [Fact]
    public void People_are_within_a_quarter_of_the_kinds_figure_and_never_none()
    {
        var people = Enumerable.Range(0, 2000).Select(static seed => TownKindRule.People(seed, 4000)).ToList();
        Assert.All(people, static count => Assert.InRange(count, 3000, 5000));
        Assert.True(people.Max() > 4800 && people.Min() < 3200);
        Assert.All(people, static count => Assert.Equal(0, count % 10));
        Assert.Equal(10, TownKindRule.People(3, 1));
    }
}
