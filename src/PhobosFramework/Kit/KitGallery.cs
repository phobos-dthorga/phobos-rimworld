using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>One piece of the UI kit as the gallery shows it: a sample drawn by the kit's own calls.</summary>
/// <param name="Key">The piece's name, also its picture's file name (docs/modding/images/kit/KEY.png).</param>
/// <param name="LabelKey">The language key of its heading.</param>
/// <param name="Height">How tall its sample is.</param>
/// <param name="Draw">Draws the sample in a rect whose corner is (0, 0).</param>
public readonly record struct KitGalleryPiece(string Key, string LabelKey, float Height, Action<Rect> Draw);

/// <summary>
/// The UI kit's pieces, each drawn as a sample (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md, the owner's card "a gallery
/// window"). The gallery window shows them all, and the picture run (<see cref="KitPictures"/>) saves each as a picture for the modders'
/// guide, so what the guide shows is what the kit draws. Every sample uses only the kit's public calls: a modder can copy one as it is.
/// </summary>
public static class KitGallery
{
    /// <summary>How wide every sample is drawn.</summary>
    public const float Width = 520f;

    const float RowHeight = 28f;

    static readonly KitView[] Views =
    {
        new("plain", "PhobosKit_SampleViewPlain"),
        new("operator", "PhobosKit_SampleViewOperator"),
        new("engineer", "PhobosKit_SampleViewEngineer"),
    };

    static readonly List<KitGalleryPiece> pieces = new()
    {
        new("palette", "PhobosKit_PiecePalette", 64f, Palette),
        new("text", "PhobosKit_PieceText", 112f, Words),
        new("rows", "PhobosKit_PieceRows", 26f + 4f * RowHeight, Rows),
        new("buttons", "PhobosKit_PieceButtons", 2f * RowHeight + 50f, Buttons),
        new("views", "PhobosKit_PieceViews", KitViews.Height, ViewStrip),
        new("tiles", "PhobosKit_PieceTiles", KitTiles.HeightOf(4, 4), Tiles),
        new("meters", "PhobosKit_PieceMeters", 84f, Meters),
        new("icons", "PhobosKit_PieceIcons", 72f, Icons),
        // Slice 15 of the 6 Dec 2026 round (GAT11): the first picture piece.
        new("timestrip", "PhobosKit_PieceTimeStrip", 2f * KitTimeStrip.Height + 40f, TimeStrip),
        // Slice 14 of the 6 Dec 2026 round (GAT11): the spectrum strip and the waterfall, first for the jammer console.
        new("spectrum", "PhobosKit_PieceSpectrum", KitSpectrum.Height, Spectrum),
        new("waterfall", "PhobosKit_PieceWaterfall", 120f, Waterfall),
        // Round two of the setup wizard (10 Dec 2026): its step list and its answers, for any window worked through in order.
        new("steps", "PhobosKit_PieceSteps", 4f * (KitSteps.RowHeight + 2f), Steps),
        // Launch control's lc-s10 (Framework 0.869.0): steps that show their answers, with Back and Next; and a picture's key.
        new("stepanswers", "PhobosKit_PieceStepAnswers", 4f * (KitSteps.RowHeight + 2f) + 40f + KitSteps.FootHeight, StepAnswers),
        new("key", "PhobosKit_PieceKey", 3f * KitKey.LineHeight, Key),
        new("choices", "PhobosKit_PieceChoices", 200f, Choices),
        // Launch control's lc-s3 (Framework 0.844.0): the mail's map, for any window.
        new("map", "PhobosKit_PieceMap", KitGalleryMap.Height, KitGalleryMap.Draw),
        // Launch control's kit pieces (slice lc-s4.1, 21 Dec 2026), for any board of machines; their samples are in KitGalleryBoards.
        new("padboard", "PhobosKit_PiecePadBoard", KitGalleryBoards.BoardHeight, KitGalleryBoards.Board),
        new("lamps", "PhobosKit_PieceLamps", KitGalleryBoards.LampsHeight, KitGalleryBoards.Lamps),
        new("timelanes", "PhobosKit_PieceTimeLanes", KitGalleryBoards.LanesHeight, KitGalleryBoards.Lanes),
        new("countdown", "PhobosKit_PieceCountdown", KitGalleryBoards.CountdownHeight, KitGalleryBoards.Countdown),
        new("edgepanel", "PhobosKit_PieceEdgePanel", KitGalleryBoards.EdgeHeight, KitGalleryBoards.Edge),
        // One machine's screen (Framework 0.910.0), first its parts window and its tab; their samples are in KitGalleryMachines.
        new("dials", "PhobosKit_PieceDials", KitGalleryMachines.DialsHeight, KitGalleryMachines.Dials),
        new("slots", "PhobosKit_PieceSlots", KitGalleryMachines.SlotsHeight, KitGalleryMachines.Slots),
        new("stage", "PhobosKit_PieceStage", KitGalleryMachines.StageHeight, KitGalleryMachines.Stage),
        new("banner", "PhobosKit_PieceBanner", KitGalleryMachines.BannersHeight, KitGalleryMachines.Banners),
        new("trace", "PhobosKit_PieceTrace", KitGalleryMachines.TraceHeight, KitGalleryMachines.Trace),
        // Offers read against each other (Framework 0.925.0), first an aircraft's two sellers.
        new("offers", "PhobosKit_PieceOffers", 330f, Offers),
    };

