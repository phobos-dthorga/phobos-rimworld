using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// One town as world industry's deals see it (docs/development/world-industry.md, Part C), in plain figures, so the rule needs nothing of the game
/// or of the goods families' own code: a family is only its key. Amounts are kilograms a quadrum. The position is in tiles: a game passes its tile
/// centres scaled by one over the world's average tile size, so the straight line between two is their distance in tiles (close to the game's own
/// spherical distance at 60 tiles; an approximation, labelled so).
/// </summary>
public sealed class IndustryTown
{
    public string key = "", faction = "";
    public double x, y, z;
    /// <summary>Kilograms a quadrum the town has to spare, and lacks, by family key.</summary>
    public Dictionary<string, double> spare = new(), shortOf = new();
    /// <summary>The town's price for a family as a share of its usual worth (1 when not given).</summary>
    public Dictionary<string, double> price = new();
    /// <summary>The town has fallen (destroyed or abandoned): it is nobody's partner and its deals break.</summary>
    public bool fallen;

    public double Spare(string family) => spare.TryGetValue(family, out double v) ? Math.Max(0.0, v) : 0.0;
    public double Short(string family) => shortOf.TryGetValue(family, out double v) ? Math.Max(0.0, v) : 0.0;
    public double PriceShare(string family) => price.TryGetValue(family, out double v) && v > 0.0 ? v : 1.0;
}

/// <summary>World industry's deal figures, every one the agent's proposal [A] for the owner to tune, the record's figures by default.</summary>
public sealed class IndustryDealFigures
{
    /// <summary>Who can be a partner (IN17): the nearest this many towns not hostile, within this many tiles.</summary>
    public int partnerCount = 12;
    public double partnerTiles = 60.0;
    /// <summary>How long a deal runs (IN16): a year of four quadrums.</summary>
    public int dealQuadrums = 4;
    /// <summary>A partner that fails to deliver this many quadrums breaks the deal (IN21).</summary>
    public int failuresToBreak = 2;
    /// <summary>The fixed seed ties fall by (no dice: the same world always settles the same way).</summary>
    public int seed = 0x1D16;
    /// <summary>"Near you only" (Framework 0.779.0): towns within this many tiles of a home, the living region's 30 [A].</summary>
    public double reachTiles = 30.0;
    public CarriageFigures carriage = new();
    /// <summary>How much a party carries (slice 2, piece 4).</summary>
    public GoodsManifestFigures manifest = new();
}

/// <summary>One partner of a town (IN17): who, how far, and the way goods go between them (IN20).</summary>
public readonly record struct IndustryPartner(string Key, double Tiles, CarriageWay Way);

/// <summary>Why a deal broke (IN21). Each is told once: the deal leaves the book with its reason.</summary>
public enum DealBreak
{
    /// <summary>The two towns' factions are at war.</summary>
    War,
    /// <summary>A treaty forbids trade between them.</summary>
    Embargo,
    /// <summary>A town of the deal has fallen or is gone.</summary>
    Fallen,
    /// <summary>A town of the deal has a new owner.</summary>
    Occupied,
    /// <summary>The seller failed to deliver as many quadrums as the figures allow.</summary>
    FailedTwice,
    /// <summary>A town of the deal is beyond how far unseen trade reaches, lowered by the player (Framework 0.779.0): not a fault, told once.</summary>
    OutOfReach,
}

/// <summary>How far unseen trade reaches (world industry slice 2, piece 1, IN18; Framework 0.779.0): the owner made it a setting, the steps are the agent's [A].</summary>
public enum IndustryReach
{
    /// <summary>Deals between any towns.</summary>
    Everywhere,
    /// <summary>Deals only between towns within <see cref="IndustryDealFigures.reachTiles"/> of a home of the player's.</summary>
    NearYou,
    /// <summary>No deals: prices follow each town's own goods alone.</summary>
    Off,
}

/// <summary>A deal (IN16): a buyer takes so many kilograms a quadrum of a family from a seller, at a landed price, for a year.</summary>
public sealed class IndustryDeal
{
    public string buyer = "", seller = "", family = "", buyerFaction = "", sellerFaction = "";
    public double kilograms, landedPerKg, tiles;
    public CarriageWay way;
    /// <summary>The quadrum it was settled in, and the first quadrum it no longer runs.</summary>
    public int from, until;
    public int failures;
}

/// <summary>A shortage passed on (IN22): the buyer of a deal its seller fell short on lacks this much more of the family, from the quadrum due.</summary>
public readonly record struct IndustryShortfall(string Buyer, string Family, double Kilograms, int Due);

