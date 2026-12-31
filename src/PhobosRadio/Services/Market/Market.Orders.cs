using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What the colony holds of one town's shares, or of one faction's papers.</summary>
public sealed class ShareHolding : IExposable
{
    public string key = "", name = "";
    public Settlement? town;
    /// <summary>Who had the town when the shares were bought, or honoured them last; whose papers they are.</summary>
    public Faction? faction;
    /// <summary>The account it was last bought through: its payouts go there.</summary>
    public int account;
    /// <summary>How many, and the silver paid for those still held (what the limit counts, SX7).</summary>
    public int count, paid;
    /// <summary>Payouts earned and not yet in the account: a fraction of a silver, or what a poor town still owes. What was set aside while frozen. All paid so far.</summary>
    public double owed, setAside;
    public int payouts;
    public ShareFreeze freeze;
    public int frozenAt = -1;
    public ShareFate fate;
    /// <summary>The price when last looked at, for buying it back should the market be switched off.</summary>
    public double lastPrice;

    public void ExposeData()
    {
        Scribe_Values.Look(ref key, "PhobosKey", "");
        Scribe_Values.Look(ref name, "PhobosName", "");
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_Values.Look(ref account, "PhobosAccount");
        Scribe_Values.Look(ref count, "PhobosCount");
        Scribe_Values.Look(ref paid, "PhobosPaid");
        Scribe_Values.Look(ref owed, "PhobosOwed");
        Scribe_Values.Look(ref setAside, "PhobosSetAside");
        Scribe_Values.Look(ref payouts, "PhobosPayouts");
        Scribe_Values.Look(ref freeze, "PhobosFreeze");
        Scribe_Values.Look(ref frozenAt, "PhobosFrozenAt", -1);
        Scribe_Values.Look(ref fate, "PhobosFate");
        Scribe_Values.Look(ref lastPrice, "PhobosLastPrice");
    }
}

/// <summary>An order to buy or sell, on its way to an exchange or waiting there.</summary>
public sealed class ShareOrder : IExposable
{
    public int id, account, count, placed;
    public string key = "", name = "";
    public bool buy;
    /// <summary>The worst price it takes: the most to pay for a share, or the least to sell one for. 0: any.</summary>
    public double limit;
    /// <summary>Whether its letter is in the mail now, and whether the exchange has it.</summary>
    public bool asking, there;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosId");
        Scribe_Values.Look(ref account, "PhobosAccount");
        Scribe_Values.Look(ref count, "PhobosCount");
        Scribe_Values.Look(ref placed, "PhobosPlaced");
        Scribe_Values.Look(ref key, "PhobosKey", "");
        Scribe_Values.Look(ref name, "PhobosName", "");
        Scribe_Values.Look(ref buy, "PhobosBuy");
        Scribe_Values.Look(ref limit, "PhobosLimit");
        Scribe_Values.Look(ref asking, "PhobosAsking");
        Scribe_Values.Look(ref there, "PhobosThere");
    }
}

/// <summary>An order's letter to an exchange and its answer (SX5): lost, the order sends it again.</summary>
public sealed class SatelliteMailShareOrder : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => Market.OrderAnswered(item);
    public override void Lost(SatelliteMailItem item) => Market.OrderLost(item);
}

[DefOf]
public static class MarketDefOf
{
    public static SatelliteMailDef PhobosRadio_ShareOrder = null!;

    static MarketDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MarketDefOf));
}

/// <summary>What an order would do at today's price, for the window's one sentence and its button.</summary>
/// <param name="Count">How many shares it would really move.</param>
/// <param name="Silver">What it would cost, or bring.</param>
/// <param name="Fee">The exchange's part of that.</param>
/// <param name="Refused">Why it cannot be placed, or null.</param>
public readonly record struct OrderSum(int Count, int Silver, int Fee, string? Refused);

public static partial class Market
{
    const float OrderKilobytes = 0.5f, OrderAnswerHours = 1f;

    static CreditUnionAccount? Account(int id) => CreditUnion.Accounts.FirstOrDefault(each => each.id == id);

    /// <summary>The account an order would go through unless the player picks another: one that works, with the most silver free to buy, or the most room to be paid.</summary>
    public static CreditUnionAccount? BestAccount(MarketRow row, bool buy) => row.Sellers.OrderByDescending(static each => CreditUnion.Frozen(each) == null)
        .ThenByDescending(each => buy ? LedgerRule.Free(each.balance, each.share) : CreditUnion.Room(each)).FirstOrDefault();

