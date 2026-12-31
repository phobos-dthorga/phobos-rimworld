using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A machine that turns itself down before the batteries on its line run flat (HM152): the rule, and every plant that ships with it.</summary>
public class PlantEaseRuleTests
{
    [Theory]
    [InlineData(0.80, 0)]
    [InlineData(0.41, 0)]
    [InlineData(0.39, 1)]
    [InlineData(0.26, 1)]
    [InlineData(0.24, 2)]
    [InlineData(0.05, 2)]
    public void It_goes_down_a_step_at_a_time_and_is_off_well_before_flat(double share, int steps) => Assert.Equal(steps, PlantEaseRule.Steps(share, false, 2, 0));

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.2)]
    [InlineData(0.39)]
    public void Batteries_that_gain_never_turn_it_down_however_low_they_are(double share) => Assert.Equal(0, PlantEaseRule.Steps(share, true, 2, 0));

    [Fact]
    public void It_comes_back_only_as_they_gain_and_a_little_past_where_it_went()
    {
        Assert.Equal(2, PlantEaseRule.Steps(0.35, false, 2, 2));
        Assert.Equal(2, PlantEaseRule.Steps(0.27, true, 2, 2));
        Assert.Equal(1, PlantEaseRule.Steps(0.31, true, 2, 2));
        Assert.Equal(1, PlantEaseRule.Steps(0.42, true, 2, 1));
        Assert.Equal(0, PlantEaseRule.Steps(0.46, true, 2, 1));
    }

    /// <summary>
    /// A night on batteries: a cell of 5 kW and lamps of 0.4 on a line that gives nothing. Left alone it empties them; turned down, the lamps still burn at dawn.
    /// </summary>
    [Fact]
    public void A_night_on_batteries_leaves_the_lamps_burning()
    {
        double Dawn(bool eases)
        {
            const double Full = 40, Lamps = 0.4;
            double[] draws = { 5, 2.35, 0 };
            double held = Full;
            int steps = 0;
            for (int look = 0; look < 120; look++)
            {
                if (eases) steps = PlantEaseRule.Steps(held / Full, false, 2, steps);
                held = Math.Max(0, held - (draws[steps] + Lamps) / 10);
            }
            return held / Full;
        }
        Assert.Equal(0, Dawn(false));
        Assert.InRange(Dawn(true), 0.12, 0.4);
    }

    public static IEnumerable<object[]> Easing => ShippedPlants.Plants.Where(plant => plant.Value.EaseControl >= 0).Select(plant => new object[] { plant.Key });

    [Fact]
    public void The_machines_that_draw_the_most_have_it() =>
        Assert.Superset(new HashSet<string> { "PhobosPlant_HydrogenCell", "PhobosPlant_CryogenicAirPlant", "PhobosPlant_UreaWorks" }, Easing.Select(row => (string)row[0]).ToHashSet());

    /// <summary>Each step is an option lower than the one before, the last is off or at rest, and the player's own choice stands all the while.</summary>
    [Theory]
    [MemberData(nameof(Easing))]
    public void Each_plants_steps_go_down_to_off_and_leave_the_players_choice(string plant)
    {
        PlantRun run = ShippedPlants.Make(plant);
        int control = run.Spec.EaseControl;
        ControlSpec setting = run.Spec.controls[control];
        int chosen = setting.Start;
        run.Choose(control, chosen);
        // Off, or where standing cold would spoil it, hot and at rest: a blast furnace is banked, and an open hearth finishes its heat and holds (Framework 0.1053.0).
        ControlOption lowest = setting.options.First(option => option.key == setting.easesTo[^1]);
        Assert.True(lowest.off || lowest.rests, lowest.key + " still works");
        int last = chosen;
        for (int steps = 1; steps <= setting.easesTo.Count; steps++)
        {
            run.EaseTo(steps);
            Assert.True(run.Option(control) < last, "each step is an option before the last");
            last = run.Option(control);
            Assert.True(run.Eased);
            Assert.Equal(chosen, run.Chosen[control]);
        }
        Assert.Equal(lowest.off, run.EasedOff && run.ShutOff);
        if (lowest.off) Assert.Equal(PlantCause.SparesBatteries, PlantStandingRule.Of(run, 0.1, true, false).Cause);
        // A line gone flat is a power cut, whatever it had done before.
        Assert.Equal(PlantCause.NoPower, PlantStandingRule.Of(run, 0.1, false, false).Cause);
        run.EaseTo(0);
        Assert.False(run.Eased || run.ShutOff);
        Assert.Equal(chosen, run.Option(control));
    }

    [Theory]
    [MemberData(nameof(Easing))]
    public void One_already_lower_is_never_turned_up(string plant)
    {
        PlantRun run = ShippedPlants.Make(plant);
        int control = run.Spec.EaseControl;
        ControlSpec setting = run.Spec.controls[control];
        int lower = setting.options.FindIndex(option => option.key == setting.easesTo[0]), off = setting.options.FindIndex(option => option.off);
        run.Choose(control, lower);
        run.EaseTo(1);
        Assert.Equal(lower, run.Option(control));
        Assert.False(run.Eased);
        run.Choose(control, off);
        run.EaseTo(1);
        Assert.Equal(off, run.Option(control));
        Assert.False(run.Eased);
        Assert.Equal(PlantCause.SwitchedOff, PlantStandingRule.Of(run, 0.1, true, false).Cause);
    }
}
