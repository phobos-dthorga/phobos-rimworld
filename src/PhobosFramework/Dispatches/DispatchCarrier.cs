using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// A way for somebody to come and go (Framework 0.454.0), as a <see cref="PhobosCourierDef"/> is for goods: every one that can is considered, the lowest <see cref="order"/> first, for every
/// kind of dispatch that sends a person.
/// </summary>
public class PhobosCarrierDef : Def
{
    public Type workerClass = typeof(DispatchCarrier_Shuttle);
    public int order = 100;
    public bool ground = true;
    public bool space;
    /// <summary>To a convoy on the road, where there is no map to get out on (Framework 0.456.0).</summary>
    public bool road;
    /// <summary>How they come, a whole sentence for the letter.</summary>
    [MustTranslate] public string arrivalText = "";

    DispatchCarrier? worker;

    public DispatchCarrier Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = DefWorkers.Make<DispatchCarrier>(workerClass, typeof(DispatchCarrier_Shuttle));
            worker.def = this;
            return worker;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<DispatchCarrier>(workerClass) is { } workerProblem) yield return workerProblem;
        if (!ground && !space && !road) yield return "it goes nowhere: neither ground, space nor road";
    }
}

/// <summary>Brings somebody to a place, waits for them, and takes them away again.</summary>
public abstract class DispatchCarrier
{
    public PhobosCarrierDef def = null!;

    /// <summary>Why it cannot come there now, or null when it can; an empty text for a reason the player need not hear.</summary>
    public virtual string? Refusal(Faction sender, DispatchPlace place) => null;

    /// <summary>Sets out: <see cref="DispatchVisit.ComesIn"/> once it is on the map, <see cref="DispatchVisit.MakeVisitor"/> and <see cref="DispatchVisit.Out"/> as they get out. False when it
    /// came to nothing.</summary>
    public abstract bool Arrive(DispatchVisit visit, DispatchPlace place);

    /// <summary>The visitor stands by what they came in: takes them aboard and leaves.</summary>
    public virtual bool Board(DispatchVisit visit) => false;

    /// <summary>Leaves without them.</summary>
    public virtual void Leave(DispatchVisit visit) { }

    /// <summary>On the road, whether the convoy still stands where it can be worked on (Framework 0.456.0).</summary>
    public virtual bool Stands(DispatchVisit visit) => true;

    /// <summary>On the road, a piece of work has just been done (Framework 0.456.0).</summary>
    public virtual void Worked(DispatchVisit visit) { }

    /// <summary>Comes for somebody whose own ride is gone. False when this way cannot.</summary>
    public virtual bool Fetch(DispatchVisit visit, DispatchPlace place) => false;
}

public static class DispatchCarriers
{
    static List<PhobosCarrierDef>? ordered;

    static List<PhobosCarrierDef> Ordered =>
        ordered ??= DefDatabase<PhobosCarrierDef>.AllDefsListForReading.OrderBy(d => d.order).ThenBy(d => d.defName).ToList();

    static bool Goes(PhobosCarrierDef carrier, DispatchPlace place) => place.Road != null ? carrier.road : place.Space ? carrier.space : carrier.ground;

    /// <summary>Those that can come to this place now, the first choice first.</summary>
    public static IEnumerable<PhobosCarrierDef> For(Faction sender, DispatchPlace place) => Ordered.Where(d => Goes(d, place) && d.Worker.Refusal(sender, place) == null);

    /// <summary>Why nobody can come to this place, or null when somebody can.</summary>
    public static string? Refusal(Faction sender, DispatchPlace place)
    {
        string? why = null;
        foreach (PhobosCarrierDef carrier in Ordered)
        {
            if (!Goes(carrier, place)) continue;
            string? refused = carrier.Worker.Refusal(sender, place);
            if (refused == null) return null;
            if (why.NullOrEmpty()) why = refused;
        }
        return why.NullOrEmpty() ? "PhobosDispatch_VisitNoWay".Translate(sender.Name.Named("FACTION")).Resolve() : why;
    }

    /// <summary>The nearest open ground of this size that somebody could walk from to the place, or Invalid. Never through a roof, and in space on the deck alone.
    /// It lies as drawn (north) where it fits, else turned a quarter (east), so a long carrier lands in a narrow gap too (Framework 0.661.2).</summary>
    /// <param name="reach">How far from the place it may be, cells.</param>
    /// <param name="facing">The way it lies there.</param>
    public static IntVec3 LandingSpot(DispatchPlace place, IntVec2 size, float reach, out Rot4 facing)
    {
        Map map = place.Map;
        facing = Rot4.North;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(place.Near, reach, useCenter: false))
        {
            foreach (Rot4 rot in Facings)
            {
                if (!Fits(GenAdj.OccupiedRect(cell, rot, size), place, map)) continue;
                facing = rot;
                return cell;
            }
        }
        return IntVec3.Invalid;
    }

    /// <summary>The same, for a carrier that lands only as drawn (an aircraft, whose landing picks its own heading).</summary>
    public static IntVec3 LandingSpot(DispatchPlace place, IntVec2 size, float reach)
    {
        Map map = place.Map;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(place.Near, reach, useCenter: false))
            if (Fits(GenAdj.OccupiedRect(cell, Rot4.North, size), place, map)) return cell;
        return IntVec3.Invalid;
    }

    static readonly Rot4[] Facings = { Rot4.North, Rot4.East };

    static bool Fits(CellRect rect, DispatchPlace place, Map map) =>
        rect.InBounds(map) && rect.All(c => Open(c, map))
        && rect.ExpandedBy(1).EdgeCells.Any(c => c.InBounds(map) && c.Standable(map)
            && map.reachability.CanReach(c, place.Near, PathEndMode.ClosestTouch, TraverseParms.For(TraverseMode.PassDoors)));

    static bool Open(IntVec3 cell, Map map) =>
        cell.Standable(map) && DropCellFinder.IsGoodDropSpot(cell, map, allowFogged: false, canRoofPunch: false)
        && !cell.GetThingList(map).Any(t => t is Pawn or Skyfaller || t.def.category is ThingCategory.Building or ThingCategory.Item);
}

