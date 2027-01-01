using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Asking (Radio 0.191.0; the record's ML22): the towns, what can be asked of the one chosen, with a tick for each so that several go together, and below it what is asked for
/// every few days. Presentation only: <see cref="SatelliteMail"/> sends and <see cref="MailOrders"/> keeps the orders.
/// </summary>
public sealed partial class Window_RadioMail
{
    const float AskHigh = 102f, OrderHigh = 26f;

    /// <summary>The lists of what can be asked and of what is asked every few days: their names, as saves and other mods know them (<see cref="PhobosLists"/>). Their rows are <see cref="AskRow"/> and <see cref="MailOrder"/>.</summary>
    public const string AskList = "PhobosRadio.Mail.Ask", OrdersList = "PhobosRadio.Mail.Orders";

    /// <param name="TakesTicks">How soon its answer would be home; <see cref="int.MaxValue"/> for never.</param>
    public sealed record AskRow(SatelliteMailDef Def, string? Refusal, string Takes, string Last, bool Bag, string? BagRefusal, int TakesTicks = int.MaxValue);

    readonly List<AskRow> asks = new();
    PhobosListBar<AskRow>? asksBar;
    PhobosListBar<MailOrder>? ordersBar;
    int asksVersion;

    PhobosListBar<AskRow> AsksBar => asksBar ??= SendBar<AskRow>(AskList, static row => row.Def, static row => row.Refusal, static row => row.TakesTicks, () => asksScroll = Vector2.zero);

    PhobosListBar<MailOrder> OrdersBar
    {
        get
        {
            if (ordersBar != null) return ordersBar;
            ordersBar = new PhobosListBar<MailOrder>(OrdersList, new[]
            {
                ListOrder<MailOrder>.Given("set", "PhobosRadioList_AsSetUp".Translate()),
                new("next", "PhobosRadioList_ByNextDue".Translate(), static (a, b) => a.nextAt.CompareTo(b.nextAt)),
                new("town", "PhobosRadioList_ByTown".Translate(), static (a, b) => string.Compare(a.townName, b.townName, StringComparison.CurrentCultureIgnoreCase)),
                new("kind", "PhobosRadioList_ByKind".Translate(), static (a, b) => string.Compare(a.def?.label ?? "", b.def?.label ?? "", StringComparison.CurrentCultureIgnoreCase)),
            }, changed: () => ordersScroll = Vector2.zero);
            var filters = new List<ListFilter<MailOrder>>();
            ListViewRule.AddPair(filters, "waits", "PhobosRadioList_GroupWaits".Translate(), "PhobosRadioList_WaitsFor".Translate(), "PhobosRadioList_WaitsNot".Translate(), static order => order.waits != null);
            ordersBar.SetFilters(filters);
            return ordersBar;
        }
    }
    readonly HashSet<SatelliteMailDef> ticked = new();
    string? askRefusal;
    int asksTick = -99999;
    Vector2 asksScroll, ordersScroll;

    /// <summary>The town that is asked: the place chosen, where that is one.</summary>
    Settlement? Asked => place is Settlement town && places.IndexOf(town) >= homes ? town : null;

    void ReadAsks()
    {
        int now = Find.TickManager.TicksGame;
        if (Asked == null && places.Count > homes)
        {
            place = places[homes];
            kindsTick = asksTick = -99999;
        }
        askRefusal = Refusal(asking: true);
        if (now - asksTick < KindsTicks && now >= asksTick) return;
        asksTick = now;
        asks.Clear();
        asksVersion++;
        if (Asked is not { } town) return;
        foreach (SatelliteMailDef def in SatelliteMail.Asked)
        {
            bool bag = Mailbags.Offers(def, home, town);
            int? takes = SatelliteMail.Estimate(def, home, town);
            asks.Add(new AskRow(def, SatelliteMail.Refusal(def, home, town), takes is { } ticks
                    ? "PhobosRadioMail_Takes".Translate(ticks.ToStringTicksToPeriod().Named("TIME")).Resolve() : "PhobosRadioMail_TakesNever".Translate().Resolve(),
                SatelliteMail.LastSent(def, town) is { } last ? "PhobosRadioAsk_Last".Translate((now - last).ToStringTicksToPeriod(allowSeconds: false, shortForm: true).Named("TIME")).Resolve() : "", bag, bag ? Mailbags.Refusal(def, home, town) : null,
                takes ?? int.MaxValue));
        }
    }

    void Ask(Rect rect)
    {
        Widgets.BeginGroup(rect);
        try
        {
            float y = 0f;
            if (askRefusal != null)
                using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, PhobosWidgets.Caution))
                {
                    float high = Text.CalcHeight(askRefusal, rect.width - 12f);
                    Widgets.Label(new Rect(6f, 0f, rect.width - 12f, high), askRefusal);
                    y = high + 6f;
                }
            Towns(new Rect(0f, y, TownsWidth, rect.height - y), homes);
            float x = TownsWidth + 10f, wide = rect.width - x;
            // The orders below, as many as there are up to a third of the height.
            int orders = MailOrders.Orders.Count;
            float ordersHigh = orders == 0 ? 0f : Mathf.Min(30f + orders * OrderHigh + (orders > 2 ? OrdersBar.Height(wide) : 0f), (rect.height - y) / 3f);
            Asks(new Rect(x, y, wide, rect.height - y - (ordersHigh > 0f ? ordersHigh + 8f : 0f)));
            if (ordersHigh > 0f) Orders(new Rect(x, rect.height - ordersHigh, wide, ordersHigh));
        }
        finally
        {
            Widgets.EndGroup();
        }
    }

    void Asks(Rect rect)
    {
        Widgets.BeginGroup(rect);
        bool compare = TownPrices.Sheets.Count > 0;
        float y = KitRows.SectionBar(0f, rect.width, SatelliteTextures.Mail, Asked is { } of ? "PhobosRadioAsk_SectionOf".Translate(of.LabelCap.Named("TOWN")).Resolve() : "PhobosRadioAsk_Section".Translate().Resolve(),
            rightReserve: compare ? 160f : 0f);
        if (compare)
        {
            var open = new Rect(rect.width - 154f, 1f, 150f, 23f);
            if (Widgets.ButtonText(open, "PhobosRadioAsk_CompareLabel".Translate())) Window_PriceList.Open(home);
            TooltipHandler.TipRegion(open, "PhobosRadioAsk_CompareTip".Translate());
        }
        if (Asked is not { } town)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(6f, y + 4f, rect.width - 12f, 60f), "PhobosRadioAsk_NoTowns".Translate());
            Widgets.EndGroup();
            return;
        }
        y = Grades(y);
        PhobosListBar<AskRow> bar = AsksBar;
        // A tick on something that is no longer shown goes, so nothing out of sight is ever asked for.
        if (bar.Refresh(asks, asksVersion)) ticked.RemoveWhere(def => !bar.Shown.Any(row => row.Def == def));
        IReadOnlyList<AskRow> shown = bar.Shown;
        if (asks.Count > 1) y += bar.Draw(new Rect(0f, y, rect.width, 0f));
        var outer = new Rect(0f, y, rect.width, rect.height - y - 40f);
        if (shown.Count == 0 && asks.Count > 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioList_NoneShownRows".Translate());
        var view = new Rect(0f, 0f, rect.width - 16f, shown.Count * AskHigh);
        Widgets.BeginScrollView(outer, ref asksScroll, view);
        for (int i = 0; i < shown.Count; i++) Row(new Rect(0f, i * AskHigh, view.width, AskHigh - 6f), shown[i], town);
        Widgets.EndScrollView();
        Send(new Rect(0f, rect.height - 34f, rect.width, 32f), town);
        Widgets.EndGroup();
    }

    void Row(Rect row, AskRow ask, Settlement town)
    {
        SatelliteMailDef def = ask.Def;
        bool may = ask.Refusal == null, on = may && ticked.Contains(def);
        Widgets.DrawBoxSolid(row, on ? new Color(1f, 1f, 1f, 0.07f) : RowFill);
        if (on) KitRows.Edge(row, SkyArc.DownColour);
        bool set = on;
        Widgets.Checkbox(new Vector2(row.x + 10f, row.y + 10f), ref set, 24f, disabled: !may);
        GUI.color = may ? Color.white : new Color(1f, 1f, 1f, 0.5f);
        GUI.DrawTexture(new Rect(row.x + 44f, row.y + 6f, 32f, 32f), def.Icon, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, may ? Color.white : Soft)) Widgets.Label(new Rect(row.x + 84f, row.y + 3f, 260f, 24f), "<b>" + def.LabelCap + "</b>");
        bool orders = def.repeatDays.Count > 0, side = orders || ask.Bag;
        // Why it cannot go now is worth more room than what it is.
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, may ? Soft : PhobosWidgets.Caution)) Widgets.Label(new Rect(row.x + 84f, row.y + 25f, row.width - 94f - (side ? 150f : 0f), 48f), ask.Refusal ?? def.description);
        float x = row.x + 84f;
        void Pill(string text, Color colour) => x += KitRows.Pill(x, row.yMax - KitRows.PillHeight - 5f, text, colour) + 5f;
        Pill(SatelliteMail.SizesText(def.RequestBits, def.ReplyBits), SkyArc.DownColour);
        Pill(ask.Takes, Soft);
        if (def.goodwillCost > 0) Pill("PhobosRadioMail_PillGoodwill".Translate((-def.goodwillCost).ToStringWithSign().Named("GOODWILL")).Resolve(), PhobosWidgets.Caution);
        if (ask.Last.Length > 0) Pill(ask.Last, Soft);
        if (orders) OrderButton(new Rect(row.xMax - 148f, row.y + 8f, 140f, 26f), def, town);
        if (ask.Bag && BagButton(new Rect(row.xMax - 148f, row.y + 40f, 140f, 26f), town, ask.BagRefusal))
        {
            Mailbags.AskFor(def, home, town);
            asksTick = readTick = -99999;
        }
        var rest = new Rect(row.x, row.y, row.width - (side ? 154f : 0f), row.height);
        if (Mouse.IsOver(rest))
        {
            Widgets.DrawHighlight(rest);
            TooltipHandler.TipRegion(rest, may ? def.description : def.description + "\n\n" + ask.Refusal);
        }
        // The whole row ticks it, not only the small box.
        if (may && set == on && Widgets.ButtonInvisible(rest)) set = !on;
        if (!may || set == on) return;
        if (set) ticked.Add(def); else ticked.Remove(def);
    }

    void OrderButton(Rect rect, SatelliteMailDef def, Settlement town)
    {
        MailOrder? order = MailOrders.Of(def, home.Parent, town);
        if (Widgets.ButtonText(rect, order == null ? "PhobosRadioAsk_Once".Translate() : "PhobosRadioAsk_EveryDays".Translate(order.days.Named("DAYS"))))
        {
            var options = new List<FloatMenuOption> { new("PhobosRadioAsk_OnceOption".Translate(), () => SetOrder(def, town, 0)) };
            options.AddRange(def.repeatDays.Select(days => new FloatMenuOption("PhobosRadioAsk_EveryDays".Translate(days.Named("DAYS")), () => SetOrder(def, town, days))));
            Find.WindowStack.Add(new FloatMenu(options));
        }
        TooltipHandler.TipRegion(rect, "PhobosRadioAsk_OrderTip".Translate(town.LabelCap.Named("TOWN"), MailOrders.Most.Named("MOST")));
    }

    void SetOrder(SatelliteMailDef def, Settlement town, int days)
    {
        MailOrders.Set(def, home, town, days);
        ReadAll();
    }

    /// <summary>One press for all that is ticked, with what it comes to.</summary>
    void Send(Rect rect, Settlement town)
    {
        List<SatelliteMailDef> chosen = asks.Where(ask => ask.Refusal == null && ticked.Contains(ask.Def)).Select(static ask => ask.Def).ToList();
        var button = new Rect(rect.x, rect.y, 240f, rect.height);
        if (Widgets.ButtonText(button, chosen.Count == 0 ? "PhobosRadioAsk_SendNone".Translate() : "PhobosRadioAsk_Send".Translate(chosen.Count.Named("COUNT")), active: chosen.Count > 0) && chosen.Count > 0)
        {
            int before = SatelliteMail.Items.Count;
            foreach (SatelliteMailDef def in chosen) SatelliteMail.Send(def, home, town, grade: grade, quiet: true);
            int sent = SatelliteMail.Items.Count - before;
            if (sent > 0) Messages.Message("PhobosRadioAsk_Sent".Translate(town.LabelCap.Named("TOWN"), sent.Named("COUNT")), town, MessageTypeDefOf.TaskCompletion, historical: false);
            if (Seen.Wants("radio.mail-asked")) Seen.Note("radio.mail-asked", null, town.LabelCap + ": " + string.Join(", ", chosen.Select(static def => def.label)), null, new[] { new KeyValuePair<string, double>("sent", sent) });
            ticked.Clear();
            ReadAll();
            return;
        }
        if (chosen.Count == 0) return;
        int costs = chosen.Sum(static def => def.goodwillCost);
        string text = SatelliteMail.SizesText(chosen.Sum(static def => def.RequestBits), chosen.Sum(static def => def.ReplyBits));
        if (costs > 0) text += "   " + "PhobosRadioMail_PillGoodwill".Translate((-costs).ToStringWithSign().Named("GOODWILL")).Resolve();
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(button.xMax + 12f, rect.y, rect.width - button.width - 12f, rect.height), text);
    }

    void Orders(Rect rect)
    {
        Widgets.BeginGroup(rect);
        PhobosListBar<MailOrder> bar = OrdersBar;
        // Why an order waits is found at each look, with nothing to say it changed: the list is put in order again as often as the window reads.
        bar.Refresh(MailOrders.Orders, readTick ^ (MailOrders.Orders.Count << 20));
        IReadOnlyList<MailOrder> orders = bar.Shown;
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioAsk_SectionOrders".Translate().Resolve(), MailOrders.Orders.Count + " / " + MailOrders.Most);
        if (MailOrders.Orders.Count > 2) y += bar.Draw(new Rect(0f, y, rect.width, 0f));
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        var view = new Rect(0f, 0f, rect.width - 16f, orders.Count * OrderHigh);
        long now = Find.TickManager.TicksAbs;
        MailOrder? stop = null;
        Widgets.BeginScrollView(outer, ref ordersScroll, view);
        for (int i = 0; i < orders.Count; i++)
        {
            MailOrder order = orders[i];
            if (order.def is not { } def) continue;
            var row = new Rect(0f, i * OrderHigh, view.width, OrderHigh - 2f);
            Widgets.DrawBoxSolid(row, RowFill);
            GUI.DrawTexture(new Rect(5f, row.y + 2f, 20f, 20f), def.Icon, ScaleMode.ScaleToFit);
            float left = row.width * 0.46f;
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
                Widgets.Label(new Rect(32f, row.y, left - 34f, row.height), "PhobosRadioAsk_OrderLine".Translate(def.LabelCap.Named("KIND"), order.townName.Named("TOWN"), order.days.Named("DAYS")).Resolve().Truncate(left - 36f));
            string state = order.waits ?? (now >= order.nextAt ? "PhobosRadioAsk_OrderSoon".Translate().Resolve() : "PhobosRadioAsk_OrderNext".Translate(((int)(order.nextAt - now)).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve());
            // Radio 0.635.0 (files-and-sizes.md, DF1): what each asking takes of the air.
            state = SatelliteMail.SizesText(def.RequestBits, def.ReplyBits) + ". " + state.CapitalizeFirst();
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, order.waits != null ? PhobosWidgets.Caution : Soft)) Widgets.Label(new Rect(left, row.y, row.width - left - 88f, row.height), state.Truncate(row.width - left - 90f));
            if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, state);
            if (Widgets.ButtonText(new Rect(row.xMax - 84f, row.y + 1f, 80f, row.height - 2f), "PhobosRadioAsk_OrderStop".Translate())) stop = order;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
        if (stop == null) return;
        MailOrders.End(stop);
        ReadAll();
    }
}
