using System.Collections.Generic;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using Verse;

namespace Phobos.Framework.Plants;

// Framework 0.831.0 (docs/development/machine-systems.md, the owner's card ms-plant-readings-as-quantities, "Move them now"): a Chemistry works'
// readings are quantities of the shared machine model. Each works carries a machine comp whose one system mirrors its readings: their stages are the
// model's, walked by the model's walk, so they may carry the model's effects (a message, a letter, a stop, a slowdown), and the works has a Machine tab
// beside its painted window. The figures stay the works' own sums (PlantRun, PlantReading); the model reads them, it does not integrate them.

/// <summary>
/// The system a works' readings make (Framework 0.831.0): one quantity for each reading, in the same order, with its stages and the effects its plant Def
/// names for them. Made at start-up from the plant Def, never written in XML; its defName names the saved graphs' and the log's lines, so it is stable.
/// </summary>
public class PhobosPlantReadingsSystemDef : PhobosBuildingSystemDef
{
    /// <summary>The prefix of its defName, before the plant Def's own.</summary>
    public const string Prefix = "PhobosPlantReadings_";

    [Unsaved] public PhobosPlantDef? plant;

    public static PhobosPlantReadingsSystemDef Of(PhobosPlantDef plant, string label)
    {
        var system = new PhobosPlantReadingsSystemDef
        {
            defName = Prefix + plant.defName,
            label = label,
            plant = plant,
            workerClass = typeof(PlantReadingsWorker),
        };
        foreach (ReadingSpec reading in plant.plant.readings)
        {
            var quantity = new QuantitySpec
            {
                name = reading.key,
                label = reading.label,
                min = (float)reading.least,
                max = (float)reading.most,
                startsAt = QuantityStart.Value,
                // Worked out from the works at every look, so never integrated and never saved: the works saves its own state.
                derivedFrom = new List<MachineInput>(),
                // The works' inspect text says each reading not as it should be, as it always has.
                inspectLine = false,
            };
            foreach (ReadingStage stage in reading.stages)
            {
                quantity.stages.Add(new StageSpec
                {
                    from = (float)stage.from,
                    to = (float)stage.to,
                    label = stage.label,
                    notable = stage.level != ReadingLevel.Fine,
                    effects = plant.EffectsOf(reading.key, stage.key),
                });
            }
            system.quantities.Add(quantity);
        }
        return system;
    }
}

/// <summary>
/// Runs a works' readings as a system of the model (Framework 0.831.0): each look sets every quantity to what its reading read, and the model walks their
/// stages and applies their effects. The works keeps its own graphs (a sample each look, saved under its old keys), says its own readings and writes its own
/// log lines and sounds as a stage is entered, as it did before.
/// </summary>
public sealed class PlantReadingsWorker : MachineSystemWorker
{
    static CompPhobosPlant? PlantOf(MachineContext context) => (context.Host.Thing as ThingWithComps)?.GetComp<CompPhobosPlant>();

    public override void Initialise(MachineContext context) => UpdateDerived(context);

    public override void Advance(MachineContext context, double hours) => UpdateDerived(context);

    /// <summary>Every quantity is its reading, unclamped: a stage beyond a graph's range still holds.</summary>
    public override void UpdateDerived(MachineContext context)
    {
        if (PlantOf(context) is not { } plant) return;
        double[] values = context.Machine.values;
        for (int i = 0; i < values.Length; i++) values[i] = plant.Reading(i);
    }

    /// <summary>Not before the works has been looked at since the load, when its readings read nought.</summary>
    public override bool Ready(MachineContext context) => PlantOf(context) is { Looks: > 0 };

    public override string? Words(MachineContext context, int quantity, double value) =>
        PlantOf(context) is { } plant && quantity < plant.Readings.Count ? PlantWords.Value(plant.Readings[quantity], value) : null;

    public override HistoryRing? History(MachineContext context, int quantity) => PlantOf(context)?.History(quantity);

    public override bool KeepsOwnHistory => true;

    public override bool StageChanged(MachineContext context, int quantity, StageSpec? entered, int index)
    {
        PlantOf(context)?.StageEntered(quantity, index);
        return true;
    }
}

/// <summary>Gives every works with readings its machine comp at start-up (Framework 0.831.0), before any is made, so no Def has to list it.</summary>
public static class PlantMachines
{
    static readonly Dictionary<PhobosPlantDef, PhobosPlantReadingsSystemDef> systems = new();

    /// <summary>The system a plant's readings make, or null for a plant with none.</summary>
    public static PhobosPlantReadingsSystemDef? SystemOf(PhobosPlantDef? plant) =>
        plant != null && systems.TryGetValue(plant, out PhobosPlantReadingsSystemDef? system) ? system : null;

    /// <summary>
    /// Each building with a works that has readings gets the system: on its machine comp where it has one (a generator hall with a day tank), which goes
    /// on looking at itself; otherwise on a machine comp of its own, which the works looks at. A holder with no readings gets none. How many were joined.
    /// </summary>
    public static int Join()
    {
        int joined = 0;
        string label = "PhobosPlant_Readings".Translate().Resolve().ToLowerInvariant();
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.GetCompProperties<CompProperties_PhobosPlant>()?.plant is not { plant.readings.Count: > 0 } plant) continue;
            if (!systems.TryGetValue(plant, out PhobosPlantReadingsSystemDef? system)) systems[plant] = system = PhobosPlantReadingsSystemDef.Of(plant, label);
            if (def.GetCompProperties<CompProperties_PhobosMachine>() is { } machine)
            {
                if (!machine.systems.Contains(system)) machine.systems.Add(system);
            }
            else
            {
                var own = new CompProperties_PhobosMachine { lookedBySibling = true };
                own.systems.Add(system);
                def.comps.Add(own);
            }
            joined++;
        }
        return joined;
    }
}
