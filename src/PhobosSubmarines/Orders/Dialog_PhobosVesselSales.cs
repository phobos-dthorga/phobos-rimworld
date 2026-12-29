using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Submarines.Rules;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// Buying a missile boat whole, from the comms console (D'thorga Submarines 0.42.0; docs/development/strategic-submarine-order.md, "The order window"): who
/// keeps one and how each stands as a seller, the boat the one picked has, what she costs with the whole sale said in a sentence, and what could go wrong,
/// all before any silver is paid. From 0.43.0 a second way stands beside the first, a new one built to order, and an order in work is shown at the top with
/// the button that calls it off; from 0.45.0 a boat that waits has the button that has her brought. Presentation only: <see cref="VesselSales"/>, <see cref="VesselOrders"/> and <see cref="VesselBring"/> answer and act. What it shows is read as it
/// opens and after each press; the game stands still meanwhile.
/// </summary>
public sealed class Dialog_PhobosVesselSales : KitDialog
{
    const float Gap = 10f, RowHeight = 28f, PickHeight = 30f, PickWidth = 190f, NameShare = 0.34f, OrderButtonWidth = 270f;

    /// <summary>One boat of ours: how she stands, and for one that waits at a town, the button that has her brought (0.45.0).</summary>
    readonly record struct Standing(string Words, VesselOrder Order, string? Bring = null, string? BringWhen = null, string? BringRefused = null);

    readonly Map map;
    readonly List<PhobosVesselSaleDef> defs;
    readonly KitScroll scroll = new();
    readonly List<KitOffer> offers = new();
    readonly List<Standing> waiting = new();
    // Whether each offer is a new one built to order, beside the offers themselves.
    readonly List<bool> offerNew = new();
    VesselOrder? inWork;
    string? callOff;
    // The next part of the price of the one in work: the button that pays it now, what it says beside it, and why it cannot be pressed. Null once all is paid.
    string? payLabel, payWhen, payRefused;
    bool stale;
    PhobosVesselSaleDef? shown;
    List<VesselSeller> sellers = new();
    readonly List<string> stands = new();
    Faction? picked;
    VesselSeller? seller;
    bool sealTubes;
    string? nobody, boat, wrong, silver, treaty, sealTip;
    KitLampState treatyLamp;

    public Dialog_PhobosVesselSales(Map map)
    {
        this.map = map;
        defs = VesselSales.Defs.OrderBy(static d => d.Vessel.label).ToList();
        shown = defs.FirstOrDefault();
        Read();
        string seen = sellers.Any(static s => s.Ready) ? "ready" : "nobody ready";
        if (Seen.Wants("submarines.sale-window", null, seen))
            Seen.Note("submarines.sale-window", null, shown?.defName, seen, new List<KeyValuePair<string, double>>
            {
                new("sellers", sellers.Count), new("ready", sellers.Count(static s => s.Ready)), new("waiting", waiting.Count),
            });
    }

    protected override Vector2 WantedSize => new(780f, 700f);

    protected override string Title => "PhobosVesselSale_Title".Translate().Resolve();

    protected override string GuideName => "vessel-sales";

