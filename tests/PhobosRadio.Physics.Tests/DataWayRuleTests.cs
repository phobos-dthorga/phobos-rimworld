using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Data sent on from relay to relay (Radio 0.174.0; docs/development/radio-data-links.md, DL27).</summary>
public class DataWayRuleTests
{
    /// <summary>The fastest way from node 0 to the last node, where each pair's speeds are given; any pair not given has no link.</summary>
    static RelayRule.Chain Fastest(int nodes, Dictionary<(int, int), (double There, double Back)> speeds) =>
        RelayRule.Best(nodes, 0, i => i == nodes - 1, _ => true, (a, b) => speeds.TryGetValue((System.Math.Min(a, b), System.Math.Max(a, b)), out var s)
            ? DataWayRule.Hop(s.There, s.Back) : null, 3);

    [Fact]
    public void AHopIsWorthItsSlowerWay()
    {
        Assert.Equal(9_000, DataWayRule.Hop(48_000, 9_000));
        Assert.Equal(9_000, DataWayRule.Hop(9_000, 48_000));
        Assert.Null(DataWayRule.Hop(48_000, 0));
        Assert.Null(DataWayRule.Hop(48_000, DataWayRule.LeastBps - 1));
    }

    [Fact]
    public void AWayRunsAtItsSlowestHop()
    {
        RelayRule.Chain way = Fastest(4, new() { [(0, 1)] = (48_000, 48_000), [(1, 2)] = (12_000, 20_000), [(2, 3)] = (48_000, 30_000) });
        Assert.Equal(2, way.Relays);
        Assert.Equal(12_000, way.WorstMarginDb);
    }

    [Fact]
    public void ARelayIsUsedOnlyWhereItIsFaster()
    {
        // A weak straight link against two strong hops; then one as fast straight, which keeps to the fewer hops.
        Assert.Equal(1, Fastest(3, new() { [(0, 2)] = (2_000, 2_000), [(0, 1)] = (48_000, 48_000), [(1, 2)] = (40_000, 40_000) }).Relays);
        Assert.Equal(0, Fastest(3, new() { [(0, 2)] = (48_000, 48_000), [(0, 1)] = (48_000, 48_000), [(1, 2)] = (48_000, 48_000) }).Relays);
    }

    [Fact]
    public void CallsComeFirstAtEveryPlaceOnTheWay()
    {
        var free = new DataRoom(2, 1);
        var pauses = new DataRoom(1, 0.6);
        Assert.Equal(1, DataWayRule.Share(free, DataRoom.Unlimited, relaysHaveRoom: true));
        Assert.Equal(0.6, DataWayRule.Share(free, pauses, relaysHaveRoom: true));
        Assert.Equal(0, DataWayRule.Share(DataRoom.None, free, relaysHaveRoom: true));
        Assert.Equal(0, DataWayRule.Share(free, free, relaysHaveRoom: false));
    }

    [Fact]
    public void ThePieceGoesByWhicheverIsSooner()
    {
        Assert.True(DataWayRule.ByRadio(false, 100, 200));
        Assert.False(DataWayRule.ByRadio(false, 300, 200));
        Assert.False(DataWayRule.ByRadio(true, 300, 200));
        Assert.True(DataWayRule.ByRadio(false, 300, null));
        Assert.False(DataWayRule.ByRadio(false, null, 200));
        // Out of touch: it waits where it is unless a satellite would take it; and one never begun has no way at all.
        Assert.True(DataWayRule.ByRadio(true, null, null));
        Assert.False(DataWayRule.ByRadio(true, null, 200));
        Assert.False(DataWayRule.ByRadio(false, null, null));
    }

    /// <summary>A data relay is the relay's own radio with a data modem, and nothing else changed: its reach must not depend on being fitted.</summary>
    [Theory]
    [InlineData("Relays.xml", "PhobosRadio_RelayUnit", "PhobosRadio_DataRelayUnit")]
    [InlineData("RelayPost.xml", "PhobosRadio_RelayPostUnit", "PhobosRadio_DataRelayPostUnit")]
    public void ADataRelayIsTheSameRadioWithAModem(string file, string plain, string data)
    {
        XElement defs = ShippedDefs.Load("Common", "Defs", "Radio", file);
        Dictionary<string, string> Radio(string name) => ShippedDefs.Def(defs, name).Element("comps")!.Element("li")!.Elements()
            .ToDictionary(e => e.Name.LocalName, e => string.Concat(e.Nodes().OfType<XElement>().Select(li => li.Value + ";")) + (e.HasElements ? "" : e.Value));
        Dictionary<string, string> before = Radio(plain), after = Radio(data);
        Assert.Equal("true", before["relayOnly"]);
        Assert.False(after.ContainsKey("relayOnly"));
        Assert.Equal("PhobosRadio_DataNarrow;", after["modems"]);
        before.Remove("relayOnly");
        after.Remove("modems");
        Assert.Equal(before.OrderBy(p => p.Key), after.OrderBy(p => p.Key));
    }

    /// <summary>A far ground station (Radio 0.179.0) can talk to every mail satellite: its radio has each one's bands and modems.</summary>
    [Fact]
    public void AGroundStationHasEveryMailSatellitesBandsAndModems()
    {
        HashSet<string> List(XElement defs, string name, string list) =>
            ShippedDefs.Def(defs, name).Element("comps")!.Element("li")!.Element(list)!.Elements("li").Select(li => li.Value).ToHashSet();
        XElement ground = ShippedDefs.Load("Common", "Defs", "Radio", "Relays.xml"), satellites = ShippedDefs.Load("Common", "Defs", "Satellites.xml");
        foreach (string mail in new[] { "PhobosRadio_SatelliteMailRadio", "PhobosRadio_SatelliteMailRadioGeo", "PhobosRadio_SatelliteMailRadioBigDish" })
            foreach (string list in new[] { "bands", "modems" })
                Assert.Subset(List(ground, "PhobosRadio_GroundStationUnit", list), List(satellites, mail, list));
    }
}
