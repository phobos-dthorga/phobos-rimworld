using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Mail;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Ordering goods from towns (Radio 0.341.0; docs/development/mail-and-data-connections.md, MD17, "First slice, designed", with the owner's
/// cards of 8 Dec 2026). From a radio call to a town, or its page on the world map, the colony picks goods from what the town really has for
/// sale. They leave the town's shop into the order, so they cannot be sold twice, at the price the game's own rules give when ordering, and
/// come one of two ways: <b>their caravan</b> brings them (a trader asked for, at no goodwill, that calls ahead and can be ambushed), or the town
/// <b>holds them for the colony to collect</b> (a promise in the mail's ledger: 15 days, 30 for a town that trusts the colony). Nothing is paid
/// when ordering: the colony buys them in the game's own trade window at the agreed price, the delivery charge shared over it. Unbought, the
/// goods go back on sale at the town; missed collection costs a little goodwill. Lost on the road, they are a story, never a refund: nothing
/// had been paid.
/// <para>Cost: nothing per tick. The order window reads one town's stock when it opens; placing an order moves things once; arrivals ride the
/// asked-for traders' 250-tick look; once a game hour, each open order (a handful at most) looks at its own goods. In the trade window, three
/// patches ask one dictionary while any order holds goods, and return at once while none does. Saved: one record per order, its goods inside
/// it until they reach the caravan, removed when bought, put back or lost.</para>
/// </summary>
public static class TownGoods
{
    /// <summary>How the goods come: their caravan, the colony collects, or their truck (Radio 0.343.0, MD17 #2). Saved: a new way goes last.</summary>
    public const int WayCaravan = 0, WayCollect = 1, WayTruck = 2;
    /// <summary>The name a truck run of ours goes by in D'thorga Framework's <see cref="TownTrucks"/>.</summary>
    internal const string TruckOwner = "radio.town-goods";
    /// <summary>The stage at which a town holds goods twice as long (MA14, "trusted").</summary>
    public const int HoldsLongerFrom = TownPost.HoldsFrom;

    static GameComponent_PhobosTownGoods? Store => GameComponent_PhobosTownGoods.Current;

    static RadioRulesDef Rules => RadioRulesDef.Current;

    // ---- What can be ordered ----

    /// <summary>
    /// Why nothing can be ordered from this seller at the town now, in the player's words, or null. <paramref name="shop"/>: one of the town's
    /// shops (D'thorga Framework's town shops; Radio 0.477.0, the owner's card of 15 Dec 2026), or null for its own trader.
    /// </summary>
    public static string? Refusal(Settlement town, PhobosTownShopDef? shop = null)
    {
        if (town.Faction is not { IsPlayer: false } faction || faction.HostileTo(Faction.OfPlayer))
            return "PhobosRadioGoods_Hostile".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (shop != null)
            return TownSellers.Of(town, shop) is { CanTradeNow: true } ? null
                : "PhobosRadioGoods_ShopNotTrading".Translate(shop.label.Named("SHOP"), town.LabelCap.Named("TOWN")).Resolve();
        if (town.trader is not { CanTradeNow: true } || town.TraderKind == null) return "PhobosRadioGoods_NotTrading".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return null;
    }

    /// <summary>Why the goods cannot come this way, or null: each town offers only what it has (the owner's card).</summary>
    public static string? WayRefusal(Settlement town, Map home, int way)
    {
        if (way == WayTruck) return TownTrucks.Refusal(town, home);
        if (way != WayCaravan) return null;
        // A list of only empty entries (a modded faction whose kinds belong to a mod not loaded) sends no caravan either (fault-read of 16 Dec 2026, E14).
        if (town.Faction is not { } faction || faction.def.caravanTraderKinds?.Any(static kind => kind != null) != true)
            return "PhobosRadioGoods_NoCaravans".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (!faction.def.allowedArrivalTemperatureRange.ExpandedBy(-4f).Includes(home.mapTemperature.SeasonalTemp)) return "BadTemperature".Translate();
        return null;
    }

    /// <summary>
    /// The first seller at the town that can take an order now (its own trader first, then its shops; Radio 0.477.0), and why none can: the
    /// town's own refusal when every seller refuses.
    /// </summary>
    public static (PhobosTownShopDef? Shop, string? Refused) FirstOpen(Settlement town)
    {
        string? first = Refusal(town);
        if (first == null) return (null, null);
        foreach (TownShop each in TownShops.At(town))
            if (Refusal(town, each.def) == null) return (each.def, null);
        return (null, first);
    }

    /// <summary>What the seller has for sale that can be ordered (the town's own trader for a null shop); none where its goods cannot be read.</summary>
    public static List<Thing> Stock(Settlement town, PhobosTownShopDef? shop = null) =>
        SellerGoods.Ask(TownSellers.Of(town, shop), RadioMod.Logger, "An order of goods", Items) ?? new List<Thing>();

    /// <summary>The items of a seller's stock: its silver and its people left out.</summary>
    public static List<Thing> Items(List<Thing> stock) =>
        stock.Where(static thing => thing?.def is { category: ThingCategory.Item } def && def != ThingDefOf.Silver).ToList();

    /// <summary>The price for one, by the game's own rules without the trade window (<c>BulkOrders</c>' pattern): the seller's kind, the caller's skill.</summary>
    public static float UnitPrice(Thing thing, Settlement town, Pawn negotiator, PhobosTownShopDef? shop = null)
    {
        Settlement_TraderTracker? seller = TownSellers.Of(town, shop) ?? town.trader;
        float priceType = seller?.TraderKind?.PriceTypeFor(thing.def, TradeAction.PlayerBuys).PriceMultiplier() ?? 1f;
        float price = TradeUtility.GetPricePlayerBuy(thing, priceType, 1f, negotiator.GetStatValue(StatDefOf.TradePriceImprovement),
            seller?.TradePriceImprovementOffsetForPlayer ?? town.TradePriceImprovementOffsetForPlayer);
        // Radio 0.345.0 (MD17 #4): dearer where neighbours are short of it, a little less for a regular.
        return price * MarketMemory.BuyFactor(town, thing.def);
    }

    /// <summary>Tiles between the town and the home.</summary>
    public static float Tiles(Settlement town, Map home) => WorldPlaces.TilesApart(town.Tile, home.Tile);

    /// <summary>The delivery charge (the owner's card: by way and distance, shown before ordering): so much a tile, at least the rules' least; collecting is free.</summary>
    public static int Charge(Settlement town, Map home, int way)
    {
        if (way == WayCollect) return 0;
        float tiles = Tiles(town, home);
        if (float.IsInfinity(tiles)) tiles = 0f;
        return Mathf.Max(Rules.townGoodsChargeLeast, Mathf.CeilToInt(tiles * PerTile(way)));
    }

    /// <summary>The charge a tile for this way: their truck's is dearer (MD17 #2).</summary>
    public static float PerTile(int way) => way == WayTruck ? Rules.townGoodsTruckPerTile : Rules.townGoodsCaravanPerTile;

    /// <summary>How long their caravan takes, at a walking caravan's pace as a trader asked for by radio, never less than an hour. An approximation: the path is not walked.</summary>
    public static int TravelTicks(Settlement town, Map home, int way = WayCaravan)
    {
        float tiles = Tiles(town, home);
        float share = way == WayTruck ? Rules.townGoodsTruckTimeShare : 1f;
        if (float.IsInfinity(tiles)) return Mathf.RoundToInt(RadioDiplomacy.ConsoleTraderArrivalTicks * share);
        return Mathf.Max(GenDate.TicksPerHour, Mathf.RoundToInt(tiles * CaravanTicksPerMoveUtility.DefaultTicksPerMove * Rules.radioTraderTravelFactor * share));
    }

    /// <summary>Days a town holds goods for collection: longer for a town that trusts the colony by letter (MA14).</summary>
    public static int HoldDays(Settlement town) => TownPost.Stage(town) >= HoldsLongerFrom ? Rules.townGoodsHoldTrustedDays : Rules.townGoodsHoldDays;

    /// <summary>A town on the world map the colony can order from now, by radio: the home whose stations reach it, and the colonist and desk
    /// to place it from. Since Radio 0.346.0 (MD18 slice A) nobody sitting at a desk is no refusal: the best colonist is called to one
    /// (<see cref="RadioDeskCall"/>).</summary>
    public static (Map? Home, Pawn? Caller, Thing? Desk, string? Refused) ByRadio(Settlement town)
    {
        if (Refusal(town) is { } refused) return (null, null, null, refused);
        Map? reached = null;
        string? why = null;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || !RadioDiplomacy.InReach(map).Any(link => link.Settlement == town)) continue;
            reached ??= map;
            (Pawn? caller, Thing? desk, string? none) = RadioDeskCall.Choose(map, RadioCallNeeds.FactionCall);
            if (caller != null) return (map, caller, desk, null);
            why ??= none;
        }
        return reached == null
            ? (null, null, null, "PhobosRadioGoods_OutOfReach".Translate(town.LabelCap.Named("TOWN")).Resolve())
            : (reached, null, null, why);
    }

    /// <summary>Places the order now if the caller sits at the desk, or calls them there first (MD18 slice A): the order is placed, and the
    /// market counts it, only when they sit. With no desk the caller is already on the line (an open call), and it is placed now.</summary>
    public static string? PlaceFromDesk(Settlement town, Map home, Pawn caller, Thing? desk, int way, List<(Thing Thing, int Count)> picks, bool payAhead, int payFrom = 0,
        PhobosTownShopDef? shop = null) => desk == null
        ? Place(town, home, caller, way, picks, payAhead, payFrom, shop)
        : RadioDeskCall.Send(caller, desk, new TownGoodsErrand { town = town, home = home, way = way, payAhead = payAhead, payFrom = payFrom, shop = shop,
            things = picks.Select(static p => p.Thing).ToList(), counts = picks.Select(static p => p.Count).ToList() });

    // ---- Placing an order ----

    /// <summary>
    /// Takes the chosen goods out of the town's shop into a new order and sends it on its way. <paramref name="picks"/>: stock things and how
    /// many of each, as the window chose them. Returns why it could not be done, or null. Only what really moved is ordered (the stock study:
    /// a requested count is not proof it moved).
    /// </summary>
    /// <param name="payFrom">The rest of MD18 slice C: the account paying ahead, by id, when not the one at the ordering town (0: that one).</param>
    /// <param name="shop">The town's shop the goods come from (Radio 0.477.0), or null for its own trader.</param>
    public static string? Place(Settlement town, Map home, Pawn caller, int way, List<(Thing Thing, int Count)> picks, bool payAhead = false, int payFrom = 0,
        PhobosTownShopDef? shop = null)
    {
        if (!RadioMod.Settings.townGoods || Store is not { } store) return null;
        string? refused = Refusal(town, shop) ?? WayRefusal(town, home, way);
        if (refused != null) return refused;
        ThingOwner stock = CurrentStock(town, shop);
        // Radio 0.345.0 (MD17 #4): what the shop held of each good before, for the market's memory.
        var heldBefore = new Dictionary<ThingDef, int>();
        foreach (Thing each in stock) heldBefore[each.def] = heldBefore.TryGetValue(each.def, out int n) ? n + each.stackCount : each.stackCount;
        var order = new TownGoodsOrder(store.NextId(), town, home, way) { shop = shop };
        foreach ((Thing thing, int count) in picks)
        {
            // Gone from the shop since the window opened (sold, or the stock renewed): left out.
            if (count <= 0 || thing.holdingOwner != stock) continue;
            float price = UnitPrice(thing, town, caller, shop);
            // Never merged: each thing stays the one ordered, at its price. What moved is judged by where it is now, not by the game's answer.
            stock.TryTransferToContainer(thing, order.held, Math.Min(count, thing.stackCount), out Thing? moved, canMergeWithExistingStacks: false);
            if (moved is { Destroyed: false } && moved.holdingOwner == order.held && !order.goods.Contains(moved))
            {
                order.goods.Add(moved);
                order.prices.Add(price);
            }
        }
        if (order.goods.Count == 0) return "PhobosRadioGoods_NothingMoved".Translate().Resolve();
        order.charge = Charge(town, home, way);
        order.FixPrices();
        order.goodsText = GoodsText(order.goods);
        // MD18 (Radio 0.344.0): paid ahead from the account at the town, the goods come already paid; refused, they go back on the shelf.
        // The rest of slice C (the owner's card, "goods held till paid"): from another town's account, a transfer goes first and the town sets
        // the goods aside until it lands.
        bool waits = false;
        if (payAhead)
        {
            int total = Mathf.CeilToInt(order.GoodsTotal * order.Factor);
            CreditUnionAccount? from = payFrom > 0 ? CreditUnion.Accounts.FirstOrDefault(each => each.id == payFrom) : null;
            waits = from != null && from.town != town;
            if ((waits ? CreditUnion.PayFrom(from!, town, total, order.goodsText, order.id) : CreditUnion.PayAhead(town, total, order.goodsText)) is { } unpaid)
            {
                order.held.TryTransferAllToContainer(stock, canMergeWithExistingStacks: true);
                return unpaid;
            }
            if (waits)
            {
                order.state = TownGoodsOrder.AwaitingPay;
                order.awaiting = total;
            }
            else order.paid = total;
        }
        store.Add(order);
        MarketMemory.Ordered(town, order.goods.GroupBy(static thing => thing.def)
            .Select(group => (group.Key, group.Sum(static thing => thing.stackCount), heldBefore.TryGetValue(group.Key, out int held) ? held : 0)));
        string text = waits
            ? "PhobosRadioGoods_PlacedAwaiting".Translate(town.LabelCap.Named("TOWN"), order.goodsText.Named("GOODS"), order.awaiting.Named("SILVER")).Resolve()
            : Dispatch(order, town, home);
        Messages.Message(text, new LookTargets(town), MessageTypeDefOf.PositiveEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioGoods_LogPlaced".Translate(caller.LabelShort.Named("CALLER"), text.Named("ORDER")).Resolve());
        string variant = waits ? "placed awaiting pay" : way switch { WayCaravan => "placed caravan", WayTruck => "placed truck", _ => "placed collect" };
        if (Seen.Wants("radio.town-goods", caller, variant))
            Seen.Note("radio.town-goods", caller, town.LabelCap + ": " + order.goodsText, variant,
                new[] { new KeyValuePair<string, double>("charge", order.charge), new KeyValuePair<string, double>("goods", order.GoodsTotal) });
        if (shop != null && Seen.Wants("radio.town-goods-shop", caller, shop.defName))
            Seen.Note("radio.town-goods-shop", caller, variant + ", " + town.LabelCap + " (" + shop.label + "): " + order.goodsText, shop.defName);
        return null;
    }

    /// <summary>
    /// A town supplies what it offered (Radio 0.567.0; YD28 of docs/development/strategic-submarine-yard.md): an order like any other, of goods its own works made
    /// for the colony, at the price agreed for one. Nothing leaves its shop. Returns why it could not be done, or null.
    /// </summary>
    internal static string? Supply(Settlement town, Map home, ThingDef good, int count, float price, int way)
    {
        if (Store is not { } store) return "PhobosRadioGoods_NotTrading".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if ((Refusal(town) ?? WayRefusal(town, home, way)) is { } refused) return refused;
        var order = new TownGoodsOrder(store.NextId(), town, home, way);
        while (count > 0)
        {
            Thing made = ThingMaker.MakeThing(good);
            made.stackCount = Math.Min(count, Math.Max(1, good.stackLimit));
            count -= made.stackCount;
            if (!order.held.TryAdd(made, canMergeWithExistingStacks: false))
            {
                made.Destroy();
                break;
            }
            order.goods.Add(made);
            order.prices.Add(price);
        }
        if (order.goods.Count == 0) return "PhobosRadioGoods_NothingMoved".Translate().Resolve();
        order.charge = Charge(town, home, way);
        order.FixPrices();
        order.goodsText = GoodsText(order.goods);
        store.Add(order);
        string text = Dispatch(order, town, home);
        Messages.Message(text, new LookTargets(town), MessageTypeDefOf.PositiveEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        return null;
    }

    /// <summary>The order sets off: its caravan or truck on the road, or held for collection with the ledger's promise. Returns what to tell.</summary>
    static string Dispatch(TownGoodsOrder order, Settlement town, Map home)
    {
        int way = order.way;
        string text;
        order.state = way == WayCollect ? TownGoodsOrder.Holding : TownGoodsOrder.Travelling;
        if (way is WayCaravan or WayTruck)
        {
            int arrive = Find.TickManager.TicksGame + TravelTicks(town, home, way);
            (int ambush, Faction? by) = RadioDiplomacy.Ambush(home);
            if (SendOn(order, town, home, arrive, ambush, by) is { } ended) return ended;
            text = (way == WayTruck ? "PhobosRadioGoods_PlacedTruck" : "PhobosRadioGoods_PlacedCaravan").Translate(town.LabelCap.Named("TOWN"), order.goodsText.Named("GOODS"),
                (arrive - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve();
        }
        else
        {
            int days = HoldDays(town);
            string what = "PhobosRadioGoods_PromiseWhat".Translate(order.goodsText.Named("GOODS"), town.LabelCap.Named("TOWN")).Resolve();
            MailPromise promise = MailPromises.Make(TownGoodsDefOf.PhobosRadio_PromiseCollect, home.Parent, town, what, days);
            order.promise = promise.id;
            order.holdUntil = promise.dueAt;
            text = "PhobosRadioGoods_PlacedCollect".Translate(town.LabelCap.Named("TOWN"), order.goodsText.Named("GOODS"), days.Named("DAYS")).Resolve();
        }
        return text;
    }

    // ---- Paid from another town's account (the rest of MD18 slice C) ----

    /// <summary>The payment has landed at the ordering town: the order goes on, paid, its goods free to take. False when there is no such order waiting.</summary>
    internal static bool PaymentLanded(int id, int amount)
    {
        if (Store?.Find(id) is not { state: TownGoodsOrder.AwaitingPay } order || order.town is not { Destroyed: false } town || order.home is not { } home
            || !Find.Maps.Contains(home)) return false;
        order.paid = amount;
        order.awaiting = 0;
        string text = "PhobosRadioGoods_PaidNow".Translate(town.LabelCap.Named("TOWN"), amount.Named("SILVER"), Dispatch(order, town, home).Named("ORDER")).Resolve();
        Store.Changed();
        Messages.Message(text, new LookTargets(town), MessageTypeDefOf.PositiveEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.town-goods", null, "paid by transfer"))
            Seen.Note("radio.town-goods", null, order.townName + ": " + order.goodsText, "paid by transfer", new[] { new KeyValuePair<string, double>("silver", amount) });
        return true;
    }

    /// <summary>The payment cannot come (the owner's card): the order goes on unpaid, to be paid in the trade window, and a letter says why.</summary>
    internal static void PaymentFailed(int id, string why)
    {
        if (Store?.Find(id) is not { state: TownGoodsOrder.AwaitingPay } order) return;
        order.awaiting = 0;
        if (order.town is not { Destroyed: false } town || order.home is not { } home || !Find.Maps.Contains(home))
        {
            End(order, "PhobosRadioGoods_TownGone".Translate(order.townName.Named("TOWN")).Resolve(), "town gone");
            return;
        }
        string text = "PhobosRadioGoods_PayFailed".Translate(town.LabelCap.Named("TOWN"), why.Named("WHY"), Dispatch(order, town, home).Named("ORDER")).Resolve();
        Store.Changed();
        Find.LetterStack.ReceiveLetter("PhobosRadioGoods_PayFailedLabel".Translate(town.LabelCap.Named("TOWN")), text, LetterDefOf.NeutralEvent, new LookTargets(town), town.Faction);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.town-goods", null, "pay failed")) Seen.Note("radio.town-goods", null, order.townName + ": " + order.goodsText, "pay failed");
    }

    /// <summary>
    /// Puts the order's caravan or truck on the road, to arrive then: a truck's driver sells as the seller does (the town's trader, or since
    /// Radio 0.477.0 the shop the goods came from), a caravan as one of its caravans. Null, or why the order ended instead.
    /// </summary>
    static string? SendOn(TownGoodsOrder order, Settlement town, Map home, int arrive, int ambush, Faction? by)
    {
        Faction faction = town.Faction;
        TraderKindDef? sells = (TownSellers.Of(town, order.shop) ?? town.trader)?.TraderKind;
        // A faction with no caravan kind to send ends the order, saying so, rather than sending one of no kind (E14): the caravan way is refused
        // for it when ordering, so only a truck whose seller has no kind of its own, or a faction changed since, comes here.
        if ((order.way == WayTruck && sells != null ? sells : CaravanKinds.Pick(faction)) is not { } kind)
        {
            string why = "PhobosRadioGoods_NoCaravans".Translate(town.LabelCap.Named("TOWN")).Resolve();
            End(order, why, "no caravan kind");
            return why;
        }
        GameComponent_PhobosRadioDiplomacy.Current?.Order(new RadioTraderOrder(faction, home, kind, arrive, ambush, by, town.LabelCap)
            { free = true, goodsOrder = order.id, truckFrom = order.way == WayTruck ? town : null });
        return null;
    }

    /// <summary>
    /// The seller's stock as it is now: the town's own trader's, or a shop's (Radio 0.477.0); a shop the town no longer keeps gives way to the
    /// town's own. Reading the stock makes it where the game has thrown the last away (the stock study: it is renewed every 30 days, and an
    /// empty one at once), so the owner is asked for only after it.
    /// </summary>
    static ThingOwner CurrentStock(Settlement town, PhobosTownShopDef? shop = null)
    {
        Settlement_TraderTracker seller = TownSellers.Of(town, shop) ?? town.trader;
        _ = seller.StockListForReading;
        return seller.GetDirectlyHeldThings();
    }

    /// <summary>Goods in words: "20 steel and 2 packaged survival meals".</summary>
    internal static string GoodsText(IEnumerable<Thing> goods) => goods.GroupBy(static thing => thing.LabelNoCount)
        .Select(static group => group.Sum(static thing => thing.stackCount) + " " + group.Key).ToCommaList(useAnd: true);

    // ---- On the way ----

    /// <summary>Their caravan has come: the order's goods go to its trader, who sells them at the agreed price while it is here.</summary>
    internal static void Arrived(int id, Map map, Faction faction, HashSet<Pawn> before)
    {
        if (Store?.Find(id) is not { state: TownGoodsOrder.Travelling } order) return;
        Pawn? trader = map.mapPawns.SpawnedPawnsInFaction(faction).FirstOrDefault(pawn => !before.Contains(pawn) && pawn.TraderKind != null);
        if (trader?.inventory?.innerContainer == null)
        {
            End(order, "PhobosRadioGoods_NoTrader".Translate(order.townName.Named("TOWN")).Resolve(), "back on sale");
            return;
        }
        Hand(order, trader, "PhobosRadioGoods_Arrived", "arrived");
    }

    /// <summary>
    /// Their truck has come (MD17 #2): D'thorga Framework drives it in and parks it, and its driver sells the order's goods at the agreed price, as a
    /// caravan's trader would. False when it could not come now (no edge to enter by, or the town no longer keeps it): the order waits and tries again.
    /// </summary>
    internal static bool TruckArrives(RadioTraderOrder trip, Settlement town, Map map)
    {
        if (Store?.Find(trip.goodsOrder) is not { state: TownGoodsOrder.Travelling } order) return true;
        int stay = Mathf.RoundToInt(Rules.townGoodsTruckStayHours * GenDate.TicksPerHour);
        if (TownTrucks.Send(town, map, trip.kind!, TruckOwner, order.id, stay) is not { } driver) return false;
        Hand(order, driver, "PhobosRadioGoods_ArrivedTruck", "arrived truck");
        // Shot at on the road: its driver is the one there to be hurt, and is, for certain.
        if (trip.ambush == 1) GameComponent_PhobosRadioDiplomacy.Hurt(trip, map, new[] { driver }, static _ => true);
        return true;
    }

    /// <summary>Whether a truck of ours still has an order's goods to sell: asked by D'thorga Framework, so it knows when to drive home.</summary>
    internal static bool TruckWanted(int id) => Store?.Find(id) is { state: TownGoodsOrder.Arrived } order && order.goods.Any(order.Holds);

    /// <summary>The goods go to whoever sells them here, kept apart from their own stacks, at the agreed price.</summary>
    static void Hand(TownGoodsOrder order, Pawn carrier, string key, string variant)
    {
        // Not merged into the carrier's own stacks: each thing stays the one ordered, at its price.
        order.held.TryTransferAllToContainer(carrier.inventory.innerContainer, canMergeWithExistingStacks: false);
        order.carrier = carrier;
        order.state = TownGoodsOrder.Arrived;
        order.Prune();
        Store!.Changed();
        string text = key.Translate(order.townName.Named("TOWN"), GoodsText(order.goods).Named("GOODS")).Resolve();
        Messages.Message(text, new LookTargets(carrier.SpawnedParentOrMe), MessageTypeDefOf.PositiveEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.town-goods", carrier, variant)) Seen.Note("radio.town-goods", carrier, order.townName + ": " + order.goodsText, variant);
    }

    /// <summary>Their caravan was lost on the road: the goods with it. A story, not a refund (the owner's card): nothing had been paid.</summary>
    internal static void Lost(int id, Faction? ambushers)
    {
        if (Store?.Find(id) is not { state: TownGoodsOrder.Travelling } order) return;
        string goods = order.goodsText;
        LoseOrder(order, (ambushers == null
            ? "PhobosRadioGoods_LostText".Translate(order.townName.Named("TOWN"), goods.Named("GOODS"))
            : "PhobosRadioGoods_LostTextBy".Translate(order.townName.Named("TOWN"), goods.Named("GOODS"), ambushers.Name.Named("AMBUSHERS"))).Resolve(), "lost");
    }

    // ---- Rescue on the road (Radio 0.349.0, MD17 #3) ----

    /// <summary>The name our attacks on the road go by in D'thorga Framework's <see cref="RoadAmbushes"/>.</summary>
    internal const string RoadOwner = "radio.town-goods";

    /// <summary>
    /// Their caravan or truck, about to be lost, is attacked on the road instead (the owner's card, "window, then site"): halfway, where the colony
    /// can go to help. Only when the setting is on, the order still on the road, a home's stations hear the town, and there is somebody hostile to both
    /// and a place to put it; otherwise false, and it is lost as before. The storyteller's choices are untouched: the ambush was already rolled.
    /// </summary>
    internal static bool UnderAttack(RadioTraderOrder trip)
    {
        if (!RadioMod.Settings.saveAmbushedCouriers || Store?.Find(trip.goodsOrder) is not { state: TownGoodsOrder.Travelling } order
            || order.town is not { Destroyed: false } town || town.Faction is not { } faction || order.home is not { } home || !Find.Maps.Contains(home)) return false;
        if (!RadioDiplomacy.InReach(home).Any(link => link.Settlement == town)) return false;
        if (RoadAmbushes.AttackersFor(faction, trip.ambusher) is not { } attackers || WorldPlaces.FreeMiddle(home.Tile, town.Tile, 3) is not { } at) return false;
        int window = Mathf.RoundToInt(Rules.townGoodsRescueHours * GenDate.TicksPerHour);
        var news = new RoadAmbushNews(RoadOwner, order.id, faction, attackers, at, order.way == WayTruck ? Rules.townGoodsTruckCouriers : Rules.townGoodsCaravanCouriers,
            window, Mathf.RoundToInt(Rules.townGoodsLateDays * GenDate.TicksPerDay), Rules.townGoodsLateShare, StorytellerUtility.DefaultThreatPointsNow(home) * Rules.townGoodsRescuePoints);
        if (RoadAmbushes.Make(news, order.held) is not { } site) return false;
        order.state = TownGoodsOrder.UnderAttack;
        order.site = site;
        order.onwardTicks = TravelTicks(town, home, order.way) / 2;
        Store.Changed();
        string text = "PhobosRadioGoods_AttackText".Translate(order.townName.Named("TOWN"), order.goodsText.Named("GOODS"), attackers.Name.Named("ATTACKERS"),
            WorldPlaces.Describe(site.Tile).Named("PLACE"), window.ToStringTicksToPeriod().Named("TIME")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioGoods_AttackLabel".Translate(order.townName.Named("TOWN")), text, LetterDefOf.ThreatSmall, new LookTargets(site), faction);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.town-goods-rescue", null, "call")) Seen.Note("radio.town-goods-rescue", null, order.townName + ": " + order.goodsText, "call");
        return true;
    }

    /// <summary>D'thorga Framework tells how an attack ended: saved, the goods go on to the colony and the town thanks it; late, the order is lost.</summary>
    internal static void RoadEnded(int id, RoadAmbushEnd end, List<Thing> back)
    {
        if (Store?.Find(id) is not { state: TownGoodsOrder.UnderAttack } order) return;
        order.site = null;
        if (end == RoadAmbushEnd.Late || order.town is not { Destroyed: false } town || order.home is not { } home || !Find.Maps.Contains(home))
        {
            foreach (Thing thing in back) thing.Destroy();
            LoseOrder(order, "PhobosRadioGoods_HelpNeverCame".Translate(order.townName.Named("TOWN"), order.goodsText.Named("GOODS")).Resolve(), "rescue late");
            return;
        }
        // What came through, at the price agreed for its kind of thing (stacks may have joined on the ground).
        var priceOf = new Dictionary<ThingDef, float>();
        for (int i = 0; i < order.goods.Count && i < order.prices.Count; i++) priceOf[order.goods[i].def] = order.prices[i];
        order.goods.Clear();
        order.prices.Clear();
        foreach (Thing thing in back)
        {
            if (!order.held.TryAdd(thing, canMergeWithExistingStacks: false)) { thing.Destroy(); continue; }
            order.goods.Add(thing);
            order.prices.Add(priceOf.TryGetValue(thing.def, out float price) ? price : thing.MarketValue);
        }
        order.state = TownGoodsOrder.Travelling;
        Store.Changed();
        int goodwill = Rules.townGoodsRescueGoodwill;
        FactionThanks.Give(town.Faction, goodwill, RoadAmbushDefOf.PhobosRoad_Rescued);
        string text;
        if (order.goods.Count == 0)
        {
            text = "PhobosRadioGoods_SavedNothing".Translate(order.townName.Named("TOWN"), goodwill.Named("GOODWILL")).Resolve();
            LoseOrder(order, text, "rescued empty", letter: false);
        }
        else
        {
            SendOn(order, town, home, Find.TickManager.TicksGame + order.onwardTicks, 0, null);
            text = "PhobosRadioGoods_Saved".Translate(order.townName.Named("TOWN"), GoodsText(order.goods).Named("GOODS"), order.onwardTicks.ToStringTicksToPeriod().Named("TIME"),
                goodwill.Named("GOODWILL")).Resolve();
        }
        Find.LetterStack.ReceiveLetter("PhobosRadioGoods_SavedLabel".Translate(order.townName.Named("TOWN")), text, LetterDefOf.PositiveEvent, new LookTargets(town), town.Faction);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.town-goods-rescue", null, "saved")) Seen.Note("radio.town-goods-rescue", null, order.townName + ": " + order.goodsText, "saved");
    }

    /// <summary>An order that will never come: what was paid ahead comes back to the account (MD18), the goods are gone, the town writes.</summary>
    static void LoseOrder(TownGoodsOrder order, string text, string variant, bool letter = true)
    {
        string goods = order.goodsText;
        CreditUnion.Refund(order.town, order.town?.Faction, order.townName, order.paid);
        order.held.ClearAndDestroyContents();
        Store!.Remove(order);
        if (variant != "lost" && Seen.Wants("radio.town-goods-rescue", null, variant)) Seen.Note("radio.town-goods-rescue", null, order.townName + ": " + goods, variant);
        if (!letter) return;
        Find.LetterStack.ReceiveLetter("PhobosRadioGoods_LostLabel".Translate(order.townName.Named("TOWN")), text, LetterDefOf.NegativeEvent,
            order.town is { Destroyed: false } town ? new LookTargets(town) : LookTargets.Invalid, order.town?.Faction);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioGoods_LogLost".Translate(order.townName.Named("TOWN"), goods.Named("GOODS")).Resolve());
        if (variant == "lost" && Seen.Wants("radio.town-goods", null, "lost")) Seen.Note("radio.town-goods", null, order.townName + ": " + goods, "lost");
    }

    /// <summary>How many of a good are on their way to a home, or held for it, in every order (Radio 0.567.0).</summary>
    internal static int OnOrder(Map home, ThingDef what) => Store is not { Holding: true } store ? 0
        : store.Orders.Where(order => order.home == home).SelectMany(static order => order.goods).Where(thing => thing is { Destroyed: false } && thing.def == what).Sum(static thing => thing.stackCount);

    // ---- The trade window ----

    /// <summary>Whether any order holds goods now: every trade-window patch returns at once while none does.</summary>
    internal static bool Holding => Store is { Holding: true };

    /// <summary>The order whose goods this is, still held for it; null for anything else.</summary>
    internal static TownGoodsOrder? OrderOf(Thing thing) => Store?.OrderOf(thing);

    /// <summary>
    /// The trade window's buying price for a row of an order's goods: the agreed price, with the delivery charge shared over the goods by their
    /// worth, so buying all of them pays the total shown when ordering. Not capped: it is the price agreed. Every other row as it was.
    /// </summary>
    internal static float BuyPrice(Tradeable row, float price)
    {
        if (!Holding || row.thingsTrader.Count == 0 || OrderOf(row.thingsTrader[0]) is not { } order) return price;
        Thing thing = row.thingsTrader[0];
        int at = order.goods.IndexOf(thing);
        // MD18: paid ahead from the colony's account, the goods are free to take.
        if (at >= 0 && order.paid > 0) return 0f;
        return at < 0 ? price : order.prices[at] * order.Factor;
    }

    /// <summary>Goods of different orders, or an order's goods and anything else, never share a row of the trade window: each has its own price.</summary>
    internal static bool SameRow(Thing a, Thing b) => OrderOf(a) == OrderOf(b);

    static readonly Action<TradeDeal, Thing, Transactor> addToTradeables =
        AccessTools.MethodDelegate<Action<TradeDeal, Thing, Transactor>>(AccessTools.Method(typeof(TradeDeal), "AddToTradeables"));

    /// <summary>
    /// The trade window opens: an order's goods are on sale from whoever holds them for the colony, their caravan's trader or the town itself.
    /// The game lists neither (a trader's own pack while trading, nor anything outside a town's shop), so they are added here, once each.
    /// </summary>
    internal static void AddToDeal(TradeDeal deal)
    {
        if (!Holding || TradeSession.giftMode || TradeSession.trader is not { } trader) return;
        foreach (TownGoodsOrder order in Store!.Orders)
        {
            if (!order.SoldBy(trader)) continue;
            foreach (Thing thing in order.goods)
                if (order.Holds(thing) && !deal.AllTradeables.Any(row => row.thingsTrader.Contains(thing))) addToTradeables(deal, thing, Transactor.Trader);
        }
    }

    /// <summary>A row is about to change hands: the order it is of, to look at once it has.</summary>
    internal static int Buying(Tradeable row) =>
        Holding && row.ActionToDo == TradeAction.PlayerBuys && row.thingsTrader.Count > 0 && OrderOf(row.thingsTrader[0]) is { } order ? order.id : 0;

    /// <summary>A row of an order's goods has changed hands: what is left is counted from the goods themselves; all bought, the order is done.</summary>
    internal static void Bought(int id)
    {
        if (id == 0 || Store?.Find(id) is not { } order) return;
        order.Prune();
        Store.Changed();
        if (Seen.Wants("radio.town-goods", null, "bought")) Seen.Note("radio.town-goods", null, order.townName + ": " + order.goodsText, "bought");
        if (order.goods.Count > 0) return;
        if (order.promise > 0 && MailPromises.WithId(order.promise) is { } promise) MailPromises.Keep(promise);
        Store.Remove(order);
        string text = "PhobosRadioGoods_AllBought".Translate(order.townName.Named("TOWN"), order.goodsText.Named("GOODS")).Resolve();
        Messages.Message(text, MessageTypeDefOf.PositiveEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.town-goods", null, order.way == WayCollect ? "collected" : "all bought"))
            Seen.Note("radio.town-goods", null, order.townName + ": " + order.goodsText, order.way == WayCollect ? "collected" : "all bought");
    }

    // ---- The hourly look ----

    /// <summary>Once a game hour, for each open order: a caravan that never came or has gone, a hold run out, a town gone.</summary>
    internal static void Look(TownGoodsOrder order)
    {
        bool townGone = order.town is not { Destroyed: false } town || town.Faction == null || town.Faction.HostileTo(Faction.OfPlayer);
        switch (order.state)
        {
            case TownGoodsOrder.Travelling:
                if (GameComponent_PhobosRadioDiplomacy.Current?.HasGoodsOrder(order.id) != true)
                    End(order, "PhobosRadioGoods_NeverCame".Translate(order.townName.Named("TOWN"), order.goodsText.Named("GOODS")).Resolve(), "back on sale");
                break;
            case TownGoodsOrder.Arrived:
                order.Prune();
                if (order.goods.Count == 0) Store?.Remove(order);
                else if (order.carrier is not { Dead: false } carrier || !carrier.SpawnedOrAnyParentSpawned || carrier.MapHeld != order.home || townGone)
                    End(order, "PhobosRadioGoods_LeftUnbought".Translate(order.townName.Named("TOWN"), GoodsText(order.goods).Named("GOODS")).Resolve(), "back on sale");
                break;
            case TownGoodsOrder.UnderAttack:
                // The place went without telling us (removed by another mod, or a load that lost it): the order is lost.
                if (order.site is not { Destroyed: false })
                    LoseOrder(order, "PhobosRadioGoods_HelpNeverCame".Translate(order.townName.Named("TOWN"), order.goodsText.Named("GOODS")).Resolve(), "rescue late");
                break;
            case TownGoodsOrder.AwaitingPay:
                // The town is gone or hostile: the goods with it; a payment still on its way comes back when it lands (no order waits for it).
                if (townGone) End(order, "PhobosRadioGoods_TownGone".Translate(order.townName.Named("TOWN")).Resolve(), "town gone");
                // No payment on its way any more (a record lost to another mod or an old load): the order goes on unpaid.
                else if (!CreditUnion.Paying(order.id)) PaymentFailed(order.id, "PhobosRadioGoods_PayVanished".Translate().Resolve());
                break;
            case TownGoodsOrder.Holding:
                order.Prune();
                if (order.goods.Count == 0) Store?.Remove(order);
                else if (townGone) End(order, "PhobosRadioGoods_TownGone".Translate(order.townName.Named("TOWN")).Resolve(), "town gone");
                else if (order.shop is { } shop && !shop.KeptAt(order.town!)) ShopClosed(order, order.town!, shop);
                else if (Find.TickManager.TicksAbs > order.holdUntil) Missed(order);
                break;
        }
    }

    /// <summary>
    /// The shop that held an order has closed (a shipyard's hall shut; Radio 0.567.0): the town's own trader hands the goods over from now on, at the price
    /// agreed. Where that one trades only with those who hold a title's permit, the order ends, and costs no goodwill.
    /// </summary>
    static void ShopClosed(TownGoodsOrder order, Settlement town, PhobosTownShopDef shop)
    {
        NamedArgument at = town.LabelCap.Named("TOWN"), name = shop.label.Named("SHOP"), goods = GoodsText(order.goods).Named("GOODS");
        if (town.TraderKind is not { permitRequiredForTrading: null })
        {
            End(order, "PhobosRadioGoods_ShopClosedOff".Translate(name, at, goods).Resolve(), "shop closed");
            return;
        }
        order.shop = null;
        string text = "PhobosRadioGoods_ShopClosed".Translate(name, at, goods).Resolve();
        Messages.Message(text, new LookTargets(town), MessageTypeDefOf.NeutralEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
    }

    /// <summary>The colony did not come in time: the goods go back on sale and the town thinks a little less of it (the owner's card).</summary>
    static void Missed(TownGoodsOrder order)
    {
        string goods = GoodsText(order.goods);
        int goodwill = Rules.townGoodsMissedGoodwill;
        WorldPost.Goodwill(order.town?.Faction, -goodwill);
        End(order, "PhobosRadioGoods_Missed".Translate(order.townName.Named("TOWN"), goods.Named("GOODS"), (-goodwill).Named("GOODWILL")).Resolve(), "missed");
    }

    /// <summary>
    /// The order ends with goods unbought: back on sale in the town's shop as it is now (never the one captured when ordering, which a restock
    /// may have thrown away), from wherever they are; with the town gone, they are gone with it. A trader who died here leaves them where they lie.
    /// </summary>
    static void End(TownGoodsOrder order, string text, string variant)
    {
        // MD18: paid ahead, what was not bought comes back to the account at the price agreed, never more than was paid.
        if (order.paid > 0) CreditUnion.Refund(order.town, order.town?.Faction, order.townName, Math.Min(order.paid, order.UnboughtWorth));
        if (order.town is { Destroyed: false } town && town.trader != null)
        {
            ThingOwner stock = CurrentStock(town, order.shop);
            foreach (Thing thing in order.goods.ToList())
                if (order.Holds(thing) && order.carrier is not { Dead: true }) thing.holdingOwner.TryTransferToContainer(thing, stock, thing.stackCount);
        }
        order.held.ClearAndDestroyContents();
        Store?.Remove(order);
        Messages.Message(text, order.town is { Destroyed: false } there ? new LookTargets(there) : LookTargets.Invalid, variant == "missed" ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.town-goods", null, variant)) Seen.Note("radio.town-goods", null, order.townName + ": " + order.goodsText, variant);
    }
}

/// <summary>
/// One order of goods from a town (Radio 0.341.0, MD17): the town, the home, the way, the goods and the price agreed for each, the delivery
/// charge, and where it stands. Holds the goods itself until they reach their caravan's trader; after that, it knows them by reference. Saved.
/// </summary>
public sealed class TownGoodsOrder : IExposable, IThingHolder
{
    /// <summary>Where it stands: on the road (goods held here), with their caravan's trader on the home map, held at the town, or under attack on
    /// the road with its goods at the place of the attack (Radio 0.349.0, MD17 #3). Saved: a new state goes last.</summary>
    public const int Travelling = 0, Arrived = 1, Holding = 2, UnderAttack = 3, AwaitingPay = 4;

    /// <summary>The rest of MD18 slice C: set aside at the town while a payment from another town's account is on its way, and how much it is.</summary>
    public int awaiting;

    /// <summary>The town's shop the goods come from (Radio 0.477.0, town shops by radio), or null for its own trader.</summary>
    public PhobosTownShopDef? shop;

    /// <summary>MD17 #3: the place of the attack, while it is under attack; and how long the rest of the way takes once saved.</summary>
    public WorldObject? site;
    public int onwardTicks;

    public int id;
    public Settlement? town;
    public string townName = "";
    public Map? home;
    public int way;
    public int state;
    /// <summary>The goods while the order holds them itself (on the road, or held at the town). Never ticked: food keeps, as in a town's shop.</summary>
    public ThingOwner<Thing> held;
    /// <summary>Every thing ordered and still unbought, wherever it is, and the agreed price for one of each, by the same place in the list.</summary>
    public List<Thing> goods = new();
    public List<float> prices = new();
    public int charge;
    public string goodsText = "";
    /// <summary>Their caravan's trader, once it has come.</summary>
    public Pawn? carrier;
    /// <summary>The ledger's promise to collect, and when the hold runs out (absolute ticks).</summary>
    public int promise;
    public long holdUntil;

    public TownGoodsOrder() => held = new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);

    public TownGoodsOrder(int id, Settlement town, Map home, int way) : this()
    {
        this.id = id;
        this.town = town;
        townName = town.LabelCap;
        this.home = home;
        this.way = way;
        state = way == TownGoods.WayCollect ? Holding : Travelling;
    }

    /// <summary>The goods' worth at the agreed prices, the charge left out.</summary>
    public float GoodsTotal
    {
        get
        {
            float total = 0f;
            for (int i = 0; i < goods.Count; i++) total += goods[i].stackCount * prices[i];
            return total;
        }
    }

    /// <summary>The charge shared over the goods by their worth, as a factor on each price: fixed when ordering, as the window showed it.</summary>
    public float Factor => factor > 0f ? factor : 1f;

    float factor;

    /// <summary>MD18: silver paid ahead from the colony's account at the town; 0 when the order is paid in the trade window.</summary>
    public int paid;

    /// <summary>What the goods still held for the colony are worth at the agreed prices, the charge shared in, rounded up.</summary>
    public int UnboughtWorth
    {
        get
        {
            float total = 0f;
            for (int i = 0; i < goods.Count; i++) if (Holds(goods[i])) total += goods[i].stackCount * prices[i];
            return Mathf.CeilToInt(total * Factor);
        }
    }

    /// <summary>Fixes the charge's share once the goods and the charge are known, before anything is bought.</summary>
    public void FixPrices()
    {
        float total = GoodsTotal;
        factor = total > 0f ? 1f + charge / total : 1f;
    }

    /// <summary>Whether this thing is still the order's, where the order keeps it.</summary>
    public bool Holds(Thing thing) => thing is { Destroyed: false } && thing.holdingOwner is { } owner
        && (owner == held || (state == Arrived && carrier != null && owner == carrier.inventory?.innerContainer));

    /// <summary>Whether this trader sells the order's goods: the caravan's trader that brought them, or the seller at the town holding them
    /// (the town itself, or since Radio 0.477.0 its shop the goods came from).</summary>
    public bool SoldBy(ITrader trader) => state switch
    {
        Arrived => trader == carrier,
        Holding => shop == null ? trader == town : trader is TownShopTrader { Shop: { } at } && at.settlement == town && at.def == shop,
        _ => false,
    };

    /// <summary>Drops what is no longer the order's: bought, eaten, destroyed.</summary>
    public void Prune()
    {
        // Under attack, the goods are at the place of the attack: the order knows them again only if they are saved.
        if (state == UnderAttack) return;
        for (int i = goods.Count - 1; i >= 0; i--)
        {
            if (Holds(goods[i])) continue;
            goods.RemoveAt(i);
            prices.RemoveAt(i);
        }
    }

    public IThingHolder? ParentHolder => null;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

    public ThingOwner GetDirectlyHeldThings() => held;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) Prune();
        Scribe_Values.Look(ref id, "PhobosId");
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_Values.Look(ref townName, "PhobosTownName", "");
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_Values.Look(ref way, "PhobosWay");
        Scribe_Values.Look(ref state, "PhobosState");
        Scribe_Deep.Look(ref held, "PhobosHeld", this);
        Scribe_Collections.Look(ref goods, "PhobosGoods", LookMode.Reference);
        Scribe_Collections.Look(ref prices, "PhobosPrices", LookMode.Value);
        Scribe_Values.Look(ref charge, "PhobosCharge");
        Scribe_Values.Look(ref factor, "PhobosFactor");
        Scribe_Values.Look(ref paid, "PhobosPaid");
        Scribe_Values.Look(ref awaiting, "PhobosAwaiting");
        Scribe_Values.Look(ref goodsText, "PhobosGoodsText", "");
        Scribe_References.Look(ref carrier, "PhobosCarrier");
        Scribe_Values.Look(ref promise, "PhobosPromise");
        Scribe_Values.Look(ref holdUntil, "PhobosHoldUntil");
        Scribe_References.Look(ref site, "PhobosSite");
        Scribe_Values.Look(ref onwardTicks, "PhobosOnwardTicks");
        Scribe_Defs.Look(ref shop, "PhobosShop");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            held ??= new ThingOwner<Thing>(this, oneStackOnly: false, LookMode.Deep);
            goods ??= new List<Thing>();
            prices ??= new List<float>();
            // A thing gone since (a reference that did not come back) is dropped with its price.
            if (prices.Count != goods.Count) prices = Enumerable.Repeat(prices.FirstOrDefault(), goods.Count).ToList();
            for (int i = goods.Count - 1; i >= 0; i--)
            {
                if (goods[i] != null) continue;
                goods.RemoveAt(i);
                prices.RemoveAt(i);
            }
        }
    }
}

/// <summary>
/// The orders of goods from towns (Radio 0.341.0, MD17). Saved under PhobosRadio_TownGoods. Keeps, never saved, which order each held thing is
/// of, for the trade window's patches. Cost: once a game hour while any order is open; nothing otherwise.
/// </summary>
public class GameComponent_PhobosTownGoods : GameComponent
{
    List<TownGoodsOrder> orders = new();
    int nextId = 1;
    /// <summary>Each thing an open order has, to its order: rebuilt when an order changes. Never saved.</summary>
    readonly Dictionary<Thing, TownGoodsOrder> index = new();
    bool stale = true;

    // Radio 0.343.0 (MD17 #2): D'thorga Framework asks whether a truck of ours still has goods to sell, by this name.
    // Radio 0.349.0 (MD17 #3): and tells how an attack on the road ended, by this name.
    public GameComponent_PhobosTownGoods(Game game)
    {
        TownTrucks.Register(TownGoods.TruckOwner, TownGoods.TruckWanted);
        RoadAmbushes.Register(TownGoods.RoadOwner, TownGoods.RoadEnded);
    }

    public static GameComponent_PhobosTownGoods? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosTownGoods>();

    public IReadOnlyList<TownGoodsOrder> Orders => orders;

    public bool Holding => orders.Count > 0;

    public int NextId() => nextId++;

    public TownGoodsOrder? Find(int id) => orders.Find(order => order.id == id);

    public void Add(TownGoodsOrder order)
    {
        orders.Add(order);
        stale = true;
    }

    public void Remove(TownGoodsOrder order)
    {
        orders.Remove(order);
        stale = true;
    }

    /// <summary>An order's goods have moved or changed hands.</summary>
    public void Changed() => stale = true;

    public TownGoodsOrder? OrderOf(Thing thing)
    {
        if (stale)
        {
            index.Clear();
            foreach (TownGoodsOrder order in orders)
                foreach (Thing each in order.goods)
                    index[each] = order;
            stale = false;
        }
        return index.TryGetValue(thing, out TownGoodsOrder? found) && found.Holds(thing) ? found : null;
    }

    public override void GameComponentTick()
    {
        if (orders.Count == 0 || Verse.Find.TickManager.TicksGame % GenDate.TicksPerHour != 0) return;
        foreach (TownGoodsOrder order in orders.ToList()) TownGoods.Look(order);
        stale = true;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref orders, "PhobosRadio_TownGoods", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosRadio_TownGoodsNextId", 1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            orders ??= new List<TownGoodsOrder>();
            orders.RemoveAll(static order => order == null || order.home == null);
            stale = true;
        }
    }
}

[DefOf]
public static class TownGoodsDefOf
{
    public static PhobosMailPromiseDef PhobosRadio_PromiseCollect = null!;

    static TownGoodsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TownGoodsDefOf));
}

