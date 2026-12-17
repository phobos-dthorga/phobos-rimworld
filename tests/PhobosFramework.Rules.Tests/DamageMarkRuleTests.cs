using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DamageMarkRuleTests
{
    [Fact]
    public void AMarkShowsOnlyBelowItsShare()
    {
        Assert.False(DamageMarkRule.Shown(1, 0.5));
        Assert.False(DamageMarkRule.Shown(0.5, 0.5));
        Assert.True(DamageMarkRule.Shown(0.49, 0.5));
        Assert.True(DamageMarkRule.Shown(0, 0.5));
    }

    [Fact]
    public void AWholeThingShowsNoneEvenWithAMarkForAnyDamage()
    {
        // A mark written to show at any damage at all takes a share of 1: the whole thing still shows it not.
        Assert.False(DamageMarkRule.Shown(1, 1));
        Assert.True(DamageMarkRule.Shown(0.999, 1));
    }

    [Fact]
    public void TheSetSaysOnlyWhatChanged()
    {
        var set = new DamageMarkSet();
        Assert.False(set.Any);
        Assert.True(set.Set(1, 3, true));
        Assert.False(set.Set(1, 3, true));
        Assert.True(set.IsShown(1));
        Assert.False(set.IsShown(0));
        Assert.True(set.Any);
        Assert.True(set.Set(1, 3, false));
        Assert.False(set.Any);
    }

    [Fact]
    public void TheSetStartsAgainWhenTheMarksChangeOrItIsCleared()
    {
        var set = new DamageMarkSet();
        set.Set(0, 2, true);
        // A different number of marks (a Def changed under a save) starts from none.
        Assert.True(set.Set(0, 3, true));
        set.Clear();
        Assert.False(set.IsShown(0));
        Assert.False(set.Set(5, 3, true));
        Assert.False(set.IsShown(-1));
    }
}
