using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>How rich the ground is, what is left of it, and what lies deep (PR20 to PR26).</summary>
public class GroundStoreRuleTests
{
    static IEnumerable<(double X, double Y, double Z)> Globe(int count)
    {
        for (int i = 0; i < count; i++)
        {
            double angle = i * 2.399963, y = 1 - 2 * (i + .5) / count, r = Math.Sqrt(1 - y * y);
            yield return (r * Math.Cos(angle), y, r * Math.Sin(angle));
        }
    }

    [Theory]
    [InlineData(77)]
    [InlineData(1234)]
    [InlineData(-90210)]
    public void A_world_is_as_rich_as_the_games_own_and_runs_from_half_to_double(int seed)
    {
        List<double> all = Globe(20000).Select(at => GroundStoreRule.Richness(seed, at.X, at.Y, at.Z)).ToList();
        Assert.InRange(all.Average(), 0.97, 1.03);
        Assert.InRange(all.Min(), 0.5, 0.56);
        Assert.InRange(all.Max(), 1.8, 2.0);
        Assert.InRange(all.Count(GroundStoreRule.Notable) / 20000.0, 0.3, 0.8);
    }

    [Fact]
    public void Neighbouring_ground_is_nearly_as_rich()
    {
        // A tile is about one part in two hundred of the planet's radius.
        foreach ((double x, double y, double z) in Globe(500))
            Assert.True(Math.Abs(GroundStoreRule.Richness(5, x, y, z) - GroundStoreRule.Richness(5, x + .005, y, z)) < 0.25);
    }

    static GroundOreReading Ground() => new(8, new GroundOreShare[] { new("Steel", .6), new("Silver", .3), new("Gold", .1) }, Array.Empty<string>(), new Dictionary<string, double>());

    [Fact]
    public void One_ore_mined_out_leaves_the_others_as_they_were()
    {
        GroundOreReading now = GroundStoreRule.With(Ground(), 1.5, new Dictionary<string, double> { ["Silver"] = 0 });
        Assert.Equal(8 * 1.5 * .6, now.Present * now.ShareOf("Steel"), 9);
        Assert.Equal(8 * 1.5 * .1, now.Present * now.ShareOf("Gold"), 9);
        Assert.Equal(8 * 1.5 * .3 * GroundStoreRule.SurfaceTraces, now.Present * now.ShareOf("Silver"), 9);
        Assert.Equal(1, now.Shares.Sum(static one => one.Share), 9);
        Assert.Equal((8.0, 0.0, 1.0), (now.Lumps, now.LeftOf("Silver"), now.LeftOf("Gold")));
    }

    [Fact]
    public void Ground_nobody_mined_is_only_as_rich_as_it_is()
    {
        GroundOreReading now = GroundStoreRule.With(Ground(), 2, null);
        Assert.Equal((16.0, 1.0), (now.Present, now.Held));
        Assert.Equal(Ground().Shares, now.Shares);
    }

    [Theory]
    [InlineData(1, 100, 100, 1)]
    [InlineData(1, 100, 25, .25)]
    [InlineData(.5, 50, 25, .25)]
    [InlineData(.4, 0, 0, .4)]
    [InlineData(.4, 10, 30, .4)]
    public void What_is_left_goes_by_what_still_stands(double before, int laid, int standing, double after) => Assert.Equal(after, GroundStoreRule.LeftAfter(before, laid, standing), 9);

    [Fact]
    public void Steel_lies_in_bodies_and_silver_in_veins()
    {
        Assert.Equal(DeepKind.Body, GroundStoreRule.KindOf(4, 4));
        Assert.Equal(DeepKind.Vein, GroundStoreRule.KindOf(1, 4));
        Assert.Equal(DeepKind.Vein, GroundStoreRule.KindOf(.5, 4));
    }