    /// <summary>Everything it shows, for the kind and the seller picked.</summary>
    void Read()
    {
        offers.Clear();
        offerNew.Clear();
        waiting.Clear();
        stands.Clear();
        nobody = boat = wrong = treaty = callOff = payLabel = payWhen = payRefused = null;
        seller = null;
        inWork = null;
        stale = false;
        if (shown is not { } def) return;
        NamedArgument vehicle = def.Vessel.label.Named("VEHICLE");
        foreach (VesselOrder order in GameComponent_PhobosVesselSales.Current?.Orders ?? (IReadOnlyList<VesselOrder>)new List<VesselOrder>())
        {
            if (order.def != def) continue;
            waiting.Add(StandingOf(order));
            if (!VesselOrders.InWork(order)) continue;
            inWork = order;
            callOff = "PhobosVesselOrder_CallOffAsk".Translate(vehicle, order.seller.Name.Named("SELLER"), order.paid.ToString("N0").Named("PAID")).Resolve();
            if (VesselOrders.NextPayment(order) is not { } next) continue;
            payLabel = "PhobosVesselOrder_PayNow".Translate(next.Lacking.ToString("N0").Named("SILVER")).Resolve();
            payRefused = VesselOrders.PayRefusal(order, map);
            payWhen = next.Due ? null : "PhobosVesselOrder_PayWhen".Translate(Mathf.CeilToInt((float)next.Days).Named("DAYS")).Resolve();
        }
        sellers = VesselSales.Sellers(def);
        foreach (VesselSeller each in sellers) stands.Add(VesselSales.StandingWords(each));
        silver = "PhobosVesselSale_Silver".Translate(VesselSales.SilverAt(map).ToString("N0").Named("SILVER")).Resolve();
        if (sellers.Count == 0)
        {
            nobody = "PhobosVesselSale_EmptyNobody".Translate(vehicle).Resolve();
            return;
        }
        if (!sellers.Any(static s => s.Ready))
        {
            // The one thing nearest to a sale: whoever lacks the least goodwill, where goodwill is all that is lacking.
            VesselSeller? nearest = sellers.Where(static s => s.Standing == SellerStanding.NotClose).OrderByDescending(static s => s.Faction.PlayerGoodwill).FirstOrDefault();
            nobody = nearest == null ? "PhobosVesselSale_EmptyNotNow".Translate(vehicle).Resolve()
                : "PhobosVesselSale_EmptyNotClose".Translate(vehicle, nearest.Faction.Name.Named("SELLER"),
                    VesselSaleRule.GoodwillLacking(false, nearest.Faction.PlayerGoodwill, def.closeGoodwill).Named("GOODWILL")).Resolve();
        }
        seller = sellers.FirstOrDefault(s => s.Faction == picked) ?? sellers[0];
        picked = seller.Faction;
        NamedArgument who = seller.Faction.Name.Named("SELLER"), price = def.price.ToString("N0").Named("SILVER");
        var column = new KitOffer("PhobosVesselSale_HeadTheirs".Translate().Resolve()) { Who = seller.Faction.Name };
        if (seller.Vessel.state != FactionVesselState.Home || seller.Town is not { } town)
        {
            boat = VesselSales.StandingWords(seller);
            offers.Add(column with
            {
                Lines = new KitOfferLine[] { new("PhobosVesselSale_LinePrice".Translate().Resolve(), "PhobosVesselSale_SilverOf".Translate(price).Resolve(), Strong: true) },
                Button = "PhobosVesselSale_Buy".Translate(price).Resolve(),
                Refused = VesselSales.Refusal(seller, map),
            });
            offerNew.Add(false);
            return;
        }
        NamedArgument place = town.Label.Named("TOWN");
        KitOfferLine? brought = BringLine(def, seller.Faction, town);
        (double age, double wear) = VesselSales.Kept(def, seller.Vessel.built);
        boat = "PhobosVesselSale_Boat".Translate(vehicle, who, place, VesselSales.GradeWords(seller.Vessel.quietDecibels).Named("GRADE"), age.ToString("0").Named("DAYS"),
            ((float)wear).ToStringPercent().Named("WEAR"), def.Launchers.Named("TUBES")).Resolve();
        offers.Add(column with
        {
            Lines = new KitOfferLine[]
            {
                new("PhobosVesselSale_LinePrice".Translate().Resolve(), "PhobosVesselSale_SilverOf".Translate(price).Resolve(), Strong: true),
                new("PhobosVesselSale_LineNow".Translate().Resolve(), "PhobosVesselSale_AllOfIt".Translate().Resolve()),
                new("PhobosVesselSale_LineHanded".Translate().Resolve(), "PhobosVesselSale_AtOnce".Translate(place).Resolve()),
            }.Concat(brought is { } line ? new[] { line } : Array.Empty<KitOfferLine>()).ToArray(),
            Words = (VesselSales.AtQuay(seller) != null ? "PhobosVesselSale_WordsTheirsHere" : "PhobosVesselSale_WordsTheirs").Translate(who, vehicle, price, place).Resolve(),
            Button = "PhobosVesselSale_Buy".Translate(price).Resolve(),
            Refused = VesselSales.Refusal(seller, map),
        });
        offerNew.Add(false);
        string heldLimit = VesselSales.HeldLimit(def, seller.Faction.Name, (int)def.heldDays);
        wrong = "PhobosVesselSale_Wrong".Translate(who, place, heldLimit.Named("LIMIT")).Resolve();
        if (brought != null)
            wrong += "\n\n" + "PhobosVesselBring_Wrong".Translate(who, place, VesselBring.WaitDays(def)).Resolve();
        // Bought on her town's open map she is handed over there, so what follows is only for one left behind.
        if (VesselSales.AtQuay(seller) != null) wrong = "PhobosVesselSale_WrongHere".Translate(place).Resolve() + "\n\n" + wrong;
        if (VesselOrders.Offered(def))
        {
            int days = VesselOrders.BuildDays(def, seller.Faction);
            int[] parts = VesselOrders.Parts(def);
            long[] ends = VesselOrderRule.StageEnds((long)days * GenDate.TicksPerDay, def.stages.Select(static s => (double)s.work).ToList());
            var later = new List<string>();
            for (int i = 1; i < parts.Length; i++)
                if (parts[i] > 0)
                    later.Add("PhobosVesselOrder_PartOn".Translate(parts[i].ToString("N0").Named("SILVER"), (ends[i - 1] / GenDate.TicksPerDay).Named("DAY")).Resolve());
            NamedArgument first = parts[0].ToString("N0").Named("SILVER"), length = days.Named("DAYS");
            string date = GenDate.DateFullStringAt(GenTicks.TicksAbs + (long)days * GenDate.TicksPerDay, Find.WorldGrid.LongLatOf(map.Tile));
            (Settlement Town, float Saves)? hall = VesselOrders.Hall(def, seller.Faction);
            offers.Add(new KitOffer("PhobosVesselOrder_HeadNew".Translate().Resolve())
            {
                Who = seller.Faction.Name,
                Lines = new KitOfferLine[]
                {
                    new("PhobosVesselSale_LinePrice".Translate().Resolve(), "PhobosVesselSale_SilverOf".Translate(price).Resolve(), Strong: true),
                    new("PhobosVesselSale_LineNow".Translate().Resolve(), "PhobosVesselSale_SilverOf".Translate(first).Resolve()),
                    new("PhobosVesselOrder_LineLater".Translate().Resolve(), later.ToCommaList(useAnd: true)),
                    new("PhobosVesselOrder_LineGoods".Translate().Resolve(),
                        "PhobosVesselOrder_GoodsUpTo".Translate(((int)(def.price * def.goodsShare)).ToString("N0").Named("SILVER")).Resolve(),
                        Tip: "PhobosVesselOrder_GoodsTip".Translate(VesselOrders.GoodsWords(def).Named("GOODS"), place).Resolve()),
                    new("PhobosVesselOrder_LineReady".Translate().Resolve(), "PhobosVesselOrder_ReadyIn".Translate(length, date.Named("DATE")).Resolve(),
                        Tip: hall is { } speeds
                            ? "PhobosVesselOrder_HallTip".Translate(speeds.Town.Label.Named("TOWN"), ((int)def.buildDays).Named("DAYS")).Resolve() : null),
                }.Concat(brought is { } bring ? new[] { bring } : Array.Empty<KitOfferLine>()).ToArray(),
                Words = "PhobosVesselOrder_WordsNew".Translate(who, vehicle, def.price.ToString("N0").Named("PRICE"), first, length, place).Resolve(),
                Button = "PhobosVesselOrder_Order".Translate(first).Resolve(),
                Refused = VesselOrders.Refusal(seller, map),
            });
            offerNew.Add(true);
            wrong += "\n\n" + "PhobosVesselOrder_Wrong".Translate(who, place, ((int)def.waitDays).Named("DAYS"), heldLimit.Named("LIMIT")).Resolve();
        }
        wrong += "\n\n" + "PhobosVesselNotice_Wrong".Translate(who).Resolve();
        if (VesselSales.Treaty(def, sealTubes) is not { } pact) return;
        NamedArgument with = pact.With.Name.Named("FACTION"), limit = pact.Limit.Named("LIMIT"), tubes = def.Launchers.Named("TUBES"), over = pact.Over.Named("OVER"),
            held = pact.Held.Named("HELD");
        treatyLamp = pact.Over > 0 ? KitLampState.Bad : KitLampState.Good;
        treaty = (sealTubes ? pact.Over > 0 ? "PhobosVesselSale_TreatySealedOver" : "PhobosVesselSale_TreatySealed"
            : pact.Over > 0 ? "PhobosVesselSale_TreatyOver" : "PhobosVesselSale_TreatyKept").Translate(with, limit, tubes, over, held).Resolve();
        sealTip = "PhobosVesselSale_SealTip".Translate().Resolve();
    }

