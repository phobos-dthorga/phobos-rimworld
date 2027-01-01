using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>
    /// What a hatch's store holds of its goods and has room for, of its first goods (Framework 0.669.0: a mixture counts all its substances). A hatch both ways
    /// counts the good its store holds, or the first it may take while it is empty.
    /// </summary>
    public static (double held, double room) Stock(CompPhobosPlant comp, PlantHatch hatch)
    {
        if (!hatch.both) return comp.Run!.Stock(comp.Run.Spec.Vessel(hatch.vessel), hatch.Substances(comp.Run), hatch.Shares(hatch.goods.Count > 0 ? hatch.goods[0] : null));
        int heldFor = comp.HeldFor(hatch);
        PlantGood? good = heldFor >= 0 ? hatch.goods[heldFor] : hatch.goods.FirstOrDefault(each => comp.Uses(hatch, each)) ?? hatch.goods.FirstOrDefault();
        return good == null ? (0, 0) : StockOf(comp, hatch, good);
    }

    /// <summary>What a store holds of one good and has room for.</summary>
    public static (double held, double room) StockOf(CompPhobosPlant comp, PlantHatch hatch, PlantGood good)
    {
        PlantRun run = comp.Run!;
        List<int> made = hatch.MadeOf(run, good);
        List<double>? shares = good.mixture.Count == 0 ? null : good.mixture.Select(part => (double)part.share).ToList();
        return run.Stock(run.Spec.Vessel(hatch.vessel), made, shares);
    }

    /// <summary>How many of a thing lie about the map for the colony to use: spawned, and not forbidden.</summary>
    public static int Outside(Map map, ThingDef def)
    {
        int count = 0;
        List<Thing> things = map.listerThings.ThingsOfDef(def);
        for (int i = 0; i < things.Count; i++)
        {
            if (!things[i].IsForbidden(Faction.OfPlayer)) count += things[i].stackCount;
        }
        return count;
    }

    /// <summary>Whether goods a store takes by hand lie about the map for the colony to use (Framework 0.1025.0): an empty store then waits for hands, not for goods.</summary>
    public static bool CouldBring(CompPhobosPlant comp, string vessel)
    {
        foreach (PlantHatch hatch in comp.Hatches)
        {
            if (hatch.vessel != vessel || hatch.gives) continue;
            foreach (PlantGood good in hatch.goods)
            {
                if (comp.Uses(hatch, good) && good.thing != null && Outside(comp.parent.Map, good.thing) > 0) return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The good a hatch both ways is for now: what its store holds, or, while it is empty, what somebody is already bringing, so two haulers never bring two goods
    /// into one store at once.
    /// </summary>
    internal static int HeldForNow(CompPhobosPlant comp, PlantHatch hatch, Pawn? except)
    {
        int heldFor = comp.HeldFor(hatch);
        if (heldFor != OneGoodRule.Any) return heldFor;
        List<Pawn> pawns = comp.parent.Map.mapPawns.SpawnedPawnsInFaction(comp.parent.Faction);
        for (int i = 0; i < pawns.Count; i++)
        {
            Job? job = pawns[i] == except ? null : pawns[i].CurJob;
            if (job == null || job.def != PlantJobDefOf.PhobosFramework_FeedPlant || job.targetB.Thing != comp.parent) continue;
            ThingDef? kind = pawns[i].carryTracker?.CarriedThing?.def ?? job.targetA.Thing?.def;
            int coming = hatch.goods.FindIndex(good => good.thing == kind);
            if (coming >= 0) return coming;
        }
        return OneGoodRule.Any;
    }

    /// <summary>The job that brings goods to a hatch both ways, by the player's levels, or null.</summary>
    static Job? BringBoth(Pawn pawn, CompPhobosPlant comp, PlantHatch hatch, bool forced, ref string? lacking)
    {
        // A store being emptied out takes nothing in, even by an order by hand (Framework 0.746.0).
        if (comp.Emptying(hatch)) return null;
        int heldFor = HeldForNow(comp, hatch, pawn);
        HatchLevels levels = comp.LevelsOf(hatch);
        for (int g = 0; g < hatch.goods.Count; g++)
        {
            PlantGood good = hatch.goods[g];
            if (!comp.Uses(hatch, good) || !comp.KeptFor(hatch, good) || !OneGoodRule.Allows(heldFor, g)) continue;
            (double held, double room) = StockOf(comp, hatch, good);
            (double coming, int fetching) = Coming(comp, hatch, pawn);
            int count = TwoWayHatchRule.ToBring(held + coming, room - coming, good.Kilograms, levels.fillTo, Outside(pawn.Map, good.thing!) - fetching, levels.keepOut, forced);
            if (count <= 0) continue;
            Thing? found = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(good.thing), PathEndMode.ClosestTouch, TraverseParms.For(pawn), 9999f,
                x => MayCarry(pawn, x));
            if (found == null)
            {
                lacking ??= good.thing!.label;
                continue;
            }
            Job job = JobMaker.MakeJob(PlantJobDefOf.PhobosFramework_FeedPlant, found, comp.parent);
            job.count = Mathf.Min(count, found.stackCount, pawn.carryTracker.MaxStackSpaceEver(found.def));
            if (job.count > 0) return job;
        }
        return null;
    }

    /// <summary>
    /// How many a hatch both ways should give out now, of the good its store holds; 0 for none, and for one whose goods do not run now (cold asphalt). A store
    /// being emptied out gives all it holds, as by an order by hand (Framework 0.746.0).
    /// </summary>
    public static int ToGive(CompPhobosPlant comp, PlantHatch hatch, bool forced)
    {
        forced |= comp.Emptying(hatch);
        int heldFor = comp.HeldFor(hatch);
        if (heldFor < 0 || !comp.parent.Spawned || comp.NotFlowing(hatch.vessel) != null) return 0;
        PlantGood good = hatch.goods[heldFor];
        (double held, double room) = StockOf(comp, hatch, good);
        HatchLevels levels = comp.LevelsOf(hatch);
        return TwoWayHatchRule.ToGive(held, room, good.Kilograms, levels.keepAtLeast, Outside(comp.parent.Map, good.thing!), levels.keepOut, forced);
    }

    // ---- In ----

    /// <summary>The job that brings the first goods to be had to the first hatch that wants them, or null (with a reason for the right-click menu).</summary>
    public static Job? BringJob(Pawn pawn, CompPhobosPlant comp, bool forced)
    {
        string? lacking = null;
        // By order, one its setting does not use is filled only after those it does: a boiler set to coal is brought coal first.
        foreach (PlantHatch hatch in forced ? comp.Hatches.OrderByDescending(comp.InUse).ToList() : comp.Hatches)
        {
            if (hatch.gives || (!forced && !comp.Keeps(hatch))) continue;
            if (hatch.both)
            {
                if (BringBoth(pawn, comp, hatch, forced, ref lacking) is { } both) return both;
                continue;
            }
            foreach (PlantGood good in hatch.goods)
            {
                int fits = Wants(pawn, comp, hatch, good, forced);
                if (fits <= 0) continue;
                Thing? found = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(good.thing), PathEndMode.ClosestTouch, TraverseParms.For(pawn), 9999f,
                    x => MayCarry(pawn, x));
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

    /// <summary>
    /// Whether somebody may carry these to a machine: not forbidden, and nobody else's. A prisoner heeds no forbidding by themselves, so for one kept at a machine the colony's is asked
    /// (Framework 0.1056.0).
    /// </summary>
    static bool MayCarry(Pawn pawn, Thing goods) => !goods.IsForbidden(pawn) && !(pawn.IsPrisoner && goods.IsForbidden(Faction.OfPlayer)) && pawn.CanReserve(goods);

    /// <summary>Whether any inlet wants goods that lie about the map for the colony to use (Framework 0.1056.0): worth a walk, before anybody's way there is looked for.</summary>
    public static bool AnyToBring(CompPhobosPlant comp)
    {
        foreach (PlantHatch hatch in comp.Hatches)
        {
            if (hatch.gives || hatch.both || !comp.Keeps(hatch) || comp.Emptying(hatch)) continue;
            (double held, double room) = Stock(comp, hatch);
            foreach (PlantGood good in hatch.goods)
            {
                if (comp.Uses(hatch, good) && good.thing != null && PlantGoodsRule.WorthBringing(held, room, good.Kilograms, hatch.askBelow, false) && Outside(comp.parent.Map, good.thing) > 0) return true;
            }
        }
        return false;
    }

    /// <summary>How many of a good an inlet (a hatch that only takes) wants brought now, beside what others are already bringing; 0 for none.</summary>
    internal static int Wants(Pawn? pawn, CompPhobosPlant comp, PlantHatch hatch, PlantGood good, bool forced)
    {
        if (!comp.Uses(hatch, good) || comp.Emptying(hatch)) return 0;
        (double held, double room) = Stock(comp, hatch);
        double coming = Coming(comp, hatch, pawn).kilograms;
        return PlantGoodsRule.WorthBringing(held + coming, room - coming, good.Kilograms, hatch.askBelow, forced) ? PlantGoodsRule.Whole(room - coming, good.Kilograms) : 0;
    }

    /// <summary>
    /// The job that carries goods just taken out of a store straight to another plant of the colony whose inlet wants them, or null (Framework 0.744.0,
    /// docs/development/tank-farm.md, TF5): limestone from the bulk silo to the lime kiln, without a stop at a stockpile.
    /// </summary>
    static Job? FeedJob(Pawn pawn, Thing goods, CompPhobosPlant from)
    {
        foreach (CompPhobosPlant comp in On(pawn.Map, pawn.Faction))
        {
            if (comp == from || !comp.parent.Spawned || comp.parent.IsForbidden(pawn) || comp.parent.IsBurning()) continue;
            foreach (PlantHatch hatch in comp.Hatches)
            {
                if (hatch.gives || hatch.both || !comp.Keeps(hatch) || hatch.goods.Find(good => good.thing == goods.def) is not { } good) continue;
                int fits = Wants(pawn, comp, hatch, good, forced: false);
                if (fits <= 0 || !pawn.CanReach(comp.parent, PathEndMode.Touch, Danger.Some)) continue;
                Job job = JobMaker.MakeJob(PlantJobDefOf.PhobosFramework_FeedPlant, goods, comp.parent);
                job.count = Mathf.Min(fits, goods.stackCount, pawn.carryTracker.MaxStackSpaceEver(goods.def));
                if (job.count > 0) return job;
            }
        }
        return null;
    }

    /// <summary>The kilograms others are already bringing to a hatch, and how many of its goods they have still to pick up.</summary>
    static (double kilograms, int fetching) Coming(CompPhobosPlant comp, PlantHatch hatch, Pawn? except)
    {
        double coming = 0;
        int fetching = 0;
        List<Pawn> pawns = comp.parent.Map.mapPawns.SpawnedPawnsInFaction(comp.parent.Faction);
        for (int i = 0; i < pawns.Count; i++)
        {
            Job? job = pawns[i] == except ? null : pawns[i].CurJob;
            if (job == null || job.def != PlantJobDefOf.PhobosFramework_FeedPlant || job.targetB.Thing != comp.parent) continue;
            Thing? load = pawns[i].carryTracker?.CarriedThing;
            ThingDef? kind = load?.def ?? job.targetA.Thing?.def;
            if (hatch.goods.Find(good => good.thing == kind) is not { } found) continue;
            coming += found.Kilograms * (load?.stackCount ?? job.count);
            if (load == null) fetching += job.count;
        }
        return (coming, fetching);
    }

    /// <summary>Puts the carried goods into the plant, as many as there is room for, and drops the rest. Returns how many went in.</summary>
    public static int PutIn(Pawn pawn, CompPhobosPlant comp)
    {
        int moved = 0;
        if (pawn.carryTracker.CarriedThing is { } carried && Give(comp, carried.def, carried.stackCount, StreamRoute.Hands) is > 0 and var went)
        {
            moved = went;
            Thing used = carried.SplitOff(moved);
            if (!used.Destroyed) used.Destroy();
        }
        if (pawn.carryTracker.CarriedThing != null) pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
        return moved;
    }

    /// <summary>
    /// Writes as many of a thing into the plant's first store that takes it as there is room for, and says how many that was: the caller uses that many up. By people's hands, and by
    /// a stacker or a hoist (Framework 0.1068.0).
    /// </summary>
    /// <param name="sized">It was broken to one size by a crusher on its way (HM255).</param>
    internal static int Give(CompPhobosPlant comp, ThingDef thing, int count, StreamRoute route, bool sized = false)
    {
        if (comp.Run is not { } run) return 0;
        foreach (PlantHatch hatch in comp.Hatches)
        {
            if (hatch.gives || hatch.goods.Find(good => good.thing == thing) is not { } kind) continue;
            // Ordered emptied out while this was on its way: nothing goes in.
            if (comp.Emptying(hatch)) return 0;
            // A store both ways that came to hold another good meanwhile takes none of this one.
            if (hatch.both && (!comp.KeptFor(hatch, kind) || !OneGoodRule.Allows(comp.HeldFor(hatch), hatch.goods.IndexOf(kind)))) return 0;
            (double held, double room) = hatch.both ? StockOf(comp, hatch, kind) : Stock(comp, hatch);
            int moved = Math.Min(count, PlantGoodsRule.Whole(room, kind.Kilograms));
            if (moved <= 0) return 0;
            comp.Filled(hatch, kind);
            var by = new Passage(route, thing.defName);
            if (kind.mixture.Count == 0) run.Put(run.Spec.Vessel(hatch.vessel), run.SubstanceOf(hatch.substance), moved * kind.Kilograms, by);
            else foreach (PlantGoodPart part in kind.mixture) run.Put(run.Spec.Vessel(hatch.vessel), run.SubstanceOf(part.substance), moved * kind.Kilograms * part.share, by);
            comp.Sizing.Fed(hatch, held, moved * kind.Kilograms, sized);
            PlantSounds.Play(hatch.sound ?? thing.soundDrop, comp.parent);
            if (Seen.Wants("framework.plant-fed", comp.parent)) Seen.Note("framework.plant-fed", comp.parent, moved + " " + thing.label, comp.parent.def.defName);
            if (hatch.both && Seen.Wants("framework.hatch-both", comp.parent, "in")) Seen.Note("framework.hatch-both", comp.parent, moved + " " + thing.label, "in");
            return moved;
        }
        return 0;
    }

    // ---- Out ----

    /// <summary>The hatch to empty now, or null.</summary>
    public static PlantHatch? ToEmpty(CompPhobosPlant comp, bool forced)
    {
        foreach (PlantHatch hatch in comp.Hatches)
        {
            if (hatch.both)
            {
                if ((forced || comp.Keeps(hatch) || comp.Emptying(hatch)) && ToGive(comp, hatch, forced) > 0) return hatch;
                continue;
            }
            // An inlet's store gives only while it is being emptied out (Framework 0.871.0).
            if (!hatch.gives && comp.Emptying(hatch) && PlantGoodsRule.Whole(Stock(comp, hatch).held, hatch.goods[0].Kilograms) > 0) return hatch;
            if (!hatch.gives || (!forced && !comp.Keeps(hatch))) continue;
            (double held, double room) = Stock(comp, hatch);
            if (PlantGoodsRule.WorthEmptying(held, room, hatch.goods[0].Kilograms, hatch.load, forced)) return hatch;
        }
        return null;
    }

    /// <summary>
    /// Takes one load out and sets it down by the pawn, who then carries it to a store if there is one. A hatch both ways gives what its levels allow, or, by an
    /// order by hand, a stack of what it holds.
    /// </summary>
    public static void TakeOut(Pawn pawn, CompPhobosPlant comp, bool forced)
    {
        if (ToEmpty(comp, forced: true) is not { } hatch) return;
        bool emptying = comp.Emptying(hatch);
        if (Draw(comp, hatch, int.MaxValue, forced, StreamRoute.Hands) is not { } made) return;
        // Seen in play (Framework 0.746.0): goods carried out of a store being emptied out, once for each kind of store.
        if (emptying && Seen.Wants("framework.store-emptying", comp.parent, comp.parent.def.defName))
            Seen.Note("framework.store-emptying", comp.parent, made.stackCount + " " + made.def.label, comp.parent.def.defName);
        if (!GenPlace.TryPlaceThing(made, pawn.Position, pawn.Map, ThingPlaceMode.Near, out Thing placed) || placed == null) return;
        // Straight to a plant that wants it, as limestone from the silo to the kiln; else to a stockpile. What is emptied out goes to a stockpile, or stays
        // where it was set down, never into another tank: the player wants it out, to sell or to use.
        if (((emptying ? null : FeedJob(pawn, placed, comp)) ?? HaulAIUtility.HaulToStorageJob(pawn, placed, forced: false)) is { } haul) pawn.jobs.jobQueue.EnqueueFirst(haul);
    }

    /// <summary>
    /// Takes at most so many of its goods out of a store, a stack at most, and makes them, not yet on any map; null for none. By people's hands, and by a hoist (Framework 0.1068.0).
    /// </summary>
    internal static Thing? Draw(CompPhobosPlant comp, PlantHatch hatch, int most, bool forced, StreamRoute route)
    {
        if (comp.Run is not { } run) return null;
        PlantGood good = hatch.both ? hatch.goods[comp.HeldFor(hatch)] : hatch.goods[0];
        int count = Math.Min(most, Math.Min(hatch.both ? ToGive(comp, hatch, forced) : PlantGoodsRule.Whole(Stock(comp, hatch).held, good.Kilograms), good.thing!.stackLimit));
        if (count <= 0) return null;
        run.Shovel(run.Spec.Vessel(hatch.vessel), hatch.both ? hatch.MadeOf(run, good) : hatch.Substances(run), count * good.Kilograms, new Passage(route, good.thing.defName));
        PlantSounds.Play(hatch.sound ?? good.thing.soundDrop, comp.parent);
        if (Seen.Wants("framework.plant-emptied", comp.parent)) Seen.Note("framework.plant-emptied", comp.parent, count + " " + good.thing.label, comp.parent.def.defName);
        if (hatch.both && Seen.Wants("framework.hatch-both", comp.parent, "out")) Seen.Note("framework.hatch-both", comp.parent, count + " " + good.thing.label, "out");
        Thing made = ThingMaker.MakeThing(good.thing);
        made.stackCount = count;
        return made;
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
