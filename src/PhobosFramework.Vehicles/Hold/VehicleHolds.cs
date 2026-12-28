using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The vehicles a carrier holds, whichever hold keeps them, and the orders that put them out (Framework 0.584.0; the owner's ask of
/// 10 Dec 2026, after a HEMTT in the C-17 could be seen nowhere but one inspect line and came out only with everything else; the owner's
/// card the same day, "a whole new tab"; docs/development/vehicle-hold-tab.md). The holds: ours (<see cref="CompPhobosHold"/>), and any
/// other mod's comp named by the design's airdrop extension (holdComps) or its loadout (heldMassComps), read by name, such as the
/// C-17's CompC17Airlifter and the C-130's and C-295's CompVehicleBay. The Hold tab presents; this decides.
/// </summary>
public static class VehicleHolds
{
    /// <summary>How far from the ramp a vehicle put out may stand, in cells.</summary>
    const float PutOutRadius = 20f;

    /// <summary>Whether this design has a hold of any kind, so whether it gets the Hold tab. Read once, at start-up.</summary>
    public static bool HasHold(ThingDef def, PhobosVehicleLoadoutDef? loadout) =>
        def.comps.Any(c => c is CompProperties_PhobosHold)
        || def.GetModExtension<PhobosAirdropExtension>() is { holdComps.Count: > 0 }
        || loadout is { heldMassComps.Count: > 0 };

    /// <summary>Our own hold on this vehicle, if it has one.</summary>
    public static CompPhobosHold? Ours(VehiclePawn carrier) => carrier.GetComp<CompPhobosHold>();

    /// <summary>Every holder of vehicles this vehicle has: ours, and other mods' named by its extension or loadout.</summary>
    static IEnumerable<ThingOwner> Holders(VehiclePawn carrier)
    {
        if (Ours(carrier) is { } hold) yield return hold.GetDirectlyHeldThings();
        List<string>? named = carrier.def.GetModExtension<PhobosAirdropExtension>()?.holdComps;
        List<string>? weighed = carrier.GetComp<CompPhobosVehicleSystems>()?.Props.loadout?.heldMassComps;
        if ((named == null || named.Count == 0) && (weighed == null || weighed.Count == 0)) yield break;
        foreach (ThingComp comp in carrier.AllComps)
        {
            if (comp is CompPhobosHold || comp is not IThingHolder holder) continue;
            string name = comp.GetType().FullName ?? "";
            if ((named != null && named.Contains(name)) || (weighed != null && weighed.Contains(name)))
            {
                if (holder.GetDirectlyHeldThings() is { } owner) yield return owner;
            }
        }
    }

    /// <summary>The vehicles in its holds, in the order they went aboard.</summary>
    public static IEnumerable<VehiclePawn> Held(VehiclePawn carrier)
    {
        foreach (ThingOwner owner in Holders(carrier))
        {
            foreach (Thing thing in owner.ToList())
            {
                if (thing is VehiclePawn vehicle) yield return vehicle;
            }
        }
    }

    /// <summary>What its holds carry, in kilograms, by the weight a hold's own limit uses.</summary>
    public static float Kilograms(VehiclePawn carrier) => Held(carrier).Sum(Airdrop.VehicleKg);

    /// <summary>The ground behind its ramp: the cell past its back along its facing.</summary>
    public static IntVec3 RampCell(VehiclePawn carrier)
    {
        IntVec3 back = carrier.Rotation.Opposite.FacingCell;
        int reach = carrier.VehicleDef.Size.z / 2 + 1;
        return carrier.Position + new IntVec3(back.x * reach, 0, back.z * reach);
    }

    /// <summary>Why nothing can be put out of its holds now, or null. In the air by any flight, not only ours (Framework 0.854.1): the C-130
    /// and C-295 fly over the map on their own framework's flight, still spawned, and would have set a vehicle down beneath them.</summary>
    public static string? UnloadRefusal(VehiclePawn carrier)
    {
        NamedArgument who = carrier.LabelShort.Named("VEHICLE");
        if (!Held(carrier).Any()) return (carrier.GetComp<CompPhobosDeck>() != null ? "PhobosDeck_RefuseEmpty" : "PhobosHold_RefuseEmpty").Translate(who).Resolve();
        if (!carrier.Spawned || OnMapFlight.Airborne(carrier)) return "PhobosHold_RefuseNotOnGround".Translate(who).Resolve();
        if (carrier.Faction != Faction.OfPlayer) return "PhobosHold_RefuseNotYours".Translate(who).Resolve();
        // A trailer's deck has its ramps and its tipping to ask about first (Framework 0.905.0).
        return carrier.GetComp<CompPhobosDeck>()?.RampRefusal();
    }

    /// <summary>
    /// Drives one vehicle out behind the ramp, facing away; true when it went. With <paramref name="say"/>, a refusal or a lack of room is
    /// told, and so is a vehicle put out.
    /// </summary>
    public static bool PutOut(VehiclePawn carrier, VehiclePawn load, bool say = true)
    {
        if (UnloadRefusal(carrier) is { } refused)
        {
            if (say) Messages.Message(refused, carrier, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        if (load.holdingOwner == null || !Holders(carrier).Contains(load.holdingOwner)) return false;
        // Off a deck it comes down the ramps first, and stands on the ground at their foot (Framework 0.905.0).
        if (carrier.GetComp<CompPhobosDeck>() is { } deck) return deck.StartDown(load, say);
        return SetDown(carrier, load, carrier.Rotation.Opposite, say);
    }

    /// <summary>
    /// Stands a vehicle on the map whose carrier is being destroyed there: as near <paramref name="centre"/> as it fits, clear of
    /// <paramref name="avoid"/>; with no room anywhere it waits at a depot on the world map beside this place, as a lost convoy does, never
    /// in limbo and never destroyed (Framework 0.293.0 for the hold; one place since 0.959.0, when the sling and the hitch came to it). It
    /// must be out of its holder already. True when it stands on the map; false when it went to <paramref name="depot"/>, made here the
    /// first time one is needed. With <paramref name="underRoof"/>, roofed ground will do: a vehicle that drove in, not one from the air.
    /// </summary>
    internal static bool PutOutOrKeep(VehiclePawn vehicle, IntVec3 centre, Map map, CellRect avoid, ref PhobosSlingWreck? depot, bool underRoof = false)
    {
        if (SlingPlacement.TryFindClear(vehicle.VehicleDef, Rot4.North, map, centre, GenRadial.MaxRadialPatternRadius - 1f, avoid, out IntVec3 spot, underRoof))
        {
            GenSpawn.Spawn(vehicle, spot, map, Rot4.North, WipeMode.Vanish);
            return true;
        }
        if (depot == null)
        {
            PlanetTile near = PhobosSlingWreck.FreeTileNear(map.Tile);
            depot = PhobosSlingWreck.MakeDepot(near.Valid ? near : map.Tile);
        }
        depot.Keep(vehicle);
        return false;
    }

    /// <summary>
    /// A depot for what a carrier held when she is destroyed away from any map: shot down over the world map, or lost with a convoy
    /// (Framework 0.960.0; the owner's answer to card hold-lost-off-map, 29 Dec 2026: "A wreck site on the world map"). It lies on the
    /// tile beneath her, or the nearest free ground to it, which over the sea is the nearest shore (<see cref="PhobosSlingWreck.FreeTileWithin"/>).
    /// <b>Ask while she is still held</b>, in a comp's OnDestroy, which Vehicle Framework calls first: once the game has destroyed her,
    /// nothing holds her and she has no tile. With no tile to be found at all, the depot lies beside the player's home; null, with a
    /// line in the log, only when there is no home either. Agent choices, for the owner to revise: the nearest shore over the sea, and
    /// that what was carried is not harmed by the carrier's fall.
    /// </summary>
    internal static PhobosSlingWreck? DepotOffMap(VehiclePawn carrier)
    {
        PlanetTile under = carrier.ParentHolder is AerialVehicleInFlight { Flying: true } flight ? FlightPlace.TileUnder(flight) : WorldPlaces.TileOf(carrier);
        if (!under.Valid) under = Find.AnyPlayerHomeMap?.Tile ?? PlanetTile.Invalid;
        if (!under.Valid)
        {
            VehicleSystemsMod.Logger.Warn(carrier.LabelShort + " was destroyed away from any map with vehicles aboard, and no place on the world could be found for them.");
            return null;
        }
        PlanetTile free = PhobosSlingWreck.FreeTileWithin(under);
        return PhobosSlingWreck.MakeDepot(free.Valid ? free : under);
    }

    /// <summary>Whether there is room behind the ramp for a vehicle facing this way, and where.</summary>
    internal static bool RoomBehind(VehiclePawn carrier, VehiclePawn load, Rot4 facing, out IntVec3 spot) =>
        SlingPlacement.TryFindClear(load.VehicleDef, facing, carrier.Map, RampCell(carrier), PutOutRadius, carrier.VehicleRect(), out spot, underRoof: true);

    /// <summary>Stands a held vehicle on the ground behind the ramp; false, and it stays aboard, when there is no room.</summary>
    internal static bool SetDown(VehiclePawn carrier, VehiclePawn load, Rot4 facing, bool say)
    {
        Map map = carrier.Map;
        if (!RoomBehind(carrier, load, facing, out IntVec3 spot))
        {
            if (say) Messages.Message("PhobosHold_MsgNoRoomOne".Translate(load.LabelShort.Named("LOAD"), carrier.LabelShort.Named("VEHICLE")).Resolve(),
                carrier, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        load.holdingOwner.Remove(load);
        GenSpawn.Spawn(load, spot, map, facing, WipeMode.Vanish);
        CarriedLoads.Changed(carrier);
        if (carrier.GetComp<CompPhobosDeck>() == null) Seen.Note("vehicle.hold", carrier, carrier.def.defName, "unloaded");
        if (say) Messages.Message("PhobosHold_MsgUnloaded".Translate(load.LabelShort.Named("LOAD"), carrier.LabelShort.Named("VEHICLE")).Resolve(),
            load, MessageTypeDefOf.SilentInput, historical: false);
        return true;
    }

    /// <summary>Drives every vehicle out; any that finds no room stays aboard, and it says how many.</summary>
    public static void PutOutAll(VehiclePawn carrier)
    {
        if (UnloadRefusal(carrier) is { } refused)
        {
            Messages.Message(refused, carrier, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (carrier.GetComp<CompPhobosDeck>() is { } deck)
        {
            deck.EmptyDeck();
            return;
        }
        int stayed = 0;
        foreach (VehiclePawn load in Held(carrier).ToList())
        {
            if (!PutOut(carrier, load, say: false)) stayed++;
        }
        if (stayed > 0) Messages.Message("PhobosHold_MsgNoRoom".Translate(stayed.Named("COUNT"), carrier.LabelShort.Named("VEHICLE")).Resolve(), carrier,
            MessageTypeDefOf.RejectInput, historical: false);
    }
}
