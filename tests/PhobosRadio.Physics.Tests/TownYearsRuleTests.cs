using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class TownYearsRuleTests
{
    const string Hf = TownLineRule.PartPrefix + "HF";

    static TownLineDid Did(TownDid kind, int day, string about, bool known = true) => new(kind, day, day, known, about);

    [Fact]
    public void A_town_comes_back_from_its_line_as_it_was()
    {
        var did = new List<TownLineDid>
        {
            new(TownDid.Silent, 812, 830, true, Hf), Did(TownDid.Bought, 840, "Other_Part", known: false), Did(TownDid.Owners, 900, "The Red, Horde; of Kas"), Did(TownDid.Gift, 905, "340"),
        };
        var town = new TownLine(12, false, true, new[] { Hf }, new[] { Hf }, null) { Did = did, Curve = new TownLineCurve(810, new[] { 0, 4, -1, 100 }) };
        string line = TownLineRule.Write(town);
        Assert.Contains("did Silent 812-830* HF, Bought 840 =Other_Part, Owners 900* The Red  Horde  of Kas, Gift 905* 340", line);
        Assert.Contains("curve 810 0 4 - 100", line);
        TownLine back = TownLineRule.Read(line)!;
        Assert.Equal(did[0], back.Did[0]);
        Assert.Equal(did[1], back.Did[1]);
        Assert.Equal(did[3], back.Did[3]);
        Assert.Equal(810, back.Curve!.First);
        Assert.Equal(new[] { 0, 4, -1, 100 }, back.Curve.Shares);
    }

    [Fact]
    public void A_line_of_an_earlier_version_has_no_years()
    {
        TownLine back = TownLineRule.Read("1043; told; has VHF HF; heard VHF; saved 340 812 200")!;
        Assert.Empty(back.Did);
        Assert.Null(back.Curve);
        Assert.DoesNotContain("did", TownLineRule.Write(back));
        Assert.DoesNotContain("curve", TownLineRule.Write(back));
    }

    [Theory]
    [InlineData("Nonsense 12* a, Gift, Gift x 3, 99 12 5, , Gift 7* 3")]
    public void What_cannot_be_read_is_left_out_and_the_rest_kept(string text) => Assert.Equal(Did(TownDid.Gift, 7, "3"), Assert.Single(TownYearsRule.Read(text)));

    [Fact]
    public void What_happened_stands_in_the_order_of_time_and_gifts_close_together_are_one()
    {
        var did = new List<TownLineDid>();
        TownYearsRule.Add(did, Did(TownDid.Gift, 100, "40"));
        TownYearsRule.Add(did, Did(TownDid.Trade, 101, "7"));
        TownYearsRule.Add(did, Did(TownDid.Gift, 104, "60"));
        TownYearsRule.Add(did, Did(TownDid.Gift, 105, "5"));
        // A silence is written down when it is over, by the day it began.
        TownYearsRule.Add(did, new TownLineDid(TownDid.Silent, 90, 110, true, Hf));
        Assert.Equal(new[] { 90, 100, 101, 105 }, did.Select(static each => each.Day));
        Assert.Equal("100", did[1].About);
    }

    [Fact]
    public void Over_the_limit_a_gift_goes_before_anything_that_made_the_town_what_it_is()
    {
        var did = new List<TownLineDid> { Did(TownDid.Owners, 1, "A") };
        for (int i = 0; i < TownYearsRule.MostDid; i++) TownYearsRule.Add(did, Did(TownDid.Gift, 10 + i * TownYearsRule.Step, "1"));
        Assert.Equal(TownYearsRule.MostDid, did.Count);
        Assert.Equal(TownDid.Owners, did[0].Kind);
        Assert.Equal(10 + TownYearsRule.Step, did[1].Day);
    }

    [Fact]
    public void What_is_found_out_later_was_there_all_along()
    {
        var did = new List<TownLineDid> { Did(TownDid.Bought, 5, Hf, known: false), Did(TownDid.Owners, 6, "B", known: false) };
        Assert.True(TownYearsRule.Learn(did, Hf));
        Assert.True(did[0].Known);
        Assert.False(did[1].Known);
        Assert.True(TownYearsRule.Learn(did, null));
        Assert.True(did[1].Known);
        Assert.False(TownYearsRule.Learn(did, null));
    }

    [Fact]
    public void The_savings_have_a_figure_every_five_days_from_when_the_colony_knew()
    {
        Assert.Null(TownYearsRule.Add(null, 100, null));
        TownLineCurve? curve = TownYearsRule.Add(null, 100, 0.1);
        Assert.Same(curve, TownYearsRule.Add(curve, 104, 0.5));
        curve = TownYearsRule.Add(curve, 105, 0.5);
        // Nobody looked for some days; then the colony did not know.
        curve = TownYearsRule.Add(curve, 121, 2.0);
        curve = TownYearsRule.Add(curve, 125, null);
        Assert.Equal(new[] { 10, 50, -1, -1, 100, -1 }, curve!.Shares);
        Assert.Equal(100, curve.First);
    }

    [Fact]
    public void The_oldest_figures_go_and_the_day_of_the_first_goes_with_them()
    {
        TownLineCurve? curve = null;
        for (int i = 0; i < TownYearsRule.MostShares + 10; i++) curve = TownYearsRule.Add(curve, 100 + i * TownYearsRule.Step, i / 100.0);
        Assert.Equal(TownYearsRule.MostShares, curve!.Shares.Count);
        Assert.Equal(100 + 10 * TownYearsRule.Step, curve.First);
        Assert.Equal(10, curve.Shares[0]);
        Assert.Single(TownYearsRule.Add(curve, 100000, 0.3)!.Shares);
        Assert.Null(TownYearsRule.Add(curve, 100000, null));
    }

    [Fact]
    public void The_strip_shows_a_year_at_least_and_ten_at_most_and_has_few_upright_lines()
    {
        Assert.Equal(940, TownYearsRule.From(1000, new int[0]));
        Assert.Equal(940, TownYearsRule.From(1000, new[] { 990 }));
        Assert.True(TownYearsRule.From(1000, new[] { 700 }) is < 700 and > 680);
        Assert.Equal(1400, TownYearsRule.From(2000, new[] { 3 }));
        foreach (int days in new[] { 60, 90, 130, 250, 420, 600, 840, 1200 }) Assert.InRange(days / TownYearsRule.Every(days), 2, 7);
    }
}
