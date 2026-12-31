using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Guide;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.UI;

/// <summary>
/// The Market (Radio 0.630.0; docs/development/world/stock-market.md; the owner's cards of 1 Jan 2027: a trading hall, in a big window of its own, with a map of markets in the
/// board's place at a click). On the left the board of prices or the map; on the right the town picked: its past as a lit line, what the colony holds, and the buying and selling.
/// Along the top the paper tape tells the week. <b>Presentation only</b>: it draws what an <see cref="IMarketDesk"/> says and hands every click back to it.
/// </summary>
public sealed class Window_PhobosMarket : KitPanel
{
    const float HeadHigh = 46f, TapeHigh = 30f, Gap = 8f, RowHigh = 34f, BarHigh = 32f, FootHigh = 24f, SortHigh = 30f;
    const int NameCells = 15, PriceCells = 5, MoveCells = 5;

    enum Sort { Near, Moves, Price, Yours, Papers }

    /// <summary>The hall's rooms: the board of shares, the betting, and the colony's own shares (Radio 0.631.0).</summary>
    public enum Room { Shares, Betting, Colony }

    static readonly int[] BuyAmounts = { 100, 250, 500, 1000 };
    static readonly int[] SellShares = { 25, 50, 75, 100 };
    static readonly float[] Worst = { 0.02f, 0.05f, 0.10f, 0f };

    readonly IMarketDesk desk;
    readonly MarketFlaps flaps = new();
    readonly KitEase ease = new();
    List<MarketLine> lines = new(), sorted = new();
    IReadOnlyList<MarketTapeItem> tape = Array.Empty<MarketTapeItem>();
    IReadOnlyList<MarketOrderLine> orders = Array.Empty<MarketOrderLine>();
    MarketSheet? sheet;
    int version = -1, page, seller, amount = 1, worst = 1;
    bool stale = true, map, buy = true;
    Sort sort = Sort.Near;
    string? chosen;
    string find = "", told = "";
    float toldAt;
    Vector2 scroll;
    float rightHigh;
    GuidePlaceOfWindow? guide;

    Room room;
    readonly BetRoom? bets;
    readonly ColonyRoom? colony;

    public Window_PhobosMarket(IMarketDesk desk, string? show = null, bool onMap = false, Room room = Room.Shares, string? side = null)
    {
        this.desk = desk;
        bets = desk.Bets is { } betting ? new BetRoom(betting, side) : null;
        colony = desk.Colony is { } own ? new ColonyRoom(own) : null;
        this.room = room == Room.Betting && bets != null || room == Room.Colony && colony != null ? room : desk.Closed != null && bets != null ? Room.Betting : Room.Shares;
        chosen = show;
        map = onMap && desk.HasMap;
        resizeable = true;
    }

    /// <summary>Opens it over the running game, at a town or a faction's papers if one is named.</summary>
    public static void Show(string? key = null) => Open(new Window_PhobosMarket(new LiveMarketDesk(), key));

    /// <summary>Opens it at one of its rooms.</summary>
    public static void ShowRoom(Room room) => Open(new Window_PhobosMarket(new LiveMarketDesk(), room: room));

    /// <summary>The guide's page for it; its own head draws the mark, beside the hall's name.</summary>
    protected override string? GuideName => "market";

    protected override Vector2 WantedSize => new(1560f, 920f);