/// <summary>An order's goods, held for the colony, are on sale from whoever holds them (MD17): added after the game lists the trader's own goods.</summary>
[HarmonyPatch(typeof(TradeDeal), "AddAllTradeables")]
internal static class Patch_TradeDeal_AddAllTradeables_TownGoods
{
    static void Postfix(TradeDeal __instance) => TownGoods.AddToDeal(__instance);
}

/// <summary>An order's goods never share a trade-window row with anything else, so each keeps its agreed price (MD17). Only ever says no.</summary>
[HarmonyPatch(typeof(TransferableUtility), nameof(TransferableUtility.TransferAsOne))]
internal static class Patch_TransferableUtility_TransferAsOne_TownGoods
{
    static void Postfix(Thing a, Thing b, ref bool __result)
    {
        if (__result && TownGoods.Holding && !TownGoods.SameRow(a, b)) __result = false;
    }
}

/// <summary>
/// An order's goods can be bought from whoever brought them, though their kind of trader does not deal in such things (Radio 0.567.0): the game's window
/// greys out a row its trader's kind would not trade, and a caravan is rarely of the kind the goods came from. Only ever says yes, and only to an order's.
/// </summary>
[HarmonyPatch(typeof(Tradeable), nameof(Tradeable.TraderWillTrade), MethodType.Getter)]
internal static class Patch_Tradeable_TraderWillTrade_TownGoods
{
    static void Postfix(Tradeable __instance, ref bool __result)
    {
        if (!__result && TownGoods.Holding && __instance.thingsTrader.Count > 0 && TownGoods.OrderOf(__instance.thingsTrader[0]) != null) __result = true;
    }
}

