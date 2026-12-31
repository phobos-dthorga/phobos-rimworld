using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>The sums of finding what the ground holds (docs/development/world/prospecting.md, PR1 to PR13).</summary>
public class ProspectRuleTests
{
    [Theory]
    [InlineData(0.05, GroundGrade.None)]
    [InlineData(0.1, GroundGrade.Poor)]
    [InlineData(0.49, GroundGrade.Poor)]
    [InlineData(0.5, GroundGrade.Fair)]
    [InlineData(1.0, GroundGrade.Fair)]
    [InlineData(1.5, GroundGrade.Rich)]
    public void Ground_is_graded_beside_ordinary_ground(double ratio, GroundGrade grade) => Assert.Equal(grade, ProspectRule.Grade(ratio));

    [Fact]
    public void Ordinary_hills_with_an_ordinary_share_are_ordinary_ground() => Assert.Equal(1.0, ProspectRule.OreRatio(8, 0.2, 0.2), 9);

    [Fact]
    public void An_ore_the_world_has_none_of_is_never_there() => Assert.Equal(0.0, ProspectRule.OreRatio(8, 0.2, 0.0));

    [Fact]
    public void Mountains_could_hold_any_ore_and_flat_land_none()
    {
        Assert.True(ProspectRule.Could(15, 1));
        Assert.True(ProspectRule.Could(8, 1.5));
        Assert.False(ProspectRule.Could(8, 1));
        Assert.False(ProspectRule.Could(4, 1.5));
    }

    [Fact]
    public void Tiles_come_back_from_their_bits_as_they_went()
    {
        var tiles = new HashSet<int> { 0, 7, 8, 1037, 590491 };
        Assert.True(tiles.SetEquals(ProspectRule.Unpack(ProspectRule.Pack(tiles))));
        Assert.Empty(ProspectRule.Unpack(ProspectRule.Pack(new HashSet<int>())));
        Assert.Empty(ProspectRule.Unpack(null));
    }

    [Fact]
    public void A_party_goes_to_rich_ground_near_by_before_ground_nobody_has_seen()
    {
        var stops = new[] { new SurveyStop(5, 1, 1.0, GroundGrade.None), new SurveyStop(9, 2, 0.0, GroundGrade.Rich) };
        Assert.Equal(9, ProspectRule.Next(stops, every: false));
    }

    [Fact]
    public void A_party_does_not_cross_the_area_for_fair_ground_with_unseen_ground_at_its_feet()
    {
        var stops = new[] { new SurveyStop(5, 1, 1.0, GroundGrade.None), new SurveyStop(9, 6, 0.0, GroundGrade.Rich) };
        Assert.Equal(5, ProspectRule.Next(stops, every: false));
    }

    [Fact]
    public void A_party_is_done_when_all_is_seen_and_nothing_good_is_left_unless_told_every_tile()
    {
        var stops = new[] { new SurveyStop(5, 1, 0.2, GroundGrade.Poor) };
        Assert.Null(ProspectRule.Next(stops, every: false));
        Assert.Equal(5, ProspectRule.Next(stops, every: true));
    }

    [Fact]
    public void Of_two_stops_alike_the_same_one_is_always_chosen()
    {
        var a = new SurveyStop(5, 2, 1.0, GroundGrade.None);
        var b = new SurveyStop(9, 2, 1.0, GroundGrade.None);
        Assert.Equal(5, ProspectRule.Next(new[] { a, b }, false));
        Assert.Equal(5, ProspectRule.Next(new[] { b, a }, false));
    }

    [Fact]
    public void Between_two_surveys_the_ground_is_taken_to_be_between_them()
    {
        GroundEstimate? made = ProspectRule.Estimate(new[] { new NearbyGround(1, 2.0), new NearbyGround(1, 1.0) });
        Assert.NotNull(made);
        Assert.Equal(1.5, made!.Value.Ratio, 9);
        Assert.InRange(made.Value.Sure, 0.9, 1.0);
    }

    [Fact]
    public void Nothing_is_guessed_far_from_any_survey()
    {
        Assert.Null(ProspectRule.Estimate(new[] { new NearbyGround(7, 2.0) }));
        Assert.Null(ProspectRule.Estimate(Array.Empty<NearbyGround>()));
        Assert.Null(ProspectRule.Estimate(new[] { new NearbyGround(6, 2.0) }));
    }

    [Fact]
    public void A_sum_added_to_a_tile_at_a_time_is_the_estimate_made_at_once()
    {
        var near = new[] { new NearbyGround(1, 2.0), new NearbyGround(2, .3), new NearbyGround(7, 9.0), new NearbyGround(3, 0.0) };
        EstimateSum sum = default;
        foreach (NearbyGround one in near) sum = sum.With(one);
        Assert.Equal(ProspectRule.Estimate(near), sum.Made);
        Assert.Null(default(EstimateSum).Made);
    }

    [Fact]
    public void What_was_only_looked_at_counts_as_the_middle_of_its_grade()
    {
        foreach (GroundGrade grade in Enum.GetValues<GroundGrade>()) Assert.Equal(grade, ProspectRule.Grade(ProspectRule.Middle(grade)));
    }