    [Fact]
    public void A_body_holds_its_pace_to_the_last_third_and_a_vein_to_the_end()
    {
        Assert.Equal(1, GroundStoreRule.Gives(DeepKind.Body, .4));
        Assert.Equal(.5, GroundStoreRule.Gives(DeepKind.Body, 1 / 6.0), 9);
        Assert.Equal(GroundStoreRule.DeepTraces, GroundStoreRule.Gives(DeepKind.Body, 0));
        Assert.Equal(1, GroundStoreRule.Gives(DeepKind.Vein, .01));
        Assert.Equal(GroundStoreRule.DeepTraces, GroundStoreRule.Gives(DeepKind.Vein, 0));
    }

    [Fact]
    public void Precious_ores_lie_in_a_few_veins_and_every_ore_in_one_lump_at_least()
    {
        Assert.Equal(40 * .5 * 100, GroundStoreRule.Store(DeepKind.Body, .5, 1, 100), 9);
        Assert.Equal(10 * 100, GroundStoreRule.Store(DeepKind.Vein, .9, 1, 100), 9);
        Assert.Equal(100, GroundStoreRule.Store(DeepKind.Vein, .001, 1, 100), 9);
        Assert.Equal(100, GroundStoreRule.Store(DeepKind.Body, 0, 1, 100), 9);
    }

    [Fact]
    public void More_found_than_it_held_leaves_none_and_lumps_shrink_to_traces()
    {
        Assert.Equal(0, GroundStoreRule.Left(100, 130));
        Assert.Equal(.25, GroundStoreRule.Left(100, 75));
        Assert.Equal(1, GroundStoreRule.LumpSize(500, 100));
        Assert.Equal(.6, GroundStoreRule.LumpSize(60, 100), 9);
        Assert.Equal(GroundStoreRule.TraceLump, GroundStoreRule.LumpSize(0, 100));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(.5, 2)]
    [InlineData(.1, 10)]
    [InlineData(0, 10)]
    [InlineData(1.2, 1)]
    public void Finds_come_slower_as_the_ground_gives_less(double gives, double times) => Assert.Equal(times, GroundStoreRule.Slower(gives), 9);

    /// <summary>A scanner that never stops, on ordinary ground of the game's own ores: full pace for over a year, and at a tenth of it in the end, never at nothing.</summary>
    [Fact]
    public void Ground_lasts_more_than_a_year_and_never_quite_ends()
    {
        var ores = new (DeepKind Kind, double Share, double Taken)[] { (DeepKind.Body, .55, 0), (DeepKind.Vein, .2, 0), (DeepKind.Vein, .15, 0), (DeepKind.Vein, .1, 0) };
        double days = 0, yearPace = 0;
        for (int find = 0; find < 120; find++)
        {
            double[] gives = ores.Select(static one => one.Share * GroundStoreRule.Gives(one.Kind, GroundStoreRule.Left(GroundStoreRule.Store(one.Kind, one.Share, 1, 1), one.Taken))).ToArray();
            double slower = GroundStoreRule.Slower(gives.Sum());
            days += 3 * slower;
            if (days < 60) yearPace = slower;
            // What is found is what the ground gives most of for what was taken of it: no dice in a test.
            int at = Enumerable.Range(0, ores.Length).OrderByDescending(i => gives[i] / (ores[i].Taken + 1)).First();
            ores[at].Taken += GroundStoreRule.LumpSize(Math.Max(0, GroundStoreRule.Store(ores[at].Kind, ores[at].Share, 1, 1) - ores[at].Taken), 1);
        }
        Assert.InRange(yearPace, 1, 1.35);
        Assert.InRange(days, 400, 3 * 120 * 10);
    }

    [Fact]
    public void A_great_body_carries_a_little_silver()
    {
        // A portion of 45 steel at 1.9 each, half of its trace metals silver.
        Assert.Equal(45 * 1.9 * .05 / 2, GroundStoreRule.TraceIn(45 * 1.9, .5, 1), 9);
        Assert.Equal(0, GroundStoreRule.TraceIn(85, .5, 0));
    }
}
