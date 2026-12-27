using System;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The sortie (Framework 0.922.0, slice ar-s3; docs/development/aircraft-attack-runs.md, AR28 to AR33): what a mission to another place adds to a
/// mission here. How long over the place the player keeps fuel for, the point there it circles, and the one sum both the order and the rings on the
/// world map are judged by.
/// </summary>
public partial class CompPhobosFlight
{
    /// <summary>The hours over a place the player last chose to keep fuel for; its own for each aircraft.</summary>
    int sortieHours = SortieRule.FirstHours;
    /// <summary>The point of the other place it circles once there, while it taxis to a strip first; none for the middle.</summary>
    IntVec3 waitingPoint = IntVec3.Invalid;

    public int SortieHours => sortieHours;

    public void SetSortieHours(int hours) => sortieHours = hours;

    void ExposeSortie()
    {
        Scribe_Values.Look(ref sortieHours, "PhobosFlight_SortieHours", SortieRule.FirstHours);
        Scribe_Values.Look(ref waitingPoint, "PhobosFlight_MissionWaitingPoint", IntVec3.Invalid);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && Array.IndexOf(SortieRule.Hours, sortieHours) < 0) sortieHours = SortieRule.FirstHours;
    }

    /// <summary>What a mission to another place burns, and with what aboard; null for an aircraft that burns no fuel.</summary>
    internal SortieRule? Sortie()
    {
        VehiclePawn v = Vehicle;
        if (v.CompFueledTravel is not { } fuel || v.CompVehicleLauncher is not { } launcher) return null;
        return new SortieRule(MissionFuel, MapCells, fuel.Fuel, tiles => launcher.FuelNeededToLaunchAtDist((float)tiles));
    }

    /// <summary>A mission from one tile over another and home, in tiles; null when there is no home to come back to, so there is no way home to keep
    /// fuel for.</summary>
    internal (double Out, double Home)? SortieTiles(PlanetTile from, PlanetTile target)
    {
        if (AircraftHome.PlaceFor(this, Vehicle.Spawned ? Vehicle.Map : null, target) is not { } home) return null;
        return (WorldPlaces.TilesApart(from, target), WorldPlaces.SameLayer(target, home.Tile) ? WorldPlaces.TilesApart(target, home.Tile) : 0);
    }

    /// <summary>The mission's fuel in its parts, with so many hours over the place; null for one that burns none, or with no home to come back to.</summary>
    internal SortieSum? SortieFuel(PlanetTile from, PlanetTile target, int hours) =>
        Sortie() is { } rule && SortieTiles(from, target) is { } tiles ? rule.Sum(tiles.Out, tiles.Home, hours) : null;

    /// <summary>Whether what is left of the pass it is flying may be flown out though it is time to go home (AR32).</summary>
    bool MayFinishPass()
    {
        if (run is not { waiting: false, kind: { } kind } r || r.fired + r.held >= r.rounds || RunFuel(kind) is not { } fuel) return false;
        RunPlan plan = r.Plan;
        double left = Math.Max(0, r.Path.Length + kind.leadInCells + plan.LastAt - plan.FirstAt - r.along) / Math.Max(0.1, RunSpeed(kind));
        return SortieRule.MayFinishPass(left, fuel.RunPerSecond, ForwardFuelPerSecond());
    }
}
