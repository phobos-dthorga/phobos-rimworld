using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>How good a tile's land is for a town, and what it does to the towns drawn there (Framework 0.499.0, LM7).</summary>
public class LandQualityRuleTests
{
    static readonly LandInputs Temperate = new(10, 1200, 16, 0.8, River: true, Coast: false, Hills: 2, Caves: false, Pollution: 0, Road: true);
    static readonly LandInputs IceSheet = new(0, 100, -30, 0, River: false, Coast: false, Hills: 1, Caves: false, Pollution: 0, Road: false);

    [Fact]
    public void Kind_land_scores_high_and_an_ice_sheet_low()
    {
        Assert.InRange(LandQualityRule.Score(Temperate), 75, 100);
        Assert.InRange(LandQualityRule.Score(IceSheet), 0, 10);
    }

    [Fact]
    public void The_best_of_everything_is_one_hundred_and_nothing_is_below_none()
    {
        var best = new LandInputs(12, 5000, 18, 1, true, true, 1, true, 0, true);
        Assert.Equal(100.0, LandQualityRule.Score(best), 6);
        Assert.Equal(0.0, LandQualityRule.Score(IceSheet with { Pollution = 1 }));
        Assert.Equal(0.0, LandQualityRule.Score(new LandInputs(double.NaN, double.NaN, double.NaN, double.NaN, false, false, 5, false, 0, false)));
    }

    [Fact]
    public void Pollution_and_mountains_make_land_worse_and_a_river_better()
    {
        double plain = LandQualityRule.Score(Temperate);
        Assert.True(LandQualityRule.Score(Temperate with { Pollution = 0.5 }) < plain);
        Assert.True(LandQualityRule.Score(Temperate with { Hills = 4 }) < plain);
        Assert.True(LandQualityRule.Score(Temperate with { River = false }) < plain);
    }

    [Fact]
    public void Middling_land_changes_nothing_and_a_middle_size_is_never_changed()
    {
        Assert.Equal(1.0, LandQualityRule.SizeFactor(0, 3, 50), 6);
        Assert.Equal(1.0, LandQualityRule.SizeFactor(3, 3, 50), 6);
        Assert.Equal(1.0, LandQualityRule.PeopleFactor(50), 6);
        Assert.Equal(1.0, LandQualityRule.SizeFactor(1, 2, 100), 6);
        Assert.Equal(1.0, LandQualityRule.SizeFactor(2, 0, 100), 6);
    }

    [Fact]
    public void Good_land_favours_the_biggest_kind_three_times_and_poor_land_the_smallest()
    {
        Assert.Equal(3.0, LandQualityRule.SizeFactor(3, 3, 100), 6);
        Assert.Equal(1.0 / 3.0, LandQualityRule.SizeFactor(0, 3, 100), 6);
        Assert.Equal(3.0, LandQualityRule.SizeFactor(0, 3, 0), 6);
        Assert.Equal(1.2, LandQualityRule.PeopleFactor(100), 6);
        Assert.Equal(0.8, LandQualityRule.PeopleFactor(0), 6);
    }

    [Fact]
    public void Grades_run_from_poor_to_rich()
    {
        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, new[] { 5.0, 25, 50, 70, 95 }.Select(LandQualityRule.Grade));
    }

    static readonly string[] None = Array.Empty<string>();
    static readonly List<TownKindChoice> Sizes = new()
    {
        new TownKindChoice(0, 7, 4, None, Size: 0),
        new TownKindChoice(0, 7, 3, None, Size: 1),
        new TownKindChoice(0, 7, 2, None, Size: 2),
        new TownKindChoice(0, 7, 1, None, Size: 3),
        new TownKindChoice(0, 7, 0, new[] { "Metropolis" }, Size: 3),
    };

    static double CityShare(double? land) =>
        Enumerable.Range(0, 4000).Count(seed => TownKindRule.Pick(seed, 4, null, Sizes, land) == 3) / 4000.0;

    [Fact]
    public void Good_land_draws_more_cities_and_poor_land_fewer()
    {
        double plain = CityShare(null), good = CityShare(100), poor = CityShare(0);
        Assert.True(good > plain * 2, $"good {good}, plain {plain}");
        Assert.True(poor < plain / 2, $"poor {poor}, plain {plain}");
        Assert.Equal(plain, CityShare(50), 6);
    }

    [Fact]
    public void Land_never_changes_a_town_whose_plan_names_its_kind()
    {
        for (int seed = 0; seed < 50; seed++) Assert.Equal(4, TownKindRule.Pick(seed, 4, "Metropolis", Sizes, 0));
    }

    [Fact]
    public void Good_land_puts_more_people_in_a_town_and_the_same_town_is_always_the_same()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            Assert.True(TownKindRule.People(seed, 1000, 100) >= TownKindRule.People(seed, 1000));
            Assert.True(TownKindRule.People(seed, 1000, 0) <= TownKindRule.People(seed, 1000));
            Assert.Equal(TownKindRule.People(seed, 1000, 73), TownKindRule.People(seed, 1000, 73));
        }
    }
}
