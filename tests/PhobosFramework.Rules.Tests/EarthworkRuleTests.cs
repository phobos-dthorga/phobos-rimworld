using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class EarthworkRuleTests
{
    // A 20 by 20 grid with a bund ringing the square from (5,5) to (11,11): its inside runs from 6 to 10.
    static bool Ring(GridCell c) => (c.X == 5 || c.X == 11) && c.Z >= 5 && c.Z <= 11 || (c.Z == 5 || c.Z == 11) && c.X >= 5 && c.X <= 11;

    [Fact]
    public void AClosedBundHoldsEveryCellInsideIt()
    {
        Assert.True(EarthworkRule.Held(20, 20, new[] { new GridCell(8, 8) }, Ring, EarthworkRule.MostCellsHeld, out List<GridCell> inside));
        Assert.Equal(25, inside.Count);
        Assert.All(inside, c => Assert.InRange(c.X, 6, 10));
    }

    [Fact]
    public void AGapInTheBundLetsItOut()
    {
        bool Gapped(GridCell c) => Ring(c) && c != new GridCell(5, 8);
        Assert.False(EarthworkRule.Held(20, 20, new[] { new GridCell(8, 8) }, Gapped, EarthworkRule.MostCellsHeld, out List<GridCell> inside));
        Assert.Empty(inside);
    }

    [Fact]
    public void LiquidNeverSlipsThroughACornerAsTheGamesRoomsAreJoined()
    {
        // A bund drawn as a diamond of single cells touching only at their corners still holds: liquid runs side to side.
        var diamond = new HashSet<GridCell>();
        for (int i = 0; i <= 4; i++)
        {
            diamond.Add(new GridCell(10 + i, 6 + i));
            diamond.Add(new GridCell(10 - i, 6 + i));
            diamond.Add(new GridCell(10 + i, 14 - i));
            diamond.Add(new GridCell(10 - i, 14 - i));
        }
        Assert.True(EarthworkRule.Held(20, 20, new[] { new GridCell(10, 10) }, diamond.Contains, EarthworkRule.MostCellsHeld, out _));
    }

    [Fact]
    public void TooMuchGroundOrTheMapsEdgeIsNoBund()
    {
        // Held, but wider than the limit allows.
        Assert.False(EarthworkRule.Held(20, 20, new[] { new GridCell(8, 8) }, Ring, 10, out _));
        // Nothing holding at all: it runs to the edge.
        Assert.False(EarthworkRule.Held(20, 20, new[] { new GridCell(8, 8) }, _ => false, 10000, out _));
    }

    [Fact]
    public void TheTanksOwnCellsAreNotGround()
    {
        // The start ring round a tank at (8,8): the tank's own cell holds, and is not counted inside.
        bool RingOrTank(GridCell c) => Ring(c) || c == new GridCell(8, 8);
        var start = new[] { new GridCell(8, 8), new GridCell(7, 8), new GridCell(9, 8) };
        Assert.True(EarthworkRule.Held(20, 20, start, RingOrTank, EarthworkRule.MostCellsHeld, out List<GridCell> inside));
        Assert.Equal(24, inside.Count);
        Assert.DoesNotContain(new GridCell(8, 8), inside);
    }

    [Fact]
    public void AFiringPositionIsOpenBehindAndBankedOnTheOtherThreeSides()
    {
        // A 3 by 4 vehicle facing north: the pit is its 12 cells; the bank is the ring less the row behind (z = -1).
        EarthworkRule.FiringPosition(0, 0, 2, 3, 0, out List<GridCell> pit, out List<GridCell> bank);
        Assert.Equal(12, pit.Count);
        Assert.Equal(4 + 5 + 4, bank.Count);
        Assert.DoesNotContain(bank, c => c.Z == -1);
        Assert.Contains(new GridCell(-1, 4), bank);
        Assert.Contains(new GridCell(3, 0), bank);
        // Facing east, the open side is the west.
        EarthworkRule.FiringPosition(0, 0, 2, 3, 1, out _, out List<GridCell> east);
        Assert.DoesNotContain(east, c => c.X == -1);
        Assert.Contains(east, c => c.Z == -1);
        Assert.Equal(east.Count, east.Distinct().Count());
    }
}
