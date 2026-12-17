using System;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The tank farm's TF8 (Framework 0.758.0; docs/development/tank-farm.md): the heated asphalt pipe keeps warm on a little power a cell, sets solid within hours
/// when its power fails, and runs again once warmed.
/// </summary>
public class HeatedLineTests
{
    static double K(double celsius) => PlantSpec.Kelvin(celsius);

    static readonly HeatedLineSpec Line = new();

    [Fact]
    public void A_warm_line_is_held_on_less_than_its_rating()
    {
        double after = HeatedLineRule.Step(Line, K(150), K(20), true, 3600, out double watts);
        Assert.Equal(K(150), after, 6);
        // 0.35 W a kelvin over 130 K: about 45 W a cell, under the cable's 60.
        Assert.Equal(0.35 * 130, watts, 6);
        Assert.Equal(0.35 * 130, HeatedLineRule.Wants(Line, K(150), K(20)), 6);
        Assert.Equal(60, HeatedLineRule.Wants(Line, K(40), K(20)), 6);
    }

    [Fact]
    public void Without_power_it_sets_within_a_night_and_says_when()
    {
        double hours = HeatedLineRule.HoursToSet(Line, K(150), K(20));
        // A cell holds 20 kJ a kelvin and loses 0.35 W a kelvin: about 16 hours a time constant, so about 8 hours from 150 to 100 °C at 20 °C outside.
        Assert.InRange(hours, 7, 9);
        double after = HeatedLineRule.Step(Line, K(150), K(20), false, hours * 3600, out double watts);
        Assert.Equal(K(100), after, 6);
        Assert.Equal(0, watts);
        Assert.False(HeatedLineRule.Runs(Line, new[] { after - 0.01 }));
        // A hot day keeps it running without power.
        Assert.True(double.IsPositiveInfinity(HeatedLineRule.HoursToSet(Line, K(150), K(110))));
    }

    [Fact]
    public void Warmed_again_it_runs_when_the_hours_to_run_say()
    {
        double hours = HeatedLineRule.HoursToRun(Line, K(20), K(20));
        Assert.InRange(hours, 9, 12);
        double after = HeatedLineRule.Step(Line, K(20), K(20), true, hours * 3600, out _);
        Assert.Equal(K(100), after, 6);
        Assert.True(HeatedLineRule.Runs(Line, new[] { after + 1e-9 }));
        // In hard frost the cable can hold it no higher than the air and 60 / 0.35, about 171 kelvin above: at -80 °C it never runs.
        Assert.True(double.IsPositiveInfinity(HeatedLineRule.HoursToRun(Line, K(-80), K(-80))));
    }

    [Fact]
    public void One_long_look_and_many_short_ones_agree()
    {
        foreach ((double from, bool powered) in new[] { (K(20), true), (K(150), false), (K(120), true) })
        {
            double once = HeatedLineRule.Step(Line, from, K(5), powered, 20 * 3600, out _);
            double many = from;
            for (int i = 0; i < 100; i++) many = HeatedLineRule.Step(Line, many, K(5), powered, 20 * 3600 / 100.0, out _);
            Assert.Equal(once, many, 6);
        }
    }

    [Fact]
    public void One_cold_length_stops_the_whole_line()
    {
        Assert.True(HeatedLineRule.Runs(Line, new[] { K(150), K(140), K(101) }));
        Assert.False(HeatedLineRule.Runs(Line, new[] { K(150), K(140), K(20) }));
        Assert.Equal(K(20), HeatedLineRule.Coldest(new[] { K(150), K(20), K(140) }));
        Assert.True(HeatedLineRule.Runs(Line, Array.Empty<double>()));
    }

    [Fact]
    public void Its_draw_is_shared_evenly_among_the_machines_with_power_of_their_own()
    {
        Assert.Equal(300, HeatedLineRule.Share(900, 3), 6);
        Assert.Equal(0, HeatedLineRule.Share(900, 0));
        Assert.Equal(0, HeatedLineRule.Share(-5, 2));
    }

    [Fact]
    public void Figures_that_could_not_work_are_named()
    {
        Assert.Null(HeatedLineRule.Problem(Line));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { wattsPerCell = 0 }));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { lossWattsPerKelvin = 0 }));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { kjPerKelvin = 0 }));
        Assert.NotNull(HeatedLineRule.Problem(new HeatedLineSpec { flowsCelsius = 160 }));
    }
}
