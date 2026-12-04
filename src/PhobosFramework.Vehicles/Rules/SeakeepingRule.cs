using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What sea a boat was made for, after the four design categories of the European Union's Directive 2013/53/EU, Annex I. Read from XML by these names.</summary>
public enum SeaCategory
{
    /// <summary>Sheltered water: waves to 0.3 m, wind to force 4.</summary>
    D,
    /// <summary>The coast: waves to 2 m, wind to force 6.</summary>
    C,
    /// <summary>Offshore: waves to 4 m, wind to force 8.</summary>
    B,
    /// <summary>The ocean: more than category B's.</summary>
    A,
}

/// <summary>How the sea stands against what a boat was made for. Never saved.</summary>
public enum SeaFit
{
    /// <summary>Under half her limit: she sails as if it were flat.</summary>
    Easy,
    /// <summary>Half to three quarters of it.</summary>
    Lively,
    /// <summary>Three quarters to the limit.</summary>
    Hard,
    /// <summary>Up to a quarter over it.</summary>
    Over,
    /// <summary>More than that.</summary>
    FarOver,
}

/// <summary>
/// What a boat can take, and how the sea slows her (working boats, WB2; docs/development/working-boats.md). Game-free. The directive's steps are for pleasure
/// craft; using them for working boats, and by a hull's length in cells, is a simplification. The slowing is the skipper easing off, as on a bad road, not drag.
/// </summary>
public static class SeakeepingRule
{
    /// <summary>The wave height each category is made for, in metres. The directive gives A no upper figure ("4 m and above"): 7 is authored.</summary>
    public const double LimitD = 0.3, LimitC = 2, LimitB = 4, LimitA = 7;

    /// <summary>What a full hold leaves of the limit, falling in a straight line from an empty one (authored; the same law ties a boat's category to her load).</summary>
    public const double FullHoldShare = 0.85;

    /// <summary>The longest hull of each category, in cells, for a boat that does not say (authored).</summary>
    public const int LongestC = 4, LongestB = 7;

    /// <summary>A boat's category when her maker gives none, from her length in cells. Never D: that is for rafts, and is said in XML.</summary>
    public static SeaCategory ByLength(int cells) => cells <= LongestC ? SeaCategory.C : cells <= LongestB ? SeaCategory.B : SeaCategory.A;

    /// <summary>The highest waves she was made for, in metres, empty.</summary>
    public static double Limit(SeaCategory category) => category switch
    {
        SeaCategory.D => LimitD,
        SeaCategory.C => LimitC,
        SeaCategory.B => LimitB,
        _ => LimitA,
    };

    /// <summary>The same with this share of her hold full, 0 to 1.</summary>
    public static double Laden(double limit, double loadShare) =>
        limit * (1 - (1 - FullHoldShare) * Math.Clamp(double.IsNaN(loadShare) ? 0 : loadShare, 0, 1));

    /// <summary>How these waves stand against her limit. A boat with no limit to speak of takes any sea as far over it.</summary>
    public static SeaFit Fit(double waves, double limit)
    {
        if (waves <= 0) return SeaFit.Easy;
        double share = limit > 0 ? waves / limit : double.PositiveInfinity;
        if (share < 0.5) return SeaFit.Easy;
        if (share < 0.75) return SeaFit.Lively;
        if (share <= 1) return SeaFit.Hard;
        return share <= 1.25 ? SeaFit.Over : SeaFit.FarOver;
    }

    /// <summary>The share of her speed she keeps (authored).</summary>
    public static double Speed(SeaFit fit) => fit switch
    {
        SeaFit.Easy => 1,
        SeaFit.Lively => 0.85,
        SeaFit.Hard => 0.65,
        SeaFit.Over => 0.45,
        _ => 0.25,
    };
}
