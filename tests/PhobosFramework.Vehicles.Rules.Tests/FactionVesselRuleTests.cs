using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Who keeps a vessel, where, how well it is built, and where she berths on a map (slice sub-s11).</summary>
public class FactionVesselRuleTests
{
    const int Neolithic = 2, Medieval = 3, Industrial = 4, Spacer = 5, Ultra = 6;
    static readonly VesselGradeFigures F = new(2, 2, 3);

    [Fact]
    public void AnIndustrialFactionWithACoastKeepsOne() =>
        Assert.True(FactionVesselRule.Keeps(Industrial, Industrial, player: false, hidden: false, defeated: false, humanlike: true, coastTown: true));

    [Theory]
    [InlineData(Neolithic)]
    [InlineData(Medieval)]
    public void TribesAndMedievalFactionsNever(int tech) =>
        Assert.False(FactionVesselRule.Keeps(tech, Industrial, false, false, false, true, true));

    [Fact]
    public void NotWithoutACoastTown() => Assert.False(FactionVesselRule.Keeps(Spacer, Industrial, false, false, false, true, coastTown: false));

    [Fact]
    public void NeverThePlayersHiddenBeatenOrBeasts()
    {
        Assert.False(FactionVesselRule.Keeps(Industrial, Industrial, player: true, false, false, true, true));
        Assert.False(FactionVesselRule.Keeps(Industrial, Industrial, false, hidden: true, false, true, true));
        Assert.False(FactionVesselRule.Keeps(Industrial, Industrial, false, false, defeated: true, true, true));
        Assert.False(FactionVesselRule.Keeps(Ultra, Industrial, false, false, false, humanlike: false, true));
    }

    [Theory]
    [InlineData(2, 0, 4, 0.5)]
    [InlineData(0, 3, 3, -1)]
    [InlineData(1, 1, 5, 0)]
    [InlineData(0, 0, 0, 0)]
    public void FortuneIsBoomLessHardTimesAsAShare(int boom, int hard, int towns, double expected) =>
        Assert.Equal(expected, FactionVesselRule.Fortune(boom, hard, towns), 6);

    [Fact]
    public void AnOrdinaryIndustrialYardGivesHerClassFigure() => Assert.Equal(0, FactionVesselRule.QuietDecibels(Industrial, Industrial, 0, F), 6);

    [Fact]
    public void RicherIsQuieterAndPoorerLouder()
    {
        Assert.Equal(3, FactionVesselRule.QuietDecibels(Industrial, Industrial, 1, F), 6);
        Assert.Equal(-3, FactionVesselRule.QuietDecibels(Industrial, Industrial, -1, F), 6);
        Assert.Equal(-1.5, FactionVesselRule.QuietDecibels(Industrial, Industrial, -0.5, F), 6);
    }

    [Fact]
    public void AdvancedMakersAreQuieterUpToTheMostSteps()
    {
        Assert.Equal(2, FactionVesselRule.QuietDecibels(Spacer, Industrial, 0, F), 6);
        Assert.Equal(4, FactionVesselRule.QuietDecibels(Ultra, Industrial, 0, F), 6);
        Assert.Equal(4, FactionVesselRule.QuietDecibels(Ultra + 1, Industrial, 0, F), 6);
        Assert.Equal(7, FactionVesselRule.QuietDecibels(Ultra, Industrial, 5, F), 6); // fortune is held to 1
    }

    [Fact]
    public void ReplacedOnceTheBuildsDaysHavePassed()
    {
        Assert.False(FactionVesselRule.Rebuilt(-1, 1_000_000, 100));
        Assert.False(FactionVesselRule.Rebuilt(1000, 1099, 100));
        Assert.True(FactionVesselRule.Rebuilt(1000, 1100, 100));
    }

    [Fact]
    public void HomeIsTheLargestCoastTownAndStaysPut()
    {
        var towns = new[] { (Id: 7, People: 300), (Id: 3, People: 900), (Id: 5, People: 900) };
        Assert.Equal(3, FactionVesselRule.Home(towns));
        Assert.Equal(7, FactionVesselRule.Home(towns, current: 7));
        Assert.Equal(3, FactionVesselRule.Home(towns, current: 99)); // her town is gone or no longer theirs
        Assert.Equal(-1, FactionVesselRule.Home(System.Array.Empty<(int, int)>()));
    }

    /// <summary>A grid from rows of text, the first row at the bottom: '.' open water, '#' land.</summary>
    static (bool[] open, int width, int height) Grid(params string[] rows)
    {
        int width = rows[0].Length, height = rows.Length;
        var open = new bool[width * height];
        for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++) open[z * width + x] = rows[z][x] == '.';
        return (open, width, height);
    }

    [Fact]
    public void TheSumsCountOpenCellsInAnyRectangle()
    {
        var (open, w, h) = Grid("#...", "..#.", "....");
        int[] sums = BerthSpotRule.Sums(open, w, h);
        Assert.Equal(10, BerthSpotRule.OpenIn(sums, w, 0, 0, 4, 3));
        Assert.Equal(3, BerthSpotRule.OpenIn(sums, w, 1, 0, 3, 1));
        Assert.Equal(3, BerthSpotRule.OpenIn(sums, w, 1, 1, 2, 2));
    }

    [Fact]
    public void SheLiesAlongTheOnlyWaterLongEnough()
    {
        // A channel 3 high along x, land above and below: a hull 1 wide and 5 long lies along x with a margin of 1.
        var (open, w, h) = Grid("########", "........", "........", "........", "########");
        BerthSpot? spot = BerthSpotRule.Nearest(open, w, h, beam: 1, length: 5, targetX: 0, targetZ: 0, margin: 1);
        Assert.NotNull(spot);
        Assert.True(spot!.Value.AlongX);
        Assert.Equal(2, spot.Value.MinZ);
        Assert.Equal(5, spot.Value.Width);
        Assert.Equal(1, spot.Value.Height);
        Assert.Equal(1, spot.Value.MinX); // the margin keeps her off the map's edge
    }

    [Fact]
    public void TheNearestSpotToTheTownWins()
    {
        var (open, w, h) = Grid("..........", "..........", "..........", "..........", "..........", "..........");
        BerthSpot? spot = BerthSpotRule.Nearest(open, w, h, beam: 1, length: 3, targetX: 8, targetZ: 4, margin: 0);
        Assert.Equal(8, spot!.Value.CentreX);
        Assert.Equal(4, spot.Value.CentreZ);
        Assert.False(spot.Value.AlongX); // along z first among equals
    }

    [Fact]
    public void NoSpotWhereTheWaterIsTooSmall()
    {
        var (open, w, h) = Grid("....", "....", "....");
        Assert.Null(BerthSpotRule.Nearest(open, w, h, beam: 1, length: 5, targetX: 1, targetZ: 1, margin: 0));
        Assert.Null(BerthSpotRule.Nearest(open, w, h, beam: 1, length: 3, targetX: 1, targetZ: 1, margin: 1));
        var (blocked, bw, bh) = Grid(".....", "..#..", ".....");
        Assert.Null(BerthSpotRule.Nearest(blocked, bw, bh, beam: 3, length: 5, targetX: 2, targetZ: 1, margin: 0));
    }
}
