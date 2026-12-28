using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A launcher's propellant (Framework 0.669.0; docs/development/fractional-distillation.md, FD3): it holds a launch until each store has what a launch takes.</summary>
public class LaunchPropellantRuleTests
{
    [Fact]
    public void Full_stores_launch() => Assert.Equal(-1, LaunchPropellantRule.FirstShort(new[] { 40.0, 100.0 }, new[] { 40.0, 100.0 }));

    [Fact]
    public void A_flask_rounding_short_still_launches() => Assert.Equal(-1, LaunchPropellantRule.FirstShort(new[] { 39.97, 100.0 }, new[] { 40.0, 100.0 }));

    [Fact]
    public void The_first_store_short_is_named() => Assert.Equal(1, LaunchPropellantRule.FirstShort(new[] { 40.0, 60.0 }, new[] { 40.0, 100.0 }));

    [Fact]
    public void A_store_nobody_reads_counts_as_empty() => Assert.Equal(0, LaunchPropellantRule.FirstShort(new double[0], new[] { 40.0 }));

    // Launch control's bar on a pad reads this share. Here since Framework 0.958.0, from the Radio's physics tests: the rule is the plants part's.
    [Fact]
    public void A_store_full_within_its_slack_is_full()
    {
        Assert.Equal(1f, LaunchPropellantRule.Share(new[] { 9.96 }, new[] { 10.0 }));
        Assert.Equal(0.5f, LaunchPropellantRule.Share(new[] { 5.0, 20.0 }, new[] { 10.0, 10.0 }));
        Assert.Equal(1f, LaunchPropellantRule.Share(new double[0], new double[0]));
        Assert.Equal(0f, LaunchPropellantRule.Share(new double[0], new[] { 4.0 }));
    }
}
