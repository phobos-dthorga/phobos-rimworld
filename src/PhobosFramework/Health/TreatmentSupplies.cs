using System;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Health;

/// <summary>
/// How a treatment holds its item (Framework 0.399.0): the reservation its work giver checks and its driver takes, written once so the two
/// always agree (before, a device's check asked for the whole stack while its driver held one item).
/// </summary>
public readonly struct SupplyHold
{
    public readonly int MaxPawns;
    public readonly int StackCount;

    public SupplyHold(int maxPawns, int stackCount)
    {
        MaxPawns = maxPawns;
        StackCount = stackCount;
    }

    /// <summary>One item from a stack others may also take from: a dose or a pill (as the game's own ingest jobs hold a stack).</summary>
    public static readonly SupplyHold OneOfStack = new(10, 1);

    /// <summary>One device, by one doctor at a time: a kit or a hand pump.</summary>
    public static readonly SupplyHold OneDevice = new(1, 1);

    /// <summary>The work giver's check.</summary>
    public bool CanTake(Pawn pawn, Thing thing) => pawn.CanReserve(thing, MaxPawns, StackCount);

    /// <summary>The driver's hold, taken before the doctor sets off.</summary>
    public bool Take(Pawn pawn, Thing thing, Job job, bool errorOnFailed) => pawn.Reserve(thing, job, MaxPawns, StackCount, null, errorOnFailed);
}

/// <summary>
/// The one search for a treatment's item (Framework 0.399.0; the owner's card of 1 Dec 2026, "medicine searches"): what the seeker carries
/// first, then the nearest stack they can reach and hold, never one that is burning or forbidden to them. Doses, devices and radiation
/// medicine ask it alike; each passes its hold, the danger its walk may cross, and anything of its own (fit to eat now, socially proper).
/// <para>Cost: the game's own closest-thing search over the item's list, as each search did before.</para>
/// </summary>
public static class TreatmentSupplies
{
    /// <summary>The first of these the pawn carries in their pack, or null.</summary>
    public static Thing? Carried(Pawn pawn, ThingDef def)
    {
        ThingOwner<Thing>? inventory = pawn.inventory?.innerContainer;
        if (inventory == null) return null;
        for (int i = 0; i < inventory.Count; i++)
        {
            if (inventory[i].def == def) return inventory[i];
        }
        return null;
    }

    /// <summary>What the seeker carries, else the nearest usable stack they can reach and hold, or null.</summary>
    public static Thing? Find(Pawn seeker, ThingDef def, SupplyHold hold, Danger danger = Danger.Deadly, Predicate<Thing>? also = null)
    {
        if (Carried(seeker, def) is { } carried) return carried;
        if (seeker.Map is not { } map) return null;
        return GenClosest.ClosestThingReachable(seeker.Position, map, ThingRequest.ForDef(def), PathEndMode.ClosestTouch, TraverseParms.For(seeker, danger),
            9999f, thing => Usable(thing, seeker) && hold.CanTake(seeker, thing) && (also == null || also(thing)));
    }

    /// <summary>The nearest usable stack to <paramref name="forbiddenFor"/>, with nobody to walk for it (a dev action's what-if): no hold, no path.</summary>
    public static Thing? Nearest(Pawn forbiddenFor, ThingDef def)
    {
        if (forbiddenFor.Map is not { } map) return null;
        return GenClosest.ClosestThing_Global(forbiddenFor.Position, map.listerThings.ThingsOfDef(def), 99999f, thing => Usable(thing, forbiddenFor));
    }

    /// <summary>A stack a treatment may use: on the map, not forbidden to the seeker, and not burning.</summary>
    public static bool Usable(Thing thing, Pawn seeker) => thing.Spawned && !thing.IsForbidden(seeker) && !thing.IsBurning();
}
