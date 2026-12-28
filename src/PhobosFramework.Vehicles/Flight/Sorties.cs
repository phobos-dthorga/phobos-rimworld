using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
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

/// <summary>
/// Sending an aircraft on a mission to another place (Framework 0.922.0, slice ar-s3; docs/development/aircraft-attack-runs.md, AR28 to AR30): the place
/// is picked on the world map with its reach drawn round it, one window shows the fuel for the time over it and asks, and over a map already open the
/// player picks the point it circles. The window shows and asks; <see cref="Missions"/> judges and sends.
/// </summary>
public static class Sorties
{
    /// <summary>The tile it is over: its map's, or the one under it while it crosses the world. Invalid anywhere else (carried, in a caravan).</summary>
    public static PlanetTile TileOf(VehiclePawn vehicle) => vehicle.Spawned ? vehicle.Map.Tile
        : vehicle.ParentHolder is AerialVehicleInFlight { Flying: true } flight ? FlightPlace.TileUnder(flight) : PlanetTile.Invalid;

    /// <summary>Hours of the game, in words.</summary>
    public static string HoursText(int hours) =>
        hours == 1 ? "PhobosMission_HourOne".Translate().Resolve() : "PhobosMission_Hours".Translate(hours.Named("HOURS")).Resolve();

    static string FuelText(double fuel) => "PhobosMission_Fuel".Translate(Mathf.CeilToInt((float)fuel).Named("FUEL")).Resolve();

    /// <summary>Picks the place on the world map, the rings of its reach drawn while it lasts.</summary>
    public static void PickPlace(VehiclePawn vehicle, Texture2D cursor, Action<TargetData<GlobalTargetInfo>, IArrivalAction> send)
    {
        if (vehicle.GetComp<CompPhobosFlight>() is not { } flight) return;
        CameraJumper.TryJump(CameraJumper.GetWorldTarget(new GlobalTargetInfo(TileOf(vehicle))));
        var rings = new SortieRings(flight);
        Find.WorldTargeter.BeginTargeting(target => Order(vehicle, target.WorldObject, cursor, send), canTargetTiles: true, mouseAttachment: cursor,
            closeWorldTabWhenFinished: false, onUpdate: rings.Draw,
            extraLabelGetter: target => target.IsValid ? Missions.PickLabel(vehicle, target.WorldObject, TileOf(vehicle)) : null);
    }

    /// <summary>The place picked: refused with its reason, or asked about. True closes the picking.</summary>
    static bool Order(VehiclePawn vehicle, WorldObject? target, Texture2D cursor, Action<TargetData<GlobalTargetInfo>, IArrivalAction> send)
    {
        if (vehicle.GetComp<CompPhobosFlight>() is not { } flight) return false;
        PlanetTile from = TileOf(vehicle);
        string? refused = Missions.PlaceRefusal(vehicle, target, from) ?? flight.MissionFuelRefusal(from, target!.Tile);
        NoteReach(flight, target, from);
        if (refused != null)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        Ask(flight, (MapParent)target!, from, cursor, send);
        return true;
    }

    /// <summary>The window: what it burns there, over the place for each time that may be chosen, and home.</summary>
    static void Ask(CompPhobosFlight flight, MapParent place, PlanetTile from, Texture2D cursor, Action<TargetData<GlobalTargetInfo>, IArrivalAction> send)
    {
        VehiclePawn vehicle = flight.Vehicle;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE"), where = place.LabelCap.Named("PLACE");
        bool burns = flight.SortieFuel(from, place.Tile, SortieRule.LeastHours) != null;
        int[] hours = burns ? SortieRule.Hours : Array.Empty<int>();
        KitWindow.Open(new Dialog_PhobosOrder("PhobosMission_AskTitle".Translate(where).Resolve(), "PhobosMission_AskTime".Translate().Resolve(),
            hours.Select(HoursText).ToList(), Math.Max(0, Array.IndexOf(hours, flight.SortieHours)),
            i => OrderFor(flight, place, from, burns ? hours[i] : 0), "PhobosMission_AskGo".Translate(who).Resolve(),
            i =>
            {
                if (burns) flight.SetSortieHours(hours[i]);
                if (place.HasMap) PickPoint(vehicle, place, cursor, point => Depart(flight, place, point, send));
                else Depart(flight, place, IntVec3.Invalid, send);
            }));
    }

    /// <summary>What the window shows for one time over the place.</summary>
    static KitOrder OrderFor(CompPhobosFlight flight, MapParent place, PlanetTile from, int hours)
    {
        VehiclePawn vehicle = flight.Vehicle;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE");
        var notes = new List<string>();
        if (Missions.MakesEnemyOf(place) is { } faction) notes.Add("PhobosMission_AskOpenFriendly".Translate(who, faction.NameColored.Named("FACTION")).Resolve());
        else if (!place.HasMap) notes.Add("PhobosMission_AskAttack".Translate().Resolve());
        var order = new KitOrder
        {
            Lead = (place.HasMap ? "PhobosMission_AskOver" : "PhobosMission_AskOpen").Translate(who).Resolve(),
            Notes = notes,
            Total = new KitOrderRow("PhobosMission_SumNone".Translate(who).Resolve(), ""),
        };
        if (flight.SortieFuel(from, place.Tile, hours) is not { } sum || flight.SortieTiles(from, place.Tile) is not { } tiles) return order;
        order.Rows = new[]
        {
            new KitOrderRow("PhobosMission_SumThere".Translate(WorldPlaces.DistanceText((float)tiles.Out).Named("DISTANCE")).Resolve(), FuelText(sum.There)),
            new KitOrderRow("PhobosMission_SumOver".Translate(HoursText(hours).Named("TIME")).Resolve(), FuelText(sum.Over),
                "PhobosMission_SumOverTip".Translate(Mathf.RoundToInt((float)SortieRule.SecondsPerHour).Named("SECONDS")).Resolve()),
            new KitOrderRow("PhobosMission_SumHome".Translate(WorldPlaces.DistanceText((float)tiles.Home).Named("DISTANCE")).Resolve(), FuelText(sum.Home),
                "PhobosMission_SumHomeTip".Translate(who).Resolve()),
        };
        NamedArgument aboard = Mathf.FloorToInt((float)sum.Aboard).Named("ABOARD");
        order.Total = sum.Enough
            ? new KitOrderRow("PhobosMission_SumLeft".Translate(aboard).Resolve(), FuelText(Math.Floor(sum.Left)))
            : new KitOrderRow("PhobosMission_SumShort".Translate(aboard).Resolve(), FuelText(-sum.Left));
        if (!sum.Enough)
            order.Refused = "PhobosMission_AskShort".Translate(who, HoursText(hours).Named("TIME"), Mathf.CeilToInt((float)-sum.Left).Named("SHORT")).Resolve();
        return order;
    }