    /// <summary>One boat of ours, with the button that has her brought where she waits at a town and her seller's crew would come.</summary>
    Standing StandingOf(VesselOrder order)
    {
        string words = VesselSales.Standing(order);
        if (VesselBring.WhyLyingOff(order) is { } why) words += " " + why;
        if (!VesselSales.Waits(order) || !VesselBring.Offered(order.def)) return new Standing(words, order);
        BringPlan plan = VesselBring.Plan(order, map);
        return new Standing(words, order,
            plan.Owed > 0 ? "PhobosVesselBring_Button".Translate(plan.Owed.ToString("N0").Named("SILVER")).Resolve() : "PhobosVesselBring_ButtonPaid".Translate().Resolve(),
            plan.Open ? "PhobosVesselBring_When".Translate(plan.Home!.Parent.LabelCap.Named("PLACE"), VesselBring.Days(plan.Days)).Resolve() : null, plan.Why);
    }

    /// <summary>What an offer says of having her brought: for how much and in how many days, or that no harbour of ours could take her yet, with the reason as its tooltip.</summary>
    KitOfferLine? BringLine(PhobosVesselSaleDef def, Faction from, Settlement town)
    {
        if (!VesselBring.Offered(def)) return null;
        BringPlan plan = VesselBring.Plan(def, from, town, map);
        string label = "PhobosVesselBring_Line".Translate().Resolve();
        // The silver is asked for only once she is ready to be sent, so a purse that is short today is no "not yet" here.
        return plan.Home != null
            ? new(label, "PhobosVesselBring_LineFor".Translate(def.bringFee.ToString("N0").Named("SILVER"), VesselBring.Days(plan.Days)).Resolve(),
                Tip: "PhobosVesselBring_Tip".Translate(from.Name.Named("SELLER"), plan.Home.Parent.LabelCap.Named("PLACE"), VesselBring.WaitDays(def)).Resolve())
            : new(label, "PhobosVesselBring_LineNotYet".Translate().Resolve(), Tip: plan.Why);
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (shown == null)
        {
            KitText.Empty(body, "PhobosVesselSale_EmptyNone".Translate().Resolve());
            return;
        }
        if (stale) Read();
        Rect view = scroll.Begin(body);
        float y = 0f, width = view.width;
        if (defs.Count > 1) y = Picks(width, y);
        foreach (Standing each in waiting)
        {
            y = Banner(width, y, KitLampState.Waiting, each.Words);
            if (each.Bring == null) continue;
            var row = new Rect(0f, y - 4f, width, RowHeight);
            NamedArgument from = each.Order.seller.Name.Named("SELLER");
            if (KitButtons.ActInRow(row, OrderButtonWidth, each.Bring, each.BringRefused, "PhobosVesselBring_ButtonTip".Translate(from, VesselBring.WaitDays(each.Order.def)).Resolve()))
            {
                VesselBring.Bring(each.Order, map);
                stale = true;
            }
            if (each.BringRefused == null && each.BringWhen != null)
                KitText.Cut(new Rect(OrderButtonWidth + Gap, row.y, width - OrderButtonWidth - Gap, RowHeight), each.BringWhen, GameFont.Small, KitColours.Quiet);
            y += RowHeight + Gap;
        }
        if (inWork is { } order)
        {
            if (payLabel != null)
            {
                var pay = new Rect(0f, y - 4f, width, RowHeight);
                if (KitButtons.ActInRow(pay, OrderButtonWidth, payLabel, payRefused, "PhobosVesselOrder_PayTip".Translate().Resolve()))
                {
                    VesselOrders.PayNext(order, map);
                    stale = true;
                }
                if (payRefused == null && payWhen != null)
                    KitText.Cut(new Rect(OrderButtonWidth + Gap, pay.y, width - OrderButtonWidth - Gap, RowHeight), payWhen, GameFont.Small, KitColours.Quiet);
                y += RowHeight + 4f;
            }
            // Calling an order off loses what was paid, so the game's own question is asked first.
            if (KitButtons.ActInRow(new Rect(0f, y - 4f, width, RowHeight), OrderButtonWidth, "PhobosVesselOrder_CallOff".Translate().Resolve(), null))
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(callOff, () =>
                {
                    VesselOrders.CallOff(order);
                    stale = true;
                }, destructive: true));
            y += RowHeight + Gap;
        }

