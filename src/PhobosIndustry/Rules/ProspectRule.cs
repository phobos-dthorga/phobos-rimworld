using System;
using System.Collections.Generic;

namespace Phobos.Industry.Rules;

/// <summary>What is known of a tile's ground (PR1): nothing, what a look from above tells, or everything.</summary>
public enum GroundKnown
{
    Not,
    /// <summary>Seen from the air, from orbit or from the next hill: what is there, and whether it is poor, fair or rich.</summary>
    Looked,
    /// <summary>Walked over: exact figures.</summary>
    Surveyed,
}

/// <summary>How much of a thing the ground holds beside ordinary ground.</summary>
public enum GroundGrade
{
    None,
    Poor,
    Fair,
    Rich,
}

/// <summary>Whether a surveying party must turn for home, and for what.</summary>
public enum SurveyTurn { No, Food, Fuel }

/// <summary>A tile a surveying party could go to next.</summary>
/// <param name="Tile">Its number.</param>
/// <param name="Away">How many tiles off it is.</param>
/// <param name="Unseen">How much of it and of the six round it nobody has looked at, 0 to 1.</param>
/// <param name="Grade">What a look said of what is sought there; none where nobody has looked.</param>
public readonly record struct SurveyStop(int Tile, double Away, double Unseen, GroundGrade Grade);

/// <summary>A tile known near one that is not: how far off, and how much it holds beside ordinary ground.</summary>
public readonly record struct NearbyGround(double Away, double Ratio);

/// <summary>What people at a bench make of the ground between surveys: how much, and how sure they are, 0 to 1.</summary>
public readonly record struct GroundEstimate(double Ratio, double Sure);

/// <summary>
/// The sums of finding what the ground holds (D'thorga Industry 0.21.0; docs/development/world/prospecting.md). Game-free, with tests, and with no chance in them. Every figure
/// is authored [A], for the owner to revise.
/// </summary>
public static class ProspectRule
{
    /// <summary>PR2: how much of ordinary ground's share is worth a word at all, is fair, and is rich.</summary>
    public const double TraceBelow = 0.1, FairFrom = 0.5, RichFrom = 1.5;

    /// <summary>The ore lumps for every 10,000 cells of ordinary ground: the game's own figure for small hills.</summary>
    public const double OrdinaryLumps = 8.0;

    /// <summary>PR5: from how many times ordinary ground, by its hills and its rock alone, country could well hold an ore.</summary>
    public const double CouldFrom = 1.3;

    public static GroundGrade Grade(double ratio) =>
        ratio < TraceBelow ? GroundGrade.None : ratio < FairFrom ? GroundGrade.Poor : ratio < RichFrom ? GroundGrade.Fair : GroundGrade.Rich;

    /// <summary>How much of an ore a tile holds beside ordinary ground: its lumps by its share, against ordinary lumps by the ore's ordinary share.</summary>
    public static double OreRatio(double lumps, double share, double ordinaryShare) => ordinaryShare <= 0.0 ? 0.0 : lumps * share / (OrdinaryLumps * ordinaryShare);

    /// <summary>Whether country could well hold an ore, by what anybody can see of it: its hills and how its rock leans.</summary>
    public static bool Could(double lumps, double lean) => lumps * lean / OrdinaryLumps >= CouldFrom;

    /// <summary>Lumps of an ore on a whole map of so many cells.</summary>
    public static double OnMap(double lumps, double share, double cells) => lumps * share * cells / 10000.0;

    // ---- One bit a tile, for the save ----

    /// <summary>A set of tile numbers as one bit each, from the first to the last there is.</summary>
    public static byte[] Pack(IReadOnlyCollection<int> tiles)
    {
        int last = -1;
        foreach (int tile in tiles) last = Math.Max(last, tile);
        var bits = new byte[last < 0 ? 0 : last / 8 + 1];
        foreach (int tile in tiles)
            if (tile >= 0) bits[tile / 8] |= (byte)(1 << (tile % 8));
        return bits;
    }

    public static HashSet<int> Unpack(byte[]? bits)
    {
        var tiles = new HashSet<int>();
        for (int at = 0; bits != null && at < bits.Length; at++)
            for (int bit = 0; bits[at] != 0 && bit < 8; bit++)
                if ((bits[at] & (1 << bit)) != 0) tiles.Add(at * 8 + bit);
        return tiles;
    }

