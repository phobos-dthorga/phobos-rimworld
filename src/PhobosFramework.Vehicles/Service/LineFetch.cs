using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A crew along a line that runs short sends one vehicle home for more (Framework 0.896.0; docs/development/world-lines.md, WL20): by its supply run, with nobody aboard where its route kit works, or
/// with those who ride in it. It hands what it carries to the others first, is loaded by the colonists at home, follows the crew to wherever it is by then and joins it again.
/// </summary>
[StaticConstructorOnStartup]
public static class LineFetch
{
    /// <summary>How long it waits at home to be loaded, in hours; it leaves with what it has then.</summary>
    internal const float HoursAtHome = 24f;

    static LineFetch()
    {
        CrewFetch.Has = static caravan => caravan is VehicleCaravan { VehiclesListForReading: { Count: > 0 } vehicles } && vehicles.Exists(static vehicle => vehicle.GetComp<CompPhobosSupplyRun>() != null);
        CrewFetch.Send = Send;
    }

    /// <summary>The vehicle that is away for this crew now, or null.</summary>
    static CompPhobosSupplyRun? Away(Caravan crew) =>
        Find.WorldObjects.Caravans.OfType<VehicleCaravan>().SelectMany(static convoy => convoy.VehiclesListForReading)
            .Concat(Find.Maps.SelectMany(static map => map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).OfType<VehiclePawn>()))
            .Select(static vehicle => vehicle.GetComp<CompPhobosSupplyRun>()).FirstOrDefault(run => run != null && run.FetchesFor == crew);

    static string? Send(Caravan caravan, IReadOnlyList<ThingDefCountClass> all, IReadOnlyList<ThingDefCountClass> least)
    {
        if (caravan is not VehicleCaravan crew || !CrewFetch.Has!(caravan)) return null;
        if (Away(crew) is { } gone) return "PhobosFetch_Away".Translate(gone.Vehicle.LabelShortCap.Named("VEHICLE")).Resolve();
        if (!RouteControl.On) return NobodyGoes("PhobosRound_RefuseSettingOff".Translate().Resolve());
        if (crew.VehiclesListForReading.Count < 2) return NobodyGoes("PhobosFetch_OnlyVehicle".Translate().Resolve());
        string? why = null;
        // First those with nobody aboard, then those that do nothing here but carry, then the roomiest.
        foreach (VehiclePawn vehicle in crew.VehiclesListForReading.OrderBy(static one => one.AllPawnsAboard.Count > 0).ThenBy(LineMachines.OfUseBesidesCarrying)
            .ThenByDescending(static one => one.GetStatValue(VehicleStatDefOf.CargoCapacity)).ToList())
        {
            if (vehicle.GetComp<CompPhobosSupplyRun>() is not { } run) continue;
            string? refused = Refusal(vehicle, run, crew);
            if (refused == null)
            {
                (Settlement? home, List<ThingDefCountClass> load) = Home(vehicle, crew, all, least, out refused);
                if (home != null) return Go(vehicle, run, crew, home, load);
            }
            why ??= "PhobosLineMachine_Holds".Translate(vehicle.LabelShortCap.Named("VEHICLE"), refused!.Named("REASON")).Resolve();
        }
        return NobodyGoes(why!);
    }

    static string NobodyGoes(string why) => "PhobosFetch_Nobody".Translate(why.Named("REASON")).Resolve();

    static float Room(VehiclePawn vehicle) => vehicle.GetStatValue(VehicleStatDefOf.CargoCapacity) - MassUtility.InventoryMass(vehicle);

    static IEnumerable<Thing> Cargo(VehiclePawn vehicle) => vehicle.inventory.innerContainer.Where(static thing => thing is not Pawn);

    static float Kilograms(Thing thing) => thing.GetStatValue(StatDefOf.Mass) * thing.stackCount;

    /// <summary>Why this vehicle cannot be spared, or null.</summary>
    static string? Refusal(VehiclePawn vehicle, CompPhobosSupplyRun run, VehicleCaravan crew)
    {
        if (run.Stops.Count > 0) return "PhobosFetch_HasRun".Translate().Resolve();
        if (vehicle.GetComp<CompPhobosHitch>()?.Trailer != null || Hitches.Towing(vehicle) != null) return "PhobosFetch_Hitched".Translate().Resolve();
        List<Pawn> aboard = vehicle.AllPawnsAboard;
        if (aboard.Count > 0)
        {
            if (!RemoteControl.CrewDrives(vehicle)) return "PhobosFetch_CannotDrive".Translate().Resolve();
            if (!CaravanHands.All(crew).Any(pawn => !aboard.Contains(pawn) && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Construction))) return "PhobosFetch_NoBuilderLeft".Translate().Resolve();
        }
        if (run.LeaveRefusal(crew) is { } stays) return stays;
        return Cargo(vehicle).Sum(Kilograms) > crew.VehiclesListForReading.Where(other => other != vehicle).Sum(static other => Mathf.Max(0f, Room(other)))
            ? "PhobosFetch_NoRoomElsewhere".Translate().Resolve() : null;
    }

    /// <summary>The nearest home that has what the next tile lacks and that it can get to, and what it brings from there.</summary>
    static (Settlement?, List<ThingDefCountClass>) Home(VehiclePawn vehicle, VehicleCaravan crew, IReadOnlyList<ThingDefCountClass> all, IReadOnlyList<ThingDefCountClass> least, out string? refused)
    {
        refused = "PhobosFetch_NoStock".Translate().Resolve();
        foreach (Settlement home in Find.WorldObjects.Settlements.Where(static place => place is { HasMap: true, Faction.IsPlayer: true }).OrderBy(place => WorldPlaces.TilesApart(crew.Tile, place.Tile)))
        {
            FetchNeed[] needs = all.Select(want => new FetchNeed(want.count, least.FirstOrDefault(one => one.thingDef == want.thingDef)?.count ?? 0, InStock(home.Map, want.thingDef),
                want.thingDef.GetStatValueAbstract(StatDefOf.Mass))).ToArray();
            if (FetchRule.Load(needs, vehicle.GetStatValue(VehicleStatDefOf.CargoCapacity)) is not { } load) continue;
            if (!WorldVehiclePathGrid.Instance.reachability.CanReach(vehicle.VehicleDef, crew.Tile, home.Tile))
            {
                refused = "PhobosFetch_NoWay".Translate(home.LabelCap.Named("HOME")).Resolve();
                continue;
            }
            if (!FuelLasts(vehicle, crew, home.Tile))
            {
                refused = "PhobosFetch_NoFuel".Translate(home.LabelCap.Named("HOME")).Resolve();
                continue;
            }
            refused = null;
            return (home, all.Select((want, i) => new ThingDefCountClass(want.thingDef, load[i])).Where(static want => want.count > 0).ToList());
        }
        return (null, new List<ThingDefCountClass>());
    }

    /// <summary>What colonists could load there: the supply run's own loading looks for the same.</summary>
    static int InStock(Map map, ThingDef what) =>
        map.listerThings.ThingsOfDef(what).Where(thing => thing.Spawned && !thing.IsForbidden(Faction.OfPlayer) && !thing.Position.Fogged(map)).Sum(static thing => thing.stackCount);

    /// <summary>Whether its tank lasts to that home, at the whole convoy's pace, which is never faster than its own.</summary>
    static bool FuelLasts(VehiclePawn vehicle, VehicleCaravan crew, PlanetTile home)
    {
        if (vehicle.CompFueledTravel is not { } fuel) return true;
        int ticks = VehicleCaravanPathingHelper.EstimatedTicksToArrive(crew, crew.Tile, home);
        return ticks > 0 && fuel.Fuel >= ticks * fuel.ConsumptionRateWorldPerTick * (float)VehicleFuel.WorldMoveFactor(vehicle.GetComp<CompPhobosVehicleSystems>());
    }

    static string Go(VehiclePawn vehicle, CompPhobosSupplyRun run, VehicleCaravan crew, Settlement home, List<ThingDefCountClass> load)
    {
        HandOver(vehicle, crew);
        VehicleCaravan convoy = CaravanHelper.MakeVehicleCaravan(new Pawn[] { vehicle }, Faction.OfPlayer, crew.Tile, addToWorldPawnsIfNotAlready: true);
        convoy.RecacheVehicles();
        crew.RecacheVehicles();
        run.FetchFor(crew, convoy, home, load);
        string goods = load.Select(static one => one.count + " " + one.thingDef.label).ToCommaList(useAnd: true);
        Messages.Message("PhobosFetch_Sent".Translate(crew.LabelCap.Named("CARAVAN"), vehicle.LabelShort.Named("VEHICLE"), home.LabelCap.Named("HOME"), goods.Named("GOODS")), convoy, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("vehicles.line-fetch", vehicle, "sent")) Seen.Note("vehicles.line-fetch", vehicle, home.LabelCap + ", " + goods, "sent");
        return "PhobosFetch_Away".Translate(vehicle.LabelShortCap.Named("VEHICLE")).Resolve();
    }

    /// <summary>What it carries stays with the crew, in the other vehicles, as much in each as it has room for.</summary>
    static void HandOver(VehiclePawn vehicle, VehicleCaravan crew)
    {
        List<VehiclePawn> others = crew.VehiclesListForReading.Where(other => other != vehicle).OrderByDescending(Room).ToList();
        foreach (Thing thing in Cargo(vehicle).ToList())
        {
            float each = thing.GetStatValue(StatDefOf.Mass);
            foreach (VehiclePawn other in others)
            {
                int fits = each <= 0f ? thing.stackCount : Mathf.Min(thing.stackCount, Mathf.FloorToInt(Room(other) / each));
                if (fits <= 0) continue;
                bool whole = fits >= thing.stackCount;
                vehicle.inventory.innerContainer.TryTransferToContainer(thing, other.inventory.innerContainer, fits);
                if (whole) break;
            }
            // Odd single pieces that fit nowhere go to the roomiest: together they do fit, as was seen to before.
            if (vehicle.inventory.innerContainer.Contains(thing)) vehicle.inventory.innerContainer.TryTransferToContainer(thing, others[0].inventory.innerContainer, thing.stackCount);
        }
    }
}
