using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// What our mail did (Radio 0.281.0; docs/development/radio-mail-answers.md, MA65): on the left what was sent, by kind, and the letters that came unasked; on the right what came
/// of it, by kind of result, with its total; bands between, as <see cref="MailDid"/> sizes them. This season, this year, or all that is kept. Drawn with the kit's bands picture
/// (<see cref="KitBands"/>). Opened from the Sent tab.
/// <para>Cost: its picture is read when it opens and again only when the mail changes or the span is changed.</para>
/// </summary>
public sealed class Window_MailDid : KitPanel
{
    static readonly Color[] SourceColours =
    {
        new(0.55f, 0.80f, 1f), new(0.95f, 0.70f, 0.40f), new(0.60f, 0.90f, 0.55f), new(0.85f, 0.60f, 0.95f),
        new(0.95f, 0.85f, 0.45f), new(0.50f, 0.85f, 0.85f), new(0.95f, 0.55f, 0.65f), new(0.75f, 0.75f, 0.75f),
    };

    readonly Map home;
    MailDidSpan span = MailDidSpan.Season;
    int readVersion = -1;
    MailDidSpan readSpan;
    MailDidPicture? picture;
    readonly List<KitBandBox> left = new(), right = new();
    readonly List<KitBand> bands = new();

    public Window_MailDid(Map home) => this.home = home;

    protected override Vector2 WantedSize => new(900f, 600f);

    protected override string? Title => "PhobosRadioDid_Title".Translate();

    public static void Open(Map home) => KitWindow.Open(new Window_MailDid(home));

    void Read()
    {
        if (picture != null && readVersion == PhobosMail.Version && readSpan == span) return;
        (readVersion, readSpan) = (PhobosMail.Version, span);
        picture = MailDid.Read(MailDid.From(span, Find.TickManager.TicksAbs, MailPaper.LongitudeOf(home.Tile)));
        left.Clear();
        right.Clear();
        bands.Clear();
        for (int i = 0; i < picture.Sources.Count; i++)
        {
            MailDidSource source = picture.Sources[i];
            string results = "PhobosRadioDid_Results".Translate(source.Results.Named("COUNT")).Resolve();
            left.Add(new KitBandBox(source.Label, results, source.Unasked ? new Color(0.75f, 0.75f, 0.75f) : SourceColours[i % SourceColours.Length],
                (source.Unasked ? "PhobosRadioDid_UnaskedTip" : "PhobosRadioDid_SourceTip").Translate(source.Label.Named("WHAT"), source.Results.Named("COUNT")).Resolve()));
        }
        foreach (MailDidOutcome outcome in picture.Outcomes)
        {
            string total = Total(outcome.Amount, outcome.Days);
            right.Add(new KitBandBox(outcome.Kind.LabelCap, total, outcome.Kind.colour,
                "PhobosRadioDid_OutcomeTip".Translate(outcome.Kind.LabelCap.Named("KIND"), outcome.Results.Named("COUNT"), total.Named("TOTAL")).Resolve()));
        }
        foreach (MailDidBand band in picture.Bands)
            bands.Add(new KitBand(band.Source, band.Outcome, band.Size,
                "PhobosRadioDid_BandTip".Translate(picture.Sources[band.Source].Label.Named("WHAT"), picture.Outcomes[band.Outcome].Kind.LabelCap.Named("KIND"),
                    band.Results.Named("COUNT"), Total(band.Amount, 0).Named("TOTAL")).Resolve()));
        if (bands.Count > 0 && Seen.Wants("radio.mail-did", null, span.ToString()))
            Seen.Note("radio.mail-did", null, left.Count + " kinds sent, " + right.Count + " kinds of result", span.ToString());
    }

    static string Total(double amount, double days)
    {
        string signed = (amount >= 0 ? "+" : "") + (System.Math.Abs(amount) >= 10 ? amount.ToString("N0") : amount.ToString("0.#"));
        return days > 0 ? "PhobosRadioDid_TotalDays".Translate(signed.Named("AMOUNT"), ((int)System.Math.Round(days)).Named("DAYS")).Resolve() : signed;
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        Read();
        var head = new Rect(body.x, body.y, body.width, 24f);
        float x = head.x;
        foreach (MailDidSpan each in new[] { MailDidSpan.Season, MailDidSpan.Year, MailDidSpan.All })
        {
            if (KitRows.Toggle(new Rect(x, head.y, 110f, head.height), ("PhobosRadioDid_Span" + each).Translate().Resolve(), span == each)) span = each;
            x += 116f;
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
            Widgets.Label(new Rect(x + 8f, head.y, head.xMax - x - 8f, head.height), "PhobosRadioDid_HowRead".Translate().Resolve().Truncate(head.xMax - x - 8f));
        TooltipHandler.TipRegion(new Rect(x + 8f, head.y, head.xMax - x - 8f, head.height), "PhobosRadioDid_HowReadTip".Translate());
        var area = new Rect(body.x, head.yMax + 8f, body.width, body.yMax - head.yMax - 8f);
        if (bands.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, KitColours.Quiet)) Widgets.Label(area.ContractedBy(40f), "PhobosRadioDid_None".Translate());
            return;
        }
        KitBands.Draw(area, left, right, bands);
    }
}
