using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Submarines.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Submarines;

/// <summary>One stage of a vessel built to order (SO8): its name, the sentence her seller reports it done by, its work, and the share of her price due at its end.</summary>
public class VesselStage
{
    /// <summary>The stage, as the window names it while it is in work: "her pressure hulls".</summary>
    [MustTranslate] public string label = "";
    /// <summary>What her seller reports when it is done, as a clause: "her hulls are joined".</summary>
    [MustTranslate] public string done = "";
    /// <summary>Its work, against the other stages': each takes its share of her days.</summary>
    public float work = 1f;
    /// <summary>The share of her price due when it is done; 0 for none.</summary>
    public float payment;
}

/// <summary>The next part of an order's price, as the window and the alert show it.</summary>
public readonly record struct OrderPayment(VesselOrder Order, int Lacking, double Days, bool Due, int WaitLeft);

/// <summary>
/// A vessel built to order in her seller's yard (D'thorga Submarines 0.43.0; docs/development/strategic-submarine-order.md, SO6 to SO13, slice sub-so-s2):
/// ordering her, the work on her hour by hour, the parts of her price as they fall due, goods brought toward it, calling her off, and what becomes of her when
/// her yard's town is lost. What both ways of buying share (her seller gone, enemies, taking her over) stays in <see cref="VesselSales"/>, which calls this
/// for one still in work. Buttons read it and call it.
/// </summary>
public static class VesselOrders
{
    static Phobos.Logging.PhobosLog Logger => SubmarinesMod.Logger;

    // ---- Reading ----

    /// <summary>Whether this kind is built to order at all.</summary>
    public static bool Offered(PhobosVesselSaleDef def) => def.buildDays > 0 && def.stages.Count > 0;

    /// <summary>Whether she was ordered new, in work or finished.</summary>
    public static bool ToOrder(VesselOrder order) => order.buildTicks > 0;

    /// <summary>Whether her seller still works on her, or waits for a part of her price.</summary>
    public static bool InWork(VesselOrder order) => ToOrder(order) && (order.worked < order.buildTicks || order.Owed > 0);

    /// <summary>Whether she is finished and paid for, and the buyer has not been told so yet.</summary>
    public static bool ReadyUntold(VesselOrder order) => ToOrder(order) && !InWork(order) && order.toldStage < order.def.stages.Count;

    static List<double> Work(PhobosVesselSaleDef def) => def.stages.Select(static s => (double)s.work).ToList();

    public static long[] Ends(VesselOrder order) => VesselOrderRule.StageEnds(order.buildTicks, Work(order.def));

    public static int[] Parts(PhobosVesselSaleDef def) => VesselOrderRule.Parts(def.price, def.firstPayment, def.stages.Select(static s => (double)s.payment).ToList());

    /// <summary>How she stands now; one bought whole is ready, or held.</summary>
    public static OrderStanding Standing(VesselOrder order) => !ToOrder(order)
        ? VesselSales.Held(order) ? OrderStanding.Held : OrderStanding.Ready
        : VesselOrderRule.Standing(Ends(order), Parts(order.def), order.worked, order.paid, VesselSales.Held(order));

    /// <summary>The stage in work (0 for the first), or the number of stages once she is built.</summary>
    public static int StageAt(VesselOrder order) => VesselOrderRule.StageAt(Ends(order), order.worked);

