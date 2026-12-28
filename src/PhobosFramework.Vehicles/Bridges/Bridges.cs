using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Insides;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Seen = Phobos.VehicleSystems.Seen;

namespace Phobos.Framework.Bridges;

// Framework 0.733.0 (docs/development/rooms-that-close.md, RL12, RL13 and RL15; the hub's SB20, its trunk): the bridges between a host's map
// and a room of its own. Nothing here names a submarine, a vehicle or a machine. A room is a far side: open, it is a map; shut, its goods wait
// in a stowage and are set down on its stores racks when it opens. Proved first on the generator hall's walk-in inside (walk-in-machines.md).

/// <summary>
/// A room on the far side of a bridge (a walk-in inside, a room that closes): where goods sent across arrive while it is open, and where they
/// wait while it is shut. A host's comp implements it; the hatch (<see cref="CompPhobosHatch"/>), the stores trunk
/// (<see cref="Building_PhobosTrunk"/>) and the feeder (<see cref="CompPhobosFeeder"/>) find it on the host.
/// </summary>
public interface IPhobosFarSide
{
    /// <summary>The thing whose room it is, standing on the near map.</summary>
    ThingWithComps FarHost { get; }

    /// <summary>The room's map while it is open, else null.</summary>
    Map? FarMap { get; }

    /// <summary>Where goods wait while the room is shut; null where the room cannot hold goods shut.</summary>
    PhobosStowage? Stowage { get; }

    /// <summary>How many cells of stores racks the room has (from its plan or census): what it may hold while shut, by <see cref="BridgeRule.StowLimit"/>.</summary>
    int RackCells { get; }

    /// <summary>The cells of its stores racks on its open map, nearest the way in first.</summary>
    IEnumerable<IntVec3> Racks(Map open);

    /// <summary>Where goods are set down on its open map when no rack has room: beside the way in.</summary>
    IntVec3 WayIn(Map open);
}

/// <summary>
/// Goods held for a shut room (Framework 0.733.0): a holder of things the game reaches through the host's hatch, so what is stowed counts as
/// the colony's. Saved by whoever owns it (the walk-in comp, a ledger), with its own key.
/// </summary>
public sealed class PhobosStowage : IThingHolder, IExposable
{
    ThingOwner<Thing> things;
    /// <summary>Who holds it, for the game's walk up the holders (not saved: the owner sets it after a load).</summary>
    [Unsaved] internal IThingHolder? parent;

    public PhobosStowage() => things = new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);

    public PhobosStowage(IThingHolder? parent) : this() => this.parent = parent;

    public ThingOwner<Thing> Things => things;

    public int Count => things.Count;

    public IThingHolder? ParentHolder => parent;

    public ThingOwner GetDirectlyHeldThings() => things;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

    public void ExposeData()
    {
        Scribe_Deep.Look(ref things, "PhobosStowage_Things", this);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) things ??= new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
    }
}

/// <summary>
/// What every bridge does (Framework 0.733.0): sends a thing across, sets a shut room's goods down when it opens, stows them again when it
/// shuts, and gives a feeder fuel from them. Each move is a lift and a set-down, checked so nothing is ever in neither place (RL7).
/// </summary>
public static class RoomBridges
{
    /// <summary>How many stacks one rack cell holds: the game's own shelf's <c>maxItemsInCell</c>.</summary>
    public const int StacksPerRackCell = 3;

    /// <summary>The far side a host offers, or null: the first comp of the host that is one.</summary>
    public static IPhobosFarSide? Of(Thing? host)
    {
        if (host is not ThingWithComps withComps) return null;
        foreach (ThingComp comp in withComps.AllComps)
        {
            if (comp is IPhobosFarSide side) return side;
        }
        return null;
    }

    /// <summary>The room a map is, or null: a walk-in inside today. A room that closes joins here when its first building host does.</summary>
    public static IPhobosFarSide? RoomOf(Map? map) => WalkIns.InsideOf(map);

