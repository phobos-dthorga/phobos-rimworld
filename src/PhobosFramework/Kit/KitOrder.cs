using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>One line of an order's sum: what it is, and its figure with its unit.</summary>
public readonly record struct KitOrderRow(string Label, string Value, string? Tip = null);

/// <summary>
/// What an order window shows for one answer to its question (Framework 0.922.0): a sentence saying what is asked, the sum it comes to, the line that
/// says the whole of it, why it cannot be given (null when it can), and what the player should know first.
/// </summary>
public sealed class KitOrder
{
    /// <summary>What is asked, in a sentence or two.</summary>
    public string Lead = "";
    /// <summary>The parts of the sum, in the order they happen.</summary>
    public IReadOnlyList<KitOrderRow> Rows = Array.Empty<KitOrderRow>();
    /// <summary>The line under them that says the whole: what is left, or what is short.</summary>
    public KitOrderRow Total;
    /// <summary>Why this answer cannot be given, in words; null when it can.</summary>
    public string? Refused;
    /// <summary>What the player should know before saying yes: a place that opens, an enemy made.</summary>
    public IReadOnlyList<string> Notes = Array.Empty<string>();
}

/// <summary>
/// A window that asks for an order with one choice in it and shows what each answer comes to (Framework 0.922.0; first an aircraft's mission to another
/// place, AR30 in docs/development/aircraft-attack-runs.md): the question, a row of answers, the sum for the one chosen, what to know first, and Go
/// or Cancel. An answer that cannot be given is greyed, with why in its tooltip, and the sum still shows how much is short. Enter gives the order
/// and Esc closes it, as in the game's own dialogs. It only shows and asks: the caller works out every figure and does whatever is ordered.
/// </summary>
public sealed class Dialog_PhobosOrder : KitDialog
{
    const float Width = 520f, RowHeight = 26f, ChoiceHeight = 32f, ButtonHeight = 38f, Gap = 10f, NoteEdge = 12f;

    readonly string title, question, go;
    readonly IReadOnlyList<string> answers;
    readonly KitOrder[] orders;
    readonly Action<int> give;
    int chosen;

    /// <param name="title">The window's title.</param>
    /// <param name="question">What the row of answers answers ("Fuel for at least").</param>
    /// <param name="answers">The answers, short.</param>
    /// <param name="chosen">The one chosen as it opens.</param>
    /// <param name="order">What each answer comes to; asked once for each, as the window opens (it pauses the game).</param>
    /// <param name="go">The words on the button that gives the order.</param>
    /// <param name="give">Gives it, with the answer chosen; called once, as the window closes.</param>
    public Dialog_PhobosOrder(string title, string question, IReadOnlyList<string> answers, int chosen, Func<int, KitOrder> order, string go, Action<int> give)
    {
        (this.title, this.question, this.answers, this.go, this.give) = (title, question, answers, go, give);
        orders = answers.Select((_, i) => order(i)).ToArray();
        this.chosen = Mathf.Clamp(chosen, 0, orders.Length - 1);
        closeOnAccept = false;
    }

    KitOrder Now => orders[chosen];

    protected override string Title => title;

    protected override Vector2 WantedSize => new(Width, orders.Max(HeightOf) + 2f * Margin + KitText.TitleHeight + KitText.TitleGap);

    float HeightOf(KitOrder order)
    {
        float width = Width - 2f * Margin;
        using (new TextBlock(GameFont.Small))
        {
            return Text.CalcHeight(order.Lead, width) + Gap + Text.LineHeight + 2f + ChoiceHeight + Gap + (order.Rows.Count + 1) * RowHeight + 5f + Gap
                + order.Notes.Sum(note => Text.CalcHeight(note, width - NoteEdge) + 6f) + Gap + ButtonHeight;
        }
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        KitOrder now = Now;
        float y = body.y;
        y += Words(new Rect(body.x, y, body.width, 0f), now.Lead, Color.white) + Gap;

        y += Words(new Rect(body.x, y, body.width, 0f), question, KitColours.Quiet) + 2f;
        float wide = (body.width - (answers.Count - 1) * 6f) / answers.Count;
        for (int i = 0; i < answers.Count; i++)
        {
            var at = new Rect(body.x + i * (wide + 6f), y, wide, ChoiceHeight);
            // The chosen one is drawn as chosen even when it falls short, so what the sum below is of stays plain.
            if (i != chosen && orders[i].Refused is { } why) KitRows.Unusable(at, answers[i], why);
            else if (KitRows.Toggle(at, answers[i], i == chosen, orders[i].Refused)) chosen = i;
        }
        y += ChoiceHeight + Gap;

        for (int i = 0; i < now.Rows.Count; i++, y += RowHeight) Line(new Rect(body.x, y, body.width, RowHeight), now.Rows[i], i, KitColours.Quiet, Color.white);
        Widgets.DrawLineHorizontal(body.x, y + 2f, body.width);
        y += 5f;
        Color total = now.Refused == null ? KitColours.Good : KitColours.Caution;
        Line(new Rect(body.x, y, body.width, RowHeight), now.Total, 0, Color.white, total);
        y += RowHeight + Gap;

        foreach (string note in now.Notes)
        {
            float height = Words(new Rect(body.x + NoteEdge, y, body.width - NoteEdge, 0f), note, KitColours.Caution);
            KitRows.Edge(new Rect(body.x, y, NoteEdge, height), KitColours.Caution);
            y += height + 6f;
        }

        float half = (body.width - 12f) / 2f, foot = body.yMax - ButtonHeight;
        if (Widgets.ButtonText(new Rect(body.x, foot, half, ButtonHeight), "CancelButton".Translate())) Close();
        if (KitButtons.Act(new Rect(body.x + half + 12f, foot, half, ButtonHeight), go, now.Refused)) Give();
    }

    static float Words(Rect at, string text, Color colour)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, colour))
        {
            at.height = Text.CalcHeight(text, at.width);
            Widgets.Label(at, text);
            return at.height;
        }
    }

    static void Line(Rect at, KitOrderRow row, int index, Color label, Color value)
    {
        KitRows.Row(at, index);
        float figure;
        using (new TextBlock(GameFont.Small)) figure = Mathf.Min(Text.CalcSize(row.Value).x + 2f, at.width * 0.6f);
        KitText.Cut(new Rect(at.x + 6f, at.y, at.width - figure - 20f, at.height), row.Label, GameFont.Small, label);
        KitText.Cut(new Rect(at.xMax - 6f - figure, at.y, figure, at.height), row.Value, GameFont.Small, value, TextAnchor.MiddleRight);
        if (row.Tip != null) TooltipHandler.TipRegion(at, row.Tip);
    }

    void Give()
    {
        Close();
        give(chosen);
    }

    public override void OnAcceptKeyPressed()
    {
        // Enter on an answer that falls short does nothing; the button is grey and the last line says by how much.
        if (Now.Refused == null) Give();
        Event.current?.Use();
    }
}
