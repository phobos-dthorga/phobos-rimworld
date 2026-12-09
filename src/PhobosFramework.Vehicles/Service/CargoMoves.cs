using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>One stack's worth of goods to carry from one parked vehicle into another. Saved: the order outlasts a load.</summary>
public sealed class PhobosCargoMove : IExposable
{
    public VehiclePawn? from;
    public VehiclePawn? to;
    public Thing? thing;
    /// <summary>How many are still to be taken out of <see cref="from"/>; each hauler takes its share down as it picks them up.</summary>
    public int count;

    public void ExposeData()
    {
        Scribe_References.Look(ref from, "PhobosCargoFrom");
        Scribe_References.Look(ref to, "PhobosCargoTo");
        Scribe_References.Look(ref thing, "PhobosCargoThing");
        Scribe_Values.Look(ref count, "PhobosCargoCount");
    }

    /// <summary>Whether it can still be done: both vehicles stand on the map and the goods are still in the first one.</summary>
    public bool Live => count > 0 && from is { Spawned: true } && to is { Spawned: true } && from.Map == to.Map && thing is { Destroyed: false }
        && from.inventory?.innerContainer?.Contains(thing) == true;
}

/// <summary>
/// The goods to be moved between the player's parked vehicles on one map (Framework 0.568.0; the owner's card of 10 Dec 2026, after forming a
/// caravan to move goods from a HEMTT to an Osprey lost the HEMTT's load). Only the orders are saved; who is carrying what is read from the
/// colonists' jobs.
/// </summary>
public sealed class MapComponent_PhobosCargoMoves : MapComponent
{
    List<PhobosCargoMove> moves = new();

    public MapComponent_PhobosCargoMoves(Map map) : base(map) { }

    public static MapComponent_PhobosCargoMoves? Of(Map? map) => Phobos.Framework.Persistence.RememberedPart.Of<MapComponent_PhobosCargoMoves>(map);

    /// <summary>The orders still to do; finished and broken ones are let go here.</summary>
    public List<PhobosCargoMove> Moves
    {
        get
        {
            moves.RemoveAll(m => !m.Live);
            return moves;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref moves, "PhobosCargoMoves", LookMode.Deep);
        moves ??= new List<PhobosCargoMove>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) moves.RemoveAll(m => m == null || !m.Live);
    }
}

/// <summary>
/// Moving goods between parked vehicles by hand (Framework 0.568.0). The player picks the goods in <see cref="Dialog_PhobosMoveCargo"/>; haulers
/// then carry them across, each taking a share, so several work at one order at once (many hands, the owner's rule of 7 Dec 2026). A vehicle's
/// own Load cargo takes only goods lying on the ground, and forming a caravan puts goods wherever there is most room, so this is the way to say
/// which vehicle carries what.
/// </summary>
public static class CargoMoves
{
    /// <summary>Whether this vehicle has goods waiting to be moved out of it or into it.</summary>
    public static bool Pending(VehiclePawn vehicle) =>
        MapComponent_PhobosCargoMoves.Of(vehicle.Map)?.Moves.Any(m => m.from == vehicle || m.to == vehicle) == true;