    /// <summary>A host touching a thing of ours on its map (a trunk's near shelf, a feeder), or null: the first thing beside it that has a far side.</summary>
    public static IPhobosFarSide? Touching(Thing self)
    {
        if (!self.Spawned) return null;
        Map map = self.Map;
        foreach (IntVec3 cell in GenAdj.CellsAdjacent8Way(self))
        {
            if (!cell.InBounds(map)) continue;
            foreach (Thing thing in cell.GetThingList(map))
            {
                if (thing != self && Of(thing) is { } side) return side;
            }
        }
        return null;
    }

    /// <summary>Every tank (the game's <c>CompRefuelable</c>, ours or any mod's) on a thing touching this one, each once.</summary>
    public static List<CompRefuelable> TanksTouching(Thing self)
    {
        var tanks = new List<CompRefuelable>();
        if (!self.Spawned) return tanks;
        Map map = self.Map;
        foreach (IntVec3 cell in GenAdj.CellsAdjacent8Way(self))
        {
            if (!cell.InBounds(map)) continue;
            foreach (Thing thing in cell.GetThingList(map))
            {
                if (thing != self && thing.TryGetComp<CompRefuelable>() is { } tank && !tanks.Contains(tank)) tanks.Add(tank);
            }
        }
        return tanks;
    }

    /// <summary>The far side's goods now: its stowage while shut, and what lies on its racks while open.</summary>
    public static IEnumerable<Thing> Goods(IPhobosFarSide side)
    {
        if (side.Stowage is { } stowage)
        {
            foreach (Thing thing in stowage.Things) yield return thing;
        }
        if (side.FarMap is not { } open) yield break;
        foreach (IntVec3 cell in side.Racks(open))
        {
            foreach (Thing thing in cell.GetThingList(open))
            {
                if (thing.def.category == ThingCategory.Item) yield return thing;
            }
        }
    }

    /// <summary>Why this thing cannot go across now, or null.</summary>
    public static string? SendRefusal(IPhobosFarSide side, Thing thing)
    {
        NamedArgument host = side.FarHost.LabelShort.Named("HOST");
        if (!side.FarHost.Spawned) return "PhobosBridges_HostGone".Translate(host).Resolve();
        if (side.FarMap != null) return null;
        if (side.Stowage is not { } stowage || side.RackCells <= 0) return "PhobosBridges_NoRack".Translate(host).Resolve();
        bool merges = stowage.Things.Any(held => held.CanStackWith(thing) && held.stackCount + thing.stackCount <= held.def.stackLimit);
        return BridgeRule.MayStow(side.RackCells, StacksPerRackCell, stowage.Count, merges)
            ? null
            : "PhobosBridges_RackFull".Translate(host, BridgeRule.StowLimit(side.RackCells, StacksPerRackCell).Named("STACKS")).Resolve();
    }

    /// <summary>
    /// Sends a thing across, unspawned and held by nobody else: set down on a rack of the open room (else beside its way in), or into its
    /// stowage while it is shut. False, with the thing unchanged, where it could not go (the caller puts it back where it was).
    /// </summary>
    public static bool Send(IPhobosFarSide side, Thing thing)
    {
        if (thing.Spawned || thing.holdingOwner != null || SendRefusal(side, thing) != null) return false;
        if (side.FarMap is { } open)
        {
            if (!SetDown(side, open, thing)) return false;
        }
        else if (!side.Stowage!.Things.TryAdd(thing, canMergeWithExistingStacks: true))
        {
            return false;
        }
        // RL7: it is in one place now, the room's map or its stowage (merged into a stack there, it is destroyed as a separate thing).
        if (!thing.Destroyed && !thing.Spawned && thing.holdingOwner == null) return false;
        if (Seen.Wants("bridges.sent", side.FarHost)) Seen.Note("bridges.sent", side.FarHost, thing.def.defName, variant: side.FarMap != null ? "Open" : "Shut");
        return true;
    }

