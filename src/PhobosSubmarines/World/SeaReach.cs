using System.Collections.Generic;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
using Phobos.Framework.WorldMap;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// Whether a boat could bring a side's towns within reach of her longest missile from somewhere she can dive (Submarines 0.38.0; WM10 in
/// docs/development/strategic-submarine-world.md): from any sea deep enough for her, not from where she is, since a side that knows of her cannot tell where
/// she will go. So it is a fact of the world, the boat's design and where the side's towns lie.
/// <para>Cost: once for each world, a walk along its tiles to keep an even few thousand of those deep enough (about 10 tiles apart on the largest worlds, the
/// error of the answer); then once for each side, and again when its number of towns changes, its towns against those, stopping at the first in reach.</para>
/// </summary>
public static class SeaReach
{
    /// <summary>The most places at sea kept (authored).</summary>
    const int MostPlaces = 6000;

    // Caches of one world, never saved: worked out again on first use after a load.
    static World? world;
    static readonly Dictionary<int, List<PlanetTile>> deepEnough = new();
    static readonly Dictionary<(int Faction, int Tiles, int Floor), (int Towns, bool Reached)> answers = new();
    /// <summary>The longest reach of any missile a design's tubes take, in km. A cache by design: Defs do not change once the game is up.</summary>
    static readonly Dictionary<ThingDef, float> longest = new();

    /// <summary>Whether any town of a side's is within reach of this boat's longest missile, from some sea she can dive in.</summary>
    public static bool Reaches(Pawn boat, Faction other)
    {
        int tiles = (int)(LongestKm(boat) / WorldScaleRule.KilometresPerTile);
        if (tiles <= 0) return false;
        if (world != Find.World)
        {
            world = Find.World;
            deepEnough.Clear();
            answers.Clear();
        }
        int floor = LeastFloor(boat), towns = 0;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.Faction == other) towns++;
        var key = (other.loadID, tiles, floor);
        if (answers.TryGetValue(key, out var kept) && kept.Towns == towns) return kept.Reached;
        bool reached = Within(other, tiles, Places(floor));
        answers[key] = (towns, reached);
        return reached;
    }

    static bool Within(Faction other, int tiles, List<PlanetTile> places)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction != other) continue;
            foreach (PlanetTile place in places)
                if (WorldPlaces.TilesApart(town.Tile, place) <= tiles) return true;
        }
        return false;
    }

    /// <summary>The least floor she can be under water over, in metres: her first rung under and the water she keeps below her.</summary>
    static int LeastFloor(Pawn boat)
    {
        if (boat is not VehiclePawn vehicle || Submersibles.CompOf(vehicle)?.Ladder is not { } ladder) return 0;
        foreach (PhobosDepthRung rung in ladder.rungs)
            if (rung.hidden) return (int)(rung.depthMetres + ladder.keelClearanceMetres);
        return 0;
    }

    static float LongestKm(Pawn boat)
    {
        if (longest.TryGetValue(boat.def, out float known)) return known;
        float most = 0f;
        if (LaunchPoints.HullOf(boat) is { } hull)
            foreach (IPhobosLaunchPoint tube in hull.LaunchPoints)
                foreach (ThingDef item in PhobosLaunchLoadExtension.AllOfKind(LaunchLoadKind.Strike))
                    if (PhobosLaunchLoadExtension.Of(item) is { } load && load.warhead != WarheadKind.Decoy && load.reachKm > most && tube.CanTake(item)) most = load.reachKm;
        return longest[boat.def] = most;
    }

    /// <summary>An even few thousand of the world's sea tiles with a floor at least this deep.</summary>
    static List<PlanetTile> Places(int floor)
    {
        if (deepEnough.TryGetValue(floor, out List<PlanetTile>? places)) return places;
        deepEnough[floor] = places = new List<PlanetTile>();
        PlanetLayer surface = Find.WorldGrid.Surface;
        int count = surface.TilesCount, step = System.Math.Max(1, count / MostPlaces);
        for (int id = 0; id < count; id += step)
        {
            var tile = new PlanetTile(id, surface);
            if (Find.WorldGrid[tile].WaterCovered && SeaFloor.AtTile(tile) >= floor) places.Add(tile);
        }
        return places;
    }
}