    /// <summary>Orders the moves the window chose: <c>back</c> moves go from <paramref name="second"/> to <paramref name="first"/>.</summary>
    public static void Order(VehiclePawn first, VehiclePawn second, List<TownCargoMove> chosen)
    {
        if (MapComponent_PhobosCargoMoves.Of(first.Map) is not { } holder || chosen.Count == 0) return;
        foreach (TownCargoMove move in chosen)
        {
            if (move.thing == null || move.count <= 0) continue;
            VehiclePawn from = move.back ? second : first, to = move.back ? first : second;
            // A second order for the same goods replaces the first.
            holder.Moves.RemoveAll(m => m.thing == move.thing);
            holder.Moves.Add(new PhobosCargoMove { from = from, to = to, thing = move.thing, count = move.count });
        }
        Messages.Message("PhobosCargoMove_Ordered".Translate(first.LabelShort.Named("FIRST"), second.LabelShort.Named("SECOND")).Resolve(),
            new LookTargets(first, second), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>Calls off every move out of or into this vehicle; whatever a hauler is already carrying is still put in.</summary>
    public static void Cancel(VehiclePawn vehicle)
    {
        if (MapComponent_PhobosCargoMoves.Of(vehicle.Map) is not { } holder) return;
        int before = holder.Moves.Count;
        holder.Moves.RemoveAll(m => m.from == vehicle || m.to == vehicle);
        if (holder.Moves.Count != before)
            Messages.Message("PhobosCargoMove_Cancelled".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), vehicle, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>How many of this order's goods others are on their way to take, not yet picked up.</summary>
    static int Claimed(Pawn pawn, PhobosCargoMove move)
    {
        int claimed = 0;
        foreach (Pawn other in move.from!.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction))
        {
            if (other == pawn || other.CurJobDef != CargoMoveDefOf.PhobosVehicleSystems_MoveCargo || other.CurJob.targetC.Thing != move.thing) continue;
            if (other.carryTracker.CarriedThing == null) claimed += other.CurJob.count;
        }
        return claimed;
    }

    /// <summary>The vehicles with goods to be taken out of them, for the haulers' search.</summary>
    public static IEnumerable<Thing> Sources(Pawn pawn)
    {
        if (MapComponent_PhobosCargoMoves.Of(pawn.Map) is not { } holder) yield break;
        List<PhobosCargoMove> moves = holder.Moves;
        for (int i = 0; i < moves.Count; i++)
        {
            if (moves[i].from!.Faction == pawn.Faction) yield return moves[i].from!;
        }
    }

    /// <summary>The next share of goods for this hauler to take out of <paramref name="from"/>, or null with the reason given to the game.</summary>
    public static Job? JobFor(Pawn pawn, VehiclePawn from, bool forced)
    {
        if (MapComponent_PhobosCargoMoves.Of(from.Map) is not { } holder) return null;
        if (!ServiceTargets.Workable(pawn, from, forced)) return null;
        foreach (PhobosCargoMove move in holder.Moves)
        {
            if (move.from != from || !ServiceTargets.Workable(pawn, move.to!, forced)) continue;
            int left = move.count - Claimed(pawn, move);
            if (left <= 0) continue;
            int share = System.Math.Min(System.Math.Min(left, move.thing!.stackCount), pawn.carryTracker.AvailableStackSpace(move.thing.def));
            if (share <= 0) continue;
            if (!pawn.CanReach(from, PathEndMode.Touch, Danger.Deadly) || !pawn.CanReach(move.to!, PathEndMode.Touch, Danger.Deadly)) continue;
            Job job = JobMaker.MakeJob(CargoMoveDefOf.PhobosVehicleSystems_MoveCargo, from, move.to, move.thing);
            job.count = share;
            return job;
        }
        return null;
    }

    /// <summary>Takes this share out of the first vehicle into the hauler's hands, and takes it off the order. Returns whether it is now carried.</summary>
    public static bool TakeOut(Pawn pawn, VehiclePawn from, Thing thing, int wanted)
    {
        if (from.inventory?.innerContainer is not { } held || !held.Contains(thing)) return false;
        PhobosCargoMove? move = MapComponent_PhobosCargoMoves.Of(from.Map)?.Moves.FirstOrDefault(m => m.thing == thing);
        int count = System.Math.Min(System.Math.Min(wanted, thing.stackCount), pawn.carryTracker.AvailableStackSpace(thing.def));
        if (move != null) count = System.Math.Min(count, move.count);
        if (count <= 0) return false;
        int moved = Phobos.Framework.Items.ThingMoves.Transfer(held, thing, pawn.carryTracker.innerContainer, count);
        if (moved <= 0) return false;
        if (move != null) move.count -= moved;
        return true;
    }

    /// <summary>Puts what the hauler carries into the second vehicle; if it will not go in, it is set down beside it and left for its Load cargo.</summary>
    public static void PutIn(Pawn pawn, VehiclePawn to)
    {
        if (pawn.carryTracker.CarriedThing is not { } carried) return;
        string label = carried.LabelShort;
        if (to.Spawned && to.inventory?.innerContainer is { } held && Phobos.Framework.Items.ThingMoves.Transfer(pawn.carryTracker.innerContainer, carried, held, carried.stackCount) > 0
            && pawn.carryTracker.CarriedThing == null)
        {
            // Seen in play (row 2178): a hauler carried goods from one parked vehicle into another.
            if (Seen.Wants("vehicles.cargo-moved", to)) Seen.Note("vehicles.cargo-moved", to, label);
            return;
        }
        SetDown(pawn, to);
    }

    /// <summary>A hauler stopped with goods in hand: they go down where it stands, and onto the second vehicle's own loading list.</summary>
    public static void SetDown(Pawn pawn, VehiclePawn to)
    {
        if (pawn.carryTracker.CarriedThing == null || !pawn.Spawned) return;
        if (pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out Thing dropped) && dropped != null && to.Spawned && to.Map == dropped.Map)
            new[] { dropped }.TransferToVehicle(to);
    }
}

[DefOf]
public static class CargoMoveDefOf
{
    public static JobDef PhobosVehicleSystems_MoveCargo = null!;

