using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>What was taken out of one world tile's ground (Framework 0.1062.0, PR22 and PR23). Saved, and only for ground somebody mined.</summary>
public sealed class GroundStock : IExposable
{
    public int tile = -1;
    /// <summary>The share left of each ore in its hills, by the thing mined; an ore not named is whole.</summary>
    public Dictionary<string, double> left = new();
    /// <summary>Units of each ore found deep down and not put back.</summary>
    public Dictionary<string, double> taken = new();

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosGroundTile", -1);
        Scribe_Collections.Look(ref left, "PhobosGroundLeft", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref taken, "PhobosGroundTaken", LookMode.Value, LookMode.Value);
        left ??= new();
        taken ??= new();
    }
}

/// <summary>
/// What is left in the ground of every tile the colony mined (Framework 0.1062.0; docs/development/world/prospecting.md, PR22 to PR24; the owner, by card: "Always, no setting"). Nothing ticks:
/// it is written when a map goes, and when something is found deep down. With Realistic Ore Generation, which keeps its own account of mined ground, this stands down.
/// </summary>
public sealed class WorldComponent_PhobosGroundStock : WorldComponent
{
    List<GroundStock> stocks = new();
    // The same by tile, for asking. Not saved: made again from the list.
    Dictionary<int, GroundStock>? byTile;

    static readonly KeptWorldPart<WorldComponent_PhobosGroundStock> kept = new();

    public WorldComponent_PhobosGroundStock(World world) : base(world) { }

    public static WorldComponent_PhobosGroundStock? Current => kept.Get();

    /// <summary>Something was taken from a tile's ground, or a map on it went.</summary>
    public static event Action<PlanetTile>? Changed;

    /// <summary>Whether a tile's ground is ours to keep account of.</summary>
    public static bool Keeps(PlanetTile tile) => tile.Valid && !RealisticOres.Active && Find.WorldGrid?.Surface is { } surface && tile.Layer == surface;

    Dictionary<int, GroundStock> ByTile
    {
        get
        {
            if (byTile != null) return byTile;
            byTile = new Dictionary<int, GroundStock>();
            foreach (GroundStock stock in stocks) byTile.TryAdd(stock.tile, stock);
            return byTile;
        }
    }

    public GroundStock? Of(PlanetTile tile) => ByTile.TryGetValue(tile.tileId, out GroundStock? stock) ? stock : null;

    GroundStock Make(PlanetTile tile)
    {
        if (Of(tile) is { } had) return had;
        var made = new GroundStock { tile = tile.tileId };
        stocks.Add(made);
        ByTile[tile.tileId] = made;
        return made;
    }

    /// <summary>What is left of each ore in a tile's hills: by what still stands where there is a map, else as its last map left it. Null where nothing was mined.</summary>
    public static IReadOnlyDictionary<string, double>? LeftIn(PlanetTile tile)
    {
        if (!Keeps(tile)) return null;
        // No map's own ground is asked for while it is being made: nothing of it is counted yet.
        if (MapOn(tile)?.GetComponent<MapComponent_PhobosGroundStock>() is { Counted: true } ground) return ground.LeftNow();
        return Current?.Of(tile)?.left;
    }

    static Map? MapOn(PlanetTile tile)
    {
        foreach (Map map in Find.Maps)
            if (!map.IsPocketMap && map.Tile == tile) return map;
        return null;
    }

    /// <summary>A map goes: writes down what it leaves of each ore it held.</summary>
    internal void Leave(PlanetTile tile, IReadOnlyDictionary<string, double> now, IReadOnlyDictionary<string, double> back)
    {
        GroundStock? stock = Of(tile);
        foreach ((string ore, double share) in now)
        {
            if (share > 0.999 && stock?.left.ContainsKey(ore) != true) continue;
            (stock ??= Make(tile)).left[ore] = share;
        }
        foreach ((string ore, double units) in back)
            if (stock != null && stock.taken.TryGetValue(ore, out double taken)) stock.taken[ore] = Math.Max(0.0, taken - units);
        if (stock == null) return;
        Changed?.Invoke(tile);
        if (stock.left.Count > 0 && Seen.Wants("framework.ground-mined"))
            Seen.Note("framework.ground-mined", null, tile + ": " + stock.left.MinBy(static one => one.Value).Key, null, new[] { new KeyValuePair<string, double>("left", stock.left.Values.Min()), new KeyValuePair<string, double>("ores", stock.left.Count) });
    }

    internal void Take(PlanetTile tile, string ore, double units)
    {
        GroundStock stock = Make(tile);
        stock.taken[ore] = (stock.taken.TryGetValue(ore, out double had) ? had : 0.0) + units;
        Changed?.Invoke(tile);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref stocks, "PhobosFramework_GroundStocks", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        stocks ??= new();
        stocks.RemoveAll(static stock => stock == null || stock.tile < 0);
        byTile = null;
    }
}

