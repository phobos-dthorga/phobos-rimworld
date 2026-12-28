using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Seen = Phobos.VehicleSystems.Seen;

namespace Phobos.Framework.Bridges;

// Framework 0.733.0 (docs/development/rooms-that-close.md, RL13 and RL15; the hub's SB20, its trunk): the stores trunk's near shelf, which
// sends what haulers store on it into the room of the host it stands beside, and the feeder, which fills the tanks beside it from a host's
// stores. The trunk's far shelf is a stores rack in the room's own plan (CabinCell.Stores, a plain Building_Storage of the inside's Defs).

/// <summary>
/// A stores trunk's near shelf: an ordinary shelf haulers fill by its storage settings, standing beside a host with a room. Every 250 ticks
/// what is on it goes across, onto the room's racks or into its stowage while it is shut; what the room cannot take stays on the shelf, and
/// its inspect text says why. A forbidden thing stays, so the player can keep something back.
/// </summary>
public class Building_PhobosTrunk : Building_Storage
{
    /// <summary>Why the last look left something on the shelf, or null (not saved: the next look says it again).</summary>
    [Unsaved] string? waiting;

    public IPhobosFarSide? Side => RoomBridges.Touching(this);

    public override void TickRare()
    {
        base.TickRare();
        waiting = Trunks.Look(this);
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string line = Side is not { } side ? "PhobosTrunk_NoHost".Translate().Resolve()
            : waiting ?? "PhobosTrunk_Sends".Translate(side.FarHost.LabelShort.Named("HOST")).Resolve();
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }
}

/// <summary>What a stores trunk does at each look.</summary>
public static class Trunks
{
    /// <summary>Sends across everything on the shelf that the room can take. Returns why something stays, or null.</summary>
    public static string? Look(Building_PhobosTrunk shelf)
    {
        if (!shelf.Spawned || shelf.Side is not { } side) return null;
        string? why = null;
        int sent = 0;
        Map map = shelf.Map;
        foreach (Thing thing in shelf.GetSlotGroup().HeldThings.ToList())
        {
            if (thing.IsForbidden(Faction.OfPlayer) || map.reservationManager.IsReservedByAnyoneOf(thing, Faction.OfPlayer)) continue;
            if (RoomBridges.SendRefusal(side, thing) is string refusal)
            {
                why = refusal;
                continue;
            }
            IntVec3 cell = thing.Position;
            thing.DeSpawn();
            if (RoomBridges.Send(side, thing))
            {
                sent++;
                continue;
            }
            // RL7: it could not go, so it is set down again where it was, never lost between the two.
            GenSpawn.Spawn(thing, cell, map);
            why = "PhobosTrunk_CouldNotSend".Translate(thing.LabelShort.Named("THING")).Resolve();
        }
        if (sent > 0 && Seen.Wants("bridges.trunk-sent", side.FarHost)) Seen.Note("bridges.trunk-sent", side.FarHost, shelf.def.defName);
        return why;
    }
}

/// <summary>A feeder: fills the tanks beside it from a host's stores. Nothing to set in XML.</summary>
public class CompProperties_PhobosFeeder : CompProperties
{
    public CompProperties_PhobosFeeder() => compClass = typeof(CompPhobosFeeder);
}

/// <summary>
/// The feeder (RL15): every 250 ticks it pours fuel into every tank on a thing touching it (the game's <c>CompRefuelable</c>, so the
/// game's generators, ours and any mod's), from the stores of the room it stands in, or else of a host it stands beside. A tank takes only
/// what its own fuel filter allows, and only while the player has left it to be refuelled automatically. Saves nothing.
/// </summary>
public class CompPhobosFeeder : ThingComp
{
    /// <summary>What the last look found, for the inspect text (not saved: worked out again at the next look).</summary>
    [Unsaved] int tanks;
    [Unsaved] IPhobosFarSide? side;

    public override void CompTickRare()
    {
        base.CompTickRare();
        side = Feeders.Source(parent);
        tanks = Feeders.Look(parent, side);
    }

    public override string CompInspectStringExtra()
    {
        if (side == null) return "PhobosFeeder_NoStores".Translate().Resolve();
        if (tanks == 0) return "PhobosFeeder_NoTanks".Translate(side.FarHost.LabelShort.Named("HOST")).Resolve();
        return "PhobosFeeder_Feeds".Translate(tanks.Named("COUNT"), side.FarHost.LabelShort.Named("HOST")).Resolve();
    }
}

/// <summary>What a feeder does at each look.</summary>
public static class Feeders
{
    /// <summary>Whose stores a feeder pours from: the room it stands in, else a host it touches; null where neither.</summary>
    public static IPhobosFarSide? Source(Thing feeder) => feeder.Spawned ? RoomBridges.RoomOf(feeder.Map) ?? RoomBridges.Touching(feeder) : null;

    /// <summary>Pours into every tank beside the feeder. Returns how many tanks stand beside it.</summary>
    public static int Look(Thing feeder, IPhobosFarSide? side)
    {
        List<CompRefuelable> tanks = RoomBridges.TanksTouching(feeder);
        if (side == null) return tanks.Count;
        foreach (CompRefuelable tank in tanks)
        {
            int poured = RoomBridges.Feed(side, tank);
            if (poured > 0 && Seen.Wants("bridges.fed", tank.parent))
                Seen.Note("bridges.fed", tank.parent, side.FarHost.def.defName,
                    values: new[] { new KeyValuePair<string, double>("units", poured) });
        }
        return tanks.Count;
    }
}
