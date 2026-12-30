using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Boats left safely on a shore (working boats, WB17; docs/development/working-boats.md). Vehicle Framework's own Stash leaves a convoy as a place on
/// the world map that is gone, cargo and all, after 15 to 30 days. This leaves her the same way, through Vehicle Framework's own
/// <see cref="StashedVehicle.Create"/>, and then holds its timer, so she stays until her crew comes back, as our depots do. Beside a friendly
/// coastal town, for a small fee (<see cref="ShoreWatchRule"/>), the town also watches her, fills her tanks and mends her the next day.
/// What is saved lives on the place's own comp (<see cref="WorldObjectComp_PhobosAshore"/>).
/// </summary>
public static class BoatsAshore
{
    /// <summary>How long after she is left the town's hands have filled and mended her, in ticks [A]: a working day.</summary>
    public const int ServiceDelayTicks = GenDate.TicksPerDay;

    /// <summary>The boats in a convoy.</summary>
    public static List<VehiclePawn> Boats(VehicleCaravan caravan) => caravan.VehiclesListForReading.Where(Moorings.IsBoat).ToList();

    /// <summary>Whether this tile lies on the water or its edge: open water, a lake, or a coast.</summary>
    public static bool OnTheWater(PlanetTile tile) => Find.WorldGrid[tile].WaterCovered || Find.World.CoastDirectionAt(tile).IsValid;

    /// <summary>A friendly or neutral town on a coast, on this tile or beside it, that would watch a boat; null if none.</summary>
    public static Settlement? TownNear(PlanetTile tile)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction == null || town.Faction == Faction.OfPlayer || town.Faction.HostileTo(Faction.OfPlayer)) continue;
            if (WorldPlaces.TilesApart(town.Tile, tile) > 1.5f || !Find.World.CoastDirectionAt(town.Tile).IsValid) continue;
            return town;
        }
        return null;
    }

    /// <summary>The fuel the town would pour into these boats to fill them, and what it is worth.</summary>
    static (double units, double value) FuelToFill(IEnumerable<VehiclePawn> boats)
    {
        double units = 0, value = 0;
        foreach (VehiclePawn boat in boats)
        {
            if (boat.CompFueledTravel is not { Props.fuelType: { } fuelType } fuel || fuel.Props.electricPowered) continue;
            double need = System.Math.Max(0f, fuel.FuelCapacity - fuel.Fuel);
            units += need;
            value += need * fuelType.BaseMarketValue;
        }
        return (units, value);
    }

    /// <summary>The town's fee for these boats, in silver.</summary>
    public static int Fee(List<VehiclePawn> boats)
    {
        (double units, double value) = FuelToFill(boats);
        // The rule takes a value per unit; an average keeps several kinds of fuel honest.
        return ShoreWatchRule.Fee(boats.Count, units, units > 0 ? value / units : 0);
    }

    static IEnumerable<Thing> Silver(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(static thing => thing.def == ThingDefOf.Silver);

    /// <summary>Why this convoy cannot leave its boats here, or null.</summary>
    public static string? Refusal(VehicleCaravan caravan)
    {
        if (VehicleMotion.Moving(caravan)) return "PhobosAshore_Moving".Translate().Resolve();
        if (caravan.VehiclesListForReading.Any(v => !Moorings.IsBoat(v))) return "PhobosAshore_NotOnlyBoats".Translate().Resolve();
        if (!OnTheWater(caravan.Tile)) return "PhobosAshore_NoWater".Translate().Resolve();
        return null;
    }

    /// <summary>Why the town cannot be paid to watch these boats, or null: the convoy must carry the fee.</summary>
    public static string? WatchRefusal(VehicleCaravan caravan, Settlement town)
    {
        int fee = Fee(Boats(caravan));
        return Stacks.Count(Silver(caravan)) >= fee ? null
            : "PhobosAshore_NoSilver".Translate(town.LabelCap.Named("TOWN"), fee.Named("SILVER")).Resolve();
    }

    /// <summary>Leaves every boat of the convoy here, kept until her crew comes back; with a town, pays it to watch, fill and mend them.</summary>
    public static void Leave(VehicleCaravan caravan, Settlement? town)
    {
        if (Refusal(caravan) != null || town != null && WatchRefusal(caravan, town) != null) return;
        List<VehiclePawn> boats = Boats(caravan);
        string names = string.Join(", ", boats.Select(b => b.LabelShort));
        int fee = town != null ? Fee(boats) : 0;
        if (fee > 0) Stacks.Spend(Silver(caravan), fee);
        StashedVehicle stash = StashedVehicle.Create(caravan, out Caravan crew);
        if (stash == null) return;
        // The heart of it: Vehicle Framework's timer is held, so the place never runs out.
        stash.GetComponent<TimeoutComp>()?.StopTimeout();
        if (stash.GetComponent<WorldObjectComp_PhobosAshore>() is { } ashore) ashore.Begin(town);
        if (crew != null && !crew.Destroyed && crew.PawnsListForReading.Count == 0) crew.Destroy();
        Seen.Note("vehicles.ashore.left", boats[0], names, town != null ? "watched" : "alone");
        // The harbourmaster's ledger (Framework 0.592.0; WB59).
        HarbourLedger.LeftAshore(boats, stash.Tile, town);
        string text = town != null
            ? "PhobosAshore_LeftWatched".Translate(names.Named("BOATS"), town.LabelCap.Named("TOWN"), fee.Named("SILVER")).Resolve()
            : "PhobosAshore_Left".Translate(names.Named("BOATS")).Resolve();
        Messages.Message(text, stash, MessageTypeDefOf.TaskCompletion, false);
    }

    /// <summary>The town's hands fill and mend every boat in the place, once; the town is named in a message.</summary>
    public static void Service(StashedVehicle stash, Settlement town)
    {
        var boats = stash.Vehicles.Where(Moorings.IsBoat).ToList();
        foreach (VehiclePawn boat in boats)
        {
            if (boat.CompFueledTravel is { } fuel && !fuel.Props.electricPowered && fuel.Fuel < fuel.FuelCapacity) fuel.Refuel(fuel.FuelCapacity - fuel.Fuel);
            foreach (VehicleComponent part in boat.statHandler.components)
            {
                if (part.Health < part.MaxHealth) part.HealComponent(part.MaxHealth - part.Health);
            }
        }
        if (boats.Count == 0) return;
        Seen.Note("vehicles.ashore.serviced", boats[0], town.LabelShort);
        Messages.Message("PhobosAshore_Serviced".Translate(town.LabelCap.Named("TOWN"), string.Join(", ", boats.Select(b => b.LabelShort)).Named("BOATS")).Resolve(),
            stash, MessageTypeDefOf.PositiveEvent, false);
    }
}

