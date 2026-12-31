using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>On a works that takes in what leaks from the machines on its pipe (Framework 0.1055.0; docs/development/machines-and-chemistry/cell-hall.md, HM161): a chlorine absorber.</summary>
public class CompProperties_PhobosLeakCatcher : CompProperties
{
    /// <summary>The store it takes the leak into, which need be no pipe's, and the substance it takes.</summary>
    [NoTranslate] public string vessel = "", substance = "";
    /// <summary>What it must hold to do so: a store and kilograms in it. An absorber with no caustic liquor catches nothing.</summary>
    [NoTranslate] public string needs = "";
    public float needsKilograms = 1f;

    public CompProperties_PhobosLeakCatcher() => compClass = typeof(CompPhobosLeakCatcher);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        PlantSpec? plant = parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant;
        if (plant == null) yield return "PhobosLeakCatcher: it is on a building with no plant";
        else if (plant.Vessel(vessel) is var into && (into < 0 || !plant.vessels[into].store) || !plant.substances.Contains(substance) || needs != "" && plant.Vessel(needs) < 0)
            yield return "PhobosLeakCatcher: its vessel, substance or needs is not the plant's";
    }
}

/// <summary>
/// What a machine on the same pipe leaks goes into this one's store, as long as it has power, its liquor and room (Framework 0.1055.0, HM161).
/// <para>Cost: nothing while nothing leaks; then a look along the pipes for each leak each 250 ticks.</para>
/// </summary>
public sealed class CompPhobosLeakCatcher : ThingComp
{
    CompProperties_PhobosLeakCatcher Props => (CompProperties_PhobosLeakCatcher)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<CompPhobosLeakCatcher>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<CompPhobosLeakCatcher>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    /// <summary>Whether it would take a leak now.</summary>
    public bool Ready => parent.GetComp<CompPhobosPlant>() is { Run: { Stopped: false } run } && parent.GetComp<CompPowerTrader>() is not { PowerOn: false }
        && (Props.needs == "" || run.Held(run.Spec.Vessel(Props.needs)) >= Props.needsKilograms);

    public override string CompInspectStringExtra() => Ready ? "PhobosChlorine_CatcherReady".Translate().Resolve() : "PhobosChlorine_CatcherIdle".Translate().Resolve();

    /// <summary>Gives a leak of some kilograms from a machine's store to the catchers on its pipes. Returns the kilograms they took.</summary>
    public static double Catch(CompPhobosPlant from, string vessel, string substance, double kilograms)
    {
        if (kilograms <= 0 || !from.parent.Spawned || MapRegistry<CompPhobosLeakCatcher>.On(from.parent.Map).Count == 0) return 0;
        double left = kilograms;
        foreach (PipeKind kind in new[] { PipeKind.Gas, PipeKind.Liquid })
        {
            foreach ((_, List<(CompPhobosPlant machine, PlantPort port)> stores) in MapComponent_PhobosPipes.For(from.parent.Map, kind).Joins().ToList())
            {
                if (!stores.Exists(store => store.machine == from && store.port.vessel == vessel)) continue;
                foreach (CompPhobosPlant machine in stores.Select(static store => store.machine).Distinct())
                {
                    if (left <= 0 || machine.parent.GetComp<CompPhobosLeakCatcher>() is not { Ready: true } catcher || catcher.Props.substance != substance) continue;
                    double took = machine.Run!.Put(machine.Run.Spec.Vessel(catcher.Props.vessel), machine.Run.SubstanceOf(substance), left);
                    left -= took;
                    if (took > 0 && Seen.Wants("chemistry.leak-caught", machine.parent))
                        Seen.Note("chemistry.leak-caught", machine.parent, from.parent.def.defName, null, new[] { new KeyValuePair<string, double>("kilograms", took) });
                }
            }
        }
        return Math.Max(0, kilograms - left);
    }
}