/// <summary>On foot from the map's edge, where nothing can land.</summary>
public sealed class DispatchCarrier_OnFoot : DispatchCarrier
{
    static bool Edge(DispatchPlace place, out IntVec3 cell) =>
        CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(place.Map) && !c.Fogged(place.Map)
            && place.Map.reachability.CanReach(c, place.Near, PathEndMode.ClosestTouch, TraverseParms.For(TraverseMode.PassDoors)), place.Map, 0f, out cell);

    public override string? Refusal(Faction sender, DispatchPlace place) => Edge(place, out _) ? null : "PhobosDispatch_VisitNoPath".Translate().Resolve();

    public override bool Arrive(DispatchVisit visit, DispatchPlace place)
    {
        if (!Edge(place, out IntVec3 cell)) return false;
        GenSpawn.Spawn(visit.MakeVisitor(place.Map), cell, place.Map);
        visit.Out();
        return true;
    }
}

/// <summary>A shuttle that lands near, waits and leaves with them. It is the base game's own picture and sounds, so it needs no expansion, and it goes to a ship's deck in space too.</summary>
public sealed class DispatchCarrier_Shuttle : DispatchCarrier
{
    /// <summary>How far from the work it lands, cells (authored).</summary>
    const float ReachCells = 20f;

    static IntVec3 Spot(DispatchPlace place, out Rot4 facing) => DispatchCarriers.LandingSpot(place, DispatchShuttleDefOf.PhobosDispatch_Shuttle.size, ReachCells, out facing);

    public override string? Refusal(Faction sender, DispatchPlace place) =>
        Spot(place, out _).IsValid ? null : (place.Space ? "PhobosDispatch_VisitNoDeck" : "PhobosDispatch_VisitNoGround").Translate(ReachCells.Named("CELLS")).Resolve();

    public override bool Arrive(DispatchVisit visit, DispatchPlace place)
    {
        if (Spot(place, out Rot4 facing) is not { IsValid: true } cell) return false;
        Thing shuttle = ThingMaker.MakeThing(DispatchShuttleDefOf.PhobosDispatch_Shuttle);
        shuttle.SetFaction(visit.Order.sender);
        // The skyfaller is drawn its own way and lands the shuttle the shuttle's way, so both are given the facing (Framework 0.661.2).
        shuttle.Rotation = facing;
        visit.ComesIn(shuttle, visit.Visitor);
        GenSpawn.Spawn(SkyfallerMaker.MakeSkyfaller(DispatchShuttleDefOf.PhobosDispatch_ShuttleIncoming, shuttle), cell, place.Map, facing);
        return true;
    }

    public override bool Fetch(DispatchVisit visit, DispatchPlace place) => Arrive(visit, place);

    public override bool Board(DispatchVisit visit)
    {
        visit.Visitor!.ExitMap(allowedToJoinOrCreateCaravan: false, Rot4.Invalid);
        Leave(visit);
        return true;
    }

    public override void Leave(DispatchVisit visit)
    {
        if (visit.Ride is not { Spawned: true } shuttle) return;
        Map map = shuttle.Map;
        IntVec3 cell = shuttle.Position;
        Rot4 facing = shuttle.Rotation;
        shuttle.Destroy(DestroyMode.Vanish);
        GenSpawn.Spawn(SkyfallerMaker.MakeSkyfaller(DispatchShuttleDefOf.PhobosDispatch_ShuttleLeaving), cell, map, facing);
    }
}

[DefOf]
public static class DispatchShuttleDefOf
{
    public static ThingDef PhobosDispatch_Shuttle = null!;
    public static ThingDef PhobosDispatch_ShuttleIncoming = null!;
    public static ThingDef PhobosDispatch_ShuttleLeaving = null!;

    static DispatchShuttleDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(DispatchShuttleDefOf));
}

/// <summary>The helpers' shuttle on the ground. As it lands, whoever came in it gets out.</summary>
public sealed class Building_PhobosDispatchShuttle : Building
{
    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        if (respawningAfterLoad || DispatchVisits.In(this) is not { Visitor: null } visit) return;
        IntVec3 beside = this.OccupiedRect().ExpandedBy(1).EdgeCells.Where(c => c.InBounds(map) && c.Standable(map)).DefaultIfEmpty(Position).RandomElement();
        GenSpawn.Spawn(visit.MakeVisitor(map), beside, map);
        visit.Out();
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        if (DispatchVisits.In(this)?.Visitor is not { } visitor) return text;
        string waits = "PhobosDispatch_ShuttleWaits".Translate(visitor.LabelShort.Named("VISITOR")).Resolve();
        return text.NullOrEmpty() ? waits : text + "\n" + waits;
    }
}
