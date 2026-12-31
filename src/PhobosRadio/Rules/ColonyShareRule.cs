using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>The figures of the colony's own shares (docs/development/world/stock-market.md, SX21 to SX25), every one the agent's for the owner to tune.</summary>
public sealed class ColonyShareFigures
{
    /// <summary>How many shares the colony is cut into. All of them are its own until it sells some.</summary>
    public int shares = 1000;
    /// <summary>The most of them others may hold (SX21); no limit where holders can rule the colony (SX25).</summary>
    public float mostSold = 0.5f;
    /// <summary>The part of a year's earnings that is shared out among all shares each year (SX22).</summary>
    public float sharedOut = 0.1f;
    /// <summary>The part of the shares from which a town may ask for things (SX24).</summary>
    public float askFrom = 0.1f;
    /// <summary>What a refusal takes off the price for the rest of the year, each time, and at most in all.</summary>
    public float refusedPrice = 0.05f, refusedMost = 0.3f;
    /// <summary>The goodwill a refusal costs, a promise broken costs, and an ask met gains. A payout still owed a quadrum later costs as a refusal does.</summary>
    public int refusedGoodwill = 6, brokenGoodwill = 15, metGoodwill = 8;
    /// <summary>How long a promise not to arm somebody lasts, and how long an ask waits for its answer, in days.</summary>
    public int promiseDays = 15, askDays = 5;
    /// <summary>The worth in silver of the goods a town asks for: by what it is short of, never outside these.</summary>
    public int askLeast = 100, askMost = 500;
    /// <summary>SX25: how many quadrums a breach lasts, and how many times over payouts are owed while it does.</summary>
    public int breachQuadrums = 4;
    public float breachTimes = 2f;
}

/// <summary>One quadrum of the colony's own books: silver taken in and spent in trade, what its goods and buildings were worth at its end, and how many people it lost.</summary>
public readonly record struct ColonyQuadrum(double TakenIn, double Spent, double Goods, int Lost)
{
    public string ToLine() => string.Join(";", new[] { TakenIn, Spent, Goods }.Select(static each => each.ToString("0", CultureInfo.InvariantCulture))) + ";" + Lost.ToString(CultureInfo.InvariantCulture);

    public static ColonyQuadrum? Parse(string? line) =>
        (line ?? "").Split(';') is [{ } taken, { } spent, { } goods, { } lost] && N(taken) is { } a && N(spent) is { } b && N(goods) is { } c && int.TryParse(lost, out int d) ? new ColonyQuadrum(a, b, c, d) : null;

    static double? N(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double read) && double.IsFinite(read) ? read : null;
}

/// <summary>
/// What the colony is worth to those who hold a part of it, game-free (SX22, SX23). Earnings are the average of two honest figures, each never below nothing: silver
/// taken in by trade less silver spent, and the growth of goods and buildings. So spending it all before the count shows as growth, and selling the furniture shows as
/// silver in and growth lost.
/// </summary>
public static class ColonyShareRule
{
    const int QuadrumsAYear = 4;

    /// <summary>A year's earnings from the last kept quadrums; with fewer than four kept, as many fourths as there are, taken to a year. The oldest one given is only where the growth starts from.</summary>
    public static double Earnings(IReadOnlyList<ColonyQuadrum> kept)
    {
        int count = Math.Min(QuadrumsAYear, kept.Count - 1);
        if (count <= 0) return 0;
        double trade = 0;
        for (int i = kept.Count - count; i < kept.Count; i++) trade += kept[i].TakenIn - kept[i].Spent;
        double growth = kept[kept.Count - 1].Goods - kept[kept.Count - 1 - count].Goods;
        return (Math.Max(0, trade) + Math.Max(0, growth)) / 2.0 * QuadrumsAYear / count;
    }

    /// <summary>What it earned in its last quadrum alone, by the same two figures.</summary>
    public static double LastEarned(IReadOnlyList<ColonyQuadrum> kept, int back = 0)
    {
        int at = kept.Count - 1 - back;
        return at < 1 ? 0 : (Math.Max(0, kept[at].TakenIn - kept[at].Spent) + Math.Max(0, kept[at].Goods - kept[at - 1].Goods)) / 2.0;
    }

    /// <summary>One share's price: what a year's shared-out earnings are worth at the payout a holder expects, less what refusals have taken off.</summary>
    public static double Price(double yearly, float refused, ColonyShareFigures f, ShareFigures market) =>
        Math.Max(0, yearly) * f.sharedOut / Math.Max(0.001f, market.payoutYearly) / Math.Max(1, f.shares) * (1.0 - Math.Clamp(refused, 0f, f.refusedMost));

    /// <summary>
    /// What a quadrum owes the holders of so many shares: their part of a fourth of the year's shared-out earnings, and never more than their part of the silver the colony
    /// really took in that quadrum. Doubled in breach, still inside that limit.
    /// </summary>
    public static double Due(int held, double yearly, double takenIn, bool breach, ColonyShareFigures f)
    {
        double part = Math.Clamp(held / (double)Math.Max(1, f.shares), 0.0, 1.0);
        return Math.Min(part * Math.Max(0, yearly) * f.sharedOut / QuadrumsAYear * (breach ? f.breachTimes : 1f), part * Math.Max(0, takenIn));
    }

    /// <summary>How many shares the colony may still sell.</summary>
    public static int MaySell(int sold, bool ruled, ColonyShareFigures f) => Math.Max(0, (ruled ? f.shares : (int)(f.shares * f.mostSold)) - sold);

    /// <summary>How many shares somebody with this much silver to spare can buy.</summary>
    public static int CanBuy(double silver, double price) => price <= 0 || silver <= 0 ? 0 : (int)Math.Min(1_000_000, Math.Floor(silver / price + 1e-6));

    /// <summary>Whether a holder would sell back to the colony (SX23): in hard times always, and else only for at least what they paid.</summary>
    public static bool WouldSell(double price, double paidEach, bool hardTimes) => hardTimes || price >= paidEach - 1e-6;

    /// <summary>Whether more than half the colony is in other hands (SX25).</summary>
    public static bool Ruled(int sold, ColonyShareFigures f) => sold * 2 > f.shares;
}

/// <summary>What a holder asks for (SX24). Saved by number: never renumber one.</summary>
public enum HolderAsk
{
    /// <summary>Sell us these goods first, at a fair price.</summary>
    Goods = 0,
    /// <summary>Sell no weapons to those we are at war with.</summary>
    NoArms = 1,
    /// <summary>We were struck: send medicine.</summary>
    Help = 2,
}