        y = KitRows.SectionBar(y, width, null, "PhobosVesselSale_PartSellers".Translate().Resolve(), sellers.Count == 0 ? null : sellers.Count.ToString()) + 4f;
        for (int i = 0; i < sellers.Count; i++)
        {
            var row = new Rect(0f, y, width, RowHeight);
            KitRows.Row(row, i, sellers[i].Faction == picked);
            float name = width * NameShare;
            KitText.Cut(new Rect(8f, y, name - 8f, RowHeight), sellers[i].Faction.Name);
            KitText.Cut(new Rect(name + 8f, y, width - name - 16f, RowHeight), stands[i], GameFont.Small, sellers[i].Ready ? KitColours.Good : KitColours.Quiet);
            if (Widgets.ButtonInvisible(row) && sellers[i].Faction != picked)
            {
                picked = sellers[i].Faction;
                Read();
                scroll.End(y);
                return;
            }
            y += RowHeight;
        }
        if (nobody != null) y = Banner(width, y + 4f, KitLampState.Waiting, nobody);
        y += Gap;

        if (boat != null)
        {
            y = KitRows.SectionBar(y, width, null, "PhobosVesselSale_PartBoat".Translate().Resolve()) + 4f;
            y += KitText.Quiet(new Rect(0f, y, width, 120f), boat) + Gap;
        }
        if (offers.Count > 0)
        {
            y = KitRows.SectionBar(y, width, null, "PhobosVesselSale_PartCost".Translate().Resolve()) + 6f;
            if (treaty != null)
            {
                y = Banner(width, y, treatyLamp, treaty);
                if (KitRows.Switch(new Rect(0f, y - 4f, 330f, PickHeight), "PhobosVesselSale_Seal".Translate().Resolve(), sealTubes, sealTip))
                {
                    sealTubes = !sealTubes;
                    Read();
                    scroll.End(y);
                    return;
                }
                y += PickHeight + 4f;
            }
            float tall = KitOffers.HeightOf(offers, width);
            int pressed = KitOffers.Draw(new Rect(0f, y, width, tall), offers);
            y += tall + 6f;
            if (pressed >= 0 && seller != null)
            {
                if (offerNew[pressed]) VesselOrders.Order(seller, map, sealTubes && treaty != null);
                else VesselSales.Buy(seller, map, sealTubes && treaty != null);
                Read();
                scroll.End(y);
                return;
            }
            y += KitText.Quiet(new Rect(0f, y, width, 40f), silver!) + Gap;
        }
        if (wrong != null)
        {
            y = KitRows.SectionBar(y, width, null, "PhobosVesselSale_PartWrong".Translate().Resolve()) + 4f;
            y += KitText.Quiet(new Rect(0f, y, width, 160f), wrong) + Gap;
        }
        scroll.End(y);
    }

    float Picks(float width, float y)
    {
        float x = 0f;
        foreach (PhobosVesselSaleDef def in defs)
        {
            if (x > 0f && x + PickWidth > width)
            {
                x = 0f;
                y += PickHeight + 4f;
            }
            if (KitRows.Toggle(new Rect(x, y, PickWidth, PickHeight), def.Vessel.LabelCap, def == shown) && def != shown)
            {
                shown = def;
                picked = null;
                Read();
            }
            x += PickWidth + 6f;
        }
        return y + PickHeight + Gap;
    }

    static float Banner(float width, float y, KitLampState state, string words)
    {
        float height = KitBanner.HeightOf(words, width);
        KitBanner.Draw(new Rect(0f, y, width, height), state, words);
        return y + height + Gap;
    }
}