/// <summary>What one settling did: the deals made, the deals that ran out their year, the families nobody could price, and how many offers it weighed.</summary>
public sealed class IndustrySettled
{
    public readonly List<IndustryDeal> made = new(), expired = new();
    public readonly SortedSet<string> unpriced = new(StringComparer.Ordinal);
    public int offers;
}

/// <summary>What one quadrum's deliveries did: the deals broken with their reasons, and the shortages they pass on a quadrum late.</summary>
public sealed class IndustryDelivered
{
    public readonly List<(IndustryDeal Deal, DealBreak Reason)> broken = new();
    public readonly List<IndustryShortfall> passedOn = new();
}

/// <summary>
/// Who can be a partner (IN17): each town's nearest not hostile, within the reach, worked out only when the towns or their relations change, then
/// kept. Every pair's distance is worked once (469 towns: 109,746), and each town keeps a short list, never a sort of all the others.
/// </summary>
public sealed class IndustryPartners
{
    readonly Dictionary<string, List<IndustryPartner>> of = new(StringComparer.Ordinal);
    ulong signature;
    bool built;

    /// <summary>How many pair distances the last rebuild worked out.</summary>
    public int DistancesWorked { get; private set; }

    /// <summary>A town's partners, nearest first; none for a town not known.</summary>
    public IReadOnlyList<IndustryPartner> Of(string key) => of.TryGetValue(key, out var list) ? list : Array.Empty<IndustryPartner>();

    /// <summary>
    /// Rebuilds the lists when the towns (their keys, places, owners or fall) or <paramref name="relations"/> have changed since the last call, and
    /// answers whether it did. <paramref name="hostile"/> takes two factions; <paramref name="way"/> two town keys, asked once for each partner kept
    /// (none given: overland). A game bumps <paramref name="relations"/> whenever any two factions' relations change.
    /// </summary>
    public bool Update(IReadOnlyList<IndustryTown> towns, Func<string, string, bool> hostile, Func<string, string, CarriageWay>? way, int relations,
        IndustryDealFigures f)
    {
        ulong sig = Signature(towns, relations, f);
        if (built && sig == signature) return false;
        Build(towns, hostile, way, f);
        (signature, built) = (sig, true);
        return true;
    }

    void Build(IReadOnlyList<IndustryTown> towns, Func<string, string, bool> hostile, Func<string, string, CarriageWay>? way, IndustryDealFigures f)
    {
        of.Clear();
        int n = towns.Count, keep = Math.Max(0, f.partnerCount);
        double reach = Math.Max(0.0, f.partnerTiles), reachSq = reach * reach;
        var best = new List<(double Tiles, uint Tie, int Other)>[n];
        for (int i = 0; i < n; i++) best[i] = new List<(double, uint, int)>(keep + 1);
        int worked = 0;
        for (int i = 0; i < n; i++)
        {
            IndustryTown a = towns[i];
            if (a.fallen) continue;
            for (int j = i + 1; j < n; j++)
            {
                IndustryTown b = towns[j];
                if (b.fallen) continue;
                double dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
                double sq = dx * dx + dy * dy + dz * dz;
                worked++;
                if (sq > reachSq || hostile(a.faction, b.faction)) continue;
                double tiles = Math.Sqrt(sq);
                Offer(best[i], keep, tiles, IndustryDealRule.Tie(f.seed, a.key, b.key, ""), j);
                Offer(best[j], keep, tiles, IndustryDealRule.Tie(f.seed, b.key, a.key, ""), i);
            }
        }
        for (int i = 0; i < n; i++)
        {
            IndustryTown a = towns[i];
            if (a.fallen) continue;
            var list = new List<IndustryPartner>(best[i].Count);
            foreach (var (tiles, _, other) in best[i])
                list.Add(new IndustryPartner(towns[other].key, tiles, way?.Invoke(a.key, towns[other].key) ?? CarriageWay.Overland));
            of[a.key] = list;
        }
        DistancesWorked = worked;
    }

    /// <summary>Keeps the nearest few in order: nearer first, a tie by the seed.</summary>
    static void Offer(List<(double Tiles, uint Tie, int Other)> list, int keep, double tiles, uint tie, int other)
    {
        if (keep == 0) return;
        if (list.Count == keep && !Before(tiles, tie, list[keep - 1].Tiles, list[keep - 1].Tie)) return;
        int at = list.Count;
        while (at > 0 && Before(tiles, tie, list[at - 1].Tiles, list[at - 1].Tie)) at--;
        list.Insert(at, (tiles, tie, other));
        if (list.Count > keep) list.RemoveAt(keep);
    }

