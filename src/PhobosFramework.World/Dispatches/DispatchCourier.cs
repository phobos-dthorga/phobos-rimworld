using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>A way to bring goods to a place (Framework 0.448.0): its Def says where it goes; this says whether it can now, and does it.</summary>
public abstract class DispatchCourier
{
    public PhobosCourierDef def = null!;

    /// <summary>Why it cannot bring goods there now, or null when it can; an empty text for a reason the player need not hear (the faction has none of them).</summary>
    public virtual string? Refusal(Faction sender, DispatchPlace place) => null;

    /// <summary>Brings the goods. False when it came to nothing, with none of them used up.</summary>
    public abstract bool Deliver(Faction sender, DispatchPlace place, List<Thing> goods);
}

/// <summary>Chooses who brings a dispatch.</summary>
public static class DispatchCouriers
{
    static List<PhobosCourierDef>? ordered;

    static List<PhobosCourierDef> Ordered =>
        ordered ??= DefDatabase<PhobosCourierDef>.AllDefsListForReading.OrderBy(d => d.order).ThenBy(d => d.defName).ToList();

    static bool Goes(PhobosCourierDef courier, DispatchPlace place) => place.Road != null ? courier.road : place.Space ? courier.space : courier.ground;

    /// <summary>Those that can bring goods to this place now, the first choice first.</summary>
    public static IEnumerable<PhobosCourierDef> For(Faction sender, DispatchPlace place) =>
        Ordered.Where(d => Goes(d, place) && d.Worker.Refusal(sender, place) == null);

    /// <summary>Why nothing can bring goods to this place, or null when something can.</summary>
    public static string? Refusal(Faction sender, DispatchPlace place)
    {
        string? why = null;
        foreach (PhobosCourierDef courier in Ordered)
        {
            if (!Goes(courier, place)) continue;
            string? refused = courier.Worker.Refusal(sender, place);
            if (refused == null) return null;
            if (why.NullOrEmpty()) why = refused;
        }
        return why.NullOrEmpty() ? "PhobosDispatch_RefuseNoWay".Translate(sender.Name.Named("FACTION")).Resolve() : why;
    }
}

/// <summary>To a convoy on the road, where there is no map for it to come down on: straight into what the convoy carries (Framework 0.452.0).</summary>
public sealed class DispatchCourier_Road : DispatchCourier
{
    public override bool Deliver(Faction sender, DispatchPlace place, List<Thing> goods)
    {
        foreach (Thing thing in goods) CaravanInventoryUtility.GiveThing(place.Road!, thing);
        return true;
    }
}

/// <summary>
/// The game's own drop pods: to any ground, as goods bought from orbit come, and to a ship or a rock in space, onto open deck only. There a pod through the roof would let the
/// air out, as the game's own pods do, so with no open spot this way is refused and says so.
/// </summary>
public sealed class DispatchCourier_DropPods : DispatchCourier
{
    /// <summary>How far round the ship's engine an open spot is looked for, cells (authored; the game's own table of cells ends at 56).</summary>
    const float SpaceReachCells = 50f;

    /// <summary>How long a pod stands before it opens, in ticks: the game's own.</summary>
    const int OpenTicks = 110;

    public override string? Refusal(Faction sender, DispatchPlace place) =>
        !place.Space || OpenDeck(place).IsValid ? null : "PhobosDispatch_RefuseNoDeck".Translate().Resolve();

    public override bool Deliver(Faction sender, DispatchPlace place, List<Thing> goods)
    {
        if (!place.Space)
        {
            // Through a roof only where there is no open ground near, as the game then does by itself.
            DropPodUtility.DropThingsNear(place.Near, place.Map, goods, canRoofPunch: false, forbid: false, faction: sender);
            return true;
        }
        IntVec3 cell = OpenDeck(place);
        if (!cell.IsValid) return false;
        ActiveTransporterInfo? info = null;
        foreach (Thing thing in goods)
        {
            // A pod on its way down takes its cell, so each looks afresh. Once no open spot is left, the rest rides in the last pod.
            IntVec3 next = info == null ? cell : OpenDeck(place);
            if (next.IsValid)
            {
                info = new ActiveTransporterInfo { openDelay = OpenTicks, leaveSlag = false };
                info.innerContainer.TryAdd(thing);
                DropPodUtility.MakeDropPodAt(next, place.Map, info, sender);
            }
            else info!.innerContainer.TryAdd(thing);
        }
        return true;
    }

    /// <summary>The nearest spot a pod lands on without going through a roof, that the colony's people can walk to; Invalid with none.</summary>
    static IntVec3 OpenDeck(DispatchPlace place)
    {
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(place.Near, SpaceReachCells, useCenter: true))
        {
            if (DropCellFinder.IsGoodDropSpot(cell, place.Map, allowFogged: false, canRoofPunch: false) && place.Map.reachability.CanReachColony(cell)) return cell;
        }
        return IntVec3.Invalid;
    }
}
