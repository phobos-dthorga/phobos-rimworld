using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>One of a plant's stores filled down a chute from whatever plant stands against it and holds the same (<see cref="CompPhobosChute"/>).</summary>
public class CompProperties_PhobosChute : CompProperties
{
    /// <summary>The store it fills, with what, and the store of a neighbour it comes out of.</summary>
    [NoTranslate] public string vessel = "", substance = "", from = "";
    /// <summary>What it says while nothing it could take from stands against it.</summary>
    [MustTranslate] public string wanting = "";

    public CompProperties_PhobosChute() => compClass = typeof(CompPhobosChute);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        PlantSpec? plant = parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant;
        if (plant == null || plant.Vessel(vessel) is not (>= 0 and var at) || !plant.vessels[at].store || !plant.substances.Contains(substance) || from == "")
            yield return parentDef.defName + ": CompProperties_PhobosChute names a store or a substance its plant has not, or no store to take from";
    }
}

/// <summary>
/// A chute between two plants that stand side by side (Framework 0.1050.0; docs/development/machines-and-chemistry/kiln-and-cement.md, HM292): the cement mill takes a
/// kiln's clinker straight, so nobody carries it and it is no good of its own. Several neighbours are taken from in turn. The whole works' sheet shows it as a stream.
/// </summary>
public sealed class CompPhobosChute : ThingComp, ISteadyLook
{
    CompProperties_PhobosChute Props => (CompProperties_PhobosChute)props;
    [Unsaved]
    CompPhobosPlant? plant;
    [Unsaved]
    int next;
    CompPhobosPlant? Plant => plant ??= parent.GetComp<CompPhobosPlant>();

    public string Vessel => Props.vessel;
    public string From => Props.from;
    public string Substance => Props.substance;
    public string Label => DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(Props.substance)?.label ?? Props.substance;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    /// <summary>The plants against it, side to side, with such a store.</summary>
    public List<CompPhobosPlant> Neighbours()
    {
        var found = new List<CompPhobosPlant>();
        foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(parent))
        {
            if (!cell.InBounds(parent.Map) || cell.GetEdifice(parent.Map) is not ThingWithComps other || other == parent || other.Faction != parent.Faction) continue;
            if (other.GetComp<CompPhobosPlant>() is { Run: { } run } there && run.Spec.Vessel(Props.from) >= 0 && run.SubstanceOf(Props.substance) >= 0 && !found.Contains(there)) found.Add(there);
        }
        return found;
    }

    public void SteadyLook()
    {
        if (!parent.Spawned || Plant?.Run is not { } run) return;
        int into = run.Spec.Vessel(Props.vessel), what = run.SubstanceOf(Props.substance);
        double room = run.Stock(into, what).room;
        // Topped up by the half hopper, so a full one looks for nobody.
        if (room < run.Stock(into, what).held) return;
        List<CompPhobosPlant> beside = Neighbours();
        for (int i = 0; i < beside.Count && room > 0.01; i++)
        {
            PlantRun other = beside[(next + i) % beside.Count].Run!;
            double taken = other.Shovel(other.Spec.Vessel(Props.from), other.SubstanceOf(Props.substance), room, new Passage(StreamRoute.Pipe, Props.substance));
            if (taken <= 0) continue;
            run.Put(into, what, taken, new Passage(StreamRoute.Pipe, Props.substance));
            room -= taken;
            if (Seen.Wants("framework.chute", parent)) Seen.Note("framework.chute", parent, parent.def.defName, null, new[] { new KeyValuePair<string, double>("kilograms", taken) });
        }
        next++;
    }

    public override string CompInspectStringExtra() => parent.Spawned && Props.wanting != "" && Neighbours().Count == 0 ? Props.wanting : "";
}
