using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>What keeps a home from using the telephone cable that comes in there (Radio 0.558.0).</summary>
public enum CableTrouble
{
    None,
    /// <summary>No cable hut stands there.</summary>
    NoHut,
    /// <summary>Every hut there is too badly damaged.</summary>
    Wrecked,
    /// <summary>A hut is whole enough, and has no power, is switched off or has broken down.</summary>
    Dark,
}

/// <summary>
/// When a home's end of a telephone cable works (Radio 0.558.0; docs/development/world-lines.md, WL29): one hut that is whole enough and has power is enough, however many others are not. A cable laid before
/// there was a hut asks for none. Game-free.
/// </summary>
public static class CableHutRule
{
    /// <summary>Whether a hut is too badly damaged to work: below this share of its hit points.</summary>
    public static bool Wrecked(int hitPoints, int most, double worksFrom) => most > 0 && hitPoints < most * worksFrom;

    /// <param name="huts">Each hut of the home's: whether it is wrecked, and whether it has power.</param>
    /// <param name="laidBefore">Whether whole cable laid before there was a hut comes in there.</param>
    public static CableTrouble Trouble(IEnumerable<(bool Wrecked, bool Powered)> huts, bool laidBefore)
    {
        if (laidBefore) return CableTrouble.None;
        CableTrouble worst = CableTrouble.NoHut;
        foreach ((bool wrecked, bool powered) in huts)
        {
            if (!wrecked && powered) return CableTrouble.None;
            // The one nearest to working says what to do.
            if (!wrecked) worst = CableTrouble.Dark;
            else if (worst == CableTrouble.NoHut) worst = CableTrouble.Wrecked;
        }
        return worst;
    }
}
