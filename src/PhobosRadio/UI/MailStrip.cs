using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The radio strip along the bottom of the mail (Radio 0.188.0; docs/development/radio-mail.md, "How it looks"; the owner's pick of 4 Dec 2026): a falling picture of the
/// channel the HF modem is on, the message crossing block by block, and the operator's log. A message crosses in game minutes, so each session is played back over
/// <see cref="PlaySeconds"/> of the player's own time when it happens, and again when its line is clicked. At rest there is only noise.
/// <para>What it shows is what was: the signal is as wide as the modem and as strong over the noise as it was heard, and there is a block for each <see cref="BlockBits"/>.
/// The grain is drawn, as on the Waterfall tab.</para>
/// <para>Cost: only while the mail is open, and for a home with HF's modem. While the game runs, a 96 by 48 picture is sent to the graphics card ten times a second.</para>
/// </summary>
public sealed class MailStrip
{
    public const float High = 84f;
    const int Bins = 96, Rows = 48, LogLines = 3;
    const float SecondsPerRow = 0.1f, PlaySeconds = 4f, FloorUpDb = 5f;
    const double BlockBits = 4000;

    static readonly Color Back = new(0.030f, 0.040f, 0.055f), Frame = new(0.28f, 0.33f, 0.38f), Ink = KitColours.Quiet, Empty = new(1f, 1f, 1f, 0.07f);

    readonly Color32[] pixels = new Color32[Bins * Rows];
    Texture2D? picture;
    float nextRow, played;
    MailSession? playing, newest;
    Map? showing;

    public void Free()
    {
        if (picture != null) Object.Destroy(picture);
        picture = null;
    }

    /// <summary>Whether a home has anything to show on it: a station with HF's modem, or sessions it had with one.</summary>
    public static bool Shown(Map home) => HfMail.Has(home.Parent) || MailSteps.Sessions.Any(session => session.homeId == home.Parent.ID);

    public void Draw(Rect rect, Map home)
    {
        List<MailSession> log = MailSteps.Sessions.Where(session => session.homeId == home.Parent.ID).ToList();
        MailSession? last = log.LastOrDefault();
        if (showing != home || picture == null) Begin(home, last);
        // A new session plays by itself.
        if (last != newest) (newest, playing, played) = (last, last, 0f);
        bool paused = Find.TickManager.Paused;
        if (!paused && Event.current.type == EventType.Repaint)
        {
            if (playing != null && (played += Time.deltaTime) >= PlaySeconds) playing = null;
            if (RealTime.LastRealTime >= nextRow) AddRow(HfMail.Has(home.Parent));
        }
        Widgets.DrawBoxSolid(rect, Back);
        var fall = new Rect(rect.x + 4f, rect.y + 4f, 150f, rect.height - 8f);
        GUI.DrawTexture(fall, picture);
        TooltipHandler.TipRegion(fall, "PhobosRadioSteps_StripFallTip".Translate());
        float log1 = Mathf.Max(300f, rect.width * 0.44f);
        Crossing(new Rect(fall.xMax + 12f, rect.y + 5f, rect.width - 150f - log1 - 34f, rect.height - 10f), home, playing ?? last, playing != null);
        Log(new Rect(rect.xMax - log1 - 6f, rect.y + 5f, log1, rect.height - 10f), log);
        GUI.color = Frame;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
        if (playing != null && Seen.Wants("radio.mail-strip")) Seen.Note("radio.mail-strip", null, MailSteps.LineOf(playing));
    }

    /// <summary>The message as blocks, filled as they cross, and beneath them what it is.</summary>
    void Crossing(Rect rect, Map home, MailSession? session, bool runs)
    {
        Pawn? pawn = MailSteps.OperatorOf(home);
        string state = runs ? (session!.incoming ? "PhobosRadioSteps_StripFrom" : "PhobosRadioSteps_StripTo").Translate(session.place.Named("PLACE")).Resolve()
            : pawn != null ? "PhobosRadioSteps_StripOperator".Translate(pawn.LabelShort.Named("PAWN")).Resolve()
            : HfMail.Has(home.Parent) ? "PhobosRadioSteps_StripRest".Translate().Resolve() : "PhobosRadioSteps_StripNone".Translate().Resolve();
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(rect.x, rect.y - 2f, rect.width, 22f), state.Truncate(rect.width));
        if (session == null) return;
        int blocks = Mathf.Clamp((int)System.Math.Ceiling(session.bits / BlockBits), 4, 60), there = runs ? (int)(Mathf.Clamp01(played / (PlaySeconds * 0.9f)) * blocks) : blocks;
        float gap = 2f, wide = Mathf.Min(16f, (rect.width - gap * (blocks - 1)) / blocks);
        Color colour = RadioMailDefOf.PhobosRadio_ByHF.colour;
        if (!runs) colour = new Color(colour.r, colour.g, colour.b, 0.45f);
        for (int i = 0; i < blocks; i++) Widgets.DrawBoxSolid(new Rect(rect.x + i * (wide + gap), rect.y + 24f, wide, 14f), i < there ? colour : Empty);
        if (runs && there < blocks && played % 0.3f < 0.15f) Widgets.DrawBoxSolid(new Rect(rect.x + there * (wide + gap), rect.y + 24f, wide, 14f), Color.white);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Ink))
            Widgets.Label(new Rect(rect.x, rect.y + 44f, rect.width, 30f), "PhobosRadioSteps_StripFigures".Translate(session.subject.Named("KIND"), RadioData.Size(session.bits).Named("SIZE"),
                (session.band?.label ?? "?").Named("BAND"), RadioData.Speed(session.bps).Named("SPEED"), session.snrDb.ToString("0").Named("DB")).Resolve());
    }

    /// <summary>The last few sessions, the newest first; a click plays one again.</summary>
    void Log(Rect rect, List<MailSession> log)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Ink))
        {
            if (log.Count == 0)
            {
                Widgets.Label(rect, "PhobosRadioSteps_StripNoLog".Translate());
                return;
            }
            float high = rect.height / LogLines;
            for (int i = 0; i < LogLines && i < log.Count; i++)
            {
                MailSession session = log[log.Count - 1 - i];
                var row = new Rect(rect.x, rect.y + i * high, rect.width, high);
                string ago = ((int)(Find.TickManager.TicksAbs - session.at)).ToStringTicksToPeriod(allowSeconds: false, shortForm: true), line = session.remark.Length > 0 ? session.remark : MailSteps.LineOf(session);
                if (session == playing) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.05f));
                Widgets.DrawHighlightIfMouseover(row);
                GUI.color = new Color(Ink.r, Ink.g, Ink.b, 0.65f);
                Widgets.Label(new Rect(row.x + 2f, row.y, 46f, row.height), ago);
                GUI.color = session.remark.Length > 0 ? Color.white : Ink;
                Widgets.Label(new Rect(row.x + 50f, row.y, row.width - 52f, row.height), line.Truncate(row.width - 54f));
                if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, (session.remark.Length > 0 ? session.remark + "\n\n" : "") + MailSteps.LineOf(session) + "\n\n" + "PhobosRadioSteps_StripAgain".Translate().Resolve());
                if (Widgets.ButtonInvisible(row)) (playing, played) = (session, 0f);
            }
        }
    }

    // ---- The falling picture ----

    void Begin(Map home, MailSession? last)
    {
        showing = home;
        (newest, playing) = (last, null);
        picture ??= new Texture2D(Bins, Rows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var dark = (Color32)RadioPalette.At(0f);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = dark;
        for (int i = 0; i < Rows; i++) Row(HfMail.Has(home.Parent));
        Send();
    }

    void AddRow(bool listens)
    {
        nextRow = RealTime.LastRealTime + SecondsPerRow;
        Row(listens);
        Send();
    }

    void Row(bool listens)
    {
        System.Array.Copy(pixels, Bins, pixels, 0, Bins * (Rows - 1));
        ModeDef mode = HfMail.Mode;
        // The picture is a little wider than the modem, so that its two edges show.
        double half = SignalShape.HalfWidthPoints(mode.bandwidthHz, mode.bandwidthHz * 1.6, Bins);
        for (int b = 0; b < Bins; b++)
        {
            float level = listens ? 10f * Mathf.Log10(-Mathf.Log(1f - Random.Range(0.001f, 0.999f)) + 0.05f) : -FloorUpDb;
            if (playing != null) level = Mathf.Max(level, playing.snrDb - (float)SignalShape.DownDb((b - Bins / 2) / half) - Random.Range(0f, 6f));
            pixels[Bins * (Rows - 1) + b] = RadioPalette.At((float)SignalShape.Brightness(level + FloorUpDb));
        }
    }

    void Send()
    {
        picture!.SetPixels32(pixels);
        picture.Apply(false);
    }
}
