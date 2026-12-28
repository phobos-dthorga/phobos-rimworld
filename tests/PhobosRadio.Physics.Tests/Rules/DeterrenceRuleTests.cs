using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What a missile boat at sea makes of one side's wish for war (WM8 to WM14 in docs/development/strategic-submarine-world.md).</summary>
public class DeterrenceRuleTests
{
    static readonly WarFigures F = new();

    [Theory]
    // At sea, known and not found: she deters, whether they know what is in her tubes or not.
    [InlineData(true, true, false, LoadsKnown.Unknown, true, DeterrentState.Holds)]
    [InlineData(true, true, false, LoadsKnown.Plain, true, DeterrentState.Holds)]
    [InlineData(true, true, false, LoadsKnown.Nuclear, true, DeterrentState.Holds)]
    // Found, she deters nobody; and neither does a boat they know is empty, found or not.
    [InlineData(true, true, true, LoadsKnown.Unknown, true, DeterrentState.Found)]
    [InlineData(true, true, false, LoadsKnown.None, true, DeterrentState.Empty)]
    [InlineData(true, true, true, LoadsKnown.None, true, DeterrentState.Empty)]
    // At home, unknown to them, or with no town of theirs in reach: nothing at all.
    [InlineData(false, true, false, LoadsKnown.Nuclear, true, DeterrentState.None)]
    [InlineData(true, false, false, LoadsKnown.Nuclear, true, DeterrentState.None)]
    [InlineData(true, true, false, LoadsKnown.Nuclear, false, DeterrentState.None)]
    public void ABoatDetersOnlyAtSeaKnownAndNotFound(bool atSea, bool known, bool found, LoadsKnown loads, bool inReach, DeterrentState state) =>
        Assert.Equal(state, DeterrenceRule.One(atSea, known, found, loads, inReach));

    [Theory]
    [InlineData(DeterrentState.Found, DeterrentState.Holds, DeterrentState.Holds)]
    [InlineData(DeterrentState.Holds, DeterrentState.None, DeterrentState.Holds)]
    [InlineData(DeterrentState.Empty, DeterrentState.Found, DeterrentState.Found)]
    [InlineData(DeterrentState.None, DeterrentState.Empty, DeterrentState.Empty)]
    [InlineData(DeterrentState.None, DeterrentState.None, DeterrentState.None)]
    public void ASecondBoatClosesTheFirstOnesGaps(DeterrentState a, DeterrentState b, DeterrentState together)
    {
        Assert.Equal(together, DeterrenceRule.Together(a, b));
        Assert.Equal(together, DeterrenceRule.Together(b, a));
    }

    [Fact]
    public void AKnownBoatWorriesThemWhereverSheIsAndAnEmptyOneHalfAsMuch()
    {
        Assert.Equal(1.0, DeterrenceRule.Worry(known: true, LoadsKnown.Unknown, inReach: true));
        Assert.Equal(1.0, DeterrenceRule.Worry(known: true, LoadsKnown.Nuclear, inReach: true));
        Assert.Equal(0.5, DeterrenceRule.Worry(known: true, LoadsKnown.None, inReach: true));
        Assert.Equal(0.0, DeterrenceRule.Worry(known: false, LoadsKnown.Unknown, inReach: true));
        Assert.Equal(0.0, DeterrenceRule.Worry(known: true, LoadsKnown.Unknown, inReach: false));
    }

    [Fact]
    public void ADeterredSideNeedsTwiceTheStrength()
    {
        Assert.Equal(1.25, DeterrenceRule.Margin(false, F), 5);
        Assert.Equal(2.0, DeterrenceRule.Margin(true, F), 5);
        // A figure set below the ordinary one never makes a war easier.
        Assert.Equal(1.25, DeterrenceRule.Margin(true, new WarFigures { deterredHopeMargin = 1f }), 5);
    }
}
