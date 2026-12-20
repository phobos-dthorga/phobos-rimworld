using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Whether a berth holds a hull, and when she is moored (working boats, WB16 and WB46).</summary>
public class MooringRuleTests
{
    [Theory]
    [InlineData(2, 5, 5, 2)] // Vanilla Vehicles Expanded's Trawler, lying along z
    [InlineData(5, 2, 5, 2)] // the same, lying along x
    [InlineData(9, 25, 25, 9)] // the large workboat
    public void TheLongerSideIsTheLength(int x, int z, int length, int beam) => Assert.Equal((length, beam), MooringRule.Hull(x, z));

    [Theory]
    [InlineData(5, 2, 5, 2, MooringFit.Holds)] // the Trawler at the timber post
    [InlineData(4, 2, 5, 2, MooringFit.Holds)] // the Dinghy there
    [InlineData(25, 9, 5, 2, MooringFit.TooLong)] // the workboat at the timber post: her length is named first
    [InlineData(25, 9, 11, 4, MooringFit.TooLong)] // and at the cast-iron bollard
    [InlineData(25, 9, 25, 9, MooringFit.Holds)] // at the steel bollards
    [InlineData(5, 3, 5, 2, MooringFit.TooWide)]
    public void ABerthHoldsWhatFitsIt(int length, int beam, int berthLength, int berthBeam, MooringFit fit) =>
        Assert.Equal(fit, MooringRule.Fit(length, beam, berthLength, berthBeam));

    [Theory]
    [InlineData(true, true, MooringFit.Holds, true)]
    [InlineData(false, true, MooringFit.Holds, false)] // under way through the berth
    [InlineData(true, false, MooringFit.Holds, false)] // stopped somewhere else
    [InlineData(true, true, MooringFit.TooLong, false)] // in a berth too short for her
    public void SheIsMooredOnlyStoppedInABerthThatHoldsHer(bool stopped, bool onBerth, MooringFit fit, bool moored) =>
        Assert.Equal(moored, MooringRule.Moored(stopped, onBerth, fit));

    [Fact]
    public void TwoSteelPostsWhoseBerthsTouchMakeOneBerthForHer()
    {
        // Two steel bollards (25 by 9 each), 25 cells apart on one jetty: one berth of 50 by 9, which holds her 45 by 9.
        var spans = new[] { new BerthSpan(1, 0, 24, 9), new BerthSpan(1, 25, 49, 9) };
        var groups = MooringRule.Join(spans);
        Assert.Single(groups);
        Assert.Equal((50, 9), MooringRule.Joined(spans, groups[0]));
        Assert.Equal(MooringFit.Holds, MooringRule.Fit(45, 9, 50, 9));
    }

    [Fact]
    public void AGapBetweenBerthsKeepsThemApart()
    {
        var spans = new[] { new BerthSpan(1, 0, 24, 9), new BerthSpan(1, 26, 50, 9) };
        Assert.Equal(2, MooringRule.Join(spans).Count);
    }

    [Fact]
    public void PostsOnAnotherLineNeverJoin()
    {
        // Facing another way, or a row further out on the jetty: a different line.
        var spans = new[] { new BerthSpan(1, 0, 24, 9), new BerthSpan(2, 10, 34, 9) };
        Assert.Equal(2, MooringRule.Join(spans).Count);
    }

    [Fact]
    public void AJoinedBerthIsAsWideAsItsNarrowestPost()
    {
        // A cast-iron bollard (11 by 4) between two steel ones overlaps both: the berth runs their whole length, but only 4 wide.
        var spans = new[] { new BerthSpan(7, 30, 54, 9), new BerthSpan(7, 0, 24, 9), new BerthSpan(7, 20, 30, 4) };
        var groups = MooringRule.Join(spans);
        Assert.Single(groups);
        Assert.Equal(new[] { 1, 2, 0 }, groups[0]);
        Assert.Equal((55, 4), MooringRule.Joined(spans, groups[0]));
    }

    [Fact]
    public void APostAloneIsABerthOfItsOwn()
    {
        var spans = new[] { new BerthSpan(3, 4, 8, 2) };
        var groups = MooringRule.Join(spans);
        Assert.Single(groups);
        Assert.Equal((5, 2), MooringRule.Joined(spans, groups[0]));
    }
}
