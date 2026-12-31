using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Environment;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

// Aircraft stands (Framework 0.891.0; docs/development/aircraft-orders.md, AO5; the owner's card of 9 Dec 2026): a painted place with a facing, kept
// for one aircraft. One that can hover sets down on it; one that cannot lands on a strip and taxis over.

/// <summary>Makes a building an aircraft's stand: paint on the ground whose outline follows the aircraft it is kept for.</summary>
public sealed class CompProperties_PhobosAircraftStand : CompProperties
{
    /// <summary>The painted line's picture, a cell long, and how wide it is drawn, cells.</summary>
    [NoTranslate] public string linePath = "Phobos/VehicleSystems/Stations/AircraftStandLine";
    public float lineWidth = 0.25f;

    public CompProperties_PhobosAircraftStand() => compClass = typeof(CompPhobosAircraftStand);
}

/// <summary>An aircraft's stand. Buttons read this and call <see cref="AircraftStands"/>. It costs nothing while it lies there: its outline is part
/// of the map's own drawing, made again only when its aircraft or its paint changes.</summary>
public sealed class CompPhobosAircraftStand : CompPhobosAssignedPlace
{
    protected override string SavedKey => "PhobosAircraftStandVehicle";

    public CompProperties_PhobosAircraftStand Props => (CompProperties_PhobosAircraftStand)props;

    /// <summary>The cell its aircraft stands on, and the way it faces.</summary>
    public IntVec3 Cell => parent.Position;
    public Rot4 Facing => parent.Rotation;

    /// <summary>The ground it keeps: its aircraft's footprint, or its own cell while it is kept for nobody.</summary>
    public CellRect Footprint => Assigned?.VehicleRect(Cell, Facing) ?? CellRect.SingleCell(Cell);

    /// <summary>Whether an aircraft stands on it squarely now.</summary>
    public bool Holds(VehiclePawn vehicle) =>
        vehicle.Spawned && vehicle.Map == parent.Map && vehicle.Position == Cell && vehicle.Rotation == Facing;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<CompPhobosAircraftStand>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosAircraftStand>.Remove(map, this);
    }

    protected override void AssignmentChanged()
    {
        if (parent.Spawned) parent.Map.mapDrawer.MapMeshDirty(parent.Position, MapMeshFlagDefOf.Things);
    }

    /// <summary>Its outline, a cell of painted line at a time, printed into the map's mesh with the building.</summary>
    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        if (Assigned == null) return;
        CellRect rect = Footprint;
        Material paint = MaterialPool.MatFrom(Props.linePath, ShaderDatabase.Transparent, parent.DrawColor);
        var piece = new Vector2(1f, Props.lineWidth);
        float y = parent.DrawPos.y, inset = Props.lineWidth / 2f;
        for (int x = rect.minX; x <= rect.maxX; x++)
        {
            Printer_Plane.PrintPlane(layer, new Vector3(x + 0.5f, y, rect.minZ + inset), piece, paint);
            Printer_Plane.PrintPlane(layer, new Vector3(x + 0.5f, y, rect.maxZ + 1f - inset), piece, paint);
        }
        for (int z = rect.minZ; z <= rect.maxZ; z++)
        {
            Printer_Plane.PrintPlane(layer, new Vector3(rect.minX + inset, y, z + 0.5f), piece, paint, 90f);
            Printer_Plane.PrintPlane(layer, new Vector3(rect.maxX + 1f - inset, y, z + 0.5f), piece, paint, 90f);
        }
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (Assigned != null) GenDraw.DrawFieldEdges(Footprint.ClipInsideMap(parent.Map).Cells.ToList());
    }

    public override string CompInspectStringExtra()
    {
        string line = Assigned is { } aircraft
            ? "PhobosAircraftOrders_StandOf".Translate(aircraft.LabelShort.Named("VEHICLE")).Resolve()
            : "PhobosAircraftOrders_StandEmpty".Translate().Resolve();
        // Framework 0.1021.0 (HM419).
        return parent.Spawned && TallNear.Beside(parent.Map, Footprint) is { } tall ? line + "\n" + TallNear.BesideWords(tall) : line;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction == Faction.OfPlayer) yield return AircraftOrderGizmos.StandAssign(this);
    }
}

/// <summary>The service the stands' buttons and the aircraft go through.</summary>
public static class AircraftStands
{
    /// <summary>The player's stands on a map.</summary>
    public static IEnumerable<CompPhobosAircraftStand> On(Map map) => AssignedPlaces<CompPhobosAircraftStand>.On(map, Faction.OfPlayer);