    /// <summary>The seller's town with the largest hall that makes what speeds her (SO7), and the share of her days it saves; null with none.</summary>
    public static (Settlement Town, float Saves)? Hall(PhobosVesselSaleDef def, Faction seller)
    {
        if (def.hallMaking == null || def.hallSaves.Count == 0 || !IndustryHalls.Kept) return null;
        (Settlement Town, float Saves)? best = null;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction != seller || IndustryHalls.Making(town.ID, def.hallMaking) is not { } size) continue;
            float saves = def.hallSaves[Math.Min((int)size, def.hallSaves.Count - 1)];
            if (best == null || saves > best.Value.Saves) best = (town, saves);
        }
        return best;
    }

    /// <summary>The days a new one takes from this seller now.</summary>
    public static int BuildDays(PhobosVesselSaleDef def, Faction seller) => VesselOrderRule.BuildDays(def.buildDays, Hall(def, seller)?.Saves ?? 0);

    /// <summary>The colony's order still in work, or null: one at a time (SO9).</summary>
    public static VesselOrder? OnOrder() => GameComponent_PhobosVesselSales.Current?.Orders.FirstOrDefault(InWork);

    /// <summary>The next part of her price: what is lacking, the days of work until it falls due, and how long her seller still waits once it has.</summary>
    public static OrderPayment? NextPayment(VesselOrder order)
    {
        if (!ToOrder(order) || VesselOrderRule.NextPayment(Ends(order), Parts(order.def), order.paid) is not { } next) return null;
        bool due = order.worked >= next.At;
        return new OrderPayment(order, next.Lacking, Math.Max(0, next.At - order.worked) / (double)GenDate.TicksPerDay, due,
            VesselOrderRule.DaysLeft(order.payWaitSince, Find.TickManager.TicksGame, order.def.waitDays, GenDate.TicksPerDay));
    }

    /// <summary>The part of an order that an alert should count down to now (SO10): due within the alert's days, or due and not paid. Null with none.</summary>
    public static OrderPayment? PaymentToWatch()
    {
        if (GameComponent_PhobosVesselSales.Current is not { Orders.Count: > 0 } sales) return null;
        foreach (VesselOrder order in sales.Orders)
        {
            if (!InWork(order) || VesselSales.Held(order) || NextPayment(order) is not { } next) continue;
            if (next.Due || next.Days <= order.def.alertDays) return next;
        }
        return null;
    }

    /// <summary>The silver the trade beacons of the colony's richest home reach, and that home; null with no home.</summary>
    public static (Map Map, int Silver)? Purse()
    {
        (Map Map, int Silver)? best = null;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            int silver = VesselSales.SilverAt(map);
            if (best == null || silver > best.Value.Silver) best = (map, silver);
        }
        return best;
    }

    static NamedArgument Name(VesselOrder order) => order.def.Vessel.label.Named("VEHICLE");
    static NamedArgument Seller(VesselOrder order) => order.seller.Name.Named("SELLER");
    static NamedArgument Town(VesselOrder order) => order.townName.Named("TOWN");
    static NamedArgument Silver(int silver) => silver.ToString("N0").Named("SILVER");
    static string Days(double days) => Math.Ceiling(days).ToString("0");

    /// <summary>How an order in work stands, in a sentence: the stage, what is paid, and the one thing it waits for.</summary>
    public static string Describe(VesselOrder order)
    {
        int stage = Math.Min(StageAt(order), order.def.stages.Count - 1);
        NamedArgument label = order.def.stages[stage].label.Named("STAGE"), paid = order.paid.ToString("N0").Named("PAID"), price = order.price.ToString("N0").Named("PRICE");
        double left = Math.Max(0, order.buildTicks - order.worked) / (double)GenDate.TicksPerDay;
        switch (Standing(order))
        {
            case OrderStanding.Held:
                return "PhobosVesselOrder_StandsHeld".Translate(Name(order), Seller(order), Town(order), paid, price).Resolve();
            case OrderStanding.PaymentDue when NextPayment(order) is { } due:
                return "PhobosVesselOrder_StandsDue".Translate(Name(order), Seller(order), Town(order), Silver(due.Lacking), due.WaitLeft.Named("DAYS"), paid, price).Resolve();
            default:
                return "PhobosVesselOrder_StandsWorking".Translate(Name(order), Seller(order), Town(order), label, Days(left).Named("DAYS"), paid, price).Resolve();
        }
    }

    // ---- Ordering her (SO6, SO7, SO9) ----

    /// <summary>Why this seller builds no new one for the buyer now, or null: its standing, the buyer's research, an order already in work, then the first part.</summary>
    public static string? Refusal(VesselSeller seller, Map map)
    {
        if (!seller.Ready) return VesselSales.StandingWords(seller);
        if (seller.Def.research.FirstOrDefault(static r => r is { IsFinished: false }) is { } lacking)
            return "PhobosVesselSale_RefuseResearch".Translate(lacking.LabelCap.Named("RESEARCH")).Resolve();
        if (OnOrder() is { } other) return "PhobosVesselOrder_RefuseOne".Translate(other.seller.Name.Named("SELLER")).Resolve();
        int first = Parts(seller.Def)[0];
        return TradeUtility.ColonyHasEnoughSilver(map, first) ? null : "PhobosVesselSale_RefuseSilver".Translate(Silver(first)).Resolve();
    }

    /// <summary>
    /// Orders a new one from a seller (SO6): the first part now, and its yard begins. Her days are agreed here, a shipyard hall of that day counted (SO7).
    /// The seller keeps its own boat. False, having said why, when it no longer can.
    /// </summary>
    public static bool Order(VesselSeller seller, Map map, bool sealTubes)
    {
        VesselSeller? stands = VesselSales.Sellers(seller.Def).FirstOrDefault(s => s.Faction == seller.Faction && s.Vessel == seller.Vessel);
        string? refused = stands == null ? "PhobosVesselSale_RefuseGone".Translate(seller.Faction.Name.Named("SELLER")).Resolve() : Refusal(stands, map);
        if (refused != null || GameComponent_PhobosVesselSales.Current is not { } sales)
        {
            Messages.Message(refused ?? "PhobosVesselSale_RefuseGone".Translate(seller.Faction.Name.Named("SELLER")).Resolve(), MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        PhobosVesselSaleDef def = stands!.Def;
        int first = Parts(def)[0], before = VesselSales.SilverAt(map);
        TradeUtility.LaunchSilver(map, first);
        VesselOrder order = Begin(sales, stands, first, sealTubes);
        if (Seen.Wants("submarines.boat-ordered", null, "paid"))
            Seen.Note("submarines.boat-ordered", null, $"{def.defName}: {stands.Faction.Name} at {order.townName}", "paid", new List<KeyValuePair<string, double>>
            {
                new("price", order.price), new("taken", before - VesselSales.SilverAt(map)), new("days", order.buildTicks / (double)GenDate.TicksPerDay),
                new("sealed", sealTubes ? 1 : 0),
            });
        return true;
    }

    static VesselOrder Begin(GameComponent_PhobosVesselSales sales, VesselSeller stands, int paid, bool sealTubes)
    {
        PhobosVesselSaleDef def = stands.Def;
        Settlement town = stands.Town!;
        int days = BuildDays(def, stands.Faction);
        var order = new VesselOrder
        {
            def = def, seller = stands.Faction, town = town.ID, townName = town.Label, price = def.price, paid = paid, signed = Find.TickManager.TicksGame,
            quietDecibels = stands.Vessel.quietDecibels, built = -1, sealTubes = sealTubes, buildTicks = days * GenDate.TicksPerDay,
        };
        sales.Add(order);
        Find.LetterStack.ReceiveLetter("PhobosVesselOrder_LetterOrderedLabel".Translate(Name(order)),
            "PhobosVesselOrder_LetterOrdered".Translate(Name(order), Seller(order), Town(order), Silver(paid), days.Named("DAYS"), order.price.ToString("N0").Named("PRICE")),
            LetterDefOf.PositiveEvent, town);
        VesselNotice.Ordered(order);
        Logger.Debug($"Ordered {def.defName} from {stands.Faction.Name} at {town.Label}: {days} days, {paid} paid.");
        return order;
    }

    /// <summary>Dev mode: the first seller with a boat at a town on a sea builds a new one with nothing paid, whatever it thinks of the colony. Null when none can.</summary>
    internal static VesselOrder? OrderForTrial()
    {
        if (GameComponent_PhobosVesselSales.Current is not { } sales || OnOrder() != null) return null;
        foreach (PhobosVesselSaleDef def in VesselSales.Defs.Where(Offered))
        {
            VesselSeller? keeper = VesselSales.Sellers(def).FirstOrDefault(static s => s.Standing is not (SellerStanding.Building or SellerStanding.NoWayOut) && s.Town != null);
            if (keeper == null) continue;
            VesselOrder order = Begin(sales, keeper, Parts(def)[0], sealTubes: false);
            if (Seen.Wants("submarines.boat-ordered", null, "trial")) Seen.Note("submarines.boat-ordered", null, def.defName + ": " + order.townName, "trial");
            return order;
        }
        return null;
    }

    // ---- The work, hour by hour (SO8, SO10) ----

    /// <summary>
    /// An hour of an order in work, her seller neither gone nor an enemy: the work goes on as far as what is paid lets it; a part that falls due is taken
    /// from the colony's trade beacons, or her seller waits its days and then keeps her; each stage done is reported once; and built and paid for, she is ready.
    /// </summary>
    internal static void Hour(GameComponent_PhobosVesselSales sales, VesselOrder order)
    {
        long[] ends = Ends(order);
        int[] parts = Parts(order.def);
        int now = Find.TickManager.TicksGame;
        // Finished before, and the last part paid since the last look, in goods or by hand (0.44.0): only the letter is still owed.
        bool paidBetween = !InWork(order);
        order.worked = (int)VesselOrderRule.Advance(order.worked, GenDate.TicksPerHour, VesselOrderRule.Gate(ends, parts, order.paid), held: false);
        if (VesselOrderRule.NextPayment(ends, parts, order.paid) is { } next && order.worked >= next.At)
        {
            if (Find.Maps.FirstOrDefault(m => m.IsPlayerHome && TradeUtility.ColonyHasEnoughSilver(m, next.Lacking)) is { } pays) Pay(order, pays, next.Lacking, "paid");
            else if (order.payWaitSince < 0)
            {
                order.payWaitSince = now;
                Find.LetterStack.ReceiveLetter("PhobosVesselOrder_LetterMissedLabel".Translate(Name(order)),
                    "PhobosVesselOrder_LetterMissed".Translate(Name(order), Seller(order), Town(order), Silver(next.Lacking), Days(order.def.waitDays).Named("DAYS"),
                        order.paid.ToString("N0").Named("PAID")), LetterDefOf.NegativeEvent);
                if (Seen.Wants("submarines.order-part", null, "missed"))
                    Seen.Note("submarines.order-part", null, order.def.defName, "missed", new[] { new KeyValuePair<string, double>("silver", next.Lacking) });
            }
            else if (VesselOrderRule.Over(order.payWaitSince, now, order.def.waitDays, GenDate.TicksPerDay))
            {
                VesselSales.Lost(sales, order, "PhobosVesselOrder_LetterForfeit", "forfeit");
                return;
            }
        }
        else order.payWaitSince = -1;

        int stages = order.def.stages.Count, stage = VesselOrderRule.StageAt(ends, order.worked);
        // Each stage but the last is reported as it is done; the last is the letter that she is ready, once she is paid for too.
        while (order.toldStage < Math.Min(stage, stages - 1))
        {
            VesselStage done = order.def.stages[order.toldStage], begun = order.def.stages[order.toldStage + 1];
            order.toldStage++;
            Find.LetterStack.ReceiveLetter("PhobosVesselOrder_LetterStageLabel".Translate(Name(order)),
                "PhobosVesselOrder_LetterStage".Translate(Name(order), Seller(order), Town(order), done.done.Named("DONE"), begun.label.Named("NEXT"),
                    Days(Math.Max(0, order.buildTicks - order.worked) / (double)GenDate.TicksPerDay).Named("DAYS")), LetterDefOf.NeutralEvent);
            if (Seen.Wants("submarines.order-stage", null, order.toldStage.ToString()))
                Seen.Note("submarines.order-stage", null, order.def.defName + ": " + done.done, order.toldStage.ToString(),
                    new[] { new KeyValuePair<string, double>("workedDays", order.worked / (double)GenDate.TicksPerDay), new KeyValuePair<string, double>("paid", order.paid) });
        }
        if (order.toldStage >= stages || VesselOrderRule.Standing(ends, parts, order.worked, order.paid, enemies: false) != OrderStanding.Ready) return;
        order.toldStage = stages;
        Settlement? town = VesselSales.TownOf(order.town, order.seller);
        Find.LetterStack.ReceiveLetter("PhobosVesselOrder_LetterReadyLabel".Translate(Name(order)),
            "PhobosVesselOrder_LetterReady".Translate(Name(order), Seller(order), Town(order), order.price.ToString("N0").Named("PRICE")) + VesselNotice.ContractKept(order) + VesselBring.Hint(order.def),
            LetterDefOf.PositiveEvent, town);
        string? how = paidBetween ? "paid-between-looks" : null;
        if (Seen.Wants("submarines.order-ready", null, how))
            Seen.Note("submarines.order-ready", null, order.def.defName + ": " + order.townName, how,
                new[] { new KeyValuePair<string, double>("paid", order.paid), new KeyValuePair<string, double>("price", order.price), new KeyValuePair<string, double>("goods", order.goods) });
    }

    // ---- Paying a part before its day (0.44.0; the owner's card so-parts-taken: "Taken by themselves, and a button to pay early") ----

    /// <summary>A part of her price goes from a map's trade beacons to her seller: taken on its day ("paid"), or paid by the buyer's own press ("by-hand").</summary>
    static void Pay(VesselOrder order, Map from, int silver, string how)
    {
        int before = VesselSales.SilverAt(from);
        TradeUtility.LaunchSilver(from, silver);
        order.paid += silver;
        order.payWaitSince = -1;
        Messages.Message("PhobosVesselOrder_Paid".Translate(Name(order), Seller(order), Silver(silver), order.paid.ToString("N0").Named("PAID"),
            order.price.ToString("N0").Named("PRICE")), MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("submarines.order-part", null, how))
            Seen.Note("submarines.order-part", null, order.def.defName, how, new List<KeyValuePair<string, double>>
            {
                new("silver", silver), new("taken", before - VesselSales.SilverAt(from)), new("paid", order.paid), new("workedDays", order.worked / (double)GenDate.TicksPerDay),
            });
    }

    /// <summary>Why the next part of her price cannot be paid now from this map, or null: her seller an enemy, nothing left to pay, or the silver out of reach.</summary>
    public static string? PayRefusal(VesselOrder order, Map map)
    {
        if (VesselSales.Held(order)) return "PhobosVesselOrder_PayHeld".Translate(Seller(order)).Resolve();
        if (NextPayment(order) is not { } next) return "PhobosVesselOrder_PayNothing".Translate().Resolve();
        return TradeUtility.ColonyHasEnoughSilver(map, next.Lacking) ? null : "PhobosVesselSale_RefuseSilver".Translate(Silver(next.Lacking)).Resolve();
    }

    /// <summary>
    /// The buyer pays the next part now, on its day or before it: it is then not taken on its day, and work goes past that stage without waiting. False, having
    /// said why, when it cannot be paid.
    /// </summary>
    public static bool PayNext(VesselOrder order, Map map)
    {
        if (GameComponent_PhobosVesselSales.Current is not { } sales || !sales.Orders.Contains(order) || !InWork(order)) return false;
        if (PayRefusal(order, map) is { } refused)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        Pay(order, map, NextPayment(order)!.Value.Lacking, "by-hand");
        return true;
    }

    // ---- What can go wrong (SO11, SO13) ----

    /// <summary>The buyer calls an order in work off (SO11): what was paid stays with her seller, nothing more is owed, and no goodwill is lost.</summary>
    public static bool CallOff(VesselOrder order)
    {
        if (GameComponent_PhobosVesselSales.Current is not { } sales || !sales.Orders.Contains(order) || !InWork(order)) return false;
        sales.Remove(order);
        Messages.Message("PhobosVesselOrder_CalledOff".Translate(Name(order), Seller(order), order.paid.ToString("N0").Named("PAID")), MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("submarines.order-ended", null, "called-off"))
            Seen.Note("submarines.order-ended", null, order.def.defName, "called-off", new[] { new KeyValuePair<string, double>("paid", order.paid) });
        return true;
    }

    /// <summary>
    /// Her yard's town is no longer her seller's (SO13): her hull is lost with it. With another town of theirs on a sea, they begin again there at their own
    /// cost, and what was paid stands. With none, they send back what the stages not yet begun would have cost, and the order ends.
    /// </summary>
    internal static void YardLost(GameComponent_PhobosVesselSales sales, VesselOrder order, Settlement? other)
    {
        NamedArgument fell = order.townName.Named("FELL");
        if (other != null)
        {
            order.town = other.ID;
            order.townName = other.Label;
            order.worked = 0;
            order.toldStage = 0;
            order.payWaitSince = -1;
            Find.LetterStack.ReceiveLetter("PhobosVesselOrder_LetterAgainLabel".Translate(Name(order)),
                "PhobosVesselOrder_LetterAgain".Translate(Name(order), Seller(order), Town(order), fell, order.paid.ToString("N0").Named("PAID"),
                    Days(order.buildTicks / (double)GenDate.TicksPerDay).Named("DAYS")), LetterDefOf.NegativeEvent, other);
            if (Seen.Wants("submarines.order-ended", null, "begun-again")) Seen.Note("submarines.order-ended", null, order.def.defName + ": " + other.Label, "begun-again");
            return;
        }
        int back = VesselOrderRule.Refund(order.price, Work(order.def), StageAt(order), order.paid);
        sales.Remove(order);
        Map? home = Purse()?.Map ?? Find.AnyPlayerHomeMap;
        if (home == null) back = 0;
        for (int left = back; left > 0;)
        {
            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
            silver.stackCount = Math.Min(left, ThingDefOf.Silver.stackLimit);
            left -= silver.stackCount;
            GenPlace.TryPlaceThing(silver, DropCellFinder.TradeDropSpot(home!), home!, ThingPlaceMode.Near);
        }
        Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterLostLabel".Translate(Name(order)),
            (back > 0 ? "PhobosVesselOrder_LetterYardLostBack" : "PhobosVesselOrder_LetterYardLost").Translate(Name(order), Seller(order), fell, Silver(back),
                order.paid.ToString("N0").Named("PAID")), LetterDefOf.NegativeEvent, home == null || back <= 0 ? null : new LookTargets(DropCellFinder.TradeDropSpot(home), home));
        if (Seen.Wants("submarines.order-ended", null, "yard-lost"))
            Seen.Note("submarines.order-ended", null, order.def.defName, "yard-lost", new[] { new KeyValuePair<string, double>("back", back), new KeyValuePair<string, double>("paid", order.paid) });
    }

    // ---- Goods toward her price (SO6) ----

    /// <summary>Whether her seller's yard can use a good: one her Def names, or one with a trade tag it names.</summary>
    public static bool Takes(PhobosVesselSaleDef def, ThingDef good) =>
        def.goods.Contains(good) || (good.tradeTags != null && def.goodsTags.Count > 0 && good.tradeTags.Any(def.goodsTags.Contains));

    /// <summary>How much more of her price goods may pay.</summary>
    public static int GoodsRoom(VesselOrder order) => VesselOrderRule.GoodsRoom(order.price, order.def.goodsShare, order.goods, order.paid);

    /// <summary>The goods a caravan carries that her yard can use, by kind: how many, and what one is worth.</summary>
    public static List<(ThingDef Good, int Count, float Each)> GoodsOf(VesselOrder order, Caravan caravan)
    {
        var found = new Dictionary<ThingDef, (int Count, float Worth)>();
        foreach (Thing thing in CaravanInventoryUtility.AllInventoryItems(caravan))
        {
            if (!Takes(order.def, thing.def)) continue;
            (int count, float worth) = found.TryGetValue(thing.def, out (int, float) had) ? had : (0, 0f);
            found[thing.def] = (count + thing.stackCount, worth + thing.MarketValue * thing.stackCount);
        }
        return found.Select(static pair => (pair.Key, pair.Value.Count, pair.Value.Worth / pair.Value.Count)).OrderBy(static g => g.Key.label).ToList();
    }

    /// <summary>The order at this town that goods may be brought toward, or null.</summary>
    public static VesselOrder? TakesGoodsAt(Settlement town) =>
        GameComponent_PhobosVesselSales.Current?.Orders.FirstOrDefault(o => InWork(o) && o.town == town.ID && o.seller == town.Faction && o.def.goodsShare > 0);

    /// <summary>Why this caravan can bring no goods toward her now, or null: her seller an enemy, the share goods may pay used up, or nothing aboard her yard can use.</summary>
    public static string? GoodsRefusal(VesselOrder order, Caravan caravan)
    {
        if (VesselSales.Held(order)) return "PhobosVesselSale_TakeHeld".Translate(Seller(order)).Resolve();
        if (GoodsRoom(order) <= 0)
            return (order.Owed <= 0 ? "PhobosVesselOrder_GoodsPaidUp" : "PhobosVesselOrder_GoodsFull").Translate(
                ((int)(order.price * order.def.goodsShare)).ToString("N0").Named("SILVER")).Resolve();
        return GoodsOf(order, caravan).Count > 0 ? null : "PhobosVesselOrder_GoodsNone".Translate(GoodsWords(order.def).Named("GOODS")).Resolve();
    }

    /// <summary>The goods her yard takes, in words.</summary>
    public static string GoodsWords(PhobosVesselSaleDef def) => def.goods.Select(static g => g.label).ToCommaList(useAnd: true);

    /// <summary>
    /// Hands goods over toward her price (SO6): each at its market worth, no more than goods may still pay. What is handed over is gone from the caravan, counts
    /// toward the parts still to pay, and is told to whatever follows the colony's deliveries to towns. Returns the silver it counted for.
    /// </summary>
    public static int PayInGoods(VesselOrder order, Caravan caravan, IReadOnlyDictionary<ThingDef, int> counts)
    {
        if (GameComponent_PhobosVesselSales.Current is not { } sales || !sales.Orders.Contains(order) || GoodsRefusal(order, caravan) is { } refused && Refuse(refused, caravan)) return 0;
        int room = GoodsRoom(order);
        double worth = 0;
        var given = new List<(ThingDef Thing, int Count, float Worth)>();
        foreach (Thing thing in CaravanInventoryUtility.AllInventoryItems(caravan).ToList())
        {
            if (worth >= room) break;
            if (!Takes(order.def, thing.def) || !counts.TryGetValue(thing.def, out int wanted)) continue;
            int already = given.Where(g => g.Thing == thing.def).Sum(static g => g.Count);
            float each = thing.MarketValue;
            if (each <= 0f) continue;
            int take = Math.Min(Math.Min(wanted - already, thing.stackCount), (int)Math.Ceiling((room - worth) / each));
            if (take <= 0) continue;
            worth += take * (double)each;
            given.Add((thing.def, take, each));
            thing.SplitOff(take).Destroy();
        }
        int credit = VesselOrderRule.GoodsCredit(worth, room);
        if (credit <= 0) return 0;
        order.paid += credit;
        order.goods += credit;
        if (VesselSales.TownOf(order.town, order.seller) is { } town) ColonyDeliveries.Brought(town, given);
        Messages.Message("PhobosVesselOrder_GoodsTaken".Translate(Name(order), Seller(order), Silver(credit), order.paid.ToString("N0").Named("PAID"),
            order.price.ToString("N0").Named("PRICE")), caravan, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("submarines.order-goods", null))
            Seen.Note("submarines.order-goods", null, order.def.defName + ": " + order.townName, null, new List<KeyValuePair<string, double>>
            {
                new("credit", credit), new("goods", order.goods), new("paid", order.paid), new("room", GoodsRoom(order)),
            });
        return credit;
    }

    static bool Refuse(string why, Caravan caravan)
    {
        Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
        return true;
    }
}

