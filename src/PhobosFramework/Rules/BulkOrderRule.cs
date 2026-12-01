using System;

namespace Phobos.Framework.Rules;

/// <summary>The arithmetic of buying and (Framework 0.401.0) selling a fluid in bulk, game-free (docs/development/vehicle-bulk-tanker.md). The
/// price of one item comes from the game's own buying or selling price; everything here only counts.</summary>
public static class BulkOrderRule
{
    /// <summary>The most whole items that fit in the free space, so nothing is sold that could not be poured back out.</summary>
    public static int MaxItems(float space, float unitsPerItem)
    {
        if (space <= 0f || unitsPerItem <= 0f) return 0;
        return (int)MathF.Floor(space / unitsPerItem);
    }

    /// <summary>The silver for these units at the game's price for one item, rounded up so a purchase never comes out cheaper than the trade window.</summary>
    public static int Cost(float pricePerItem, float units, float unitsPerItem)
    {
        if (units <= 0f || unitsPerItem <= 0f) return 0;
        return (int)MathF.Ceiling(pricePerItem * (units / unitsPerItem));
    }

    /// <summary>Whole days until a settlement can sell this fluid in bulk again, rounded up so "1 day" never means "now".</summary>
    public static int DaysUntilRestock(int nextSaleTick, int nowTick, int ticksPerDay)
    {
        if (nextSaleTick <= nowTick || ticksPerDay <= 0) return 0;
        return (int)MathF.Ceiling((nextSaleTick - nowTick) / (float)ticksPerDay);
    }

    /// <summary>
    /// What a load of this quality sells for, as a share of the full price (Framework 0.401.0; the owner's card of 2 Dec 2026, "Cheaper by
    /// quality"): Dubs Bad Hygiene's levels, treated 0, untreated 1, contaminated 2 or worse. The figures are the agent's, for the owner to
    /// revise.
    /// </summary>
    public static float SaleQualityFactor(int quality) => quality <= 0 ? 1f : quality == 1 ? UntreatedFactor : ContaminatedFactor;

    public const float UntreatedFactor = 0.75f;
    public const float ContaminatedFactor = 0.4f;

    /// <summary>The most whole items a town takes: no more than the load holds, nor than its silver pays for (the owner's card: what its
    /// silver pays).</summary>
    public static int MaxSaleItems(float held, float unitsPerItem, int townSilver, float pricePerItem)
    {
        if (held <= 0f || unitsPerItem <= 0f || townSilver <= 0 || pricePerItem <= 0f) return 0;
        int byLoad = (int)MathF.Floor(held / unitsPerItem);
        int bySilver = (int)MathF.Floor(townSilver / pricePerItem);
        return Math.Min(byLoad, bySilver);
    }

    /// <summary>The silver a sale of these items pays, rounded down so a sale never pays more than the trade window would.</summary>
    public static int Payment(float pricePerItem, int items) => items <= 0 || pricePerItem <= 0f ? 0 : (int)MathF.Floor(pricePerItem * items);
}