    static bool Before(double tiles, uint tie, double otherTiles, uint otherTie) => tiles < otherTiles || (tiles == otherTiles && tie < otherTie);

    static ulong Signature(IReadOnlyList<IndustryTown> towns, int relations, IndustryDealFigures f)
    {
        ulong h = 14695981039346656037UL;
        void Mix(ulong v) { h ^= v; h *= 1099511628211UL; }
        Mix((ulong)relations); Mix((ulong)f.partnerCount); Mix((ulong)BitConverter.DoubleToInt64Bits(f.partnerTiles)); Mix((ulong)towns.Count);
        foreach (IndustryTown t in towns)
        {
            Mix(IndustryDealRule.Tie(0, t.key, t.faction, ""));
            Mix((ulong)BitConverter.DoubleToInt64Bits(t.x)); Mix((ulong)BitConverter.DoubleToInt64Bits(t.y)); Mix((ulong)BitConverter.DoubleToInt64Bits(t.z));
            Mix(t.fallen ? 1UL : 0UL);
        }
        return h;
    }
}

/// <summary>
/// World industry's deals (IN16, IN20 to IN22), the "watch only" slice: game-free sums that move no price and no trip. A town short of a family
/// settles with partners that have it to spare, the cheapest landed price (the seller's price plus carriage) first across the whole world, for a
/// year. No dice: a tie falls by the fixed seed. Deliveries each quadrum break deals for their reasons, and a seller's shortfall passes to its buyers
/// a quadrum late and weaker, by the living economy's own spill rule (EC4, <see cref="EconomyRule.Spill"/>).
/// </summary>
public sealed class IndustryDeals
{
    const double Least = 1e-6;
    readonly List<IndustryDeal> deals = new();
    readonly List<IndustryShortfall> pending = new();

    public IReadOnlyList<IndustryDeal> Deals => deals;

    /// <summary>The shortages passed on and not yet due (Framework 0.772.0), for a game to save beside the deals.</summary>
    public IReadOnlyList<IndustryShortfall> Pending => pending;

    /// <summary>The book back from a save (Framework 0.772.0): what was in it is replaced, deals and shortages as given.</summary>
    public void Restore(IEnumerable<IndustryDeal> book, IEnumerable<IndustryShortfall> due)
    {
        deals.Clear();
        deals.AddRange(book);
        pending.Clear();
        pending.AddRange(due);
    }

    /// <summary>
    /// A quadrum's settling (IN16). Deals whose year is out end first. Then, family by family in key order, every buyer's remaining lack is offered
    /// to its partners' remaining spare where carriage lets the good go that far (IN20), and the offers settle cheapest landed price first, a tie by
    /// the seed. <paramref name="worthPerKg"/> gives each family's usual worth in silver a kilogram; a family without one cannot be carried, and is
    /// named in the answer's unpriced list.
    /// </summary>
    public IndustrySettled Settle(IReadOnlyList<IndustryTown> towns, IndustryPartners partners, IReadOnlyDictionary<string, double> worthPerKg, int quadrum,
        IndustryDealFigures f, Func<string, bool>? inReach = null)
    {
        var done = new IndustrySettled();
        for (int i = deals.Count - 1; i >= 0; i--)
            if (deals[i].until <= quadrum) { done.expired.Insert(0, deals[i]); deals.RemoveAt(i); }

        var byKey = new Dictionary<string, IndustryTown>(towns.Count, StringComparer.Ordinal);
        foreach (IndustryTown t in towns) if (!t.fallen) byKey[t.key] = t;
        var covered = new Dictionary<(string, string), double>();
        var committed = new Dictionary<(string, string), double>();
        foreach (IndustryDeal d in deals)
        {
            Add(covered, (d.buyer, d.family), d.kilograms);
            Add(committed, (d.seller, d.family), d.kilograms);
        }

        var families = new SortedSet<string>(StringComparer.Ordinal);
        foreach (IndustryTown t in byKey.Values)
            foreach (var pair in t.shortOf) if (pair.Value > Least) families.Add(pair.Key);

        var offers = new List<(double Landed, uint Tie, IndustryTown Buyer, IndustryTown Seller, IndustryPartner Partner)>();
        var need = new Dictionary<string, double>(StringComparer.Ordinal);
        var left = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (string family in families)
        {
            if (!worthPerKg.TryGetValue(family, out double worth) || worth <= 0.0) { done.unpriced.Add(family); continue; }
            offers.Clear(); need.Clear(); left.Clear();
            foreach (IndustryTown buyer in towns)
            {
                if (buyer.fallen || inReach != null && !inReach(buyer.key)) continue;
                double lack = buyer.Short(family) - Get(covered, (buyer.key, family));
                if (lack <= Least) continue;
                need[buyer.key] = lack;
                foreach (IndustryPartner p in partners.Of(buyer.key))
                {
                    if (!byKey.TryGetValue(p.Key, out IndustryTown? seller) || inReach != null && !inReach(seller.key)) continue;
                    done.offers++;
                    if (!left.TryGetValue(seller.key, out double has))
                        left[seller.key] = has = seller.Spare(family) - Get(committed, (seller.key, family));
                    if (has <= Least || !CarriageRule.Carries(worth, p.Tiles, p.Way, f.carriage)) continue;
                    double landed = worth * seller.PriceShare(family) + CarriageRule.PerKilogram(p.Tiles, p.Way, f.carriage);
                    offers.Add((landed, IndustryDealRule.Tie(f.seed, buyer.key, seller.key, family), buyer, seller, p));
                }
            }
            offers.Sort((a, b) => a.Landed != b.Landed ? a.Landed.CompareTo(b.Landed) : a.Tie.CompareTo(b.Tie));
            foreach (var o in offers)
            {
                double amount = Math.Min(need[o.Buyer.key], left[o.Seller.key]);
                if (amount <= Least) continue;
                need[o.Buyer.key] -= amount;
                left[o.Seller.key] -= amount;
                var deal = new IndustryDeal
                {
                    buyer = o.Buyer.key, seller = o.Seller.key, family = family, buyerFaction = o.Buyer.faction, sellerFaction = o.Seller.faction,
                    kilograms = amount, landedPerKg = o.Landed, tiles = o.Partner.Tiles, way = o.Partner.Way, from = quadrum,
                    until = quadrum + Math.Max(1, f.dealQuadrums),
                };
                deals.Add(deal);
                done.made.Add(deal);
            }
        }
        return done;
    }