public class WorldObjectCompProperties_PhobosAshore : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosAshore() => compClass = typeof(WorldObjectComp_PhobosAshore);
}

/// <summary>
/// On every Vehicle Framework stash (WB17): whether her crew left her safely (her timer is then held), and the town paid to watch her. Does nothing on
/// a stash left by Vehicle Framework's own command. Looks once an hour while a town's work is due; saves three fields.
/// </summary>
public class WorldObjectComp_PhobosAshore : WorldObjectComp
{
    bool kept;
    Settlement? town;
    int serviceTick = -1;

    public bool Kept => kept;

    public void Begin(Settlement? watchedBy)
    {
        kept = true;
        town = watchedBy;
        serviceTick = watchedBy != null ? Find.TickManager.TicksGame + BoatsAshore.ServiceDelayTicks : -1;
    }

    public override void CompTick()
    {
        if (serviceTick < 0 || Find.TickManager.TicksGame < serviceTick || Find.TickManager.TicksGame % GenDate.TicksPerHour != 0) return;
        serviceTick = -1;
        // A town gone or turned hostile does no work; the fee was the price of the work, and is lost with it, as with any hired hand.
        if (town is { Destroyed: false } t && t.Faction != null && !t.Faction.HostileTo(Faction.OfPlayer) && parent is StashedVehicle stash) BoatsAshore.Service(stash, t);
    }

    public override string? CompInspectStringExtra()
    {
        if (!kept) return null;
        if (town is { Destroyed: false })
            return (serviceTick >= 0 ? "PhobosAshore_InspectWatchedDue" : "PhobosAshore_InspectWatched").Translate(town.LabelCap.Named("TOWN")).Resolve();
        return "PhobosAshore_InspectKept".Translate().Resolve();
    }

    public override void PostExposeData()
    {
        Scribe_Values.Look(ref kept, "PhobosAshore_Kept");
        Scribe_References.Look(ref town, "PhobosAshore_Town");
        Scribe_Values.Look(ref serviceTick, "PhobosAshore_ServiceTick", -1);
    }
}

/// <summary>The buttons on a convoy of boats (WB17): leave them safely, and leave them with a friendly coastal town's watch. Presentation only.</summary>
public static class AshoreGizmos
{
    public static IEnumerable<Gizmo> For(VehicleCaravan caravan)
    {
        // Hidden on a convoy with no boat: gear the convoy lacks (designs.md, "What is possible stays in view").
        if (caravan.Faction != Faction.OfPlayer || !caravan.VehiclesListForReading.Any(Moorings.IsBoat)) yield break;
        string? refusal = BoatsAshore.Refusal(caravan);
        var leave = new Command_Action
        {
            defaultLabel = "PhobosAshore_Gizmo".Translate(),
            defaultDesc = "PhobosAshore_GizmoDesc".Translate(),
            // Vehicle Framework's own picture for leaving vehicles on a tile (its Stash command; a required mod's icon, confirmed to exist).
            icon = VehicleTex.StashVehicle,
            action = () => BoatsAshore.Leave(caravan, null),
        };
        if (refusal != null) leave.Disable(refusal);
        yield return leave.In(BarFamilyDefOf.PhobosBar_Business, "boat.leave");
        if (BoatsAshore.TownNear(caravan.Tile) is not { } town) yield break;
        int fee = BoatsAshore.Fee(BoatsAshore.Boats(caravan));
        var watched = new Command_Action
        {
            defaultLabel = "PhobosAshore_GizmoWatched".Translate(town.LabelCap.Named("TOWN")),
            defaultDesc = "PhobosAshore_GizmoWatchedDesc".Translate(town.LabelCap.Named("TOWN"), fee.Named("SILVER")),
            icon = VehicleTex.StashVehicle,
            action = () => BoatsAshore.Leave(caravan, town),
        };
        if ((refusal ?? BoatsAshore.WatchRefusal(caravan, town)) is { } why) watched.Disable(why);
        yield return watched.In(BarFamilyDefOf.PhobosBar_Business, "boat.watched");
    }
}
