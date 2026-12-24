namespace Phobos.Framework.Rules;

/// <summary>Whether something laid from tile to tile may go into water.</summary>
public enum LineWater
{
    /// <summary>Only over land.</summary>
    Never,
    /// <summary>Over land and through water alike.</summary>
    Also,
    /// <summary>Through water, with its two ends ashore: it comes no farther inland than the first tile beside the water.</summary>
    Only,
}

/// <summary>Where a line may go as far as water is concerned (Framework 0.895.0; docs/development/world-lines.md, WL16). Game-free.</summary>
public static class LineWaterRule
{
    /// <summary>Whether a line may pass through a tile, on its way to somewhere else.</summary>
    public static bool Passes(LineWater kind, bool water) => kind switch { LineWater.Never => !water, LineWater.Also => true, _ => water };

    /// <summary>Whether a line may end at a tile: where it may pass, and for one that lies in water also ashore beside it.</summary>
    public static bool Ends(LineWater kind, bool water, bool besideWater) => Passes(kind, water) || kind == LineWater.Only && besideWater;

    /// <summary>Whether the stretch between two tiles is worked at from the water.</summary>
    public static bool AtSea(bool waterAtOneEnd, bool waterAtTheOther) => waterAtOneEnd || waterAtTheOther;

    /// <summary>Whether a crew can work at a stretch, from what it can cross.</summary>
    public static bool Reaches(bool atSea, bool crewGoesToSea, bool crewGoesOverLand) => atSea ? crewGoesToSea : crewGoesOverLand;
}