    /// <summary>
    /// A quadrum's deliveries (IN21, IN22). A deal breaks, with its reason, when a town of it has fallen or gone, changed owner, or the two are at war
    /// or under an embargo (<paramref name="embargo"/> may be none). Each seller then delivers its spare to its deals of a family, oldest first; a deal
    /// that gets less counts a failure, and breaks at the figures' count. What a seller fell short passes to each buyer by EC4's spill: the
    /// seller's delivery against its promise, by the buyer's share of the promise, damped by the economy's spill share and never more than the deal.
    /// It is due next quadrum (<see cref="Arriving"/>), so every step down a chain comes a quadrum late and weaker.
    /// </summary>
    public IndustryDelivered Deliver(IReadOnlyList<IndustryTown> towns, Func<string, string, bool> hostile, Func<string, string, bool>? embargo, int quadrum,
        EconomyFigures economy, IndustryDealFigures f)
    {
        var done = new IndustryDelivered();
        var byKey = new Dictionary<string, IndustryTown>(towns.Count, StringComparer.Ordinal);
        foreach (IndustryTown t in towns) byKey[t.key] = t;

        for (int i = 0; i < deals.Count; i++)
        {
            IndustryDeal d = deals[i];
            DealBreak? reason = Broken(d, byKey, hostile, embargo);
            if (reason is DealBreak r) { done.broken.Add((d, r)); deals.RemoveAt(i--); }
        }

        var promised = new Dictionary<(string, string), double>();
        foreach (IndustryDeal d in deals) Add(promised, (d.seller, d.family), d.kilograms);
        var left = new Dictionary<(string, string), double>();
        var delivered = new Dictionary<IndustryDeal, double>();
        foreach (IndustryDeal d in deals)
        {
            var at = (d.seller, d.family);
            if (!left.TryGetValue(at, out double has)) has = byKey[d.seller].Spare(d.family);
            double give = Math.Min(d.kilograms, has);
            left[at] = has - give;
            delivered[d] = give;
        }
        var sent = new Dictionary<(string, string), double>();
        foreach (var pair in delivered) Add(sent, (pair.Key.seller, pair.Key.family), pair.Value);

        for (int i = 0; i < deals.Count; i++)
        {
            IndustryDeal d = deals[i];
            double promise = promised[(d.seller, d.family)];
            double gap = -EconomyRule.Spill(sent[(d.seller, d.family)], promise, d.kilograms / promise, d.kilograms, economy);
            if (gap > Least)
            {
                var due = new IndustryShortfall(d.buyer, d.family, gap, quadrum + 1);
                pending.Add(due);
                done.passedOn.Add(due);
            }
            if (delivered[d] < d.kilograms - Least && ++d.failures >= Math.Max(1, f.failuresToBreak))
            {
                done.broken.Add((d, DealBreak.FailedTwice));
                deals.RemoveAt(i--);
            }
        }
        return done;
    }

