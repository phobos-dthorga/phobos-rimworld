using System;
using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What a sibling comp says of whether a store's goods run now (Framework 0.744.0): its hatch gives nothing and a hole lets nothing out while it says no.</summary>
public interface IPlantStoreFlow
{
    /// <summary>Why the store's goods cannot run now, in words for the player, or null.</summary>
    string? NotFlowing(string vessel);
}

/// <summary>Keeps a plant's heated stores hot (<see cref="CompPhobosHeatedStore"/>). The building must have a plant, and its power comp runs the heater.</summary>
public class CompProperties_PhobosHeatedStore : CompProperties
{
    public CompProperties_PhobosHeatedStore() => compClass = typeof(CompPhobosHeatedStore);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant is not { } plant) yield return parentDef.defName + ": CompProperties_PhobosHeatedStore is on a building with no plant";
        else if (!plant.plant.vessels.Exists(vessel => vessel.heating != null)) yield return parentDef.defName + ": CompProperties_PhobosHeatedStore is on a building whose plant has no store with heating figures";
        if (parentDef.GetCompProperties<CompProperties_Power>() == null) yield return parentDef.defName + ": CompProperties_PhobosHeatedStore is on a building with no power comp to run its heater";
    }
}

/// <summary>
/// A store kept hot by its own heater (Framework 0.744.0; docs/development/tank-farm.md, TF5): the asphalt tank. With power its heater warms the store to its
/// thermostat's setting and then draws only what the lagging loses; without power it cools towards the air, and below the heat its goods run at, nothing can be
/// drawn off and a hole lets nothing out until it is warm again. Goods brought in cold are mixed in by their heat. The sums are <see cref="HeatedStoreRule"/>'s,
/// looked at with the plants; a comp beside the building's plant, as the breaches are.
/// </summary>
public sealed class CompPhobosHeatedStore : ThingComp, ISteadyLook, IPlantStoreFlow
{
    /// <summary>How long a store left unlooked at is worked out for at most, hours, as the plant itself is.</summary>
    const double MostHours = 1;
    const double SecondsPerHour = 3600;

    /// <summary>The building's plant: a sibling comp, found when it is set down, so not saved.</summary>
    CompPhobosPlant? comp;
    /// <summary>Each heated store's heat, kelvin, and the kilograms it held at the last look, so what came in since is known; by vessel, saved.</summary>
    List<double> kelvins = new(), heldKilograms = new();
    int lookedTick = -1;
    /// <summary>Whether the heater had power at the last look: worked out again at each, so not saved.</summary>
    bool powered;
    /// <summary>The air round it at the last look, kelvin: read again from the weather when it is set down and at each look, so not saved.</summary>
    double airKelvin = PlantSpec.Kelvin(20);
    /// <summary>
    /// What came in by heated pipe since the last look, kilograms and its heat times them, by vessel (Framework 0.758.0, TF8): it is mixed in at the line's heat,
    /// not the air's. Taken up at the next look, a few seconds later, so not saved: a save between loses only that much of the warmth.
    /// </summary>
    [Unsaved]
    readonly List<double> pipedKilograms = new(), pipedKelvinKilograms = new();

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        comp = parent.GetComp<CompPhobosPlant>();
        if (lookedTick < 0 || !respawningAfterLoad) lookedTick = Find.TickManager.TicksGame;
        airKelvin = PlantSpec.Kelvin(parent.AmbientTemperature);
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    /// <summary>A store's heat now, kelvin: the air's for one never looked at, as a new tank stands at the weather's heat.</summary>
    public double Kelvin(int vessel) => vessel < kelvins.Count ? kelvins[vessel] : airKelvin;

    public void SteadyLook()
    {
        int now = Find.TickManager.TicksGame;
        double hours = ElapsedRule.Hours(now, lookedTick, MostHours);
        lookedTick = now;
        if (!parent.Spawned || comp?.Run is not { } plant) return;
        airKelvin = PlantSpec.Kelvin(parent.AmbientTemperature);
        powered = comp.HasPower;
        comp.SideKilowatts = Look(plant, hours * SecondsPerHour);
        // What its lagging lost warms the room it stands in (Framework 0.771.0, TF9; the owner's card tf9-room-heat, "Lines and the tank both"); outdoors the game
        // takes it nowhere, as it does a heater's.
        if (LostJoules != 0) GenTemperature.PushHeat(parent, (float)LostJoules * comp.Props.roomHeatPerWattSecond);
        if (LostJoules > 0 && Seen.Wants("framework.heated-room", parent, "store"))
            Seen.Note("framework.heated-room", parent, parent.def.defName, "store", new[] { new KeyValuePair<string, double>("watts", LostJoules / Math.Max(1e-9, hours * SecondsPerHour)) });
    }

