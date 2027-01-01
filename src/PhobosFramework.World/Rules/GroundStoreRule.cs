using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>How an ore lies deep down (PR23).</summary>
public enum DeepKind
{
    /// <summary>A great body of a common ore: full pace until a third is left, then less and less.</summary>
    Body,
    /// <summary>A few veins of a precious one: each as large as the last, until they are gone.</summary>
    Vein,
}

/// <summary>
/// How much the ground holds and what is left of it (Framework 0.1062.0; docs/development/world/prospecting.md, PR20 to PR26; the owner, by card: half to double, every ore
/// remembered by itself, bodies and veins and traces). Game-free, with no chance in it. Every figure is authored [A], for the owner to revise.
/// </summary>
public static class GroundStoreRule
{
    // ---- How rich (PR20) ----

    /// <summary>The poorest and the richest ground, beside what its hills usually hold [O].</summary>
    public const double Poorest = 0.5, Richest = 2.0;

    /// <summary>The name that salts its field, so it runs across every ore's own country. Never change it: worlds would change with it.</summary>
    public const string RichnessField = "PhobosRichness";

    /// <summary>Bends the spread so that the world's mean stays the game's own.</summary>
    const double RichnessBend = 1.16;

    /// <summary>How rich the ground is at a place, from half to double, smooth from tile to tile.</summary>
    public static double Richness(int worldSeed, double x, double y, double z) =>
        Poorest * Math.Pow(Richest / Poorest, Math.Pow(GroundSheetRule.DeepSize(OreFieldRule.Value(worldSeed, RichnessField, x, y, z)), RichnessBend));

    /// <summary>From how far off ordinary it is worth a word.</summary>
    public static bool Notable(double richness) => richness is >= 1.15 or <= 0.85;

    // ---- What is left in the hills (PR22) ----

    /// <summary>What a new map still gives of an ore that was mined out: a lump here and there.</summary>
    public const double SurfaceTraces = 0.05;

    /// <summary>The share left of an ore when a map goes: what was left before, by how much of what the map held still stands.</summary>
    public static double LeftAfter(double before, int laid, int standing) => laid <= 0 ? before : before * Math.Clamp(standing / (double)laid, 0.0, 1.0);

    /// <summary>A reading with how rich the ground is, and less what was mined: each ore by itself, none below its traces.</summary>
    public static GroundOreReading With(GroundOreReading ground, double richness, IReadOnlyDictionary<string, double>? left)
    {
        if (left is not { Count: > 0 }) return ground with { Richness = richness };
        var now = ground.Shares.Select(one => (one.Ore, Share: one.Share * (left.TryGetValue(one.Ore, out double has) ? Math.Clamp(has, SurfaceTraces, 1.0) : 1.0))).ToList();
        double held = now.Sum(static one => one.Share);
        return held <= 0.0 ? ground with { Richness = richness } : ground with
        {
            Richness = richness,
            Held = held,
            Left = left,
            Shares = now.Select(one => new GroundOreShare(one.Ore, one.Share / held)).OrderByDescending(static one => one.Share).ThenBy(static one => one.Ore, StringComparer.Ordinal).ToList(),
        };
    }

    // ---- What lies deep (PR23 to PR25) ----

    /// <summary>An ore at least this share as common as the commonest lies in great bodies, where nothing says otherwise.</summary>
    public const double BodyFrom = 1.0 / 3.0;

    public static DeepKind KindOf(double commonness, double commonest) => commonness >= commonest * BodyFrom ? DeepKind.Body : DeepKind.Vein;

    /// <summary>About how many ordinary lumps ordinary ground holds, all ores together: two years of one ground scanner that never stops.</summary>
    public const double LumpsInAll = 40.0;

    /// <summary>The fewest lumps of an ore there are, and the most veins of a precious one.</summary>
    public const double LeastLumps = 1.0, MostVeins = 10.0;

    /// <summary>How much of an ore lies deep under a tile, in units, before anybody takes any.</summary>
    /// <param name="ordinary">What an ordinary lump of it comes to.</param>
    public static double Store(DeepKind kind, double share, double richness, double ordinary) =>
        Math.Clamp(LumpsInAll * share * richness, LeastLumps, kind == DeepKind.Vein ? MostVeins : double.MaxValue) * ordinary;

    /// <summary>The share of a store that is left. More can be found than it held, for traces never end; that leaves none.</summary>
    public static double Left(double store, double taken) => store <= 0.0 ? 0.0 : Math.Clamp(1.0 - taken / store, 0.0, 1.0);

    /// <summary>Where a body begins to give less, and what every ore gives when all of it is gone.</summary>
    public const double BodyFlags = 1.0 / 3.0, DeepTraces = 0.1;

    /// <summary>How readily an ore is still found, 1 for as in new ground: a body by what is left of its last third, a vein all the same until it is gone, and both as traces after.</summary>
    public static double Gives(DeepKind kind, double left) =>
        kind == DeepKind.Vein ? left > 0.0 ? 1.0 : DeepTraces : Math.Clamp(left / BodyFlags, DeepTraces, 1.0);

    /// <summary>The least of an ordinary lump's size: a trace.</summary>
    public const double TraceLump = 0.25;

    /// <summary>How large a lump can be, beside an ordinary one: never more than is left, and a trace where nothing is.</summary>
    public static double LumpSize(double leftUnits, double ordinary) => ordinary <= 0.0 ? 1.0 : Math.Clamp(leftUnits / ordinary, TraceLump, 1.0);

    /// <summary>How many times as long a find takes, for what the ground still gives of all it gave: never more than ten.</summary>
    public static double Slower(double gives) => gives <= 0.1 ? 10.0 : Math.Max(1.0, 1.0 / gives);

    // ---- Trace metals in a great body (PR26) ----

    /// <summary>What the trace metals in a portion of a great body's ore are worth, beside the portion.</summary>
    public const double TraceWorth = 0.05;

    /// <summary>The fewest put down at once, so a drill leaves one small pile and not a litter of single pieces.</summary>
    public const int TracePile = 5;

    /// <summary>How much of one trace metal a portion carries, in units: its part of what they are all worth.</summary>
    /// <param name="worth">What the portion of the body's ore is worth.</param>
    /// <param name="part">The metal's part of all the trace metals here, 0 to 1.</param>
    /// <param name="price">What one of it is worth.</param>
    public static double TraceIn(double worth, double part, double price) => price <= 0.0 ? 0.0 : TraceWorth * Math.Max(0.0, worth) * Math.Clamp(part, 0.0, 1.0) / price;
}