/// <summary>
/// Who goes aboard a bought boat at her seller's town (SO15): the caravan's people, each ticked or not, and whoever cannot go greyed with the reason. Presentation
/// only: <see cref="VesselSales.TakeOver"/> acts, and refuses for itself.
/// </summary>
public sealed class Dialog_PhobosVesselTakeOver : KitDialog
{
    const float RowHeight = 28f, FootHeight = 36f, ButtonWidth = 200f, Gap = 10f;

    readonly VesselOrder order;
    readonly Caravan caravan;
    readonly List<Pawn> people;
    readonly List<string?> whyNot = new();
    readonly HashSet<Pawn> chosen = new();
    readonly KitScroll scroll = new();
    readonly string intro;
    string? refused;

    public Dialog_PhobosVesselTakeOver(VesselOrder order, Caravan caravan)
    {
        this.order = order;
        this.caravan = caravan;
        people = VesselSales.People(caravan).OrderBy(static p => p.LabelShort).ToList();
        foreach (Pawn pawn in people) whyNot.Add(VesselSales.Choosable(caravan, pawn));
        intro = "PhobosVesselSale_TakeIntro".Translate(order.def.Vessel.label.Named("VEHICLE"), VesselSales.ToOperate(order.def).Named("COUNT"),
            VesselSales.Seats(order.def).Named("SEATS")).Resolve();
        Read();
    }