    /// <summary>The point of a map already open that it circles once there. The view goes there to pick it and comes back, as for the game's own
    /// landing in another place; closing the picking sends nothing.</summary>
    static void PickPoint(VehiclePawn vehicle, MapParent place, Texture2D cursor, Action<IntVec3> then)
    {
        Map? back = Find.CurrentMap;
        bool world = WorldRendererUtility.WorldSelected && !vehicle.Spawned;
        Current.Game.CurrentMap = place.Map;
        CameraJumper.TryHideWorld();
        Messages.Message("PhobosMission_MsgPickPoint".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput, historical: false);
        Find.Targeter.BeginTargeting(new TargetingParameters { canTargetLocations = true, canTargetPawns = false, canTargetBuildings = false }, target => then(target.Cell),
            caster: null, actionWhenFinished: () =>
            {
                if (back != null && Find.Maps.Contains(back)) Current.Game.CurrentMap = back;
                // One already crossing the world was ordered from there.
                if (world) CameraJumper.TryShowWorld();
            }, mouseAttachment: cursor);
    }

    /// <summary>Everything answered: it sets off, or taxis to a strip first. Asked again whether it may, since the game ran on while a point was
    /// picked.</summary>
    static void Depart(CompPhobosFlight flight, MapParent place, IntVec3 point, Action<TargetData<GlobalTargetInfo>, IArrivalAction> send)
    {
        VehiclePawn vehicle = flight.Vehicle;
        PlanetTile from = TileOf(vehicle);
        // Framework 0.958.3: the way she is sent is chosen from where she is now. The one handed in was picked when the button was pressed, and
        // while a point was picked she may have landed, or left the map: its launcher then held her no longer.
        if (vehicle.Spawned) send = vehicle.CompVehicleLauncher.Launch;
        else if (vehicle.ParentHolder is AerialVehicleInFlight crossing) send = crossing.Launch;
        else from = PlanetTile.Invalid;
        string? refused = !from.Valid ? "PhobosMission_RefuseGone".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve() : vehicle.Spawned ? flight.MissionRefusal() : null;
        if (refused != null) Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
        // The map it is over already: a mission here, with no flight across the world.
        else if (vehicle.Spawned && vehicle.Map == place.Map) flight.FlyMissionHere(point);
        else if (flight.MissionNeedsTaxi) flight.TaxiForMission(point, place);
        else Missions.SetOut(vehicle, place, from, point, send);
    }

    /// <summary>
    /// Notes that the ring and the refusal agree on a place picked: inside the line there is fuel for the time chosen, outside there is not. The ring
    /// is drawn from her place's nearest home, so a place with another home nearer it is not judged.
    /// </summary>
    static void NoteReach(CompPhobosFlight flight, WorldObject? target, PlanetTile from)
    {
        VehiclePawn vehicle = flight.Vehicle;
        if (!Seen.On || target == null || !WorldPlaces.SameLayer(from, target.Tile) || flight.Sortie() is not { } rule) return;
        Map? here = vehicle.Spawned ? vehicle.Map : null;
        if (AircraftHome.PlaceFor(flight, here, from) is not { } home || home != AircraftHome.PlaceFor(flight, here, target.Tile) || !WorldPlaces.SameLayer(from, home.Tile)) return;
        double perRadian = WorldPlaces.TilesOfAngle(1f);
        Vector3 at = Find.WorldGrid.GetTileCenter(from), to = Find.WorldGrid.GetTileCenter(target.Tile), homeAt = Find.WorldGrid.GetTileCenter(home.Tile);
        double away = Vector3.Angle(at, homeAt) * Mathf.Deg2Rad;
        double bearing = away < 1e-4 ? 0 : Vector3.Angle(Vector3.Cross(at, homeAt), Vector3.Cross(at, to)) * Mathf.Deg2Rad;
        double reach = SortieRule.Reach(rule.MostTilesFor(flight.SortieHours) / perRadian, away, bearing) * perRadian, tiles = WorldPlaces.TilesApart(from, target.Tile);
        bool inside = tiles <= reach, enough = flight.SortieFuel(from, target.Tile, flight.SortieHours) is { Enough: true };
        // Within a tile of the line either answer is right: the two measure the same distance a hair apart.
        bool held = inside == enough || Math.Abs(tiles - reach) < 1;
        string variant = enough ? "inside" : "outside";
        if (Seen.WantsResult("aircraft.sortie-reach", held, vehicle, variant))
            Seen.Result("aircraft.sortie-reach", held, vehicle, target.LabelCap, variant, new List<KeyValuePair<string, double>> { new("tiles", tiles), new("reach", reach) });
    }
}