    public override void PostClose()
    {
        base.PostClose();
        (desk as LiveMarketDesk)?.Free();
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (desk.Version != version || stale) Read();
        MarketHall.Panel(whole.ExpandedBy(6f));
        Head(new Rect(whole.x + 8f, whole.y, whole.width - 16f, HeadHigh));
        float y = whole.y + HeadHigh;
        if (room != Room.Shares)
        {
            // The tape runs through every room; a name on it leads back to its shares.
            if (tape.Count > 0)
            {
                if (MarketHall.Tape(new Rect(whole.x, y, whole.width, TapeHigh), tape) is { } named)
                {
                    room = Room.Shares;
                    Pick(named);
                }
                y += TapeHigh + Gap;
            }
            var hall = new Rect(whole.x + 6f, y, whole.width - 12f, whole.yMax - y - 6f);
            if (room == Room.Colony) colony?.Draw(hall);
            else bets?.Draw(hall);
            if (room == Room.Betting && Event.current.type == EventType.KeyDown && bets?.Key(Event.current.keyCode) == true) Event.current.Use();
            if (bets is { Stale: true } || colony is { Stale: true }) stale = true;
            return;
        }
        if (desk.Closed is { } closed)
        {
            using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter, MarketHall.Ivory)) Widgets.Label(new Rect(whole.x + 60f, y, whole.width - 120f, whole.yMax - y), closed);
            return;
        }
        if (MarketHall.Tape(new Rect(whole.x, y, whole.width, TapeHigh), tape) is { } said) Pick(said);
        y += TapeHigh + Gap;
        float rightWide = Mathf.Clamp(whole.width * 0.40f, 430f, 620f), high = whole.yMax - y - FootHigh;
        var left = new Rect(whole.x + 4f, y, whole.width - rightWide - Gap - 8f, high);
        Keys();
        if (map && desk.Map is { } drawn)
        {
            if (drawn.Draw(left, lines, chosen, MapKey()) is { } town) Pick(town);
        }
        else Board(left);
        Right(new Rect(left.xMax + Gap, y, rightWide - 4f, high));
        Foot(new Rect(whole.x + 8f, whole.yMax - FootHigh + 4f, whole.width - 16f, FootHigh - 4f));
        if (Seen.Wants("radio.market-window", null)) Seen.Note("radio.market-window", null, lines.Count.ToString(), null, new[] { new KeyValuePair<string, double>("lines", lines.Count) });
    }

    // ---- What it shows ----

    void Read()
    {
        (version, stale) = (desk.Version, false);
        lines = desk.Closed == null ? desk.Lines().ToList() : new List<MarketLine>();
        tape = desk.Closed == null ? desk.Tape() : Array.Empty<MarketTapeItem>();
        orders = desk.Orders();
        bets?.Read();
        colony?.Read();
        Order();
        if (chosen == null || lines.All(each => each.Key != chosen)) chosen = (sorted.FirstOrDefault(static each => each.Held > 0) ?? sorted.FirstOrDefault(static each => each.Sold) ?? sorted.FirstOrDefault())?.Key;
        ReadSheet();
    }

    void ReadSheet()
    {
        sheet = chosen == null ? null : desk.Sheet(chosen);
        if (sheet != null && sheet.Sellers.All(each => each.Id != seller)) seller = (sheet.Sellers.FirstOrDefault(static each => each.Refused == null) ?? sheet.Sellers.FirstOrDefault())?.Id ?? 0;
        if (sheet is not { Line.Held: > 0 }) buy = true;
    }

    void Order()
    {
        IEnumerable<MarketLine> shown = lines.Where(each => find.Length == 0 || each.Name.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0 || each.Faction.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0);
        shown = sort switch
        {
            Sort.Moves => shown.Where(static each => !each.Papers && each.Price != null).OrderByDescending(static each => Math.Abs(each.Change)),
            Sort.Price => shown.Where(static each => !each.Papers && each.Price != null).OrderByDescending(static each => each.Price),
            Sort.Yours => shown.Where(static each => each.Held > 0).OrderByDescending(static each => each.Held * (each.Price ?? 0)),
            Sort.Papers => shown.Where(static each => each.Papers).OrderBy(static each => each.Name),
            // Those the colony can buy now come first, then the rest, the nearest first.
            _ => shown.Where(static each => !each.Papers).OrderByDescending(static each => each.Sold).ThenBy(static each => each.Away),
        };
        sorted = shown.ThenByName().ToList();
        page = Mathf.Clamp(page, 0, Math.Max(0, (sorted.Count - 1) / Math.Max(1, rowsShown)));
    }

    void Pick(string key)
    {
        if (chosen == key) return;
        (chosen, told) = (key, "");
        ease.Clear();
        ReadSheet();
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
    }

    void Say(string text)
    {
        (told, toldAt, stale) = (text, MarketHall.Clock, true);
        SoundDefOf.Click.PlayOneShotOnCamera();
    }

    // ---- The parts ----

    void Head(Rect rect)
    {
        string title = "PhobosMarket_Title".Translate().Resolve();
        float wide;
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleLeft, MarketHall.Brass))
        {
            wide = Text.CalcSize(title).x;
            Widgets.Label(rect, title);
        }
        guide ??= ModGuide.PlaceForWindow(GuideName);
        if (guide.Value.Page != null)
        {
            if (GuideMark.Button(new Rect(rect.x + wide + 8f, rect.center.y - GuideMark.Size / 2f, GuideMark.Size, GuideMark.Size))) ModGuide.Open(guide.Value.Page, guide.Value.Section);
            wide += GuideMark.Size + 8f;
        }
        if (bets != null || colony != null)
        {
            wide += 24f;
            const float RoomWide = 124f;
            foreach (Room one in new[] { Room.Shares, Room.Betting, Room.Colony })
            {
                if (one == Room.Betting && bets == null || one == Room.Colony && colony == null) continue;
                if (MarketHall.Button(new Rect(rect.x + wide, rect.y + 5f, RoomWide, BarHigh + 4f), ("PhobosMarket_Room" + one).Translate(), room == one, tip: ("PhobosMarket_Room" + one + "Tip").Translate().Resolve())) room = one;
                wide += RoomWide + 6f;
            }
        }
        const float ViewWide = 96f;
        float right = rect.xMax - KitText.CloseXRoom;
        if (desk.HasMap && room == Room.Shares)
        {
            if (MarketHall.Button(new Rect(right - ViewWide, rect.y + 7f, ViewWide, BarHigh), "PhobosMarket_ViewMap".Translate(), map, tip: "PhobosMarket_ViewMapTip".Translate().Resolve())) map = true;
            if (MarketHall.Button(new Rect(right - ViewWide * 2f - 6f, rect.y + 7f, ViewWide, BarHigh), "PhobosMarket_ViewBoard".Translate(), !map, tip: "PhobosMarket_ViewBoardTip".Translate().Resolve())) map = false;
            right -= ViewWide * 2f + 20f;
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight, MarketHall.Ivory)) Widgets.Label(new Rect(rect.x + wide + 20f, rect.y, right - rect.x - wide - 20f, rect.height), "PhobosMarket_HeadLine".Translate(desk.Date.Named("DATE"), desk.Turns.Named("TURNS")));
    }

    int rowsShown = 1;

    void Board(Rect rect)
    {
        var bar = new Rect(rect.x, rect.y, rect.width, SortHigh);
        const float FindWide = 170f;
        float each = Mathf.Min(120f, (bar.width - FindWide - 12f) / 5f - 4f);
        for (int i = 0; i < 5; i++)
        {
            var one = (Sort)i;
            if (!MarketHall.Button(new Rect(bar.x + i * (each + 4f), bar.y, each, bar.height), ("PhobosMarket_Sort" + one).Translate(), sort == one, tip: ("PhobosMarket_Sort" + one + "Tip").Translate().Resolve())) continue;
            (sort, page) = (one, 0);
            Order();
        }
        var box = new Rect(bar.xMax - FindWide, bar.y + 1f, FindWide, bar.height - 2f);
        GUI.SetNextControlName("PhobosMarketFind");
        string typed = Widgets.TextField(box, find);
        if (find.Length == 0 && GUI.GetNameOfFocusedControl() != "PhobosMarketFind")
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.35f))) Widgets.Label(new Rect(box.x + 6f, box.y, box.width, box.height), "PhobosMarket_Find".Translate());
        if (typed != find)
        {
            (find, page) = (typed, 0);
            Order();
        }
        var board = new Rect(rect.x, bar.yMax + 6f, rect.width, rect.height - SortHigh - 6f);
        Widgets.DrawBoxSolid(board, new Color(0.025f, 0.025f, 0.03f));
        MarketHall.Frame(board);
        var inner = board.ContractedBy(8f, 6f);
        int names = Mathf.Clamp(Mathf.FloorToInt((inner.width - 330f) / MarketFlaps.CellWide), 9, NameCells + 3);
        float nameX = inner.x + 10f, priceX = nameX + names * MarketFlaps.CellWide + 10f, moveX = priceX + PriceCells * MarketFlaps.CellWide + 10f, whyX = moveX + MoveCells * MarketFlaps.CellWide + 12f;
        MarketHall.Caption(new Rect(nameX, inner.y, 200f, 20f), "PhobosMarket_ColumnName".Translate());
        MarketHall.Caption(new Rect(priceX - 20f, inner.y, PriceCells * MarketFlaps.CellWide + 20f, 20f), "PhobosMarket_ColumnPrice".Translate(), TextAnchor.MiddleRight);
        MarketHall.Caption(new Rect(moveX - 10f, inner.y, MoveCells * MarketFlaps.CellWide + 10f, 20f), "PhobosMarket_ColumnMove".Translate(), TextAnchor.MiddleRight);
        MarketHall.Caption(new Rect(whyX, inner.y, inner.xMax - whyX, 20f), "PhobosMarket_ColumnWhy".Translate());
        float y = inner.y + 22f;
        rowsShown = Math.Max(1, Mathf.FloorToInt((inner.yMax - BarHigh - 6f - y) / RowHigh));
        int pages = Math.Max(1, (sorted.Count + rowsShown - 1) / rowsShown);
        page = Mathf.Clamp(page, 0, pages - 1);
        if (sorted.Count == 0)
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, KitColours.Quiet))
                Widgets.Label(new Rect(inner.x + 30f, y, inner.width - 60f, 120f), (find.Length > 0 ? "PhobosMarket_NoneFound" : sort == Sort.Yours ? "PhobosMarket_NoneYours" : "PhobosMarket_NonePriced").Translate());
        for (int slot = 0; slot < rowsShown; slot++, y += RowHigh)
        {
            int at = page * rowsShown + slot;
            MarketLine? line = at < sorted.Count ? sorted[at] : null;
            var row = new Rect(inner.x, y, inner.width, RowHigh);
            if (line != null)
            {
                if (line.Key == chosen) Widgets.DrawBoxSolid(row, new Color(0.80f, 0.64f, 0.33f, 0.20f));
                else if (Mouse.IsOver(row)) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.05f));
                Widgets.DrawBoxSolid(new Rect(row.x, row.y + 4f, 4f, RowHigh - 8f), line.FactionColour);
            }
            float cell = y + (RowHigh - MarketFlaps.CellHigh) / 2f;
            Color ink = line == null || line.Price == null ? KitColours.Dim : line.Old ? new Color(0.72f, 0.69f, 0.60f) : MarketHall.Ivory;
            flaps.Field(nameX, cell, slot, 0, names, line?.Name ?? "", ink);
            flaps.Field(priceX, cell, slot, 30, PriceCells, line == null ? "" : MarketWords.Price(line.Price), ink, right: true);
            flaps.Field(moveX, cell, slot, 40, MoveCells, line?.Price == null ? "" : MarketWords.Move(line.Change), line == null ? ink : MarketWords.ColourOf(line.Change), right: true);
            if (line == null) continue;
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, line.Old ? KitColours.Dim : KitColours.Quiet))
            {
                float room = inner.xMax - whyX - 4f;
                Widgets.Label(new Rect(whyX, y + 1f, room, 17f), (line.Why.Length == 0 ? line.Faction : line.Why.CapitalizeFirst()).Truncate(room));
                string second = line.Frozen ? "PhobosMarket_RowFrozen".Translate(line.Held.Named("COUNT")).Resolve() : line.Held > 0 ? "PhobosMarket_RowHeld".Translate(line.Held.Named("COUNT")).Resolve()
                    : line.Old ? line.Heard : line.Sold ? "PhobosMarket_RowSold".Translate().Resolve() : "PhobosMarket_RowNotSold".Translate().Resolve();
                GUI.color = line.Frozen ? KitColours.Planned : line.Held > 0 ? MarketHall.Brass : line.Sold ? new Color(0.62f, 0.74f, 0.58f) : KitColours.Quiet;
                Widgets.Label(new Rect(whyX, y + 16f, room, 17f), second.Truncate(room));
                GUI.color = Color.white;
            }
            if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, new TipSignal(() => "PhobosMarket_RowTip".Translate(line.Name.Named("NAME"), line.Faction.Named("FACTION"), line.Heard.Named("HEARD")).Resolve(), line.Key.GetHashCode()));
            if (Widgets.ButtonInvisible(row)) Pick(line.Key);
        }
        var foot = new Rect(inner.x, inner.yMax - BarHigh, inner.width, BarHigh);
        if (MarketHall.Button(new Rect(foot.x, foot.y, 130f, foot.height), "PhobosMarket_PageBack".Translate(), refused: page == 0 ? "PhobosMarket_PageFirst".Translate().Resolve() : null)) page--;
        if (MarketHall.Button(new Rect(foot.xMax - 130f, foot.y, 130f, foot.height), "PhobosMarket_PageOn".Translate(), refused: page >= pages - 1 ? "PhobosMarket_PageLast".Translate().Resolve() : null)) page++;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, MarketHall.Ivory)) Widgets.Label(foot, "PhobosMarket_Page".Translate((page + 1).Named("PAGE"), pages.Named("PAGES")));
        if (Event.current.type == EventType.ScrollWheel && Mouse.IsOver(board))
        {
            page = Mathf.Clamp(page + (Event.current.delta.y > 0f ? 1 : -1), 0, pages - 1);
            Event.current.Use();
        }
    }

    void Right(Rect rect)
    {
        if (sheet is not { } on) return;
        // The town's name, whose it is, and its move.
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleLeft, Color.white)) Widgets.Label(new Rect(rect.x, rect.y, rect.width - 120f, 30f), on.Line.Name.Truncate(rect.width - 120f));
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleRight, MarketWords.ColourOf(on.Line.Change))) Widgets.Label(new Rect(rect.xMax - 120f, rect.y, 120f, 30f), MarketWords.Move(on.Line.Change));
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
            Widgets.Label(new Rect(rect.x, rect.y + 29f, rect.width, 18f), (on.Line.Papers ? "PhobosMarket_SheetPapers" : "PhobosMarket_SheetTown").Translate(on.Line.Faction.Named("FACTION"), on.Line.Heard.Named("HEARD")).Resolve().Truncate(rect.width));
        float graphHigh = Mathf.Clamp(rect.height * 0.34f, 150f, 300f), y = rect.y + 50f;
        MarketGraph.Draw(new Rect(rect.x, y, rect.width, graphHigh), on, MarketHall.StillAt != null ? 1f : ease.To("line", 1f));
        y += graphHigh + 6f;
        y += KitTiles.Grid(new Rect(rect.x, y, rect.width, 0f), on.Tiles, on.Tiles.Count) + 6f;
        // The rest may be taller than the window on a small screen.
        var outer = new Rect(rect.x, y, rect.width, rect.yMax - y);
        var view = new Rect(0f, 0f, rightHigh > outer.height ? outer.width - 16f : outer.width, Mathf.Max(rightHigh, outer.height));
        Widgets.BeginScrollView(outer, ref scroll, view, rightHigh > outer.height);
        try
        {
            rightHigh = Lower(view.width, on);
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    float Lower(float wide, MarketSheet on)
    {
        float y = 0f;
        if (on.HeardFirst.Count > 0)
        {
            MarketHall.Caption(new Rect(0f, y, wide, 18f), "PhobosMarket_HeardFirst".Translate());
            y += 18f;
            foreach (string each in on.HeardFirst) y += Words("\u2022 " + each, 6f, y, wide - 6f, MarketHall.Ivory);
            y += 4f;
        }
        if (on.Note is { } note) y += Words(note, 0f, y, wide, on.Line.Frozen ? KitColours.Planned : KitColours.Quiet) + 4f;
        if (on.Leave is { } leave)
        {
            if (MarketHall.Button(new Rect(0f, y, wide, 40f), leave.Button, refused: leave.Refused)) Say(desk.Leave(on.Line.Key));
            y += 44f;
            if (leave.Refused is { } why) y += Words(why, 0f, y, wide, KitColours.Caution) + 4f;
        }
        y = Trade(y, wide, on);
        if (told.Length > 0) y += Words(told, 0f, y, wide, MarketHall.Clock - toldAt < 6f ? MarketWords.Steady : KitColours.Quiet) + 4f;
        if (orders.Count > 0)
        {
            MarketHall.Caption(new Rect(0f, y, wide, 18f), "PhobosMarket_Orders".Translate());
            y += 20f;
            foreach (MarketOrderLine order in orders)
            {
                using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, MarketHall.Ivory)) Widgets.Label(new Rect(4f, y, wide - 104f, 28f), order.Text.Truncate(wide - 104f));
                if (MarketHall.Button(new Rect(wide - 96f, y, 96f, 28f), "PhobosMarket_Cancel".Translate(), tip: "PhobosMarket_CancelTip".Translate().Resolve()))
                {
                    desk.Cancel(order.Id);
                    Say("PhobosMarket_Cancelled".Translate().Resolve());
                }
                y += 31f;
            }
        }
        return y;
    }

    float Trade(float y, float wide, MarketSheet on)
    {
        const float LabelWide = 96f, High = 32f;
        float half = (wide - 6f) / 2f;
        if (MarketHall.Button(new Rect(0f, y, half, High), "PhobosMarket_TabBuy".Translate(), buy)) (buy, amount) = (true, 1);
        if (MarketHall.Button(new Rect(half + 6f, y, half, High), "PhobosMarket_TabSell".Translate(), !buy, on.Line.Held > 0 ? null : "PhobosMarket_RefusedNone".Translate(on.Line.Name.Named("NAME")).Resolve())) (buy, amount) = (false, 3);
        y += High + 6f;
        void Label(string text)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, MarketHall.Ivory)) Widgets.Label(new Rect(0f, y, LabelWide, High), text);
        }
        int Choice(string[] labels, int lit)
        {
            float each = (wide - LabelWide - 4f * (labels.Length - 1)) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
                if (MarketHall.Button(new Rect(LabelWide + i * (each + 4f), y, each, High), labels[i], lit == i)) lit = i;
            y += High + 4f;
            return lit;
        }
        Label((buy ? "PhobosMarket_LabelSilver" : "PhobosMarket_LabelShares").Translate());
        amount = Choice(buy ? BuyAmounts.Select(static each => each.ToString()).ToArray() : SellShares.Select(static each => each == 100 ? "PhobosMarket_All".Translate().Resolve() : each + "%").ToArray(), amount);
        Label("PhobosMarket_LabelWorst".Translate());
        worst = Choice(Worst.Select(static each => each <= 0f ? "PhobosMarket_WorstAny".Translate().Resolve() : "PhobosMarket_WorstWithin".Translate((each * 100f).ToString("0").Named("PART")).Resolve()).ToArray(), worst);
        if (on.Sellers.Count > 0)
        {
            Label("PhobosMarket_LabelAccount".Translate());
            MarketSeller now = on.Sellers.FirstOrDefault(each => each.Id == seller) ?? on.Sellers[0];
            string shown = "PhobosMarket_Account".Translate(now.Name.Named("TOWN"), now.Free.Named("FREE")).Resolve();
            if (MarketHall.Button(new Rect(LabelWide, y, wide - LabelWide, High), shown, tip: "PhobosMarket_AccountTip".Translate().Resolve()) && on.Sellers.Count > 1)
                Find.WindowStack.Add(new FloatMenu(on.Sellers.Select(each => new FloatMenuOption(
                    each.Refused == null ? "PhobosMarket_Account".Translate(each.Name.Named("TOWN"), each.Free.Named("FREE")).Resolve() : each.Name + ": " + each.Refused, each.Refused == null ? () => seller = each.Id : null)).ToList()));
            y += High + 4f;
        }
        int asked = buy ? BuyAmounts[amount] : Math.Max(1, Mathf.CeilToInt(on.Line.Held * SellShares[amount] / 100f));
        OrderSum sum = desk.Sum(on.Line.Key, seller, buy, asked);
        // The last step says all of it in one sentence, on the button's own line.
        string sentence = (buy ? "PhobosMarket_SentenceBuy" : "PhobosMarket_SentenceSell").Translate(sum.Count.Named("COUNT"), on.Line.Name.Named("NAME"), sum.Silver.Named("SILVER"), sum.Fee.Named("FEE")).Resolve();
        if (MarketHall.Button(new Rect(0f, y + 2f, wide, 46f), sentence, refused: sum.Refused, strong: true)) Say(desk.Place(on.Line.Key, seller, buy, asked, Worst[worst]));
        y += 52f;
        if (sum.Refused is { } why) y += Words(why, 0f, y, wide, KitColours.Caution) + 4f;
        return y;
    }

    static float Words(string text, float x, float y, float wide, Color colour) => MarketHall.Words(text, x, y, wide, colour);

    static List<KitKeyEntry> MapKey() => new()
    {
        new(MarketWords.Up, "PhobosMarket_KeyUp".Translate().Resolve(), KitKeyShape.Mark), new(MarketWords.Down, "PhobosMarket_KeyDown".Translate().Resolve(), KitKeyShape.Mark),
        new(MarketWords.Steady, "PhobosMarket_KeySteady".Translate().Resolve(), KitKeyShape.Mark), new(MarketHall.Brass, "PhobosMarket_KeyHeld".Translate().Resolve(), KitKeyShape.Line),
    };

    static void Foot(Rect rect)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet)) Widgets.Label(rect, "PhobosMarket_FootMarks".Translate().Resolve().Truncate(rect.width * 0.62f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, KitColours.Quiet)) Widgets.Label(rect, "PhobosMarket_FootKeys".Translate());
    }

    /// <summary>The arrows go up and down the board, Page Up and Page Down turn its page, and M changes between board and map; not while a word is typed.</summary>
    void Keys()
    {
        Event now = Event.current;
        if (now.type != EventType.KeyDown || GUI.GetNameOfFocusedControl() == "PhobosMarketFind") return;
        int at = sorted.FindIndex(each => each.Key == chosen);
        switch (now.keyCode)
        {
            case KeyCode.DownArrow when at + 1 < sorted.Count:
                Pick(sorted[at + 1].Key);
                page = (at + 1) / rowsShown;
                break;
            case KeyCode.UpArrow when at > 0:
                Pick(sorted[at - 1].Key);
                page = (at - 1) / rowsShown;
                break;
            case KeyCode.PageDown:
                page++;
                break;
            case KeyCode.PageUp:
                page = Math.Max(0, page - 1);
                break;
            case KeyCode.M when desk.HasMap:
                map = !map;
                break;
            default:
                return;
        }
        now.Use();
    }
}

