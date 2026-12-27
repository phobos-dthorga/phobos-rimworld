using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>When a home's end of a telephone cable works (Radio 0.558.0; docs/development/world-lines.md, WL29).</summary>
public class CableHutRuleTests
{
    static readonly (bool, bool) Works = (false, true), Dark = (false, false), Wreck = (true, true), DarkWreck = (true, false);

    [Fact]
    public void ANewCableAsksForAHut() => Assert.Equal(CableTrouble.NoHut, CableHutRule.Trouble(new (bool, bool)[0], laidBefore: false));

    [Fact]
    public void ACableLaidBeforeAsksForNone()
    {
        Assert.Equal(CableTrouble.None, CableHutRule.Trouble(new (bool, bool)[0], laidBefore: true));
        Assert.Equal(CableTrouble.None, CableHutRule.Trouble(new[] { DarkWreck }, laidBefore: true));
    }

    [Fact]
    public void OneWorkingHutIsEnough() => Assert.Equal(CableTrouble.None, CableHutRule.Trouble(new[] { Wreck, Dark, Works }, laidBefore: false));

    [Fact]
    public void TheHutNearestToWorkingSaysWhatToDo()
    {
        Assert.Equal(CableTrouble.Wrecked, CableHutRule.Trouble(new[] { Wreck, DarkWreck }, laidBefore: false));
        Assert.Equal(CableTrouble.Dark, CableHutRule.Trouble(new[] { Dark, Wreck }, laidBefore: false));
        Assert.Equal(CableTrouble.Dark, CableHutRule.Trouble(new[] { Wreck, Dark }, laidBefore: false));
    }

    [Theory]
    [InlineData(300, false)]
    [InlineData(150, false)]
    [InlineData(149, true)]
    public void WreckedIsBelowItsShare(int hitPoints, bool wrecked) => Assert.Equal(wrecked, CableHutRule.Wrecked(hitPoints, 300, 0.5));
}
