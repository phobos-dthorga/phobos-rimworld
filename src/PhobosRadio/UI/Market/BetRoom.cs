using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.UI;

/// <summary>
/// The betting room of the trading hall (Radio 0.631.0; the owner's card of 1 Jan 2027, "Race-day tote board"): one huge flap board of this quadrum's questions, its odds turning over
/// as the silver comes in, a bar for each showing where that silver is, and the clock to closing. Beside it the bet, the colony's paper slips, and who of its people may bet.
/// </summary>
sealed class BetRoom
{
    enum Side { Bet, Slips, People }

    static readonly int[] Amounts = { 10, 25, 50, 100, 200 };
    static readonly Color YesInk = new(0.48f, 0.78f, 0.95f), NoInk = new(0.97f, 0.66f, 0.38f), Dark = new(0.025f, 0.025f, 0.03f);

    readonly IBetDesk desk;
    readonly MarketFlaps flaps = new();
    IReadOnlyList<BetLine> lines = Array.Empty<BetLine>();
    IReadOnlyList<BetSlip> slips = Array.Empty<BetSlip>();
    IReadOnlyList<BetPerson> people = Array.Empty<BetPerson>();
    List<string> exchanges = new();
    string exchange = "", told = "";
    int chosen = -1, amount = 1;
    bool yes = true;
    string? closed;
    float toldAt, sideHigh;
    Side side = Side.Bet;
    Vector2 scroll;

    /// <summary>Set when a click changed something: the window reads its lists again.</summary>
    public bool Stale { get; private set; } = true;

    public BetRoom(IBetDesk desk, string? show = null)
    {
        this.desk = desk;
        if (show != null && Enum.TryParse(show, out Side open)) side = open;
    }

    public void Read()
    {
        Stale = false;
        closed = desk.Closed;
        lines = closed == null ? desk.Lines() : Array.Empty<BetLine>();
        slips = desk.Slips();
        people = desk.People();
        exchanges = lines.Select(static each => each.Exchange).Distinct().ToList();
        if (!exchanges.Contains(exchange)) exchange = exchanges.FirstOrDefault() ?? "";
        if (Shown.All(each => each.Id != chosen)) chosen = Shown.FirstOrDefault()?.Id ?? -1;
    }

    IEnumerable<BetLine> Shown => lines.Where(each => each.Exchange == exchange);

