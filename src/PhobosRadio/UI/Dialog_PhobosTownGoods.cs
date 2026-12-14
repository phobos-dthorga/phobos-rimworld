using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Trade;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Ordering goods from a town (Radio 0.341.0; docs/development/mail-and-data-connections.md, MD17): its real stock with the game's own count box
/// and arrows, the price agreed for one of each, how the goods come (each way greyed with its reason where the town lacks it), the delivery
/// charge and the total, all before ordering. Presentation only: the order is one call to <see cref="TownGoods.PlaceFromDesk"/>.
/// Where the town keeps a shop of its own beside its trader (D'thorga Framework's town shops), a row of buttons picks whose goods are shown
/// (Radio 0.477.0).
/// </summary>
public sealed class Dialog_PhobosTownGoods : KitDialog
{
    const float Line = 26f, ButtonHeight = 34f, WayWidth = 180f, Gap = 8f, FootLines = 5;

    readonly Settlement town;
    readonly Map home;
    readonly Pawn caller;
    /// <summary>The desk the caller places the order from (MD18 slice A): they are called there when not sitting at it; null when already on the line.</summary>
    readonly Thing? desk;
    readonly List<TransferableOneWay> rows = new();
    readonly Dictionary<TransferableOneWay, float> prices = new();
    int way;
    /// <summary>MD18: pay from the colony's account at the town, so the goods come already paid.</summary>
    bool payAhead;
    /// <summary>The rest of MD18 slice C: which account pays, by id; the one at the town when the colony is a member there, else the first that can.</summary>
    int payFrom;
    Vector2 scroll;
    float listHeight;
    /// <summary>Radio 0.477.0: the shop whose goods are shown, or null for the town's own trader.</summary>
    PhobosTownShopDef? shop;
    /// <summary>Who sells at the town, read once when the window opens rather than each frame.</summary>
    readonly List<Settlement_TraderTracker> sellers;

    public Dialog_PhobosTownGoods(Settlement town, Map home, Pawn caller, Thing? desk = null)
    {
        this.desk = desk;
        this.town = town;
        this.home = home;
        this.caller = caller;
        sellers = TownSellers.At(town);
        shop = TownGoods.FirstOpen(town).Shop;
        Fill();
        way = TownGoods.WayRefusal(town, home, TownGoods.WayCaravan) == null ? TownGoods.WayCaravan : TownGoods.WayCollect;
        payFrom = (CreditUnion.Of(town) ?? CreditUnion.Accounts.FirstOrDefault())?.id ?? 0;
    }

    /// <summary>The chosen seller's goods and prices, afresh: what was chosen from another seller is let go.</summary>
    void Fill()
    {
        rows.Clear();
        prices.Clear();
        foreach (Thing thing in TownGoods.Stock(town, shop)) TransferRows.Add(rows, thing);
        foreach (TransferableOneWay row in rows) prices[row] = TownGoods.UnitPrice(row.AnyThing, town, caller, shop);
    }

    /// <summary>The account chosen to pay ahead, if it still exists.</summary>
    CreditUnionAccount? Payer => CreditUnion.Accounts.FirstOrDefault(each => each.id == payFrom);

    /// <summary>Whether the chosen account is at another town, so the payment travels as a transfer first.</summary>
    bool ByTransfer => Payer is { } payer && payer.town != town;

    protected override Vector2 WantedSize => new(760f, 700f);

    protected override string Title => "PhobosRadioGoods_Title".Translate(town.LabelCap.Named("TOWN")).Resolve();

    float GoodsTotal => rows.Sum(row => row.CountToTransfer * prices[row]);

