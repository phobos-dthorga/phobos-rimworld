using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The link window's lower half (Radio 0.98.0; the owner's screenshot of 30 Nov 2026: "The text and the lower-half needs similar treatment",
/// after the station Log tab's new look): a verdict strip in the outcome's colour with its signal bars, figure tiles, the two antennas, and at
/// Engineer depth each direction's budget as a table, gains and losses in the step chart's own colours with a bar for their size, the margin
/// row lit in the outcome's colour. Plain depth shows no decibel. Presentation only, from the sheet's own terms; it costs nothing while the
/// window is shut.
/// </summary>
public static class LinkSheetView
{
    private const float VerdictHeight = 44f;
    private const float TileHeight = 40f;
    private const float RowHeight = 21f;
    private const float BarWidth = 44f;
    private const float ValueWidth = 78f;

    /// <summary>Draws the sheet from <paramref name="y"/> across <paramref name="width"/>, returning the y below it.</summary>
    public static float Draw(LinkEvaluation? link, DisplayMode depth, float width, float y)
    {
        if (link == null)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Color.gray))
                Widgets.Label(new Rect(0f, y, width, 24f), "PhobosRadio_NoStation".Translate());
            return y + 28f;
        }
        y = Verdict(link, depth, width, y);
        y = Tiles(link, depth, width, y);
        y = Antennas(link, width, y);
        if (depth == DisplayMode.Engineer)
        {
            float half = (width - 10f) / 2f;
            var budget = link.Budget;
            float left = Table(new Rect(0f, y, half, 0f), budget.Forward, !budget.ReverseLimits, link.Outcome,
                "PhobosRadio_DirectionHandheldToStation".Translate());
            float right = Table(new Rect(half + 10f, y, half, 0f), budget.Reverse, budget.ReverseLimits, link.Outcome,
                "PhobosRadio_DirectionStationToHandheld".Translate());
            y = Mathf.Max(left, right) + 6f;
            y = Jamming(link, width, y);
        }
        if (Seen.Wants("radio.link-sheet-look", null, depth.ToString()))
            Seen.Note("radio.link-sheet-look", null, LinkText.OutcomeLabel(link.Outcome), depth.ToString());
        return y;
    }

    /// <summary>The verdict: the outcome's signal bars and word in its colour on a band of that colour, the band and mode at the right; in Plain
    /// depth, the one-line reason under it when the link fails.</summary>
    private static float Verdict(LinkEvaluation link, DisplayMode depth, float width, float y)
    {
        Color colour = RadioPathView.OutcomeColor(link.Outcome);
        var strip = new Rect(0f, y, width, VerdictHeight);
        Widgets.DrawBoxSolid(strip, new Color(colour.r, colour.g, colour.b, 0.14f));
        Widgets.DrawBoxSolid(new Rect(strip.x, strip.y, 4f, strip.height), colour);
        GUI.DrawTexture(new Rect(strip.x + 12f, strip.y + 6f, 32f, 32f), RadioTextures.SignalFor(link.Outcome), ScaleMode.ScaleToFit);
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleLeft, colour))
            Widgets.Label(new Rect(strip.x + 54f, strip.y, width * 0.45f, strip.height), "<b>" + LinkText.OutcomeLabel(link.Outcome).CapitalizeFirst() + "</b>");
        string band = depth == DisplayMode.Plain
            ? "PhobosRadio_SheetBandPlain".Translate(link.Band.LabelCap.Named("BAND"), link.Mode.LabelCap.Named("MODE")).Resolve()
            : "PhobosRadio_SheetBandTag".Translate(link.Band.LabelCap.Named("BAND"), link.Band.centreMHz.ToString("0.0").Named("FREQUENCY"),
                link.Mode.LabelCap.Named("MODE")).Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, ColoredText.SubtleGrayColor))
            Widgets.Label(new Rect(strip.x, strip.y, width - 12f, strip.height), band);
        y = strip.yMax + 6f;
        if (depth == DisplayMode.Plain && !link.InTouch)
        {
            string why = "PhobosRadio_PlainReason".Translate(LinkText.PlainReason(link).Named("REASON")).Resolve();
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            {
                float height = Text.CalcHeight(why, width);
                Widgets.Label(new Rect(0f, y, width, height), why);
                y += height + 6f;
            }
        }
        return y;
    }

    /// <summary>The figures that sum the link up, one to a tile: what is to spare, how far above the noise, the distance and which direction
    /// limits it. Plain depth keeps the distance and the direction, as it shows no decibel.</summary>
    private static float Tiles(LinkEvaluation link, DisplayMode depth, float width, float y)
    {
        LinkDirection limiting = link.Budget.Limiting;
        string direction = (link.Budget.ReverseLimits ? "PhobosRadio_DirectionStationToHandheld" : "PhobosRadio_DirectionHandheldToStation").Translate();
        string distance = link.DistanceMetres >= 1000.0
            ? "PhobosRadio_SheetKm".Translate((link.DistanceMetres / 1000.0).ToString("0.0").Named("KM")).Resolve()
            : "PhobosRadio_SheetMetres".Translate(link.DistanceMetres.ToString("0").Named("METRES")).Resolve();
        Color outcome = RadioPathView.OutcomeColor(link.Outcome);
        if (depth == DisplayMode.Plain)
        {
            float half = (width - 6f) / 2f;
            PhobosRows.Tile(new Rect(0f, y, half, TileHeight), "PhobosRadio_SheetTileDistance".Translate(), distance, Color.white);
            PhobosRows.Tile(new Rect(half + 6f, y, half, TileHeight), "PhobosRadio_SheetTileLimitedBy".Translate(), direction, Color.white,
                "PhobosRadio_SheetTileLimitedByTip".Translate());
            return y + TileHeight + 8f;
        }
        float tile = (width - 3f * 6f) / 4f;
        PhobosRows.Tile(new Rect(0f, y, tile, TileHeight), "PhobosRadio_SheetTileMargin".Translate(), LinkText.Db(limiting.MarginDb, false), outcome,
            "PhobosRadio_SheetTileMarginTip".Translate());
        PhobosRows.Tile(new Rect(tile + 6f, y, tile, TileHeight), "PhobosRadio_SheetTileAboveNoise".Translate(),
            "PhobosRadio_SheetDbUnsigned".Translate(limiting.SnrDb.ToString("0.0").Named("DB")).Resolve(), Color.white,
            "PhobosRadio_SheetTileAboveNoiseTip".Translate());
        PhobosRows.Tile(new Rect(2f * (tile + 6f), y, tile, TileHeight), "PhobosRadio_SheetTileDistance".Translate(), distance, Color.white);
        PhobosRows.Tile(new Rect(3f * (tile + 6f), y, tile, TileHeight), "PhobosRadio_SheetTileLimitedBy".Translate(), direction, Color.white,
            "PhobosRadio_SheetTileLimitedByTip".Translate());
        return y + TileHeight + 8f;
    }

    /// <summary>The two antennas the link runs between, as tags.</summary>
    private static float Antennas(LinkEvaluation link, float width, float y)
    {
        float x = 0f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, ColoredText.SubtleGrayColor))
        {
            string label = "PhobosRadio_SheetAntennasLabel".Translate().Resolve().ToUpperInvariant();
            float labelWidth = Text.CalcSize(label).x + 8f;
            Widgets.Label(new Rect(x, y, labelWidth, PhobosRows.PillHeight), label);
            x += labelWidth;
        }
        x += PhobosRows.Tag(x, y, link.A.AntennaLabel) + 4f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, ColoredText.SubtleGrayColor))
            Widgets.Label(new Rect(x, y, 22f, PhobosRows.PillHeight), "PhobosRadio_SheetAntennasTo".Translate());
        x += 26f;
        if (x < width) PhobosRows.Tag(x, y, link.B.AntennaLabel);
        return y + PhobosRows.PillHeight + 10f;
    }

    /// <summary>One direction's budget as a table under its own heading, "limits the link" lit on the direction that decides. Returns the y
    /// below it.</summary>
    private static float Table(Rect area, LinkDirection direction, bool limits, LinkOutcome outcome, string title)
    {
        // The largest gain or loss sets the scale of every row's bar.
        double largest = 1.0;
        foreach (LinkTerm term in direction.Terms)
            if (!term.IsLevel && term.Key != LinkDirection.KeyMargin) largest = System.Math.Max(largest, System.Math.Abs(term.Value));

        float height = PhobosRows.SectionHeight + 4f + direction.Terms.Count * RowHeight + 8f;
        Widgets.BeginGroup(new Rect(area.x, area.y, area.width, height));
        try
        {
            float width = area.width;
            float pillWidth = 0f;
            string pill = "PhobosRadio_SheetLimitsPill".Translate();
            if (limits)
                using (new TextBlock(GameFont.Tiny)) pillWidth = Text.CalcSize(pill).x + 16f;
            float y = PhobosRows.SectionBar(0f, width, null, title, null, pillWidth);
            if (limits) PhobosRows.Pill(width - pillWidth + 2f, (PhobosRows.SectionHeight - PhobosRows.PillHeight) / 2f, pill, BudgetSteps.Needed);
            bool shaded = false;
            foreach (LinkTerm term in direction.Terms)
            {
                if (term.Key == LinkDirection.KeyReceived) Widgets.DrawBoxSolid(new Rect(0f, y, width, 1f), new Color(1f, 1f, 1f, 0.18f));
                var row = new Rect(0f, y, width, RowHeight);
                bool margin = term.Key == LinkDirection.KeyMargin;
                if (margin)
                {
                    Color lit = RadioPathView.OutcomeColor(outcome);
                    Widgets.DrawBoxSolid(row, new Color(lit.r, lit.g, lit.b, 0.18f));
                    PhobosRows.Edge(row, lit);
                }
                else if (shaded) Widgets.DrawAltRect(row);
                shaded = !shaded;
                Widgets.DrawHighlightIfMouseover(row);
                Row(row, term, largest, outcome);
                y += RowHeight;
            }
        }
        finally { Widgets.EndGroup(); }
        return area.y + height;
    }

    private static void Row(Rect row, LinkTerm term, double largest, LinkOutcome outcome)
    {
        bool margin = term.Key == LinkDirection.KeyMargin;
        bool nothing = !term.IsLevel && System.Math.Abs(term.Value) < 0.05;
        Color colour = margin ? RadioPathView.OutcomeColor(outcome)
            : term.Key == LinkDirection.KeyNoiseFloor ? BudgetSteps.Floor
            : term.Key == LinkDirection.KeyRequiredSnr ? BudgetSteps.Needed
            : term.IsLevel ? Color.white
            : nothing ? ColoredText.SubtleGrayColor
            : term.Value > 0 ? BudgetSteps.Gain : BudgetSteps.Loss;
        string label = term.Key.Translate();
        float labelWidth = row.width - BarWidth - ValueWidth - 14f;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, nothing ? ColoredText.SubtleGrayColor : Color.white))
            Widgets.Label(new Rect(row.x + 8f, row.y, labelWidth, row.height), label.Truncate(labelWidth));
        if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, label);
        // A bar for the size of a gain or loss, on the scale of the direction's largest.
        if (!term.IsLevel && !margin && !nothing && term.Key != LinkDirection.KeyRequiredSnr)
        {
            float share = (float)(System.Math.Abs(term.Value) / largest);
            Widgets.DrawBoxSolid(new Rect(row.x + 8f + labelWidth + 4f, row.y + row.height / 2f - 2f, Mathf.Max(2f, BarWidth * share), 4f), colour);
        }
        string value = LinkText.Db(term.Value, term.IsLevel);
        bool bold = term.IsLevel || margin;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight, colour))
            Widgets.Label(new Rect(row.xMax - ValueWidth - 6f, row.y, ValueWidth, row.height), bold ? "<b>" + value + "</b>" : value);
    }

    /// <summary>The jamming in each direction's floor, as a warning strip, where there is any.</summary>
    private static float Jamming(LinkEvaluation link, float width, float y)
    {
        if (double.IsNegativeInfinity(link.JammingAtADbm) && double.IsNegativeInfinity(link.JammingAtBDbm)) return y;
        string text = "PhobosRadio_SheetJamming".Translate(Jam(link.JammingAtBDbm).Named("ATSECOND"), Jam(link.JammingAtADbm).Named("ATFIRST")).Resolve();
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            float height = Mathf.Max(28f, Text.CalcHeight(text, width - 20f) + 8f);
            var strip = new Rect(0f, y, width, height);
            Widgets.DrawBoxSolid(strip, new Color(PhobosWidgets.Bad.r, PhobosWidgets.Bad.g, PhobosWidgets.Bad.b, 0.14f));
            PhobosRows.Edge(strip, PhobosWidgets.Bad);
            Widgets.Label(new Rect(strip.x + 12f, strip.y, width - 20f, height), text);
            return strip.yMax + 6f;
        }
    }

    private static string Jam(double dbm) => double.IsNegativeInfinity(dbm) ? "-" : LinkText.Db(dbm, true);
}