    /// <summary>Every piece, in the gallery's order.</summary>
    public static IReadOnlyList<KitGalleryPiece> Pieces => pieces;

    /// <summary>Draws <paramref name="piece"/> in <paramref name="rect"/>, from its own corner.</summary>
    public static void DrawPiece(Rect rect, KitGalleryPiece piece)
    {
        Widgets.BeginGroup(rect);
        try
        {
            piece.Draw(new Rect(0f, 0f, rect.width, rect.height));
        }
        finally
        {
            Widgets.EndGroup();
        }
    }

    static void Palette(Rect rect)
    {
        (Color colour, string key)[] swatches =
        {
            (KitColours.Quiet, "PhobosKit_ColourQuiet"), (KitColours.Dim, "PhobosKit_ColourDim"), (KitColours.Good, "PhobosKit_ColourGood"),
            (KitColours.Caution, "PhobosKit_ColourCaution"), (KitColours.Bad, "PhobosKit_ColourBad"),
            (KitColours.Planned, "PhobosKit_ColourPlanned"),
        };
        float wide = rect.width / swatches.Length;
        for (int i = 0; i < swatches.Length; i++)
        {
            var cell = new Rect(rect.x + i * wide, rect.y, wide - 6f, 36f);
            Widgets.DrawBoxSolid(cell, swatches[i].colour);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, swatches[i].colour))
                Widgets.Label(new Rect(cell.x, cell.yMax + 4f, cell.width, 20f), swatches[i].key.Translate());
        }
    }

    static void Words(Rect rect)
    {
        Rect under = KitText.Title(rect, "PhobosKit_SampleTitle".Translate());
        float y = under.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 40f), "PhobosKit_SampleQuiet".Translate()) + 4f;
        KitText.Empty(new Rect(rect.x, y, rect.width, 30f), "PhobosKit_SampleEmpty".Translate());
    }

    static void Offers(Rect rect)
    {
        KitOffer[] offers =
        {
            new("PhobosKit_SampleOfferA".Translate())
            {
                Who = "PhobosKit_SampleOfferWho".Translate(),
                Lines = new KitOfferLine[]
                {
                    new("PhobosKit_SampleOfferPrice".Translate(), "PhobosKit_SampleOfferSilver".Translate(18000.ToString("N0").Named("SILVER")), Strong: true),
                    new("PhobosKit_SampleOfferNow".Translate(), "PhobosKit_SampleOfferSilver".Translate(9000.ToString("N0").Named("SILVER"))),
                    new("PhobosKit_SampleOfferFlown".Translate(), "PhobosKit_SampleOfferHours".Translate()),
                },
                Words = "PhobosKit_SampleOfferWords".Translate(), Button = "PhobosKit_SampleOfferTake".Translate(), Refused = "PhobosKit_SampleOfferRefused".Translate(),
            },
            new("PhobosKit_SampleOfferB".Translate()) { Words = "PhobosKit_SampleOfferNone".Translate() },
        };
        // A real screen acts on the place that comes back.
        KitOffers.Draw(rect, offers);
    }

    static void Rows(Rect rect)
    {
        float y = KitRows.SectionBar(rect.y, rect.width, null, "PhobosKit_SampleSection".Translate(), "4");
        for (int i = 0; i < 4; i++)
        {
            var row = new Rect(rect.x, y, rect.width, RowHeight);
            KitRows.Row(row, i, selected: i == 1);
            if (i == 2) KitRows.Edge(row, KitColours.Caution);
            using (new TextBlock(TextAnchor.MiddleLeft))
                Widgets.Label(new Rect(row.x + 10f, row.y, 220f, row.height), "PhobosKit_SampleRow".Translate((i + 1).Named("NUMBER")));
            float x = row.x + 240f;
            x += KitRows.Pill(x, row.y + (RowHeight - KitRows.PillHeight) / 2f, "PhobosKit_SamplePill".Translate(), i == 3 ? KitColours.Bad : KitColours.Good) + 6f;
            KitRows.Tag(x, row.y + (RowHeight - KitRows.PillHeight) / 2f, "PhobosKit_SampleTag".Translate());
            y += RowHeight;
        }
    }

    // The part of a row its name takes; its button and the reason stand in the rest.
    const float RowNameWidth = 90f;

    static void Buttons(Rect rect)
    {
        var row = new Rect(rect.x, rect.y, rect.width, RowHeight);
        KitRows.Row(row, 0);
        using (new TextBlock(TextAnchor.MiddleLeft)) Widgets.Label(new Rect(row.x + 10f, row.y, RowNameWidth - 10f, row.height), "PhobosKit_SampleRow".Translate(1.Named("NUMBER")));
        KitButtons.ActInRow(row.RightPartPixels(row.width - RowNameWidth), 110f, "PhobosKit_SampleAct".Translate(), null);
        row.y += RowHeight;
        KitRows.Row(row, 1);
        using (new TextBlock(TextAnchor.MiddleLeft)) Widgets.Label(new Rect(row.x + 10f, row.y, RowNameWidth - 10f, row.height), "PhobosKit_SampleRow".Translate(2.Named("NUMBER")));
        KitButtons.ActInRow(row.RightPartPixels(row.width - RowNameWidth), 110f, "PhobosKit_SampleAct".Translate(), "PhobosKit_SampleRefused".Translate());
        var button = new Rect(rect.x, row.yMax + 10f, 160f, 32f);
        KitButtons.Act(button, "PhobosKit_SampleAct".Translate(), "PhobosKit_SampleRefused".Translate());
        KitButtons.Reason(new Rect(button.xMax + KitButtons.ReasonGap, button.y, rect.width - button.width - KitButtons.ReasonGap, button.height),
            "PhobosKit_SampleRefused".Translate());
    }

    static void ViewStrip(Rect rect) => KitViews.Strip(rect, "kit-gallery", TranslatedViews());

    static IReadOnlyList<KitView> TranslatedViews()
    {
        var views = new KitView[Views.Length];
        for (int i = 0; i < Views.Length; i++) views[i] = Views[i] with { Label = Views[i].Label.Translate() };
        return views;
    }

    static void Tiles(Rect rect) => KitTiles.Grid(rect, new KitTile[]
    {
        new("PhobosKit_SampleTileReach".Translate(), "PhobosKit_SampleTileReachValue".Translate(), KitColours.Good),
        new("PhobosKit_SampleTileSpare".Translate(), "PhobosKit_SampleTileSpareValue".Translate(), KitColours.Caution),
        new("PhobosKit_SampleTileLoad".Translate(), "PhobosKit_SampleTileLoadValue".Translate(), KitColours.Bad),
        new("PhobosKit_SampleTileCrew".Translate(), "PhobosKit_SampleTileCrewValue".Translate(), Color.white),
    }, 4);

    static void Meters(Rect rect)
    {
        KitRows.SegmentMeter(new Rect(rect.x, rect.y, 200f, 16f), 7, 10, 8, KitColours.Good, KitColours.Caution, KitColours.Dim);
        KitRows.ThinBar(new Rect(rect.x, rect.y + 26f, 200f, 6f), 0.6f, KitColours.Good);
        KitRows.Toggle(new Rect(rect.x, rect.y + 44f, 110f, 26f), "PhobosKit_SampleToggleOn".Translate(), true);
        KitRows.Toggle(new Rect(rect.x + 116f, rect.y + 44f, 110f, 26f), "PhobosKit_SampleToggleOff".Translate(), false);
        KitRows.Switch(new Rect(rect.x + 240f, rect.y + 44f, 110f, 26f), "PhobosKit_SampleSwitch".Translate(), true);
    }

    static void TimeStrip(Rect rect)
    {
        var first = new[] { new KitSpan(0.05f, 0.2f, KitColours.Good), new KitSpan(0.55f, 0.7f, KitColours.Good) };
        var both = new[] { new KitSpan(0.05f, 0.2f, KitColours.Good), new KitSpan(0.55f, 0.7f, KitColours.Good), new KitSpan(0.3f, 0.45f, KitColours.Caution) };
        KitTimeStrip.Draw(new Rect(rect.x, rect.y, 360f, KitTimeStrip.Height), both, 0.25f, 4, markGaps: true);
        KitTimeStrip.Draw(new Rect(rect.x, rect.y + KitTimeStrip.Height + 6f, 360f, KitTimeStrip.Height), first, 0.25f);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
            Widgets.Label(new Rect(rect.x, rect.y + 2f * KitTimeStrip.Height + 14f, rect.width, 24f),
                "PhobosKit_SampleTimeStrip".Translate(KitTimeStrip.Covered(both).ToStringPercent().Named("COVERED"), KitTimeStrip.LongestGap(both).ToStringPercent().Named("GAP")));
    }

    static List<KitSpectrumPanel>? spectrumSample;
    static KitWaterfall? waterfallSample;

    static void Spectrum(Rect rect)
    {
        if (spectrumSample == null)
        {
            spectrumSample = new List<KitSpectrumPanel>();
            string[] labels = { "PhobosKit_SampleBandA", "PhobosKit_SampleBandB", "PhobosKit_SampleBandC", "PhobosKit_SampleBandD" };
            for (int i = 0; i < labels.Length; i++) spectrumSample.Add(new KitSpectrumPanel { Label = labels[i].Translate() });
            spectrumSample[0].Peaks.Add(new KitPeak(0.3f, 0.7f, KitColours.Good));
            spectrumSample[0].Peaks.Add(new KitPeak(0.7f, 0.45f, KitColours.Bad));
            spectrumSample[1].Bars.Add(new KitBar(0f, 1f, KitColours.Bad, 0.3f));
            spectrumSample[1].Peaks.Add(new KitPeak(0.5f, 0.2f, KitColours.Good));
            spectrumSample[1].Floor = 0.55f;
            spectrumSample[2].Bars.Add(new KitBar(0.4f, 0.6f, KitColours.Caution, 0.9f));
            spectrumSample[3].Peaks.Add(new KitPeak(0.2f, 0.85f, KitColours.Quiet));
        }
        KitSpectrum.Draw(new Rect(rect.x, rect.y, 400f, KitSpectrum.Height), spectrumSample, 1);
    }

    static void Waterfall(Rect rect)
    {
        if (waterfallSample == null)
        {
            // A fixed sample: grain, a steady signal, one that hops as a staircase, and a band of noise near the top.
            waterfallSample = new KitWaterfall(128, 60);
            var rand = new System.Random(14);
            var row = new float[128];
            for (int r = 0; r < 60; r++)
            {
                for (int i = 0; i < row.Length; i++) row[i] = (float)rand.NextDouble() * 0.2f;
                for (int i = 20; i < 24; i++) row[i] = 0.75f;
                int hop = 60 + (r / 12) * 12 % 50;
                for (int i = hop; i < hop + 3; i++) row[i] = 0.9f;
                if (r > 45) for (int i = 90; i < 126; i++) row[i] = 0.55f + (float)rand.NextDouble() * 0.2f;
                waterfallSample.Push(row);
            }
        }
        waterfallSample.Draw(new Rect(rect.x, rect.y, 400f, 120f));
    }

    static void Icons(Rect rect)
    {
        GUI.DrawTexture(new Rect(rect.x, rect.y, 64f, 64f), KitIcons.Missing);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, KitColours.Quiet))
            Widgets.Label(new Rect(rect.x + 76f, rect.y, rect.width - 76f, 64f), "PhobosKit_SampleMissing".Translate());
    }

    static readonly KitScroll stepsSample = new();

    static void Steps(Rect rect)
    {
        var labels = new List<string>();
        for (int i = 1; i <= 4; i++) labels.Add("PhobosKit_SampleStep".Translate(i.Named("NUMBER")));
        KitSteps.List(new Rect(rect.x, rect.y, 220f, rect.height), labels, 1, stepsSample);
    }

    static readonly KitScroll answersSample = new();
    static int answerStep = 1;

    static void StepAnswers(Rect rect)
    {
        var steps = new KitStep[4];
        for (int i = 0; i < steps.Length; i++)
            steps[i] = new KitStep("PhobosKit_SampleStep".Translate((i + 1).Named("NUMBER")), i < 2 ? "PhobosKit_SampleAnswer".Translate().Resolve() : null);
        float list = rect.height - KitSteps.FootHeight - 6f;
        int clicked = KitSteps.List(new Rect(rect.x, rect.y, 220f, list), steps, answerStep, answersSample);
        int to = KitSteps.BackNext(new Rect(rect.x, rect.y + list + 6f, rect.width, KitSteps.FootHeight), answerStep, steps.Length,
            answerStep == 2 ? "PhobosKit_SampleRefused".Translate().Resolve() : null);
        if (clicked >= 0 || to >= 0) answerStep = clicked >= 0 ? clicked : to;
    }

    static void Key(Rect rect)
    {
        var entries = new[]
        {
            new KitKeyEntry(KitColours.Good, "PhobosKit_SampleLaneCover".Translate().Resolve()),
            new KitKeyEntry(KitColours.Caution, "PhobosKit_SampleLaneHolds".Translate().Resolve(), KitKeyShape.Line),
            new KitKeyEntry(Color.white, "PhobosKit_SampleLaneMissions".Translate().Resolve(), KitKeyShape.Mark),
            // A kind told by its shape and letter as well as its colour.
            new KitKeyEntry(KitColours.Good, "PhobosKit_SampleTruck".Translate().Resolve()) { Face = new KindMarkFace(KindShape.Hexagon, false, "T") },
            new KitKeyEntry(KitColours.Caution, "PhobosKit_SampleTrailer".Translate().Resolve()) { Face = new KindMarkFace(KindShape.Square, true, "R") },
        };
        float used = KitKey.Draw(rect, entries);
        // The one-line form, in too little room: the rest is counted, and the whole key is in its tip.
        KitKey.Line(new Rect(rect.x, rect.y + used + 6f, 150f, KitKey.LineHeight), entries);
    }

    static int chosenSample;

    static void Choices(Rect rect)
    {
        float y = rect.y;
        for (int i = 0; i < 2; i++)
        {
            string text = "PhobosKit_SampleChoiceText".Translate();
            float height = KitChoice.HeightOf(rect.width, text);
            var marks = i == 0 ? new List<KitMark> { new("PhobosKit_SampleMark".Translate(), KitColours.Good) } : null;
            if (KitChoice.Card(new Rect(rect.x, y, rect.width, height), "PhobosKit_SampleChoice".Translate((i + 1).Named("NUMBER")), text, chosenSample == i, marks))
                chosenSample = i;
            y += height + 6f;
        }
        var labels = new List<string>();
        for (int i = 3; i <= 6; i++) labels.Add("PhobosKit_SampleChoice".Translate(i.Named("NUMBER")));
        int picked = KitChoice.Strip(new Rect(rect.x, y, rect.width, KitChoice.StripHeight(rect.width, labels)), labels, chosenSample - 2);
        if (picked >= 0) chosenSample = picked + 2;
    }
}