    [Fact]
    public void Estimates_come_back_from_a_save_as_they_were()
    {
        var made = new Dictionary<int, GroundEstimate> { [0] = new(0.0, .35), [294_117] = new(1.234, 1.0), [51] = new(80.0, .5) };
        Dictionary<int, GroundEstimate> back = ProspectRule.UnpackEstimates(ProspectRule.PackEstimates(made));
        Assert.Equal(3, back.Count);
        Assert.Equal(1.234, back[294_117].Ratio, 3);
        Assert.Equal(.35, back[0].Sure, 2);
        Assert.Equal(65.5, back[51].Ratio, 1);
        Assert.Empty(ProspectRule.UnpackEstimates(null));
        Assert.Empty(ProspectRule.UnpackEstimates(new byte[6]));
    }

    [Fact]
    public void More_ground_to_compare_takes_longer_but_never_more_than_a_day_at_the_bench()
    {
        Assert.Equal(2.0, ProspectRule.EstimateHours(0));
        Assert.True(ProspectRule.EstimateHours(1500) > ProspectRule.EstimateHours(100));
        Assert.Equal(8.0, ProspectRule.EstimateHours(1_000_000));
    }

    /// <summary>The grades are worth having only if ground of each kind is there to be found: over a made-up world's land, by the sheet's own sums.</summary>
    [Fact]
    public void A_world_holds_ground_of_every_grade_for_a_common_ore_and_a_rare_one()
    {
        var ores = new[] { new GroundOre("Steel", 1), new GroundOre("Silver", .15), new GroundOre("Gold", .15), new GroundOre("Uranium", .1), new GroundOre("Plasteel", .05), new GroundOre("Jade", .1), new GroundOre("ComponentIndustrial", .5) };
        double all = ores.Sum(static ore => ore.Commonality);
        var none = new Dictionary<string, GroundListing>();
        foreach (GroundOre ore in new[] { ores[0], ores[2] })
        {
            var counts = new int[4];
            int looked = 0;
            for (int i = 0; i < 4000; i++)
            {
                double angle = i * 2.399963, y = 1 - 2 * (i + .5) / 4000, r = Math.Sqrt(1 - y * y);
                var facts = new GroundTileFacts { Hills = 1 + i % 4, X = r * Math.Cos(angle), Y = y, Z = r * Math.Sin(angle), WorldSeed = 77 };
                GroundOreReading read = GroundSheetRule.OresOnly(facts, none, none, ores);
                counts[(int)ProspectRule.Grade(ProspectRule.OreRatio(read.Lumps, read.ShareOf(ore.Ore), ore.Commonality / all))]++;
                looked++;
            }
            for (int grade = 0; grade < 4; grade++) Assert.True(counts[grade] > looked * (grade == 0 ? 0.0 : 0.08), ore.Ore + ": " + string.Join(", ", counts));
        }
    }

    [Fact]
    public void The_ore_alone_is_what_the_whole_sheet_says()
    {
        var ores = new[] { new GroundOre("Steel", 1), new GroundOre("Gold", .15) };
        var rocks = new Dictionary<string, GroundListing> { ["Granite"] = new("Granite", Array.Empty<(GroundUse, string, double)>(), new Dictionary<string, double> { ["Gold"] = 2 }) };
        var features = new Dictionary<string, GroundListing> { ["Quarry"] = new("Quarry", Array.Empty<(GroundUse, string, double)>(), new Dictionary<string, double>(), 1.5) };
        var facts = new GroundTileFacts { Rocks = new[] { "Granite", "Slate" }, Features = new[] { "Quarry" }, Hills = 3, X = .3, Y = .5, Z = .2, WorldSeed = 5 };
        GroundSheet sheet = GroundSheetRule.Of(facts, rocks, features, ores);
        GroundOreReading read = GroundSheetRule.OresOnly(facts, rocks, features, ores);
        Assert.Equal(sheet.OreRichness.Value, read.Lumps);
        Assert.Equal(sheet.Ores, read.Shares);
        Assert.Equal(2, read.LeanOf("Gold"));
        Assert.Equal(1, read.LeanOf("Steel"));
    }

    [Theory]
    [InlineData(4.0, 10.0, null, SurveyTurn.No)]
    [InlineData(4.0, 4.9, null, SurveyTurn.Food)]
    [InlineData(4.0, 5.0, null, SurveyTurn.No)]
    [InlineData(4.0, 10.0, 4.9, SurveyTurn.Fuel)]
    [InlineData(4.0, 10.0, 5.0, SurveyTurn.No)]
    [InlineData(4.0, 1.0, 1.0, SurveyTurn.Fuel)]
    public void A_party_turns_back_while_it_can_still_get_home(double home, double food, double? fuel, SurveyTurn turn) => Assert.Equal(turn, ProspectRule.MustTurn(food, fuel, home));

    [Fact]
    public void An_area_takes_longer_the_more_of_it_there_is_and_stopping_everywhere_longest()
    {
        double few = ProspectRule.AreaDays(0, 37, .25, .2), many = ProspectRule.AreaDays(0, 127, .25, .2), every = ProspectRule.AreaDays(127, 0, .25, .2);
        Assert.True(few > 0 && many > few && every > many);
        Assert.Equal(0, ProspectRule.AreaDays(0, 0, .25, .2));
    }
}