    /// <summary>The heat its heated stores gave the air round them at the last look, joules (TF9). Worked out again at each look, so not saved.</summary>
    public double LostJoules { get; private set; }

    /// <summary>At each look: what came in is mixed in, and each heated store warms or cools over these seconds. Returns the kilowatts the heaters ask of the grid.</summary>
    public double Look(PlantRun plant, double seconds)
    {
        List<VesselSpec> vessels = plant.Spec.vessels;
        while (kelvins.Count < vessels.Count) kelvins.Add(airKelvin);
        while (heldKilograms.Count < vessels.Count) heldKilograms.Add(0);
        double kilowatts = 0;
        LostJoules = 0;
        for (int v = 0; v < vessels.Count; v++)
        {
            if (vessels[v].heating is not { } heating) continue;
            double held = plant.Held(v), before = kelvins[v];
            // What came in since is at the air's heat (blocks off a stockpile), but what a heated pipe brought, which comes at the line's (TF8): each takes its
            // share of the store's heat.
            double piped = v < pipedKilograms.Count ? pipedKilograms[v] : 0;
            if (held > heldKilograms[v])
            {
                double added = held - heldKilograms[v], hot = Math.Min(piped, added), joules = plant.HeatHeld(v, before);
                double cold = (added - hot) / Math.Max(1e-9, held), warm = hot / Math.Max(1e-9, held);
                double mixed = HeatedStoreRule.Mix(before, joules * (1 - cold - warm), joules * cold, airKelvin);
                kelvins[v] = hot > 0 ? HeatedStoreRule.Mix(mixed, joules * (1 - warm), joules * warm, pipedKelvinKilograms[v] / piped) : mixed;
            }
            if (v < pipedKilograms.Count) pipedKilograms[v] = pipedKelvinKilograms[v] = 0;
            heldKilograms[v] = held;
            double rating = powered ? Watts(heating) : 0, set = PlantSpec.Kelvin(heating.setCelsius), start = kelvins[v], capacity = plant.HeatHeld(v, start);
            kelvins[v] = HeatedStoreRule.Step(start, airKelvin, capacity, rating, heating.lossWattsPerKelvin, set, seconds, out double heaterWatts);
            LostJoules += HeatedStoreRule.Lost(start, kelvins[v], capacity, heaterWatts, seconds);
            // With the power off it goes on asking for its rating, so the grid sees a heater that wants to warm, as the works do.
            kilowatts += HeatedStoreRule.Wants(kelvins[v], airKelvin, Watts(heating), heating.lossWattsPerKelvin, set) / 1000;
            // Seen in play (row 2657, Framework 0.748.0): a heater made stronger by the setting, warming its store on more than its rating.
            double times = FrameworkMod.Settings.storeHeaterTimes;
            if (powered && times > 1f && kelvins[v] < set - 0.5 && Seen.Wants("framework.store-heater", parent, times.ToString("0")))
                Seen.Note("framework.store-heater", parent, parent.def.defName, times.ToString("0"), new[] { new KeyValuePair<string, double>("kilowatts", Watts(heating) / 1000) });
            bool runs = HeatedStoreRule.Runs(kelvins[v], PlantSpec.Kelvin(heating.flowsCelsius));
            // Seen in play (row 2646): a heated store held hot, warming or gone too cold to run, with its heat.
            string state = runs ? "runs" : "cold";
            if (Seen.Wants("framework.heated-store", parent, state))
                Seen.Note("framework.heated-store", parent, parent.def.defName, state, new[] { new KeyValuePair<string, double>("celsius", kelvins[v] - PlantSpec.ZeroCelsius) });
        }
        return kilowatts;
    }

    /// <summary>A heated pipe brought this many kilograms into a store at this heat (TF8); mixed in at the next look.</summary>
    public void Piped(string vessel, double kilograms, double kelvin)
    {
        if (comp?.Run is not { } plant || kilograms <= 0) return;
        int v = plant.Spec.Vessel(vessel);
        if (v < 0) return;
        while (pipedKilograms.Count <= v)
        {
            pipedKilograms.Add(0);
            pipedKelvinKilograms.Add(0);
        }
        pipedKilograms[v] += kilograms;
        pipedKelvinKilograms[v] += kilograms * kelvin;
    }

