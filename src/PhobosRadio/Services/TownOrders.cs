using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Production orders by mail (Radio 0.340.0; docs/development/mail-and-data-connections.md, MD3, with the owner's four cards of 8 Dec 2026). A
/// friendly town writes for goods the colony makes, or that its traders buy (one rule with the trader call, <see cref="GoodsWanted"/>): how
/// many, by when, at what price. The colony answers how they reach the town, from the ways that town really has: <b>we bring them</b> (handed
/// over by a caravan at the town, paid at the quote, a part paid in part) or <b>they collect</b> (their caravan comes on the day, calls ahead
/// like any asked-for trader, and pays a better price in the trade window). Accepted, it is a promise in MA13's ledger; kept, goodwill and the
/// town's thanks; missed, a goodwill loss and the ledger's broken promise.
/// <para>Cost: nothing but when a letter is written, answered or its day comes, and the hourly look the ledger already makes. Saved: in the
/// letter's own record (its affair) and the ledger's promise; no new store.</para>
/// </summary>
public static class TownOrders
{
    public const string FactGot = "got", FactPromise = "promise", FactHanded = "handed", FactWay = "way";

    internal static int Number(WorldAffair affair, string fact) =>
        affair.say.TryGetValue(fact, out string? text) && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0;

    internal static void Set(WorldAffair affair, string fact, int n) => affair.say[fact] = n.ToString(CultureInfo.InvariantCulture);

    /// <summary>Goods sold in the trade window to the caravan that came to collect an order.</summary>
    internal static void Collected(int affairId, ThingDef def, int count)
    {
        if (count <= 0 || WorldPost.WithId(affairId) is not { thing: { } thing } affair || thing != def || affair.def?.Worker is not WorldLetterOrder order) return;
        order.Got(affair, count, null, paid: true);
    }

    /// <summary>The caravan collecting an order has come: what was ordered fetches the better price while it is here.</summary>
    internal static void Arrived(RadioTraderOrder order, Map map)
    {
        if (order.faction == null || WorldPost.WithId(order.orderAffair) is not { thing: { } thing } affair || affair.outcome.Length > 0) return;
        GameComponent_PhobosTraderCalls.Current?.Visit(new WantedVisit(order.faction, map, new List<ThingDef> { thing }, RadioRulesDef.Current.townOrderCollectFactor, affair.id));
        string text = "PhobosRadioOrder_CameToCollect".Translate(order.faction.Name.Named("FACTION"), WorldPost.Amount(thing, Remaining(affair)).Named("GOODS")).Resolve();
        Messages.Message(text, new LookTargets(map.Parent), MessageTypeDefOf.NeutralEvent, historical: true);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.town-order", null, "collect came")) Seen.Note("radio.town-order", null, affair.townName, "collect came");
    }

    internal static int Remaining(WorldAffair affair) => Math.Max(0, affair.count - Number(affair, FactGot));
}

/// <summary>A town's production order (MD3): its words, the answers it allows, and what comes of each.</summary>
public class WorldLetterOrder : WorldLetterAsks
{
    static RadioRulesDef Rules => RadioRulesDef.Current;

    public static int PriceOf(WorldAffair affair, int count) => WorldPostRule.Round(affair.thing!.BaseMarketValue * count * Rules.townOrderFactor);

    public override bool Asks(WorldAffair affair) => affair.outcome.Length == 0 && affair.answer.Length == 0 && affair.until > Now;

    public override int Remaining(WorldAffair affair) => TownOrders.Remaining(affair);

    public override bool TakesPart => true;

    public override bool Begin(WorldAffair affair)
    {
        if (!RadioMod.Settings.townOrders || affair.town?.Faction is not { } faction || faction.HostileTo(Faction.OfPlayer)) return false;
        TraderKindDef? kind = faction.def.caravanTraderKinds.RandomElementWithFallback();
        if (GoodsWanted.Pick(kind, faction.def.techLevel, 1, Rules.townOrderMadeShare).FirstOrDefault() is not { } thing) return false;
        affair.thing = thing;
        affair.count = GoodsWanted.CountFor(thing, Rand.Range(Rules.townOrderWorthLeast, Rules.townOrderWorthMost));
        if (!base.Begin(affair)) return false;
        int days = Rand.RangeInclusive(Rules.townOrderDaysLeast, Rules.townOrderDaysMost);
        affair.day = Now + (long)days * GenDate.TicksPerDay;
        Say(affair, "days", days.ToString(CultureInfo.InvariantCulture));
        Say(affair, "price", PriceOf(affair, affair.count).ToString(CultureInfo.InvariantCulture));
        return true;
    }

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.outcome.Length > 0 || affair.answer.Length > 0) return;
        affair.until = Now + (long)(Def.answerDays * GenDate.TicksPerDay);
        message.note = "PhobosRadioOrder_Note".Translate(affair.townName.Named("TOWN"), WorldPost.Amount(affair.thing, affair.count).Named("GOODS"),
            PriceOf(affair, affair.count).Named("SILVER"), ((int)(affair.day - Now)).ToStringTicksToPeriod().Named("TIME"), Def.goodwill.Named("GOODWILL"),
            Rules.townOrderBrokenGoodwill.Named("BROKEN")).Resolve();
    }

    /// <summary>Why the town cannot collect, or null: it has to send caravans at all (the owner's card: the ways follow what the town really has).</summary>
    static string? CollectRefusal(WorldAffair affair, Map home)
    {
        if (affair.town?.Faction is not { } faction || faction.def.caravanTraderKinds.NullOrEmpty())
            return "PhobosRadioOrder_NoCaravans".Translate(affair.townName.Named("TOWN")).Resolve();
        if (!faction.def.allowedArrivalTemperatureRange.ExpandedBy(-4f).Includes(home.mapTemperature.SeasonalTemp)) return "BadTemperature".Translate();
        return null;
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        string? refused = WorldPost.AnswerRefusal(home, affair.town);
        yield return new MailAction("PhobosRadioOrder_Bring".Translate().Resolve(), () => WorldPost.Answer(affair, "bring"), refused,
            "PhobosRadioOrder_BringTip".Translate(PriceOf(affair, affair.count).Named("SILVER"), Rules.townOrderBrokenGoodwill.Named("BROKEN")).Resolve());
        yield return new MailAction("PhobosRadioOrder_Collect".Translate().Resolve(), () => WorldPost.Answer(affair, "collect"), refused ?? CollectRefusal(affair, home),
            "PhobosRadioOrder_CollectTip".Translate(Mathf.RoundToInt((Rules.townOrderCollectFactor - 1f) * 100f).Named("PERCENT"), Rules.townOrderBrokenGoodwill.Named("BROKEN")).Resolve());
        yield return new MailAction("PhobosRadioOrder_Decline".Translate().Resolve(), () => WorldPost.Answer(affair, "no"), refused, "PhobosRadioWorldPost_CannotHelpTip".Translate().Resolve());
    }

    public override void Answered(WorldAffair affair, string answer)
    {
        if (answer == "no" || affair.town is not { Destroyed: false } town || affair.home == null) return;
        float days = Mathf.Max(1f, (affair.day - Now) / (float)GenDate.TicksPerDay);
        string what = "PhobosRadioOrder_PromiseWhat".Translate(WorldPost.Amount(affair.thing, affair.count).Named("GOODS")).Resolve();
        MailPromise promise = MailPromises.Make(TownOrderDefOf.PhobosRadio_PromiseOrder, affair.home, town, what, days);
        TownOrders.Set(affair, TownOrders.FactPromise, promise.id);
        affair.until = affair.day;
        affair.dueAt = affair.day;
        if (answer == "collect" && affair.HomeMap is { } map && town.Faction is { } faction
            && faction.def.caravanTraderKinds.RandomElementWithFallback() is { } kind)
        {
            int arrive = Find.TickManager.TicksGame + (int)Math.Max(GenDate.TicksPerHour, affair.day - Now);
            GameComponent_PhobosRadioDiplomacy.Current?.Order(new RadioTraderOrder(faction, map, kind, arrive, 0, null, affair.townName) { free = true, orderAffair = affair.id });
        }
        if (Seen.Wants("radio.town-order", null, answer)) Seen.Note("radio.town-order", null, affair.townName + ": " + affair.thing?.defName, answer);
    }

    /// <summary>A caravan of ours hands goods over at the town: as many as it has, up to what is still owed, each part paid for.</summary>
    public override void Brought(WorldAffair affair, Caravan? caravan) => Got(affair, TownOrders.Number(affair, TownOrders.FactHanded) is > 0 and var n ? n : TownOrders.Remaining(affair), caravan, paid: false);

    /// <summary>Goods counted against the order; <paramref name="paid"/> where the trade window already paid for them (collected).</summary>
    internal void Got(WorldAffair affair, int count, Caravan? caravan, bool paid)
    {
        if (affair.outcome.Length > 0) return;
        count = Math.Min(count, TownOrders.Remaining(affair));
        if (count <= 0) return;
        TownOrders.Set(affair, TownOrders.FactGot, TownOrders.Number(affair, TownOrders.FactGot) + count);
        int silver = paid ? 0 : PriceOf(affair, count);
        if (caravan != null && silver > 0)
        {
            Thing coins = ThingMaker.MakeThing(ThingDefOf.Silver);
            coins.stackCount = silver;
            CaravanInventoryUtility.GiveThing(caravan, coins);
        }
        int left = TownOrders.Remaining(affair);
        LookTargets look = caravan != null ? caravan : new LookTargets(affair.town);
        if (left > 0)
        {
            Tell("PhobosRadioOrder_Part".Translate(affair.townName.Named("TOWN"), WorldPost.Amount(affair.thing, count).Named("GOODS"), silver.Named("SILVER"),
                WorldPost.Amount(affair.thing, left).Named("LEFT")).Resolve(), look, MessageTypeDefOf.NeutralEvent);
            if (Seen.Wants("radio.town-order", null, "part")) Seen.Note("radio.town-order", null, affair.townName, "part");
            return;
        }
        (affair.outcome, affair.until) = ("brought", 0);
        WorldPost.Goodwill(affair.town?.Faction, Def.goodwill);
        if (MailPromises.WithId(TownOrders.Number(affair, TownOrders.FactPromise)) is { } promise) MailPromises.Keep(promise);
        string text = "PhobosRadioOrder_Done".Translate(affair.townName.Named("TOWN"), WorldPost.Amount(affair.thing, affair.count).Named("GOODS"), Def.goodwill.Named("GOODWILL")).Resolve();
        WorldPost.Note(affair, text);
        Tell(text, look, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.town-order", null, "kept")) Seen.Note("radio.town-order", null, affair.townName, "kept");
        Then(affair);
    }

    public override void Due(WorldAffair affair)
    {
        if (affair.outcome == "brought")
        {
            WorldPost.WriteAgain(affair, "r_endsubject", "r_end");
            return;
        }
        if (affair.outcome.Length > 0 || affair.answer is not ("bring" or "collect")) return;
        affair.outcome = "missed";
        WorldPost.Goodwill(affair.town?.Faction, -Rules.townOrderBrokenGoodwill);
        string text = "PhobosRadioOrder_Missed".Translate(affair.townName.Named("TOWN"), WorldPost.Amount(affair.thing, TownOrders.Remaining(affair)).Named("LEFT"),
            (-Rules.townOrderBrokenGoodwill).Named("GOODWILL")).Resolve();
        WorldPost.Note(affair, text);
        Tell(text, new LookTargets(affair.town), MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("radio.town-order", null, "missed")) Seen.Note("radio.town-order", null, affair.townName, "missed");
    }
}

[DefOf]
public static class TownOrderDefOf
{
    public static PhobosMailPromiseDef PhobosRadio_PromiseOrder = null!;

    static TownOrderDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TownOrderDefOf));
}
