using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Sea;

/// <summary>One rung of a <see cref="PhobosDepthLadderDef"/>: a depth a vessel can hold, and what it can do there.</summary>
public class PhobosDepthRung
{
    /// <summary>A key that never changes once a save can hold it; the rung is saved by its place on the ladder.</summary>
    public string key = "";
    /// <summary>What players read: "periscope depth".</summary>
    [MustTranslate] public string label = "";
    /// <summary>Metres below the surface; the first rung of every ladder is 0, the surface.</summary>
    public float depthMetres;
    /// <summary>Whether a vessel here is out of sight and out of reach of what cannot reach under water.</summary>
    public bool hidden = true;
    /// <summary>Whether masts can be raised here: to send, take a fix, snorkel, and be seen by radar.</summary>
    public bool masts;
    /// <summary>Whether tubes can launch here.</summary>
    public bool launch;

    public LadderRung Rule => new(depthMetres, hidden, masts, launch);
}

/// <summary>
/// Depth as a ladder, in data (Framework 0.729.0; SF1 to SF3 of docs/development/submarine-finding-and-depth.md). Any vessel with depth names
/// one: its rungs, shallowest first, and how much water it keeps under its keel. A deeper-diving hull is one more rung, with no new code.
/// A vessel that names none has two rungs, the surface and under, as every hull had before. The arithmetic is the game-free
/// <see cref="DepthLadderRule"/>.
/// </summary>
public class PhobosDepthLadderDef : Def
{
    /// <summary>The rungs, shallowest first; the first must be the surface, at 0 metres.</summary>
    public List<PhobosDepthRung> rungs = new();
    /// <summary>The water a vessel keeps between its keel and the floor, in metres (authored: 20).</summary>
    public float keelClearanceMetres = 20f;
    /// <summary>The rung a plain order to dive goes to, by key; none: the deepest rung the sea and the hull allow.</summary>
    public string? diveToRung;
    /// <summary>How many rungs, from the surface down, a vessel that may use chest-deep water can hold there: the floor of such water is never
    /// read, as the game holds no depth for it (authored: 2, the surface and the first rung under).</summary>
    public int chestDeepRungs = 2;

    public int Count => rungs.Count;

    public IReadOnlyList<LadderRung> Rules => rungs.Select(static r => r.Rule).ToList();

    /// <summary>The rung a plain dive goes to: its key's place, or the last rung.</summary>
    public int DiveToIndex
    {
        get
        {
            int at = diveToRung == null ? -1 : rungs.FindIndex(r => r.key == diveToRung);
            return at > 0 ? at : rungs.Count - 1;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (rungs.Count < 2) yield return "a depth ladder needs at least two rungs, the surface and one under";
        else if (rungs[0].depthMetres != 0f) yield return "the first rung of a depth ladder is the surface, at 0 metres";
        for (int i = 1; i < rungs.Count; i++)
        {
            if (rungs[i].depthMetres <= rungs[i - 1].depthMetres) yield return $"rung {rungs[i].key} is not deeper than the rung above it";
        }
        if (rungs.Select(static r => r.key).Distinct().Count() != rungs.Count) yield return "two rungs share a key";
        if (diveToRung != null && rungs.All(r => r.key != diveToRung)) yield return $"diveToRung {diveToRung} names no rung";
    }
}

/// <summary>
/// How deep the sea is, from what the game holds (Framework 0.729.0; SF3). A sea tile saves its elevation, and the world map's Terrain tab shows it to
/// players, so the floor is honest data at no cost. The game's sea is never deeper than 500 metres.
/// </summary>
public static class SeaFloor
{
    /// <summary>The floor of deep water on a tile that is not sea itself, with no sea beside it either: a lake (authored: 30 m).</summary>
    public const float InlandDeepMetres = 30f;

    /// <summary>The floor under a world tile: a sea tile's depth, or for a tile of land, the shallowest sea beside it (a coast), or an inland
    /// lake's figure.</summary>
    public static double AtTile(PlanetTile tile)
    {
        if (!tile.Valid) return InlandDeepMetres;
        Tile here = Find.WorldGrid[tile];
        if (here is SurfaceTile { WaterCovered: true }) return DepthLadderRule.FloorFromElevation(here.elevation);
        double shallowest = double.PositiveInfinity;
        var near = new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(tile, near);
        foreach (PlanetTile n in near)
        {
            if (Find.WorldGrid[n] is SurfaceTile { WaterCovered: true } sea) shallowest = System.Math.Min(shallowest, DepthLadderRule.FloorFromElevation(sea.elevation));
        }
        return double.IsPositiveInfinity(shallowest) ? InlandDeepMetres : shallowest;
    }
}