/// <summary>The orders' dev actions.</summary>
public static class VesselOrdersDebug
{
    /// <summary>Orders a new one from the first seller with a boat at a sea town, its first part unpaid: for trying the stages without the silver or the goodwill.</summary>
    [DebugAction(DebugCategory.Name, "Submarine sales: order a new one, first part unpaid", allowedGameStates = AllowedGameStates.Playing)]
    static void OrderUnpaid() =>
        Log.Message(VesselOrders.OrderForTrial() is { } order ? $"[D'thorga Submarines] Ordered from {order.seller.Name}: her yard is at {order.townName}, {order.buildTicks / GenDate.TicksPerDay} days."
            : "[D'thorga Submarines] No faction keeps one at a town on a sea, or an order is in work already.");

    /// <summary>Takes the order in work to an hour before its present stage ends, so the next hour reports the stage and asks for any part due.</summary>
    [DebugAction(DebugCategory.Name, "Submarine sales: work the order to the end of its stage", allowedGameStates = AllowedGameStates.Playing)]
    static void ToStageEnd()
    {
        if (VesselOrders.OnOrder() is not { } order)
        {
            Log.Message("[D'thorga Submarines] No order is in work.");
            return;
        }
        long[] ends = VesselOrders.Ends(order);
        int stage = Math.Min(VesselOrders.StageAt(order), ends.Length - 1);
        long gate = VesselOrderRule.Gate(ends, VesselOrders.Parts(order.def), order.paid);
        order.worked = (int)Math.Max(order.worked, Math.Min(gate, ends[stage]) - GenDate.TicksPerHour);
        Log.Message($"[D'thorga Submarines] The order stands an hour before the end of stage {stage + 1} of {ends.Length}; {order.paid} of {order.price} paid.");
    }

