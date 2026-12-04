using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Places that only make power, and what becomes of a line across the country (Framework 0.457.0).</summary>
public class PowerStationRuleTests
{
    [Fact]
    public void The_wind_gives_a_third_of_its_best_over_a_year_and_never_jumps()
    {
        List<double> year = Enumerable.Range(0, 60 * 24).Select(hour => PowerStationRule.Wind(4711, hour)).ToList();
        Assert.InRange(year.Average(), 0.26, 0.40);
        Assert.All(year, share => Assert.InRange(share, 0, 1));
        for (int i = 1; i < year.Count; i++) Assert.InRange(Math.Abs(year[i] - year[i - 1]), 0, 1.0 / 6 + 1e-9);
        Assert.True(year.Count(share => share < 0.05) > 0 && year.Count(share => share > 0.8) > 0);
        Assert.Equal(PowerStationRule.Wind(4711, 100), PowerStationRule.Wind(4711, 100));
        Assert.NotEqual(PowerStationRule.Wind(4711, 100), PowerStationRule.Wind(4712, 100));
    }

    [Fact]
    public void A_dam_lives_on_rain_and_freezes_slowly()
    {
        Assert.Equal(1, PowerStationRule.Dam(1500, 10), 6);
        Assert.Equal(0.5, PowerStationRule.Dam(100, 10), 6);
        Assert.Equal(1.2, PowerStationRule.Dam(9000, 10), 6);
        Assert.Equal(0.4, PowerStationRule.Dam(1500, -40), 6);
        Assert.InRange(PowerStationRule.Dam(1500, -7.5), 0.69, 0.71);
    }

    [Fact]
    public void A_solar_field_wants_sun_and_little_cloud()
    {
        Assert.Equal(1, PowerStationRule.Solar(1, 0), 6);
        Assert.Equal(0, PowerStationRule.Solar(0, 0), 6);
        Assert.InRange(PowerStationRule.Solar(1, 3000), 0.54, 0.56);
    }

    [Fact]
    public void Heat_comes_up_at_about_one_place_in_a_hundred_and_always_the_same_ones()
    {
        int hot = Enumerable.Range(0, 50000).Count(place => PowerStationRule.Hot(place, 12345, 100));
        Assert.InRange(hot, 400, 600);
        Assert.NotEqual(Enumerable.Range(0, 5000).Where(place => PowerStationRule.Hot(place, 1, 100)), Enumerable.Range(0, 5000).Where(place => PowerStationRule.Hot(place, 2, 100)));
        Assert.False(PowerStationRule.Hot(5, 5, 0));
    }

    [Fact]
    public void Nobody_seeing_to_a_place_costs_it_slowly_and_never_all()
    {
        Assert.Equal(1, PowerStationRule.Sound(30, 30, 120, 0.4), 6);
        Assert.Equal(0.7, PowerStationRule.Sound(75, 30, 120, 0.4), 6);
        Assert.Equal(0.4, PowerStationRule.Sound(5000, 30, 120, 0.4), 6);
    }

    [Fact]
    public void A_fallen_wire_burns_only_hot_dry_country()
    {
        Assert.Equal(0, PowerLineLifeRule.FireChance(25, 500, 25, 40, 0.6));
        Assert.Equal(0.6, PowerLineLifeRule.FireChance(45, 0, 25, 40, 0.6), 6);
        Assert.True(PowerLineLifeRule.FireChance(38, 400, 25, 40, 0.6) > PowerLineLifeRule.FireChance(30, 400, 25, 40, 0.6));
        Assert.True(PowerLineLifeRule.FireChance(38, 400, 25, 40, 0.6) > PowerLineLifeRule.FireChance(38, 2200, 25, 40, 0.6));
    }

    [Fact]
    public void Places_on_one_wire_are_one_net()
    {
        Dictionary<int, int> nets = PowerLineLifeRule.Nets(new[] { (1, 2), (3, 2), (7, 8) });
        Assert.Equal(nets[1], nets[3]);
        Assert.NotEqual(nets[1], nets[7]);
        Assert.False(nets.ContainsKey(5));
    }

    [Fact]
    public void A_place_that_only_makes_power_gives_before_a_home_does_however_near_the_home()
    {
        List<FlowSpan> line = Enumerable.Range(0, 10).Select(i => new FlowSpan { A = i, B = i + 1, Ohms = 330 }).ToList();
        var dam = new FlowFeeder { Node = 10, Most = 2500 };
        var home = new FlowFeeder { Node = 0, Most = 10000, Rank = 1 };
        var town = new FlowUser { Node = 1, Wants = 4000 };
        PowerFlowRule.Solve(line, new[] { home, dam }, new[] { town }, 12700);
        Assert.Equal(4000, town.Gets, 0);
        Assert.InRange(dam.Sent, 2499, 2500.1);
        Assert.InRange(home.Sent, 1500, 1900);
    }
}