    public void Draw(Rect rect)
    {
        if (Stale) Read();
        float rightWide = Mathf.Clamp(rect.width * 0.34f, 400f, 540f);
        var left = new Rect(rect.x, rect.y, rect.width - rightWide - 10f, rect.height);
        if (closed != null)
        {
            Widgets.DrawBoxSolid(left, Dark);
            MarketHall.Frame(left);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, MarketHall.Ivory)) Widgets.Label(left.ContractedBy(60f), closed);
        }
        else Board(left);
        Right(new Rect(left.xMax + 10f, rect.y, rightWide, rect.height));
        if (Seen.Wants("radio.bet-room", null)) Seen.Note("radio.bet-room", null, lines.Count.ToString(), null, new[] { new KeyValuePair<string, double>("questions", lines.Count) });
    }

    /// <summary>Up and down go through the questions.</summary>
    public bool Key(KeyCode key)
    {
        if (key is not (KeyCode.DownArrow or KeyCode.UpArrow)) return false;
        List<BetLine> shown = Shown.ToList();
        int at = shown.FindIndex(each => each.Id == chosen) + (key == KeyCode.DownArrow ? 1 : -1);
        if (at >= 0 && at < shown.Count) Pick(shown[at].Id);
        return true;
    }

    void Pick(int id)
    {
        (chosen, told) = (id, "");
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
    }

    // ---- The board ----

    void Board(Rect rect)
    {
        const float BarHigh = 44f;
        (string words, string time) = desk.Clock;
        const int ClockCells = 8;
        float clockWide = ClockCells * MarketFlaps.CellWide, x = rect.x, each = Mathf.Min(170f, (rect.width - clockWide - 190f) / Math.Max(1, exchanges.Count) - 6f);
        foreach (string name in exchanges)
        {
            if (MarketHall.Button(new Rect(x, rect.y + 4f, each, 32f), name, name == exchange, tip: "PhobosBet_ExchangeTip".Translate(name.Named("TOWN")).Resolve()))
            {
                exchange = name;
                chosen = Shown.FirstOrDefault()?.Id ?? -1;
            }
            x += each + 6f;
        }
        MarketHall.Caption(new Rect(rect.xMax - clockWide - 180f, rect.y, 172f, BarHigh - 4f), words, TextAnchor.MiddleRight);
        flaps.Field(rect.xMax - clockWide, rect.y + 7f, 90, 0, ClockCells, time, MarketWords.Steady, right: true);
        var board = new Rect(rect.x, rect.y + BarHigh, rect.width, rect.height - BarHigh);
        Widgets.DrawBoxSolid(board, Dark);
        MarketHall.Frame(board);
        var inner = board.ContractedBy(12f, 8f);
        List<BetLine> shown = Shown.ToList();
        float high = Mathf.Min(122f, inner.height / Math.Max(1, shown.Count)), y = inner.y;
        for (int i = 0; i < shown.Count; i++, y += high) Row(new Rect(inner.x, y, inner.width, high - 6f), shown[i], i);
    }

    void Row(Rect row, BetLine line, int slot)
    {
        if (line.Id == chosen) Widgets.DrawBoxSolid(row, new Color(0.80f, 0.64f, 0.33f, 0.18f));
        else if (Mouse.IsOver(row)) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.05f));
        Widgets.DrawBoxSolid(new Rect(row.x, row.yMax + 2f, row.width, 1f), new Color(1f, 1f, 1f, 0.07f));
        // The odds stand on flaps nearly twice the size where the rows leave room for them.
        const int Cells = 3;
        bool tall = row.height >= 84f;
        float scale = tall ? 1.8f : 1f, field = Cells * MarketFlaps.CellWide * scale, flapHigh = MarketFlaps.CellHigh * scale, end = field + 52f;
        float poolWide = Mathf.Clamp(row.width * 0.5f, 320f, 540f), poolX = row.xMax - poolWide - 10f, words = poolX - row.x - 26f, top = row.y + (tall ? 14f : 4f);
        using (new TextBlock(tall ? GameFont.Medium : GameFont.Small, TextAnchor.UpperLeft, line.Open ? MarketHall.Ivory : KitColours.Quiet))
        {
            // A long name falls back to the smaller letters rather than losing its end.
            if (tall && Text.CalcHeight(line.Ask, words) > row.height - 28f) Text.Font = GameFont.Small;
            Widgets.Label(new Rect(row.x + 12f, row.y + 6f, words, row.height - 26f), line.Ask);
        }
        int yours = line.YoursYes + line.YoursNo;
        using (new TextBlock(tall ? GameFont.Small : GameFont.Tiny, TextAnchor.LowerLeft, yours > 0 ? MarketHall.Brass : KitColours.Quiet))
            Widgets.Label(new Rect(row.x + 12f, row.yMax - 26f, words, 23f), (yours > 0 ? "PhobosBet_RowYours".Translate(line.YoursYes.Named("YES"), line.YoursNo.Named("NO")).Resolve() : line.Past.CapitalizeFirst()).Truncate(words));
        // Yes on the left and no on the right, each with what one silver brings back; between them the pool.
        using (new TextBlock(tall ? GameFont.Medium : GameFont.Small, TextAnchor.MiddleLeft, YesInk)) Widgets.Label(new Rect(poolX, top, 48f, flapHigh), "PhobosBet_Yes".Translate());
        flaps.Field(poolX + 48f, top, slot, 0, Cells, Odd(line.OddsYes), YesInk, right: true, scale: scale);
        flaps.Field(row.xMax - 10f - 44f - field, top, slot, 20, Cells, Odd(line.OddsNo), NoInk, right: true, scale: scale);
        using (new TextBlock(tall ? GameFont.Medium : GameFont.Small, TextAnchor.MiddleRight, NoInk)) Widgets.Label(new Rect(row.xMax - 10f - 44f, top, 44f, flapHigh), "PhobosBet_No".Translate());
        double all = line.Yes + line.No;
        var bar = new Rect(poolX + end, top + 3f * scale, poolWide - 2f * end + 4f, flapHigh * 0.42f);
        float part = all <= 0 ? 0.5f : (float)(line.Yes / all);
        Widgets.DrawBoxSolid(bar, new Color(1f, 1f, 1f, 0.06f));
        if (all > 0)
        {
            Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * part - 1f, bar.height), new Color(YesInk.r, YesInk.g, YesInk.b, line.Open ? 0.72f : 0.4f));
            Widgets.DrawBoxSolid(new Rect(bar.x + bar.width * part + 1f, bar.y, bar.width * (1f - part) - 1f, bar.height), new Color(NoInk.r, NoInk.g, NoInk.b, line.Open ? 0.72f : 0.4f));
        }
        var sums = new Rect(bar.x, bar.yMax + 3f, bar.width, 20f);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, YesInk)) Widgets.Label(sums, "PhobosBet_Silver".Translate(((int)line.Yes).Named("SILVER")));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, NoInk)) Widgets.Label(sums, "PhobosBet_Silver".Translate(((int)line.No).Named("SILVER")));
        if (!line.Open && tall) using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, KitColours.Quiet)) Widgets.Label(new Rect(bar.x, sums.yMax, bar.width, 18f), "PhobosBet_RowClosed".Translate());
        if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, new TipSignal(() => line.By + "\n\n" + line.Past.CapitalizeFirst(), 81700 + line.Id));
        if (!Widgets.ButtonInvisible(row)) return;
        Pick(line.Id);
        side = Side.Bet;
    }

    static string Odd(double odds) => odds >= 99.5 ? "99" : odds.ToString(odds >= 9.95 ? "0" : "0.0");

    // ---- Beside it ----

    void Right(Rect rect)
    {
        const float High = 34f;
        float each = (rect.width - 8f) / 3f;
        for (int i = 0; i < 3; i++)
        {
            var one = (Side)i;
            if (MarketHall.Button(new Rect(rect.x + i * (each + 4f), rect.y + 3f, each, High), ("PhobosBet_Side" + one).Translate(), side == one)) (side, scroll) = (one, Vector2.zero);
        }
        var outer = new Rect(rect.x, rect.y + High + 12f, rect.width, rect.height - High - 12f);
        bool bars = sideHigh > outer.height;
        var view = new Rect(0f, 0f, bars ? outer.width - 16f : outer.width, Mathf.Max(sideHigh, outer.height));
        Widgets.BeginScrollView(outer, ref scroll, view, bars);
        try
        {
            sideHigh = side switch { Side.Slips => Slips(view.width), Side.People => People(view.width), _ => Bet(view.width) };
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    float Bet(float wide)
    {
        float y = 0f;
        if (lines.FirstOrDefault(each => each.Id == chosen) is not { } line) return y + MarketHall.Words("PhobosBet_PickOne".Translate().Resolve(), 0f, y, wide, KitColours.Quiet);
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft, Color.white))
        {
            float high = Text.CalcHeight(line.Ask, wide);
            Widgets.Label(new Rect(0f, y, wide, high), line.Ask);
            y += high + 6f;
        }
        y += MarketHall.Words(line.By, 0f, y, wide, MarketHall.Ivory) + 4f;
        y += MarketHall.Words("PhobosBet_PastLine".Translate(line.Past.Named("PAST")).Resolve(), 0f, y, wide, KitColours.Quiet) + 10f;
        float half = (wide - 6f) / 2f;
        string Label(bool on) => (on ? "PhobosBet_BackYes" : "PhobosBet_BackNo").Translate((on ? line.OddsYes : line.OddsNo).ToString("0.0").Named("ODDS")).Resolve();
        if (MarketHall.Button(new Rect(0f, y, half, 44f), Label(true), yes)) yes = true;
        if (MarketHall.Button(new Rect(half + 6f, y, half, 44f), Label(false), !yes)) yes = false;
        y += 50f;
        float each = (wide - 4f * (Amounts.Length - 1)) / Amounts.Length;
        for (int i = 0; i < Amounts.Length; i++)
            if (MarketHall.Button(new Rect(i * (each + 4f), y, each, 34f), Amounts[i].ToString(), amount == i)) amount = i;
        y += 40f;
        int silver = Amounts[amount];
        string? refused = desk.Refusal(line.Id, silver);
        string sentence = "PhobosBet_Sentence".Translate(silver.Named("SILVER"), (yes ? "PhobosBet_Yes" : "PhobosBet_No").Translate().Named("SIDE"), desk.Back(line.Id, yes, silver).Named("BACK")).Resolve();
        if (MarketHall.Button(new Rect(0f, y, wide, 48f), sentence, refused: refused, strong: true))
        {
            (told, toldAt, Stale) = (desk.Stake(line.Id, yes, silver), MarketHall.Clock, true);
            SoundDefOf.Click.PlayOneShotOnCamera();
        }
        y += 54f;
        if (refused != null) y += MarketHall.Words(refused, 0f, y, wide, KitColours.Caution) + 4f;
        if (told.Length > 0) y += MarketHall.Words(told, 0f, y, wide, MarketHall.Clock - toldAt < 6f ? MarketWords.Steady : KitColours.Quiet) + 4f;
        return y + MarketHall.Words("PhobosBet_How".Translate().Resolve(), 0f, y + 6f, wide, KitColours.Quiet) + 6f;
    }

    float Slips(float wide)
    {
        if (slips.Count == 0) return MarketHall.Words("PhobosBet_NoSlips".Translate().Resolve(), 0f, 0f, wide, KitColours.Quiet);
        float y = 0f;
        foreach (BetSlip slip in slips)
        {
            const float High = 74f;
            MarketHall.Slip(new Rect(6f, y + 4f, wide - 12f, High - 8f), slip.Ask,
                (slip.Who.Length == 0 ? "PhobosBet_SlipYours" : "PhobosBet_SlipOf").Translate(slip.Silver.Named("SILVER"), slip.Side.Named("SIDE"), slip.Who.Named("NAME")).Resolve(),
                slip.Result switch { 1 => "PhobosBet_StampWon".Translate(slip.Back.Named("BACK")).Resolve(), 0 => "PhobosBet_StampLost".Translate().Resolve(), 2 => "PhobosBet_StampVoid".Translate().Resolve(), _ => "" }, slip.Result);
            y += High;
        }
        return y;
    }

    float People(float wide)
    {
        float y = MarketHall.Words("PhobosBet_AllowanceWords".Translate().Resolve(), 0f, 0f, wide, MarketHall.Ivory) + 6f;
        IReadOnlyList<int> choices = desk.Allowances;
        float each = (wide - 4f * (choices.Count - 1)) / choices.Count;
        for (int i = 0; i < choices.Count; i++)
            if (MarketHall.Button(new Rect(i * (each + 4f), y, each, 36f), choices[i] == 0 ? "PhobosBet_AllowanceNone".Translate() : choices[i].ToString(), desk.Allowance == choices[i])) (desk.Allowance, Stale) = (choices[i], true);
        y += 46f;
        if (people.Count == 0) return y + MarketHall.Words("PhobosBet_NoPeople".Translate().Resolve(), 0f, y, wide, KitColours.Quiet);
        foreach (BetPerson person in people)
        {
            const float High = 46f, ButtonWide = 104f;
            float words = wide - ButtonWide - 8f;
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, person.Barred ? KitColours.Quiet : Color.white)) Widgets.Label(new Rect(4f, y + 2f, words, 22f), person.Name.Truncate(words));
            string second = person.Stage > 0 ? person.State : person.Won + person.Lost + person.Staked == 0 ? "PhobosBet_PersonNever".Translate().Resolve()
                : "PhobosBet_PersonLine".Translate(person.Staked.Named("STAKED"), person.Won.Named("WON"), person.Lost.Named("LOST")).Resolve();
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, person.Stage > 0 ? KitColours.Caution : KitColours.Quiet)) Widgets.Label(new Rect(4f, y + 22f, words, 18f), second.Truncate(words));
            if (MarketHall.Button(new Rect(wide - ButtonWide, y + 5f, ButtonWide, 32f), (person.Barred ? "PhobosBet_Barred" : "PhobosBet_May").Translate(), !person.Barred,
                tip: (person.Barred ? "PhobosBet_BarredTip" : "PhobosBet_MayTip").Translate(person.Name.Named("NAME")).Resolve()))
            {
                desk.Bar(person.Id, !person.Barred);
                Stale = true;
            }
            y += High;
        }
        return y;
    }
}
