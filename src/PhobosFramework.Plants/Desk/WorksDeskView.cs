using System;
using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What the control desk's window shows, in words: made from a works by <see cref="Window_PhobosWorksDesk"/>, or made up for a drawing.</summary>
public sealed class WorksDeskSheet
{
    /// <summary>A machine of the works. <see cref="Runs"/>: 1 it can be stopped, -1 started, 0 it has no switch.</summary>
    public readonly record struct Unit(string Name, string State, Color Colour, string Setting, int Runs, string? RunTip, bool Opens);

    /// <summary>An order under way: what it does, how far it is, and what comes next or why it waits.</summary>
    public readonly record struct Order(string Words, float Share, string Next, bool Waits);

    /// <summary>Why nothing can be run from here, or null.</summary>
    public string? Refusal;
    /// <summary>Who looked last, and when the next look is due.</summary>
    public string Looked = "", NextLook = "";
    /// <summary>What was seen on its way to trouble; none, and <see cref="Quiet"/> is shown.</summary>
    public readonly List<string> Drifts = new();
    public string Quiet = "";
    public Order? UnderWay;
    /// <summary>The order a stop and a start would follow, a step each, and how long; or why there is nothing to do.</summary>
    public string StopOrder = "", StartOrder = "";
    public bool CanStop, CanStart;
    public readonly List<Unit> Units = new();
}

/// <summary>Draws a <see cref="WorksDeskSheet"/> (Framework 0.1036.0; running-a-works.md, HM340 to HM343). It decides nothing: each press goes to the action given.</summary>
public sealed class WorksDeskView
{
    const float RowHeight = 30f, LineHeight = 24f, ButtonWidth = 150f, SmallButton = 78f, StateWidth = 170f, SettingWidth = 110f;

    readonly Action<bool> runAll;
    readonly Action callOff;
    readonly Action<int> runOne, openOne, goTo;
    Vector2 scroll;

    public WorksDeskView(Action<bool> runAll, Action callOff, Action<int> runOne, Action<int> openOne, Action<int> goTo) =>
        (this.runAll, this.callOff, this.runOne, this.openOne, this.goTo) = (runAll, callOff, runOne, openOne, goTo);

