using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>One line of an offer: what it is, and its figure.</summary>
/// <param name="Strong">The figure that matters most, such as the price: drawn bold.</param>
public readonly record struct KitOfferLine(string Label, string Value, bool Strong = false, string? Tip = null);

/// <summary>One offer among those set side by side, or the place of one that is not open and why.</summary>
public sealed record KitOffer(string Heading)
{
    /// <summary>Who offers it, or null where nobody does.</summary>
    public string? Who { get; init; }
    public IReadOnlyList<KitOfferLine> Lines { get; init; } = Array.Empty<KitOfferLine>();
    /// <summary>A sentence under the lines; for an offer that is not open, what would open it.</summary>
    public string? Words { get; init; }
    /// <summary>What its button does, or null for no button.</summary>
    public string? Button { get; init; }
    /// <summary>Why the button cannot be pressed now, in words under it, or null when it can.</summary>
    public string? Refused { get; init; }
}

/// <summary>
/// Offers side by side, so their terms can be read against each other before one is taken (Framework 0.925.0; first for an aircraft bought whole,
/// docs/development/vehicle-f35b.md, JK23): each has a heading, who makes it, its lines, a sentence and its button. Nothing is cut: a figure too long for
/// its line goes under it, and a refusal is written out below its button. Ask <see cref="HeightOf"/> for the room. Presentation only: the caller acts
/// on what comes back.
/// </summary>
public static class KitOffers
{
    const float Gap = 10f, Inset = 10f, HeadHeight = 26f, ButtonHeight = 32f, LineGap = 3f, PartGap = 8f;

    static float ColumnWidth(float width, int count) => (width - Gap * (count - 1)) / Mathf.Max(1, count);

    /// <summary>
    /// How tall the offers are across <paramref name="width"/>: the tallest body over the tallest foot, since the buttons stand in one line (0.984.0: it
    /// was the tallest offer, so a long offer beside one with a refusal under its button lay over its own button).
    /// </summary>
    public static float HeightOf(IReadOnlyList<KitOffer> offers, float width)
    {
        float body = 0f, foot = 0f, inner = ColumnWidth(width, offers.Count) - 2f * Inset;
        foreach (KitOffer offer in offers)
        {
            body = Mathf.Max(body, BodyHeight(offer, inner));
            foot = Mathf.Max(foot, FootHeight(offer, inner));
        }
        return body + foot + 2f * Inset;
    }

    static float BodyHeight(KitOffer offer, float inner)
    {
        float y = HeadHeight;
        if (offer.Who != null) y += WordsHeight(offer.Who, inner) + PartGap;
        foreach (KitOfferLine line in offer.Lines) y += LineHeight(line, inner) + LineGap;
        if (offer.Words != null) y += PartGap + WordsHeight(offer.Words, inner);
        return y;
    }

    static float FootHeight(KitOffer offer, float inner) =>
        offer.Button == null ? 0f : PartGap + ButtonHeight + (offer.Refused == null ? 0f : 4f + WordsHeight(offer.Refused, inner));

    static float WordsHeight(string words, float width)
    {
        using (new TextBlock(GameFont.Small)) return Text.CalcHeight(words, width);
    }

    static string Shown(KitOfferLine line) => line.Strong ? "<b>" + line.Value + "</b>" : line.Value;

    static bool OneLine(KitOfferLine line, float width) => Text.CalcSize(line.Label).x + Text.CalcSize(Shown(line)).x + 12f <= width;

    static float LineHeight(KitOfferLine line, float width)
    {
        using (new TextBlock(GameFont.Small)) return OneLine(line, width) ? Text.LineHeight : Text.LineHeight + Text.CalcHeight(Shown(line), width);
    }

    /// <summary>Draws them from the top of <paramref name="rect"/>, their buttons in one line at the foot. Returns the place of the offer whose button was
    /// pressed, or -1.</summary>
    public static int Draw(Rect rect, IReadOnlyList<KitOffer> offers)
    {
        int pressed = -1;
        float width = ColumnWidth(rect.width, offers.Count), inner = width - 2f * Inset, height = HeightOf(offers, rect.width), foot = 0f;
        foreach (KitOffer offer in offers) foot = Mathf.Max(foot, FootHeight(offer, inner));
        for (int i = 0; i < offers.Count; i++)
        {
            var column = new Rect(rect.x + i * (width + Gap), rect.y, width, height);
            KitStage.Board(column);
            Body(new Rect(column.x + Inset, column.y + Inset, inner, height - 2f * Inset), offers[i]);
            if (Foot(new Rect(column.x + Inset, column.yMax - Inset - foot, inner, foot), offers[i])) pressed = i;
        }
        return pressed;
    }

    static void Body(Rect at, KitOffer offer)
    {
        float y = at.y;
        KitText.Cut(new Rect(at.x, y, at.width, HeadHeight - 4f), offer.Heading, bold: true);
        y += HeadHeight;
        if (offer.Who != null) y += KitText.Quiet(new Rect(at.x, y, at.width, 200f), offer.Who) + PartGap;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            foreach (KitOfferLine line in offer.Lines)
            {
                float height = LineHeight(line, at.width);
                var row = new Rect(at.x, y, at.width, height);
                GUI.color = KitColours.Quiet;
                Widgets.Label(row, line.Label);
                GUI.color = Color.white;
                bool one = OneLine(line, at.width);
                Text.Anchor = TextAnchor.UpperRight;
                Widgets.Label(one ? row : new Rect(row.x, row.y + Text.LineHeight, row.width, height - Text.LineHeight), Shown(line));
                Text.Anchor = TextAnchor.UpperLeft;
                if (line.Tip != null) TooltipHandler.TipRegion(row, line.Tip);
                y += height + LineGap;
            }
        }
        if (offer.Words != null) KitText.Quiet(new Rect(at.x, y + PartGap, at.width, 400f), offer.Words);
    }

    static bool Foot(Rect at, KitOffer offer)
    {
        if (offer.Button == null) return false;
        var button = new Rect(at.x, at.y + PartGap, at.width, ButtonHeight);
        if (offer.Refused != null)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Caution))
                Widgets.Label(new Rect(at.x, button.yMax + 4f, at.width, WordsHeight(offer.Refused, at.width)), offer.Refused);
        }
        return KitButtons.Act(button, offer.Button, offer.Refused);
    }
}
