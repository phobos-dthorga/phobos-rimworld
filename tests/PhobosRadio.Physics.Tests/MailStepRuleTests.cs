using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Mail that goes step by step across the planet (Radio 0.188.0; docs/development/radio-mail.md, ML7 to ML11).</summary>
public class MailStepRuleTests
{
    const double Hour = MailStepRule.TicksPerHour;

    /// <summary>The way from place 0 to the last, where each pair crosses in so long once it opens each day at an hour; a pair not given has no way.</summary>
    static List<MailStepOf>? Way(int places, Dictionary<(int, int), (double Opens, double Takes)> ways, int mostSteps = 4, double at = 0) =>
        MailStepRule.Soonest(places, 0, places - 1, at, mostSteps, (a, b, ready) =>
        {
            if (!ways.TryGetValue((a, b), out var way)) return null;
            double opens = way.Opens * Hour;
            while (opens < ready) opens += 24 * Hour;
            return new StepCarry(opens, opens + way.Takes * Hour);
        });

    [Fact]
    public void ABandThatIsShutIsWaitedFor()
    {
        // Open from hour 20 of each day; asked at hour 9 and a half.
        StepCarry? carry = MailStepRule.Carry(9.5 * Hour, 100, hour => hour % 24 >= 20 ? 1 : 0);
        Assert.Equal(new StepCarry(20 * Hour, 20 * Hour + 100), carry);
        Assert.Equal(new StepCarry(21.5 * Hour, 21.5 * Hour + 100), MailStepRule.Carry(21.5 * Hour, 100, hour => hour % 24 >= 20 ? 1 : 0));
    }

    [Fact]
    public void WhatIsAcrossStaysAcrossWhileItIsShut()
    {
        // Open one hour in twelve, and an hour and a half's worth to send: half of it waits for the next time.
        StepCarry? carry = MailStepRule.Carry(0, 1.5 * Hour, hour => hour % 12 == 2 ? 1 : 0);
        Assert.Equal(new StepCarry(2 * Hour, 14.5 * Hour), carry);
    }

    [Fact]
    public void APathThatNeverOpensCarriesNothing() => Assert.Null(MailStepRule.Carry(0, 1, _ => 0));

    [Fact]
    public void TheSoonestWayWinsHoweverManyStops()
    {
        // Straight, it waits for the night; by two places that hold it, it is there by noon.
        List<MailStepOf>? way = Way(4, new() { [(0, 3)] = (20, 1), [(0, 1)] = (8, 1), [(1, 2)] = (10, 1), [(2, 3)] = (11, 1) });
        Assert.Equal(new[] { 1, 2, 3 }, way!.Select(step => step.To));
        Assert.Equal(12 * Hour, way![2].Carry.Ends);
    }

    [Fact]
    public void AFurtherStopMustSaveAnHour()
    {
        Assert.Single(Way(3, new() { [(0, 2)] = (10, 1), [(0, 1)] = (8, 1), [(1, 2)] = (9.5, 1) })!);
        Assert.Equal(2, Way(3, new() { [(0, 2)] = (12, 1), [(0, 1)] = (8, 1), [(1, 2)] = (9, 1) })!.Count);
    }

    [Fact]
    public void NoMoreStopsThanAreAllowed()
    {
        var chain = new Dictionary<(int, int), (double, double)> { [(0, 1)] = (1, 1), [(1, 2)] = (2, 1), [(2, 3)] = (3, 1) };
        Assert.Null(Way(4, chain, mostSteps: 2));
        Assert.Equal(3, Way(4, chain, mostSteps: 3)!.Count);
        Assert.Null(Way(4, new()));
    }

    [Fact]
    public void AHomeConnectsAtItsOwnHours()
    {
        int[] set = { 2, 8, 14, 20 };
        Assert.True(MailStepRule.Connects(set, 14));
        Assert.False(MailStepRule.Connects(set, 15));
        Assert.Equal(0, MailStepRule.SlotOf(1));
        Assert.Equal(11, MailStepRule.SlotOf(23));
        Assert.Equal(0, MailStepRule.SlotOf(24));
    }

    [Fact]
    public void StepsAreTakenOnlyForAnHourSooner()
    {
        Assert.True(MailStepRule.BySteps(false, 10 * Hour, null));
        Assert.False(MailStepRule.BySteps(false, 9.5 * Hour, 10 * Hour));
        Assert.True(MailStepRule.BySteps(false, 9 * Hour, 10 * Hour));
        // Already going that way, it stays for as long as nothing else is an hour sooner, or nothing else would take it at all.
        Assert.True(MailStepRule.BySteps(true, 10.5 * Hour, 10 * Hour));
        Assert.False(MailStepRule.BySteps(true, 11.5 * Hour, 10 * Hour));
        Assert.True(MailStepRule.BySteps(true, null, null));
        Assert.False(MailStepRule.BySteps(true, null, 10 * Hour));
        Assert.False(MailStepRule.BySteps(false, null, null));
    }

    /// <summary>The HF modem fits HF's own 3 kHz channel, never beats the most its channel could carry, and every town with an HF set has it.</summary>
    [Fact]
    public void TheHfModemFitsItsChannelAndEveryTownWithAnHfSetHasIt()
    {
        XElement mode = ShippedDefs.Def(ShippedDefs.Load("Common", "Defs", "Radio", "Modes.xml"), "PhobosRadio_DataHf");
        double wide = ShippedDefs.Figure(mode, "bandwidthHz");
        Assert.InRange(wide, 1, 3000);
        Assert.Equal("true", mode.Element("modem")!.Element("hfOnly")!.Value);
        foreach (XElement step in mode.Descendants("steps").Single().Elements("li"))
            Assert.True(ShippedDefs.Figure(step, "bitsPerSecond") <= DataSpeed.LimitBps(wide, ShippedDefs.Figure(step, "snrDb")), step.ToString());
        double largest = ShippedDefs.Figure(mode, "largestKilobytes");
        Assert.True(MailStepRule.Fits(largest * 8000, largest));
        Assert.False(MailStepRule.Fits(largest * 8000 + 1, largest));
        int sets = 0;
        foreach (string file in new[] { "SettlementKits.xml", "FactionDoctors.xml" })
            foreach (XElement bands in ShippedDefs.Load("Common", "Defs", "Radio", file).Descendants("bands"))
            {
                if (!bands.Elements("li").Any(li => li.Value.StartsWith("PhobosRadio_HF"))) continue;
                sets++;
                Assert.Contains("PhobosRadio_DataHf", bands.Parent!.Element("modems")!.Elements("li").Select(li => li.Value));
            }
        Assert.True(sets > 0);
    }
}