    /// <summary>Sets a thing down on the open room: on the first rack with room, else beside its way in.</summary>
    static bool SetDown(IPhobosFarSide side, Map open, Thing thing)
    {
        foreach (IntVec3 rack in side.Racks(open))
        {
            if (StoreUtility.IsGoodStoreCell(rack, open, thing, null, Faction.OfPlayer) || rack.GetItemCount(open) < rack.GetMaxItemsAllowedInCell(open))
            {
                if (GenPlace.TryPlaceThing(thing, rack, open, ThingPlaceMode.Direct)) return true;
            }
        }
        return GenPlace.TryPlaceThing(thing, side.WayIn(open), open, ThingPlaceMode.Near);
    }

    /// <summary>The room has opened: everything stowed is set down on its racks, else beside its way in.</summary>
    public static void Unstow(IPhobosFarSide side, Map open)
    {
        if (side.Stowage is not { } stowage || stowage.Count == 0) return;
        int count = stowage.Count;
        foreach (Thing thing in stowage.Things.ToList())
        {
            stowage.Things.Remove(thing);
            if (!SetDown(side, open, thing)) stowage.Things.TryAdd(thing);
        }
        if (Seen.Wants("bridges.unstowed", side.FarHost)) Seen.Note("bridges.unstowed", side.FarHost,
            values: new[] { new KeyValuePair<string, double>("stacks", count - stowage.Count) });
    }

    /// <summary>The room is shutting: what lies on its racks is stowed, so it is there when it opens again. Returns how many stacks were stowed.</summary>
    public static int Stow(IPhobosFarSide side, Map open)
    {
        if (side.Stowage is not { } stowage) return 0;
        int stowed = 0;
        foreach (IntVec3 rack in side.Racks(open).ToList())
        {
            foreach (Thing thing in rack.GetThingList(open).Where(static t => t.def.category == ThingCategory.Item).ToList())
            {
                thing.DeSpawn();
                if (stowage.Things.TryAdd(thing, canMergeWithExistingStacks: true)) stowed++;
                else GenPlace.TryPlaceThing(thing, rack, open, ThingPlaceMode.Near);
            }
        }
        return stowed;
    }

    /// <summary>The host is gone from its map: everything stowed is set down where it stood, so nothing is lost with it.</summary>
    public static void Spill(PhobosStowage? stowage, Map? map, IntVec3 at)
    {
        if (stowage == null || stowage.Count == 0) return;
        map ??= Find.AnyPlayerHomeMap;
        if (map == null) return;
        IntVec3 near = at.IsValid && at.InBounds(map) ? at : map.Center;
        foreach (Thing thing in stowage.Things.ToList())
        {
            stowage.Things.Remove(thing);
            GenPlace.TryPlaceThing(thing, near, map, ThingPlaceMode.Near);
        }
    }

    /// <summary>
    /// Pours fuel from the far side's goods into a tank (RL15): what the tank's own fuel filter takes, up to full, by
    /// <see cref="BridgeRule.FeedCount"/>. Returns the units poured.
    /// </summary>
    public static int Feed(IPhobosFarSide side, CompRefuelable tank)
    {
        if (!BridgeRule.ShouldFeed(tank.allowAutoRefuel, tank.IsFull)) return 0;
        int wanted = tank.GetFuelCountToFullyRefuel();
        int poured = 0;
        foreach (Thing fuel in Goods(side).Where(thing => tank.Props.fuelFilter.Allows(thing)).ToList())
        {
            int count = BridgeRule.FeedCount(wanted - poured, fuel.stackCount);
            if (count <= 0) break;
            Thing piece = fuel.SplitOff(count);
            tank.Refuel(count);
            piece.Destroy();
            poured += count;
        }
        return poured;
    }
}
