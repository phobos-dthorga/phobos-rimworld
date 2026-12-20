using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// One town as a game hands it to world industry's quadrum pass (Framework 0.772.0; docs/development/world-industry.md, IN11 to IN17): where it is, whose,
/// and the figures the living economy already keeps. Amounts are silver a quadrum.
/// </summary>
public sealed class IndustryTownFacts
{
    public string Key = "", Faction = "";
    /// <summary>The town's place in tiles (see <see cref="IndustryTown"/>).</summary>
    public double X, Y, Z;
    /// <summary>Its output of the quadrum just closed, its people, its size as a rank (0 a village to 3 a city) and its faction's tech level as a number.</summary>
    public double Output;
    public int People, Place, Tech;
    /// <summary>The ground's factor by family, in the families' order (<see cref="GoodsTownRule.GroundFactors"/>); null where the ground is not known yet.</summary>
    public IReadOnlyList<double>? Ground;
}

/// <summary>What one town's sums came to in a pass (Framework 0.772.0): by family, in the families' order, silver a quadrum, with the change from its usual.</summary>
public sealed class IndustryTownSums
{
    public double[] Makes = Array.Empty<double>(), Needs = Array.Empty<double>(), Met = Array.Empty<double>(), Change = Array.Empty<double>();
    /// <summary>What is at hand by family: made, and brought by its deals in force less what a seller fell short (Framework 0.779.0; the price table reads it).</summary>
    public double[] Has = Array.Empty<double>();
    /// <summary>
    /// What its deals in force bring by family, in silver (made left out), the share of each need that is, and its change from the town's usual share
    /// brought (slice 2, piece 6; Framework 0.783.0): what <see cref="IndustryWorld.Felt"/> turns into fortunes.
    /// </summary>
    public double[] Brought = Array.Empty<double>(), BroughtShare = Array.Empty<double>(), BroughtChange = Array.Empty<double>();
    /// <summary>The output the sums were made from (the quadrum just closed), which a felt change is held to a share of.</summary>
    public double Output;
    /// <summary>Whether the usual learnt from this quadrum: false while the town's ground is not known, so a town's first figures never count as a change.</summary>
    public bool Learnt;
    /// <summary>Kilograms a quadrum its deals in force bring it, by family key.</summary>
    public Dictionary<string, double> Covered = new(StringComparer.Ordinal);
}

