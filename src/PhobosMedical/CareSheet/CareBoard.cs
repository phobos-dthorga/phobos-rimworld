using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Medical.Care;

/// <summary>One column's head: the order, and how it stands on this map.</summary>
public sealed record CareColumnFace(string Label, string? Stands, string? Tip = null);

/// <summary>One cell: what is to be done, dim where another answer decides or it does nothing now, and who waits under it.</summary>
public sealed record CareCellFace(string Text, bool Dim = false, string? Waits = null, bool NeedsYou = false);

/// <summary>One row: who they are, how many are here, whether the player made it, and a cell for each column.</summary>
public sealed record CareRowFace(string Name, string Count, bool Own, IReadOnlyList<CareCellFace> Cells);

/// <summary>One answer that can be given.</summary>
public sealed record CareAnswerFace(string Label, bool Chosen);

/// <summary>One line of the list of who waits: how many people, and why. <paramref name="Order"/> where several orders share the list. <paramref name="One"/> is one of the dead
/// (Medical 0.66.0), for whom a click opens a choice.</summary>
public sealed record CareLineFace(CareState State, int Count, string Why, string? Order = null, bool One = false);

/// <summary>One line or button in the lower half that is pressed to do something, or greyed with why not.</summary>
public sealed record CareButtonFace(string Label, CareAct Act, int Index = 0, string? Refused = null, string? Tip = null);

/// <summary>One person who may be ticked into a group.</summary>
public sealed record CareTickFace(string Name, bool On, string? Note = null);

/// <summary>The lower half's left side: what is chosen above, and what can be done with it.</summary>
public sealed record CareChosenFace(string Title, string? Count = null, IReadOnlyList<CareAnswerFace>? Answers = null, string? Hint = null, string? Caution = null, IReadOnlyList<CareButtonFace>? Buttons = null);

/// <summary>Everything the page shows, in words. Made from the game by the window, and by hand for a preview.</summary>
public sealed record CareFace(IReadOnlyList<CareColumnFace> Columns, IReadOnlyList<CareRowFace> Rows)
{
    /// <summary>Which map this is, and when it was read.</summary>
    public string Read { get; init; } = "";
    /// <summary>What the undo button takes back, or null for nothing.</summary>
    public string? Undo { get; init; }
    public string News { get; init; } = "";
    public bool NewsNeedsYou { get; init; }
    public int Row { get; init; } = -1;
    public int Column { get; init; } = -1;
    /// <summary>The answer the keyboard stands on, or -1 while the arrows move between the cells.</summary>
    public int Focus { get; init; } = -1;
    public CareChosenFace? Chosen { get; init; }
    public IReadOnlyList<CareLineFace> Lines { get; init; } = Array.Empty<CareLineFace>();
    /// <summary>What the list beside a chosen cell is called, where it is not the page's own name for it.</summary>
    public string? ListTitle { get; init; }
    /// <summary>What the list says when nobody is on it.</summary>
    public string Nobody { get; init; } = "";
    /// <summary>The sets of people a new group may be made of; with <see cref="Ticks"/> null, these fill the lower half.</summary>
    public IReadOnlyList<CareButtonFace>? Picks { get; init; }
    public IReadOnlyList<CareTickFace>? Ticks { get; init; }
}

/// <summary>What the player did.</summary>
public enum CareAct
{
    /// <summary>A cell: A its row, B its column.</summary>
    Cell,
    CellMenu,
    Row,
    /// <summary>An answer: A its place among those offered.</summary>
    Answer,
    /// <summary>A line of the list: A its place.</summary>
    Line,
    NewGroup,
    Undo,
    ChangePeople,
    SelectPeople,
    Rename,
    Sooner,
    Later,
    Remove,
    /// <summary>A set of people offered for a new group: A its place.</summary>
    Pick,
    /// <summary>A person ticked, or no longer: A their place.</summary>
    Tick,
    Done,
    Back,
}

