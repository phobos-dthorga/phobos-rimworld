using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>How towns' radios change by themselves, by trade and by gifts, and how a save keeps it (Radio 0.208.0).</summary>
public class TownChangeRuleTests
{
    static IEnumerable<double> Rolls => Enumerable.Range(0, 1000).Select(static i => i / 1000.0);

    [Fact]
    public void With_never_nothing_happens_by_itself()
    {
        Assert.All(Rolls, static roll => Assert.Equal(0, TownChangeRule.Today(485, TownChanging.Never, roll)));
        Assert.Equal(0, TownChangeRule.Today(0, TownChanging.Often, 0));
    }

    [Theory]
    [InlineData(TownChanging.Seldom)]
    [InlineData(TownChanging.Sometimes)]
    public void Over_many_days_a_town_has_its_share(TownChanging often) =>
        Assert.Equal(485 * TownChangeRule.PerTownYear(often) / TownChangeRule.DaysPerYear, Rolls.Average(roll => TownChangeRule.Today(485, often, roll)), 2);

    [Fact]
    public void A_day_never_brings_more_than_a_handful() => Assert.All(Rolls, static roll => Assert.Equal(TownChangeRule.MostADay, TownChangeRule.Today(5000, TownChanging.Often, roll)));

    [Fact]
    public void A_mast_is_down_for_days_and_a_town_we_work_with_never_for_more_than_its_limit()
    {
        Assert.Equal(20, TownChangeRule.MendDays(30, 1, 0));
        Assert.Equal(40, TownChangeRule.MendDays(30, 1, 1));
        Assert.Equal(2, TownChangeRule.MendDays(1, 0.5, 0.5));
        Assert.All(Rolls, static roll => Assert.InRange(TownChangeRule.MendDays(30, 1.5, roll, 7), 2, 7));
    }

    [Fact]
    public void Gifts_shorten_the_wait_by_the_share_they_pay()
    {
        Assert.Equal(10, TownChangeRule.DaysLeft(20, 200, 400));
        Assert.Equal(1, TownChangeRule.DaysLeft(20, 5000, 400));
        Assert.Equal(20, TownChangeRule.DaysLeft(20, 0, 400));
        Assert.Equal(1, TownChangeRule.DaysLeft(1, 0, 400));
        Assert.Equal(0, TownChangeRule.DaysLeft(0, 100, 400));
    }

