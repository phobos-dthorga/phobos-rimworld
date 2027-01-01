using System;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The neutroamine kettle as it ships (docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC7, FC8, FC17 and FC63 to FC70): begun by hand, and shone on from outside.</summary>
public class NeutroamineKettleTests
{
    const double Look = 0.1;
    /// <summary>Moles of neutrons an hour: the fusor's, which the kettle's own device is measured against.</summary>
    const double Fusor = 0.000026;

    readonly ITestOutputHelper output;

    public NeutroamineKettleTests(ITestOutputHelper output) => this.output = output;

    static double Read(PlantRun run, string reading) => PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(reading)]);

    static PlantRun Fed()
    {
        PlantRun run = ShippedPlants.Make("PhobosPlant_NeutroamineKettle");
        foreach ((string vessel, string substance, double moles) in new[] { ("cage", "Carborane", 20.0), ("oxygen", "LiquidOxygen", 312.0), ("ammonia", "LiquidAmmonia", 700.0) })
        {
            run.VesselOf(vessel).Moles[run.SubstanceOf("PhobosMatter_" + substance)] = moles;
        }
        return run;
    }

    /// <summary>Goes on until the batch is at a step, with so many neutrons whenever it asks, and returns the hours.</summary>
    double To(PlantRun run, string step, double neutrons, double most = 120)
    {
        double hours = 0;
        string last = "";
        for (; run.Batch!.Now?.key != step && hours < most; hours += Look)
        {
            run.Neutrons = run.WantsNeutrons ? neutrons : 0;
            run.Advance(Look, PlantSpec.Kelvin(20), true);
            string now = run.Batch.Now?.key ?? "(none)";
            if (now == last && Math.Abs(hours % 4) > Look / 2) continue;
            last = now;
            output.WriteLine($"{hours,5:0.0} h {now,-14} {run.Batch.Waiting?.waits} " + string.Join(", ",
                Array.ConvertAll(new[] { "pot", "pressure", "unmade", "made", "oxygenReady", "ammoniaReady", "neutrons", "turned" }, key => $"{key} {Read(run, key):0.00}")));
        }
        Assert.Equal(step, run.Batch.Now?.key);
        return hours;
    }

    [Fact]
    public void Nothing_begins_until_somebody_begins_it_and_nothing_can_be_begun_without_its_goods()
    {
        PlantRun run = Fed();
        for (int i = 0; i < 20; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.Null(run.Batch!.Now);
        Assert.True(run.Batch.WaitsToBegin);
        Assert.Equal(PlantCause.Hands, PlantStandingRule.Of(run, 0.5, true, false).Cause);
        Assert.True(run.Batch.Begin());
        Assert.False(run.Batch.Begin());
        Assert.Equal("charging", run.Batch.Now!.key);

        PlantRun empty = ShippedPlants.Make("PhobosPlant_NeutroamineKettle");
        empty.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.False(empty.Batch!.Begin());
        Assert.NotNull(empty.Batch.Waiting);
    }

    [Theory]
    [InlineData(1, 18, 30)]
    [InlineData(1 / 3.0, 55, 75)]
    [InlineData(2, 10, 20)]
    public void A_batch_takes_about_a_day_by_the_fusor_and_longer_or_shorter_by_another_source(double strength, double least, double most)
    {
        PlantRun run = Fed();
        run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.True(run.Batch!.Begin());
        double hours = To(run, "ready", Fusor * strength);
        Assert.InRange(hours, least, most);
        Assert.InRange(Read(run, "made"), 1.6, 1.8);
        Assert.InRange(Read(run, "unmade"), 0, 0.011);
        Assert.InRange(Read(run, "cageLeft"), 1.37, 1.4);
    }

    [Fact]
    public void A_bed_takes_twice_the_ammonia_and_no_longer_to_put_the_amine_on()
    {
        PlantRun run = Fed();
        run.Fit(ShippedPlants.Upgrades["PhobosChemistry_UpgradeAminationBed"].changes);
        run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.True(run.Batch!.Begin());
        Assert.InRange(To(run, "ready", Fusor), 18, 30);
        Assert.InRange(Read(run, "made"), 1.6, 1.8);
        Assert.InRange(Read(run, "ammoniaLeft"), 5.8, 6.1);
    }

    [Fact]
    public void Without_neutrons_it_waits_at_their_step_and_says_so()
    {
        PlantRun run = Fed();
        run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.True(run.Batch!.Begin());
        To(run, "shining", 0);
        for (int i = 0; i < 100; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.Equal("shining", run.Batch.Now!.key);
        Assert.Contains("neutrons", run.Batch.Waiting!.waits);
        Assert.True(run.WantsNeutrons);
        Assert.Equal(0, Read(run, "turned"), 6);
    }

    [Fact]
    public void A_source_outside_must_draw_more_than_its_neutrons_give()
    {
        PlantRun run = Fed();
        NuclearStep step = run.Plant.Reactions[2].Nuclear!;
        Assert.NotNull(NeutronSourceRule.Outside(Fusor, 1, step.Change, 0));
        Assert.Null(NeutronSourceRule.Outside(Fusor, 50, step.Change, 0));
    }
}
