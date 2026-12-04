using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Where a boat's goods are put down, whatever other mods do to water (working boats, WB45).</summary>
public class QuaysideRuleTests
{
    [Fact]
    public void GoodsGoOnTheJettyThenTheShallowsAndNeverTheDeep()
    {
        int jetty = QuaysideRule.Rank(new QuaysideCell(Walkable: true, Water: false, Deep: false, Bridged: true));
        int beach = QuaysideRule.Rank(new QuaysideCell(Walkable: true, Water: false, Deep: false, Bridged: false));
        int shallows = QuaysideRule.Rank(new QuaysideCell(Walkable: true, Water: true, Deep: false, Bridged: false));
        Assert.Equal(0, jetty);
        Assert.Equal(0, beach);
        Assert.True(shallows > jetty);
        // Deep water a swimming mod has made walkable.
        Assert.Equal(-1, QuaysideRule.Rank(new QuaysideCell(Walkable: true, Water: true, Deep: true, Bridged: false)));
        Assert.Equal(-1, QuaysideRule.Rank(new QuaysideCell(Walkable: false, Water: true, Deep: true, Bridged: false)));
    }

    [Fact]
    public void ABridgeOverTheDeepIsDry() =>
        // Some mods leave the water's own terrain beneath a bridge to be read: the bridge still decides.
        Assert.Equal(0, QuaysideRule.Rank(new QuaysideCell(Walkable: true, Water: true, Deep: true, Bridged: true)));

    [Fact]
    public void AFartherJettyBeatsNearerShallowsAndANearerJettyAFartherOne()
    {
        Assert.True(QuaysideRule.Better(0, 25, 1, 1));
        Assert.False(QuaysideRule.Better(1, 1, 0, 25));
        Assert.True(QuaysideRule.Better(0, 4, 0, 9));
        Assert.True(QuaysideRule.Better(1, 400, -1, 0));
        Assert.False(QuaysideRule.Better(-1, 0, -1, 9));
    }

    [Theory]
    [InlineData(true, false, false, true, true)]
    [InlineData(false, false, false, true, false)] // not moored
    [InlineData(true, true, false, true, false)]   // her crew is sailing her
    [InlineData(true, false, true, true, false)]   // where she belongs
    [InlineData(true, false, false, false, false)] // something is in her berth: never put back on top of it
    public void AMooredBoatThatWasMovedGoesBack(bool moored, bool underWay, bool onBerth, bool clear, bool back) =>
        Assert.Equal(back, QuaysideRule.PutBack(moored, underWay, onBerth, clear));
}
