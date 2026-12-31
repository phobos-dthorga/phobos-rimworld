using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What is known to everybody about a town's shares this week: something public that moved them between two turns (SX3).</summary>
public readonly record struct MarketNews(string Key, int Tick, EconomyCause Cause)
{
    public string ToLine() => Key + ";" + Tick.ToString(CultureInfo.InvariantCulture) + ";" + ((int)Cause).ToString(CultureInfo.InvariantCulture);

    public static MarketNews? Parse(string? line) =>
        (line ?? "").Split(';') is [{ Length: > 0 } key, { } tick, { } cause] && int.TryParse(tick, out int at) && int.TryParse(cause, out int why) ? new MarketNews(key, at, (EconomyCause)why) : null;
}

/// <summary>One thing for sale, as it is now: a town's shares, or a faction's papers where <paramref name="Town"/> is null (SX1). Never saved.</summary>
/// <param name="Holder">Who has the town now, or whose papers they are.</param>
/// <param name="Worth">All its shares together, in silver, this quadrum's public news taken off.</param>
/// <param name="Leftover">What it had left over in its last quadrum: what holders are paid from.</param>
/// <param name="Sellers">The colony's accounts whose credit union sells it (SX5, SX6), working or not.</param>
public sealed record MarketRow(string Key, string Name, Settlement? Town, Faction Holder, ShareListing Listing, double Worth, double Leftover, IReadOnlyList<CreditUnionAccount> Sellers)
{
    public bool Papers => Town == null;
    public double Price => ShareRule.Price(Worth, Listing.shares);
}

/// <summary>
/// The share market's store (Radio 0.630.0; docs/development/world/stock-market.md, slices sx-s1 to sx-s4): each town's and faction's prices, what the
/// colony holds, its orders and the week's public news. <b>No dice</b>: a price is what a town really had left over.
/// <para>Cost: nothing per tick. Once an hour, a look at the colony's own orders and holdings (a handful); once a day, whether a holding froze or thawed;
/// once a quadrum, one short sum for each town. Prices now are worked out only when somebody looks, at most once an hour. Saved: one readable line for
/// each town and faction (about 200 bytes with its prices), one record for each holding and order.</para>
/// </summary>
public sealed class GameComponent_PhobosMarket : GameComponent
{
    Dictionary<string, ShareListing> listings = new();
    List<ShareHolding> holdings = new();
    List<ShareOrder> orders = new();
    List<MarketNews> news = new();
    List<string> lines = new(), newsLines = new();
    int nextId = 1;

    /// <summary>Raised whenever something the window shows changes. Not saved.</summary>
    public int Version { get; private set; }

    public GameComponent_PhobosMarket(Game game)
    {
    }

    public static GameComponent_PhobosMarket? Current => RememberedPart.Of<GameComponent_PhobosMarket>(Verse.Current.Game);

    public IReadOnlyDictionary<string, ShareListing> Listings => listings;
    public List<ShareHolding> Holdings => holdings;
    public List<ShareOrder> Orders => orders;
    public List<MarketNews> News => news;

    internal int NextId() => nextId++;

    internal void Changed() => Version++;

    internal ShareListing Listing(string key)
    {
        if (listings.TryGetValue(key, out ShareListing? had)) return had;
        return listings[key] = new ShareListing { key = key };
    }

    internal void Forget(string key) => listings.Remove(key);

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        // Half an hour after the economy's own hourly look, so a turn's prices are in before an order is filled.
        if (now % GenDate.TicksPerHour != GenDate.TicksPerHour / 2) return;
        Market.Hourly(this, now / GenDate.TicksPerHour % GenDate.HoursPerDay == 0);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            lines = listings.Values.Select(static each => each.ToLine()).ToList();
            newsLines = news.Select(static each => each.ToLine()).ToList();
        }
        Scribe_Collections.Look(ref lines!, "PhobosMarket_Listings", LookMode.Value);
        Scribe_Collections.Look(ref newsLines!, "PhobosMarket_News", LookMode.Value);
        Scribe_Collections.Look(ref holdings, "PhobosMarket_Holdings", LookMode.Deep);
        Scribe_Collections.Look(ref orders, "PhobosMarket_Orders", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosMarket_NextId", 1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            listings = new Dictionary<string, ShareListing>();
            foreach (string line in lines ?? new List<string>())
                if (ShareListing.Parse(line) is { } listing) listings[listing.key] = listing;
            news = (newsLines ?? new List<string>()).Select(MarketNews.Parse).Where(static each => each != null).Select(static each => each!.Value).ToList();
            holdings ??= new List<ShareHolding>();
            holdings.RemoveAll(static each => each == null || each.count <= 0);
            orders ??= new List<ShareOrder>();
            orders.RemoveAll(static each => each == null);
            Changed();
        }
        if (Scribe.mode is LoadSaveMode.Saving or LoadSaveMode.PostLoadInit) (lines, newsLines) = (new List<string>(), new List<string>());
    }
}

