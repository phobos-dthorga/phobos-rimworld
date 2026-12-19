using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A hull's own window (Framework 0.804.0; SB8 in docs/development/strategic-submarine.md, slice sub-s10.2): closed is most of her life, so this is
/// where she is run from without opening her. Each room's plan drawn as a cutaway (her deck bow to the right, its compartments in their own
/// shades, her fixed pieces and hatches), a dot for each person in it, open or closed; each room's state with a button to look inside; and her
/// five budgets as gauges with the census's lines beneath. The plot of contacts, the posts of her watch bill and her plant's own figures join it
/// with their own slices (sub-s7, sub-pe-s2, sub-s12). Presentation only: every order is a call to <see cref="HullRooms"/>.
/// </summary>
public class Window_PhobosHull : KitPanel
{
    const float Gap = 8f;
    const float SideWidth = 300f;
    const float RoomRow = 28f;

    static readonly Color Wall = new(0.16f, 0.17f, 0.19f);
    static readonly Color Piece = new(0.42f, 0.44f, 0.47f);
    static readonly Color Hatch = new(0.85f, 0.66f, 0.2f);
    static readonly Color Floor = new(0.27f, 0.3f, 0.33f);
    static readonly Color Person = new(0.95f, 0.95f, 0.9f);
    /// <summary>Muted shades the compartments take in turn, so a bulkhead's two sides read apart on a dark ground.</summary>
    static readonly Color[] Shades =
    {
        new(0.22f, 0.33f, 0.42f), new(0.25f, 0.38f, 0.3f), new(0.4f, 0.33f, 0.24f), new(0.33f, 0.27f, 0.4f), new(0.22f, 0.38f, 0.4f),
    };

    readonly CompPhobosHullRooms comp;
    Vector2 scroll;

    protected override Vector2 WantedSize => new(1100f, 620f);
    protected override string Title => "PhobosHullWindow_Title".Translate(comp.Vehicle.LabelShortCap.Named("VEHICLE")).Resolve();

    public Window_PhobosHull(CompPhobosHullRooms comp)
    {
        this.comp = comp;
        resizeable = true;
    }

    static Window_PhobosHull? OpenFor(CompPhobosHullRooms comp) =>
        Find.WindowStack.Windows.OfType<Window_PhobosHull>().FirstOrDefault(window => window.comp == comp);

    /// <summary>Her button's press: opens her window, or closes it when it is open.</summary>
    public static void Toggle(CompPhobosHullRooms comp)
    {
        if (OpenFor(comp) is { } open)
        {
            open.Close();
            return;
        }
        Find.WindowStack.Add(new Window_PhobosHull(comp));
        if (Seen.Wants("vehicles.hull-window", comp.Vehicle)) Seen.Note("vehicles.hull-window", comp.Vehicle, comp.Vehicle.def.defName);
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (comp.Vehicle == null || comp.Vehicle.Destroyed || comp.Vehicle.Faction != Faction.OfPlayer)
        {
            Close();
            return;
        }
        var plans = new Rect(body.x, body.y, body.width - SideWidth - Gap, body.height);
        var side = new Rect(plans.xMax + Gap, body.y, SideWidth, body.height);
        DrawPlans(plans);
        DrawSide(side);
    }

    // ---- The cutaways ----

    void DrawPlans(Rect rect)
    {
        List<(string Room, Pawn Pawn, int Column, int Row)> people = HullRooms.People(comp).ToList();
        float y = rect.y;
        foreach (HullRoomSpec spec in comp.Props.rooms)
        {
            if (spec.plan is not { } def || !def.Plan.Valid) continue;
            HullPlan plan = def.Plan;
            // Drawn lying down, bow to the right: a plan row is a column of the picture, a plan column a row of it.
            float cell = Mathf.Min(rect.width / plan.Length, (rect.yMax - y - RoomRow) / plan.Width);
            if (comp.Props.rooms.Count > 1 && spec == comp.Props.rooms[0]) cell = Mathf.Min(cell, (rect.height - RoomRow * 2) * 0.62f / plan.Width);
            if (cell < 2f) break;
            Widgets.Label(new Rect(rect.x, y, rect.width, RoomRow), RoomLine(spec));
            y += RoomRow;
            var area = new Rect(rect.x, y, cell * plan.Length, cell * plan.Width);
            DrawPlan(area, def, plan, cell, people.Where(p => p.Room == spec.key).ToList());
            y = area.yMax + Gap;
        }
    }

    string RoomLine(HullRoomSpec spec)
    {
        string label = HullRooms.PlaceLabel(comp, spec.key).CapitalizeFirst();
        string state = comp.Open(spec.key) != null ? "PhobosHullWindow_RoomOpen".Translate().Resolve()
            : HullRooms.Closed(comp, spec.key) ? "PhobosHullWindow_RoomClosed".Translate().Resolve() : "PhobosHullWindow_RoomNew".Translate().Resolve();
        return label + ": " + state;
    }

    static Rect CellRect(Rect area, HullPlan plan, float cell, int column, int row) =>
        new(area.x + (plan.Length - 1 - row) * cell, area.y + column * cell, cell, cell);

