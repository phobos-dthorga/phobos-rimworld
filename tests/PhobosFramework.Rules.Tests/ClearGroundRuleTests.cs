using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ClearGroundRuleTests
{
    static readonly Reach Cell = new(0, 0, 0, 0);

    [Fact]
    public void ARectangleIsClearOnlyWithEveryCellClearAndOnTheMap()
    {
        var ground = new ClearGround(10, 8, (x, z) => !(x == 4 && z == 5));
        Assert.True(ground.Clear(2, 2, new Reach(-1, -1, 1, 1)));
        Assert.False(ground.Clear(4, 5, Cell));
        Assert.False(ground.Clear(3, 4, new Reach(-1, -1, 1, 1)));
        Assert.True(ground.Clear(2, 4, new Reach(-1, -1, 1, 1)));
        Assert.False(ground.Clear(0, 2, new Reach(-1, 0, 1, 0)));
        Assert.False(ground.Clear(9, 7, new Reach(0, 0, 0, 1)));
        Assert.True(ground.Clear(9, 7, Cell));
    }

    [Fact]
    public void TheSummedTableAgreesWithCountingEveryCell()
    {
        // A fixed scatter of blocked cells, so the test is the same every time.
        bool Clear(int x, int z) => (x * 7 + z * 13) % 11 != 0;
        var ground = new ClearGround(23, 17, Clear);
        for (int x = 0; x < 23; x++)
        for (int z = 0; z < 17; z++)
        for (int w = 0; w < 4; w++)
        for (int h = 0; h < 4; h++)
        {
            bool expected = x + w < 23 && z + h < 17;
            for (int i = 0; expected && i <= w; i++)
            for (int j = 0; expected && j <= h; j++)
                expected = Clear(x + i, z + j);
            Assert.Equal(expected, ground.Clear(x, z, new Reach(0, 0, w, h)));
        }
    }

    static List<StripPlace> Find(ClearGround ground, int cells, int x, int z, bool byEnd = false, int facing = 0) =>
        StripSearchRule.Nearest(ground, new[] { Cell, Cell, Cell, Cell }, cells, x, z, byEnd, facing).ToList();

    [Fact]
    public void TheNearestStripComesFirstAndTheHeadingAskedForIsTriedFirst()
    {
        var open = new ClearGround(20, 20, (_, _) => true);
        Assert.Equal(new StripPlace(10, 10, 1), Find(open, 5, 10, 10, facing: 1)[0]);
        // Only one row is open: the strips lie along it.
        var row = new ClearGround(20, 20, (_, z) => z == 12);
        List<StripPlace> found = Find(row, 6, 10, 10);
        Assert.All(found, s => Assert.True(s.Z == 12 && s.Facing is 1 or 3));
        Assert.Equal(12, found[0].Z);
        // East from 0 to 13 and west from 19 to 6: every one of them once.
        Assert.Equal(28, found.Count);
        Assert.Equal(28, found.Distinct().Count());
    }

    [Fact]
    public void ByItsEndTheStripThatEndsNearestComesFirst()
    {
        var row = new ClearGround(20, 20, (_, z) => z == 10);
        StripPlace first = Find(row, 6, 10, 10, byEnd: true)[0];
        Assert.Equal(new StripPlace(4, 10, 1), first);
    }

    [Fact]
    public void WithNoRoomNoStripIsFound() => Assert.Empty(Find(new ClearGround(5, 5, (_, _) => true), 5, 2, 2));
}