    protected override Vector2 WantedSize => new(560f, 560f);

    protected override string Title => "PhobosVesselSale_TakeTitle".Translate(order.def.Vessel.label.Named("VEHICLE")).Resolve();

    protected override string GuideName => "vessel-sales";

    void Read() => refused = VesselSales.TakeOverRefusal(order, caravan) ?? VesselSales.CrewRefusal(order, caravan, chosen);

    protected override void DrawBody(Rect body, Rect whole)
    {
        float y = body.y + KitText.Quiet(new Rect(body.x, body.y, body.width, 90f), intro) + Gap;
        var list = new Rect(body.x, y, body.width, body.yMax - y - FootHeight - Gap);
        Rect view = scroll.Begin(list);
        float at = 0f;
        for (int i = 0; i < people.Count; i++)
        {
            Pawn pawn = people[i];
            var row = new Rect(0f, at, view.width, RowHeight);
            KitRows.Row(row, i, chosen.Contains(pawn));
            if (whyNot[i] is { } why)
            {
                KitText.Cut(new Rect(34f, at, view.width * 0.4f - 34f, RowHeight), pawn.LabelShortCap, GameFont.Small, KitColours.Dim);
                KitButtons.Reason(new Rect(view.width * 0.4f + 6f, at, view.width * 0.6f - 12f, RowHeight), why);
            }
            else
            {
                bool on = chosen.Contains(pawn), was = on;
                Widgets.Checkbox(new Vector2(6f, at + 2f), ref on);
                KitText.Cut(new Rect(34f, at, view.width - 40f, RowHeight), pawn.LabelShortCap);
                if (Widgets.ButtonInvisible(row)) on = !was;
                if (on != was)
                {
                    if (on) chosen.Add(pawn);
                    else chosen.Remove(pawn);
                    Read();
                }
            }
            at += RowHeight;
        }
        scroll.End(at);
        var foot = new Rect(body.x, body.yMax - FootHeight, body.width, FootHeight);
        if (!KitButtons.ActInRow(foot, ButtonWidth, "PhobosVesselSale_TakeButton".Translate(order.def.Vessel.label.Named("VEHICLE")).Resolve(), refused)) return;
        if (VesselSales.TakeOver(order, caravan, chosen.ToList())) Close();
        else Read();
    }
}

/// <summary>
/// Goods a caravan hands over toward a boat on order, at her yard's town (0.43.0; SO6): each kind her yard can use, how many the caravan has, what one is
/// worth, and how many to give, in the game's own number box. Its foot says what they are worth and what they count for. Presentation only:
/// <see cref="VesselOrders.PayInGoods"/> acts, and refuses for itself.
/// </summary>
public sealed class Dialog_PhobosVesselGoods : KitDialog
{
    const float RowHeight = 30f, FootHeight = 36f, ButtonWidth = 200f, Gap = 10f, EntryWidth = 200f;

