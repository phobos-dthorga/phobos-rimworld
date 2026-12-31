using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>The share market's figures (docs/development/world/stock-market.md, SX2 to SX7 and SX13), every one the agent's for the owner to tune.</summary>
public sealed class ShareFigures
{
    /// <summary>The part of its usual output a town lives on: what it makes above this is left over for its holders (SX2).</summary>
    public float livingShare = 0.8f;
    /// <summary>What a share is priced to pay in a year, as a part of its price (SX2): four quadrums' leftovers over this is what the whole town is worth.</summary>
    public float payoutYearly = 0.04f;
    /// <summary>What every share costs on the day it is first counted.</summary>
    public float startPrice = 10f;
    /// <summary>What the exchange takes of a buying and of a selling (SX7).</summary>
    public float buyCost = 0.05f, sellCost = 0.05f;
    /// <summary>The most silver the colony may have paid into one town's shares, and into one faction's papers (SX7).</summary>
    public int mostTown = 1000, mostPapers = 5000;
    /// <summary>How far an exchange's reach goes, in world tiles (SX6).</summary>
    public int exchangeTiles = 40;
    /// <summary>How many quadrums of prices a town's and a faction's graph keeps.</summary>
    public int keepPrices = 24;
    /// <summary>What a town that lets you leave pays of the price, and what a damaged new owner honours (SX12).</summary>
    public float leavingShare = 0.5f, halfHonoured = 0.5f;
    /// <summary>The damage of a town in its last quadrum above which its new owners may honour only half.</summary>
    public float badlyDamaged = 0.35f;
    /// <summary>How many quadrums after a conquest its new owners honour the shares where no storyteller decided (SX13).</summary>
    public int honourAfterQuadrums = 4;
    /// <summary>How long an order waits for the town to have silver before it is given up, in days.</summary>
    public int orderDays = 30;
    /// <summary>How long a price move counts as news on the tape, in days.</summary>
    public int newsDays = 5;
}

/// <summary>
/// What a share in a town is worth, game-free (stock-market.md, SX2 and SX3). <b>No dice</b>: a price is what the town had left over in its last four
/// quadrums, at the payout a holder expects, and public news takes off what the economy's own figures say that event costs.
/// </summary>
public static class ShareRule
{
    public const int QuadrumsAYear = 4;

    /// <summary>What a town had left over in a quadrum: its output, less what it lives on out of its usual; never below nothing.</summary>
    public static double Leftover(double output, double usual, ShareFigures f) => Math.Max(0.0, output - f.livingShare * Math.Max(0.0, usual));

    /// <summary>A year's leftovers from the last kept quadrums: their sum over four, or, with fewer kept, their average taken four times.</summary>
    public static double Yearly(IReadOnlyList<double> leftovers)
    {
        int count = Math.Min(QuadrumsAYear, leftovers.Count);
        if (count == 0) return 0.0;
        double sum = 0;
        for (int i = leftovers.Count - count; i < leftovers.Count; i++) sum += leftovers[i];
        return sum * QuadrumsAYear / count;
    }

    /// <summary>What all of a town's shares are worth together, in silver: a year's leftovers, less what public news took since, at the yearly payout.</summary>
    public static double Worth(double yearly, double newsLoss, ShareFigures f) => Math.Max(0.0, yearly - Math.Max(0.0, newsLoss)) / Math.Max(0.001f, f.payoutYearly);

    /// <summary>
    /// What public news of this quadrum takes off a year's leftovers (SX3), in silver: the damage by the economy's own figures off its usual output, but
    /// never more than a quadrum has to spare, since the turn then puts in the true sum.
    /// </summary>
    public static double NewsLoss(double damage, double usual, ShareFigures f) =>
        Math.Min(Math.Clamp(damage, 0.0, 1.0) * Math.Max(0.0, usual), Math.Max(0.0, 1.0 - f.livingShare) * Math.Max(0.0, usual));

    /// <summary>How many shares a town is cut into when first counted, so that each costs the starting price; 0 while it has nothing left over.</summary>
    public static double Shares(double worth, ShareFigures f) => worth > 0 ? worth / Math.Max(0.01f, f.startPrice) : 0.0;

    public static double Price(double worth, double shares) => shares > 0 ? Math.Max(0.0, worth) / shares : 0.0;

    /// <summary>What a number of shares costs to buy, the exchange's part with it, in whole silver rounded up.</summary>
    public static int CostToBuy(int count, double price, ShareFigures f) => count <= 0 ? 0 : (int)Math.Ceiling(count * price * (1.0 + f.buyCost) - 1e-6);