/// <summary>
/// The share market (SX1 to SX15): what a share costs, what the colony knows of it and through whom it may trade. Orders are in Market.Orders.cs, the
/// freeze and the fates in Market.Fates.cs. The window only reads what is here and hands clicks back to it.
/// </summary>
public static partial class Market
{
    internal static ShareFigures F => RadioRulesDef.Current.shares;

    static EconomyFigures Economy => RadioRulesDef.Current.economy;

    /// <summary>Whether there is a market: its setting, the living economy it measures and the credit unions it trades through.</summary>
    public static bool On => RadioMod.Settings.shares && RadioMod.Settings.livingEconomy && RadioMod.Settings.creditUnions;

    internal static GameComponent_PhobosMarket? Store => GameComponent_PhobosMarket.Current;

    public static IReadOnlyList<ShareHolding> Holdings => Store?.Holdings ?? (IReadOnlyList<ShareHolding>)System.Array.Empty<ShareHolding>();

    public static IReadOnlyList<ShareOrder> Orders => Store?.Orders ?? (IReadOnlyList<ShareOrder>)System.Array.Empty<ShareOrder>();

    public static ShareHolding? HoldingOf(string key) => Store?.Holdings.Find(each => each.key == key);

    /// <summary>Ticks until every price is written down anew.</summary>
    public static int TicksToTurn => GenDate.TicksPerQuadrum - Find.TickManager.TicksAbs % GenDate.TicksPerQuadrum;

    // ---- SX2: the quadrum's turn ----

    /// <summary>
    /// The quadrum has ended and every town's output is in: what each had left over, its new price, its holders' payouts, then each faction's papers from its towns.
    /// Called at the end of the economy's own turn.
    /// </summary>
    internal static void Turn(GameComponent_PhobosEconomy economy)
    {
        if (!On || Store is not { } store) return;
        // The first turn ever finds the listings empty: the towns' kept outputs, this quadrum's among them, are their past.
        if (store.Listings.Count == 0) Open(store, economy);
        else
        {
            var held = new Dictionary<Faction, double>();
            var left = new Dictionary<Faction, double>();
            foreach (Settlement town in Find.WorldObjects.Settlements)
            {
                if (!LivingEconomy.Counts(town) || economy.Get(LivingEconomy.KeyOf(town)) is not { outputs.Count: > 0 } place) continue;
                ShareListing listing = store.Listing(place.key);
                listing.Turn(place.Output, place.Trend(Economy), (int)place.causes.LastOrDefault(), F);
                Add(held, left, TownHolders.OfOthers(town) ?? town.Faction, listing);
            }
            WritePapers(store, held, left);
        }
        rowsAt = -1;
        store.Changed();
        PayOut(store);
        if (Seen.Wants("radio.market-turn", null))
            Seen.Note("radio.market-turn", null, store.Listings.Count.ToString(), null, new[] { new KeyValuePair<string, double>("listings", store.Listings.Count) });
    }

