using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A listening post at a repeater mast (Radio 0.545.0; docs/development/rtg-carried.md, RC17 to RC24).</summary>
public class ListeningPostTests
{
    [Fact]
    public void ThePostTellsOfTheGatheringThenOfTheLull()
    {
        Assert.Equal(NetBusyness.Busy, ListeningPostRule.News(true, false, NetBusyness.Usual));
        Assert.Null(ListeningPostRule.News(true, false, NetBusyness.Busy));
        Assert.Equal(NetBusyness.Lull, ListeningPostRule.News(false, true, NetBusyness.Busy));
        Assert.Null(ListeningPostRule.News(false, true, NetBusyness.Lull));
    }

    [Fact]
    public void ALullIsToldOnlyByAPostThatHeardTheGathering() => Assert.Null(ListeningPostRule.News(false, true, NetBusyness.Usual));

    [Fact]
    public void APlanSetBackIsBusyAgain() => Assert.Equal(NetBusyness.Busy, ListeningPostRule.News(true, false, NetBusyness.Lull));

    [Fact]
    public void NothingIsToldOfTheLooking() => Assert.Null(ListeningPostRule.News(false, false, NetBusyness.Usual));

    static XElement Radio(string unit) => ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "Radio", "Relays.xml"), unit).Element("comps")!.Element("li")!;

    /// <summary>The record's reaches, with a 10 m aerial at the town and a kilometre a tile: 34 tiles over flat ground, 44, 59 and 87 from higher.</summary>
    [Theory]
    [InlineData(1, 34)]
    [InlineData(2, 44)]
    [InlineData(3, 59)]
    [InlineData(4, 87)]
    public void TheTallAntennaHearsAsFarAsTheRecordSays(int hilliness, double tiles)
    {
        double height = ShippedDefs.Figure(Radio("PhobosRadio_ListeningTallUnit"), "antennaHeightMetres");
        Assert.Equal(25, height);
        double reach = Propagation.RadioHorizonMetres(height + Propagation.SiteHeightMetres(hilliness), 10) / 1000.0;
        Assert.InRange(reach, tiles - 1, tiles + 1);
    }

    /// <summary>A post's wire is the long wire a colony builds: the same bands, gains, height and lie.</summary>
    [Fact]
    public void TheWireIsTheLongWireAColonyBuilds()
    {
        XElement wire = Radio("PhobosRadio_ListeningWireUnit");
        XElement built = ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "ThingDefs", "HF.xml"), "PhobosRadio_HfLongWire").Element("comps")!.Elements("li")
            .Single(comp => comp.Element("gainDbi") != null);
        Assert.Equal(built.Element("bands")!.Elements().Select(li => li.Value), wire.Element("bands")!.Elements().Select(li => li.Value));
        Assert.Equal(built.Element("gainDbi")!.Value, wire.Element("antennaGainDbi")!.Value);
        Assert.Equal(built.Element("heightMetres")!.Value, wire.Element("antennaHeightMetres")!.Value);
        Assert.Equal(built.Element("horizontal")!.Value, wire.Element("antennaHorizontal")!.Value);
        Assert.True(XNode.DeepEquals(built.Element("gainByBand"), wire.Element("gainByBand")));
    }

    /// <summary>One small generator (150 W) runs every extra a mast can have, with power over for the amplifiers.</summary>
    [Fact]
    public void OneSmallGeneratorRunsEveryExtra()
    {
        XElement rules = ShippedDefs.Load("Common", "Defs", "Radio", "Rules.xml");
        double all = ShippedDefs.Figure(rules, "mastWeatherStationWatts") + ShippedDefs.Figure(rules, "mastBeaconWatts") + 2 * ShippedDefs.Figure(rules, "mastListeningWatts");
        Assert.Equal(50, all);
    }
}
