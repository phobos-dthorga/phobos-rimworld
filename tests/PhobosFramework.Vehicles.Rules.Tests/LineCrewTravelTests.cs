using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Crews along a line that fetch more (WL20) and that fly (WL19).</summary>
public class LineCrewTravelTests
{
    static readonly FetchNeed[] TwentyTiles = { new(1000, 50, 5000, 0.5), new(20, 1, 100, 0.6) };

    [Fact]
    public void With_room_for_all_it_brings_all() => Assert.Equal(new[] { 1000, 20 }, FetchRule.Load(TwentyTiles, 2000));

    [Fact]
    public void With_less_room_it_brings_the_same_share_of_each()
    {
        int[] load = FetchRule.Load(TwentyTiles, 256)!;
        Assert.InRange(load[0], 480, 510);
        Assert.InRange(load[1], 9, 11);
        Assert.True(load[0] * 0.5 + load[1] * 0.6 <= 256);
    }

    [Fact]
    public void It_never_brings_less_than_the_next_piece_takes()
    {
        Assert.Equal(new[] { 50, 1 }, FetchRule.Load(TwentyTiles, 25.6));
        Assert.Null(FetchRule.Load(TwentyTiles, 25));
    }

    [Fact]
    public void Home_must_have_the_next_piece_whole()
    {
        Assert.Null(FetchRule.Load(new FetchNeed[] { new(1000, 50, 5000, 0.5), new(20, 1, 0, 0.6) }, 2000));
        Assert.Equal(new[] { 120, 1 }, FetchRule.Load(new FetchNeed[] { new(1000, 50, 120, 0.5), new(20, 1, 1, 0.6) }, 2000));
        Assert.Null(FetchRule.Load(System.Array.Empty<FetchNeed>(), 2000));
    }

    [Fact]
    public void What_the_next_piece_does_not_lack_comes_along_all_the_same() =>
        Assert.Equal(new[] { 0, 20 }, FetchRule.Load(new FetchNeed[] { new(0, 0, 100, 0.5), new(20, 1, 100, 0.6) }, 2000));

    [Fact]
    public void A_faster_aircraft_takes_less_time_for_a_tile()
    {
        Assert.Equal(500, AirHopRule.TicksPerTile(2), 6);
        Assert.Equal(0, AirHopRule.TicksPerTile(0));
        Assert.True(AirHopRule.TicksPerTile(5) < AirHopRule.TicksPerTile(2));
    }

    [Fact]
    public void It_keeps_something_in_the_tank()
    {
        Assert.True(AirHopRule.Reaches(100, 25, 0.01, 500, 15));
        Assert.False(AirHopRule.Reaches(100, 25, 0.01, 500, 16));
        Assert.True(AirHopRule.Reaches(0, 0, 0, 500, 16));
    }
}