    /// <summary>The silver the colony may still pay into it (SX7), orders to buy on their way counted.</summary>
    public static int CapRoom(MarketRow row)
    {
        int most = row.Papers ? F.mostPapers : F.mostTown, paid = HoldingOf(row.Key)?.paid ?? 0;
        foreach (ShareOrder order in Orders)
            if (order.buy && order.key == row.Key) paid += ShareRule.CostToBuy(order.count, row.Price, F);
        return Math.Max(0, most - paid);
    }

    /// <summary>Why nothing can be traded here through this account; null when it can.</summary>
    static string? TradeRefusal(MarketRow row, CreditUnionAccount? account)
    {
        if (!On) return "PhobosMarket_Off".Translate().Resolve();
        if (row.Holder.HostileTo(Faction.OfPlayer)) return "PhobosMarket_RefusedWar".Translate(row.Name.Named("NAME")).Resolve();
        if (HoldingOf(row.Key) is { freeze: not ShareFreeze.None }) return "PhobosMarket_RefusedFrozen".Translate(row.Name.Named("NAME")).Resolve();
        if (account == null || !row.Sellers.Contains(account)) return "PhobosMarket_RefusedNoSeller".Translate(row.Name.Named("NAME")).Resolve();
        return CreditUnion.Frozen(account);
    }

    /// <summary>What buying with this much silver comes to now, and why not where it can't.</summary>
    public static OrderSum ToBuy(MarketRow row, CreditUnionAccount? account, int silver)
    {
        double price = row.Price;
        int count = ShareRule.CanBuy(silver, price, F), cost = ShareRule.CostToBuy(count, price, F), fee = cost - (int)Math.Floor(count * price);
        OrderSum No(string why) => new(count, cost, fee, why);
        if (TradeRefusal(row, account) is { } refused) return No(refused);
        if (price <= 0) return No("PhobosMarket_RefusedWorthless".Translate(row.Name.Named("NAME")).Resolve());
        int room = CapRoom(row);
        if (room < price) return No("PhobosMarket_RefusedCap".Translate((row.Papers ? F.mostPapers : F.mostTown).Named("MOST"), row.Name.Named("NAME")).Resolve());
        if (cost > room) return No("PhobosMarket_RefusedCapPart".Translate(room.Named("ROOM"), (row.Papers ? F.mostPapers : F.mostTown).Named("MOST")).Resolve());
        if (count <= 0) return No("PhobosMarket_RefusedTooLittle".Translate(ShareRule.CostToBuy(1, price, F).Named("COST")).Resolve());
        int free = LedgerRule.Free(account!.balance, account.share);
        if (cost > free) return No("PhobosMarket_RefusedShort".Translate(account.townName.Named("TOWN"), free.Named("FREE")).Resolve());
        return new OrderSum(count, cost, fee, null);
    }

    /// <summary>What selling this many comes to now, and why not where it can't.</summary>
    public static OrderSum ToSell(MarketRow row, CreditUnionAccount? account, int count)
    {
        double price = row.Price;
        int held = Free(row.Key);
        count = Math.Min(count, held);
        int silver = ShareRule.FromSelling(count, price, F), fee = (int)Math.Floor(count * price) - silver;
        if (TradeRefusal(row, account) is { } refused) return new OrderSum(count, silver, fee, refused);
        if (held <= 0) return new OrderSum(0, 0, 0, "PhobosMarket_RefusedNone".Translate(row.Name.Named("NAME")).Resolve());
        return new OrderSum(count, silver, fee, null);
    }

    /// <summary>How many are held and not already in an order to sell.</summary>
    public static int Free(string key) => Math.Max(0, (HoldingOf(key)?.count ?? 0) - Orders.Where(order => !order.buy && order.key == key).Sum(static order => order.count));