    /// <summary>This aircraft's stand on a map, one of its own faction's; null when it has none there. A captured aircraft has none until the player gives it one.</summary>
    public static CompPhobosAircraftStand? Of(VehiclePawn vehicle, Map? map) =>
        vehicle.Faction is { } faction ? AssignedPlaces<CompPhobosAircraftStand>.Of(vehicle, map, faction) : null;

    /// <summary>The player's aircraft on a stand's map that fly on our flight, for choosing one.</summary>
    public static IEnumerable<VehiclePawn> Candidates(Map map) =>
        map.mapPawns.AllPawnsSpawned.OfType<VehiclePawn>().Where(v => v.Faction == Faction.OfPlayer && CompPhobosFlight.FliesOnOurs(v));

    /// <summary>Something tall was built: where a stand of the player's is beside it, says what that costs (Framework 0.1021.0, HM419). Building it is always
    /// allowed.</summary>
    public static void TallBuilt(IPhobosTall tall)
    {
        if (Current.ProgramState != ProgramState.Playing || tall.TallThing is not { Spawned: true, Faction: { IsPlayer: true } } thing) return;
        foreach (CompPhobosAircraftStand stand in On(thing.Map))
        {
            if (TallNear.Beside(thing.Map, stand.Footprint) != thing) continue;
            Messages.Message(TallNear.BesideWords(thing), new LookTargets(thing, stand.parent), MessageTypeDefOf.CautionInput, historical: false);
            return;
        }
    }