    public string? NotFlowing(string vessel)
    {
        if (comp?.Run is not { } plant) return null;
        int v = plant.Spec.Vessel(vessel);
        if (v < 0 || plant.Spec.vessels[v].heating is not { } heating || HeatedStoreRule.Runs(Kelvin(v), PlantSpec.Kelvin(heating.flowsCelsius))) return null;
        return "PhobosPlant_TooColdToRun".Translate(Celsius(Kelvin(v)).Named("NOW"), Celsius(PlantSpec.Kelvin(heating.flowsCelsius)).Named("RUNS")).Resolve();
    }

    /// <summary>The heater's watts: its rating times the player's setting (Framework 0.748.0; the owner's card tf-asphalt-heater, "A setting").</summary>
    static double Watts(HeatingSpec heating) => HeatedStoreRule.HeaterWatts(heating.kilowatts, FrameworkMod.Settings.storeHeaterTimes);

    internal static string Celsius(double kelvin) => GenText.ToStringTemperature((float)(kelvin - PlantSpec.ZeroCelsius), "F0");

    /// <summary>Each heated store's line: its heat, and whether it is held, warming or cooling, and how long until it runs or sets.</summary>
    public override string CompInspectStringExtra()
    {
        if (comp?.Run is not { } plant) return "";
        var text = new StringBuilder();
        for (int v = 0; v < plant.Spec.vessels.Count; v++)
        {
            if (plant.Spec.vessels[v].heating is not { } heating) continue;
            double kelvin = Kelvin(v), flows = PlantSpec.Kelvin(heating.flowsCelsius), set = PlantSpec.Kelvin(heating.setCelsius), joules = plant.HeatHeld(v, kelvin);
            NamedArgument now = Celsius(kelvin).Named("NOW"), runs = Celsius(flows).Named("RUNS");
            string label = plant.Spec.vessels[v].label;
            if (!comp.HasPower)
            {
                double hours = HeatedStoreRule.HoursToCool(kelvin, flows, airKelvin, joules, heating.lossWattsPerKelvin);
                text.AppendLine(HeatedStoreRule.Runs(kelvin, flows) && !double.IsInfinity(hours)
                    ? "PhobosPlant_HeatedCooling".Translate(label.CapitalizeFirst().Named("STORE"), now, runs, Duration(hours).Named("TIME")).Resolve()
                    : HeatedStoreRule.Runs(kelvin, flows) ? "PhobosPlant_HeatedNoPowerWarm".Translate(label.CapitalizeFirst().Named("STORE"), now).Resolve()
                    : "PhobosPlant_HeatedNoPowerCold".Translate(label.CapitalizeFirst().Named("STORE"), now, runs).Resolve());
            }
            else if (HeatedStoreRule.Runs(kelvin, flows))
            {
                text.AppendLine((kelvin >= set - 0.5 ? "PhobosPlant_HeatedHeld" : "PhobosPlant_HeatedWarming").Translate(label.CapitalizeFirst().Named("STORE"), now).Resolve());
            }
            else
            {
                double hours = HeatedStoreRule.HoursToWarm(kelvin, flows, airKelvin, joules, Watts(heating), heating.lossWattsPerKelvin);
                text.AppendLine(double.IsInfinity(hours)
                    ? "PhobosPlant_HeatedNeverRuns".Translate(label.CapitalizeFirst().Named("STORE"), now, runs).Resolve()
                    : "PhobosPlant_HeatedWarmingCold".Translate(label.CapitalizeFirst().Named("STORE"), now, runs, Duration(hours).Named("TIME")).Resolve());
            }
        }
        return text.ToString().TrimEndNewlines();
    }

    internal static string Duration(double hours) => ((int)Math.Min(int.MaxValue, Math.Ceiling(hours * GenDate.TicksPerHour))).ToStringTicksToPeriod(allowSeconds: false);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lookedTick, "PhobosHeated_looked", -1);
        Scribe_Collections.Look(ref kelvins, "PhobosHeated_kelvins", LookMode.Value);
        Scribe_Collections.Look(ref heldKilograms, "PhobosHeated_held", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            kelvins ??= new List<double>();
            heldKilograms ??= new List<double>();
        }
    }
}