    /// <summary>
    /// The deals with a town beyond a lowered reach, ended at the quadrum (Framework 0.779.0, IN18): not a fault, so no failure and no shortage passed on;
    /// the shortages passed on to a buyer beyond reach are dropped with them. Answers the deals ended.
    /// </summary>
    public List<IndustryDeal> EndOutside(Func<string, bool> inReach)
    {
        List<IndustryDeal> ended = End(deal => !inReach(deal.buyer) || !inReach(deal.seller));
        pending.RemoveAll(due => !inReach(due.Buyer));
        return ended;
    }

    /// <summary>Ends the deals named, as no fault: no failure counted and no shortage passed on (Framework 0.860.0). Answers those ended.</summary>
    public List<IndustryDeal> End(Func<IndustryDeal, bool> which)
    {
        var ended = new List<IndustryDeal>();
        for (int i = 0; i < deals.Count; i++)
            if (which(deals[i])) { ended.Add(deals[i]); deals.RemoveAt(i--); }
        return ended;
    }

    /// <summary>The shortages passed on that fall due by this quadrum, taken from the book: a game adds each to its buyer's lack of the family.</summary>
    public List<IndustryShortfall> Arriving(int quadrum)
    {
        var due = new List<IndustryShortfall>();
        for (int i = 0; i < pending.Count; i++)
            if (pending[i].Due <= quadrum) { due.Add(pending[i]); pending.RemoveAt(i--); }
        return due;
    }

    /// <summary>
    /// Shortages from outside the deliveries (slice 2, piece 4): a deal's load lost on the road (<see cref="GoodsManifestRule.Lost"/>), missing at its buyer
    /// from the quadrum each names, as a seller's shortfall is. Answers how many were added.
    /// </summary>
    public int PassOn(IEnumerable<IndustryShortfall> lost)
    {
        int added = 0;
        foreach (IndustryShortfall due in lost)
        {
            if (due.Kilograms <= Least || due.Buyer.Length == 0) continue;
            pending.Add(due);
            added++;
        }
        return added;
    }

    /// <summary>The deals in force between a seller and a buyer, by town key (slice 2, piece 4: what a party between them carries).</summary>
    public List<IndustryDeal> Between(string seller, string buyer) =>
        deals.Where(d => string.Equals(d.seller, seller, StringComparison.Ordinal) && string.Equals(d.buyer, buyer, StringComparison.Ordinal)).ToList();

    static DealBreak? Broken(IndustryDeal d, Dictionary<string, IndustryTown> byKey, Func<string, string, bool> hostile, Func<string, string, bool>? embargo)
    {
        if (!byKey.TryGetValue(d.buyer, out IndustryTown? b) || !byKey.TryGetValue(d.seller, out IndustryTown? s) || b.fallen || s.fallen)
            return DealBreak.Fallen;
        if (!string.Equals(b.faction, d.buyerFaction, StringComparison.Ordinal) || !string.Equals(s.faction, d.sellerFaction, StringComparison.Ordinal))
            return DealBreak.Occupied;
        if (hostile(b.faction, s.faction)) return DealBreak.War;
        if (embargo != null && embargo(b.faction, s.faction)) return DealBreak.Embargo;
        return null;
    }

    static void Add<TKey>(Dictionary<TKey, double> to, TKey key, double amount) where TKey : notnull =>
        to[key] = (to.TryGetValue(key, out double had) ? had : 0.0) + amount;

    static double Get<TKey>(Dictionary<TKey, double> from, TKey key) where TKey : notnull => from.TryGetValue(key, out double v) ? v : 0.0;
}

/// <summary>Helpers shared by the partners and the deals.</summary>
public static class IndustryDealRule
{
    /// <summary>A fixed tie-breaker from the seed and three keys (FNV-1a over their characters): the same everywhere, unlike a string's own hash.</summary>
    public static uint Tie(int seed, string a, string b, string c)
    {
        uint h = 2166136261u ^ (uint)seed;
        h = Mix(Mix(Mix(h, a), b), c);
        return h;
    }

    static uint Mix(uint h, string s)
    {
        foreach (char ch in s) { h ^= ch; h *= 16777619u; }
        h ^= 0xFFu;
        return h * 16777619u;
    }
}
