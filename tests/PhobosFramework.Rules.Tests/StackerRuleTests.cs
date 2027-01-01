using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The stacker over a stockyard (HM254 and HM255 of docs/development/machines-and-chemistry/heavy-lifts.md).</summary>
public class StackerRuleTests
{
    static readonly (int, int, int, int) Yard = (10, 10, 17, 25);

    [Theory]
    [InlineData(18, 12, 19, 13, true)] // against its east edge
    [InlineData(8, 24, 9, 28, true)] // against its west edge, and past its end
    [InlineData(12, 26, 16, 30, true)] // at its north end
    [InlineData(18, 26, 19, 27, false)] // corner to corner
    [InlineData(19, 12, 20, 13, false)] // a cell between them
    [InlineData(16, 12, 18, 13, false)] // on it
    public void Only_what_touches_along_an_edge_stands_beside_it(int minX, int minZ, int maxX, int maxZ, bool beside)
    {
        Assert.Equal(beside, StackerRule.Beside(Yard, (minX, minZ, maxX, maxZ)));
        Assert.Equal(beside, StackerRule.Beside((minX, minZ, maxX, maxZ), Yard));
    }

    [Theory]
    [InlineData(100, 300, 25, 500, 20)]
    [InlineData(7, 300, 25, 500, 7)]
    [InlineData(100, 3, 25, 500, 3)]
    [InlineData(5, 5, 900, 500, 1)] // heavier than its load: one all the same
    [InlineData(0, 5, 25, 500, 0)]
    public void It_takes_what_is_wanted_and_there_up_to_its_load(int wanted, int there, double each, double most, int takes) =>
        Assert.Equal(takes, StackerRule.Load(wanted, there, each, most));

    [Fact]
    public void Stone_goes_by_the_crusher_and_comes_out_broken_at_the_end_that_gives()
    {
        // The wheel in the east, the crusher at the west end, the machine in the east.
        Assert.Equal((1.9, false), StackerRule.OnBelt(1.9, -3.9, 4.8, 0));
        (double half, bool broken) = StackerRule.OnBelt(1.9, -3.9, 4.8, 0.3);
        Assert.InRange(half, -3.9, 1.9);
        Assert.False(broken);
        (double end, bool crushed) = StackerRule.OnBelt(1.9, -3.9, 4.8, 1);
        Assert.Equal(4.8, end, 6);
        Assert.True(crushed);
        Assert.Equal((4.8, false), StackerRule.OnBelt(1.9, null, 4.8, 1));
    }

    [Fact]
    public void It_gives_as_near_to_a_machine_as_its_bridge_goes()
    {
        Assert.Equal((StackerRule.AlongMost, -1), StackerRule.GivesFrom(11, -3));
        Assert.Equal((-2, 1), StackerRule.GivesFrom(-2, 6));
    }
}