    protected override void DrawBody(Rect body, Rect whole)
    {
        float y = body.y;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            string intro = "PhobosRadioGoods_Intro".Translate(caller.LabelShort.Named("CALLER"), town.LabelCap.Named("TOWN")).Resolve();
            float height = Text.CalcHeight(intro, body.width);
            Widgets.Label(new Rect(body.x, y, body.width, height), intro);
            y += height + Gap;
        }
        if (DrawSellers(new Rect(body.x, y, body.width, ButtonHeight))) y += ButtonHeight + Gap;
        float foot = ButtonHeight + Gap + FootLines * Line + ButtonHeight + Gap;
        var list = new Rect(body.x, y, body.width, body.yMax - y - foot);
        var view = new Rect(0f, 0f, list.width - 16f, Mathf.Max(listHeight, list.height));
        Widgets.BeginScrollView(list, ref scroll, view);
        float at = TransferRows.Section(0f, view.width, "PhobosRadioGoods_Goods".Translate().Resolve());
        listHeight = TransferRows.Draw(at, view.width, rows, "PhobosRadioGoods_NoStock".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            row => "PhobosRadioGoods_Each".Translate(prices[row].ToStringMoney().Named("PRICE")).Resolve());
        Widgets.EndScrollView();
        y = list.yMax + Gap;
        DrawWays(new Rect(body.x, y, body.width, ButtonHeight));
        y += ButtonHeight + Gap;
        DrawSums(new Rect(body.x, y, body.width, FootLines * Line));
        if (RadioMod.Settings.creditUnions) DrawPayAhead(new Rect(body.x, body.yMax - ButtonHeight, body.width - WayWidth - Gap, ButtonHeight));
        DrawPlace(new Rect(body.xMax - WayWidth, body.yMax - ButtonHeight, WayWidth, ButtonHeight));
    }

    /// <summary>One button for each seller at the town, the chosen one lit, each greyed with its reason when it is not trading; none with one seller.</summary>
    bool DrawSellers(Rect area)
    {
        if (sellers.Count < 2) return false;
        for (int i = 0; i < sellers.Count; i++)
        {
            PhobosTownShopDef? each = TownSellers.ShopOf(sellers[i]);
            var button = new Rect(area.x + i * (WayWidth + Gap), area.y, WayWidth, area.height);
            string? refused = TownGoods.Refusal(town, each);
            if (shop == each) Widgets.DrawHighlightSelected(button);
            if (refused != null) TooltipHandler.TipRegion(button, refused);
            string label = TownSellers.Name(sellers[i]).CapitalizeFirst();
            if (Widgets.ButtonText(button, label, active: refused == null) && refused == null && shop != each)
            {
                shop = each;
                Fill();
            }
        }
        return true;
    }

    void DrawWays(Rect area)
    {
        int[] ways = { TownGoods.WayCaravan, TownGoods.WayTruck, TownGoods.WayCollect };
        for (int i = 0; i < ways.Length; i++)
        {
            int each = ways[i];
            var button = new Rect(area.x + i * (WayWidth + Gap), area.y, WayWidth, area.height);
            string? refused = TownGoods.WayRefusal(town, home, each);
            if (way == each) Widgets.DrawHighlightSelected(button);
            string label = (each switch { TownGoods.WayCaravan => "PhobosRadioGoods_WayCaravan".Translate(), TownGoods.WayTruck => "PhobosRadioGoods_WayTruck".Translate(), _ => "PhobosRadioGoods_WayCollect".Translate() }).Resolve();
            TooltipHandler.TipRegion(button, refused ?? (each switch
            {
                TownGoods.WayCaravan => "PhobosRadioGoods_WayCaravanTip".Translate(town.LabelCap.Named("TOWN"), TownGoods.TravelTicks(town, home).ToStringTicksToPeriod().Named("TIME")),
                TownGoods.WayTruck => "PhobosRadioGoods_WayTruckTip".Translate(town.LabelCap.Named("TOWN"), TownGoods.TravelTicks(town, home, each).ToStringTicksToPeriod().Named("TIME")),
                _ => "PhobosRadioGoods_WayCollectTip".Translate(town.LabelCap.Named("TOWN"), TownGoods.HoldDays(town).Named("DAYS")),
            }).Resolve());
            if (Widgets.ButtonText(button, label, active: refused == null) && refused == null) way = each;
        }
    }

    void DrawSums(Rect area)
    {
        int goods = Mathf.RoundToInt(GoodsTotal);
        int charge = TownGoods.Charge(town, home, way);
        string how = way != TownGoods.WayCollect
            ? "PhobosRadioGoods_ChargeHow".Translate(TownGoods.PerTile(way).Named("PERTILE"), Mathf.RoundToInt(TownGoods.Tiles(town, home)).Named("TILES"),
                RadioRulesDef.Current.townGoodsChargeLeast.Named("LEAST")).Resolve()
            : "PhobosRadioGoods_ChargeNone".Translate().Resolve();
        string when = way == TownGoods.WayCaravan
            ? "PhobosRadioGoods_WhenCaravan".Translate(TownGoods.TravelTicks(town, home).ToStringTicksToPeriod().Named("TIME")).Resolve()
            : way == TownGoods.WayTruck
            ? "PhobosRadioGoods_WhenTruck".Translate(TownGoods.TravelTicks(town, home, way).ToStringTicksToPeriod().Named("TIME")).Resolve()
            : "PhobosRadioGoods_WhenCollect".Translate(town.LabelCap.Named("TOWN"), TownGoods.HoldDays(town).Named("DAYS"),
                RadioRulesDef.Current.townGoodsMissedGoodwill.Named("GOODWILL")).Resolve();
        string[] lines =
        {
            "PhobosRadioGoods_GoodsTotal".Translate(goods.Named("SILVER")).Resolve(),
            "PhobosRadioGoods_Charge".Translate(charge.Named("CHARGE")).Resolve() + " " + how,
            "PhobosRadioGoods_Total".Translate((goods + charge).Named("SILVER")).Resolve(),
            !payAhead ? "PhobosRadioGoods_PayLater".Translate().Resolve()
                : ByTransfer && Payer is { } payer
                ? "PhobosRadioBank_PayFromLine".Translate((goods + charge).Named("SILVER"), CreditUnion.FeeTo(payer, town.Tile, goods + charge).Named("FEE"), payer.townName.Named("FROM"),
                    town.LabelCap.Named("TOWN")).Resolve()
                : "PhobosRadioBank_PayAheadLine".Translate((goods + charge).Named("SILVER"), town.LabelCap.Named("TOWN")).Resolve(),
            when,
        };
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            for (int i = 0; i < lines.Length; i++)
            {
                var line = new Rect(area.x, area.y + i * Line, area.width, Line);
                Widgets.Label(line, lines[i].Truncate(line.width));
                TooltipHandler.TipRegion(line, lines[i]);
            }
    }

    void DrawPlace(Rect button)
    {
        string? refused = rows.Any(static row => row.CountToTransfer > 0) ? TownGoods.WayRefusal(town, home, way) : "PhobosRadioGoods_NothingChosen".Translate().Resolve();
        if (refused != null) TooltipHandler.TipRegion(button, refused);
        if (!Widgets.ButtonText(button, "PhobosRadioGoods_Place".Translate().Resolve(), active: refused == null) || refused != null) return;
        if (TownGoods.PlaceFromDesk(town, home, caller, desk, way, Picks(), payAhead, payAhead && ByTransfer ? payFrom : 0, shop) is { } why) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
        else Close();
    }

    /// <summary>MD18 (Radio 0.344.0): pay from the account at the town; greyed with its reason where the colony cannot.</summary>
    /// <summary>The rest of slice C: a button beside it picks another of the colony's accounts, which pays by transfer first.</summary>
    void DrawPayAhead(Rect area)
    {
        int total = Mathf.CeilToInt(GoodsTotal) + TownGoods.Charge(town, home, way);
        CreditUnionAccount? payer = Payer;
        string? refused = payer == null ? CreditUnion.PayAheadRefusal(town, Mathf.Max(1, total)) : CreditUnion.PayFromRefusal(payer, town, Mathf.Max(1, total));
        if (refused != null) payAhead = false;
        string at = payer?.townName ?? town.LabelCap;
        string label = "PhobosRadioBank_PayAhead".Translate(at.Named("TOWN")).Resolve();
        TooltipHandler.TipRegion(area, refused ?? (ByTransfer
            ? "PhobosRadioBank_PayFromTip".Translate(at.Named("FROM"), town.LabelCap.Named("TOWN")).Resolve()
            : "PhobosRadioBank_PayAheadTip".Translate(town.LabelCap.Named("TOWN")).Resolve()));
        bool chosen = payAhead;
        float width = Mathf.Min(area.width - 130f, 360f);
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            Widgets.CheckboxLabeled(new Rect(area.x, area.y + (area.height - 24f) / 2f, width, 24f), label, ref chosen, disabled: refused != null);
        payAhead = chosen && refused == null;
        if (CreditUnion.Accounts.Count < 2) return;
        var pick = new Rect(area.x + width + Gap, area.y + (area.height - 28f) / 2f, 120f, 28f);
        if (!Widgets.ButtonText(pick, "PhobosRadioBank_PayFromPick".Translate().Resolve())) return;
        var options = new List<FloatMenuOption>();
        foreach (CreditUnionAccount each in CreditUnion.Accounts)
        {
            int id = each.id;
            string? why = CreditUnion.PayFromRefusal(each, town, Mathf.Max(1, total));
            string name = each.town == town ? "PhobosRadioBank_PayFromHere".Translate(each.townName.Named("TOWN")).Resolve()
                : "PhobosRadioBank_PayFromOption".Translate(each.townName.Named("FROM"), CreditUnion.FeeTo(each, town.Tile, Mathf.Max(1, total)).Named("FEE")).Resolve();
            options.Add(why == null ? new FloatMenuOption(name, () => payFrom = id) : new FloatMenuOption(name + " (" + why + ")", null));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>The chosen counts, spread over each row's stacks as the game's trade window takes them.</summary>
    List<(Thing, int)> Picks()
    {
        var picks = new List<(Thing, int)>();
        foreach (TransferableOneWay row in rows)
        {
            int left = row.CountToTransfer;
            foreach (Thing thing in row.things)
            {
                if (left <= 0) break;
                int take = Mathf.Min(left, thing.stackCount);
                picks.Add((thing, take));
                left -= take;
            }
        }
        return picks;
    }
}
