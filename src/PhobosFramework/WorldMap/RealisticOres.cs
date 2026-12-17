using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// [SR]Realistic Ore Generation (Continued)'s shares of surface and deep ore for one tile (Framework 0.770.0; docs/development/world-industry.md,
/// "Realistic Ore Generation"), read by name with no reference to its assembly (Apache 2.0; we copy nothing). **Where present its shares win** over the
/// seed's field, so the ground sheet and the map you land on agree.
/// <para>**Dear to ask**: its first answer for a tile walks the world's tile list twice. It is asked for one tile at a time, only when that tile's sheet is
/// first asked, never for all tiles; the sheet keeps the answer for the session, and it keeps its own.</para>
/// </summary>
public static class RealisticOres
{
    public const string PackageId = "Mlie.SRRealisticOreGeneration";
    public const string GeneratorType = "RabiSquare.RealisticOreGeneration.WorldOreDataGenerator";

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Ground");
    static bool looked;
    static PropertyInfo? instance;
    static MethodInfo? tileOreData;

    public static bool Active => OptionalMods.IsActive(PackageId);

    /// <summary>Its surface and deep shares for a tile, ore defName to share; both null without it, or when it cannot answer.</summary>
    public static (IReadOnlyDictionary<string, double>? Surface, IReadOnlyDictionary<string, double>? Deep) At(PlanetTile tile)
    {
        if (!Active || Find.World == null || !Look()) return (null, null);
        try
        {
            object? generator = instance!.GetValue(null);
            object? data = generator == null ? null : tileOreData!.Invoke(generator, new object[] { tile });
            if (data == null) return (null, null);
            return (Shares(data, "surfaceDistribution"), Shares(data, "undergroundDistribution"));
        }
        catch (Exception e)
        {
            Logger.WarnOnce("Realistic Ore Generation's ore for a tile could not be read, so the ground sheet uses the world's own field: " + (e.InnerException ?? e).Message);
            return (null, null);
        }
    }

    static bool Look()
    {
        if (!looked)
        {
            looked = true;
            Type? type = OptionalMods.TypeNamed(GeneratorType);
            // Its Instance is a static of its generic singleton base, so the lookup flattens the hierarchy.
            instance = type?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            tileOreData = type?.GetMethod("GetTileOreData", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(PlanetTile) }, null);
            if (type != null && (instance == null || tileOreData == null))
                Logger.WarnOnce("Realistic Ore Generation is active but its ore for a tile is not where it was, so the ground sheet uses the world's own field.");
        }
        return instance != null && tileOreData != null;
    }

    static IReadOnlyDictionary<string, double>? Shares(object data, string field)
    {
        if (data.GetType().GetField(field, BindingFlags.Public | BindingFlags.Instance)?.GetValue(data) is not Dictionary<string, float> given) return null;
        var shares = new Dictionary<string, double>();
        foreach (KeyValuePair<string, float> pair in given)
        {
            if (pair.Value <= 0) continue;
            string ore = GroundSheets.OreNameOf(pair.Key);
            shares[ore] = shares.TryGetValue(ore, out double known) ? known + pair.Value : pair.Value;
        }
        return shares;
    }
}