    /// <summary>What a number of shares brings when sold, the exchange's part taken off, in whole silver rounded down.</summary>
    public static int FromSelling(int count, double price, ShareFigures f) => count <= 0 ? 0 : (int)Math.Floor(count * price * (1.0 - f.sellCost) + 1e-6);

    /// <summary>How many whole shares this much silver buys, the exchange's part with it.</summary>
    public static int CanBuy(double silver, double price, ShareFigures f) =>
        price <= 0 || silver <= 0 ? 0 : (int)Math.Min(1_000_000, Math.Floor(silver / (price * (1.0 + f.buyCost)) + 1e-6));

    /// <summary>How many of these shares a town with this much silver to pay can buy back.</summary>
    public static int CanPayFor(int count, double price, double silver, ShareFigures f)
    {
        double each = price * (1.0 - f.sellCost);
        if (count <= 0) return 0;
        return each <= 0 ? count : (int)Math.Min(count, Math.Floor(Math.Max(0.0, silver) / each + 1e-6));
    }

    /// <summary>A quadrum's payout on a number of shares (SX8): their part of what the town had left over.</summary>
    public static double Payout(double held, double leftover, double shares) => shares > 0 ? Math.Max(0.0, leftover) * Math.Clamp(held / shares, 0.0, 1.0) : 0.0;

    /// <summary>The leftovers of each kept output, so a market opened in an old game has a past: each against the usual of the outputs before it.</summary>
    public static List<double> LeftoversOf(IReadOnlyList<double> outputs, EconomyFigures economy, ShareFigures f)
    {
        var all = new List<double>();
        for (int i = 0; i < outputs.Count; i++)
            all.Add(Leftover(outputs[i], i == 0 ? outputs[0] : EconomyRule.Trend(outputs.Take(i).ToList(), economy), f));
        return all;
    }
}

/// <summary>
/// One town's shares as the market keeps them (SX2, SX4): how many there are, what the town had left over in its last quadrums, and one price a quadrum
/// for its graph, each with what moved it. A faction's papers are the sum of its towns' and keep only prices. Saved as one readable line.
/// </summary>
public sealed class ShareListing
{
    /// <summary>"t" and a town's id, or "f" and a faction's.</summary>
    public string key = "";
    /// <summary>How many shares there are; 0 until it first has anything left over.</summary>
    public double shares;
    /// <summary>What was left over in each of the last quadrums, newest last (eight at most, for its page).</summary>
    public readonly List<double> leftovers = new();
    /// <summary>The price as each quadrum turned, newest last, and what mostly moved the town's output then (an <see cref="EconomyCause"/>).</summary>
    public readonly List<double> prices = new();
    public readonly List<int> causes = new();

    public const int KeepLeftovers = 8;

    public double Leftover => leftovers.Count > 0 ? leftovers[leftovers.Count - 1] : 0.0;

    public double Last => prices.Count > 0 ? prices[prices.Count - 1] : 0.0;

    /// <summary>Its worth now, in silver, with this quadrum's public news taken off.</summary>
    public double Worth(double newsLoss, ShareFigures f) => ShareRule.Worth(ShareRule.Yearly(leftovers), newsLoss, f);

    /// <summary>A town's quadrum turned: what it had left over joins the list, and its price is written down.</summary>
    public void Turn(double output, double usual, int cause, ShareFigures f)
    {
        leftovers.Add(ShareRule.Leftover(output, usual, f));
        while (leftovers.Count > KeepLeftovers) leftovers.RemoveAt(0);
        Write(Worth(0, f), cause, f);
    }

    /// <summary>Writes a price down for a worth, cutting the shares first where there were none yet.</summary>
    public void Write(double worth, int cause, ShareFigures f)
    {
        if (shares <= 0) shares = ShareRule.Shares(worth, f);
        prices.Add(ShareRule.Price(worth, shares));
        causes.Add(cause);
        while (prices.Count > Math.Max(2, f.keepPrices)) prices.RemoveAt(0);
        while (causes.Count > prices.Count) causes.RemoveAt(0);
    }

    /// <summary>A market opened in a game already under way: the town's kept outputs give it its past prices.</summary>
    public void Open(IReadOnlyList<double> outputs, IReadOnlyList<EconomyCause> why, EconomyFigures economy, ShareFigures f)
    {
        List<double> past = ShareRule.LeftoversOf(outputs, economy, f);
        for (int i = 0; i < past.Count; i++)
        {
            leftovers.Add(past[i]);
            while (leftovers.Count > KeepLeftovers) leftovers.RemoveAt(0);
            int at = i - (past.Count - why.Count);
            Write(Worth(0, f), at >= 0 && at < why.Count ? (int)why[at] : 0, f);
        }
    }