/// <summary>
/// World industry's whole "watch only" pass, game-free (Framework 0.772.0; IN10 to IN17, IN20 to IN22): every town's goods made and lacked, its usual
/// (IN13), its partners (IN17), the deals settled (IN16) and delivered (IN21, IN22). A game runs its four steps on hours of its own, and keeps
/// <see cref="Usual"/> and <see cref="Deals"/> in its save; the rest is worked out again. <b>Nothing here moves a price, a verdict, stock or a trip</b>:
/// a later slice feeds its answers to the living economy.
/// </summary>
public sealed class IndustryWorld
{
    public readonly IndustryPartners Partners = new();
    public readonly IndustryDeals Deals = new();
    /// <summary>Each town's usual share met, by its key: saved.</summary>
    public readonly Dictionary<string, GoodsUsual> Usual = new(StringComparer.Ordinal);
    /// <summary>Each town's usual share brought by its deals, by its key (slice 2, piece 6; Framework 0.783.0): saved. Only its change is felt.</summary>
    public readonly Dictionary<string, GoodsUsual> BroughtUsual = new(StringComparer.Ordinal);
    /// <summary>The towns as the last pass summed them, and their sums by key: not saved.</summary>
    public List<IndustryTown> Towns { get; private set; } = new();
    public Dictionary<string, IndustryTownSums> Sums { get; private set; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Step 1: every town's makes and needs (IN11, IN12), the shortages passed on that fall due this quadrum added to their buyers' lack (IN22), its share
    /// met against its usual (IN13: the first quadrum only sets the usual; <paramref name="learn"/> false sums a quadrum again without learning), and its
    /// spare, lack and own price in kilograms for the deals. What its deals in
    /// force bring counts as at hand, less what a seller fell short. A family with no worth a kilogram is summed but has no spare or lack.
    /// </summary>
    public void SumTowns(IReadOnlyList<IndustryTownFacts> facts, IReadOnlyList<GoodsFamilyFigures> families, IReadOnlyDictionary<string, double> worthPerKg,
        int quadrum, GoodsTownFigures f, bool learn = true)
    {
        var arriving = new Dictionary<(string, string), double>();
        foreach (IndustryShortfall due in Deals.Arriving(quadrum)) Add(arriving, (due.Buyer, due.Family), due.Kilograms);
        var covered = new Dictionary<string, Dictionary<string, double>>(StringComparer.Ordinal);
        foreach (IndustryDeal deal in Deals.Deals)
        {
            if (!covered.TryGetValue(deal.buyer, out var of)) covered[deal.buyer] = of = new Dictionary<string, double>(StringComparer.Ordinal);
            of[deal.family] = (of.TryGetValue(deal.family, out double had) ? had : 0.0) + deal.kilograms;
        }

        var towns = new List<IndustryTown>(facts.Count);
        var sums = new Dictionary<string, IndustryTownSums>(facts.Count, StringComparer.Ordinal);
        int n = families.Count;
        foreach (IndustryTownFacts town in facts)
        {
            double[] makes = GoodsTownRule.Makes(town.Output, town.Place, town.Tech, families, f, town.Ground);
            double[] needs = GoodsTownRule.Needs(town.People, town.Tech, families, f);
            var sum = new IndustryTownSums { Makes = makes, Needs = needs, Output = Math.Max(0.0, town.Output) };
            if (covered.TryGetValue(town.Key, out var brought)) sum.Covered = brought;
            var made = new IndustryTown { key = town.Key, faction = town.Faction, x = town.X, y = town.Y, z = town.Z };
            var has = new double[n];
            var fromDeals = new double[n];
            for (int i = 0; i < n; i++)
            {
                string family = families[i].Key;
                double worth = worthPerKg.TryGetValue(family, out double w) && w > 0.0 ? w : 0.0;
                double late = arriving.TryGetValue((town.Key, family), out double kg) ? kg : 0.0;
                double dealt = sum.Covered.TryGetValue(family, out double c) ? c : 0.0;
                fromDeals[i] = Math.Max(0.0, dealt - late) * worth;
                has[i] = makes[i] + fromDeals[i];
                made.price[family] = GoodsTownRule.PriceShare(makes[i], needs[i], f);
                if (worth <= 0.0) continue;
                double spare = (makes[i] - needs[i]) / worth;
                if (spare > 0.0) made.spare[family] = spare;
                double lack = Math.Max(0.0, -spare) + late;
                if (lack > 0.0) made.shortOf[family] = lack;
            }
            sum.Has = has;
            sum.Met = GoodsTownRule.Met(has, needs);
            sum.Brought = fromDeals;
            sum.BroughtShare = GoodsTownRule.BroughtShare(fromDeals, needs);
            sum.Learnt = learn && town.Ground != null;
            if (sum.Learnt)
            {
                if (!Usual.TryGetValue(town.Key, out GoodsUsual? usual)) Usual[town.Key] = usual = new GoodsUsual();
                sum.Change = usual.Turn(families, sum.Met, f);
                if (!BroughtUsual.TryGetValue(town.Key, out GoodsUsual? broughtUsual)) BroughtUsual[town.Key] = broughtUsual = new GoodsUsual();
                sum.BroughtChange = broughtUsual.Turn(families, sum.BroughtShare, fromDeals.Select(static b => b > 0.0).ToArray(), f);
            }
            else (sum.Change, sum.BroughtChange) = (new double[n], new double[n]);
            towns.Add(made);
            sums[town.Key] = sum;
        }
        // A town no longer summed (fallen, or no longer counted) has no usual to keep.
        foreach (string gone in Usual.Keys.Where(key => !sums.ContainsKey(key)).ToList()) Usual.Remove(gone);
        foreach (string gone in BroughtUsual.Keys.Where(key => !sums.ContainsKey(key)).ToList()) BroughtUsual.Remove(gone);
        (Towns, Sums) = (towns, sums);
    }

    /// <summary>Step 2: the partner lists (IN17), rebuilt only when the towns or the factions' relations have changed; <paramref name="way"/> is asked only then.</summary>
    public bool UpdatePartners(Func<string, string, bool> hostile, Func<string, string, CarriageWay>? way, int relations, IndustryDealFigures f) =>
        Partners.Update(Towns, hostile, way, relations, f);

    /// <summary>Step 3: the quadrum's settling (IN16).</summary>
    public IndustrySettled Settle(IReadOnlyDictionary<string, double> worthPerKg, int quadrum, IndustryDealFigures f) =>
        Deals.Settle(Towns, Partners, worthPerKg, quadrum, f);

    /// <summary>
    /// Step 3 within a reach (Framework 0.779.0, IN18): deals with a town beyond it end first, told once by the game, and their towns take this quadrum as
    /// their usual (their usual is learnt afresh, so the end counts as no change); then the settling, among towns in reach only. Everywhere is the plain
    /// <see cref="Settle(IReadOnlyDictionary{string, double}, int, IndustryDealFigures)"/>.
    /// </summary>
    public (IndustrySettled Settled, List<IndustryDeal> Ended) Settle(IReadOnlyDictionary<string, double> worthPerKg, int quadrum, IndustryDealFigures f,
        IndustryReach reach, Func<string, bool> nearYou)
    {
        if (reach == IndustryReach.Everywhere) return (Settle(worthPerKg, quadrum, f), new List<IndustryDeal>());
        Func<string, bool> inReach = reach == IndustryReach.Off ? static _ => false : nearYou;
        List<IndustryDeal> ended = Deals.EndOutside(inReach);
        foreach (IndustryDeal deal in ended)
        {
            Usual.Remove(deal.buyer);
            Usual.Remove(deal.seller);
            BroughtUsual.Remove(deal.buyer);
            BroughtUsual.Remove(deal.seller);
        }
        return (Deals.Settle(Towns, Partners, worthPerKg, quadrum, f, inReach), ended);
    }

    /// <summary>Step 4: the quadrum's deliveries (IN21, IN22): broken deals with their reasons, and shortages passed on to next quadrum.</summary>
    public IndustryDelivered Deliver(Func<string, string, bool> hostile, Func<string, string, bool>? embargo, int quadrum, EconomyFigures economy,
        IndustryDealFigures f)
    {
        IndustryDelivered delivered = Deals.Deliver(Towns, hostile, embargo, quadrum, economy, f);
        (BrokenBefore, brokenLast) = (brokenLast, delivered.broken);
        return delivered;
    }

    /// <summary>
    /// The deals the deliveries before this quadrum's broke (slice 2, piece 6): a deal broken at one quadrum's deliveries is missed at the next quadrum's
    /// sums, so that is when it is felt, and <see cref="Felt"/> names it from here. Not saved: after a load, one quadrum's lack is told without its deal.
    /// </summary>
    public List<(IndustryDeal Deal, DealBreak Reason)> BrokenBefore { get; private set; } = new();
    List<(IndustryDeal Deal, DealBreak Reason)> brokenLast = new();

    /// <summary>The deals the last deliveries broke, with their reasons (slice 2, piece 5: a weekly run ends with its deal). Not saved, as <see cref="BrokenBefore"/>.</summary>
    public IReadOnlyList<(IndustryDeal Deal, DealBreak Reason)> BrokenLast => brokenLast;

    /// <summary>Each town's price factors by family (slice 2, piece 1; Framework 0.779.0): saved. Shown, not used, until piece 2.</summary>
    public readonly GoodsPriceTable Prices = new();

    /// <summary>After the deliveries: every summed town's prices a third of the way to its own goods' target (<see cref="GoodsPriceTable.Update"/>).</summary>
    public void UpdatePrices(IReadOnlyList<GoodsFamilyFigures> families, GoodsPriceSpan span) => Prices.Update(Sums, families, span);

    /// <summary>
    /// Deals felt in towns' fortunes (slice 2, piece 6, IN18, IN22; Framework 0.783.0), after the deliveries: for every summed town, the silver its deals
    /// brought above or below its usual (<see cref="GoodsTownRule.OutputChange"/>), the family that moved it most, and for a lack the town whose deal broke
    /// or fell short; and each deal's worth a quadrum to both its towns, so a game counts deal partners as trading partners for the economy's spill (EC4)
    /// without adding the deals' worth as trade. Reads the sums and the book only: what it answers is applied by the game's economy and the replay alike
    /// (<see cref="IndustryTownFelt.ApplyTo"/>).
    /// </summary>
    public Dictionary<string, IndustryTownFelt> Felt(IReadOnlyList<GoodsFamilyFigures> families, IReadOnlyDictionary<string, double> worthPerKg,
        GoodsTownFigures f)
    {
        var felt = new Dictionary<string, IndustryTownFelt>(Sums.Count, StringComparer.Ordinal);
        foreach (KeyValuePair<string, IndustryTownSums> each in Sums)
        {
            GoodsFelt change = GoodsTownRule.OutputChange(each.Value.BroughtChange, each.Value.Needs, each.Value.Output, f);
            var town = new IndustryTownFelt { Silver = change.Silver, Family = change.Family >= 0 && change.Family < families.Count ? families[change.Family].Key : "" };
            if (town.Silver < 0.0 && town.Family.Length > 0) (town.From, town.Broke) = Why(each.Key, town.Family);
            felt[each.Key] = town;
        }
        foreach (IndustryDeal deal in Deals.Deals)
        {
            double worth = worthPerKg.TryGetValue(deal.family, out double w) && w > 0.0 ? deal.kilograms * w : 0.0;
            if (worth <= 0.0 || !felt.TryGetValue(deal.buyer, out IndustryTownFelt? buyer) || !felt.TryGetValue(deal.seller, out IndustryTownFelt? seller)) continue;
            Add(buyer.Partners, deal.seller, worth);
            Add(seller.Partners, deal.buyer, worth);
        }
        return felt;
    }

    /// <summary>Why a town lacks a family: the seller of a deal of it the last deliveries broke (<see cref="BrokenBefore"/>), with the reason; else a seller
    /// in force that fell short; else none.</summary>
    (string From, DealBreak? Broke) Why(string buyer, string family)
    {
        foreach ((IndustryDeal deal, DealBreak reason) in BrokenBefore)
            if (deal.buyer == buyer && deal.family == family) return (deal.seller, reason);
        foreach (IndustryDeal deal in Deals.Deals)
            if (deal.buyer == buyer && deal.family == family && deal.failures > 0) return (deal.seller, null);
        return ("", null);
    }

    static void Add<TKey>(Dictionary<TKey, double> to, TKey key, double amount) where TKey : notnull =>
        to[key] = (to.TryGetValue(key, out double had) ? had : 0.0) + amount;
}

/// <summary>
/// What a town's deals did to its fortunes in a quadrum (slice 2, piece 6; Framework 0.783.0), from <see cref="IndustryWorld.Felt"/>: silver for its next
/// output (below 0 a lack), the family that moved it most, and, for a lack, the town whose deal broke (<see cref="Broke"/> its reason) or fell short;
/// and its deal partners by key with each deal's worth a quadrum.
/// </summary>
public sealed class IndustryTownFelt
{
    public double Silver;
    public string Family = "", From = "";
    public DealBreak? Broke;
    public readonly Dictionary<string, double> Partners = new(StringComparer.Ordinal);