    /// <summary>
    /// Lets a wait of the order's run out: the days her seller waits for a part due, the days it holds her while an enemy, a voyage at sea, or the days her crew
    /// lies off a harbour that cannot take her (0.45.0). The next hour acts on it. A wait
    /// is never moved to before the game began (below zero reads as no wait at all), so in a game younger than the wait it only shortens.
    /// </summary>
    [DebugAction(DebugCategory.Name, "Submarine sales: let the order's wait run out", allowedGameStates = AllowedGameStates.Playing)]
    static void WaitOut()
    {
        var text = new StringBuilder();
        foreach (VesselOrder order in GameComponent_PhobosVesselSales.Current?.Orders ?? (IReadOnlyList<VesselOrder>)Array.Empty<VesselOrder>())
        {
            if (order.payWaitSince >= 0)
            {
                order.payWaitSince = Math.Max(0, order.payWaitSince - (int)(order.def.waitDays * GenDate.TicksPerDay));
                text.AppendLine($"{order.def.defName} from {order.seller.Name}: the wait for a part due has run out.");
            }
            if (order.heldSince >= 0)
            {
                if (order.heldSince != VesselOrder.HeldSinceUnknown) order.heldSince = Math.Max(0, order.heldSince - (int)(order.def.heldDays * GenDate.TicksPerDay));
                text.AppendLine($"{order.def.defName} from {order.seller.Name}: the days she is held have run out.");
            }
            if (VesselBring.SkipWait(order) is { } skipped) text.AppendLine($"{order.def.defName} from {order.seller.Name}: {skipped}.");
        }
        Log.Message("[D'thorga Submarines] " + (text.Length == 0 ? "No boat waits for a part due, is held or is on her way." : text.ToString()));
    }
}
