using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Phobos.Framework.Items;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>When each settlement can next sell each fluid in bulk. Saved: nothing else knows it.</summary>
public class GameComponent_PhobosBulkOrders : GameComponent
{
    Dictionary<string, int> nextSaleTick = new();

    public GameComponent_PhobosBulkOrders(Game game)
    {
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref nextSaleTick, "PhobosBulkNextSale", LookMode.Value, LookMode.Value);
        nextSaleTick ??= new Dictionary<string, int>();
    }

    public int NextSale(string key) => nextSaleTick.TryGetValue(key, out int tick) ? tick : 0;

    public void Record(string key, int tick) => nextSaleTick[key] = tick;
}

/// <summary>One fluid a settlement will sell, at the game's own buying price for one of its items.</summary>
public sealed class BulkOffer
{
    public PhobosTankContentsDef Fluid = null!;
    public Port_Items Port = null!;
    public float PricePerItem;
    /// <summary>One unspawned item, for the game's price and its count control.</summary>
    public Thing Sample = null!;
}

/// <summary>
/// Buying a fluid in bulk at a settlement the player has travelled to, with the tanker in the caravan (owner, 9 Nov 2026: the player should have
/// reasons to go out and explore). It does not touch the trade window, which many mods patch: the game's own price and trader rules are
/// read and the silver and fluid change hands here. It only buys, so it can never make money. Gizmos call these; nothing else changes the tank.
/// </summary>
public static class BulkOrders
{
    /// <summary>The town, or since Framework 0.738.0 any trader place (a travelling guild), the tanker's caravan stands at to trade now.</summary>
    public static MapParent? VisitedSettlement(VehiclePawn vehicle) =>
        vehicle.GetVehicleCaravan() is { } caravan && !VehicleMotion.Moving(caravan) ? TradePlaces.VisitedNow(caravan) : null;

    /// <summary>Who sells there: the town or the trader place itself.</summary>
    static ITrader? Seller(MapParent settlement) => TradePlaces.Trader(settlement);

    static GameComponent_PhobosBulkOrders? Ledger => Current.Game?.GetComponent<GameComponent_PhobosBulkOrders>();

    static string LedgerKey(MapParent settlement, PhobosTankContentsDef fluid) => settlement.ID + "/" + fluid.defName;

    /// <summary>
    /// Who talks the order through: the best negotiator in the caravan, or (Framework 0.400.2, the owner's report of 2 Dec 2026) with nobody
    /// aboard, the colonist on the radio line for this vehicle's trade at this town.
    /// </summary>
    static Pawn? Negotiator(VehiclePawn vehicle, MapParent settlement) =>
        (vehicle.GetVehicleCaravan() is { } caravan ? BestCaravanPawnUtility.FindBestNegotiator(caravan, settlement.Faction, Seller(settlement)?.TraderKind) : null)
        ?? ByRadio(vehicle, settlement)?.OnTheLine;

    /// <summary>The open call to this town for this vehicle's convoy, whichever of its vehicles it was asked for (Framework 0.404.0), or null.</summary>
    static Phobos.Framework.Trade.RemoteTradeAsk? ByRadio(VehiclePawn vehicle, MapParent settlement) =>
        vehicle.GetVehicleCaravan() is { } caravan ? TownCalls.OpenAt(caravan, settlement) : null;

    /// <summary>Why this settlement will not take a bulk order at all, in-world, or null.</summary>
    public static string? SettlementRefusal(VehiclePawn vehicle, MapParent settlement)
    {
        if (Seller(settlement) is not { CanTradeNow: true, TraderKind: not null }) return "PhobosVehicleSystems_TankBulkNotTrading".Translate(settlement.LabelCap.Named("SETTLEMENT")).Resolve();
        if (Negotiator(vehicle, settlement) == null)
            return ByRadio(vehicle, settlement) is { } ask
                ? ask.Why ?? "PhobosVehicleSystems_TankBulkWaitRadio".Translate().Resolve()
                : "PhobosVehicleSystems_TankBulkNoNegotiator".Translate().Resolve();
        return null;
    }

