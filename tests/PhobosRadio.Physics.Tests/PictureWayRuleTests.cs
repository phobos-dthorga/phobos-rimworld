using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A road camera's way home (Radio 0.181.0). Node 0 is the convoy; 1 a mast with two channels, 2 a relay post with four, 3 a satellite with sixteen; 4 home.</summary>
public class PictureWayRuleTests
{
    const int Convoy = 0, Mast = 1, Post = 2, Satellite = 3, Home = 4, Nodes = 5;
    static readonly int[] Free = { 0, 2, 4, 16, 2 };

    static PictureHop Radio(double share = 1) => new(share, 2, 2);
    static PictureHop Microwave(double share = 1) => new(share, 0, 0);

    static PictureWayRule.Way Best(Dictionary<(int, int), PictureHop> hops, int[]? free = null) =>
        PictureWayRule.Best(Nodes, Home, (a, b) => hops.TryGetValue((a, b), out var hop) ? hop : PictureHop.None, node => (free ?? Free)[node], 3);

    [Fact]
    public void StraightHomeWinsATie()
    {
        var way = Best(new() { [(Convoy, Home)] = Radio(), [(Convoy, Post)] = Radio(), [(Post, Home)] = Radio() });
        Assert.Equal(new[] { Convoy, Home }, way.Path);
    }

    [Fact]
    public void AClearerWayByARelayBeatsAWeakOneStraight()
    {
        var way = Best(new() { [(Convoy, Home)] = Radio(0.5), [(Convoy, Post)] = Radio(0.9), [(Post, Home)] = Radio() });
        Assert.Equal(new[] { Convoy, Post, Home }, way.Path);
        Assert.Equal(0.9, way.Share);
    }

    /// <summary>In and out by radio takes the channels twice: a post's four do, and a mast's two do not.</summary>
    [Fact]
    public void AMastSendsItOnByMicrowaveAndNotByRadio()
    {
        Assert.False(Best(new() { [(Convoy, Mast)] = Radio(), [(Mast, Home)] = Radio() }).Found);
        Assert.True(Best(new() { [(Convoy, Mast)] = Radio(), [(Mast, Home)] = Microwave() }).Found);
        Assert.True(Best(new() { [(Convoy, Post)] = Radio(), [(Post, Home)] = Radio() }).Found);
    }

    /// <summary>A ground station's own radio hears the satellite, so its relay's channels are left alone.</summary>
    [Fact]
    public void BySatelliteAndAGroundStation()
    {
        var hops = new Dictionary<(int, int), PictureHop> { [(Convoy, Satellite)] = Radio(), [(Satellite, Mast)] = new(1, 2, 0), [(Mast, Home)] = Microwave() };
        var way = Best(hops, new[] { 0, 0, 0, 16, 0 });
        Assert.Equal(new[] { Convoy, Satellite, Mast, Home }, way.Path);
        Assert.Equal(new[] { 4, 0, 0 }, Enumerable.Range(1, 3).Select(place => PictureWayRule.ChannelsAt(way.Path, place, (a, b) => hops[(a, b)])));
    }

    [Fact]
    public void ABusyHomeStationTakesNoneByRadio()
    {
        Assert.False(Best(new() { [(Convoy, Home)] = Radio() }, new[] { 0, 2, 4, 16, 1 }).Found);
    }

    [Fact]
    public void NoWayIsLongerThanTheMostHops()
    {
        var hops = new Dictionary<(int, int), PictureHop> { [(Convoy, Post)] = Radio(), [(Post, Satellite)] = Radio(), [(Satellite, Mast)] = new(1, 2, 0), [(Mast, Home)] = Microwave() };
        Assert.False(Best(hops).Found);
    }

    [Fact]
    public void HalfAPictureTakesHalfTheWidthAndIsNeverWorthMoreThanTheWholeWidth()
    {
        const double width = 50000, snr = 15, shortfall = 6, least = 0.4;
        Assert.Equal(0.5, PictureRule.ServedNarrow(20, width, snr, shortfall, least, true));
        Assert.Equal(0, PictureRule.ServedNarrow(20, width, snr, shortfall, least, false));
        Assert.Equal(0, PictureRule.ServedNarrow(double.NegativeInfinity, width, snr, shortfall, least, true));
        for (double margin = -12; margin <= 3; margin += 0.25)
            Assert.True(PictureRule.ServedNarrow(margin, width, snr, shortfall, least, true) <= PictureRule.Served(margin, width, snr, shortfall, least, true));
    }
}
