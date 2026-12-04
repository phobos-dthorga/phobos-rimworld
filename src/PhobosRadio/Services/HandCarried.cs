using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Where something is that the colony sends by hand (Radio 0.197.0, from the cases of research papers of 0.168.0): a case, a mailbag or a code book, on a map, in a caravan, in
/// the air, or lost. Asked once a game hour by whoever sent it; the thing itself does nothing.
/// </summary>
public static class HandCarried
{
    /// <summary>Whether it is gone: destroyed, left on a map that is no more, or with somebody who was carried off or is nobody's friend.</summary>
    public static bool Gone(Thing? thing)
    {
        if (thing is null or { Destroyed: true } or { Discarded: true }) return true;
        for (IThingHolder? holder = thing.ParentHolder; holder != null; holder = holder.ParentHolder)
            if (holder is Pawn_InventoryTracker { pawn: { } pawn } && (PawnUtility.IsKidnappedPawn(pawn) || pawn.Faction != null && !pawn.Faction.IsPlayer)) return true;
        return false;
    }

    /// <summary>The caravan, aircraft or other place on the world map that carries it; null on a map.</summary>
    public static WorldObject? Carrier(Thing? thing)
    {
        if (thing == null || thing.MapHeld != null) return null;
        for (IThingHolder? holder = thing.ParentHolder; holder != null; holder = holder.ParentHolder)
            if (holder is WorldObject carrier) return carrier;
        return null;
    }

    /// <summary>The home of the colony's it lies at; null with none.</summary>
    public static Map? Home(Thing? thing) => thing?.MapHeld is { IsPlayerHome: true } map ? map : null;

    /// <summary>Where it is, in words.</summary>
    public static string WhereText(Thing? thing) =>
        thing?.MapHeld is { } map ? "PhobosRadioJoint_CaseAt".Translate(map.Parent.LabelCap.Named("PLACE")).Resolve()
        : Carrier(thing) is { } carrier ? "PhobosRadioJoint_CaseWith".Translate(carrier.LabelCap.Named("CARRIER")).Resolve()
        : "PhobosRadioJoint_CaseOnWay".Translate().Resolve();
}
