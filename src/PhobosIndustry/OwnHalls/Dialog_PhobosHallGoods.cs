using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Industry.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>One good a hall could make, as the choice shows it: words only, so it can be drawn without a game.</summary>
/// <param name="Pace">What the people there now would make of it.</param>
/// <param name="Towns">How many towns near would take now (0.28.0).</param>
public sealed record HallGoodRow(ThingDef? Icon, string Name, string Takes, string Pace, string? Needs, bool Chosen, Action? Pick, string? Towns = null);

/// <summary>
/// The choice of what a hall makes (D'thorga Industry 0.27.0; IN57): everything of its kind that the colony knows how to make, what each takes, and what the people there now would make of it in a day, said before
/// anything is chosen. Cost: worked out once, as it opens.
/// </summary>
public sealed class Dialog_PhobosHallGoods : KitDialog
{
    const float RowHigh = 50f, IconWide = 36f, PaceWide = 190f;

    readonly string title;
    readonly string? more;
    readonly List<HallGoodRow> rows;
    readonly QuickSearchWidget search = new();
    readonly KitScroll scroll = new();

    public Dialog_PhobosHallGoods(WorldObject_PhobosHall hall)
    {
        title = "PhobosHall_ChooseTitle".Translate(hall.Label.Named("HALL")).Resolve();
        IReadOnlyList<RecipeDef> all = hall.HallKind is { } kind ? HallGoods.Of(kind) : Array.Empty<RecipeDef>();
        List<RecipeDef> known = all.Where(HallGoods.Known).ToList();
        List<TradingTown>? near = TownTrade.Refusal == null ? TownTrade.Near(hall.Tile) : null;
        rows = known.Select(recipe => Row(hall, HallGoods.Work(recipe), near)).ToList();
        if (all.Count > known.Count) more = "PhobosHall_ChooseMore".Translate((all.Count - known.Count).Named("COUNT")).Resolve();
    }

    /// <summary>For a picture of it with no game.</summary>
    public Dialog_PhobosHallGoods(string title, List<HallGoodRow> rows, string? more) => (this.title, this.rows, this.more) = (title, rows, more);

    static HallGoodRow Row(WorldObject_PhobosHall hall, HallWork work, List<TradingTown>? near)
    {
        var needs = new List<string>();
        if (work.SkillText is { } skill) needs.Add(skill);
        if (work.WattsEach > 0f) needs.Add("PhobosHall_NeedsPower".Translate().Resolve());
        string name = work.Makes.LabelCap.Resolve() + (work.Count > 1 ? " x" + work.Count : "");
        return new HallGoodRow(work.Makes, name, HallWords.Takes(work), HallWords.PerDay(hall.PerDay(work)), needs.Count == 0 ? null : needs.ToCommaList(), hall.Recipe == work.Recipe, () => hall.Choose(work.Recipe),
            near == null ? null : hall.WouldSell(work, near) is > 0 and int takes ? "PhobosHall_TownsTake".Translate(takes.Named("COUNT")).Resolve() : "PhobosHall_TownsTakeNone".Translate().Resolve());
    }

    protected override Vector2 WantedSize => new(640f, 640f);

    protected override string? Title => title;

    protected override string? GuideName => nameof(Dialog_PhobosHallGoods);

    protected override void DrawBody(Rect body, Rect whole)
    {
        search.OnGUI(new Rect(body.x, body.y, body.width, QuickSearchWidget.WidgetHeight), scroll.ToTop);
        float top = body.y + QuickSearchWidget.WidgetHeight + 4f, foot = more == null ? 0f : 26f;
        Rect view = scroll.Begin(new Rect(body.x, top, body.width, body.yMax - top - foot));
        float y = 0f;
        HallGoodRow? picked = null;
        int index = 0;
        foreach (HallGoodRow row in rows)
        {
            if (!search.filter.Matches(row.Name)) continue;
            var at = new Rect(0f, y, view.width, RowHigh);
            if (scroll.InView(y, RowHigh) && Draw(at, index, row)) picked = row;
            y += RowHigh;
            index++;
        }
        if (index == 0) y = KitText.Quiet(new Rect(0f, y, view.width, 0f), "PhobosHall_ChooseNone".Translate()) + 4f;
        scroll.End(y);
        if (more != null) KitText.Cut(new Rect(body.x, body.yMax - foot + 4f, body.width, foot - 4f), more, GameFont.Tiny, KitColours.Quiet);
        if (picked == null) return;
        Close();
        picked.Pick?.Invoke();
    }

    static bool Draw(Rect row, int index, HallGoodRow good)
    {
        KitRows.Row(row, index, good.Chosen);
        if (good.Icon != null) Widgets.DefIcon(new Rect(row.x + 6f, row.y + (row.height - IconWide) / 2f, IconWide, IconWide), good.Icon);
        float x = row.x + IconWide + 14f, wide = row.width - IconWide - PaceWide - 24f;
        KitText.Cut(new Rect(x, row.y + 3f, wide, 24f), good.Needs == null ? good.Name : good.Name + "  <color=#" + ColorUtility.ToHtmlStringRGB(KitColours.Quiet) + ">" + good.Needs + "</color>");
        KitText.Cut(new Rect(x, row.y + 26f, wide, 20f), good.Takes, GameFont.Tiny, KitColours.Quiet);
        var right = new Rect(row.xMax - PaceWide - 6f, row.y, PaceWide, row.height);
        KitText.Cut(good.Towns == null ? right : new Rect(right.x, row.y + 3f, PaceWide, 24f), good.Pace, anchor: TextAnchor.MiddleRight);
        if (good.Towns != null) KitText.Cut(new Rect(right.x, row.y + 26f, PaceWide, 20f), good.Towns, GameFont.Tiny, KitColours.Quiet, TextAnchor.UpperRight);
        return Widgets.ButtonInvisible(row);
    }
}
