using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The hall a travelling hoist works in (docs/development/machines-and-chemistry/heavy-lifts.md, HM250).</summary>
public class HallTrackRuleTests
{
    /// <summary>A roofed room whose inside starts at 1, 1; its walls stand round it.</summary>
    sealed class Room
    {
        readonly int wide, deep;
        public readonly HashSet<(int, int)> Doorless = new(), Pillars = new(), Open = new();

        public Room(int wide, int deep) => (this.wide, this.deep) = (wide, deep);

        bool Inside(int x, int z) => x >= 1 && x <= wide && z >= 1 && z <= deep;
        bool Wall(int x, int z) => Pillars.Contains((x, z)) || (x >= 0 && x <= wide + 1 && z >= 0 && z <= deep + 1 && !Inside(x, z) && !Doorless.Contains((x, z)));

        public CraneTrackFault Find(int x, int z, out CraneTrack track) => HallTrackRule.Find(Wall, (cx, cz) => Inside(cx, cz) && !Pillars.Contains((cx, cz)) && !Open.Contains((cx, cz)), x, z, out track);
    }

    [Fact]
    public void AHallIsFoundFromEitherOfItsWalls()
    {
        var hall = new Room(20, 9);
        foreach (int z in new[] { 1, 9 })
        {
            Assert.Equal(CraneTrackFault.None, hall.Find(7, z, out CraneTrack track));
            Assert.Equal(new CraneTrack(1, 0, true, 20, 10), track);
            Assert.True(track.HoldsAll(1, 1, 20, 9));
            Assert.False(track.Holds(1, 0));
            Assert.False(track.Holds(21, 5));
        }
        var upright = new Room(5, 12);
        Assert.Equal(CraneTrackFault.None, upright.Find(5, 4, out CraneTrack up));
        Assert.Equal(new CraneTrack(0, 1, false, 12, 6), up);
        Assert.True(up.HoldsAll(1, 1, 5, 12));
    }

    [Fact]
    public void InACornerItTakesTheLongerWay()
    {
        Assert.Equal(CraneTrackFault.None, new Room(4, 9).Find(1, 1, out CraneTrack track));
        Assert.Equal(new CraneTrack(0, 1, false, 9, 5), track);
    }

    [Theory]
    [InlineData(2, CraneTrackFault.NoSpan)]
    [InlineData(3, CraneTrackFault.None)]
    [InlineData(9, CraneTrackFault.None)]
    [InlineData(10, CraneTrackFault.NoSpan)]
    public void TheBeamSpansThreeToNine(int deep, CraneTrackFault expected) => Assert.Equal(expected, new Room(20, deep).Find(10, 1, out _));

    [Fact]
    public void ItSaysWhatIsWanting()
    {
        var hall = new Room(20, 6);
        Assert.Equal(CraneTrackFault.NoWall, hall.Find(10, 3, out _));
        hall.Open.Add((10, 1));
        Assert.Equal(CraneTrackFault.NoRoof, hall.Find(10, 1, out _));
        // A hole in the roof across the way leaves no span.
        hall.Open.Add((5, 3));
        Assert.Equal(CraneTrackFault.NoSpan, hall.Find(5, 1, out _));
        Assert.Equal(CraneTrackFault.Short, new Room(3, 2).Find(1, 1, out _));
    }

    [Fact]
    public void APillarOrAGapInTheWallEndsIt()
    {
        var hall = new Room(20, 6);
        hall.Pillars.Add((12, 3));
        Assert.Equal(CraneTrackFault.None, hall.Find(5, 1, out CraneTrack track));
        Assert.Equal(new CraneTrack(1, 0, true, 11, 7), track);
        hall.Doorless.Add((8, 7));
        hall.Find(5, 1, out track);
        Assert.Equal(7, track.Length);
    }

    [Fact]
    public void AVeryLongHallIsWorkedNearThePost()
    {
        Assert.Equal(CraneTrackFault.None, new Room(100, 6).Find(70, 1, out CraneTrack track));
        Assert.Equal(HallTrackRule.Longest, track.Length);
        Assert.True(track.Holds(70, 1));
        new Room(100, 6).Find(100, 1, out track);
        Assert.Equal(new CraneTrack(61, 0, true, HallTrackRule.Longest, 7), track);
    }

    [Fact]
    public void TwoHoistsShareAHallOnlyWhereTheirGroundMeets()
    {
        var hall = new Room(20, 9);
        hall.Find(3, 1, out CraneTrack one);
        hall.Find(15, 9, out CraneTrack two);
        Assert.True(one.Crosses(two));
        // Halls on both sides of one wall share the wall and no ground.
        Assert.False(one.Crosses(new CraneTrack(1, 10, true, 20, 10)));
        Assert.True(one.Crosses(new CraneTrack(4, 1, false, 9, 6)));
    }
}