    readonly VesselOrder order;
    readonly Caravan caravan;
    readonly List<(ThingDef Good, int Count, float Each)> goods;
    readonly int[] give;
    readonly string[] buffers;
    readonly KitScroll scroll = new();
    readonly int room;
    readonly string intro;
    string foot = "";
    string? refused;

    public Dialog_PhobosVesselGoods(VesselOrder order, Caravan caravan)
    {
        this.order = order;
        this.caravan = caravan;
        goods = VesselOrders.GoodsOf(order, caravan);
        give = new int[goods.Count];
        buffers = new string[goods.Count];
        room = VesselOrders.GoodsRoom(order);
        intro = "PhobosVesselOrder_GoodsIntro".Translate(order.def.Vessel.label.Named("VEHICLE"), order.seller.Name.Named("SELLER"), room.ToString("N0").Named("SILVER"),
            order.paid.ToString("N0").Named("PAID"), order.price.ToString("N0").Named("PRICE")).Resolve();
        Read();
    }

    protected override Vector2 WantedSize => new(600f, 520f);

    protected override string Title => "PhobosVesselOrder_GoodsTitle".Translate(order.def.Vessel.label.Named("VEHICLE")).Resolve();

    protected override string GuideName => "vessel-sales";

    void Read()
    {
        double worth = 0;
        for (int i = 0; i < goods.Count; i++) worth += give[i] * (double)goods[i].Each;
        int credit = VesselOrderRule.GoodsCredit(worth, room);
        foot = (worth > room ? "PhobosVesselOrder_GoodsFootOver" : "PhobosVesselOrder_GoodsFoot").Translate(
            ((int)worth).ToString("N0").Named("WORTH"), credit.ToString("N0").Named("SILVER")).Resolve();
        refused = VesselOrders.GoodsRefusal(order, caravan) ?? (credit <= 0 ? "PhobosVesselOrder_GoodsChoose".Translate().Resolve() : null);
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        float y = body.y + KitText.Quiet(new Rect(body.x, body.y, body.width, 90f), intro) + Gap;
        var list = new Rect(body.x, y, body.width, body.yMax - y - FootHeight - Gap);
        Rect view = scroll.Begin(list);
        float at = 0f;
        for (int i = 0; i < goods.Count; i++)
        {
            (ThingDef good, int count, float each) = goods[i];
            KitRows.Row(new Rect(0f, at, view.width, RowHeight), i, give[i] > 0);
            float name = view.width - EntryWidth - 12f;
            KitText.Cut(new Rect(8f, at, name * 0.5f, RowHeight), "PhobosVesselOrder_GoodsHave".Translate(good.LabelCap.Named("GOOD"), count.Named("COUNT")).Resolve());
            KitText.Cut(new Rect(8f + name * 0.5f, at, name * 0.5f - 8f, RowHeight), "PhobosVesselOrder_GoodsEach".Translate(each.ToString("0.##").Named("SILVER")).Resolve(),
                GameFont.Small, KitColours.Quiet);
            int was = give[i];
            Widgets.IntEntry(new Rect(view.width - EntryWidth - 4f, at + 2f, EntryWidth, RowHeight - 4f), ref give[i], ref buffers[i], good.stackLimit >= 50 ? 10 : 1);
            give[i] = Mathf.Clamp(give[i], 0, count);
            if (give[i] != was)
            {
                buffers[i] = give[i].ToString();
                Read();
            }
            at += RowHeight;
        }
        scroll.End(at);
        var row = new Rect(body.x, body.yMax - FootHeight, body.width, FootHeight);
        KitText.Cut(new Rect(row.x, row.y, row.width - ButtonWidth - 12f, row.height), foot, GameFont.Small, KitColours.Quiet);
        if (!KitButtons.Act(new Rect(row.xMax - ButtonWidth, row.y + 2f, ButtonWidth, row.height - 4f), "PhobosVesselOrder_GoodsButton".Translate().Resolve(), refused)) return;
        var counts = new Dictionary<ThingDef, int>();
        for (int i = 0; i < goods.Count; i++)
            if (give[i] > 0) counts[goods[i].Good] = give[i];
        VesselOrders.PayInGoods(order, caravan, counts);
        Close();
    }
}
