using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The flow sheet as it is drawn (Framework 0.1026.0; docs/development/machines-and-chemistry/running-a-works.md, HM334 to HM339): what holds the works back across
/// the top, the plants and their lines at the left, and the streams and the key at the right. It reads a <see cref="WorksSheet"/> and nothing else, so a preview can
/// draw one that is made up; a press is passed on to whoever opened it.
/// </summary>
public sealed class WorksSheetView
{
    const float HoldHeight = 40f, Gap = 10f, SideWidth = 318f, FootHeight = 18f, LineWidth = 3f, CarriedWidth = 2f, DashOn = 9f, DashOff = 6f, MarkSpacing = 26f, TagHeight = 17f,
        StreamHeight = 37f, KeyLine = 18f, OpenWidth = 40f;
    static readonly SheetSizes Sizes = new(182, 64, 96, 52, 13);
    static readonly Color Ground = new(0.09f, 0.10f, 0.115f), BoxGround = new(0.16f, 0.175f, 0.19f), BoxEdge = new(1f, 1f, 1f, 0.2f), TagGround = new(0.04f, 0.05f, 0.06f, 0.92f),
        Drift = new(1f, 1f, 1f, 0.75f);

    readonly Action<int> goTo, open;
    readonly KitScroll side = new();
    WorksSheet sheet = new();
    List<SheetLine> lines = new();
    List<(double x, double y)?> words = new();
    string[] tags = Array.Empty<string>();
    bool moles, laidMoles, dragging, looked;
    Vector2 scroll;
    /// <summary>The stream the pointer is on, in the list or on the sheet, or -1; found while drawing and shown at the next frame.</summary>
    int lit = -1, litNext = -1;

    /// <param name="goTo">A unit's box was pressed.</param>
    /// <param name="open">Its Open button was.</param>
    public WorksSheetView(Action<int> goTo, Action<int> open) => (this.goTo, this.open) = (goTo, open);

    /// <summary>Whether the amounts are in moles.</summary>
    public bool Moles { get => moles; set => moles = value; }

    /// <summary>Shows a sheet, in place of the one before.</summary>
    public void Show(WorksSheet now)
    {
        sheet = now;
        // A stream may be gone since the last look.
        if (lit >= now.Streams.Count) lit = -1;
        if (litNext >= now.Streams.Count) litNext = -1;
        Lay();
    }

    void Lay()
    {
        laidMoles = moles;
        lines = WorksSheetRule.Lines(sheet.Units, sheet.Streams, Sizes);
        tags = sheet.Flows.Select((flow, s) => "PhobosWorks_StreamTag".Translate((s + 1).Named("NUMBER"), flow.Label.CapitalizeFirst().Named("GOOD"), Amount(flow).Named("AMOUNT")).Resolve()).ToArray();
        using (new TextBlock(GameFont.Tiny)) words = WorksSheetRule.Words(sheet.Units, lines, Sizes, s => Text.CalcSize(tags[s]).x + 10f, TagHeight);
    }

    /// <summary>An amount in the unit chosen; next to nothing is a plain 0.</summary>
    /// <summary>What passes along a line: goods over a day, a heat main as it is now.</summary>
    string Amount(WorksSheet.Flow flow) => flow.Kilowatts is { } now ? PlantHeatWords.Kilowatts(now) : Amount(flow.Kilograms, flow.Moles);

    string Amount(double kilograms, double mole)
    {
        double value = moles ? mole : kilograms;
        return (moles ? "PhobosWorks_Moles" : "PhobosPlant_Kilograms").Translate((value < 0.05 ? "0" : PlantBooks.Figure(value)).Named("VALUE")).Resolve();
    }

    /// <summary>What the figures cover: the last 24 hours, or the hours counted since the game was loaded.</summary>
    public string Span => sheet.Counted >= 23 ? "PhobosWorks_LastDay".Translate().Resolve()
        : "PhobosWorks_SinceLoad".Translate(PlantBooks.Figure(sheet.Counted).Named("HOURS")).Resolve();