    /// <summary>The market opens in this game: each town's kept outputs give its shares a past, and the factions' papers follow from their towns'.</summary>
    static void Open(GameComponent_PhobosMarket store, GameComponent_PhobosEconomy economy)
    {
        var towns = new List<(Faction Holder, ShareListing Listing)>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (!LivingEconomy.Counts(town) || economy.Get(LivingEconomy.KeyOf(town)) is not { outputs.Count: > 0 } place) continue;
            ShareListing listing = store.Listing(place.key);
            if (listing.prices.Count == 0) listing.Open(place.outputs, place.causes, Economy, F);
            towns.Add((TownHolders.OfOthers(town) ?? town.Faction, listing));
        }
        // A faction's past: its towns' leftovers, quadrum by quadrum, as far back as they go.
        foreach (IGrouping<Faction, (Faction Holder, ShareListing Listing)> group in towns.GroupBy(static each => each.Holder))
        {
            ShareListing papers = store.Listing(LivingEconomy.KeyOf(group.Key));
            if (papers.prices.Count > 0) continue;
            for (int back = group.Max(static each => each.Listing.leftovers.Count) - 1; back >= 0; back--)
            {
                int behind = back;
                papers.leftovers.Add(group.Sum(each => behind < each.Listing.leftovers.Count ? each.Listing.leftovers[each.Listing.leftovers.Count - 1 - behind] : 0.0));
                papers.Write(papers.Worth(0, F), 0, F);
            }
        }
        store.Changed();
    }

    static void Add(Dictionary<Faction, double> held, Dictionary<Faction, double> left, Faction holder, ShareListing listing)
    {
        held[holder] = (held.TryGetValue(holder, out double worth) ? worth : 0) + listing.Worth(0, F);
        left[holder] = (left.TryGetValue(holder, out double sum) ? sum : 0) + listing.Leftover;
    }

    static void WritePapers(GameComponent_PhobosMarket store, Dictionary<Faction, double> held, Dictionary<Faction, double> left)
    {
        foreach (KeyValuePair<Faction, double> each in held)
        {
            ShareListing papers = store.Listing(LivingEconomy.KeyOf(each.Key));
            papers.leftovers.Add(left[each.Key]);
            while (papers.leftovers.Count > ShareListing.KeepLeftovers) papers.leftovers.RemoveAt(0);
            papers.Write(each.Value, 0, F);
        }
    }

    // ---- What is for sale now ----

    static readonly Dictionary<string, MarketRow> rows = new();
    static int rowsAt = -1, rowsFor = -1;
    static GameComponent_PhobosMarket? rowsOf;

    /// <summary>Everything for sale, by key, at most an hour old. Worked out only when asked for.</summary>
    public static IReadOnlyDictionary<string, MarketRow> Rows
    {
        get
        {
            int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour, version = Store?.Version ?? -1;
            if (hour == rowsAt && version == rowsFor && ReferenceEquals(rowsOf, Store)) return rows;
            (rowsAt, rowsFor, rowsOf) = (hour, version, Store);
            Build();
            return rows;
        }
    }

    public static MarketRow? Row(string key) => Rows.TryGetValue(key, out MarketRow? row) ? row : null;

    static void Build()
    {
        rows.Clear();
        if (!On || Store is not { } store || GameComponent_PhobosEconomy.Current is not { } economy) return;
        if (store.Listings.Count == 0) Open(store, economy);
        rowsFor = store.Version;
        List<(CreditUnionAccount Account, Settlement Town, bool Exchange)> sellers = CreditUnion.Accounts.Where(static account => account.town is { Destroyed: false })
            .Select(static account => (account, account.town!, TownPapers.Prints(account.town))).ToList();
        var papers = new Dictionary<Faction, (double Worth, double Left)>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            string key = LivingEconomy.KeyOf(town);
            if (!LivingEconomy.Counts(town) || !store.Listings.TryGetValue(key, out ShareListing? listing) || listing.shares <= 0) continue;
            Faction holder = TownHolders.OfOthers(town) ?? town.Faction;
            double worth = listing.Worth(economy.Get(key) is { } place ? NewsLoss(place) : 0, F);
            rows[key] = new MarketRow(key, town.LabelCap, town, holder, listing, worth, listing.Leftover,
                sellers.Where(each => each.Town == town || each.Exchange && Reaches(each.Town, town, holder)).Select(static each => each.Account).ToList());
            (double all, double left) = papers.TryGetValue(holder, out var had) ? had : (0, 0);
            papers[holder] = (all + worth, left + listing.Leftover);
        }
        foreach (KeyValuePair<Faction, (double Worth, double Left)> each in papers)
        {
            string key = LivingEconomy.KeyOf(each.Key);
            if (store.Listings.TryGetValue(key, out ShareListing? listing) && listing.shares > 0)
                rows[key] = new MarketRow(key, each.Key.Name, null, each.Key, listing, each.Value.Worth, each.Value.Left,
                    sellers.Where(seller => (TownHolders.OfOthers(seller.Town) ?? seller.Town.Faction) == each.Key).Select(static seller => seller.Account).ToList());
        }
    }

    /// <summary>Whether an exchange town sells another town's shares (SX6): within its reach, and no enemy of it.</summary>
    static bool Reaches(Settlement exchange, Settlement town, Faction holder)
    {
        if (exchange.Faction != holder && exchange.Faction.HostileTo(holder)) return false;
        return WorldPlaces.TilesApart(exchange.Tile, town.Tile) <= F.exchangeTiles;
    }

    /// <summary>The nearest towns whose credit union sells this and where the colony has no account (SX5, SX6): the town itself, then the exchanges round it.</summary>
    public static List<Settlement> WouldSell(MarketRow row, int most = 3)
    {
        IEnumerable<Settlement> all = Find.WorldObjects.Settlements.Where(LivingEconomy.Counts);
        IEnumerable<Settlement> found = row.Town is { } town
            ? all.Where(each => each == town || TownPapers.Prints(each) && Reaches(each, town, row.Holder)).OrderBy(each => WorldPlaces.TilesApart(each.Tile, town.Tile))
            : all.Where(each => (TownHolders.OfOthers(each) ?? each.Faction) == row.Holder).OrderBy(static each => Away(each));
        return found.Where(static each => !each.Faction.HostileTo(Faction.OfPlayer) && CreditUnion.Of(each) == null).Take(most).ToList();
    }

    /// <summary>World tiles from the colony's nearest home; endless with none.</summary>
    public static float Away(WorldObject place) =>
        Find.Maps.Where(static map => map.IsPlayerHome).Select(map => WorldPlaces.TilesApart(place.Tile, map.Tile)).DefaultIfEmpty(float.PositiveInfinity).Min();

    // ---- SX3: public news between turns ----

    /// <summary>What public news of this quadrum takes off a year's leftovers: strikes, a conquest, a nuclear burst, war days and neighbours fallen, by the economy's own figures.</summary>
    static double NewsLoss(EconomyPlace place)
    {
        EconomyQuadrum q = place.now;
        double damage = EconomyRule.Damage(q.hits, q.newOwner, q.nuclear, 0, q.warDays, q.neighboursFallen, Economy);
        return damage <= 0 ? 0 : ShareRule.NewsLoss(damage, EconomyRule.Trend(place.outputs, Economy), F);
    }

    /// <summary>Something everybody hears of happened to a town: its price moves at once, and is on the tape for some days.</summary>
    internal static void Heard(Settlement town, EconomyCause cause)
    {
        if (!On || Store is not { } store) return;
        string key = LivingEconomy.KeyOf(town);
        double before = Row(key)?.Price ?? 0;
        int now = Find.TickManager.TicksGame;
        store.News.RemoveAll(each => now - each.Tick > F.newsDays * GenDate.TicksPerDay || each.Key == key && each.Cause == cause);
        store.News.Add(new MarketNews(key, now, cause));
        store.Changed();
        if (Row(key) is not { } row) return;
        if (Seen.Wants("radio.market-news", null))
            Seen.Note("radio.market-news", null, town.LabelCap + ": " + cause, null, new[] { new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", row.Price), new KeyValuePair<string, double>("fell", before - row.Price) });
        if (HoldingOf(key) is { freeze: ShareFreeze.None } && before - row.Price >= 0.05 && Behind(row) == 0)
            Told("PhobosMarket_NewsMoved".Translate(town.LabelCap.Named("TOWN"), before.ToString("0.0").Named("BEFORE"), row.Price.ToString("0.0").Named("AFTER"),
                LivingEconomy.CauseText(cause).Named("CAUSE")).Resolve(), town, MessageTypeDefOf.NegativeEvent);
    }

    // ---- SX4: what the colony knows ----

    /// <summary>
    /// How many quadrums old the price the colony has is: 0 for the price now, null where it has never heard one. Papers' prices are printed everywhere. A town's
    /// is known now where a working account of the colony's sells it or the town was heard of this quadrum; else it is as old as the last word from there.
    /// </summary>
    public static int? Behind(MarketRow row)
    {
        if (row.Papers || RadioMod.Settings.economyAllKnown || row.Sellers.Any(static each => CreditUnion.Frozen(each) == null)) return 0;
        if (LivingEconomy.Of(row.Town) is not { heardTo: >= 0 } place || GameComponent_PhobosEconomy.Current is not { } economy) return null;
        int behind = System.Math.Max(0, economy.Quadrum - place.heardTo);
        return behind < row.Listing.prices.Count ? behind : null;
    }

    /// <summary>The price the colony has for it, however old; null where it has none.</summary>
    public static double? KnownPrice(MarketRow row) => Behind(row) switch
    {
        null => null,
        0 => row.Price,
        { } old => row.Listing.prices[row.Listing.prices.Count - 1 - old],
    };

    /// <summary>
    /// What the colony has heard of a town that its price does not show yet (SX15): the harvest, robbed goods, ships lost, people lost. Everything here is known to
    /// the economy already and joins the price only when the quadrum turns. Empty for a town not heard of this quadrum.
    /// </summary>
    public static List<string> NotInPrice(MarketRow row)
    {
        var found = new List<string>();
        if (row.Town is not { } town || !LivingEconomy.HeardNow(town) || LivingEconomy.Of(town) is not { } place) return found;
        EconomyQuadrum q = place.now;
        // Frost is told against what the season usually takes, as the economy judges it.
        int season = (int)GenDate.Quadrum(Find.TickManager.TicksAbs, 0f);
        double frost = q.ordinaryGrowth > 0 ? q.frostLost / q.ordinaryGrowth - place.frostUsual[season % 4] : 0;
        if (frost >= 0.03) found.Add("PhobosMarket_HeardFrost".Translate(((float)frost).ToStringPercent().Named("SHARE")).Resolve());
        if (q.days > 0 && q.fallout / q.days >= 0.03) found.Add("PhobosMarket_HeardFallout".Translate(((float)(q.fallout / q.days)).ToStringPercent().Named("SHARE")).Resolve());
        if (q.robbed >= 1) found.Add("PhobosMarket_HeardRobbed".Translate(((int)q.robbed).Named("SILVER")).Resolve());
        if (q.StormLoss(Economy) >= 1) found.Add("PhobosMarket_HeardSea".Translate(((int)q.StormLoss(Economy)).Named("SILVER")).Resolve());
        if (q.peopleLost > 0) found.Add("PhobosMarket_HeardPeople".Translate(q.peopleLost.Named("COUNT")).Resolve());
        if (q.goods <= -1) found.Add("PhobosMarket_HeardShort".Translate(((int)-q.goods).Named("SILVER")).Resolve());
        if (q.goods >= 1) found.Add("PhobosMarket_HeardPlenty".Translate(((int)q.goods).Named("SILVER")).Resolve());
        if (q.supplied >= 1) found.Add("PhobosMarket_HeardSupplied".Translate(((int)q.supplied).Named("SILVER")).Resolve());
        if (found.Count > 0 && Seen.Wants("radio.market-heard-first", null)) Seen.Note("radio.market-heard-first", null, town.LabelCap + ": " + found[0]);
        return found;
    }

    // ---- Time ----

    internal static void Hourly(GameComponent_PhobosMarket store, bool daily)
    {
        if (!RadioMod.Settings.shares)
        {
            if (store.Holdings.Count > 0 || store.Orders.Count > 0) CloseAll(store);
            return;
        }
        if (!On || store.Holdings.Count == 0 && store.Orders.Count == 0) return;
        FollowOrders(store, daily);
        if (daily) FollowHoldings(store);
    }

    static void Told(string text, WorldObject? place, MessageTypeDef kind)
    {
        Messages.Message(text, place is { Destroyed: false } ? new LookTargets(place) : LookTargets.Invalid, kind, historical: true);
        RadioLog.Add(RadioLogKind.World, text);
    }
}
