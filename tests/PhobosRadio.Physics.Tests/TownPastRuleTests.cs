using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What towns remember, and how a save keeps it (Radio 0.201.0).</summary>
public class TownPastRuleTests
{
    static IEnumerable<double> Rolls => Enumerable.Range(0, 1000).Select(static i => i / 1000.0);

    [Fact]
    public void Eighteen_years_leave_two_to_five_things_and_a_new_colony_none()
    {
        Assert.Equal(new[] { 2, 3, 4, 5 }, Rolls.Select(static roll => TownPastRule.Count(18, roll)).Distinct().OrderBy(static count => count));
        Assert.All(Rolls, static roll => Assert.Equal(0, TownPastRule.Count(0, roll)));
        Assert.All(Rolls, static roll => Assert.Equal(0, TownPastRule.Count(1, roll)));
        Assert.All(Rolls, static roll => Assert.InRange(TownPastRule.Count(3, roll), 0, 2));
        Assert.All(Rolls, static roll => Assert.InRange(TownPastRule.Count(200, roll), 5, 5));
    }

    [Fact]
    public void Every_town_stood_before_the_colony_and_a_city_longer_than_a_village()
    {
        Assert.Equal(12, TownPastRule.Age(0, 0, false));
        Assert.InRange(TownPastRule.Age(0.999, 0, false), 40, 42);
        Assert.InRange(TownPastRule.Age(0.999, 3, false), 140, 147);
        Assert.Equal(24, TownPastRule.Age(0, 3, true));
    }

