using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>Where a dispatch is to come down, found at one moment: a map, and the cell to come near; or a convoy on the road, where there is no map (Framework 0.452.0).</summary>
public readonly record struct DispatchPlace
{
    readonly Map? map;

    public DispatchPlace(Map map, IntVec3 near)
    {
        this.map = map;
        Near = near;
        Road = null;
    }

    public DispatchPlace(Caravan road)
    {
        map = null;
        Near = IntVec3.Invalid;
        Road = road;
    }

    /// <summary>The map. A courier that goes to the ground or to space is only ever given a place that has one.</summary>
    public Map Map => map ?? throw new InvalidOperationException("A dispatch to a convoy on the road has no map.");

    public IntVec3 Near { get; }

    /// <summary>The convoy on the road, or null on a map.</summary>
    public Caravan? Road { get; }

    /// <summary>Whether the place is in space (Odyssey's orbit), where a hole in a roof lets the air out.</summary>
    public bool Space => map != null && IsSpace(map);

    public PlanetTile Tile => Road?.Tile ?? Map.Tile;

    /// <summary>What a letter about it points to.</summary>
    public LookTargets Look => Road != null ? new LookTargets(Road) : new LookTargets(new TargetInfo(Near, Map));

    public static bool IsSpace(Map map) => map.Tile.Valid && !WorldPlaces.OnSurface(map.Tile);
}

/// <summary>
/// What a dispatch is for (Framework 0.448.0): saved with its order, and looked for when they get there, so something that moved meanwhile is still found. A new sort of target
/// is one class.
/// </summary>
public abstract class DispatchTarget : IExposable
{
    /// <summary>Where it is now, or null while it cannot be reached (in flight, its map not open).</summary>
    public abstract DispatchPlace? Find();

    /// <summary>Whether it will never be found again.</summary>
    public virtual bool Gone => false;

    /// <summary>The thing it is for, where it is for one.</summary>
    public virtual Thing? Subject => null;

    /// <summary>Its name, where it has one to say.</summary>
    public virtual string? Label => null;

    /// <summary>Where it is on the world map now; Invalid when that is not known.</summary>
    public virtual PlanetTile Tile => Find()?.Tile ?? PlanetTile.Invalid;

    /// <summary>What to tell the player of where it will come down, beginning with a space; empty for nothing.</summary>
    public virtual string Hint() => "";

    public abstract void ExposeData();
}

/// <summary>
/// The colony that asked: its usual spot for goods from the air. One that asked from aboard a gravship is followed wherever the ship goes; one on the ground stays where it is, and the
/// ship that stood there is looked for only when the place itself is gone.
/// </summary>
public sealed class DispatchTarget_Colony : DispatchTarget
{
    int mapId = -1;
    Thing? ship;
    bool aboard;

    public DispatchTarget_Colony() { }

    /// <param name="map">The colony's map; from a cave or a vault, the map above it.</param>
    /// <param name="asker">Who asks, or null: standing on a ship's deck, they ask for the ship.</param>
    public DispatchTarget_Colony(Map map, Pawn? asker)
    {
        Map home = map.PocketMapParent?.sourceMap ?? map;
        mapId = home.uniqueID;
        if (!ModsConfig.OdysseyActive) return;
        foreach (Building_GravEngine engine in home.listerBuildings.AllBuildingsColonistOfClass<Building_GravEngine>())
        {
            ship ??= engine;
            if (asker is not { Spawned: true } || asker.Map != home || !engine.OnValidSubstructure(asker)) continue;
            ship = engine;
            aboard = true;
            break;
        }
    }

    /// <summary>For a drop asked for before Framework 0.448.0, which knew only its map's number.</summary>
    public static DispatchTarget_Colony ForSavedMap(int mapId) =>
        MapOf(mapId) is { } map ? new DispatchTarget_Colony(map, null) : new DispatchTarget_Colony { mapId = mapId };

    static Map? MapOf(int id) => Verse.Find.Maps.FirstOrDefault(m => m.uniqueID == id);

    Map? ShipMap => ship is { Spawned: true } ? ship.Map : null;

    public override bool Gone => ship is null or { Destroyed: true } && MapOf(mapId) == null;

    public override string Hint() => DispatchAim.Hint();

    public override DispatchPlace? Find()
    {
        Map? map = aboard && ship is { Destroyed: false } ? ShipMap : MapOf(mapId) ?? ShipMap;
        if (map == null) return null;
        if (DispatchAim.On(map) is { } aimed) return new DispatchPlace(map, aimed);
        // In space, the ship's own heart: the game's search for a trading spot expects open ground round a colony, and errors where there is none.
        IntVec3 near = !DispatchPlace.IsSpace(map) ? DropCellFinder.TradeDropSpot(map) : ShipMap == map ? ship!.Position : map.Center;
        return new DispatchPlace(map, near);
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref mapId, "mapId", -1);
        Scribe_References.Look(ref ship, "ship");
        Scribe_Values.Look(ref aboard, "aboard");
    }
}

/// <summary>A thing of somebody's, wherever it is when they get there: a ship, a vehicle (Framework 0.449.0).</summary>
public sealed class DispatchTarget_Thing : DispatchTarget
{
    Thing? thing;

    public DispatchTarget_Thing() { }

    public DispatchTarget_Thing(Thing thing) => this.thing = thing;

    public override Thing? Subject => thing;

    public override bool Gone => thing is null or { Destroyed: true };

    public override string? Label => thing == null ? null : NameOf(thing);

    /// <summary>What the player calls it: a ship by its own name once it has one.</summary>
    public static string NameOf(Thing thing) => thing is Building_GravEngine { nameHidden: false } engine ? engine.RenamableLabel : thing.LabelShortCap;

    public override DispatchPlace? Find()
    {
        if (thing is not { Destroyed: false }) return null;
        if (thing is Pawn pawn && pawn.GetCaravan() is { } road) return new DispatchPlace(road);
        if (thing.SpawnedParentOrMe is not { } there) return null;
        Map map = there.Map;
        IntVec3 near = there.Position;
        // Open ground beside it, not its own roof. In space a courier looks for open deck itself.
        if (!DispatchPlace.IsSpace(map) && DropCellFinder.TryFindDropSpotNear(near, map, out IntVec3 open, allowFogged: false, canRoofPunch: false)) near = open;
        return new DispatchPlace(map, near);
    }

    public override void ExposeData() => Scribe_References.Look(ref thing, "thing");
}

/// <summary>Spots the player has marked for goods from the air (Framework 0.448.0). A mod or part with markers of its own says where they are, and how to use them.</summary>
public static class DispatchAim
{
    static readonly List<(Func<Map, IntVec3?> At, Func<string> Hint)> sources = new();

    /// <param name="at">The marked cell on a map, or null.</param>
    /// <param name="hint">A whole sentence telling a player how to mark a spot, read as they ask.</param>
    public static void Register(Func<Map, IntVec3?> at, Func<string> hint) => sources.Add((at, hint));

    public static IntVec3? On(Map map)
    {
        foreach ((Func<Map, IntVec3?> at, _) in sources)
            if (at(map) is { } cell) return cell;
        return null;
    }

    public static string Hint() => string.Concat(sources.Select(s => " " + s.Hint()));
}
