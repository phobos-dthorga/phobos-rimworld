using System;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The kerosene still and the cryogenic air plant (Chemistry 0.3.0; docs/development/fractional-distillation.md, FD1 and FD2): run on their shipped blueprints for days,
/// fed as a well-run colony feeds them, they make what the record says, at about the power it says.
/// </summary>
public class RocketFuelPlantTests
{
    const string Still = "PhobosPlant_KeroseneStill", AirPlant = "PhobosPlant_CryogenicAirPlant";
    const double Look = 0.1;

    readonly ITestOutputHelper output;
    public RocketFuelPlantTests(ITestOutputHelper output) => this.output = output;

    static double C(PlantRun run, string vessel) => run.VesselOf(vessel).Kelvin - 273.15;

    static double Read(PlantRun run, string reading) => PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(reading)]);

    static double Kilograms(PlantRun run, string vessel, params string[] substances) =>
        substances.Sum(name => run.Spec.substances.Contains(name) ? Substance(run, name).Kilograms(run.VesselOf(vessel).Moles[run.SubstanceOf(name)]) : 0);

    static string Holds(PlantRun run, string vessel) => vessel + ": " + string.Join(", ", run.Spec.substances.Select((name, i) => (name, moles: run.VesselOf(vessel).Moles[i]))
        .Where(s => s.moles > 0.01).Select(s => $"{s.name.Replace("PhobosMatter_", "")} {s.moles:F1}"));

    static Substance Substance(PlantRun run, string name) => run.Plant.Substances[run.SubstanceOf(name)];

    /// <summary>Runs a plant for warm-up days, then counts what reaches two stores over the counted days; the stores are emptied each look, as haulers would.</summary>
    static (double first, double second, double kilowatts, PlantRun run) Make(string plant, string vesselOne, string[] one, string vesselTwo, string[] two, int warmUp, int counted,
        string? firing = null, string? upgrade = null)
    {
        PlantRun run = ShippedPlants.Make(plant);
        if (upgrade != null) run.Fit(ShippedPlants.Upgrades[upgrade].changes);
        if (firing != null) run.Choose(0, run.Spec.controls[0].options.FindIndex(option => option.key == firing));
        double first = 0, second = 0, joules = 0;
        int looks = (int)Math.Round((warmUp + counted) * 24 / Look), from = (int)Math.Round(warmUp * 24 / Look);
        for (int i = 0; i < looks; i++)
        {
            if (i % 240 == 0) ShippedPlants.Tend(run);
            double before = run.Plant.ElectricJoules;
            run.Advance(Look, PlantSpec.Kelvin(15), true);
            if (i >= from)
            {
                first += Kilograms(run, vesselOne, one);
                second += Kilograms(run, vesselTwo, two);
                joules += run.Plant.ElectricJoules - before;
            }
            ShippedPlants.Feed(plant, run);
        }
        return (first / counted, second / counted, joules / (counted * 24 * 3600 * 1000), run);
    }

    static readonly string[] Cuts = { "PhobosMatter_Kerosene", "PhobosMatter_Naphtha", "PhobosMatter_GasOil" };

    [Fact]
    public void The_still_makes_rocket_kerosene_and_gives_the_rest_back_as_chemfuel()
    {
        (double drum, double ends, double kilowatts, PlantRun run) = Make(Still, "kerosene", Cuts, "ends", Cuts, 2, 3);
        (double kerosene, _, _, _) = Make(Still, "kerosene", new[] { "PhobosMatter_Kerosene" }, "ends", Cuts, 2, 3);
        double purity = kerosene / drum;
        output.WriteLine($"kerosene drum {drum:F1} kg/day ({purity:P1} kerosene), chemfuel back {ends:F1} kg/day, {kilowatts:F2} kW, kettle {Read(run, "kettle"):F0} C, " +
            $"column {C(run, "column"):F0} C, first pass {C(run, "hot"):F0} C, {kilowatts * 24 / kerosene:F2} kWh/kg");
        foreach (string v in new[] { "kettle", "column", "hot", "stripper", "cold" }) output.WriteLine(Holds(run, v));
        Assert.InRange(kerosene, 15, 45);
        Assert.InRange(purity, 0.85, 1);
        Assert.InRange(kilowatts, 0.5, 3);
    }

    [Fact]
    public void The_crude_column_splits_crude_into_its_cuts()
    {
        const string Column = "PhobosPlant_CrudeColumn";
        (double drum, double chemfuel, double kilowatts, PlantRun run) = Make(Column, "kerosene", Cuts, "ends", Cuts, 2, 3);
        (double kerosene, double asphalt, _, _) = Make(Column, "kerosene", new[] { "PhobosMatter_Kerosene" }, "residue", new[] { "PhobosMatter_Residue" }, 2, 3);
        (double gas, double residueDrum, _, PlantRun after) = Make(Column, "gas", new[] { "PhobosMatter_Propane" }, "residue", Cuts.Append("PhobosMatter_Residue").ToArray(), 2, 3);
        double crude = (drum + chemfuel + gas + residueDrum);
        double purity = kerosene / drum;
        output.WriteLine($"crude {crude:F0} kg/day: kerosene drum {drum:F1} ({purity:P1} kerosene), chemfuel {chemfuel:F1}, gas {gas:F1}, asphalt {asphalt:F1} " +
            $"({asphalt / residueDrum:P1} residue), {kilowatts:F2} kW, furnace {C(run, "kettle"):F0} C, column {C(run, "column"):F0} C, first pass {C(run, "hot"):F0} C");
        foreach (string v in new[] { "feed", "kettle", "column", "hot", "stripper", "cold" }) output.WriteLine(Holds(run, v));
        Assert.InRange(crude, 150, 600);
        Assert.InRange(kerosene, 15, 90);
        Assert.InRange(purity, 0.85, 1);
        Assert.InRange(asphalt / residueDrum, 0.9, 1);
        Assert.InRange(chemfuel / crude, 0.3, 0.55);
        Assert.InRange(kilowatts, 1, 6);
    }

    /// <summary>The owner's answer of 14 Dec 2026: the column's capacity is set by its firing, as Rimefeller's cracker's is, and every step keeps its cuts clean.</summary>
    [Theory]
    [InlineData("half", 0.5)]
    [InlineData("more", 1.5)]
    [InlineData("double", 2)]
    public void The_crude_column_makes_more_for_more_power_and_keeps_its_cuts_clean(string firing, double times)
    {
        const string Column = "PhobosPlant_CrudeColumn";
        (double fullKerosene, double fullAsphalt, double fullKw, _) = Make(Column, "kerosene", new[] { "PhobosMatter_Kerosene" }, "residue", new[] { "PhobosMatter_Residue" }, 2, 3);
        (double kerosene, double asphalt, double kilowatts, PlantRun run) = Make(Column, "kerosene", new[] { "PhobosMatter_Kerosene" }, "residue", new[] { "PhobosMatter_Residue" }, 2, 3, firing);
        (double drum, _, _, _) = Make(Column, "kerosene", Cuts, "residue", Cuts, 2, 3, firing);
        double purity = kerosene / drum;
        output.WriteLine($"{firing}: kerosene {kerosene:F1} kg/day ({kerosene / fullKerosene:F2} x full, {purity:P1}), asphalt {asphalt:F1} ({asphalt / fullAsphalt:F2} x), " +
            $"{kilowatts:F2} kW ({kilowatts / fullKw:F2} x), furnace {C(run, "kettle"):F0} C, column {C(run, "column"):F0} C, first pass {C(run, "hot"):F0} C");
        // Kerosene grows faster than the firing: worked harder, the condenser cuts it cleaner. Turned down to half it cuts poorly, and its furnace's
        // lagging loses the same heat, so half is for saving power, not for making kerosene: as a real column turned down.
        if (times >= 1) Assert.True(kerosene / fullKerosene >= times * 0.8, $"kerosene {kerosene / fullKerosene:F2} x");
        Assert.InRange(asphalt / fullAsphalt, times * 0.8, times * 1.2);
        Assert.InRange(kilowatts / fullKw, times * 0.8, times * 1.3);
        Assert.InRange(purity, 0.85, 1);
    }

    const string TallerColumn = "PhobosChemistry_UpgradeTallerColumn";

    /// <summary>The owner's answer of 14 Dec 2026, "a taller column upgrade unlocks triple": with it the column takes three times the crude and keeps its kerosene clean,
    /// and fitting it costs nothing at full.</summary>
    [Fact]
    public void The_taller_column_lets_the_crude_column_fire_at_triple()
    {
        const string Column = "PhobosPlant_CrudeColumn";
        string[] kerosene = { "PhobosMatter_Kerosene" }, residue = { "PhobosMatter_Residue" };
        (double fullKerosene, double fullAsphalt, double fullKw, _) = Make(Column, "kerosene", kerosene, "residue", residue, 2, 3);
        (double fitted, _, _, _) = Make(Column, "kerosene", kerosene, "residue", residue, 2, 3, null, TallerColumn);
        (double made, double asphalt, double kilowatts, PlantRun run) = Make(Column, "kerosene", kerosene, "residue", residue, 2, 3, "triple", TallerColumn);
        (double drum, _, _, _) = Make(Column, "kerosene", Cuts, "residue", Cuts, 2, 3, "triple", TallerColumn);
        double purity = made / drum;
        output.WriteLine($"full, fitted: kerosene {fitted:F1} ({fitted / fullKerosene:F2} x unfitted); triple: kerosene {made:F1} ({made / fullKerosene:F2} x full, {purity:P1}), " +
            $"asphalt {asphalt:F1} ({asphalt / fullAsphalt:F2} x), {kilowatts:F2} kW ({kilowatts / fullKw:F2} x), furnace {C(run, "kettle"):F0} C");
        Assert.True(fitted >= fullKerosene * 0.95, $"fitted at full {fitted / fullKerosene:F2} x");
        Assert.True(made / fullKerosene >= 3 * 0.8, $"kerosene {made / fullKerosene:F2} x");
        Assert.InRange(asphalt / fullAsphalt, 3 * 0.8, 3 * 1.2);
        Assert.InRange(kilowatts / fullKw, 3 * 0.8, 3 * 1.3);
        Assert.InRange(purity, 0.85, 1);
    }

    /// <summary>An option that needs an upgrade (Framework 0.677.0) names a shipped one that changes its plant, and no control starts at it: what the game's
    /// start-up check says, held here too.</summary>
    [Fact]
    public void Every_option_that_needs_an_upgrade_names_one_for_its_plant()
    {
        int found = 0;
        foreach ((string plant, PlantSpec spec) in ShippedPlants.Plants)
        {
            foreach (ControlSpec control in spec.controls)
            {
                foreach (ControlOption option in control.options.Where(option => option.needs != ""))
                {
                    found++;
                    Assert.True(ShippedPlants.Upgrades.TryGetValue(option.needs, out var upgrade), $"{plant} {control.key} {option.key}: no upgrade {option.needs}");
                    Assert.Contains(plant, upgrade.plants);
                    Assert.NotEqual(control.start, option.key);
                }
            }
        }
        Assert.True(found > 0);
    }

    [Fact]
    public void The_air_plant_makes_liquid_oxygen_and_sends_its_nitrogen_out()
    {
        (double oxygen, double nitrogen, double kilowatts, PlantRun run) = Make(AirPlant, "oxygen", new[] { "PhobosMatter_LiquidOxygen" }, "nitrogen", new[] { "PhobosMatter_Nitrogen" }, 2, 3);
        (double tank, _, _, _) = Make(AirPlant, "oxygen", new[] { "PhobosMatter_LiquidOxygen", "PhobosMatter_LiquidNitrogen" }, "nitrogen", new[] { "PhobosMatter_Nitrogen" }, 2, 3);
        double purity = oxygen / tank;
        output.WriteLine($"liquid oxygen {oxygen:F1} kg/day ({purity:P1} oxygen), nitrogen out {nitrogen:F1} kg/day, {kilowatts:F2} kW, {kilowatts * 24 / oxygen:F2} kWh/kg, " +
            $"high-pressure column {C(run, "lower"):F1} C {run.VesselOf("lower").Bar():F2} bar, sump {C(run, "bottom"):F1} C {run.VesselOf("bottom").Bar():F2} bar");
        foreach (string v in new[] { "warm", "lower", "upper", "sump", "bottom", "back" }) output.WriteLine(Holds(run, v));
        Assert.InRange(oxygen, 15, 45);
        Assert.InRange(purity, 0.85, 1);
        Assert.InRange(kilowatts * 24 / oxygen, 1.5, 6);
    }
}
