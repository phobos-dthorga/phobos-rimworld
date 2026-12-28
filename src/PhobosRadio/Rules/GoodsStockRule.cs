using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much of each family a trader stocks, and how much silver it holds (world industry slice 2, piece 3, EC9; Framework 0.816.0), game-free.
/// <b>Stock and silver follow the price-strength setting</b> (the owner's card <c>wi2-stock-spread</c>): half to one and a half times at Ordinary, the
/// game's own at None.
/// <para><b>A family's count follows the town's price for it, not its raw goods</b> [O, the owner's "I agree with your leans", 20 Dec 2026]: a
/// town short of a family (dear) stocks fewer of it, one with plenty (cheap) more, by how far the price stands towards its span's end. Since a
/// price enters a third of the way a quadrum, stock enters the same way, and adding the mod moves nothing at once (IN13), where the raw goods would have
/// moved it on the first restock.</para>
/// <para><b>Silver follows the town's output against its trend</b>, the living economy's own gap: a poor town has less to buy with.</para>
/// <para><b>Never below one of a line that had some</b>, so no mod's added goods vanish.</para>
/// </summary>
public static class GoodsStockRule
{
    /// <summary>The fewest of a line that had any: one.</summary>
    public const int Floor = 1;

    /// <summary>
    /// How far silver moves for each share its town's output stands from its trend [O, the owner's "I agree with your leans", 20 Dec 2026]: 5,
    /// so a town 10 in 100 below its trend holds half its silver at Ordinary, and one 10 in 100 above it one and a half times. The living
    /// economy's hard-times line is 0.077 below.
    /// </summary>
    public const double SilverPerGap = 5.0;

    /// <summary>
    /// A setting's stock span [O: Ordinary the owner's half to one and a half; the other steps the agent's, agreed in "I agree with your leans",
    /// 20 Dec 2026]: <see cref="GoodsPriceSpan.Down"/> how far below 1 a count or silver may go (fewer),
    /// <see cref="GoodsPriceSpan.Up"/> how far above (more).
    /// </summary>
    public static GoodsPriceSpan Span(GoodsPriceStrength strength) => strength switch
    {
        GoodsPriceStrength.None => new GoodsPriceSpan(0.0, 0.0),
        GoodsPriceStrength.Gentle => new GoodsPriceSpan(0.25, 0.25),
        GoodsPriceStrength.Wide => new GoodsPriceSpan(0.65, 1.0),
        _ => new GoodsPriceSpan(0.5, 0.5),
    };

    /// <summary>
    /// The factor a family's counts take from its town's price for it: 1 at a price of 1; towards 1 less <paramref name="stock"/>'s Down as the price
    /// nears its span's dear end (<paramref name="prices"/>' Up), towards 1 plus its Up as it nears the cheap end.
    /// </summary>
    public static double CountFactor(double price, GoodsPriceSpan prices, GoodsPriceSpan stock)
    {
        if (double.IsNaN(price) || double.IsInfinity(price) || price <= 0.0) return 1.0;
        if (price > 1.0) return 1.0 - Clean(stock.Down, 0.99) * Share(price - 1.0, prices.Up);
        if (price < 1.0) return 1.0 + Clean(stock.Up, 10.0) * Share(1.0 - price, prices.Down);
        return 1.0;
    }

    /// <summary>The factor a trader's silver takes from its town's output against its trend, held to <paramref name="stock"/>'s span.</summary>
    public static double SilverFactor(double output, double trend, GoodsPriceSpan stock)
    {
        if (double.IsNaN(output) || double.IsNaN(trend) || double.IsInfinity(output) || double.IsInfinity(trend)) return 1.0;
        double gap = EconomyRule.Gap(Math.Max(0.0, output), trend);
        return Math.Clamp(1.0 + gap * SilverPerGap, 1.0 - Clean(stock.Down, 0.99), 1.0 + Clean(stock.Up, 10.0));
    }

    /// <summary>A line's count by its factor, rounded, never below <see cref="Floor"/> where it had any; a line with none stays at none.</summary>
    public static int Count(int count, double factor)
    {
        if (count <= 0) return count;
        if (double.IsNaN(factor) || double.IsInfinity(factor) || factor <= 0.0) factor = 1.0;
        double scaled = Math.Round(count * factor, MidpointRounding.AwayFromZero);
        return scaled >= int.MaxValue ? int.MaxValue : Math.Max(Floor, (int)scaled);
    }

    static double Share(double away, double span) => span <= 0.0 || double.IsNaN(span) ? 0.0 : Math.Clamp(away / span, 0.0, 1.0);

    static double Clean(double value, double most) => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : Math.Clamp(value, 0.0, most);
}