    void DrawPlan(Rect area, PhobosHullPlanDef def, HullPlan plan, float cell, List<(string Room, Pawn Pawn, int Column, int Row)> people)
    {
        var shadeOf = new Dictionary<HullCompartment, Color>();
        for (int i = 0; i < plan.Compartments.Count; i++) shadeOf[plan.Compartments[i]] = Shades[i % Shades.Length];
        for (int row = 0; row < plan.Length; row++)
        {
            for (int column = 0; column < plan.Width; column++)
            {
                char mark = plan.At(column, row);
                Color? colour = mark == HullPlan.Floor ? plan.CompartmentAt(column, row) is { } c ? shadeOf[c] : Floor
                    : def.HatchFor(mark) != null ? Hatch
                    // Her wall and bulkheads are linked as walls are; every other fixed piece (doors, tubes, stations) is drawn lighter.
                    : def.PieceFor(mark) is { } piece ? (piece.thing?.graphicData?.Linked == true ? Wall : Piece)
                    : null;
                if (colour is { } fill) Widgets.DrawBoxSolid(CellRect(area, plan, cell, column, row), fill);
            }
        }
        // Each compartment says what it is and who is in it, on hover.
        foreach (HullCompartment compartment in plan.Compartments)
        {
            HullSpan span = compartment.Span;
            Rect a = CellRect(area, plan, cell, span.ColumnFrom, span.RowTo), b = CellRect(area, plan, cell, span.ColumnTo, span.RowFrom);
            var box = Rect.MinMaxRect(a.xMin, a.yMin, b.xMax, b.yMax);
            int count = people.Count(p => span.Contains(p.Column, p.Row));
            string label = def.Compartment(compartment.Key)?.label is { Length: > 0 } named ? named : compartment.Key;
            if (Mouse.IsOver(box))
            {
                Widgets.DrawHighlight(box);
                TooltipHandler.TipRegion(box, "PhobosHullWindow_Compartment".Translate(label.CapitalizeFirst().Named("PLACE"), count.Named("COUNT"),
                    string.Join(", ", people.Where(p => span.Contains(p.Column, p.Row)).Select(p => p.Pawn.LabelShort)).Named("WHO")).Resolve());
            }
        }
        float dot = Mathf.Max(3f, cell * 0.7f);
        foreach ((string _, Pawn pawn, int column, int row) in people)
        {
            Rect at = CellRect(area, plan, cell, column, row);
            var spot = new Rect(at.center.x - dot / 2f, at.center.y - dot / 2f, dot, dot);
            GUI.color = Person;
            GUI.DrawTexture(spot, BaseContent.WhiteTex);
            GUI.color = Color.white;
            TooltipHandler.TipRegion(spot, pawn.LabelShortCap);
        }
    }

    // ---- Her rooms and budgets ----

    void DrawSide(Rect rect)
    {
        float y = rect.y;
        foreach (HullRoomSpec spec in comp.Props.rooms)
        {
            var row = new Rect(rect.x, y, rect.width, RoomRow);
            string label = "PhobosHullRooms_Look".Translate(HullRooms.PlaceLabel(comp, spec.key).Named("PLACE")).Resolve();
            string? why = HullRooms.OpenRefusal(comp, spec.key);
            if (why != null)
            {
                GUI.color = PhobosWidgets.Off;
                Widgets.Label(row, label);
                GUI.color = Color.white;
                TooltipHandler.TipRegion(row, why);
            }
            else if (Widgets.ButtonText(row, label))
            {
                if (HullRooms.Open(comp, spec.key) is { } map) CameraJumper.TryJump(map.Center, map);
                else Messages.Message("PhobosHullRooms_CouldNotOpen".Translate(HullRooms.PlaceLabel(comp, spec.key).Named("PLACE")), comp.Vehicle,
                    MessageTypeDefOf.RejectInput, historical: false);
            }
            y += RoomRow + 4f;
        }
        PhobosWidgets.Section(ref y, rect.x, rect.width, "PhobosHullWindow_Budgets".Translate());
        if (comp.Budgets is not { } b)
        {
            Widgets.Label(new Rect(rect.x, y, rect.width, 48f), "PhobosHullWindow_NoCensus".Translate());
            return;
        }
        Gauge(ref y, rect, "PhobosHullWindow_GaugeWeight".Translate(), b.WeightShare);
        Gauge(ref y, rect, "PhobosHullWindow_GaugeTrim".Translate(), b.TrimShare);
        Gauge(ref y, rect, "PhobosHullWindow_GaugeList".Translate(), b.ListShare);
        Gauge(ref y, rect, "PhobosHullWindow_GaugePower".Translate(), b.PowerShare);
        Gauge(ref y, rect, "PhobosHullWindow_GaugeCooling".Translate(), b.CoolingShare);
        Gauge(ref y, rect, "PhobosHullWindow_GaugeAir".Translate(), b.AirServesPeople <= 0 ? (b.Breathers > 0 ? double.PositiveInfinity : 0) : b.Breathers / b.AirServesPeople);
        y += Gap;
        var lines = new Rect(rect.x, y, rect.width, rect.yMax - y);
        string text = HullRooms.Inspect(comp);
        var inner = new Rect(0f, 0f, lines.width - 16f, Text.CalcHeight(text, lines.width - 16f));
        Widgets.BeginScrollView(lines, ref scroll, inner);
        Widgets.Label(inner, text);
        Widgets.EndScrollView();
    }

    /// <summary>A budget's share of its limit as a gauge: green under the census's slow mark, amber to the limit, red past it.</summary>
    static void Gauge(ref float y, Rect rect, string label, double share)
    {
        float fill = double.IsInfinity(share) ? 1f : Mathf.Clamp01((float)share);
        Color colour = share > 1 ? PhobosWidgets.Bad : share > HullBudgetRule.SlowShare ? PhobosWidgets.Caution : PhobosWidgets.Good;
        string figure = double.IsInfinity(share) ? "∞" : (share * 100).ToString("0") + "%";
        PhobosWidgets.Gauge(new Rect(rect.x, y, rect.width, 22f), fill, colour, label, figure);
        y += 26f;
    }
}
