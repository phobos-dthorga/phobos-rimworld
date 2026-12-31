using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>
/// What lies under a tile for a pit to dig (D'thorga Industry 0.12.0; HM370): the world seed's smooth field over the country the ground sheet describes. The same world always answers the same, so
/// nothing is saved. The sums are <see cref="PitRule"/>'s.
/// <para>Cost: one reading of a tile's rocks and two of the seed's field, kept for the session.</para>
/// </summary>
public static class PitGround
{
    static readonly Dictionary<(WorldObjectDef Kind, PlanetTile Tile), (PitSeam Seam, bool Country)> known = new();
    static World? knownOf;
    static List<WorldObjectDef>? kinds;

    /// <summary>Every kind of pit there is: ours, and any mod's that gives a world object the extension.</summary>
    public static List<WorldObjectDef> Kinds => kinds ??= DefDatabase<WorldObjectDef>.AllDefsListForReading
        .Where(static def => def.worldObjectClass != null && typeof(WorldObject_PhobosPit).IsAssignableFrom(def.worldObjectClass) && def.HasModExtension<PhobosPitExtension>()).ToList();

    static (PitSeam Seam, bool Country) Look(WorldObjectDef kind, PlanetTile tile)
    {
        if (knownOf != Find.World)
        {
            known.Clear();
            knownOf = Find.World;
        }
        if (known.TryGetValue((kind, tile), out (PitSeam, bool) before)) return before;
        return known[(kind, tile)] = LookAt(kind.GetModExtension<PhobosPitExtension>(), tile);
    }

    static (PitSeam, bool) LookAt(PhobosPitExtension pit, PlanetTile tile)
    {
        if (!GameComponent_PhobosGroundSurveys.Surveyable(tile) || GroundSheets.OresOf(tile) is not { } sheet) return default;
        Tile land = Find.WorldGrid[tile];
        Vector3 at = Find.WorldGrid.GetTileCenter(tile);
        PitFigures f = pit.figures;
        int seed = Find.World.info.Seed;
        var ground = new PitTile(land.rainfall, land.elevation, (int)land.hilliness, pit.rocks.Count == 0 || sheet.Rocks.Any(pit.rocks.Contains),
            OreFieldRule.Value(seed, f.field, at.x, at.y, at.z), OreFieldRule.Value(seed, f.field + "/press", at.x, at.y, at.z));
        return (PitRule.Seam(ground, f), PitRule.Country(ground, f) >= f.leastGround);
    }

    /// <summary>Whether a tile's country could hide a seam, by its rain, its height, its hills and its rock alone.</summary>
    internal static bool Could(WorldObjectDef kind, PlanetTile tile) => Look(kind, tile).Country;

    /// <summary>What the seed laid under a tile, whatever was dug of it since, in kilograms.</summary>
    internal static double Whole(WorldObjectDef kind, PlanetTile tile) => Look(kind, tile).Seam.Kilograms;

    /// <summary>What still lies under a tile: the seed's seam, less what was dug by a pit that was given up here.</summary>
    public static PitSeam Seam(WorldObjectDef kind, PlanetTile tile)
    {
        PitSeam seam = Look(kind, tile).Seam;
        return seam.Any && GameComponent_PhobosPits.Current?.Dug(kind, tile) is > 0.0 and double dug ? seam with { Kilograms = Math.Max(0.0, seam.Kilograms - dug) } : seam;
    }

    /// <summary>What is said of a tile's ground: once surveyed what lies there; before that, only that such country may hide it.</summary>
    public static string? Line(PlanetTile tile)
    {
        if (!GameComponent_PhobosGroundSurveys.Surveyable(tile)) return null;
        bool surveyed = GameComponent_PhobosGroundSurveys.Surveyed(tile);
        var said = new List<string>();
        foreach (WorldObjectDef kind in Kinds)
        {
            PitSeam seam = Seam(kind, tile);
            NamedArgument good = kind.GetModExtension<PhobosPitExtension>().good.label.CapitalizeFirst().Named("WHAT");
            if (surveyed && seam.Any) said.Add("PhobosPit_GroundSeam".Translate(good, PitWords.Tonnes(seam.Kilograms).Named("TONNES")).Resolve() + PitWords.Pressing(seam.Presses));
            // Looked at from above (0.21.0): the tile's own line says what was seen, and how much is there; only a survey says whether it is enough for a pit.
            else if (!surveyed && GameComponent_PhobosGroundSurveys.Known(tile) == GroundKnown.Not && Look(kind, tile).Country) said.Add("PhobosPit_GroundMaybe".Translate(good).Resolve());
        }
        return said.Count == 0 ? null : string.Join("\n", said);
    }
}

/// <summary>
/// What was dug at pits the colony has given up, by kind and tile (D'thorga Industry 0.12.0): coal that is gone stays gone, so a pit given up and opened again finds what was left.
/// <b>Every key here is in saves: never rename one.</b>
/// <para>Cost: nothing on a tick. A lookup when a seam is asked about.</para>
/// </summary>
public sealed class GameComponent_PhobosPits : GameComponent
{
    Dictionary<string, double> dug = new();
    // What towns still think less of the colony for the smoke of its pits, in goodwill, by their number (0.14.0).
    Dictionary<int, int> owed = new();

    public GameComponent_PhobosPits(Game game)
    {
    }

    public static GameComponent_PhobosPits? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosPits>();

    static string Key(WorldObjectDef kind, PlanetTile tile) => kind.defName + "/" + tile.tileId;

    public double Dug(WorldObjectDef kind, PlanetTile tile) => dug.TryGetValue(Key(kind, tile), out double gone) ? gone : 0.0;

    internal void GivenUp(WorldObjectDef kind, PlanetTile tile, double kilograms)
    {
        if (kilograms > 0.0) dug[Key(kind, tile)] = Dug(kind, tile) + kilograms;
    }

    internal bool AnyOwed => owed.Count > 0;
    internal int Owed(int town) => owed.TryGetValue(town, out int less) ? less : 0;
    internal void Remember(int town, int less) => owed[town] = Owed(town) + less;
    internal void Settle(int town) => owed.Remove(town);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref dug, "PhobosPits_Dug", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref owed, "PhobosPits_Owed", LookMode.Value, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        dug ??= new Dictionary<string, double>();
        owed ??= new Dictionary<int, int>();
    }
}
