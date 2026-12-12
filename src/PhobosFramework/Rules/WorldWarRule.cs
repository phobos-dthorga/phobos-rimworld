using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A World War's figures (Radio 0.422.0; docs/development/client-states-wars-diplomacy.md, WW1 to WW12). <b>Every figure here is the agent's [A]</b>, a
/// ballpark for the owner to tune in play. They live on the radio's rules Def, so a pack of Defs can change them.
/// </summary>
public sealed class WorldWarFigures
{
    // Relations (WW8), set once when a World War begins: as RimPacts sets them, so a war carried across from it looks the same.
    /// <summary>Goodwill between members of opposing blocs.</summary>
    public int acrossGoodwill = -100;
    /// <summary>Goodwill between members of one bloc.</summary>
    public int withinGoodwill = 100;
}

/// <summary>
/// The game-free rules of a World War (WW1, WW3, WW8). A faction's side is a number: 0 in neither bloc, 1 the first, 2 the second.
/// </summary>
public static class WorldWarRule
{
    /// <summary>The most and least goodwill the game holds between two factions.</summary>
    public const int GoodwillMost = 100, GoodwillLeast = -100;

    /// <summary>Whether two factions stand in opposing blocs.</summary>
    public static bool Opposed(int sideA, int sideB) => sideA != 0 && sideB != 0 && sideA != sideB;

    /// <summary>
    /// The goodwill a World War sets between two factions when it begins (WW8), or null where it sets none: a faction in neither bloc keeps its
    /// relations.
    /// </summary>
    public static int? Goal(int sideA, int sideB, WorldWarFigures figures)
    {
        if (sideA == 0 || sideB == 0) return null;
        return Math.Clamp(sideA == sideB ? figures.withinGoodwill : figures.acrossGoodwill, GoodwillLeast, GoodwillMost);
    }

    /// <summary>One key for a pair of factions by their load IDs, the same whichever comes first.</summary>
    public static long PairKey(int a, int b)
    {
        int low = Math.Min(a, b), high = Math.Max(a, b);
        return ((long)low << 32) | (uint)high;
    }

    /// <summary>Whether a truce that ends at <paramref name="truceEnds"/> still holds at <paramref name="now"/>; a truce of -1 was never made.</summary>
    public static bool TruceHolds(int now, int truceEnds) => truceEnds >= 0 && now < truceEnds;
}