    /// <summary>What this settlement deals in that this tank can hold, by the game's own rule for what its trader handles.</summary>
    public static List<BulkOffer> Offers(CompPhobosTank tank, MapParent settlement)
    {
        var offers = new List<BulkOffer>();
        Pawn? negotiator = Negotiator(tank.Vehicle, settlement);
        TraderKindDef? kind = Seller(settlement)?.TraderKind;
        if (negotiator == null || kind == null) return offers;
        foreach (PhobosTankContentsDef fluid in tank.ContentsChoices())
        {
            Port_Items? port = fluid.ports.OfType<Port_Items>().FirstOrDefault(p => p.thing != null);
            if (port == null || !kind.WillTrade(port.thing!)) continue;
            Thing sample = ThingMaker.MakeThing(port.thing, GenStuff.DefaultStuffFor(port.thing));
            float priceType = kind.PriceTypeFor(port.thing, TradeAction.PlayerBuys).PriceMultiplier();
            float price = TradeUtility.GetPricePlayerBuy(sample, priceType, 1f, negotiator.GetStatValue(StatDefOf.TradePriceImprovement), Seller(settlement)!.TradePriceImprovementOffsetForPlayer);
            offers.Add(new BulkOffer { Fluid = fluid, Port = port, PricePerItem = price, Sample = sample });
        }
        return offers;
    }

    /// <summary>Why this fluid cannot be ordered into the selected compartment now, in-world, or null.</summary>
    public static string? OfferRefusal(CompPhobosTank tank, MapParent settlement, BulkOffer offer)
    {
        int days = BulkOrderRule.DaysUntilRestock(Ledger?.NextSale(LedgerKey(settlement, offer.Fluid)) ?? 0, Find.TickManager.TicksGame, GenDate.TicksPerDay);
        if (days > 0) return "PhobosVehicleSystems_TankBulkSoldOut".Translate(days.Named("DAYS")).Resolve();
        // As the pump refuses to load it: a burst tank would lose the load the moment it was paid for.
        if (!tank.ShellTakesLoad) return "PhobosVehicleSystems_TankHoled".Translate().Resolve();
        // Fluid the compartment already holds can be topped up; anything else goes through the tank's own rules.
        if (tank.Contents != offer.Fluid || !tank.CanTopUp)
        {
            string? refused = tank.CannotHold(offer.Fluid);
            if (refused != null) return refused;
        }
        if (BulkOrderRule.MaxItems(tank.SpaceFor(offer.Fluid), offer.Port.unitsPerItem) <= 0) return "PhobosVehicleSystems_TankBulkNoRoom".Translate().Resolve();
        return null;
    }

    /// <summary>All the silver the caravan carries.</summary>
    public static int Silver(VehiclePawn vehicle)
    {
        if (vehicle.GetVehicleCaravan() is not { } caravan) return 0;
        return Stacks.Count(CaravanInventoryUtility.AllInventoryItems(caravan).Where(t => t.def == ThingDefOf.Silver));
    }

