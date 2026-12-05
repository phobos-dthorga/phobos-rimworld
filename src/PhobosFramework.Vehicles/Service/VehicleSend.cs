using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Vehicles;

namespace Phobos.VehicleSystems;

/// <summary>
/// The vehicles' "send someone" buttons, in one shape (Framework 0.399.0; the owner's card of 1 Dec 2026, "pure tidy", from a sweep that found
/// four copies): the nearest colonist with working hands who passes the button's own test is sent, drafted ones too, and the player is told who
/// went; when nobody can, the button's reason. Built on D'thorga Framework's <see cref="Phobos.Framework.Work.SendNearest"/>.
/// </summary>
public static class VehicleSend
{
    public static bool HasHands(Pawn pawn) => pawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Manipulation) ?? false;

    /// <summary>
    /// Who a vehicle's right-click work order may be given to (Framework 0.475.0; the owner's card of 6 Dec 2026, "one rule"): a colonist of
    /// ours under the player's control (slaves included, as for caravan work), humanlike, with working hands. Six menus had each asked
    /// their own way: two never checked the person was ours, two never checked hands. Walking into or out of a cabin is not work and
    /// keeps its own rule.
    /// </summary>
    public static bool MayBeOrdered(Pawn pawn) => pawn is not VehiclePawn && pawn.IsColonistPlayerControlled && pawn.RaceProps.Humanlike && HasHands(pawn);

    /// <summary>The standable cell beside the vehicle nearest the worker that they can reach, or Invalid: the button and the right-click pick it alike.</summary>
    public static IntVec3 StandCell(VehiclePawn vehicle, Pawn worker) =>
        vehicle.SurroundingCells.Where(c => c.InBounds(vehicle.Map) && c.Standable(vehicle.Map) && worker.CanReach(c, PathEndMode.OnCell, Danger.Some))
            .OrderBy(c => c.DistanceToSquared(worker.Position)).FirstOrFallback(IntVec3.Invalid);

    /// <summary>
    /// Sends the nearest able colonist: <paramref name="order"/> gives them the job, and a message says they went to do <paramref name="work"/>.
    /// Returns null when someone was sent, else the reason: <paramref name="nobody"/>'s, or "nobody can".
    /// </summary>
    public static string? Nearest(VehiclePawn vehicle, Predicate<Pawn> able, Action<Pawn> order, string work, string seenCase, Func<string?>? nobody = null)
    {
        Pawn? worker = Phobos.Framework.Work.SendNearest.Find(vehicle, pawn => HasHands(pawn) && able(pawn), PathEndMode.Touch, draftedToo: true);
        if (worker == null) return nobody?.Invoke() ?? "PhobosVehicleSystems_SendNobody".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        order(worker);
        Messages.Message("PhobosVehicleSystems_SentTo".Translate(worker.LabelShort.Named("PAWN"), work.Named("WORK")), worker, MessageTypeDefOf.SilentInput,
            historical: false);
        if (Seen.Wants("vehicles.send-nearest", vehicle, seenCase)) Seen.Note("vehicles.send-nearest", vehicle, worker.LabelShort, seenCase);
        return null;
    }
}
