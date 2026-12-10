using System;
using System.Globalization;

namespace Phobos.Framework.Rules;

/// <summary>What a forecast told a town for one night: a frost, a calm night, or nothing, as no word reached it (WF5, WF6).</summary>
public enum ForecastTold { None, Frost, Calm, Silent }

/// <summary>
/// A town that takes the colony's frost forecasts (WF2, WF4, WF5; docs/development/living-economy-next.md): since when, its fee for the year, what the
/// warnings saved it this year and last, and its record of what was told against what came. Saved as one readable line.
/// </summary>
public sealed class ForecastSubscription
{
    public int town;
    /// <summary>The game year it began, and the year its fee was last paid for.</summary>
    public int since, paidFor;
    public int fee;
    /// <summary>Silver of output the warnings saved this year and the year before.</summary>
    public double savedNow, savedLast;
    /// <summary>Frosts warned of that came; frosts that came unwarned while word reached the town, and warnings of frosts that never came.</summary>
    public int hits, misses;

    public string ToLine() => string.Join(";", town, since, paidFor, fee, N(savedNow), N(savedLast), hits, misses);

    public static ForecastSubscription? Parse(string? line)
    {
        string[] p = (line ?? "").Split(';');
        if (p.Length < 8 || !int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int town)) return null;
        return new ForecastSubscription { town = town, since = I(p[1]), paidFor = I(p[2]), fee = I(p[3]), savedNow = D(p[4]), savedLast = D(p[5]), hits = I(p[6]), misses = I(p[7]) };
    }

    static string N(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
    static int I(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;
    static double D(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : 0;
}

/// <summary>
/// Frost forecasts as a trade (WF2 to WF6; docs/development/living-economy-next.md and the owner's answers of 10 Dec 2026), game-free. <b>No dice</b>: a
/// station sees a town's frost if the night is inside its horizon, worked out from its skill and the town's distance; the fee is flat for the year
/// (the owner's answer), and a town renews only while the warnings measurably saved it something and they have mostly been right.
/// </summary>
public static class ForecastTradeRule
{
    /// <summary>A station sees a night as far ahead as its skill holds at this line or above (the agent's figure: a full station, a day ahead).</summary>
    public const double SeeLine = 0.5;
    /// <summary>Within this many tiles the horizon is whole; past <see cref="FarTiles"/> it is halved; between, it falls evenly (the design's figures).</summary>
    public const double NearTiles = 10, FarTiles = 25;
    /// <summary>The farthest ahead a station's skill is defined, in hours (ForecastRule's last skill day).</summary>
    public const int MostHours = 72;
    /// <summary>The fee: silver a person of the town a year, never more than this share of what the town has put by, nor less than the least (the
    /// agent's figures). Under the least the town pays in goodwill instead.</summary>
    public const double FeePerPerson = 1.0, FeeMeansShare = 0.1;
    public const int LeastFee = 10;
    /// <summary>Misses that end it, when they outnumber the hits (WF5; the agent's figure).</summary>
    public const int MissesToCancel = 3;

    /// <summary>
    /// How many hours ahead a station of these skills sees (<see cref="ForecastRule.Skill"/>, one skill a span of days ahead): the last whole hour whose
    /// skill is at <see cref="SeeLine"/> or above; 0 when even the nearest is below it.
    /// </summary>
    public static int HorizonHours(double[] skills)
    {
        int seen = 0;
        for (int hour = 1; hour <= MostHours; hour++)
            if (ForecastRule.Skill(skills, hour / 24.0) >= SeeLine) seen = hour;
            else if (seen > 0) break;
        return seen;
    }

    /// <summary>The share of the horizon left at a town this far away, in tiles: whole near, half far.</summary>
    public static double DistanceShare(double tiles) =>
        tiles <= NearTiles ? 1.0 : tiles >= FarTiles ? 0.5 : 1.0 - 0.5 * (tiles - NearTiles) / (FarTiles - NearTiles);

    /// <summary>Whether a night this many hours ahead, at a town this far away, is inside the station's horizon (WF3: only those are warned).</summary>
    public static bool Sees(double[] skills, double hoursAhead, double tiles) => hoursAhead >= 0 && hoursAhead <= HorizonHours(skills) * DistanceShare(tiles);

    /// <summary>A year's fee from the town's size and means (the owner's answer: flat for the year); 0 when it is under the least, and paid in goodwill.</summary>
    public static int Fee(int people, double savings)
    {
        double fee = Math.Min(Math.Max(0, people) * FeePerPerson, Math.Max(0, savings) * FeeMeansShare);
        return fee < LeastFee ? 0 : (int)Math.Round(fee);
    }

    /// <summary>A night's word held to what came (WF5): a frost warned that came is a hit; a frost that came on a calm word, or a frost word for a night
    /// that stayed mild, is a miss. No word (out of reach) counts neither way.</summary>
    public static void Record(ForecastSubscription sub, ForecastTold told, bool frosted)
    {
        if (told == ForecastTold.Frost && frosted) sub.hits++;
        else if (told == ForecastTold.Frost || told == ForecastTold.Calm && frosted) sub.misses++;
    }

    /// <summary>Why a subscription ends at the year's turn, or null if it goes on: too many misses, or (after its first year) nothing saved in two.</summary>
    public static string? Ends(ForecastSubscription sub, int year)
    {
        if (sub.misses >= MissesToCancel && sub.misses > sub.hits) return "misses";
        if (year > sub.since && sub.savedNow + sub.savedLast <= 0) return "nothing-saved";
        return null;
    }

    /// <summary>The year turns for a subscription that goes on: this year's saving becomes last year's, and the record starts again.</summary>
    public static void NewYear(ForecastSubscription sub, int year, int fee)
    {
        (sub.savedLast, sub.savedNow) = (sub.savedNow, 0);
        (sub.hits, sub.misses) = (0, 0);
        (sub.paidFor, sub.fee) = (year, fee);
    }
}