    public void Draw(Rect body, WorksDeskSheet sheet)
    {
        float y = body.y, x = body.x, width = body.width;
        if (sheet.Refusal is { } refusal)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Caution)) Widgets.Label(new Rect(x, y, width, Text.CalcHeight(refusal, width)), refusal);
            using (new TextBlock(GameFont.Small)) y += Text.CalcHeight(refusal, width) + 6f;
        }

        PhobosWidgets.Section(ref y, x, width, "PhobosDesk_SectionWatch".Translate());
        KitText.Cut(new Rect(x, y, width * 0.68f, LineHeight), sheet.Looked, GameFont.Small, KitColours.Quiet);
        KitText.Cut(new Rect(x + width * 0.68f, y, width * 0.32f, LineHeight), sheet.NextLook, GameFont.Small, KitColours.Quiet, TextAnchor.MiddleRight);
        y += LineHeight + 2f;
        if (sheet.Drifts.Count == 0) y += KitText.Empty(new Rect(x, y, width, LineHeight), sheet.Quiet);
        for (int i = 0; i < sheet.Drifts.Count; i++)
        {
            var row = new Rect(x, y, width, LineHeight);
            KitRows.Row(row, i);
            KitRows.Edge(row, KitColours.Caution);
            KitText.Cut(new Rect(row.x + 10f, row.y, row.width - 12f, row.height), sheet.Drifts[i]);
            y += LineHeight;
        }
        y += 10f;

        PhobosWidgets.Section(ref y, x, width, "PhobosDesk_SectionWhole".Translate());
        if (sheet.UnderWay is { } order) y = DrawOrder(new Rect(x, y, width, 0f), order);
        else
        {
            y = DrawWhole(x, y, width, "PhobosDesk_StopAll".Translate(), sheet.StopOrder, sheet.CanStop, sheet.Refusal, starts: false);
            y = DrawWhole(x, y, width, "PhobosDesk_StartAll".Translate(), sheet.StartOrder, sheet.CanStart, sheet.Refusal, starts: true);
        }
        y += 8f;

        PhobosWidgets.Section(ref y, x, width, "PhobosDesk_SectionUnits".Translate());
        var outer = new Rect(x, y, width, body.yMax - y);
        var inner = new Rect(0f, 0f, width - 18f, sheet.Units.Count * RowHeight);
        Widgets.BeginScrollView(outer, ref scroll, inner);
        for (int i = 0; i < sheet.Units.Count; i++)
        {
            if (KitRows.InView(i * RowHeight, RowHeight, scroll, outer.height)) DrawUnit(new Rect(0f, i * RowHeight, inner.width, RowHeight), i, sheet.Units[i], sheet.Refusal);
        }
        Widgets.EndScrollView();
    }

    float DrawOrder(Rect at, WorksDeskSheet.Order order)
    {
        KitText.Cut(new Rect(at.x, at.y, at.width - ButtonWidth - 10f, LineHeight), order.Words, bold: true);
        if (Widgets.ButtonText(new Rect(at.xMax - ButtonWidth, at.y, ButtonWidth, RowHeight), "PhobosDesk_CallOff".Translate())) callOff();
        KitRows.ThinBar(new Rect(at.x, at.y + LineHeight + 4f, at.width - ButtonWidth - 10f, 6f), order.Share, order.Waits ? KitColours.Caution : KitColours.Good);
        float y = at.y + LineHeight + 14f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, order.Waits ? KitColours.Caution : KitColours.Quiet))
        {
            float height = Text.CalcHeight(order.Next, at.width);
            Widgets.Label(new Rect(at.x, y, at.width, height), order.Next);
            return y + height + 4f;
        }
    }

    float DrawWhole(float x, float y, float width, string label, string order, bool can, string? refusal, bool starts)
    {
        var button = new Rect(x, y, ButtonWidth, RowHeight);
        if (!can || refusal != null) KitRows.Unusable(button, label, refusal ?? order);
        else if (Widgets.ButtonText(button, label)) runAll(starts);
        float height = KitText.Quiet(new Rect(x + ButtonWidth + 12f, y + 3f, width - ButtonWidth - 12f, 200f), order);
        return y + Mathf.Max(RowHeight, height + 6f) + 6f;
    }

    void DrawUnit(Rect row, int at, WorksDeskSheet.Unit unit, string? refusal)
    {
        KitRows.Row(row, at);
        float right = row.xMax - 4f;
        if (unit.Opens && Widgets.ButtonText(new Rect(right - SmallButton, row.y + 3f, SmallButton, row.height - 6f), "PhobosDesk_Open".Translate())) openOne(at);
        right -= SmallButton + 6f;
        var button = new Rect(right - SmallButton, row.y + 3f, SmallButton, row.height - 6f);
        if (unit.Runs != 0)
        {
            string label = (unit.Runs > 0 ? "PhobosDesk_Stop" : "PhobosDesk_Start").Translate();
            if (refusal != null) KitRows.Unusable(button, label, refusal);
            else
            {
                if (unit.RunTip != null) TooltipHandler.TipRegion(button, unit.RunTip);
                if (Widgets.ButtonText(button, label)) runOne(at);
            }
        }
        right -= SmallButton + 10f;
        KitText.Cut(new Rect(right - SettingWidth, row.y, SettingWidth, row.height), unit.Setting, GameFont.Small, KitColours.Quiet);
        right -= SettingWidth + 8f;
        KitText.Cut(new Rect(right - StateWidth, row.y, StateWidth, row.height), unit.State, GameFont.Small, unit.Colour);
        var name = new Rect(row.x + 6f, row.y, right - StateWidth - row.x - 14f, row.height);
        KitText.Cut(name, unit.Name);
        TooltipHandler.TipRegion(name, "PhobosDesk_GoTo".Translate());
        if (Widgets.ButtonInvisible(name)) goTo(at);
    }
}
