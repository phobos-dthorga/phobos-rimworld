using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>An answer kept about a thing is good only while the thing stands where it stood (the passive radar's fault of 28 Dec 2026).</summary>
public class KeptStandRuleTests
{
    const int OldSite = 1, NewSite = 2, FirstMap = 0;

    [Fact]
    public void AStationThatStaysKeepsItsAnswer() => Assert.True(KeptStandRule.Holds(OldSite, OldSite));

    /// <summary>The game's first map has the number 0, which must not read as "nowhere".</summary>
    [Fact]
    public void TheFirstMapIsAPlaceToo() => Assert.True(KeptStandRule.Holds(FirstMap, FirstMap));

    [Fact]
    public void AStationInTheAirOrPackedUpHasNone() => Assert.False(KeptStandRule.Holds(OldSite, KeptStandRule.Nowhere));

    [Fact]
    public void AStationThatLandedElsewhereIsWorkedOutAfresh() => Assert.False(KeptStandRule.Holds(OldSite, NewSite));

    /// <summary>An answer worked out for no place is never one to hand out, not even for a thing that is still nowhere.</summary>
    [Fact]
    public void NowhereNeverMatchesNowhere() => Assert.False(KeptStandRule.Holds(KeptStandRule.Nowhere, KeptStandRule.Nowhere));

    /// <summary>The launch itself: of three stations on a kept list, the one the gravship took goes and the others stay, in their order.</summary>
    [Fact]
    public void OnlyTheStationThatLeftGoesFromAKeptList()
    {
        var kept = new List<(string Name, int WorkedOutOn, int StandsOn)>
        {
            ("base station", OldSite, OldSite), ("terminal aboard", OldSite, KeptStandRule.Nowhere), ("second terminal", OldSite, OldSite),
        };
        kept.RemoveAll(static eye => !KeptStandRule.Holds(eye.WorkedOutOn, eye.StandsOn));
        Assert.Equal(new[] { "base station", "second terminal" }, kept.Select(static eye => eye.Name));
    }
}