    /// <summary>
    /// The one way what was felt reaches a town's fortunes, for the game's economy and the replay alike (<see cref="EconomyPlace.Feel"/>): town keys
    /// become the economy's ids through <paramref name="idOf"/> (null for a town it does not count).
    /// </summary>
    public void ApplyTo(EconomyPlace place, Func<string, int?> idOf) =>
        place.Feel(Silver, Family, From.Length > 0 && idOf(From) is int from ? from : -1, Broke is { } broke ? (int)broke : -1,
            Partners.Select(p => (Id: idOf(p.Key) ?? -1, Silver: p.Value)).Where(static p => p.Id >= 0).ToList());
}

/// <summary>
/// World industry's deals book as saved lines (Framework 0.772.0): one line a deal and one a shortage passed on, fields split by '|', figures invariant. A
/// line that does not read is passed over, so a damaged line costs only itself.
/// </summary>
public static class IndustryDealLines
{
    static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static string Line(IndustryDeal d) => string.Join("|", d.buyer, d.seller, d.family, d.buyerFaction, d.sellerFaction,
        d.kilograms.ToString("R", Invariant), d.landedPerKg.ToString("R", Invariant), d.tiles.ToString("R", Invariant), d.way.ToString(),
        d.from.ToString(Invariant), d.until.ToString(Invariant), d.failures.ToString(Invariant));

