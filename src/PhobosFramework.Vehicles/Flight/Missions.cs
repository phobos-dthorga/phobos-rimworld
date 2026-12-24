using System;
using System.Collections.Generic;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using SmashTools.Targeting;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

// Fly a mission (Framework 0.892.0; docs/development/aircraft-orders.md, AO1): one order that sends an aircraft to work over a point of this map or
// another place, circling there with its guns free, until it is called home, its fuel says so or its guns are empty.

/// <summary>
/// Arriving over another place on a mission: its map opened as walking in would open it, the aircraft flying in over the edge to circle its middle.
/// An enemy town whose map this opens is attacked by it, exactly as by Vehicle Framework's own attack, whose words and consequences these are.
/// </summary>
public class ArrivalAction_PhobosMission : ArrivalAction_AttackSettlement
{
    public ArrivalAction_PhobosMission()
    {
    }

    public ArrivalAction_PhobosMission(VehiclePawn vehicle) : base(vehicle, AerialVehicleArrivalModeDefOf.CenterDrop)
    {
    }

    protected override void MapLoaded(Map map, bool generatedMap)
    {
        // A map already open was attacked, or not, when it was opened; a site is no town.
        if (generatedMap && map.Parent is Settlement) base.MapLoaded(map, generatedMap);
        vehicle.GetComp<CompPhobosFlight>()?.ArriveOnMission(map);
    }
}

/// <summary>The service the mission button goes through: where a mission may go, and sending it.</summary>
public static class Missions
{
    /// <summary>Why a mission cannot go to this world object, or null.</summary>
    public static string? PlaceRefusal(VehiclePawn vehicle, WorldObject? target, PlanetTile from)
    {
        if (target is not MapParent { Spawned: true } place) return "PhobosMission_RefuseEmpty".Translate().Resolve();
        NamedArgument where = place.LabelCap.Named("PLACE");
        if (!WorldPlaces.SameLayer(from, place.Tile)) return "PhobosMission_RefuseLayer".Translate(where).Resolve();
        if (place.HasMap) return null;
        if (place.EnterCooldownBlocksEntering()) return "PhobosMission_RefuseCooldown".Translate(where).Resolve();
        if (place is Settlement town)
        {
            if (town.Faction is not { } faction || !faction.HostileTo(Faction.OfPlayer)) return "PhobosMission_RefuseFriendly".Translate(where).Resolve();
            FloatMenuAcceptanceReport may = ArrivalAction_AttackSettlement.CanAttack(vehicle, town);
            return may.Accepted ? null : may.FailReason.NullOrEmpty() ? "PhobosMission_RefusePlace".Translate(where).Resolve() : may.FailReason;
        }
        return Vehicles.Compatibility.AerialVehicleCompatibility.CanLandIn(place) ? null : "PhobosMission_RefusePlace".Translate(where).Resolve();
    }

    /// <summary>What Vehicle Framework says flying so many tiles burns, with the holding rule's tiles in hand.</summary>
    public static double WorldBurn(VehiclePawn vehicle, double tiles) =>
        vehicle.CompVehicleLauncher is { } launcher ? launcher.FuelNeededToLaunchAtDist((float)BingoRule.Hold.Tiles(tiles)) : 0;

    /// <summary>
    /// Sends it to another place, from a map or from its flight across the world, <paramref name="send"/> being whichever launch it has. A place
    /// whose map is not open yet is asked about first, each time (the owner's card of 23 Dec 2026).
    /// </summary>
    public static bool OrderAway(VehiclePawn vehicle, WorldObject? target, PlanetTile from, Action<TargetData<GlobalTargetInfo>, IArrivalAction> send)
    {
        if (vehicle.GetComp<CompPhobosFlight>() is not { } flight) return false;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE");
        string? refused = PlaceRefusal(vehicle, target, from) ?? flight.MissionFuelRefusal(from, target!.Tile);
        if (refused != null)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        var place = (MapParent)target!;
        void Go()
        {
            var data = new TargetData<GlobalTargetInfo>();
            data.targets.Add(new GlobalTargetInfo(place.Tile));
            send(data, new ArrivalAction_PhobosMission(vehicle));
            if (Seen.Wants("aircraft.mission", vehicle, "sent")) Seen.Note("aircraft.mission", vehicle, place.LabelCap, "sent");
        }
        if (place.HasMap) Go();
        else
        {
            Find.WindowStack.Add(new Dialog_MessageBox("PhobosMission_AskOpen".Translate(who, place.LabelCap.Named("PLACE")).Resolve(),
                "PhobosMission_AskOpenGo".Translate().Resolve(), Go, "CancelButton".Translate().Resolve()));
        }
        return true;
    }
}