static class MarketSorts
{
    /// <summary>Lines that tie stay in the order of their names, so a page never shuffles.</summary>
    public static IEnumerable<MarketLine> ThenByName(this IEnumerable<MarketLine> lines) => lines is IOrderedEnumerable<MarketLine> ordered ? ordered.ThenBy(static each => each.Name, StringComparer.CurrentCulture) : lines;
}

/// <summary>The Ledger's Market page: how the colony's shares stand, in a few lines, and the way into the window (the owner's card: "Its own big window").</summary>
[StaticConstructorOnStartup]
static class MarketPage
{
    static MarketPage() => LedgerPages.Register(new LedgerPage("market", static () => "PhobosMarket_PageLabel".Translate().Resolve(), static () => "PhobosMarket_PageTip".Translate().Resolve(), Draw,
        static () => Verse.Current.Game != null && (Market.On || Betting.On)));

    static void Draw(Rect area)
    {
        int count = Market.Holdings.Count, worth = Market.Holdings.Sum(static each => each.freeze == ShareFreeze.None && Market.Row(each.key) is { } row ? ShareRule.FromSelling(each.count, row.Price, Market.F) : 0),
            paid = Market.Holdings.Sum(static each => each.paid), payouts = Market.Holdings.Sum(static each => each.payouts), frozen = Market.Holdings.Count(static each => each.freeze != ShareFreeze.None);
        float y = area.y + KitTiles.Grid(new Rect(area.x, area.y, area.width, 0f), new List<KitTile>
        {
            new("PhobosMarket_PageHeld".Translate(), count.ToString(), count > 0 ? Color.white : KitColours.Quiet),
            new("PhobosMarket_PageWorth".Translate(), worth.ToString(), KitColours.Good, "PhobosMarket_PageWorthTip".Translate(paid.Named("PAID")).Resolve()),
            new("PhobosMarket_PagePayouts".Translate(), payouts.ToString(), Color.white, "PhobosMarket_PagePayoutsTip".Translate().Resolve()),
            new("PhobosMarket_PageFrozen".Translate(), frozen.ToString(), frozen > 0 ? KitColours.Planned : KitColours.Quiet, "PhobosMarket_PageFrozenTip".Translate().Resolve()),
        }, 4) + 12f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Quiet))
        {
            string text = (count == 0 ? "PhobosMarket_PageNone" : "PhobosMarket_PageSome").Translate(Market.TicksToTurn.ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();
            float high = Text.CalcHeight(text, area.width);
            Widgets.Label(new Rect(area.x, y, area.width, high), text);
            y += high + 12f;
        }
        if (Widgets.ButtonText(new Rect(area.x, y, 280f, 44f), "PhobosMarket_Open".Translate())) Window_PhobosMarket.Show();
        if (Betting.On && Widgets.ButtonText(new Rect(area.x + 290f, y, 280f, 44f), "PhobosMarket_OpenBetting".Translate())) Window_PhobosMarket.ShowRoom(Window_PhobosMarket.Room.Betting);
    }
}