    [Fact]
    public void A_town_puts_by_a_little_of_its_own_each_year()
    {
        Assert.Equal(100 + 225, TownChangeRule.Saved(100, 60, 120, 900, 0.25), 6);
        Assert.Equal(100, TownChangeRule.Saved(100, 60, 60, 900, 0.25), 6);
        // A save whose clock went back, as a test colony's may, takes nothing away.
        Assert.Equal(100, TownChangeRule.Saved(100, 60, 10, 900, 0.25), 6);
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 4 }, new[] { 0.0, 600, 1200, 1900, 2400, 9000 }.Select(static saved => TownChangeRule.Along(saved, 2500)));
    }

    [Fact]
    public void It_buys_what_towns_like_it_have_and_the_cheaper_of_two_alike()
    {
        Assert.Equal(1, TownChangeRule.Next(new[] { (0.4, 2500.0), (0.9, 900.0), (0.9, 1000.0) }));
        Assert.Equal(-1, TownChangeRule.Next(new[] { (0.0, 900.0) }));
        Assert.Equal(-1, TownChangeRule.Next(Array.Empty<(double, double)>()));
    }

    [Fact]
    public void A_conquered_voice_is_more_often_careful_or_gone()
    {
        static double Share(bool conquered, TownVoiceFate fate) => Rolls.Average(roll => TownChangeRule.Voice(conquered, roll) == fate ? 1.0 : 0.0);
        Assert.True(Share(true, TownVoiceFate.Stays) < Share(false, TownVoiceFate.Stays));
        foreach (TownVoiceFate fate in Enum.GetValues<TownVoiceFate>()) Assert.InRange(Share(true, fate), 0.2, 0.5);
    }

    // ---- As a save keeps it ----

    static readonly TownLine Plain = new(7, false, true, new[] { "PhobosRadio_TownVHF", "PhobosRadio_TownHF" }, new[] { "PhobosRadio_TownHF" }, null);

    static readonly TownLine Changed = Plain with
    {
        Given = true, Full = true, Down = new[] { new TownLineDown("PhobosRadio_TownHF", 812, 830, true), new TownLineDown("Other_Laser", 812, 840, false) },
        Saved = 340, SavedOn = 812, Helped = 200, Wish = "PhobosRadio_TownUHF", Owner = 12, Voice = new TownLineVoice("Careful", 800, true, "Mara Okafor"),
    };

    [Fact]
    public void What_changed_comes_back_from_the_line_as_it_was()
    {
        Assert.Equal("7; told; has VHF HF; heard HF; given; full; down HF 812 830*, =Other_Laser 812 840; saved 340 812 200; wish UHF; of 12; voice Careful 800* Mara Okafor", TownLineRule.Write(Changed));
        TownLine read = TownLineRule.Read(TownLineRule.Write(Changed))!;
        Assert.Equal(Changed.Down, read.Down);
        Assert.Equal((Changed.Given, Changed.Full, Changed.Saved, Changed.Helped, Changed.SavedOn, Changed.Wish, Changed.Owner, Changed.Voice), (read.Given, read.Full, read.Saved, read.Helped, read.SavedOn, read.Wish, read.Owner, read.Voice));
        Assert.Equal(new TownLineVoice("Gone", 3, false, ""), TownLineRule.Read(TownLineRule.Write(Plain with { Voice = new TownLineVoice("Gone", 3, false, "") }))!.Voice);
    }

    [Fact]
    public void A_town_nothing_happened_to_takes_no_more_of_the_save_and_an_older_line_reads_as_one()
    {
        Assert.Equal("7; told; has VHF HF; heard HF", TownLineRule.Write(Plain));
        TownLine read = TownLineRule.Read("7; told; has VHF HF; heard HF")!;
        Assert.Equal((false, false, 0, -1, "", -1, null), (read.Given, read.Full, read.Saved, read.SavedOn, read.Wish, read.Owner, read.Voice));
        Assert.Empty(read.Down);
    }

    [Fact]
    public void Rubbish_in_a_field_is_left_out()
    {
        TownLine read = TownLineRule.Read("7; down HF x 830, VHF 812 820; saved many; of nobody; voice Careful; wish")!;
        Assert.Equal(new TownLineDown("PhobosRadio_TownVHF", 812, 820, false), Assert.Single(read.Down));
        Assert.Equal((0, -1, "", -1, null), (read.Saved, read.SavedOn, read.Wish, read.Owner, read.Voice));
    }

    // ---- The shipped happenings ----

    static List<XElement> Defs => ShippedDefs.Load("Common", "Defs", "Radio", "TownHappenings.xml").Elements().ToList();
    static string Of(XElement def, string name) => def.Element(name)?.Value ?? "";

    [Fact]
    public void Every_happening_is_one_of_play_and_can_be_kept_and_told()
    {
        Assert.All(Defs, static def =>
        {
            Assert.Equal("InPlay", Of(def, "time"));
            Assert.StartsWith(TownLineRule.EventPrefix, Of(def, "defName"));
            Assert.NotEmpty(def.Element("lines")!.Elements("li"));
            foreach (string named in def.Element("lines")!.Elements("li").SelectMany(static li => System.Text.RegularExpressions.Regex.Matches(li.Value, "\\{[^}]*\\}")).Select(static match => match.Value))
                Assert.Contains(named, new[] { "{TOWN}", "{PERSON}", "{PART}", "{SET}" });
            // The save keeps one name with a happening: somebody, or the radio.
            string words = string.Concat(def.Element("lines")!.Elements("li").Select(static li => li.Value));
            Assert.False(words.Contains("{PERSON}") && (words.Contains("{PART}") || words.Contains("{SET}")));
            // What is drawn by chance does something by itself. What we note afterwards does not, but for a strike, which the sky brings and not chance,
            // and since Radio 0.300.0 a nuclear blast's pulse (PU12), whose silence a town names as its cause.
            Assert.Equal(Of(def, "commonality") != "0" || Of(def, "defName").StartsWith("PhobosRadio_PastPlayStruck", System.StringComparison.Ordinal)
                || Of(def, "defName") == "PhobosRadio_PastPlayPulse",
                def.Element("breaks") != null || def.Element("savings") != null);
        });
        string[] drawn = Defs.Where(static def => Of(def, "commonality") != "0").Select(static def => Of(def, "breaks")).ToArray();
        Assert.Contains("One", drawn);
        Assert.Contains("All", drawn);
        Assert.Contains("", drawn);
    }

    [Fact]
    public void Every_part_that_sends_has_a_price_and_a_set_can_be_given_for_the_first_ones()
    {
        var parts = ShippedDefs.Load("Common", "Defs", "Radio", "TownRadios.xml").Elements("Phobos.Radio.PhobosTownRadioPartDef").ToList();
        foreach (XElement part in parts) Assert.Equal(Of(part, "receiveOnly") != "true", double.TryParse(Of(part, "price"), out double price) && price > 0);
        foreach (string part in new[] { "VHF", "UHF", "HF", "Satellite" }) Assert.NotEmpty(parts.Single(def => Of(def, "defName") == "PhobosRadio_Town" + part).Element("sets")!.Elements("li"));
    }
}