/// <summary>
/// The care sheet as it is drawn (SV159 in docs/development/medical/care-sheet.md): the table above, and below it what is chosen beside who waits. It is given words and
/// says what was pressed; it asks the game nothing and changes nothing. Rows are 44 pixels high and everything pressed is 36, for a hand that slips.
/// </summary>
public sealed class CareBoard
{
    public const float RowHeight = 44f, ButtonHeight = 36f;
    const float HeadHeight = 46f, NewsHeight = 28f, KeysHeight = 22f, Gap = 8f, Pad = 8f, NameWidth = 236f;
    /// <summary>The lower half is never less than this, however many groups there are: the table scrolls instead.</summary>
    const float LowerLeast = 236f;
    /// <summary>How wide a person's line is at least, when a group is made.</summary>
    const float TickWidth = 330f;

    static readonly Color HeadFill = new(1f, 1f, 1f, 0.05f), Rule = new(0.36f, 0.39f, 0.42f), Frame = new(0.85f, 0.68f, 0.23f);

    readonly KitScroll table = new(), list = new(), left = new(), people = new();

    /// <summary>The top of each scrolling part again, for a lower half that shows something else.</summary>
    public void ToTop()
    {
        list.ToTop();
        left.ToTop();
        people.ToTop();
    }

    /// <summary>The buttons in the title's line, from <paramref name="line"/>'s left, and which map this is at its right.</summary>
    public void DrawTop(Rect line, CareFace face, Action<CareAct, int, int> did)
    {
        var button = new Rect(line.x, line.y, 150f, 32f);
        if (KitButtons.Act(button, "PhobosCare_New".Translate(), null, "PhobosCare_NewTip".Translate())) did(CareAct.NewGroup, 0, 0);
        button = new Rect(button.xMax + Gap, line.y, Mathf.Min(330f, line.width * 0.36f), 32f);
        string undo = face.Undo == null ? "PhobosCare_Undo".Translate().Resolve() : "PhobosCare_UndoWhat".Translate(face.Undo.Named("WHAT")).Resolve();
        using (new TextBlock(GameFont.Small))
        {
            string shown = undo.Truncate(button.width - 12f);
            if (KitButtons.Act(button, shown, face.Undo == null ? "PhobosCare_UndoNothing".Translate().Resolve() : null, face.Undo == null ? null : undo)) did(CareAct.Undo, 0, 0);
        }
        var read = new Rect(button.xMax + Gap, line.y, line.xMax - button.xMax - Gap, 32f);
        KitText.Cut(read, face.Read, GameFont.Small, KitColours.Quiet, TextAnchor.MiddleRight);
    }

    public void Draw(Rect rect, CareFace face, Action<CareAct, int, int> did)
    {
        KitText.Cut(new Rect(rect.x, rect.y, rect.width, NewsHeight), face.News, GameFont.Small, face.NewsNeedsYou ? KitColours.Caution : KitColours.Quiet);
        float y = rect.y + NewsHeight;
        float whole = face.Rows.Count * RowHeight;
        float room = rect.yMax - y - HeadHeight - LowerLeast - KeysHeight - Gap;
        float tableHeight = Mathf.Max(RowHeight * 2f, Mathf.Min(whole, room));
        Table(new Rect(rect.x, y, rect.width, HeadHeight + tableHeight), whole > tableHeight, face, did);
        y += HeadHeight + tableHeight + Gap;
        var lower = new Rect(rect.x, y, rect.width, rect.yMax - KeysHeight - 4f - y);
        if (face.Ticks != null) Ticks(lower, face, did);
        else if (face.Picks != null) Picks(lower, face, did);
        else if (face.Chosen == null) Lines(lower, face, "PhobosCare_ListAll".Translate(), did);
        else
        {
            float wide = Mathf.Floor((lower.width - Gap) * 0.44f);
            Chosen(new Rect(lower.x, lower.y, wide, lower.height), face, did);
            Lines(new Rect(lower.x + wide + Gap, lower.y, lower.width - wide - Gap, lower.height), face, face.ListTitle ?? "PhobosCare_ListHere".Translate(), did);
        }
        KitText.Cut(new Rect(rect.x, rect.yMax - KeysHeight, rect.width, KeysHeight), (face.Picks != null || face.Ticks != null ? "PhobosCare_KeysBack" : "PhobosCare_Keys").Translate(), GameFont.Tiny, KitColours.Quiet);
    }