/// <summary>An order waiting for its caller to sit at the radio desk (Radio 0.346.0, MD18 slice A). Nothing leaves the shop before then.</summary>
public class TownGoodsErrand : DeskErrand
{
    public Settlement? town;
    public Map? home;
    public int way;
    public bool payAhead;
    /// <summary>The account paying ahead, by id, when not the one at the ordering town (0: that one).</summary>
    public int payFrom;
    public List<Thing> things = new();
    public List<int> counts = new();
    /// <summary>The town's shop the goods come from (Radio 0.477.0), or null for its own trader.</summary>
    public PhobosTownShopDef? shop;

    public override string? Run(Pawn pawn, Thing desk)
    {
        if (town == null || home == null) return Interrupted(pawn);
        var picks = new List<(Thing, int)>();
        for (int i = 0; i < things.Count && i < counts.Count; i++) if (things[i] != null) picks.Add((things[i], counts[i]));
        if (Seen.Wants("radio.desk-call", pawn, "town-goods")) Seen.Note("radio.desk-call", pawn, town.LabelCap + " from " + desk.LabelShort, "town-goods");
        return TownGoods.Place(town, home, pawn, way, picks, payAhead, payFrom, shop);
    }

    public override string Going(Pawn pawn) =>
        "PhobosRadioGoods_GoingToDesk".Translate(pawn.LabelShort.Named("PAWN"), (town?.LabelCap ?? "?").Named("TOWN")).Resolve();

    public override string Interrupted(Pawn pawn) =>
        "PhobosRadioGoods_DeskInterrupted".Translate(pawn.LabelShort.Named("PAWN"), (town?.LabelCap ?? "?").Named("TOWN")).Resolve();

    public override void ExposeData()
    {
        Scribe_References.Look(ref town, "PhobosRadio_Town");
        Scribe_References.Look(ref home, "PhobosRadio_Home");
        Scribe_Values.Look(ref way, "PhobosRadio_Way");
        Scribe_Values.Look(ref payAhead, "PhobosRadio_PayAhead");
        Scribe_Values.Look(ref payFrom, "PhobosRadio_PayFrom");
        Scribe_Collections.Look(ref things, "PhobosRadio_Things", LookMode.Reference);
        Scribe_Collections.Look(ref counts, "PhobosRadio_Counts", LookMode.Value);
        Scribe_Defs.Look(ref shop, "PhobosRadio_Shop");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) { things ??= new(); counts ??= new(); }
    }
}
