using System;
using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

/// <summary>
/// What people do at a plant with their hands (Framework 0.426.0): carry goods in and out through its <see cref="PlantHatch"/>es and light its fire. The work givers
/// and drivers call this; what is worth a walk is <see cref="PlantGoodsRule"/>'s.
/// </summary>
public static class PlantHands
{
    /// <summary>The faction's plants on a map.</summary>
    public static IEnumerable<CompPhobosPlant> On(Map map, Faction faction)
    {
        IReadOnlyList<CompPhobosPlant> all = MapRegistry<CompPhobosPlant>.On(map);
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].parent.Faction == faction && all[i].Run != null) yield return all[i];
        }
    }

    /// <summary>What a hatch's store holds of its goods and has room for, of its first goods (Framework 0.669.0: a mixture counts all its substances).</summary>
    public static (double held, double room) Stock(CompPhobosPlant comp, PlantHatch hatch) =>
        comp.Run!.Stock(comp.Run.Spec.Vessel(hatch.vessel), hatch.Substances(comp.Run), hatch.Shares(hatch.goods.Count > 0 ? hatch.goods[0] : null));

    // ---- In ----

    /// <summary>The job that brings the first goods to be had to the first hatch that wants them, or null (with a reason for the right-click menu).</summary>
    public static Job? BringJob(Pawn pawn, CompPhobosPlant comp, bool forced)
    {
        string? lacking = null;
        foreach (PlantHatch hatch in comp.Hatches)
        {
            if (hatch.gives || (!forced && !comp.Keeps(hatch))) continue;
            (double held, double room) = Stock(comp, hatch);
            double coming = Coming(comp, hatch, pawn);
            foreach (PlantGood good in hatch.goods)
            {
                if (!comp.Uses(hatch, good) || !PlantGoodsRule.WorthBringing(held + coming, room - coming, good.Kilograms, hatch.askBelow, forced)) continue;
                int fits = PlantGoodsRule.Whole(room - coming, good.Kilograms);
                Thing? found = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(good.thing), PathEndMode.ClosestTouch, TraverseParms.For(pawn), 9999f,
                    x => !x.IsForbidden(pawn) && pawn.CanReserve(x));
                if (found == null)
                {
                    lacking ??= good.thing!.label;
                    continue;
                }
                Job job = JobMaker.MakeJob(PlantJobDefOf.PhobosFramework_FeedPlant, found, comp.parent);
                job.count = Mathf.Min(fits, found.stackCount, pawn.carryTracker.MaxStackSpaceEver(found.def));
                if (job.count > 0) return job;
            }
        }
        if (lacking != null) JobFailReason.Is("PhobosUpgrade_NoMaterial".Translate(lacking.Named("MATERIAL")));
        return null;
    }

    /// <summary>The kilograms others are already bringing to a hatch.</summary>
    static double Coming(CompPhobosPlant comp, PlantHatch hatch, Pawn except)
    {
        double coming = 0;
        List<Pawn> pawns = comp.parent.Map.mapPawns.SpawnedPawnsInFaction(comp.parent.Faction);
        for (int i = 0; i < pawns.Count; i++)
        {
            Job? job = pawns[i] == except ? null : pawns[i].CurJob;
            if (job == null || job.def != PlantJobDefOf.PhobosFramework_FeedPlant || job.targetB.Thing != comp.parent) continue;
            Thing? load = pawns[i].carryTracker?.CarriedThing;
            ThingDef? kind = load?.def ?? job.targetA.Thing?.def;
            if (hatch.goods.Find(good => good.thing == kind) is { } found) coming += found.Kilograms * (load?.stackCount ?? job.count);
        }
        return coming;
    }

    /// <summary>Puts the carried goods into the plant, as many as there is room for, and drops the rest. Returns how many went in.</summary>
    public static int PutIn(Pawn pawn, CompPhobosPlant comp)
    {
        int moved = 0;
        if (pawn.carryTracker.CarriedThing is { } carried && comp.Run is { } run)
        {
            foreach (PlantHatch hatch in comp.Hatches)
            {
                if (hatch.gives || hatch.goods.Find(good => good.thing == carried.def) is not { } kind) continue;
                moved = Math.Min(carried.stackCount, PlantGoodsRule.Whole(Stock(comp, hatch).room, kind.Kilograms));
                if (moved <= 0) break;
                Thing used = carried.SplitOff(moved);
                if (!used.Destroyed) used.Destroy();
                if (kind.mixture.Count == 0) run.Put(run.Spec.Vessel(hatch.vessel), run.SubstanceOf(hatch.substance), moved * kind.Kilograms);
                else foreach (PlantGoodPart part in kind.mixture) run.Put(run.Spec.Vessel(hatch.vessel), run.SubstanceOf(part.substance), moved * kind.Kilograms * part.share);
                PlantSounds.Play(hatch.sound ?? kind.thing!.soundDrop, comp.parent);
                if (Seen.Wants("framework.plant-fed", comp.parent)) Seen.Note("framework.plant-fed", comp.parent, moved + " " + kind.thing!.label, comp.parent.def.defName);
                break;
            }
        }
        if (pawn.carryTracker.CarriedThing != null) pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
        return moved;
    }

    // ---- Out ----

    /// <summary>The hatch to empty now, or null.</summary>
    public static PlantHatch? ToEmpty(CompPhobosPlant comp, bool forced)
    {
        foreach (PlantHatch hatch in comp.Hatches)
        {
            if (!hatch.gives || (!forced && !comp.Keeps(hatch))) continue;
            (double held, double room) = Stock(comp, hatch);
            if (PlantGoodsRule.WorthEmptying(held, room, hatch.goods[0].Kilograms, hatch.load, forced)) return hatch;
        }
        return null;
    }

    /// <summary>Takes one load out and sets it down by the pawn, who then carries it to a store if there is one.</summary>
    public static void TakeOut(Pawn pawn, CompPhobosPlant comp)
    {
        if (ToEmpty(comp, forced: true) is not { } hatch || comp.Run is not { } run) return;
        PlantGood good = hatch.goods[0];
        int count = Math.Min(PlantGoodsRule.Whole(Stock(comp, hatch).held, good.Kilograms), good.thing!.stackLimit);
        run.Shovel(run.Spec.Vessel(hatch.vessel), hatch.Substances(run), count * good.Kilograms);
        PlantSounds.Play(hatch.sound ?? good.thing.soundDrop, comp.parent);
        if (Seen.Wants("framework.plant-emptied", comp.parent)) Seen.Note("framework.plant-emptied", comp.parent, count + " " + good.thing.label, comp.parent.def.defName);
        Thing made = ThingMaker.MakeThing(good.thing);
        made.stackCount = count;
        if (!GenPlace.TryPlaceThing(made, pawn.Position, pawn.Map, ThingPlaceMode.Near, out Thing placed) || placed == null) return;
        if (HaulAIUtility.HaulToStorageJob(pawn, placed, forced: false) is { } haul) pawn.jobs.jobQueue.EnqueueFirst(haul);
    }

    // ---- The fire ----

    /// <summary>Lights every fire that has fuel and is not shut off.</summary>
    public static void Light(CompPhobosPlant comp)
    {
        comp.Run?.Light();
        Seen.Note("framework.plant-lit", comp.parent);
        PlantSounds.Play(comp.Props.plant?.lightSound, comp.parent);
    }
}