    public string ToLine()
    {
        static string List(IEnumerable<double> all, string shape) => string.Join(",", all.Select(each => each.ToString(shape, CultureInfo.InvariantCulture)));
        return key + "|" + shares.ToString("0.###", CultureInfo.InvariantCulture) + "|" + List(leftovers, "0.#") + "|" + List(prices, "0.##") + "|" + string.Join(",", causes);
    }

    public static ShareListing? Parse(string? line)
    {
        string[] parts = (line ?? "").Split('|');
        if (parts.Length < 5 || parts[0].Length == 0) return null;
        var read = new ShareListing { key = parts[0] };
        if (Number(parts[1]) is { } shares) read.shares = Math.Max(0, shares);
        read.leftovers.AddRange(Numbers(parts[2]));
        read.prices.AddRange(Numbers(parts[3]));
        read.causes.AddRange(Numbers(parts[4]).Select(static each => (int)each));
        while (read.causes.Count > read.prices.Count) read.causes.RemoveAt(0);
        while (read.causes.Count < read.prices.Count) read.causes.Insert(0, 0);
        return read;
    }

    static double? Number(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double read) && double.IsFinite(read) ? read : null;

    static IEnumerable<double> Numbers(string text) => text.Split(',').Select(Number).OfType<double>();
}

/// <summary>Why shares are frozen (SX11). Saved by number: never renumber one.</summary>
public enum ShareFreeze
{
    None = 0,
    /// <summary>The town's faction turned hostile to the colony.</summary>
    Hostile = 1,
    /// <summary>The town is another faction's since the shares were bought.</summary>
    Taken = 2,
}

/// <summary>What may become of frozen shares (SX12). Saved by number: never renumber one.</summary>
public enum ShareFate
{
    /// <summary>Nothing decided: held until peace, or until the new owners honour them (SX13).</summary>
    Held = 0,
    /// <summary>The faction lets the colony leave at half the price.</summary>
    MayLeave = 1,
    /// <summary>Taken for good.</summary>
    Seized = 2,
    HonouredFull = 3,
    HonouredHalf = 4,
    StruckOut = 5,
}

/// <summary>The facts a fate stands on, read from the game when a storyteller asks (SX12).</summary>
/// <param name="Hostile">Whether whoever has the town now is the colony's enemy.</param>
/// <param name="Raider">Whether they live by raiding.</param>
/// <param name="CanPay">Whether the faction has a town with silver to pay a leaver, where the colony has an account that works.</param>
/// <param name="Blood">Whether the colony attacked them first or killed their people.</param>
/// <param name="Damage">The town's damage in its last quadrum, 0 to 1, by the economy's own figures.</param>
/// <param name="VaultShort">Whether the town holds less silver than the shares are worth.</param>
public readonly record struct FateFacts(ShareFreeze Freeze, ShareFate Now, bool Hostile, bool Raider, bool CanPay, bool Blood, double Damage, bool VaultShort);

/// <summary>Which fates the facts allow (SX12), and what happens where no storyteller picked one (SX13). It never says which comes, nor when.</summary>
public static class ShareFates
{
    public static bool Possible(ShareFate fate, FateFacts facts, ShareFigures f) => facts.Now == ShareFate.Held && fate switch
    {
        ShareFate.MayLeave => facts.Freeze == ShareFreeze.Hostile && facts.Hostile && facts.CanPay && !facts.Blood,
        ShareFate.Seized => facts.Freeze == ShareFreeze.Hostile && facts.Hostile && facts.Blood,
        ShareFate.HonouredFull => facts.Freeze == ShareFreeze.Taken && !facts.Hostile,
        ShareFate.HonouredHalf => facts.Freeze == ShareFreeze.Taken && !facts.Hostile && (facts.Damage >= f.badlyDamaged || facts.VaultShort),
        ShareFate.StruckOut => facts.Freeze == ShareFreeze.Taken && (facts.Hostile || facts.Raider),
        _ => false,
    };

    /// <summary>What a frozen holding comes to by itself today: peace, or a year under owners who are no enemy, thaws it; else null.</summary>
    public static ShareFate? ByItself(FateFacts facts, int quadrumsFrozen, ShareFigures f) => facts.Freeze switch
    {
        ShareFreeze.Hostile when !facts.Hostile => ShareFate.HonouredFull,
        ShareFreeze.Taken when !facts.Hostile && quadrumsFrozen >= f.honourAfterQuadrums => ShareFate.HonouredFull,
        _ => null,
    };
}