    /// <summary>
    /// Places an order (SX5): filled at once where the colony's caravan stands at the account's town, else sent there as a letter and filled when its answer is
    /// back, at the price it finds then, never worse than its limit. Returns what happened, or why not.
    /// </summary>
    public static string Place(MarketRow row, CreditUnionAccount? account, bool buy, int amount, float worst)
    {
        OrderSum sum = buy ? ToBuy(row, account, amount) : ToSell(row, account, amount);
        if (sum.Refused is { } refused) return refused;
        GameComponent_PhobosMarket store = Store!;
        var order = new ShareOrder
        {
            id = store.NextId(), account = account!.id, key = row.Key, name = row.Name, buy = buy, count = sum.Count, placed = Find.TickManager.TicksGame,
            limit = worst <= 0 ? 0 : buy ? row.Price * (1 + worst) : row.Price * (1 - worst),
        };
        store.Orders.Add(order);
        store.Changed();
        if (account.town is { } town && CreditUnion.CaravanAt(town) != null)
        {
            order.there = true;
            return Fill(store, order);
        }
        Send(order);
        string text = (buy ? "PhobosMarket_OrderSentBuy" : "PhobosMarket_OrderSentSell").Translate(order.count.Named("COUNT"), row.Name.Named("NAME"), account.townName.Named("TOWN")).Resolve();
        if (Seen.Wants("radio.market-order", null, "sent")) Seen.Note("radio.market-order", null, text, "sent");
        return text;
    }

    public static void Cancel(ShareOrder order)
    {
        Store?.Orders.Remove(order);
        Store?.Changed();
    }

    static void Send(ShareOrder order)
    {
        if (order.there || order.asking || Account(order.account) is not { town: { Destroyed: false } town } account) return;
        Map? home = account.home is { HasMap: true } parent ? parent.Map : Find.AnyPlayerHomeMap;
        if (home == null || SatelliteMail.SendSized(MarketDefOf.PhobosRadio_ShareOrder, home, town, OrderKilobytes, OrderAnswerHours) is not { } item) return;
        item.data = order.id.ToString();
        order.asking = true;
    }

    static ShareOrder? OrderOf(SatelliteMailItem item) => int.TryParse(item.data, out int id) ? Store?.Orders.Find(each => each.id == id) : null;

    internal static void OrderAnswered(SatelliteMailItem item)
    {
        if (OrderOf(item) is not { there: false } order || Store is not { } store) return;
        (order.there, order.asking) = (true, false);
        Fill(store, order);
    }

    internal static void OrderLost(SatelliteMailItem item)
    {
        if (OrderOf(item) is { there: false } order) order.asking = false;
    }

    static void FollowOrders(GameComponent_PhobosMarket store, bool daily)
    {
        foreach (ShareOrder order in store.Orders.ToList())
        {
            if (Account(order.account) == null || Row(order.key) == null)
            {
                Drop(store, order, "PhobosMarket_DropGone");
                continue;
            }
            if (Find.TickManager.TicksGame - order.placed > F.orderDays * GenDate.TicksPerDay)
            {
                Drop(store, order, "PhobosMarket_DropOld");
                continue;
            }
            if (!order.there) Send(order);
            else if (daily) Fill(store, order);
        }
    }

    static string Drop(GameComponent_PhobosMarket store, ShareOrder order, string key)
    {
        store.Orders.Remove(order);
        store.Changed();
        string text = key.Translate((order.buy ? "PhobosMarket_WordBuy" : "PhobosMarket_WordSell").Translate().Named("WHAT"), order.count.Named("COUNT"), order.name.Named("NAME")).Resolve();
        Told(text, null, MessageTypeDefOf.NeutralEvent);
        return text;
    }

    /// <summary>The exchange fills an order at the price it has now, as far as it can (SX9). What a town has no silver for waits.</summary>
    static string Fill(GameComponent_PhobosMarket store, ShareOrder order)
    {
        if (Account(order.account) is not { } account || Row(order.key) is not { } row) return Drop(store, order, "PhobosMarket_DropGone");
        if (TradeRefusal(row, account) != null) return "PhobosMarket_OrderWaits".Translate(order.name.Named("NAME")).Resolve(); // Kept for tomorrow's look, until it is too old.
        double price = row.Price;
        if (order.limit > 0 && (order.buy ? price > order.limit + 1e-6 : price < order.limit - 1e-6))
            return Drop(store, order, order.buy ? "PhobosMarket_DropDear" : "PhobosMarket_DropCheap");
        return order.buy ? FillBuy(store, order, account, row, price) : FillSell(store, order, account, row, price);
    }