    /// <param name="phase">How far the marks on the lines have drifted, pixels; one that stands still holds them still.</param>
    public void Draw(Rect rect, float phase)
    {
        if (laidMoles != moles) Lay();
        if (sheet.Streams.Count == 0)
        {
            KitText.Empty(rect, "PhobosWorks_Empty".Translate());
            return;
        }
        DrawHoldup(new Rect(rect.x, rect.y, rect.width, HoldHeight));
        float top = rect.y + HoldHeight + Gap, foot = rect.yMax - FootHeight;
        DrawSheet(new Rect(rect.x, top, rect.width - SideWidth - Gap, foot - top - 4f), phase);
        DrawSide(new Rect(rect.xMax - SideWidth, top, SideWidth, rect.yMax - top));
        KitText.Cut(new Rect(rect.x, foot, rect.width - SideWidth - Gap, FootHeight), "PhobosWorks_Foot".Translate(), GameFont.Tiny, KitColours.Quiet);
        if (Event.current.type == EventType.Repaint) (lit, litNext) = (litNext, -1);
    }

    // ---- What holds it back (HM338) ----

    void DrawHoldup(Rect rect)
    {
        bool held = sheet.Holdup.Kind != HoldupKind.None;
        Color colour = held ? KitColours.Caution : KitColours.Good;
        Widgets.DrawBoxSolid(rect, Ground);
        KitRows.Edge(rect, colour);
        float x = rect.x + 12f;
        KitLamps.Mark(new Rect(x, rect.y + rect.height / 2f - 6f, 12f, 12f), held ? KitLampState.Waiting : KitLampState.Good);
        x += 20f;
        string head = "PhobosWorks_HoldingBack".Translate();
        float width;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, colour))
        {
            width = Text.CalcSize(head).x + 14f;
            Widgets.Label(new Rect(x, rect.y, width, rect.height), head);
        }
        KitText.Cut(new Rect(x + width, rect.y, rect.xMax - x - width - 8f, rect.height), Holdup());
    }

    /// <summary>The one sentence.</summary>
    string Holdup()
    {
        Holdup held = sheet.Holdup;
        string Good() => sheet.Flows[held.Stream].Label;
        return (held.Kind switch
        {
            HoldupKind.Alone => "PhobosWorks_HeldAlone".Translate(Stands(held.Root).Named("WHY")),
            HoldupKind.Waits => "PhobosWorks_HeldWaits".Translate(sheet.Faces[held.Waits].Name.Named("UNIT"), Good().Named("GOOD"), Stands(held.Root).Named("WHY")),
            HoldupKind.NoMaker => "PhobosWorks_HeldNoMaker".Translate(sheet.Faces[held.Waits].Name.Named("UNIT"), Good().Named("GOOD")),
            HoldupKind.TooLittle => "PhobosWorks_HeldTooLittle".Translate(sheet.Faces[held.Waits].Name.Named("UNIT"), Good().Named("GOOD")),
            _ => "PhobosWorks_HeldNone".Translate(),
        }).Resolve().CapitalizeFirst();
    }

    /// <summary>"the hydrogen cell has been without power for 6 hours".</summary>
    string Stands(int unit)
    {
        NamedArgument name = sheet.Faces[unit].Name.Named("UNIT"), time = Time(sheet.Units[unit].Hours).Named("TIME");
        return (sheet.Units[unit].Cause switch
        {
            PlantCause.SwitchedOff => "PhobosWorks_WhySwitchedOff".Translate(name, time),
            PlantCause.NoPower => "PhobosWorks_WhyNoPower".Translate(name, time),
            PlantCause.Broken => "PhobosWorks_WhyBroken".Translate(name, time),
            PlantCause.Hands => "PhobosWorks_WhyHands".Translate(name, time),
            PlantCause.Full => "PhobosWorks_WhyFull".Translate(name, time),
            PlantCause.NoFeed => "PhobosWorks_WhyNoFeed".Translate(name, time),
            PlantCause.NoTakers => "PhobosWorks_WhyNoTakers".Translate(name, time),
            PlantCause.Turnaround => "PhobosWorks_WhyTurnaround".Translate(name, time),
            PlantCause.SparesBatteries => "PhobosWorks_WhySparesBatteries".Translate(name, time),
            PlantCause.NoHeat => "PhobosWorks_WhyNoHeat".Translate(name, time),
            PlantCause.NotCalled => "PhobosWorks_WhyNotCalled".Translate(name, time),
            _ => "PhobosWorks_WhyWarming".Translate(name, time),
        }).Resolve();
    }

    static string Time(double hours) => ((int)(hours * GenDate.TicksPerHour)).ToStringTicksToPeriod(allowSeconds: false);

    static string Now(PlantCause cause) => (cause switch
    {
        PlantCause.Working => "PhobosWorks_NowWorking".Translate(),
        PlantCause.SwitchedOff => "PhobosWorks_NowSwitchedOff".Translate(),
        PlantCause.NoPower => "PhobosWorks_NowNoPower".Translate(),
        PlantCause.Broken => "PhobosWorks_NowBroken".Translate(),
        PlantCause.Hands => "PhobosWorks_NowHands".Translate(),
        PlantCause.Full => "PhobosWorks_NowFull".Translate(),
        PlantCause.NoFeed => "PhobosWorks_NowNoFeed".Translate(),
        PlantCause.Warming => "PhobosWorks_NowWarming".Translate(),
        PlantCause.NoTakers => "PhobosWorks_NowNoTakers".Translate(),
        PlantCause.Turnaround => "PhobosWorks_NowTurnaround".Translate(),
        PlantCause.SparesBatteries => "PhobosWorks_NowSparesBatteries".Translate(),
        PlantCause.NoHeat => "PhobosWorks_NowNoHeat".Translate(),
        PlantCause.NotCalled => "PhobosWorks_NowNotCalled".Translate(),
        _ => "PhobosWorks_NowStore".Translate(),
    }).Resolve();

    static KitLampState Lamp(PlantCause cause) => cause switch
    {
        PlantCause.Working => KitLampState.Good,
        PlantCause.Broken => KitLampState.Bad,
        PlantCause.SwitchedOff => KitLampState.NotModelled,
        _ => KitLampState.Waiting,
    };

    /// <summary>A unit's mark: a lamp's shape and colour, or a small tank for a store, in which nothing works.</summary>
    static void Mark(Rect rect, PlantCause cause)
    {
        if (cause != PlantCause.None) KitLamps.Mark(rect, Lamp(cause));
        else Widgets.DrawBoxSolidWithOutline(rect.ContractedBy(1f), Color.clear, KitColours.Quiet, 2);
    }

    static Color Edge(PlantCause cause) => cause == PlantCause.None ? KitColours.Quiet : KitLamps.ColourOf(Lamp(cause));

    // ---- The plants and their lines (HM335 to HM337) ----

    void DrawSheet(Rect canvas, float phase)
    {
        Widgets.DrawBoxSolid(canvas, Ground);
        (double wide, double tall) = WorksSheetRule.Size(sheet.Units, Sizes);
        float roomX = canvas.width - (tall > canvas.height ? GenUI.ScrollBarWidth : 0f), roomY = canvas.height - (wide > canvas.width ? GenUI.ScrollBarWidth : 0f);
        var view = new Rect(0f, 0f, Mathf.Max((float)wide, roomX), Mathf.Max((float)tall, roomY));
        // A sheet smaller than its room stands in the middle of it.
        var shift = new Vector2((view.width - (float)wide) / 2f, (view.height - (float)tall) / 2f);
        if (!looked)
        {
            // It opens at the plant it was asked from.
            looked = true;
            SheetUnit from = sheet.Units[sheet.From];
            scroll = new Vector2(Mathf.Clamp((float)Sizes.Left(from.Column) + (float)Sizes.BoxWidth / 2f - canvas.width / 2f, 0f, view.width - roomX),
                Mathf.Clamp((float)Sizes.Top(from.Row) + (float)Sizes.BoxHeight / 2f - canvas.height / 2f, 0f, view.height - roomY));
        }
        Widgets.BeginScrollView(canvas, ref scroll, view);
        // The stream pointed at is drawn over the others.
        for (int s = 0; s < lines.Count; s++) if (s != lit) DrawLine(s, shift, phase);
        if (lit >= 0) DrawLine(lit, shift, phase);
        for (int i = 0; i < sheet.Units.Count; i++) DrawUnit(i, shift);
        for (int s = 0; s < lines.Count; s++) DrawTag(s, shift);
        Widgets.EndScrollView();
        Drag(canvas);
    }

    /// <summary>An empty part of the sheet is dragged to move over it. The buttons have had the press before this.</summary>
    void Drag(Rect canvas)
    {
        Event now = Event.current;
        if (now.type == EventType.MouseDown && now.button == 0 && Mouse.IsOver(canvas))
        {
            dragging = true;
            now.Use();
        }
        else if (now.type == EventType.MouseUp) dragging = false;
        else if (dragging && now.type == EventType.MouseDrag)
        {
            scroll = new Vector2(Mathf.Max(0f, scroll.x - now.delta.x), Mathf.Max(0f, scroll.y - now.delta.y));
            now.Use();
        }
    }

    void DrawUnit(int i, Vector2 shift)
    {
        SheetUnit unit = sheet.Units[i];
        WorksSheet.Face face = sheet.Faces[i];
        var box = new Rect((float)Sizes.Left(unit.Column) + shift.x, (float)Sizes.Top(unit.Row) + shift.y, (float)Sizes.BoxWidth, (float)Sizes.BoxHeight);
        Widgets.DrawBoxSolid(box, BoxGround);
        Widgets.DrawHighlightIfMouseover(box);
        bool joined = lit >= 0 && sheet.Streams[lit].Joins(i);
        GUI.color = joined || i == sheet.From ? Color.white : BoxEdge;
        Widgets.DrawBox(box);
        GUI.color = Color.white;
        KitRows.Edge(box, Edge(unit.Cause));
        Mark(new Rect(box.x + 9f, box.y + 8f, 11f, 11f), unit.Cause);
        KitText.Cut(new Rect(box.x + 25f, box.y + 3f, box.width - 29f, 22f), face.Name.CapitalizeFirst(), tip: false);
        string now = unit is { Cause: PlantCause.NoFeed, WaitsFor: >= 0 } ? "PhobosWorks_NowWaitsFor".Translate(sheet.Flows[unit.WaitsFor].Label.Named("GOOD")).Resolve() : Now(unit.Cause);
        if (unit.Cause is not (PlantCause.None or PlantCause.Working)) now = "PhobosWorks_NowFor".Translate(now.Named("STATE"), Time(unit.Hours).Named("TIME")).Resolve();
        KitText.Cut(new Rect(box.x + 9f, box.y + 24f, box.width - 13f, 18f), now, GameFont.Tiny, Edge(unit.Cause), tip: false);
        string figure = (face.Gives ? "PhobosWorks_GaveOut" : "PhobosWorks_TookIn").Translate(Amount(face.Kilograms, face.Moles).Named("AMOUNT")).Resolve();
        KitText.Cut(new Rect(box.x + 9f, box.y + 42f, box.width - OpenWidth - 17f, 18f), figure, GameFont.Tiny, KitColours.Quiet, tip: false);
        var button = new Rect(box.xMax - OpenWidth - 5f, box.yMax - 21f, OpenWidth, 16f);
        if (face.Opens && KitRows.Toggle(button, "PhobosWorks_Open".Translate(), false, "PhobosWorks_OpenTip".Translate())) open(i);
        else if (Widgets.ButtonInvisible(box)) goTo(i);
        else if (Mouse.IsOver(box) && !(face.Opens && Mouse.IsOver(button)))
            TooltipHandler.TipRegion(box, "PhobosWorks_UnitTip".Translate(face.Name.CapitalizeFirst().Named("UNIT"), now.Named("STATE"), figure.Named("FIGURE"), Span.Named("SPAN")).Resolve());
    }

    /// <summary>A good's colour, never so dark that its line is lost on the sheet: asphalt is near black.</summary>
    static Color Bright(Color colour)
    {
        float light = Mathf.Max(colour.r, Mathf.Max(colour.g, colour.b));
        Color shown = light < 0.55f ? Color.Lerp(colour, Color.white, (0.55f - light) / (1f - light)) : colour;
        shown.a = 1f;
        return shown;
    }

    void DrawLine(int s, Vector2 shift, float phase)
    {
        bool carried = sheet.Streams[s].Carried;
        Color colour = Bright(sheet.Flows[s].Colour);
        if (lit >= 0 && lit != s) colour.a = 0.35f;
        float width = (carried ? CarriedWidth : LineWidth) + (lit == s ? 2f : 0f);
        foreach ((_, bool gives, List<(double x, double y)> points) in lines[s].Runs)
        {
            for (int i = 1; i < points.Count; i++) Straight(At(points[i - 1], shift), At(points[i], shift), width, colour, carried);
            if (points.Count < 2) continue;
            // An arrow where it goes in at a unit's side; a run that ends at the stream's middle has none.
            if (!gives || lines[s].Middle == null) Arrow(At(points[^2], shift), At(points[^1], shift), colour);
            if ((sheet.Flows[s].Kilowatts ?? sheet.Flows[s].Kilograms) <= 0) continue;
            double length = 0;
            for (int i = 1; i < points.Count; i++) length += Math.Abs(points[i].x - points[i - 1].x) + Math.Abs(points[i].y - points[i - 1].y);
            foreach (double along in SchematicRule.MarkDistances(length - 8, MarkSpacing, phase))
            {
                Vector2 at = At(SchematicRule.PointAlong(points, along), shift);
                Widgets.DrawBoxSolid(new Rect(at.x - 1.5f, at.y - 1.5f, 3f, 3f), Drift);
            }
        }
        if (lines[s].Middle is { } middle)
        {
            Vector2 at = At(middle, shift);
            Widgets.DrawBoxSolid(new Rect(at.x - 4f, at.y - 4f, 8f, 8f), colour);
        }
    }

    static Vector2 At((double x, double y) point, Vector2 shift) => new((float)point.x + shift.x, (float)point.y + shift.y);

    static void Straight(Vector2 a, Vector2 b, float width, Color colour, bool dashed)
    {
        bool across = Mathf.Abs(a.y - b.y) < 0.01f;
        float from = across ? Mathf.Min(a.x, b.x) : Mathf.Min(a.y, b.y), to = across ? Mathf.Max(a.x, b.x) : Mathf.Max(a.y, b.y);
        // Half a width further at each end, so corners close.
        (from, to) = (from - width / 2f, to + width / 2f);
        for (float at = from; at < to; at += dashed ? DashOn + DashOff : to - from)
        {
            float piece = dashed ? Mathf.Min(DashOn, to - at) : to - from;
            Widgets.DrawBoxSolid(across ? new Rect(at, a.y - width / 2f, piece, width) : new Rect(a.x - width / 2f, at, width, piece), colour);
        }
    }

    /// <summary>An arrow head whose point is at <paramref name="tip"/>, built of thin slices. Lines meet units at their sides, so it points left or right.</summary>
    static void Arrow(Vector2 from, Vector2 tip, Color colour)
    {
        float way = tip.x >= from.x ? -1f : 1f;
        for (int i = 0; i < 8; i++) Widgets.DrawBoxSolid(new Rect(tip.x + way * i - (way < 0f ? 1f : 0f), tip.y - i * 0.7f, 1f, i * 1.4f), colour);
    }

    void DrawTag(int s, Vector2 shift)
    {
        string text = tags[s];
        Vector2 at;
        float width;
        using (new TextBlock(GameFont.Tiny))
        {
            if (words[s] is { } place)
            {
                width = Text.CalcSize(text).x + 10f;
                at = At(place, shift);
            }
            else
            {
                // No room for the words: its number alone, which the list at the right explains.
                text = (s + 1).ToString();
                width = Text.CalcSize(text).x + 10f;
                at = At(WorksSheetRule.Longest(lines[s]), shift) - new Vector2(width / 2f, TagHeight / 2f);
            }
        }
        var rect = new Rect(at.x, at.y, width, TagHeight);
        Color colour = Bright(sheet.Flows[s].Colour);
        Widgets.DrawBoxSolidWithOutline(rect, TagGround, lit == s ? Color.white : new Color(colour.r, colour.g, colour.b, 0.6f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, Color.white)) Widgets.Label(rect, text);
        if (Mouse.IsOver(rect)) Point(s, rect);
    }

    void Point(int s, Rect rect)
    {
        litNext = s;
        WorksSheet.Flow flow = sheet.Flows[s];
        TooltipHandler.TipRegion(rect, "PhobosWorks_StreamTip".Translate(flow.Label.CapitalizeFirst().Named("GOOD"), Ends(s).Named("ENDS"), Amount(flow).Named("AMOUNT"), (flow.Kilowatts == null ? Span : "PhobosWorks_Now".Translate().Resolve()).Named("SPAN"),
            (sheet.Streams[s].Carried ? "PhobosWorks_ByHand" : "PhobosWorks_ByPipe").Translate().Named("WAY")).Resolve());
    }

    // ---- The streams, and the key ----

    /// <summary>"hydrogen cell to ammonia converter", with the tanks on it named after.</summary>
    string Ends(int s)
    {
        string Names(PortRole role)
        {
            List<string> names = sheet.Streams[s].Ends.Where(end => end.role == role).Select(end => sheet.Faces[end.unit].Name).ToList();
            return names.Count == 0 ? "" : names.ToCommaList(useAnd: true);
        }
        string gives = Names(PortRole.Gives), takes = Names(PortRole.Takes), holds = Names(PortRole.Holds);
        if (gives == "" || takes == "")
        {
            // A tank stands for the giver or the taker there is none of.
            if (gives == "" && takes == "") return holds;
            (gives, takes, holds) = gives == "" ? (holds, takes, "") : (gives, holds, "");
            if (gives == "" || takes == "") return gives + takes;
        }
        string line = "PhobosWorks_FromTo".Translate(gives.Named("FROM"), takes.Named("TO")).Resolve();
        return holds == "" ? line : "PhobosWorks_FromToHeld".Translate(line.Named("LINE"), holds.Named("STORES")).Resolve();
    }

    void DrawSide(Rect rect)
    {
        float key = KitRows.SectionHeight + 7 * KeyLine + 2f;
        Rect view = side.Begin(new Rect(rect.x, rect.y, rect.width, rect.height - key - Gap));
        float y = 0f;
        PhobosWidgets.Section(ref y, 0f, view.width, (moles ? "PhobosWorks_StreamsMoles" : "PhobosWorks_StreamsKilograms").Translate());
        for (int s = 0; s < sheet.Streams.Count; s++)
        {
            if (side.InView(y, StreamHeight)) DrawStream(new Rect(0f, y, view.width, StreamHeight - 2f), s);
            y += StreamHeight;
        }
        side.End(y);
        y = rect.yMax - key;
        PhobosWidgets.Section(ref y, rect.x, rect.width, "PhobosWorks_Key".Translate());
        foreach (PlantCause cause in new[] { PlantCause.Working, PlantCause.NoFeed, PlantCause.Broken, PlantCause.SwitchedOff, PlantCause.None })
        {
            Mark(new Rect(rect.x + 14f, y + 3f, 11f, 11f), cause);
            KeyWords(rect, ref y, KeyOf(cause).Translate());
        }
        foreach (bool carried in new[] { false, true })
        {
            Straight(new Vector2(rect.x + 6f, y + KeyLine / 2f), new Vector2(rect.x + 32f, y + KeyLine / 2f), carried ? CarriedWidth : LineWidth, KitColours.Quiet, carried);
            KeyWords(rect, ref y, (carried ? "PhobosWorks_KeyCarried" : "PhobosWorks_KeyPipe").Translate());
        }
    }

    static string KeyOf(PlantCause cause) => cause switch
    {
        PlantCause.Working => "PhobosWorks_KeyWorking",
        PlantCause.NoFeed => "PhobosWorks_KeyWaiting",
        PlantCause.Broken => "PhobosWorks_KeyBroken",
        PlantCause.SwitchedOff => "PhobosWorks_KeySwitchedOff",
        _ => "PhobosWorks_KeyStore",
    };

    static void KeyWords(Rect rect, ref float y, string text)
    {
        KitText.Cut(new Rect(rect.x + 40f, y, rect.width - 40f, KeyLine), text, GameFont.Tiny, KitColours.Quiet);
        y += KeyLine;
    }

    void DrawStream(Rect row, int s)
    {
        WorksSheet.Flow flow = sheet.Flows[s];
        if (lit == s) Widgets.DrawHighlight(row);
        KitRows.Edge(row, Bright(flow.Colour));
        string amount = Amount(flow);
        float width;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperRight))
        {
            width = Text.CalcSize(amount).x + 2f;
            Widgets.Label(new Rect(row.xMax - width - 6f, row.y, width, 22f), amount);
        }
        KitText.Cut(new Rect(row.x + 9f, row.y - 1f, row.width - width - 20f, 22f), "PhobosWorks_StreamRow".Translate((s + 1).Named("NUMBER"), flow.Label.CapitalizeFirst().Named("GOOD")).Resolve(), tip: false);
        KitText.Cut(new Rect(row.x + 9f, row.y + 18f, row.width - 15f, 16f), Ends(s).CapitalizeFirst(), GameFont.Tiny, KitColours.Quiet, tip: false);
        if (Mouse.IsOver(row)) Point(s, row);
    }
}
