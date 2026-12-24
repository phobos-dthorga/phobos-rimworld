using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What is wrong with an open map, if anything (docs/development/leftover-places.md).</summary>
public enum LeftoverState
{
    /// <summary>It belongs to a place, or it is a pocket map, which keeps ground of its own.</summary>
    None,
    /// <summary>Its place has left the world map, but the running game still remembers it: the map can still be looked at.</summary>
    Left,
    /// <summary>It belongs to no place at all, as a save and a load leave a <see cref="Left"/> one: the game cannot draw it.</summary>
    Lost,
}

/// <summary>Maps left open after their place has gone (Framework 0.883.0; docs/development/leftover-places.md). Free of the game.</summary>
public static class LeftoverPlaceRule
{
    /// <summary>How many kinds of goods the question names before it counts the rest (authored).</summary>
    public const int MostGoodsNamed = 8;

    public static LeftoverState Of(bool pocketMap, bool hasPlace, bool placeGone) =>
        pocketMap ? LeftoverState.None : !hasPlace ? LeftoverState.Lost : placeGone ? LeftoverState.Left : LeftoverState.None;

    /// <summary>It may be closed only with none of the player's people, animals, machines or vehicles there: closing would lose them.</summary>
    public static bool MayClose(LeftoverState state, int playersOwn) => state != LeftoverState.None && playersOwn == 0;

    /// <summary>The kinds worth most first, at most <see cref="MostGoodsNamed"/>, equal worth by name; and how many kinds are left unnamed.</summary>
    public static (List<(string Name, int Count)> Named, int More) Goods(IReadOnlyDictionary<string, (int Count, double Worth)> kinds)
    {
        var order = new List<string>(kinds.Keys);
        order.Sort((a, b) => kinds[b].Worth.CompareTo(kinds[a].Worth) is var byWorth && byWorth != 0 ? byWorth : string.CompareOrdinal(a, b));
        var named = new List<(string, int)>();
        for (int i = 0; i < order.Count && i < MostGoodsNamed; i++) named.Add((order[i], kinds[order[i]].Count));
        return (named, order.Count - named.Count);
    }
}