    [Fact]
    public void Years_are_different_in_order_and_within_the_stretch()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            List<int> years = TownPastRule.Years(seed, 5500, 5517, 4, new[] { 5503, 5509 });
            Assert.Equal(4, years.Distinct().Count());
            Assert.Equal(years.OrderBy(static year => year), years);
            Assert.All(years, static year => Assert.InRange(year, 5500, 5517));
            Assert.DoesNotContain(5503, years);
            Assert.DoesNotContain(5509, years);
            Assert.Equal(years, TownPastRule.Years(seed, 5500, 5517, 4, new[] { 5503, 5509 }));
        }
        Assert.Equal(2, TownPastRule.Years(1, 5500, 5501, 5).Count);
        Assert.Empty(TownPastRule.Years(1, 5502, 5501, 5));
    }

    [Fact]
    public void Hard_years_come_about_one_in_seven_and_are_the_same_for_neighbours()
    {
        Assert.Equal(TownPastRule.Area(0.30, 0.50, 0.81), TownPastRule.Area(0.31, 0.52, 0.80));
        Assert.NotEqual(TownPastRule.Area(0.30, 0.50, 0.81), TownPastRule.Area(-0.30, 0.50, 0.81));
        // Both ends of each way are in a part of their own, and no two parts share a number.
        Assert.Equal(1000, Enumerable.Range(0, 1000).Select(static i => TownPastRule.Area(-0.9 + 0.2 * (i % 10), -0.9 + 0.2 * (i / 10 % 10), -0.9 + 0.2 * (i / 100))).Distinct().Count());
        Assert.Equal(TownPastRule.Area(1, 1, 1), TownPastRule.Area(0.95, 0.95, 0.95));
        int hard = Enumerable.Range(0, 500).Sum(static area => Enumerable.Range(5500, 20).Count(year => TownPastRule.Hard(area * 7919, year)));
        Assert.InRange(hard / 10000.0, 0.12, 0.16);
    }

    // ---- As a save keeps it ----

    static readonly TownLine Whole = new(1043, true, true, new[] { "PhobosRadio_TownVHF", "Other_Laser" }, new[] { "PhobosRadio_TownVHF" },
        new[] { new TownLineEvent(5463, "PhobosRadio_PastFoundedMiners", 2, "", false), new TownLineEvent(5509, "Other_Flood", 1, "Mara Okafor", true) });

    static void Same(TownLine town)
    {
        TownLine read = TownLineRule.Read(TownLineRule.Write(town))!;
        Assert.Equal((town.Id, town.Whole, town.Told), (read.Id, read.Whole, read.Told));
        Assert.Equal(town.Has, read.Has);
        Assert.Equal(town.Heard, read.Heard);
        Assert.Equal(town.Past, read.Past);
    }

    [Fact]
    public void A_town_comes_back_from_its_line_as_it_was()
    {
        Assert.Equal("1043; whole; told; has VHF =Other_Laser; heard VHF; past 5463 FoundedMiners 2, 5509* =Other_Flood 1 Mara Okafor", TownLineRule.Write(Whole));
        Same(Whole);
        Same(Whole with { Whole = false, Told = false, Has = null, Heard = Array.Empty<string>(), Past = null });
        // Drawn and found to have nothing is not the same as not drawn; nor is a past with nothing in it the same as none.
        Same(Whole with { Has = Array.Empty<string>(), Past = Array.Empty<TownLineEvent>() });
    }

    [Fact]
    public void A_name_cannot_break_the_line()
    {
        TownLine read = TownLineRule.Read(TownLineRule.Write(Whole with { Past = new[] { new TownLineEvent(5501, "PhobosRadio_PastNewWell", 0, "Ann, the; Elder", true) } }))!;
        Assert.Equal("Ann  the  Elder", Assert.Single(read.Past!).Person);
    }

    [Fact]
    public void What_cannot_be_read_is_left_out_and_the_rest_kept()
    {
        Assert.Null(TownLineRule.Read(null));
        Assert.Null(TownLineRule.Read(""));
        Assert.Null(TownLineRule.Read("not a town"));
        TownLine read = TownLineRule.Read("12; from a later version 3; has VHF; past rubbish, 5500 NewWell 1, 5501 NewWell x")!;
        Assert.Equal(new[] { "PhobosRadio_TownVHF" }, read.Has);
        Assert.Equal(new TownLineEvent(5500, "PhobosRadio_PastNewWell", 1, "", false), Assert.Single(read.Past!));
    }

    [Fact]
    public void Five_hundred_towns_with_a_whole_past_take_little_of_a_save()
    {
        var past = Enumerable.Range(0, 7).Select(static i => new TownLineEvent(5500 + i, "PhobosRadio_PastFoundedMiners", 1, i % 2 == 0 ? "Mara Okafor" : "", true)).ToList();
        var town = new TownLine(12345, false, true, Enumerable.Repeat("PhobosRadio_TownSatellite", 7).ToList(), Enumerable.Repeat("PhobosRadio_TownSatellite", 7).ToList(), past);
        Assert.True(TownLineRule.Write(town).Length * 500 < 250_000, TownLineRule.Write(town).Length.ToString());
    }

    // ---- The shipped happenings ----

    static List<XElement> Defs => ShippedDefs.Load("Common", "Defs", "Radio", "TownPast.xml").Elements().ToList();
    static string Of(XElement def, string name) => def.Element(name)?.Value ?? "";
    static string[] List(XElement def, string name) => def.Element(name)?.Elements("li").Select(static li => li.Value).ToArray() ?? Array.Empty<string>();

    [Fact]
    public void Every_town_has_a_founding_and_whoever_sends_a_first_radio()
    {
        // One of each that asks for nothing but a level, for a village with machines and for one without.
        static bool Plain(XElement def) => !def.Elements().Any(static each => each.Name.LocalName.StartsWith("needs", StringComparison.Ordinal) || each.Name.LocalName is "has" or "lacks" or "minPeople" or "temperature");
        Assert.Contains(Defs, static def => Of(def, "time") == "Founding" && Plain(def) && Of(def, "minTechLevel") == "" && Of(def, "maxTechLevel") == "");
        Assert.Contains(Defs, static def => Of(def, "time") == "FirstRadio" && Plain(def));
        Assert.True(Defs.Count(static def => Of(def, "time") == "Since" && Of(def, "radio") == "" && Plain(def) && Of(def, "minTechLevel") == "") >= TownPastRule.MostSince);
    }

    [Fact]
    public void What_a_happening_names_is_there()
    {
        var parts = ShippedDefs.Load("Common", "Defs", "Radio", "TownRadios.xml").Elements("Phobos.Radio.PhobosTownRadioPartDef").Select(static part => Of(part, "defName")).ToHashSet();
        var hard = Defs.Where(static def => Of(def, "time") == "HardYear").Select(static def => Of(def, "defName")).ToHashSet();
        foreach (XElement def in Defs)
        {
            string name = Of(def, "defName");
            Assert.StartsWith(TownLineRule.EventPrefix, name);
            Assert.All(List(def, "has").Concat(List(def, "lacks")), part => Assert.Contains(part, parts));
            if (Of(def, "cameOf") is { Length: > 0 } came) Assert.Contains(came, hard);
        }
        Assert.All(parts, static part => Assert.StartsWith(TownLineRule.PartPrefix, part));
        Assert.Equal(Defs.Count, Defs.Select(static def => Of(def, "defName")).Distinct().Count());
    }

    [Fact]
    public void Each_thing_a_town_may_have_or_lack_has_a_reason()
    {
        var why = Defs.Where(static def => Of(def, "time") == "Since" && Of(def, "radio") == "true").ToList();
        foreach (string part in new[] { "VHF", "UHF", "HF", "Air", "Marine", "Satellite", "Data", "Receiver" }) Assert.Contains(why, def => List(def, "has").Contains("PhobosRadio_Town" + part));
        foreach (string part in new[] { "VHF", "HF", "Marine" }) Assert.Contains(why, def => List(def, "lacks").Contains("PhobosRadio_Town" + part) && Of(def, "cameOf") == "");
    }

    [Fact]
    public void No_line_takes_somebody_for_a_man_or_a_woman_or_invents_a_war_or_a_death()
    {
        string[] never = { "he", "she", "his", "her", "him", "man", "woman", "war", "raid", "raiders", "killed", "conquered", "army", "battle" };
        foreach (string line in Defs.SelectMany(static def => List(def, "lines")))
        {
            string[] words = line.ToLowerInvariant().Split(' ', '.', ',', '\'', '?', '!', ';', ':');
            Assert.All(never, word => Assert.False(words.Contains(word), word + ": " + line));
            foreach (string named in System.Text.RegularExpressions.Regex.Matches(line, "\\{[^}]*\\}").Select(static match => match.Value)) Assert.Contains(named, new[] { "{TOWN}", "{PERSON}" });
        }
    }
}
