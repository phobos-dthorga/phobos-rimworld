using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A market that remembers what the colony buys, game-free (Framework 0.554.0; docs/development/mail-and-data-connections.md, MD17 #4, from the owner's
/// card of 8 Dec 2026). Three sums: whether orders have left a town short of a good, how much dearer its neighbours sell that good, and whether a town
/// counts the colony as a regular.
/// </summary>
public static class MarketMemoryRule
{
    /// <summary>
    /// Whether orders have left a town short of a good: what was ordered is at least <paramref name="share"/> of what the shop held before. A shop that
    /// held none is never short by orders, and a share of none or less never makes one short.
    /// </summary>
    public static bool Short(int ordered, int heldBefore, float share) =>
        ordered > 0 && heldBefore > 0 && share > 0f && ordered >= share * heldBefore;

    /// <summary>
    /// The price factor a town puts on a good its neighbours are short of: one rise for each short neighbour, never past <paramref name="most"/>.
    /// 1 with no short neighbour; never below 1.
    /// </summary>
    public static float NeighbourFactor(int shortNeighbours, float rise, float most)
    {
        if (shortNeighbours <= 0 || rise <= 0f) return 1f;
        return 1f + Math.Min(Math.Max(0f, most), shortNeighbours * rise);
    }

    /// <summary>Whether so many deals within the window make the colony a regular: at least <paramref name="needed"/>, and never with none needed.</summary>
    public static bool Regular(int deals, int needed) => needed > 0 && deals >= needed;

    /// <summary>A regular's price factor when the colony buys: the discount off, held between none and all.</summary>
    public static float RegularFactor(float discount) => 1f - Math.Clamp(discount, 0f, 1f);
}