    void Table(Rect rect, bool scrolls, CareFace face, Action<CareAct, int, int> did)
    {
        float width = rect.width - (scrolls ? GenUI.ScrollBarWidth : 0f);
        float cell = (width - NameWidth) / Mathf.Max(1, face.Columns.Count);
        var head = new Rect(rect.x, rect.y, width, HeadHeight);
        Widgets.DrawBoxSolid(head, HeadFill);
        Widgets.DrawBoxSolid(new Rect(head.x, head.yMax - 1f, head.width, 1f), Rule);
        Two(new Rect(head.x, head.y, NameWidth, HeadHeight), "PhobosCare_Who".Translate(), "PhobosCare_WhoOrder".Translate(), Color.white, KitColours.Quiet, bold: true);
        for (int c = 0; c < face.Columns.Count; c++)
        {
            var at = new Rect(head.x + NameWidth + c * cell, head.y, cell, HeadHeight);
            CareColumnFace column = face.Columns[c];
            Two(at, column.Label, column.Stands, Color.white, KitColours.Quiet, bold: true);
            if (column.Tip != null) TooltipHandler.TipRegion(at, column.Tip);
        }
        var body = new Rect(rect.x, head.yMax, rect.width, rect.height - HeadHeight);
        Rect view = table.Begin(body);
        for (int r = 0; r < face.Rows.Count; r++)
        {
            if (!table.InView(r * RowHeight, RowHeight)) continue;
            CareRowFace row = face.Rows[r];
            var line = new Rect(0f, r * RowHeight, view.width, RowHeight);
            KitRows.Row(line, r);
            var name = new Rect(0f, line.y, NameWidth, RowHeight);
            if (row.Own) KitRows.Edge(line, KitColours.Planned);
            if (face.Row == r && face.Column < 0) Widgets.DrawHighlightSelected(name);
            float count;
            using (new TextBlock(GameFont.Small)) count = row.Count.Length == 0 ? 0f : Text.CalcSize(row.Count).x + 2f;
            KitText.Cut(new Rect(name.x + Pad + 2f, name.y, NameWidth - count - 3f * Pad, RowHeight), row.Name, bold: row.Own);
            KitText.Cut(new Rect(name.xMax - count - Pad, name.y, count, RowHeight), row.Count, colour: KitColours.Quiet, anchor: TextAnchor.MiddleRight);
            if (Widgets.ButtonInvisible(name)) did(CareAct.Row, r, 0);
            for (int c = 0; c < row.Cells.Count; c++)
            {
                var at = new Rect(NameWidth + c * cell, line.y, cell, RowHeight);
                CareCellFace what = row.Cells[c];
                Two(at, what.Text, what.Waits, what.Dim ? KitColours.Quiet : Color.white, what.NeedsYou ? KitColours.Caution : KitColours.Quiet);
                bool chosen = face.Row == r && face.Column == c;
                Widgets.DrawHighlightIfMouseover(at);
                if (chosen)
                {
                    GUI.color = Frame;
                    Widgets.DrawBox(at.ContractedBy(1f), 2);
                    GUI.color = Color.white;
                }
                if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && Mouse.IsOver(at))
                {
                    Event.current.Use();
                    did(CareAct.CellMenu, r, c);
                }
                else if (Widgets.ButtonInvisible(at)) did(CareAct.Cell, r, c);
            }
        }
        table.End(face.Rows.Count * RowHeight);
    }

    /// <summary>Brings a row into the table's view, for the arrows.</summary>
    public void Show(int row, float viewHeight)
    {
        float top = row * RowHeight;
        if (table.Position.y > top) table.Position.y = top;
        else if (table.Position.y + viewHeight < top + RowHeight) table.Position.y = top + RowHeight - viewHeight;
    }

    /// <summary>A line of words with a smaller one under it, or in the middle where there is none.</summary>
    static void Two(Rect at, string first, string? second, Color colour, Color secondColour, bool bold = false)
    {
        float width = at.width - 2f * Pad;
        if (second.NullOrEmpty())
        {
            KitText.Cut(new Rect(at.x + Pad, at.y, width, at.height), first, colour: colour, bold: bold);
            return;
        }
        float top = at.y + (at.height - 40f) / 2f;
        KitText.Cut(new Rect(at.x + Pad, top, width, 22f), first, colour: colour, bold: bold);
        KitText.Cut(new Rect(at.x + Pad, top + 21f, width, 19f), second!, GameFont.Tiny, secondColour);
    }

    void Chosen(Rect rect, CareFace face, Action<CareAct, int, int> did)
    {
        CareChosenFace chosen = face.Chosen!;
        float y = KitRows.SectionBar(rect, null, chosen.Title, chosen.Count);
        Rect view = left.Begin(new Rect(rect.x, y, rect.width, rect.yMax - y));
        float at = 0f;
        if (chosen.Caution != null) at += Words(at, view.width, chosen.Caution, KitColours.Caution) + 4f;
        for (int i = 0; i < (chosen.Answers?.Count ?? 0); i++)
        {
            CareAnswerFace answer = chosen.Answers![i];
            if (Choice(new Rect(0f, at, view.width, ButtonHeight), answer.Label, answer.Chosen, face.Focus == i)) did(CareAct.Answer, i, 0);
            at += ButtonHeight + 2f;
        }
        if (chosen.Hint != null) at += Words(at + 4f, view.width, chosen.Hint, KitColours.Quiet) + 10f;
        if (chosen.Buttons is { } buttons)
        {
            float wide = (view.width - Gap) / 2f;
            for (int i = 0; i < buttons.Count; i++)
            {
                var button = new Rect(i % 2 * (wide + Gap), at + i / 2 * (ButtonHeight + 4f), wide, ButtonHeight);
                if (KitButtons.Act(button, buttons[i].Label, buttons[i].Refused, buttons[i].Tip)) did(buttons[i].Act, buttons[i].Index, 0);
            }
            at += (buttons.Count + 1) / 2 * (ButtonHeight + 4f);
        }
        left.End(at);
    }

    static float Words(float y, float width, string text, Color colour)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, colour))
        {
            float height = Text.CalcHeight(text, width - Pad);
            Widgets.Label(new Rect(4f, y, width - Pad, height), text);
            return height;
        }
    }

    /// <summary>One wide answer with the game's own round mark, framed while the keyboard stands on it.</summary>
    static bool Choice(Rect rect, string label, bool chosen, bool focus)
    {
        KitRows.Row(rect, 1, chosen);
        if (focus)
        {
            GUI.color = Frame;
            Widgets.DrawBox(rect, 2);
            GUI.color = Color.white;
        }
        bool dot = Widgets.RadioButton(rect.x + 8f, rect.y + (rect.height - Widgets.RadioButtonSize) / 2f, chosen);
        KitText.Cut(new Rect(rect.x + 40f, rect.y, rect.width - 48f, rect.height), label);
        return Widgets.ButtonInvisible(rect) || dot;
    }

    static Color ColourOf(CareState state) => state switch
    {
        CareState.NeedsYou => KitColours.Caution,
        CareState.InHand => KitColours.Good,
        CareState.Waits => KitColours.Planned,
        _ => KitColours.Dim,
    };

    static string HeadOf(CareState state) => state switch
    {
        CareState.NeedsYou => "PhobosCare_StateNeedsYou".Translate(),
        CareState.InHand => "PhobosCare_StateInHand".Translate(),
        CareState.Waits => "PhobosCare_StateWaits".Translate(),
        _ => "PhobosCare_StateLeftOut".Translate(),
    };

    void Lines(Rect rect, CareFace face, string title, Action<CareAct, int, int> did)
    {
        float y = KitRows.SectionBar(rect, null, title);
        Rect view = list.Begin(new Rect(rect.x, y, rect.width, rect.yMax - y));
        float at = 0f;
        if (face.Lines.Count == 0) at += KitText.Empty(new Rect(0f, 0f, view.width, 60f), face.Nobody);
        for (int i = 0; i < face.Lines.Count; i++)
        {
            CareLineFace line = face.Lines[i];
            if (i == 0 || face.Lines[i - 1].State != line.State)
            {
                KitText.Cut(new Rect(4f, at, view.width - 8f, 24f), HeadOf(line.State), colour: ColourOf(line.State), bold: true);
                at += 25f;
            }
            var row = new Rect(0f, at, view.width, ButtonHeight);
            KitRows.Row(row, i);
            KitRows.Edge(row, ColourOf(line.State));
            KitText.Cut(new Rect(10f, at, 46f, ButtonHeight), line.Count.ToString(), anchor: TextAnchor.MiddleRight, bold: true);
            string words = line.Order == null ? line.Why : "PhobosCare_LineOrder".Translate(line.Order.Named("ORDER"), line.Why.Named("WHY")).Resolve();
            KitText.Cut(new Rect(68f, at, view.width - 76f, ButtonHeight), words);
            if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, words + "\n\n" + (line.One ? "PhobosBack_LineTip" : "PhobosCare_LineTip").Translate());
            if (Widgets.ButtonInvisible(row)) did(CareAct.Line, i, 0);
            at += ButtonHeight + 2f;
        }
        list.End(at);
    }

    void Picks(Rect rect, CareFace face, Action<CareAct, int, int> did)
    {
        IReadOnlyList<CareButtonFace> picks = face.Picks!;
        float y = KitRows.SectionBar(rect, null, "PhobosCare_PickTitle".Translate(), rightReserve: 110f);
        if (Widgets.ButtonText(new Rect(rect.xMax - 104f, rect.y + 1f, 100f, KitRows.SectionHeight - 2f), "PhobosCare_Back".Translate())) did(CareAct.Back, 0, 0);
        Rect view = people.Begin(new Rect(rect.x, y, rect.width, rect.yMax - y));
        if (picks.Count == 0)
        {
            people.End(KitText.Empty(new Rect(0f, 0f, view.width, 60f), "PhobosCare_PickNobody".Translate()));
            return;
        }
        int across = Mathf.Max(1, Mathf.FloorToInt(view.width / TickWidth));
        float wide = (view.width - Gap * (across - 1)) / across, tall = ButtonHeight + 6f;
        for (int i = 0; i < picks.Count; i++)
        {
            if (KitButtons.Act(new Rect(i % across * (wide + Gap), i / across * (tall + 4f), wide, tall), picks[i].Label, null)) did(CareAct.Pick, i, 0);
        }
        people.End((picks.Count + across - 1) / across * (tall + 4f));
    }

    void Ticks(Rect rect, CareFace face, Action<CareAct, int, int> did)
    {
        IReadOnlyList<CareTickFace> ticks = face.Ticks!;
        float y = KitRows.SectionBar(rect, null, face.Chosen?.Title ?? "", face.Chosen?.Count);
        IReadOnlyList<CareButtonFace>? buttons = face.Chosen?.Buttons;
        float foot = ButtonHeight + 6f;
        Rect view = people.Begin(new Rect(rect.x, y, rect.width, rect.yMax - y - foot));
        int across = Mathf.Max(1, Mathf.FloorToInt(view.width / TickWidth));
        float wide = (view.width - Gap * (across - 1)) / across;
        for (int i = 0; i < ticks.Count; i++)
        {
            float top = i / across * (ButtonHeight + 2f);
            if (!people.InView(top, ButtonHeight)) continue;
            var row = new Rect(i % across * (wide + Gap), top, wide, ButtonHeight);
            KitRows.Row(row, 1);
            Widgets.CheckboxDraw(row.x + 6f, row.y + 6f, ticks[i].On, false);
            float note = ticks[i].Note == null ? 0f : wide * 0.42f;
            KitText.Cut(new Rect(row.x + 38f, row.y, wide - 46f - note, ButtonHeight), ticks[i].Name, colour: ticks[i].On ? Color.white : KitColours.Quiet);
            if (ticks[i].Note is { } words) KitText.Cut(new Rect(row.xMax - note - 6f, row.y, note, ButtonHeight), words, GameFont.Tiny, KitColours.Quiet, TextAnchor.MiddleRight);
            if (Widgets.ButtonInvisible(row)) did(CareAct.Tick, i, 0);
        }
        people.End((ticks.Count + across - 1) / across * (ButtonHeight + 2f));
        for (int i = 0; i < (buttons?.Count ?? 0); i++)
        {
            CareButtonFace button = buttons![i];
            if (KitButtons.Act(new Rect(rect.x + i * (190f + Gap), rect.yMax - ButtonHeight, 190f, ButtonHeight), button.Label, button.Refused, button.Tip)) did(button.Act, button.Index, 0);
        }
    }
}