    /// <summary>Takes the silver and fills the selected compartment; false (with the reason said) if anything has changed since the menu opened.</summary>
    public static bool Buy(CompPhobosTank tank, MapParent settlement, BulkOffer offer, float units)
    {
        VehiclePawn vehicle = tank.Vehicle;
        string? refused = SettlementRefusal(vehicle, settlement) ?? OfferRefusal(tank, settlement, offer);
        int cost = BulkOrderRule.Cost(offer.PricePerItem, units, offer.Port.unitsPerItem);
        if (refused == null && units > tank.SpaceFor(offer.Fluid)) refused = "PhobosVehicleSystems_TankBulkNoRoom".Translate().Resolve();
        if (refused == null && Silver(vehicle) < cost) refused = "PhobosVehicleSystems_TankBulkTooDear".Translate().Resolve();
        if (refused != null || vehicle.GetVehicleCaravan() is not { } caravan)
        {
            Messages.Message(refused ?? "", MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        Stacks.Spend(CaravanInventoryUtility.AllInventoryItems(caravan).Where(t => t.def == ThingDefOf.Silver), cost);
        tank.ReceiveBulk(offer.Fluid, units);
        if (TradePlaces.IsTraderPlace(settlement) && Seen.Wants("vehicles.trader-place", vehicle, "bulk")) Seen.Note("vehicles.trader-place", vehicle, settlement.LabelCap, "bulk");
        // Framework 0.400.2: bought over the radio, the trade stop counts it as traded.
        if (ByRadio(vehicle, settlement) is { } byRadio)
        {
            byRadio.NoteTraded();
            if (Seen.Wants("vehicles.bulk-by-radio", vehicle)) Seen.Note("vehicles.bulk-by-radio", vehicle, settlement.LabelCap);
        }
        Ledger?.Record(LedgerKey(settlement, offer.Fluid), Find.TickManager.TicksGame + tank.Props.bulkRestockDays * GenDate.TicksPerDay);
        Messages.Message("PhobosVehicleSystems_TankBulkBought".Translate(vehicle.LabelShort.Named("VEHICLE"), units.ToString("N0").Named("UNITS"), offer.Fluid.unitLabel.Named("UNIT"), offer.Fluid.label.Named("CONTENTS"), cost.Named("COST")), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
        return true;
    }

    // ---- Selling (Framework 0.401.0; docs/development/vehicle-bulk-tanker.md, "Bulk selling", the owner's cards of 2 Dec 2026) ----

    /// <summary>
    /// What this town would pay for the selected compartment's fluid, a whole item at a time: the game's own selling price by the negotiator's
    /// skill ("The game's sell price"), less for a poorer load ("Cheaper by quality"); null when the compartment is empty, its fluid has no item
    /// form, or the town's trader would not buy those items.
    /// </summary>
    public static BulkOffer? SaleOffer(CompPhobosTank tank, MapParent settlement)
    {
        if (tank.Contents is not { } fluid || tank.Amount <= 0f || Seller(settlement)?.TraderKind is not { } kind) return null;
        if (Negotiator(tank.Vehicle, settlement) is not { } negotiator) return null;
        Port_Items? port = fluid.ports.OfType<Port_Items>().FirstOrDefault(p => p.thing != null);
        if (port == null || !kind.WillTrade(port.thing!)) return null;
        Thing sample = ThingMaker.MakeThing(port.thing, GenStuff.DefaultStuffFor(port.thing));
        float priceType = kind.PriceTypeFor(port.thing, TradeAction.PlayerSells).PriceMultiplier();
        float price = TradeUtility.GetPricePlayerSell(sample, priceType, 1f, negotiator.GetStatValue(StatDefOf.TradePriceImprovement),
            Seller(settlement)!.TradePriceImprovementOffsetForPlayer, 0f, 0f) * BulkOrderRule.SaleQualityFactor(tank.Quality);
        return new BulkOffer { Fluid = fluid, Port = port, PricePerItem = price, Sample = sample };
    }

    /// <summary>The silver in the town's own trade stock: all it can pay ("What its silver pays").</summary>
    public static int TownSilver(MapParent settlement) => TradePlaces.Silver(settlement);

    /// <summary>The most whole items of this offer the town takes now.</summary>
    public static int MaxSaleItems(CompPhobosTank tank, MapParent settlement, BulkOffer offer) =>
        BulkOrderRule.MaxSaleItems(tank.Amount, offer.Port.unitsPerItem, TownSilver(settlement), offer.PricePerItem);

    /// <summary>Why the selected compartment cannot be sold to this town now, in-world, or null.</summary>
    public static string? SaleRefusal(CompPhobosTank tank, MapParent settlement)
    {
        if (SettlementRefusal(tank.Vehicle, settlement) is { } refused) return refused;
        if (tank.Contents == null || tank.Amount <= 0f) return "PhobosVehicleSystems_TankBulkSaleEmpty".Translate().Resolve();
        if (SaleOffer(tank, settlement) is not { } offer)
            return "PhobosVehicleSystems_TankBulkSaleNotWanted".Translate(settlement.LabelCap.Named("SETTLEMENT"), tank.Contents.label.Named("CONTENTS")).Resolve();
        // The same wait as buying, shared per town and fluid (the owner's card).
        int days = BulkOrderRule.DaysUntilRestock(Ledger?.NextSale(LedgerKey(settlement, offer.Fluid)) ?? 0, Find.TickManager.TicksGame, GenDate.TicksPerDay);
        if (days > 0) return "PhobosVehicleSystems_TankBulkSaleWait".Translate(days.Named("DAYS")).Resolve();
        if (MaxSaleItems(tank, settlement, offer) <= 0) return "PhobosVehicleSystems_TankBulkSaleNoSilver".Translate(settlement.LabelCap.Named("SETTLEMENT")).Resolve();
        return null;
    }

    /// <summary>
    /// Sells these items' worth of the selected compartment: the town takes them into its stock as items and pays from its own silver into the
    /// tanker; the game is told of the trade, as the trade window tells it. False (with the reason said) if anything changed since the window
    /// opened.
    /// </summary>
    public static bool Sell(CompPhobosTank tank, MapParent settlement, int items)
    {
        VehiclePawn vehicle = tank.Vehicle;
        string? refused = SaleRefusal(tank, settlement);
        BulkOffer? offer = refused == null ? SaleOffer(tank, settlement) : null;
        if (refused == null && (offer == null || items <= 0 || items > MaxSaleItems(tank, settlement, offer)))
            refused = "PhobosVehicleSystems_TankBulkSaleChanged".Translate().Resolve();
        Pawn? negotiator = Negotiator(vehicle, settlement);
        if (refused != null || offer == null || negotiator == null || vehicle.GetVehicleCaravan() is not { } caravan)
        {
            Messages.Message(refused ?? "", MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        float units = items * offer.Port.unitsPerItem;
        int pay = BulkOrderRule.Payment(offer.PricePerItem, items);
        // The town's silver into the tanker.
        foreach (Thing paid in TradePlaces.TakeSilver(settlement, pay))
            if (!vehicle.inventory.innerContainer.TryAdd(paid, canMergeWithExistingStacks: true)) CaravanInventoryUtility.GiveThing(caravan, paid);
        // The fluid into the town's stock, as the items it is sold as.
        tank.SendBulk(units);
        if (TradePlaces.IsTraderPlace(settlement) && Seen.Wants("vehicles.trader-place", vehicle, "bulk")) Seen.Note("vehicles.trader-place", vehicle, settlement.LabelCap, "bulk");
        int left = items;
        while (left > 0)
        {
            Thing goods = ThingMaker.MakeThing(offer.Port.thing, GenStuff.DefaultStuffFor(offer.Port.thing));
            goods.stackCount = System.Math.Min(left, goods.def.stackLimit);
            left -= goods.stackCount;
            Seller(settlement)!.GiveSoldThingToTrader(goods, goods.stackCount, negotiator);
        }
        settlement.Faction?.Notify_PlayerTraded(pay, negotiator);
        caravan.RecacheInventory();
        Ledger?.Record(LedgerKey(settlement, offer.Fluid), Find.TickManager.TicksGame + tank.Props.bulkRestockDays * GenDate.TicksPerDay);
        Messages.Message("PhobosVehicleSystems_TankBulkSold".Translate(vehicle.LabelShort.Named("VEHICLE"), units.ToString("N0").Named("UNITS"),
            offer.Fluid.unitLabel.Named("UNIT"), offer.Fluid.label.Named("CONTENTS"), settlement.LabelCap.Named("SETTLEMENT"), pay.Named("PAY")),
            caravan, MessageTypeDefOf.TaskCompletion, historical: false);
        if (ByRadio(vehicle, settlement) is { } byRadio) byRadio.NoteTraded();
        if (Seen.Wants("vehicles.bulk-sale", vehicle, tank.Quality > 0 ? "poorer" : "full"))
            Seen.Note("vehicles.bulk-sale", vehicle, settlement.LabelCap, tank.Quality > 0 ? "poorer" : "full");
        return true;
    }
}