    public static IndustryDeal? Deal(string? line)
    {
        string[] f = (line ?? "").Split('|');
        if (f.Length < 12 || !Number(f[5], out double kg) || !Number(f[6], out double landed) || !Number(f[7], out double tiles)
            || !Enum.TryParse(f[8], out CarriageWay way) || !int.TryParse(f[9], NumberStyles.Integer, Invariant, out int from)
            || !int.TryParse(f[10], NumberStyles.Integer, Invariant, out int until) || !int.TryParse(f[11], NumberStyles.Integer, Invariant, out int failures))
            return null;
        return new IndustryDeal
        {
            buyer = f[0], seller = f[1], family = f[2], buyerFaction = f[3], sellerFaction = f[4], kilograms = kg, landedPerKg = landed, tiles = tiles,
            way = way, from = from, until = until, failures = failures,
        };
    }

    public static string Line(IndustryShortfall s) => string.Join("|", s.Buyer, s.Family, s.Kilograms.ToString("R", Invariant), s.Due.ToString(Invariant));

    public static IndustryShortfall? Shortfall(string? line)
    {
        string[] f = (line ?? "").Split('|');
        if (f.Length < 4 || !Number(f[2], out double kg) || !int.TryParse(f[3], NumberStyles.Integer, Invariant, out int due)) return null;
        return new IndustryShortfall(f[0], f[1], kg, due);
    }

    static bool Number(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, Invariant, out value) && !double.IsNaN(value) && !double.IsInfinity(value);
}
