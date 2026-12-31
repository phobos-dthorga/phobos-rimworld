using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>The basin to turn in and the way out to the map's edge (working boats, WB16).</summary>
public class WaterwayRuleTests
{
    /// <summary>A grid from rows of text, the first row at the bottom: '.' open water, '#' land or a jetty.</summary>
    static (bool[] open, int width, int height) Grid(params string[] rows)
    {
        int width = rows[0].Length, height = rows.Length;
        var open = new bool[width * height];
        for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++) open[z * width + x] = rows[z][x] == '.';
        return (open, width, height);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)] // a Trawler's beam needs a clear square of 3
    [InlineData(5, 3)] // her length, to turn
    [InlineData(25, 13)] // the large workboat
    public void TheClearanceForAWidth(int width, int need) => Assert.Equal(need, WaterwayRule.Needed(width));

    [Fact]
    public void ClearanceCountsStepsFromTheNearestClosedCell()
    {
        var (open, w, h) = Grid("#....", ".....", ".....");
        int[] c = WaterwayRule.Clearance(open, w, h);
        Assert.Equal(0, c[0]);
        Assert.Equal(1, c[1]);
        Assert.Equal(2, c[2]);
        Assert.Equal(2, c[2 * w + 2]); // diagonal steps count as one
    }

    [Fact]
    public void OpenWaterWithNothingClosedIsUnbounded()
    {
        var (open, w, h) = Grid("...", "...");
        Assert.All(WaterwayRule.Clearance(open, w, h), c => Assert.Equal(WaterwayRule.Unbounded, c));
    }

    [Fact]
    public void ANarrowGapLetsAThinHullOutButNotAWideOne()
    {
        // A basin closed by a breakwater with a one-cell gap at the top.
        var (open, w, h) = Grid(
            "#######",
            "#.....#",
            "#.....#",
            "#.....#",
            "###.###");
        int[] c = WaterwayRule.Clearance(open, w, h);
        int start = 2 * w + 3;
        var thin = WaterwayRule.WayOut(c, w, h, new[] { start }, WaterwayRule.Needed(1));
        Assert.NotNull(thin);
        Assert.Equal(start, thin![0]);
        Assert.Equal(4 * w + 3, thin.Last()); // through the gap, to the edge
        Assert.Null(WaterwayRule.WayOut(c, w, h, new[] { start }, WaterwayRule.Needed(2)));
    }

    /// <summary>A dock's gate is closed cells, so the row against it never has room for a hull: the way out starts as far out as her beam needs.</summary>
    [Fact]
    public void AWayOutStartsClearOfTheGateNotAgainstIt()
    {
        var (open, w, h) = Grid(Enumerable.Repeat(".............", 12).Prepend("#############").ToArray());
        int[] clearance = WaterwayRule.Clearance(open, w, h);
        int need = WaterwayRule.Needed(9);
        Assert.Null(WaterwayRule.WayOut(clearance, w, h, Enumerable.Range(w + 1, 11), need));
        Assert.NotNull(WaterwayRule.WayOut(clearance, w, h, Enumerable.Range(1, need).SelectMany(row => Enumerable.Range(row * w + 1, 11)), need));
    }

    [Fact]
    public void APennedBoatHasNoWayOut()
    {
        var (open, w, h) = Grid("#####", "#...#", "#####");
        int[] c = WaterwayRule.Clearance(open, w, h);
        Assert.Null(WaterwayRule.WayOut(c, w, h, new[] { w + 2 }, 1));
    }

    [Fact]
    public void TheBasinIsTheNearestRoomToTurn()
    {
        // A channel two wide opening into wide water on the right.
        var (open, w, h) = Grid(
            "##########",
            "........##",
            "..........",
            "..........",
            "..........",
            "..........",
            "##########");
        int[] c = WaterwayRule.Clearance(open, w, h);
        int basin = WaterwayRule.Basin(c, w, h, new[] { 1 * w + 0 }, 1, WaterwayRule.Needed(5));
        Assert.True(basin >= 0);
        Assert.True(c[basin] >= 3);
        Assert.Equal(-1, WaterwayRule.Basin(c, w, h, new[] { 1 * w + 0 }, 1, WaterwayRule.Needed(9)));
    }
}
