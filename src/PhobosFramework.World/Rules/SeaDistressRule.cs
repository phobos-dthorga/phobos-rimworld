using System;

namespace Phobos.Framework.Rules;

/// <summary>How much trouble a ship is in, by the sea where she is against what she was made for.</summary>
public enum SeaTrouble
{
    /// <summary>The sea is within what she was made for.</summary>
    None,

    /// <summary>Above her limit: disabled and drifting, nobody in danger yet (a Pan-Pan call). She rides it out if nobody comes.</summary>
    PanPan,

    /// <summary>Far above it: taking water and sinking (a Mayday call). She lasts the hours the sea gives her.</summary>
    Mayday,
}

/// <summary>
/// A coaster in trouble at sea, game-free (Framework 0.650.0; docs/development/living-region.md, LR46; the owner's cards of 13 Dec 2026: "by how bad",
/// the storyteller picking when). Which trouble she is in comes from the waves where she is against her limit, never from a roll; how long a sinking
/// ship stays afloat comes from how far the sea is above that limit. Every figure is authored [A].
/// </summary>
public static class SeaDistressRule
{
    /// <summary>Waves this many times her limit or more and she is sinking: a Mayday (authored).</summary>
    public const double MaydayRatio = 1.5;

    /// <summary>The longest a sinking ship stays afloat, at the edge of a Mayday, in hours (authored: a day and a half).</summary>
    public const double MostHoursAfloat = 36;

    /// <summary>The shortest, however bad the sea, in hours (authored: a boat can still be reached the same morning).</summary>
    public const double LeastHoursAfloat = 6;

    /// <summary>Hours between looks at a ship in trouble: cheap, and often enough for a sinking to be met in time (authored).</summary>
    public const int LookHours = 2;

    /// <summary>A convoy of the player's boats this many world tiles away or nearer, in a sea it could sail, could have come (authored).</summary>
    public const double NearTiles = 3;

    /// <summary>The days a ship left with nobody aboard drifts before she founders, when nobody tows her in (authored).</summary>
    public const int DerelictDays = 5;

    /// <summary>Which trouble she is in: none within her limit, a Pan-Pan above it, a Mayday at <see cref="MaydayRatio"/> times it or more.</summary>
    public static SeaTrouble Trouble(double waves, double limit)
    {
        if (limit <= 0 || waves <= limit) return SeaTrouble.None;
        return waves / limit >= MaydayRatio ? SeaTrouble.Mayday : SeaTrouble.PanPan;
    }

    /// <summary>The hours a sinking ship stays afloat in this sea: <see cref="MostHoursAfloat"/> at the edge of a Mayday, falling with the square
    /// of how far the sea is above that edge, never below <see cref="LeastHoursAfloat"/>. A ship not sinking gets the most.</summary>
    public static double HoursAfloat(double waves, double limit)
    {
        if (limit <= 0) return LeastHoursAfloat;
        double ratio = waves / limit;
        if (ratio < MaydayRatio) return MostHoursAfloat;
        double share = MaydayRatio / ratio;
        return Math.Max(LeastHoursAfloat, Math.Min(MostHoursAfloat, MostHoursAfloat * share * share));
    }

    /// <summary>The hours a sinking ship has left after a look: they run down only while the sea is still at a Mayday's, and hold while it is less.</summary>
    public static double HoursLeftAfter(double hoursLeft, double hoursPassed, double waves, double limit) =>
        Trouble(waves, limit) == SeaTrouble.Mayday ? Math.Max(0, hoursLeft - hoursPassed) : hoursLeft;
}

/// <summary>
/// The salvage award (Framework 0.650.0; docs/development/working-boats.md, WB14, after the International Convention on Salvage of 1989), game-free.
/// No useful result, no pay (article 12). What is paid is a share of what was saved: <see cref="LeastShare"/> at least, more for a worse sea and for
/// coming quickly, never more than <see cref="MostShare"/>, and never more than was saved (article 13). People owe nothing for being saved (article 16):
/// saving them earns goodwill instead. Every figure is authored [A]; the Convention gives the matters to weigh, not the shares.
/// </summary>
public static class SalvageAwardRule
{
    /// <summary>The least share of what was saved (authored).</summary>
    public const double LeastShare = 0.15;

    /// <summary>The most (authored).</summary>
    public const double MostShare = 0.5;

    /// <summary>What a worse sea adds, at its most: from her limit to twice it (authored).</summary>
    public const double SeaShare = 0.25;

    /// <summary>What coming within <see cref="QuickHours"/> of her call adds (authored).</summary>
    public const double QuickShare = 0.10;

    /// <summary>Coming this quickly, in hours from her call to the first help, earns <see cref="QuickShare"/> (authored: within a day).</summary>
    public const double QuickHours = 24;

    /// <summary>Goodwill for each of her people saved, up to <see cref="MostRescueGoodwill"/> (authored).</summary>
    public const int GoodwillPerPerson = 5;

    /// <summary>The most goodwill one rescue earns (authored).</summary>
    public const int MostRescueGoodwill = 20;

    /// <summary>Goodwill for standing by her until she was safe (authored).</summary>
    public const int StoodByGoodwill = 10;

    /// <summary>Goodwill lost with her side when it learns a convoy of yours was near, could have come, and did not (authored).</summary>
    public const int PassedByGoodwill = 10;

    /// <summary>The share of what was saved: <paramref name="worstRatio"/> is the worst sea she met against her limit (1 at her limit), and
    /// <paramref name="hoursToHelp"/> the hours from her call to the first help.</summary>
    public static double Share(double worstRatio, double hoursToHelp)
    {
        double sea = Math.Max(0, Math.Min(1, worstRatio - 1));
        double share = LeastShare + SeaShare * sea + (hoursToHelp <= QuickHours ? QuickShare : 0);
        return Math.Max(LeastShare, Math.Min(MostShare, share));
    }

    /// <summary>The award in silver: the share of what was saved, rounded, never more than was saved and never below nothing.</summary>
    public static int Award(double valueSaved, double share) =>
        valueSaved <= 0 ? 0 : (int)Math.Round(Math.Min(valueSaved, valueSaved * Math.Max(0, Math.Min(MostShare, share))));

    /// <summary>The goodwill for saving this many people: <see cref="GoodwillPerPerson"/> each, up to <see cref="MostRescueGoodwill"/>.</summary>
    public static int RescueGoodwill(int people) => people <= 0 ? 0 : Math.Min(MostRescueGoodwill, people * GoodwillPerPerson);
}

/// <summary>
/// A tow on the world map (Framework 0.650.0; docs/development/working-boats.md, WB13), game-free: the pair goes no faster than <see cref="SpeedShare"/>
/// of the towing convoy's own pace, the sea's limit is the weaker boat's, and the line parts when the sea is above it. Figures authored [A].
/// </summary>
public static class SeaTowRule
{
    /// <summary>The share of its own pace a convoy keeps while towing (authored: half).</summary>
    public const double SpeedShare = 0.5;

    /// <summary>The highest sea the tow holds in: the weaker of the two limits.</summary>
    public static double Limit(double towed, double towing) => Math.Min(towed, towing);

    /// <summary>Whether the line parts in this sea.</summary>
    public static bool Parts(double waves, double towed, double towing) => waves > Limit(towed, towing);
}
