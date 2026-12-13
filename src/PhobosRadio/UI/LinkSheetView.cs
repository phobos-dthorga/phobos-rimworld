using System;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>A figure for a tile of the link sheet: its label, the figure, its colour and a tooltip.</summary>
public readonly record struct SheetTile(string Label, string Value, Color Colour, string? Tip = null);

/// <summary>
/// The link window's lower half (Radio 0.98.0; the owner's screenshot of 30 Nov 2026: "The text and the lower-half needs similar treatment",
/// after the station Log tab's new look): a verdict strip in the outcome's colour with its signal bars, figure tiles, the two antennas, and at
/// Engineer depth each direction's budget as a table, gains and losses in the step chart's own colours with a bar for their size, the margin
/// row lit in the outcome's colour. Plain depth shows no decibel. Since 0.99.0 its pieces are public, and the world map's link sheet draws
/// each hop with them (<see cref="WorldLinkView"/>). Presentation only, from the sheet's own terms; it costs nothing while a window is shut.
/// </summary>
public static class LinkSheetView
{
    private const float VerdictHeight = 44f;
    private const float TileHeight = 40f;
    private const float RowHeight = 21f;
    private const float BarWidth = 44f;
    private const float ValueWidth = 78f;

    /// <summary>The map's link: draws the sheet from <paramref name="y"/> across <paramref name="width"/>, returning the y below it.</summary>
    public static float Draw(LinkEvaluation? link, DisplayMode depth, float width, float y)
    {
        if (link == null)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Color.gray))
                Widgets.Label(new Rect(0f, y, width, 24f), "PhobosRadio_NoStation".Translate());
            return y + 28f;
        }
        y = Verdict(link.Outcome, BandText(link, depth), width, y);
        if (depth == DisplayMode.Plain && !link.InTouch)
            y = Note("PhobosRadio_PlainReason".Translate(LinkText.PlainReason(link).Named("REASON")).Resolve(), PhobosWidgets.Bad, width, y);
        string direction = (link.Budget.ReverseLimits ? "PhobosRadio_DirectionStationToHandheld" : "PhobosRadio_DirectionHandheldToStation").Translate();
        var limitedBy = new SheetTile("PhobosRadio_SheetTileLimitedBy".Translate(), direction, Color.white, "PhobosRadio_SheetTileLimitedByTip".Translate());
        var distance = new SheetTile("PhobosRadio_SheetTileDistance".Translate(), Distance(link.DistanceMetres), Color.white);
        y = depth == DisplayMode.Plain
            ? Tiles(new[] { distance, limitedBy }, width, y)
            : Tiles(new[] { Spare(link), AboveNoise(link), distance, limitedBy, RoundTrip(link) }, width, y);
        // Radio 0.142.0 (DL1): what the link would carry as data, each way.
        y = Tiles(DataTiles(link, "PhobosRadio_DataHandheld".Translate(), "PhobosRadio_DataStation".Translate(), depth), width, y);
        y = Antennas(link.A.AntennaLabel, link.B.AntennaLabel, width, y);
        if (depth == DisplayMode.Engineer)
        {
            y = Tables(link, "PhobosRadio_DirectionHandheldToStation".Translate(), "PhobosRadio_DirectionStationToHandheld".Translate(), null, width, y);
            y = Jamming(link, width, y);
        }
        if (Seen.Wants("radio.link-sheet-look", null, depth.ToString()))
            Seen.Note("radio.link-sheet-look", null, LinkText.OutcomeLabel(link.Outcome), depth.ToString());
        return y;
    }

    /// <summary>The band, frequency and mode as the verdict's right side shows them; Plain, the band and mode only.</summary>
    public static string BandText(LinkEvaluation link, DisplayMode depth) => depth == DisplayMode.Plain
        ? "PhobosRadio_SheetBandPlain".Translate(link.Band.LabelCap.Named("BAND"), link.Mode.LabelCap.Named("MODE")).Resolve()
        : "PhobosRadio_SheetBandTag".Translate(link.Band.LabelCap.Named("BAND"), link.Band.centreMHz.ToString("0.0").Named("FREQUENCY"),
            link.Mode.LabelCap.Named("MODE")).Resolve();

    /// <summary>A distance as the sheet writes it: metres under a kilometre, kilometres to a tenth from there.</summary>
    public static string Distance(double metres) => metres >= 1000.0
        ? "PhobosRadio_SheetKm".Translate((metres / 1000.0).ToString("0.0").Named("KM")).Resolve()
        : "PhobosRadio_SheetMetres".Translate(metres.ToString("0").Named("METRES")).Resolve();

    /// <summary>
    /// The map link's round trip (Radio 0.461.0; docs/development/signal-delay.md, LT2), in Operator and Engineer only: light time over a map is far
    /// under a millisecond, so Plain, which names a delay only once it is felt, never shows it here.
    /// </summary>
    public static SheetTile RoundTrip(LinkEvaluation link)
    {
        double seconds = LinkDelay.Direct(link.DistanceMetres).RoundTripSeconds;
        if (Seen.Wants("radio.round-trip", null, "map"))
            Seen.Note("radio.round-trip", null, "map", "map", new[] { new System.Collections.Generic.KeyValuePair<string, double>("seconds", seconds) });
        return new SheetTile("PhobosRadio_SheetTileRoundTrip".Translate(), Delay(seconds), Color.white, "PhobosRadio_SheetTileRoundTripTip".Translate());
    }

    /// <summary>A delay as the sheets write it: seconds to two places from a tenth of a second, whole milliseconds from one, and "under 1 ms" below that.</summary>
    public static string Delay(double seconds) => seconds >= 0.1
        ? "PhobosRadio_DelaySeconds".Translate(seconds.ToString("0.00").Named("SECONDS")).Resolve()
        : seconds >= 1e-3
            ? "PhobosRadio_DelayMilliseconds".Translate((seconds * 1000.0).ToString("0").Named("MS")).Resolve()
            : "PhobosRadio_DelayUnderMillisecond".Translate().Resolve();

    /// <summary>The tile with what is to spare in the direction that decides, in the outcome's colour.</summary>
    public static SheetTile Spare(LinkEvaluation link) => new("PhobosRadio_SheetTileMargin".Translate(), LinkText.Db(link.Budget.Limiting.MarginDb, false),
        RadioPathView.OutcomeColor(link.Outcome), "PhobosRadio_SheetTileMarginTip".Translate());

    /// <summary>The tile with how far the signal arriving is above the noise, in the direction that decides.</summary>
    public static SheetTile AboveNoise(LinkEvaluation link) => new("PhobosRadio_SheetTileAboveNoise".Translate(),
        "PhobosRadio_SheetDbUnsigned".Translate(link.Budget.Limiting.SnrDb.ToString("0.0").Named("DB")).Resolve(), Color.white,
        "PhobosRadio_SheetTileAboveNoiseTip".Translate());

    /// <summary>
    /// The link as data (Radio 0.142.0; docs/development/radio-data-links.md, DL1): its speed from the first end to the second, and back, with the modem and
    /// why in the tooltip; at Engineer depth the limit its channel sets too. Plain shows the same speeds, as they are no decibel.
    /// </summary>
    public static SheetTile[] DataTiles(LinkEvaluation link, string first, string second, DisplayMode depth)
    {
        DataLink data = RadioData.Of(link);
        SheetTile sending = DataTile("PhobosRadio_SheetTileSending".Translate(), data.Forward, data.Why, first, second, first, second, depth);
        SheetTile receiving = DataTile("PhobosRadio_SheetTileReceiving".Translate(), data.Reverse, data.Why, second, first, first, second, depth);
        return SpeechTile(link) is { } speech ? new[] { speech, sending, receiving } : new[] { sending, receiving };
    }

    /// <summary>How many words in a hundred get through (Radio 0.177.0; docs/development/radio-data-links.md, slice 7 part 3), in the direction that decides;
    /// null where words are not counted, or the link carries no speech.</summary>
    private static SheetTile? SpeechTile(LinkEvaluation link)
    {
        if (!SpeechLines.ByWords || link.Band.Microwave || !SpeechLines.Speech(link.Mode)) return null;
        string label = "PhobosRadioSpeech_Tile".Translate();
        string tip = "PhobosRadioSpeech_TileTip".Translate();
        return link.Outcome == LinkOutcome.NoContact
            ? new SheetTile(label, "PhobosRadio_DataNone".Translate(), ColoredText.SubtleGrayColor, tip)
            : new SheetTile(label, "PhobosRadioSpeech_InHundred".Translate(SpeechLines.InHundred(link.MarginDb).Named("WORDS")), RadioPathView.OutcomeColor(link.Outcome), tip);
    }

    private static SheetTile DataTile(string label, DataWay way, NoData why, string from, string to, string first, string second, DisplayMode depth)
    {
        if (way.Bps <= 0 || way.Modem == null)
            return new SheetTile(label, "PhobosRadio_DataNone".Translate(), ColoredText.SubtleGrayColor, NoDataText(why, first, second));
        string tip = "PhobosRadio_DataTip".Translate(from.Named("FROM"), to.Named("TO"), way.Modem.label.Named("MODEM"), RadioData.Speed(way.Bps).Named("SPEED")).Resolve();
        if (depth == DisplayMode.Engineer)
            tip += "\n\n" + "PhobosRadio_DataTipLimit".Translate(RadioData.Speed(way.LimitBps).Named("LIMIT"),
                (way.Modem.bandwidthHz / 1000f).ToString("0.#").Named("WIDTH")).Resolve();
        return new SheetTile(label, RadioData.Speed(way.Bps), Color.white, tip);
    }

    /// <summary>Why a link carries no data, in the player's words.</summary>
    public static string NoDataText(NoData why, string first, string second) => why switch
    {
        NoData.FirstPassesOn => "PhobosRadio_NoDataPassesOn".Translate(first.Named("NAME")).Resolve(),
        NoData.SecondPassesOn => "PhobosRadio_NoDataPassesOn".Translate(second.Named("NAME")).Resolve(),
        NoData.FirstHasNone => "PhobosRadio_NoDataNoModem".Translate(first.Named("NAME")).Resolve(),
        NoData.SecondHasNone => "PhobosRadio_NoDataNoModem".Translate(second.Named("NAME")).Resolve(),
        NoData.NoneShared => "PhobosRadio_NoDataNoneShared".Translate().Resolve(),
        _ => "PhobosRadio_NoDataTooWeak".Translate().Resolve(),
    };

    /// <summary>The verdict: the outcome's signal bars and word in its colour on a band of that colour, <paramref name="right"/> (the band and
    /// mode) at its right. Returns the y below it.</summary>
    public static float Verdict(LinkOutcome outcome, string right, float width, float y)
    {
        Color colour = RadioPathView.OutcomeColor(outcome);
        var strip = new Rect(0f, y, width, VerdictHeight);
        Widgets.DrawBoxSolid(strip, new Color(colour.r, colour.g, colour.b, 0.14f));
        Widgets.DrawBoxSolid(new Rect(strip.x, strip.y, 4f, strip.height), colour);
        GUI.DrawTexture(new Rect(strip.x + 12f, strip.y + 6f, 32f, 32f), RadioTextures.SignalFor(outcome), ScaleMode.ScaleToFit);
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleLeft, colour))
            Widgets.Label(new Rect(strip.x + 54f, strip.y, width * 0.45f, strip.height), "<b>" + LinkText.OutcomeLabel(outcome).CapitalizeFirst() + "</b>");
        if (right.Length > 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, ColoredText.SubtleGrayColor))
                Widgets.Label(new Rect(strip.x, strip.y, width - 12f, strip.height), right);
        return strip.yMax + 6f;
    }

    /// <summary>A sentence on a strip with a coloured edge: the reason a link fails (red), or what the ground costs it (amber).</summary>
    public static float Note(string text, Color edge, float width, float y)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            float height = Mathf.Max(28f, Text.CalcHeight(text, width - 20f) + 8f);
            var strip = new Rect(0f, y, width, height);
            Widgets.DrawBoxSolid(strip, new Color(edge.r, edge.g, edge.b, 0.12f));
            KitRows.Edge(strip, edge);
            Widgets.Label(new Rect(strip.x + 12f, strip.y, width - 20f, height), text);
            return strip.yMax + 6f;
        }
    }

    /// <summary>Figures one to a tile, across the width.</summary>
    public static float Tiles(SheetTile[] tiles, float width, float y)
    {
        if (tiles.Length == 0) return y;
        float tile = (width - (tiles.Length - 1) * 6f) / tiles.Length;
        for (int i = 0; i < tiles.Length; i++)
            KitRows.Tile(new Rect(i * (tile + 6f), y, tile, TileHeight), tiles[i].Label, tiles[i].Value, tiles[i].Colour, tiles[i].Tip);
        return y + TileHeight + 8f;
    }

    /// <summary>The two antennas a link runs between, as tags.</summary>
    public static float Antennas(string first, string second, float width, float y)
    {
        float x = 0f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, ColoredText.SubtleGrayColor))
        {
            string label = "PhobosRadio_SheetAntennasLabel".Translate().Resolve().ToUpperInvariant();
            float labelWidth = Text.CalcSize(label).x + 8f;
            Widgets.Label(new Rect(x, y, labelWidth, KitRows.PillHeight), label);
            x += labelWidth;
        }
        x += KitRows.Tag(x, y, first) + 4f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, ColoredText.SubtleGrayColor))
            Widgets.Label(new Rect(x, y, 22f, KitRows.PillHeight), "PhobosRadio_SheetAntennasTo".Translate());
        x += 26f;
        if (x < width) KitRows.Tag(x, y, second);
        return y + KitRows.PillHeight + 10f;
    }

    /// <summary>Both directions' budgets as tables side by side; <paramref name="termName"/> renames a term where it means something else (the
    /// world map's ground and distance), null for the sheet's own names.</summary>
    public static float Tables(LinkEvaluation link, string forwardTitle, string reverseTitle, Func<string, string?>? termName, float width, float y)
    {
        float half = (width - 10f) / 2f;
        var budget = link.Budget;
        float left = Table(new Rect(0f, y, half, 0f), budget.Forward, !budget.ReverseLimits, link.Outcome, forwardTitle, termName);
        float right = Table(new Rect(half + 10f, y, half, 0f), budget.Reverse, budget.ReverseLimits, link.Outcome, reverseTitle, termName);
        return Mathf.Max(left, right) + 6f;
    }

    /// <summary>One direction's budget as a table under its own heading, "limits the link" lit on the direction that decides. Returns the y
    /// below it.</summary>
    private static float Table(Rect area, LinkDirection direction, bool limits, LinkOutcome outcome, string title, Func<string, string?>? termName)
    {
        // The largest gain or loss sets the scale of every row's bar.
        double largest = 1.0;
        foreach (LinkTerm term in direction.Terms)
            if (!term.IsLevel && term.Key != LinkDirection.KeyMargin) largest = Math.Max(largest, Math.Abs(term.Value));

        float height = KitRows.SectionHeight + 4f + direction.Terms.Count * RowHeight + 8f;
        Widgets.BeginGroup(new Rect(area.x, area.y, area.width, height));
        try
        {
            float width = area.width;
            float pillWidth = 0f;
            string pill = "PhobosRadio_SheetLimitsPill".Translate();
            if (limits)
                using (new TextBlock(GameFont.Tiny)) pillWidth = Text.CalcSize(pill).x + 16f;
            float y = KitRows.SectionBar(0f, width, null, title, null, pillWidth);
            if (limits) KitRows.Pill(width - pillWidth + 2f, (KitRows.SectionHeight - KitRows.PillHeight) / 2f, pill, BudgetSteps.Needed);
            bool shaded = false;
            foreach (LinkTerm term in direction.Terms)
            {
                if (term.Key == LinkDirection.KeyReceived) Widgets.DrawBoxSolid(new Rect(0f, y, width, 1f), new Color(1f, 1f, 1f, 0.18f));
                var row = new Rect(0f, y, width, RowHeight);
                if (term.Key == LinkDirection.KeyMargin)
                {
                    Color lit = RadioPathView.OutcomeColor(outcome);
                    Widgets.DrawBoxSolid(row, new Color(lit.r, lit.g, lit.b, 0.18f));
                    KitRows.Edge(row, lit);
                }
                else if (shaded) Widgets.DrawAltRect(row);
                shaded = !shaded;
                Widgets.DrawHighlightIfMouseover(row);
                Row(row, term, largest, outcome, termName?.Invoke(term.Key) ?? term.Key.Translate().Resolve());
                y += RowHeight;
            }
        }
        finally { Widgets.EndGroup(); }
        return area.y + height;
    }

    private static void Row(Rect row, LinkTerm term, double largest, LinkOutcome outcome, string label)
    {
        bool margin = term.Key == LinkDirection.KeyMargin;
        bool nothing = !term.IsLevel && Math.Abs(term.Value) < 0.05;
        Color colour = margin ? RadioPathView.OutcomeColor(outcome)
            : term.Key == LinkDirection.KeyNoiseFloor ? BudgetSteps.Floor
            : term.Key == LinkDirection.KeyRequiredSnr ? BudgetSteps.Needed
            : term.IsLevel ? Color.white
            : nothing ? ColoredText.SubtleGrayColor
            : term.Value > 0 ? BudgetSteps.Gain : BudgetSteps.Loss;
        float labelWidth = row.width - BarWidth - ValueWidth - 14f;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, nothing ? ColoredText.SubtleGrayColor : Color.white))
            Widgets.Label(new Rect(row.x + 8f, row.y, labelWidth, row.height), label.Truncate(labelWidth));
        if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, label);
        // A bar for the size of a gain or loss, on the scale of the direction's largest.
        if (!term.IsLevel && !margin && !nothing && term.Key != LinkDirection.KeyRequiredSnr)
        {
            float share = (float)(Math.Abs(term.Value) / largest);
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
        return Note("PhobosRadio_SheetJamming".Translate(Jam(link.JammingAtBDbm).Named("ATSECOND"), Jam(link.JammingAtADbm).Named("ATFIRST")).Resolve(),
            PhobosWidgets.Bad, width, y);
    }

    private static string Jam(double dbm) => double.IsNegativeInfinity(dbm) ? "-" : LinkText.Db(dbm, true);
}
