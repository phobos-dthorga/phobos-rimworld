using System;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The fusor, the heavy water plant and the hydrogen cell's cascade as they ship (docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC57 and FC58).</summary>
public class NeutronMachineTests
{
    const double Look = 0.1;
    /// <summary>Moles of neutrons an hour the fusor gives at full work, as its building says and the kettle's source is measured against.</summary>
    const double Fusor = 0.000026;

    readonly ITestOutputHelper output;

    public NeutronMachineTests(ITestOutputHelper output) => this.output = output;

    static double Read(PlantRun run, string reading) => PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(reading)]);

    static double Hold(PlantRun run, string vessel, string substance, double? moles = null)
    {
        int at = run.SubstanceOf("PhobosMatter_" + substance);
        if (moles is { } set) run.VesselOf(vessel).Moles[at] = set;
        return run.VesselOf(vessel).Moles[at];
    }

    static PlantRun FusorFed()
    {
        PlantRun run = ShippedPlants.Make("PhobosPlant_Fusor");
        Hold(run, "water", "HeavyWater", 599);
        return run;
    }

    [Fact]
    public void A_fusor_works_only_while_it_is_called_and_drinks_four_kilograms_a_batch()
    {
        PlantRun run = FusorFed();
        for (int i = 0; i < 20; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
        Assert.Equal(0, run.Plant.Kilowatts(), 6);
        Assert.Equal(12.0, Read(run, "waterLeft"), 1);
        Assert.Equal(PlantCause.NotCalled, PlantStandingRule.Of(run, Look, true, false).Cause);
        run.Called = true;
        double kilowattHours = 0;
        for (int i = 0; i < 200; i++)
        {
            run.Advance(Look, PlantSpec.Kelvin(20), true);
            kilowattHours += run.Plant.Kilowatts() * Look;
        }
        Assert.InRange(kilowattHours, 155, 161);
        Assert.InRange(12.0 - Read(run, "waterLeft"), 3.8, 4.2);
        Assert.InRange(Read(run, "chamber"), 120, 200);
        Assert.Equal(PlantCause.Working, PlantStandingRule.Of(run, Look, true, false).Cause);
        // A power cut stops it, and its drinking.
        run.Advance(Look, PlantSpec.Kelvin(20), false);
        run.Advance(Look, PlantSpec.Kelvin(20), false);
        Assert.Equal(0, run.Duty(run.Spec.Device("drink")), 6);
    }

    [Fact]
    public void A_fusor_that_ran_dry_says_it_wants_heavy_water()
    {
        PlantRun run = ShippedPlants.Make("PhobosPlant_Fusor");
        run.Called = true;
        for (int i = 0; i < 5; i++) run.Advance(Look, PlantSpec.Kelvin(20), true);
        PlantStanding standing = PlantStandingRule.Of(run, Look, true, false);
        Assert.Equal(PlantCause.NoFeed, standing.Cause);
        Assert.Equal(run.Spec.Vessel("water"), standing.Vessel);
    }

    /// <summary>The owner's ruling, "no reactor of ours, anywhere": with the kettle's step and its own making of neutrons both counted, it draws more than they give.</summary>
    [Fact]
    public void A_fusor_draws_more_than_its_neutrons_give()
    {
        PlantRun kettle = ShippedPlants.Make("PhobosPlant_NeutroamineKettle");
        NuclearStep step = kettle.Plant.Reactions[2].Nuclear!;
        double own = NeutronSourceRule.OwnHeat(ShippedPlants.NeutronSources["PhobosChemistry_Fusor"].bornBy, out string error);
        Assert.Equal("", error);
        PlantRun run = FusorFed();
        run.Called = true;
        run.Advance(1, PlantSpec.Kelvin(20), true);
        double floor = Fusor * NeutronSourceRule.LeastKilowattHours(step, own);
        output.WriteLine($"draws {run.Plant.Kilowatts():0.00} kW, floor {floor:0.00} kW");
        Assert.InRange(floor, 6.5, 7.5);
        Assert.Null(NeutronSourceRule.Outside(Fusor, run.Plant.Kilowatts(), step.Change, own));
        Assert.NotNull(NeutronSourceRule.Outside(Fusor, 6, step.Change, own));
    }

    [Fact]
    public void The_three_sources_stand_as_one_to_three_to_six()
    {
        double fusor = ShippedPlants.NeutronSources["PhobosChemistry_Fusor"].perHour;
        Assert.Equal(Fusor, fusor);
        Assert.InRange(ShippedPlants.NeutronSources["PhobosChemistry_SealedNeutronSource"].perHour / fusor, 0.33, 0.34);
    }

    static PlantRun Works(int days, Action<PlantRun>? each = null)
    {
        PlantRun run = ShippedPlants.Make("PhobosPlant_HeavyWaterPlant");
        for (double hours = 0; hours < days * 24; hours += Look)
        {
            Hold(run, "water", "Water", 3300);
            Hold(run, "trace", "HeavyWater", 50);
            each?.Invoke(run);
            run.Advance(Look, PlantSpec.Kelvin(20), true);
        }
        return run;
    }

    [Fact]
    public void A_heavy_water_plant_makes_about_eight_kilograms_a_day_for_about_five_kilowatts()
    {
        PlantRun run = Works(2);
        output.WriteLine($"held {Read(run, "held"):0.00} made {Read(run, "made"):0.00} power {Read(run, "power"):0.00} hot {Read(run, "hot"):0} cold {Read(run, "cold"):0} gas {Read(run, "gas"):0.0}"
            + $" hot bar {run.VesselOf("hot").Bar():0.00} cold bar {run.VesselOf("cold").Bar():0.00}");
        Assert.InRange(Read(run, "made"), 7.5, 8.2);
        Assert.InRange(Read(run, "power"), 4, 6);
        Assert.InRange(Read(run, "hot"), 120, 131);
        Assert.InRange(Read(run, "cold"), 20, 60);
        // About one of its ten kilograms is in the towers.
        Assert.InRange(Read(run, "gas"), 8.5, 10.2);
        Assert.Equal(PlantCause.Working, PlantStandingRule.Of(run, Look, true, false).Cause);
    }

    [Fact]
    public void A_heavy_water_plant_with_a_full_tank_rests_and_one_without_gas_makes_nothing_and_says_why()
    {
        PlantRun full = Works(4);
        Assert.InRange(Read(full, "held"), 22, 24.1);
        Assert.Equal(0, Read(full, "made"), 3);
        Assert.InRange(Read(full, "power"), 0, 0.01);
        PlantStanding standing = PlantStandingRule.Of(full, Look, true, false);
        Assert.Equal(PlantCause.Full, standing.Cause);
        Assert.Equal(full.Spec.Vessel("tank"), standing.Vessel);

        PlantRun leaked = Works(1, run => Hold(run, "gas", "HydrogenSulphide", 0));
        Assert.Equal(0, Read(leaked, "made"), 1);
        standing = PlantStandingRule.Of(leaked, Look, true, false);
        Assert.Equal(PlantCause.NoFeed, standing.Cause);
        Assert.Equal(leaked.Spec.Vessel("gas"), standing.Vessel);

        // Half its gas, and it makes less.
        PlantRun low = Works(2, run => Hold(run, "gas", "HydrogenSulphide", 60));
        Assert.InRange(Read(low, "made"), 1, 6);
    }

    [Theory]
    [InlineData(false, 0, 0)]
    [InlineData(true, 0.8, 1.05)]
    public void A_cascade_keeps_about_a_kilogram_a_day_and_a_cell_without_one_keeps_none(bool fitted, double least, double most)
    {
        PlantRun run = ShippedPlants.Make("PhobosPlant_HydrogenCell");
        if (fitted) run.Fit(ShippedPlants.Upgrades["PhobosChemistry_UpgradeHeavyWaterCascade"].changes);
        for (double hours = 0; hours < 48; hours += Look)
        {
            ShippedPlants.Feed("PhobosPlant_HydrogenCell", run);
            run.Advance(Look, PlantSpec.Kelvin(20), true);
        }
        Assert.InRange(Read(run, "heavy") / 2, least, most);
    }
}
