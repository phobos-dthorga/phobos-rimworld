using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>What a place that only makes power lives on.</summary>
public enum PowerStationKind
{
    Dam,
    Wind,
    Heat,
    Sun,
}

/// <summary>A river, by defName, and what it is worth to a dam.</summary>
public class PowerRiver
{
    [NoTranslate] public string river = "";
    public float share = 1f;
}

/// <summary>
/// A feature of a tile (a <see cref="TileMutatorDef"/>, by defName, so that one no mod has is nothing) that is good ground for such a place. It stands in for the shape of the land and adds to what is made.
/// </summary>
public class PowerGround
{
    [NoTranslate] public string feature = "";
    public float share = 1f;
}

/// <summary>What a kind of place on the world map is as a place that only makes power (Framework 0.457.0; docs/development/remote-power.md, RP11). All authored.</summary>
public class PhobosPowerStationExtension : DefModExtension
{
    public PowerStationKind kind;
    public ResearchProjectDef? research;
    public List<SiteStage> stages = new();
    /// <summary>How many stages enemies cannot carry off or knock down.</summary>
    public int stagesThatStay = 1;
    /// <summary>What it makes at its best, in watts.</summary>
    public float fullWatts = 10000f;
    public List<PowerRiver> rivers = new();
    public List<PowerGround> better = new();
    /// <summary>For heat from below: one tile in so many has it, where no feature says so.</summary>
    public int oneTileIn = 100;
    public int serviceComponents = 2;
    /// <summary>How long it makes all it can with nobody seeing to it, how long until it makes the least, and how much that is.</summary>
    public float graceDays = 30f;
    public float daysToLeast = 150f;
    public float leastSound = 0.4f;
    /// <summary>Its place in the menu, the lowest first.</summary>
    public int order;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (string error in SiteStage.Errors(stages)) yield return error;
        if (fullWatts <= 0f) yield return "a power place needs fullWatts above 0";
        if (stages.Count > 0 && stages[stages.Count - 1].makes < 1f) yield return "a power place's last stage must make 1, which is all it can";
        if (kind == PowerStationKind.Dam && rivers.Count == 0) yield return "a dam needs rivers";
        if (daysToLeast <= graceDays) yield return "daysToLeast must be above graceDays";
    }

    /// <summary>What the tile's best feature is worth, and what it is called; 1 and null with none.</summary>
    public (float Share, string? Label) BetterAt(Tile tile)
    {
        (float Share, string? Label) best = (1f, null);
        foreach (TileMutatorDef feature in tile.Mutators)
            if (better.FirstOrDefault(one => one.feature == feature.defName) is { } good && (best.Label == null || good.share > best.Share)) best = (good.share, feature.label);
        return best;
    }
}