/// <summary>
/// What one map's ground held when it was made, what was found deep under it, and the trace metals its drills have gathered (Framework 0.1062.0, PR22 to PR26).
/// <para>Cost: one walk over the map's cells when it is made or first loaded, one when it goes, and one an hour at most while somebody looks at its tile. Nothing on a tick.</para>
/// </summary>
public sealed class MapComponent_PhobosGroundStock : MapComponent
{
    bool counted;
    /// <summary>Cells of each ore that stood when the map was counted, by the thing mined.</summary>
    Dictionary<string, int> laid = new();
    /// <summary>Units of each ore found deep under this map.</summary>
    Dictionary<string, double> found = new();
    /// <summary>Trace metals gathered and not yet enough to put down.</summary>
    internal Dictionary<string, double> traces = new();

    // What is left now, kept for an hour. Not saved.
    Dictionary<string, double>? leftNow;
    int leftAt;
    // How many times as long a find takes here, and what the ground says of itself: kept until something is taken. Not saved.
    float? slower;
    string? says;

    public MapComponent_PhobosGroundStock(Map map) : base(map) { }

    internal bool Counted => counted;

    bool Ours => !map.IsPocketMap && WorldComponent_PhobosGroundStock.Keeps(map.Tile);

    /// <summary>A new map's rock all stands by now; a map from before this is counted as it is, and starts whole.</summary>
    public override void FinalizeInit()
    {
        base.FinalizeInit();
        DeepStock.Forget();
        if (counted || !Ours) return;
        laid = Standing();
        counted = true;
    }

    /// <summary>Cells of each ore that stand in the rock now.</summary>
    Dictionary<string, int> Standing()
    {
        var cells = new Dictionary<string, int>();
        foreach (Building? building in map.edificeGrid.InnerArray)
            if (building?.def.building is { isResourceRock: true, mineableThing: { } ore }) cells[ore.defName] = cells.TryGetValue(ore.defName, out int had) ? had + 1 : 1;
        return cells;
    }

    internal IReadOnlyDictionary<string, double> LeftNow()
    {
        int now = Find.TickManager.TicksGame;
        if (leftNow != null && now < leftAt + GenDate.TicksPerHour) return leftNow;
        (leftNow, leftAt) = (Count(), now);
        return leftNow;
    }

    Dictionary<string, double> Count()
    {
        GroundStock? before = WorldComponent_PhobosGroundStock.Current?.Of(map.Tile);
        Dictionary<string, int> stands = Standing();
        var left = new Dictionary<string, double>(before?.left ?? new());
        foreach ((string ore, int cells) in laid)
            left[ore] = GroundStoreRule.LeftAfter(before != null && before.left.TryGetValue(ore, out double had) ? had : 1.0, cells, stands.TryGetValue(ore, out int still) ? still : 0);
        return left;
    }

    /// <summary>
    /// The map is going. The game has let go of its things by now but not of its grids, which is all this reads. What was found deep and never drilled is in the ground still, so it goes back.
    /// </summary>
    public override void MapRemoved()
    {
        base.MapRemoved();
        DeepStock.Forget();
        if (!counted || !Ours || WorldComponent_PhobosGroundStock.Current is not { } world) return;
        var back = new Dictionary<string, double>();
        foreach ((string ore, double units) in found)
            if (DefDatabase<ThingDef>.GetNamedSilentFail(ore) is { } def) back[ore] = Math.Min(units, Under(def));
        world.Leave(map.Tile, Count(), back);
    }

    /// <summary>Units of an ore in this map's deep ground that somebody found and nobody has drilled.</summary>
    internal double Under(ThingDef ore)
    {
        double units = 0.0;
        foreach (IntVec3 cell in map.AllCells)
            if (map.deepResourceGrid.ThingDefAt(cell) == ore) units += map.deepResourceGrid.CountAt(cell);
        return units;
    }

    /// <summary>Something was found deep under this map.</summary>
    internal void Found(ThingDef ore, double units)
    {
        if (units <= 0.0 || !Ours) return;
        found[ore.defName] = (found.TryGetValue(ore.defName, out double had) ? had : 0.0) + units;
        (slower, says) = (null, null);
        WorldComponent_PhobosGroundStock.Current?.Take(map.Tile, ore.defName, units);
        if (DeepGround.LayerOf(map.Tile, ore) is { } layer && Seen.Wants("framework.deep-taken", null, ore.defName))
            Seen.Note("framework.deep-taken", null, map.Tile + ": " + DeepGround.Says(map.Tile), ore.defName, new[]
            {
                new KeyValuePair<string, double>("units", units), new KeyValuePair<string, double>("left", layer.Left), new KeyValuePair<string, double>("slower", Slower),
            });
    }

    /// <summary>How many times as long a find takes under this map as in new ground.</summary>
    internal float Slower => slower ??= Ours ? (float)DeepGround.Slower(map.Tile) : 1f;

    /// <summary>What is left of what was found here, in words; empty where nothing was.</summary>
    internal string Says => says ??= Ours ? DeepGround.Says(map.Tile) : "";

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref counted, "PhobosGroundCounted");
        Scribe_Collections.Look(ref laid, "PhobosGroundLaid", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref found, "PhobosGroundFound", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref traces, "PhobosGroundTraces", LookMode.Value, LookMode.Value);
        laid ??= new();
        found ??= new();
        traces ??= new();
    }
}