    /// <summary>Keeps a stand for an aircraft, or for nobody, and says so; and says why it could not stand there now, if it could not.</summary>
    public static void Assign(CompPhobosAircraftStand stand, VehiclePawn? aircraft)
    {
        AssignedPlaces<CompPhobosAircraftStand>.Assign(stand, aircraft);
        if (aircraft == null)
        {
            Messages.Message("PhobosAircraftOrders_MsgStandCleared".Translate().Resolve(), stand.parent, MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        string? why = aircraft.Map == stand.parent.Map ? FlightRules.StandRefusal(aircraft, stand.Cell, stand.Facing) : null;
        NamedArgument who = aircraft.LabelShort.Named("VEHICLE");
        Messages.Message(why == null
                ? "PhobosAircraftOrders_MsgStandAssigned".Translate(who).Resolve()
                : "PhobosAircraftOrders_MsgStandAssignedBlocked".Translate(who, why.Named("WHY")).Resolve(),
            stand.parent, why == null ? MessageTypeDefOf.SilentInput : MessageTypeDefOf.CautionInput, historical: false);
        if (Seen.Wants("aircraft.stand-assigned", aircraft)) Seen.Note("aircraft.stand-assigned", aircraft, stand.parent.LabelShort);
    }
}

/// <summary>A place to come home to on a map: the cell, the way to face, and whether it is the aircraft's own stand.</summary>
public readonly record struct HomeSpot(IntVec3 Cell, Rot4 Rot, bool OnStand);

/// <summary>Where an aircraft comes home to (Framework 0.891.0; docs/development/aircraft-orders.md, AO1, AO3 and AO5), asked by every way home.</summary>
public static class AircraftHome
{
    /// <summary>
    /// Its spot on a map: its stand there; else the cell given, if any; else where it last took off from there; else null.
    /// </summary>
    public static HomeSpot? SpotOn(VehiclePawn vehicle, Map map, IntVec3 cell, Rot4 rot)
    {
        if (AircraftStands.Of(vehicle, map) is { } stand) return new HomeSpot(stand.Cell, stand.Facing, true);
        if (cell.IsValid) return new HomeSpot(cell, rot, false);
        return vehicle.GetComp<CompPhobosFlight>()?.LeftFrom(map) is { } left ? new HomeSpot(left.Cell, left.Rot, false) : null;
    }

    /// <summary>Why it cannot turn for home from its flight across the world, or null.</summary>
    public static string? WorldRefusal(AerialVehicleInFlight flight, CompPhobosFlight comp)
    {
        VehiclePawn v = comp.Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (flight.flightPath?.ArrivalAction is ArrivalAction_PhobosComeHome and not ArrivalAction_PhobosSurveyHome) return "PhobosAircraftOrders_RefuseHomeAlready".Translate(who).Resolve();
        PlanetTile here = FlightPlace.TileUnder(flight);
        if (!here.Valid || PlaceFor(comp, null, here) is not { HasMap: true } home || !WorldPlaces.SameLayer(here, home.Tile))
            return "PhobosAircraftOrders_RefuseNoHome".Translate(who).Resolve();
        return ReturnFlight.EnoughFuel(v, here, home.Tile) ? null : "PhobosAircraftOrders_RefuseHomeFuel".Translate(who, home.LabelCap.Named("PLACE")).Resolve();
    }

    /// <summary>Turns it for home from its flight across the world.</summary>
    public static void FromWorld(AerialVehicleInFlight flight, CompPhobosFlight comp)
    {
        VehiclePawn v = comp.Vehicle;
        if (WorldRefusal(flight, comp) is { } refused)
        {
            Messages.Message(refused, flight, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        MapParent home = PlaceFor(comp, null, FlightPlace.TileUnder(flight))!;
        flight.OrderFlyToTiles(new List<FlightNode> { new(new GlobalTargetInfo(home.Tile)) }, ReturnFlight.Landing(v, home, IntVec3.Invalid, Rot4.North));
        Messages.Message("PhobosAircraftOrders_MsgHome".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), flight, MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("aircraft.come-home", v, "called")) Seen.Note("aircraft.come-home", v, home.LabelCap, "called");
    }

    /// <summary>
    /// The place it comes home to from the map it is over: this map if it has a stand here; else a home of the player's where it has one; else the
    /// place it last took off from; else the nearest home. Null when there is none.
    /// </summary>
    public static MapParent? PlaceFor(CompPhobosFlight flight) => PlaceFor(flight, flight.Vehicle.Map, flight.Vehicle.Map.Tile);

    /// <summary>The same from anywhere: over this map, or none while it crosses the world; the nearest home is the nearest to this tile.</summary>
    public static MapParent? PlaceFor(CompPhobosFlight flight, Map? here, PlanetTile near)
    {
        VehiclePawn v = flight.Vehicle;
        if (AircraftStands.Of(v, here) != null) return here!.Parent;
        foreach (Map map in Find.Maps)
        {
            if (map.IsPlayerHome && map.Parent != null && AircraftStands.Of(v, map) != null) return map.Parent;
        }
        // Still standing at a home of the player's, that is where it will have left from.
        if (!flight.Airborne && here is { IsPlayerHome: true }) return here.Parent;
        return flight.LeftPlace ?? HoldStation.NearestHome(near);
    }
}

/// <summary>
/// Coming home from another place (Framework 0.891.0): Vehicle Framework's landing on a cell, which our own flight flies as a way home (to its
/// stand or that spot, or as near as it can land) and any other aircraft lands as before.
/// </summary>
public class ArrivalAction_PhobosComeHome : ArrivalAction_LandToCell
{
    public ArrivalAction_PhobosComeHome()
    {
    }

    public ArrivalAction_PhobosComeHome(VehiclePawn vehicle, MapParent home, IntVec3 cell, Rot4 rot) : base(vehicle, home, cell, rot)
    {
    }

    /// <summary>The place it comes home to.</summary>
    public MapParent? Home => FlightArrival.PlaceOf(this);
}

/// <summary>Outlines, while a stand is being placed, the ground the largest aircraft on the map with no stand would take there.</summary>
public sealed class PlaceWorker_PhobosAircraftStand : PlaceWorker
{
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        Map map = Find.CurrentMap;
        if (map == null) return;
        VehiclePawn? aircraft = AircraftStands.Candidates(map).Where(v => AircraftStands.Of(v, map) == null)
            .OrderByDescending(v => v.VehicleDef.Size.x * v.VehicleDef.Size.z).FirstOrDefault();
        CellRect ground = aircraft?.VehicleRect(center, rot) ?? CellRect.SingleCell(center);
        if (aircraft != null) GenDraw.DrawFieldEdges(ground.ClipInsideMap(map).Cells.ToList());
        // Framework 0.1021.0 (HM419): and anything tall beside it, outlined, with the words at the pointer.
        beside = TallNear.Beside(map, ground);
        if (beside != null) GenDraw.DrawFieldEdges(beside.OccupiedRect().ClipInsideMap(map).Cells.ToList(), ColorLibrary.Orange);
    }

    // What the ghost was last drawn beside.
    Thing? beside;

    public override void DrawMouseAttachments(BuildableDef def)
    {
        if (beside is { Spawned: true } tall && tall.Map == Find.CurrentMap) Widgets.MouseAttachedLabel(TallNear.BesideWords(tall));
    }
}
