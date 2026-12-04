using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What each town has on the air (Radio 0.199.0), and the shipped odds held to what the design says of them.</summary>
public class TownMixRuleTests
{
    static TownPartOdds Band(double roll, double chance, bool near = true) => new(roll, chance, near, false, false);
    static TownPartOdds Beside(double roll, double chance) => new(roll, chance, false, true, false);
    static TownPartOdds Receiver(double roll, double chance) => new(roll, chance, false, false, true);

    [Fact]
    public void A_receiver_is_only_for_a_town_with_nothing_to_send_on()
    {
        Assert.Equal(new[] { true, false }, TownMixRule.Draw(new[] { Band(0.1, 0.5), Receiver(0, 1) }));
        Assert.Equal(new[] { false, true }, TownMixRule.Draw(new[] { Band(0.6, 0.5), Receiver(0, 1) }));
        Assert.Equal(new[] { false, false }, TownMixRule.Draw(new[] { Band(0.6, 0.5), Receiver(0.9, 0.5) }));
    }

    [Fact]
    public void Satellites_and_fast_data_need_a_band_from_VHF_up()
    {
        Assert.Equal(new[] { true, false }, TownMixRule.Draw(new[] { Band(0, 1, near: false), Beside(0, 1) }));
        Assert.Equal(new[] { true, true }, TownMixRule.Draw(new[] { Band(0, 1), Beside(0, 1) }));
        // In whatever order they are listed.
        Assert.Equal(new[] { true, true }, TownMixRule.Draw(new[] { Beside(0, 1), Band(0, 1) }));
    }

    [Fact]
    public void Without_a_chance_nothing_and_with_all_of_it_everything()
    {
        Assert.Equal(new[] { false, true }, TownMixRule.Draw(new[] { Band(0, 0), Band(0.99999, 1) }));
        Assert.Equal(1.0, TownMixRule.Chance(0.9, 0.35, TownMixing.Mixed));
        Assert.Equal(0.0, TownMixRule.Chance(0.1, -0.35, TownMixing.Mixed));
        Assert.Equal(0.7, TownMixRule.Chance(0.75, 0.25, TownMixing.VeryMixed), 9);
    }

    [Fact]
    public void Steps_are_quarters_and_never_nought()
    {
        Assert.Equal(0.25, TownMixRule.Step(0));
        Assert.Equal(0.5, TownMixRule.Step(0.55));
        Assert.Equal(1.25, TownMixRule.Step(1.2));
    }

    // ---- The shipped odds ----

    static readonly XElement Defs = ShippedDefs.Load("Common", "Defs", "Radio", "TownRadios.xml");
    static List<XElement> Parts => Defs.Elements("Phobos.Radio.PhobosTownRadioPartDef").ToList();
    static bool IsHf(XElement part) => part.Element("bands")?.Elements().Any(static band => band.Value.StartsWith("PhobosRadio_HF", StringComparison.Ordinal)) == true;

    static double At(XElement curve, double people)
    {
        var points = curve.Descendants("li").Select(static li => li.Value.Trim('(', ')').Split(',').Select(static n => double.Parse(n, CultureInfo.InvariantCulture)).ToArray()).ToList();
        Assert.Equal(points.OrderBy(static point => point[0]), points);
        if (people <= points[0][0]) return points[0][1];
        for (int i = 1; i < points.Count; i++)
            if (people <= points[i][0]) return points[i - 1][1] + (points[i][1] - points[i - 1][1]) * (people - points[i - 1][0]) / (points[i][0] - points[i - 1][0]);
        return points[^1][1];
    }

    /// <summary>How many of many towns of a size have each part, and how many have nothing to send on.</summary>
    static (Dictionary<string, double> Share, double Silent) Shares(string level, double people, bool coast, bool hills, TownMixing mixing)
    {
        const int towns = 4000;
        var random = new Random(12);
        var parts = Parts;
        var share = parts.ToDictionary(static part => part.Element("defName")!.Value, static _ => 0.0);
        double silent = 0;
        for (int t = 0; t < towns; t++)
        {
            var odds = parts.Select(part =>
            {
                XElement? curve = part.Element("odds")!.Elements("li").SingleOrDefault(each => each.Element("minTechLevel")!.Value == level) ?? part.Element("odds")!.Elements("li").First();
                double lean = hills && part.Element("hillsAdds") is { } adds ? double.Parse(adds.Value, CultureInfo.InvariantCulture) : 0;
                double chance = part.Element("needsCoast") != null && !coast ? 0 : TownMixRule.Chance(At(curve.Element("byPeople")!, people), lean, mixing);
                bool bands = part.Element("bands") != null, only = part.Element("receiveOnly") != null;
                return new TownPartOdds(random.NextDouble(), chance, bands && !IsHf(part), !bands && !only, only);
            }).ToList();
            bool[] has = TownMixRule.Draw(odds);
            for (int i = 0; i < parts.Count; i++)
                if (has[i]) share[parts[i].Element("defName")!.Value] += 1.0 / towns;
            if (!parts.Where((part, i) => has[i] && part.Element("bands") != null).Any()) silent += 1.0 / towns;
        }
        return (share, silent);
    }

    [Fact]
    public void Most_villages_can_be_talked_to_and_few_by_HF()
    {
        var (share, silent) = Shares("Industrial", 180, false, false, TownMixing.Mixed);
        Assert.InRange(silent, 0.08, 0.25);
        Assert.InRange(share["PhobosRadio_TownHF"], 0.15, 0.35);
        Assert.True(share["PhobosRadio_TownVHF"] > 0.6 && share["PhobosRadio_TownAir"] < 0.02 && share["PhobosRadio_TownMarine"] == 0);
        Assert.True(Shares("Industrial", 180, false, false, TownMixing.VeryMixed).Silent > silent + 0.1);
    }

    [Fact]
    public void A_metropolis_has_nearly_everything_and_never_nothing()
    {
        var (share, silent) = Shares("Industrial", 4000, true, false, TownMixing.Mixed);
        Assert.Equal(0, silent);
        Assert.Equal(0, share["PhobosRadio_TownReceiver"]);
        foreach (var (name, part) in share.Where(static each => each.Key != "PhobosRadio_TownReceiver")) Assert.True(part >= 0.8, name + " " + part);
    }

    [Fact]
    public void A_mountain_city_has_HF_before_VHF()
    {
        var (share, _) = Shares("Industrial", 1800, false, true, TownMixing.Mixed);
        Assert.True(share["PhobosRadio_TownHF"] > 0.95 && share["PhobosRadio_TownVHF"] < 0.75);
    }

    [Fact]
    public void Every_band_and_modem_of_the_kits_belongs_to_one_part_so_that_a_mix_is_whole()
    {
        XElement kits = ShippedDefs.Load("Common", "Defs", "Radio", "SettlementKits.xml");
        foreach (string list in new[] { "bands", "modems" })
        {
            var ours = Parts.SelectMany(part => part.Element(list)?.Elements("li") ?? Enumerable.Empty<XElement>()).Select(static li => li.Value).ToList();
            Assert.Equal(ours.Distinct().Count(), ours.Count);
            foreach (string kit in kits.Descendants(list).SelectMany(static each => each.Elements("li")).Select(static li => li.Value).Distinct()) Assert.Contains(kit, ours);
        }
        // Who works HF has its slow data too: a town's mail by HF goes by it.
        Assert.Contains(Parts.Single(IsHf).Element("modems")!.Elements(), static modem => modem.Value == "PhobosRadio_DataHf");
        // A town's parts are kept as bits of one number.
        Assert.InRange(Parts.Count, 1, 63);
    }
}
