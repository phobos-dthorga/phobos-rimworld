using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class TrafficRuleTests
{
    const int Day = 60000;

    static TrafficEntry Run(int id, int sent, int until, int perDay, bool signedOff = false) =>
        new() { id = id, sent = sent, until = until, messages = perDay, run = true, signedOff = signedOff, faction = 1 };

    static TrafficEntry Call(int id, int sent, int faction = 1) => new() { id = id, sent = sent, until = sent, faction = faction };

    [Fact]
    public void ARunSendsSoManyADayAndTheFirstAsItBegins()
    {
        TrafficEntry gathering = Run(7, 1000, TrafficRule.Open, 12);
        List<int> times = TrafficRule.Times(gathering, 0, 1000 + 10 * Day, Day).ToList();
        Assert.Equal(1000, times[0]);
        Assert.InRange(times.Count, 120, 122);
        Assert.Equal(times.OrderBy(static at => at), times);
        Assert.Equal(times.Count, times.Distinct().Count());
    }

    [Fact]
    public void AskedInPiecesItIsTheSameMessages()
    {
        // An ear asks an hour at a time, and a load in between changes nothing: a new entry of the same number sends at the same ticks.
        TrafficEntry run = Run(42, 500, TrafficRule.Open, 12), loaded = Run(42, 500, TrafficRule.Open, 12);
        var whole = TrafficRule.Times(run, 0, 3 * Day, Day).ToList();
        var pieces = new List<int>();
        for (int at = 0; at < 3 * Day; at += 2500) pieces.AddRange(TrafficRule.Times(loaded, at, at + 2500, Day));
        Assert.Equal(whole, pieces);
    }

    [Fact]
    public void AClosedRunSendsNothingAfterItEndsAndSignsOffWhereItArrived()
    {
        TrafficEntry flight = Run(3, 1000, 1000 + 8000, 24, signedOff: true);
        List<int> times = TrafficRule.Times(flight, 0, 10 * Day, Day).ToList();
        Assert.Equal(9000, times[^1]);
        Assert.All(times, at => Assert.InRange(at, 1000, 9000));
        flight.signedOff = false;
        Assert.DoesNotContain(9000, TrafficRule.Times(flight, 0, 10 * Day, Day));
        Assert.Equal(0, TrafficRule.Count(flight, 9001, 10 * Day, Day));
    }

    [Fact]
    public void ACallIsSentOnce()
    {
        Assert.Equal(new[] { 700 }, TrafficRule.Times(Call(1, 700), 0, Day, Day));
        Assert.Empty(TrafficRule.Times(Call(1, 700), 701, Day, Day));
    }

    [Fact]
    public void TheOldGoFirstAndAnOpenRunNever()
    {
        var entries = new List<TrafficEntry> { Run(1, 10, TrafficRule.Open, 12), Call(2, 20), Call(3, 30), Call(4, 40), Call(5, 25, faction: 2) };
        Assert.Equal(new[] { 2 }, TrafficRule.Forgotten(entries, 1, 3, 100 * Day, 100).ConvertAll(static one => one.id));
        // Older than kept: whoever's they are.
        Assert.Equal(new[] { 2, 3, 5 }, TrafficRule.Forgotten(entries, 1, 200, 60, 95).ConvertAll(static one => one.id).OrderBy(static id => id));
        Assert.Empty(TrafficRule.Forgotten(entries, 1, 4, 100 * Day, 100));
    }

    [Fact]
    public void ARunIsAsOldAsItsEnd()
    {
        var entries = new List<TrafficEntry> { Run(1, 0, 50, 12) };
        Assert.Empty(TrafficRule.Forgotten(entries, 1, 200, 60, 100));
        Assert.Single(TrafficRule.Forgotten(entries, 1, 200, 60, 111));
    }

    [Fact]
    public void ANetIsTheSameFromEitherEndAndKeepsItsPlaceInTheBand()
    {
        TrafficNet trade = TrafficRule.NetOf(9, 4, "Trade");
        Assert.Equal(trade, TrafficRule.NetOf(4, 9, "Trade"));
        Assert.NotEqual(trade.Key, TrafficRule.NetOf(4, 9, "Air").Key);
        Assert.Equal(new TrafficNet(4, 4, "Command"), TrafficRule.NetOf(4, -1, "Command"));
        double at = TrafficRule.FrequencyMHz(trade, 7.0, 7.3, 3000);
        Assert.InRange(at, 7.0, 7.3);
        Assert.Equal(at, TrafficRule.FrequencyMHz(TrafficRule.NetOf(4, 9, "Trade"), 7.0, 7.3, 3000));
    }

    [Fact]
    public void AHomeIsASenderLikeAnyOther()
    {
        var home = new TrafficParty(TrafficEnd.Home, 0, "Amber Eyrie", 0);
        Assert.Equal(new TrafficNet(0, 0, "Command"), TrafficRule.NetOf(home.Faction, TrafficParty.Nobody.Faction, "Command"));
        TrafficEntry ours = Call(1, 10, faction: home.Faction);
        Assert.Equal(1, TrafficRule.Count(ours, 0, 20, Day));
    }

    [Fact]
    public void ADealCallsMoreInTheQuadrumItIsStruck()
    {
        int deal = TrafficRule.DealNumber("a", "b", "metals", 12), quadrum = 15 * Day;
        List<int> struck = TrafficRule.DealTimes(deal, 12, 0, 3, quadrum).ToList();
        Assert.Equal(3, struck.Count);
        for (int i = 0; i < 3; i++) Assert.InRange(struck[i], i * quadrum / 3, (i + 1) * quadrum / 3);
        Assert.Equal(struck, TrafficRule.DealTimes(TrafficRule.DealNumber("a", "b", "metals", 12), 12, 0, 3, quadrum));
        Assert.NotEqual(deal, TrafficRule.DealNumber("a", "b", "metals", 13));
    }

    [Fact]
    public void TheBandThatCarriesOftenestIsTaken()
    {
        double none = double.NaN;
        Assert.Equal(1, TrafficRule.BestBand(new[] { new[] { 40.0, none, none }, new[] { 2.0, 1.0, none } }));
        Assert.Equal(0, TrafficRule.BestBand(new[] { new[] { 9.0, 9.0 }, new[] { 5.0, 5.0 } }));
        Assert.Equal(-1, TrafficRule.BestBand(new[] { new[] { none, -3.0 } }));
    }

    [Fact]
    public void ProtectionIsTheLowerOfTheTwo()
    {
        Assert.Equal(1, TrafficRule.Protection(3, 1));
        Assert.Equal(0, TrafficRule.Protection(0, 4));
    }
}
