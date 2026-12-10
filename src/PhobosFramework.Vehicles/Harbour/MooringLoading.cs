using System.Collections.Generic;
using RimWorld;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>
/// People carrying goods aboard a boat moored at the iron or steel bollards walk faster (working boats, WB46; the owner's answer to wb-iron-loading,
/// 10 Dec 2026: "People loading a boat moored there work faster"). Vehicle Framework's loading is a walk to the goods, a walk to the boat and a
/// short wait at her side, so the walk is what a firm berth speeds: the boat lies close and steady alongside, and the gangway is short [A].
/// Read from where the boat stands at each ask, never saved.
/// </summary>
public static class MooringLoading
{
    /// <summary>The figure for this pawn now: the post's loading speed while their job is loading a boat moored there, otherwise 1.</summary>
    public static float FactorFor(Thing? thing, out CompPhobosMooringPost? post)
    {
        post = null;
        // Cheap first: most pawns asked are not loading anything.
        if (thing is not Pawn pawn || pawn is VehiclePawn || pawn.jobs?.curDriver is not JobDriverLoadVehicleBase driver) return 1f;
        if (driver.job.GetTarget(TargetIndex.B).Thing is not VehiclePawn boat || !Moorings.IsBoat(boat)) return 1f;
        post = Moorings.PostOf(boat);
        float factor = post?.LoadingSpeed ?? 1f;
        if (factor > 1f && Seen.Wants("vehicles.mooring.loading", boat, Kind(post!)))
            Seen.Note("vehicles.mooring.loading", boat, pawn.LabelShort, Kind(post!),
                values: new[] { new KeyValuePair<string, double>("speed", factor) });
        return factor;
    }

    /// <summary>Which bollards, for the seen-in-play note: the steel ones are the post that gives services.</summary>
    static string Kind(CompPhobosMooringPost post) => post.GivesServices ? "steel" : "iron";
}

/// <summary>The move-speed part that applies <see cref="MooringLoading"/>, on the game's own stat so the stat's explanation agrees.</summary>
public class StatPart_PhobosMooringLoading : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        float factor = MooringLoading.FactorFor(req.Thing, out _);
        if (factor > 1f) val *= factor;
    }

    public override string? ExplanationPart(StatRequest req)
    {
        float factor = MooringLoading.FactorFor(req.Thing, out _);
        return factor > 1f ? "PhobosHarbour_StatQuickLoading".Translate() + ": x" + factor.ToStringPercent() : null;
    }
}