    // ---- Surveying an area (PR8) ----

    /// <summary>How little of a stop's surroundings may still be unseen for it to be worth the walk, when nothing good was seen there.</summary>
    public const double LeastUnseen = 0.4;
    /// <summary>What each tile of the way costs a stop's worth.</summary>
    public const double WayCosts = 0.35;

    /// <summary>What a stop is worth to a party: rich ground first, then ground nobody has looked at, then fair ground; 0 for one to leave out.</summary>
    /// <param name="every">Whether the party was told to survey every tile, not only the promising.</param>
    public static double Worth(in SurveyStop stop, bool every)
    {
        double good = stop.Grade switch { GroundGrade.Rich => 3.0, GroundGrade.Fair => 1.2, _ => 0.0 };
        double unseen = stop.Unseen >= LeastUnseen ? 1.0 + stop.Unseen : 0.0;
        return Math.Max(Math.Max(good, unseen), every ? 1.0 : 0.0);
    }

    /// <summary>Where a party goes next: the most for the walk, and of two alike the lower number, so the same ground is always walked the same way. Null when nothing is left worth it.</summary>
    public static int? Next(IEnumerable<SurveyStop> stops, bool every)
    {
        int? best = null;
        double most = 0.0;
        foreach (SurveyStop stop in stops)
        {
            double worth = Worth(stop, every);
            if (worth <= 0.0) continue;
            double score = worth / (1.0 + WayCosts * Math.Max(0.0, stop.Away - 1.0));
            if (score > most + 1e-9 || Math.Abs(score - most) <= 1e-9 && best is { } had && stop.Tile < had) (best, most) = (stop.Tile, score);
        }
        return best;
    }

    /// <summary>How much food must be left over the way home, in days, and how many times the fuel it takes.</summary>
    public const double FoodInHand = 1.0, FuelMargin = 1.25;

    /// <summary>Whether a party must turn for home: food for little more than the way, or fuel for little more. No fuel figure means it burns none.</summary>
    public static SurveyTurn MustTurn(double foodDays, double? fuelDays, double homeDays) =>
        fuelDays is { } fuel && fuel < homeDays * FuelMargin ? SurveyTurn.Fuel : foodDays < homeDays + FoodInHand ? SurveyTurn.Food : SurveyTurn.No;

    /// <summary>How many tiles nobody has seen one stop deals with, on the whole: its own and most of the six round it.</summary>
    public const double SeenAStop = 4.5;

    /// <summary>
    /// About how many days an area takes a party once it is there: a stop for each tile to be surveyed, or for each few nobody has seen, and the walk between stops. Rich ground it
    /// finds on the way makes it more.
    /// </summary>
    public static double AreaDays(int tiles, int unseen, double surveyDays, double daysPerTile)
    {
        double stops = tiles + Math.Ceiling(unseen / SeenAStop);
        double apart = tiles > 0 ? 1.0 : Math.Sqrt(SeenAStop);
        return stops * (surveyDays + apart * daysPerTile);
    }

    // ---- Estimates between surveys (PR13) ----

    /// <summary>How far off a known tile may be and still say anything of one that is not. Ore country is some tens of tiles across, so a tile a few steps off says much.</summary>
    public const double EstimateReach = 6.0;
    /// <summary>How sure they must be, 0 to 1, for an estimate to be written down.</summary>
    public const double LeastSure = 0.35;

    /// <summary>
    /// What the known ground round a tile says of it: the mean of what lies near, each the less for being farther off. They are the surer for the nearest being near and for there
    /// being several. Null where nothing known is near enough.
    /// </summary>
    public static GroundEstimate? Estimate(IEnumerable<NearbyGround> near)
    {
        double weights = 0.0, sum = 0.0, nearest = double.MaxValue;
        foreach (NearbyGround one in near)
        {
            if (one.Away <= 0.0 || one.Away > EstimateReach) continue;
            double weight = 1.0 / (one.Away * one.Away);
            weights += weight;
            sum += weight * one.Ratio;
            nearest = Math.Min(nearest, one.Away);
        }
        if (weights <= 0.0) return null;
        double sure = (1.0 - (nearest - 1.0) / EstimateReach) * Math.Min(1.0, 0.4 + 0.3 * weights);
        return sure < LeastSure ? null : new GroundEstimate(sum / weights, Math.Clamp(sure, 0.0, 1.0));
    }
}
