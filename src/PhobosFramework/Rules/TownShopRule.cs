using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Which towns keep a shop of ours beside their own trader (Framework 0.689.0; docs/development/trade-stock.md, slice 5, the owner's card
/// of 15 Dec 2026: "1 town in 3"). A town is picked from its own ID and the shop's name, the way the game picks a town's own trader from its
/// ID, so the same towns keep the same shops for the whole game and across loads, and two kinds of shop pick different towns.
/// <para>Game-free, so it is tested without RimWorld. The name's hash is our own (FNV-1a), never the runtime's, which differs between runs.</para>
/// </summary>
public static class TownShopRule
{
    /// <summary>Whether the town with this ID keeps the shop named so, when one town in <paramref name="oneTownIn"/> does.</summary>
    public static bool Keeps(int townId, string shopName, int oneTownIn)
    {
        if (oneTownIn <= 1) return true;
        unchecked
        {
            uint hash = StableHash(shopName);
            hash = (hash ^ (uint)townId) * 16777619u;
            hash ^= hash >> 15;
            hash *= 2246822519u;
            hash ^= hash >> 13;
            return hash % (uint)oneTownIn == 0;
        }
    }

    /// <summary>FNV-1a over the name's characters: the same on every machine and in every run.</summary>
    public static uint StableHash(string text)
    {
        unchecked
        {
            uint hash = 2166136261u;
            foreach (char c in text ?? throw new ArgumentNullException(nameof(text)))
            {
                hash ^= c;
                hash *= 16777619u;
            }
            return hash;
        }
    }
}