    static string FillBuy(GameComponent_PhobosMarket store, ShareOrder order, CreditUnionAccount account, MarketRow row, double price)
    {
        store.Orders.Remove(order); // Its own silver is no longer counted against the limit.
        int most = Math.Min(LedgerRule.Free(account.balance, account.share), CapRoom(row));
        int count = Math.Min(order.count, ShareRule.CanBuy(most, price, F));
        if (count <= 0)
        {
            store.Orders.Add(order);
            return Drop(store, order, "PhobosMarket_DropShort");
        }
        int cost = ShareRule.CostToBuy(count, price, F);
        CreditUnion.Change(account, -cost, CreditUnionEntry.SharesBought);
        ShareHolding holding = HoldingOf(row.Key) ?? new ShareHolding { key = row.Key, town = row.Town, faction = row.Holder };
        if (!store.Holdings.Contains(holding)) store.Holdings.Add(holding);
        (holding.name, holding.account, holding.lastPrice) = (row.Name, account.id, price);
        holding.count += count;
        holding.paid += cost;
        store.Changed();
        string text = "PhobosMarket_Bought".Translate(count.Named("COUNT"), row.Name.Named("NAME"), price.ToString("0.0").Named("PRICE"), cost.Named("SILVER"), account.townName.Named("TOWN")).Resolve();
        if (count < order.count) text += " " + "PhobosMarket_BoughtPart".Translate(order.count.Named("ASKED")).Resolve();
        Told(text, row.Town ?? account.town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.market-order", null, "bought"))
            Seen.Note("radio.market-order", null, text, "bought", new[] { new KeyValuePair<string, double>("shares", count), new KeyValuePair<string, double>("silver", cost), new KeyValuePair<string, double>("price", price) });
        return text;
    }

    static string FillSell(GameComponent_PhobosMarket store, ShareOrder order, CreditUnionAccount account, MarketRow row, double price)
    {
        if (HoldingOf(row.Key) is not { } holding) return Drop(store, order, "PhobosMarket_DropGone");
        int asked = Math.Min(order.count, holding.count), count = ShareRule.CanPayFor(asked, price, CreditUnion.Room(account), F);
        if (count <= 0)
        {
            string none = "PhobosMarket_SellWaits".Translate(account.townName.Named("TOWN"), row.Name.Named("NAME")).Resolve();
            // Said once, the first day.
            if (Find.TickManager.TicksGame - order.placed < GenDate.TicksPerDay * 2) Told(none, account.town, MessageTypeDefOf.NeutralEvent);
            if (Seen.Wants("radio.market-order", null, "waits")) Seen.Note("radio.market-order", null, none, "waits");
            return none;
        }
        int silver = ShareRule.FromSelling(count, price, F);
        CreditUnion.Change(account, silver, CreditUnionEntry.SharesSold);
        Take(store, holding, count);
        order.count = asked - count;
        if (order.count <= 0) store.Orders.Remove(order);
        store.Changed();
        string text = "PhobosMarket_Sold".Translate(count.Named("COUNT"), row.Name.Named("NAME"), price.ToString("0.0").Named("PRICE"), silver.Named("SILVER"), account.townName.Named("TOWN")).Resolve();
        if (order.count > 0) text += " " + "PhobosMarket_SoldPart".Translate(account.townName.Named("TOWN"), order.count.Named("LEFT")).Resolve();
        Told(text, row.Town ?? account.town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.market-order", null, "sold"))
            Seen.Note("radio.market-order", null, text, "sold", new[] { new KeyValuePair<string, double>("shares", count), new KeyValuePair<string, double>("silver", silver), new KeyValuePair<string, double>("price", price) });
        return text;
    }

    /// <summary>Some shares leave a holding, and their part of what was paid with them.</summary>
    static void Take(GameComponent_PhobosMarket store, ShareHolding holding, int count)
    {
        holding.paid = holding.count <= 0 ? 0 : (int)Math.Round(holding.paid * (1.0 - Math.Min(1.0, count / (double)holding.count)));
        holding.count -= count;
        if (holding.count > 0) return;
        // A payout still owed goes with the last share, where the town can pay it.
        PayOwed(PaidInto(holding), new[] { holding });
        store.Holdings.Remove(holding);
    }

    // ---- SX8: payouts ----

    /// <summary>The account a holding's payouts go to: its own, or, where that is gone, another that works.</summary>
    static CreditUnionAccount? PaidInto(ShareHolding holding) =>
        Account(holding.account) ?? Row(holding.key)?.Sellers.FirstOrDefault(static each => CreditUnion.Frozen(each) == null) ?? CreditUnion.Accounts.FirstOrDefault(static each => CreditUnion.Frozen(each) == null);

    /// <summary>Each holding's part of what its town had left over in the quadrum just closed: into the account, or set aside while frozen.</summary>
    static void PayOut(GameComponent_PhobosMarket store)
    {
        int paid = 0, short_ = 0;
        foreach (ShareHolding holding in store.Holdings)
        {
            if (Row(holding.key) is not { } row) continue;
            holding.lastPrice = row.Price;
            double part = ShareRule.Payout(holding.count, row.Leftover, row.Listing.shares);
            if (holding.freeze != ShareFreeze.None)
            {
                holding.setAside += part;
                continue;
            }
            holding.owed += part;
        }
        // One entry, and so one statement, for each account.
        foreach (IGrouping<CreditUnionAccount?, ShareHolding> group in store.Holdings.Where(static each => each.freeze == ShareFreeze.None && each.owed >= 1).GroupBy(static each => PaidInto(each)))
        {
            int silver = PayOwed(group.Key, group.ToList());
            paid += silver;
            short_ += group.Count(static each => each.owed >= 1);
        }
        if (paid <= 0 && short_ == 0) return;
        string text = "PhobosMarket_PaidOut".Translate(paid.Named("SILVER")).Resolve();
        if (short_ > 0) text += " " + "PhobosMarket_PaidOutShort".Translate(short_.Named("COUNT")).Resolve();
        Told(text, null, paid > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.market-payout", null)) Seen.Note("radio.market-payout", null, text, null, new[] { new KeyValuePair<string, double>("silver", paid) });
    }

    /// <summary>Pays what is owed on these into one account, in whole silver, as far as its town can; returns what it paid.</summary>
    static int PayOwed(CreditUnionAccount? account, IReadOnlyList<ShareHolding> holdings)
    {
        if (account == null || CreditUnion.Frozen(account) != null || holdings.All(static each => each.owed < 1)) return 0;
        int room = CreditUnion.Room(account), paid = 0;
        foreach (ShareHolding holding in holdings)
        {
            int silver = Math.Min((int)holding.owed, room - paid);
            if (silver <= 0) continue;
            holding.owed -= silver;
            holding.payouts += silver;
            paid += silver;
        }
        if (paid > 0) CreditUnion.Change(account, paid, CreditUnionEntry.Payout);
        return paid;
    }

    /// <summary>The market was switched off with shares held: each is bought back at its last price, so no silver is lost to a setting.</summary>
    static void CloseAll(GameComponent_PhobosMarket store)
    {
        double silver = store.Holdings.Sum(static each => each.count * each.lastPrice + each.owed + each.setAside);
        int whole = (int)Math.Round(silver);
        CreditUnionAccount? account = CreditUnion.Accounts.OrderByDescending(static each => CreditUnion.Frozen(each) == null).ThenByDescending(static each => each.balance).FirstOrDefault();
        if (whole > 0 && account != null)
        {
            CreditUnion.Change(account, whole, CreditUnionEntry.SharesSold);
            Told("PhobosMarket_ClosedAll".Translate(whole.Named("SILVER"), account.townName.Named("TOWN")).Resolve(), account.town, MessageTypeDefOf.NeutralEvent);
        }
        else if (whole > 0 && Find.AnyPlayerHomeMap is { } map)
        {
            for (int left = whole; left > 0;)
            {
                Thing pile = ThingMaker.MakeThing(ThingDefOf.Silver);
                left -= pile.stackCount = Math.Min(left, ThingDefOf.Silver.stackLimit);
                GenPlace.TryPlaceThing(pile, DropCellFinder.TradeDropSpot(map), map, ThingPlaceMode.Near);
            }
            Told("PhobosMarket_ClosedAllHome".Translate(whole.Named("SILVER")).Resolve(), null, MessageTypeDefOf.NeutralEvent);
        }
        else if (whole > 0) return; // Nowhere to put it now: tried again next hour.
        store.Holdings.Clear();
        store.Orders.Clear();
        store.Changed();
        if (Seen.Wants("radio.market-closed", null)) Seen.Note("radio.market-closed", null, whole.ToString());
    }
}
