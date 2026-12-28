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
/// Arriving over another place on a mission: its map opened as walking in would open it, the aircraft flying in over the edge to circle its middle, or
/// the point the player picked where the map was open already (Framework 0.922.0).
/// A town whose map this opens is attacked by it, enemy or not, exactly as by Vehicle Framework's own attack, whose words and consequences these are.
/// </summary>
public class ArrivalAction_PhobosMission : ArrivalAction_AttackSettlement
{
    /// <summary>The point of the place it circles; none for the middle.</summary>
    IntVec3 point = IntVec3.Invalid;

    public ArrivalAction_PhobosMission()
    {
    }

    public ArrivalAction_PhobosMission(VehiclePawn vehicle, IntVec3 point) : base(vehicle, AerialVehicleArrivalModeDefOf.CenterDrop) => this.point = point;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref point, "phobosPoint", IntVec3.Invalid);
    }

    /// <summary>
    /// Framework 0.958.3: the place may have gone while she crossed the world (a camp with a time limit, a quest's site). Vehicle Framework's
    /// arrival ends her flight first and only then looks for the place, so with none she was on no map and in no flight: lost, with everyone
    /// aboard. With no place there she stays in flight over the tile, the player is told, and she turns for home if she can.
    /// </summary>
    public override void Arrived(GlobalTargetInfo target)
    {
        if (Find.WorldObjects.MapParentAt(target.Tile) != null)
        {
            base.Arrived(target);
            return;
        }
        AerialVehicleInFlight? flight = AerialVehicle;
        Messages.Message("PhobosMission_MsgPlaceGone".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), flight != null ? new LookTargets(flight) : LookTargets.Invalid,
            MessageTypeDefOf.NegativeEvent);
        // Home, where she has the fuel for it; where she has not, that is said, and she waits over the tile for an order.
        if (flight != null && vehicle.GetComp<CompPhobosFlight>() is { } comp) AircraftHome.FromWorld(flight, comp);
    }

    protected override void MapLoaded(Map map, bool generatedMap)
    {
        // A map already open was attacked, or not, when it was opened; a site is no town.
        if (generatedMap && map.Parent is Settlement) base.MapLoaded(map, generatedMap);
        vehicle.GetComp<CompPhobosFlight>()?.ArriveOnMission(map, point, generatedMap);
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
            FloatMenuAcceptanceReport may = ArrivalAction_AttackSettlement.CanAttack(vehicle, town);
            return may.Accepted ? null : may.FailReason.NullOrEmpty() ? "PhobosMission_RefusePlace".Translate(where).Resolve() : may.FailReason;
        }
        return Vehicles.Compatibility.AerialVehicleCompatibility.CanLandIn(place) ? null : "PhobosMission_RefusePlace".Translate(where).Resolve();
    }

    /// <summary>The faction a mission over this place would make an enemy of, or null: its town's map can only be opened by attacking it (the
    /// owner's card of 24 Dec 2026: allowed, after a warning).</summary>
    public static Faction? MakesEnemyOf(MapParent place) =>
        place is Settlement { HasMap: false, Faction: { IsPlayer: false } faction } && !faction.HostileTo(Faction.OfPlayer) ? faction : null;

    /// <summary>What Vehicle Framework says flying so many tiles burns, with the holding rule's tiles in hand.</summary>
    public static double WorldBurn(VehiclePawn vehicle, double tiles) =>
        vehicle.CompVehicleLauncher is { } launcher ? launcher.FuelNeededToLaunchAtDist((float)BingoRule.Hold.Tiles(tiles)) : 0;

    /// <summary>Sets off for another place, asked about already. Looked at once more, since it may have taxied first; whatever stops it is said.</summary>
    internal static void SetOut(VehiclePawn vehicle, MapParent? place, PlanetTile from, IntVec3 point, Action<TargetData<GlobalTargetInfo>, IArrivalAction> send)
    {
        if ((PlaceRefusal(vehicle, place, from) ?? vehicle.GetComp<CompPhobosFlight>()?.MissionFuelRefusal(from, place!.Tile)) is { } refused)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        var data = new TargetData<GlobalTargetInfo>();
        data.targets.Add(new GlobalTargetInfo(place!.Tile));
        send(data, new ArrivalAction_PhobosMission(vehicle, point));
        if (!Seen.On) return;
        if (Seen.Wants("aircraft.mission", vehicle, "sent")) Seen.Note("aircraft.mission", vehicle, place.LabelCap, "sent");
        if (vehicle.GetComp<CompPhobosFlight>() is { } flight && flight.SortieFuel(from, place.Tile, flight.SortieHours) is { } sum && Seen.Wants("aircraft.sortie-sum", vehicle))
        {
            Seen.Note("aircraft.sortie-sum", vehicle, place.LabelCap, values: new List<KeyValuePair<string, double>>
            {
                new("hours", flight.SortieHours), new("there", sum.There), new("over", sum.Over), new("home", sum.Home), new("aboard", sum.Aboard), new("left", sum.Left),
            });
        }
        if (MakesEnemyOf(place) != null && Seen.Wants("aircraft.mission", vehicle, "not an enemy")) Seen.Note("aircraft.mission", vehicle, place.LabelCap, "not an enemy");
    }

    /// <summary>What the cursor says over a place on the world map: why not, that it would make an enemy, or that it may go.</summary>
    public static string PickLabel(VehiclePawn vehicle, WorldObject? target, PlanetTile from)
    {
        if ((PlaceRefusal(vehicle, target, from) ?? vehicle.GetComp<CompPhobosFlight>()?.MissionFuelRefusal(from, target!.Tile)) is { } refused) return refused;
        var place = (MapParent)target!;
        NamedArgument where = place.LabelCap.Named("PLACE");
        string label = MakesEnemyOf(place) is { } faction ? "PhobosMission_PickFriendly".Translate(where, faction.NameColored.Named("FACTION")).Resolve()
            : "PhobosMission_PickGood".Translate(where).Resolve();
        if (vehicle.GetComp<CompPhobosFlight>() is not { } flight || flight.SortieFuel(from, place.Tile, flight.SortieHours) is not { } sum) return label;
        // The sum for the time last chosen (AR29); where that falls short a shorter one still does, or it would have been refused above.
        NamedArgument there = Mathf.CeilToInt((float)sum.There).Named("THERE"), over = Mathf.CeilToInt((float)sum.Over).Named("OVER"),
            home = Mathf.CeilToInt((float)sum.Home).Named("HOME"), time = Sorties.HoursText(flight.SortieHours).Named("TIME");
        return label + "\n" + (sum.Enough
            ? "PhobosMission_PickSum".Translate(there, over, time, home, Mathf.FloorToInt((float)sum.Left).Named("LEFT")).Resolve()
            : "PhobosMission_PickSumShort".Translate(there, over, time, home, Mathf.CeilToInt((float)-sum.Left).Named("SHORT")).Resolve());
    }
}