    static CargoMoveDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CargoMoveDefOf));
}

/// <summary>Haulers move goods the player chose between parked vehicles (<see cref="CargoMoves"/>).</summary>
public class WorkGiver_PhobosMoveCargo : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => CargoMoves.Sources(pawn);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !CargoMoves.Sources(pawn).Any();

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        t is VehiclePawn from && from.Faction == pawn.Faction ? CargoMoves.JobFor(pawn, from, forced) : null;
}

/// <summary>Goes to the first vehicle, takes the goods out, carries them to the second and puts them in. A share at a time, so others may
/// carry the rest of the same order at once; nothing is reserved, as the goods are inside a vehicle (the order's count is the claim).</summary>
public class JobDriver_PhobosMoveCargo : JobDriver
{
    const TargetIndex FromIndex = TargetIndex.A;
    const TargetIndex ToIndex = TargetIndex.B;
    const TargetIndex ThingIndex = TargetIndex.C;
    /// <summary>How long it takes to get the goods out of the hold: a game second (the agent's figure).</summary>
    const int TakeOutTicks = 60;

    VehiclePawn From => (VehiclePawn)job.GetTarget(FromIndex).Thing;
    VehiclePawn To => (VehiclePawn)job.GetTarget(ToIndex).Thing;

    /// <summary>Whether the goods are out of the first vehicle and in the hauler's hands (a part of a stack is a new thing, so this is kept).</summary>
    bool holding;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref holding, "PhobosHolding");
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(FromIndex);
        this.FailOn(() => !holding && (From.Drafted || To.Drafted));
        AddFinishAction(_ =>
        {
            if (holding) CargoMoves.SetDown(pawn, To);
        });
        yield return Toils_Goto.GotoThing(FromIndex, PathEndMode.Touch);
        yield return Toils_General.Wait(TakeOutTicks, FromIndex).WithProgressBarToilDelay(FromIndex);
        var take = ToilMaker.MakeToil("PhobosTakeOutCargo");
        take.initAction = () =>
        {
            if (CargoMoves.TakeOut(pawn, From, job.GetTarget(ThingIndex).Thing, job.count)) holding = true;
            else EndJobWith(JobCondition.Incompletable);
        };
        take.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return take;
        yield return Toils_Goto.GotoThing(ToIndex, PathEndMode.Touch).FailOnDespawnedOrNull(ToIndex);
        var put = ToilMaker.MakeToil("PhobosPutInCargo");
        put.initAction = () =>
        {
            CargoMoves.PutIn(pawn, To);
            holding = false;
        };
        put.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return put;
    }
}
