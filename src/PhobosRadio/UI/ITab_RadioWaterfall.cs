using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The waterfall (Radio 0.6.0, the radio visuals record's RV3), a tab on the radio terminal, as a software radio shows its band:
/// across is the band, down is time with the newest at the top, and brightness is strength at the antenna. Above it, the band as it
/// is now, with the line a voice signal needs.
/// <para>
/// <b>Radio 0.145.0, the new look</b> (the owner, 3 Dec 2026; docs/development/radio-visuals.md, "The Waterfall tab's new look"): the station's
/// front panel, with the noise it hears on an S-meter; the band as a filled, glowing curve with a trace of its recent peaks and a ruled scale;
/// the channels marked through both pictures, each ending in a plate in its use's colour, as on the Net tab; and a key to the colours.
/// </para>
/// <para>
/// <b>Honest where it can be:</b> each radio's streak is its real received level at the station (the forward direction of its
/// link), shown only while it sends, as wide as its mode (<see cref="SignalShape"/>), on the channel the ledger gives it; the speckle is
/// the station's real noise floor, with random grain. Presentation only: it reads <see cref="StationBand"/>.
/// </para>
/// <para>
/// <b>Cost:</b> only while the tab is open and the game runs: one new row a tenth of a second, a 256 by 128 and a 256 by 96 picture sent to the
/// graphics card. The curve is painted into its picture with the row, where it was 255 lines drawn each frame. Untested assumption: a picture
/// written this way works under RimWorld 1.7's Unity.
/// </para>
/// </summary>
public class ITab_RadioWaterfall : StationTab
{
    private const string GuardKey = "The radio's Waterfall tab";
    private const int Bins = 256;
    private const int Rows = 128;
    private const int CurveRows = 96;
    private const float SecondsPerRow = 0.1f;
    /// <summary>The least span of the curve's scale, in dB, above its lowest level.</summary>
    private const float SpanDb = 60f;
    /// <summary>How far under the noise floor both pictures begin, in dB.</summary>
    private const float UnderFloorDb = 5f;
    /// <summary>How fast the trace of recent peaks sinks, in dB a row (10 rows a second).</summary>
    private const float PeakFallDb = 0.8f;
    /// <summary>How uneven a signal is from point to point, in dB, as speech is.</summary>
    private const float SpeechDb = 7f;
    /// <summary>How fast a talker's loudness changes, a row to the next (about two syllables a second).</summary>
    private const float SpeechPerRow = 0.43f;

    private const float CurveHeight = 92f;
    private const float PlateHeight = 22f;
    private const float KeyHeight = 18f;

    private static readonly Color Back = new(0.03f, 0.04f, 0.06f);
    private static readonly Color Trace = new(0.44f, 0.36f, 0.42f);
    private static readonly Color Ink = new(0.62f, 0.66f, 0.72f);
    private static readonly Color NeededInk = new(0.44f, 0.83f, 0.88f);
    private static readonly Color MeterOff = new(0.20f, 0.17f, 0.12f);

    private static Texture2D? key;

    private Texture2D? picture;
    private Texture2D? curve;
    private readonly Color32[] pixels = new Color32[Bins * Rows];
    private readonly Color32[] curvePixels = new Color32[Bins * CurveRows];
    private readonly Color32[] fill = new Color32[CurveRows];
    private readonly float[] latest = new float[Bins];
    private readonly float[] peaks = new float[Bins];
    private Thing? showing;
    private float nextRow;
    private int rowsMade;
    /// <summary>The level at the curve's top, in dBm: it follows the strongest signal, so a near radio does not run off the top.</summary>
    private float topDbm;

    public ITab_RadioWaterfall() : base(540f, "PhobosRadio_TabWaterfall") { }

    private CompRadio? Station => SelThing?.TryGetComp<CompRadio>() is { Props.isStation: true } radio ? radio : null;

    /// <summary>Always on a software radio's station; on any other only while the desk waterfall setting is on (Radio 0.6.0).</summary>
    public override bool IsVisible => Station is { } station && (station.Props.waterfallBuiltIn || RadioMod.Settings.deskWaterfall);

    protected override void FillTab()
    {
        if (Station is not { parent.Spawned: true } station) return;
        var outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(10f);
        if (UiGuard.Resting(GuardKey))
        {
            UiGuard.Fallback(outer);
            return;
        }
        Widgets.BeginGroup(outer);
        try
        {
            Draw(station, outer.width, outer.height);
        }
        catch (System.Exception e) { UiGuard.Report(GuardKey, e); }
        finally
        {
            Widgets.EndGroup();
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }
    }

    private void Draw(CompRadio station, float width, float height)
    {
        RadioNet net = RadioNet.For(station.parent.Map);
        BandView band = StationBand.Of(station);
        if (showing != station.parent || picture == null || curve == null) Start(station, band);
        bool paused = Find.TickManager.Paused;
        if (band.Page.Works && !paused && RealTime.LastRealTime >= nextRow)
        {
            nextRow = RealTime.LastRealTime + SecondsPerRow;
            AddRow(station, net, band);
        }

        float y = FrontPanel(station, net, band, width);
        if (!band.Page.Works)
        {
            LinkSheetView.Note("PhobosRadio_StationWaitingPower".Translate(), PhobosWidgets.Bad, width, y);
            return;
        }
        var top = new Rect(0f, y, width, CurveHeight);
        var fall = new Rect(0f, top.yMax + 1f, width, Mathf.Max(40f, height - top.yMax - 1f - PlateHeight - KeyHeight - 6f));
        var plates = new Rect(0f, fall.yMax + 2f, width, PlateHeight);
        DrawCurve(top, band);
        DrawFall(fall, band, paused);
        Plates(plates, station, net, band, top, fall);
        Key(new Rect(0f, plates.yMax + 4f, width, KeyHeight));

        string depth = RadioMod.Settings.displayMode.ToString();
        if (Seen.Wants("radio.waterfall-look", station.parent, depth))
            Seen.Note("radio.waterfall-look", station.parent, band.Signals.Count + " radios on " + band.Channels + " channels", depth);
    }

    // ---------- the pictures' own work ----------

    private void Start(CompRadio station, BandView band)
    {
        showing = station.parent;
        picture ??= new Texture2D(Bins, Rows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        curve ??= new Texture2D(Bins, CurveRows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var dark = (Color32)RadioPalette.At(0f);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = dark;
        nextRow = 0f;
        // The curve and its peaks start from this station's own floor (fault-read 25 Nov 2026, F7: opened while paused, or on another station,
        // they had sat at the top until a row was added).
        for (int b = 0; b < Bins; b++) latest[b] = peaks[b] = band.FloorDbm;
        topDbm = band.FloorDbm - UnderFloorDb + SpanDb;
        PaintCurve(band);
        Send();
    }

    /// <summary>One new row at the top: grain about the floor, and each sending radio's signal.</summary>
    private void AddRow(CompRadio station, RadioNet net, BandView band)
    {
        System.Array.Copy(pixels, Bins, pixels, 0, Bins * (Rows - 1));
        rowsMade++;
        for (int b = 0; b < Bins; b++)
        {
            // Noise power is exponentially spread; in dB its grain sits a few dB about the floor.
            latest[b] = band.FloorDbm + 10f * Mathf.Log10(-Mathf.Log(1f - Random.Range(0.001f, 0.999f)) + 0.05f);
        }
        float strongest = band.FloorDbm - UnderFloorDb + SpanDb;
        foreach (BandSignal signal in band.Signals)
        {
            // Only the radio taking its turn on its channel now (the channel ledger).
            if (!NetRoster.Speaking(station.parent, net, signal.Row)) continue;
            AddSignal(signal, band.BandHz);
            strongest = Mathf.Max(strongest, signal.ReceivedDbm + 6f);
            if (Seen.Wants("radio.waterfall-streak", station.parent))
                Seen.Note("radio.waterfall-streak", station.parent, signal.Row.Name + " at " + signal.ReceivedDbm.ToString("0") + " dBm");
        }
        // Up at once for a strong signal, and slowly back down after it.
        topDbm = Mathf.Max(strongest, topDbm - 0.5f);
        int newest = Bins * (Rows - 1);
        for (int b = 0; b < Bins; b++)
        {
            pixels[newest + b] = Glow(latest[b] - (band.FloorDbm - UnderFloorDb));
            peaks[b] = Mathf.Max(latest[b], peaks[b] - PeakFallDb);
        }
        PaintCurve(band);
        Send();
    }

    /// <summary>A sending radio's level over the band: as wide as its mode, uneven from point to point.</summary>
    private void AddSignal(BandSignal signal, double bandHz)
    {
        // The talker's words, as a smooth run of louder and softer of its own for each radio: a look only, from no dice the game uses.
        float loudness = Mathf.Clamp01(Mathf.PerlinNoise(rowsMade * SpeechPerRow, signal.Row.Radio.thingIDNumber % 997 + 0.5f) * 1.5f - 0.25f);
        (double wide, double down) = SignalShape.Spoken(loudness);
        double half = SignalShape.HalfWidthPoints(signal.BandwidthHz * wide, bandHz, Bins);
        int reach = SignalShape.ReachPoints(half);
        int middle = Mathf.RoundToInt(Bins * signal.Centre);
        for (int at = Mathf.Max(0, middle - reach); at <= Mathf.Min(Bins - 1, middle + reach); at++)
        {
            float level = signal.ReceivedDbm - (float)(down + SignalShape.DownDb((at - middle) / half)) - Random.Range(0f, SpeechDb);
            if (level > latest[at]) latest[at] = level;
        }
    }

    /// <summary>The curve's picture: each point filled from the bottom up to its level in the waterfall's own colours, its top lit, and its recent
    /// peak as a dim trace.</summary>
    private void PaintCurve(BandView band)
    {
        float bottom = band.FloorDbm - UnderFloorDb;
        float span = Mathf.Max(SpanDb, topDbm - bottom);
        float perRow = span / (CurveRows - 1f);
        for (int r = 0; r < CurveRows; r++) fill[r] = Color.Lerp(Back, Glow(r * perRow), 0.62f);
        Color32 back = Back, trace = Trace;
        int lastLevel = RowOf(latest[0], bottom, span), lastPeak = RowOf(peaks[0], bottom, span);
        for (int b = 0; b < Bins; b++)
        {
            int level = RowOf(latest[b], bottom, span), peak = RowOf(peaks[b], bottom, span);
            for (int r = 0; r < CurveRows; r++) curvePixels[r * Bins + b] = r <= level ? fill[r] : back;
            // Each line runs on from the point before it, so that it is one line and not a row of dots.
            for (int r = Mathf.Max(level + 1, Mathf.Min(peak, lastPeak)); r <= Mathf.Max(peak, lastPeak); r++) curvePixels[r * Bins + b] = trace;
            Color32 lit = RadioPalette.At(Mathf.Max(0.68f, (float)SignalShape.Brightness(level * perRow)));
            for (int r = Mathf.Min(level, lastLevel); r <= Mathf.Max(level, lastLevel); r++) curvePixels[r * Bins + b] = lit;
            lastLevel = level;
            lastPeak = peak;
        }
    }

    /// <summary>A level's colour in both pictures, this many dB over their lowest.</summary>
    private static Color Glow(float dbUp) => RadioPalette.At((float)SignalShape.Brightness(dbUp));

    private static int RowOf(float dbm, float bottom, float span) => Mathf.Clamp(Mathf.RoundToInt((dbm - bottom) / span * (CurveRows - 1)), 0, CurveRows - 1);

    private void Send()
    {
        picture!.SetPixels32(pixels);
        picture.Apply(false);
        curve!.SetPixels32(curvePixels);
        curve.Apply(false);
    }

    // ---------- the front panel ----------

    /// <summary>The station's front panel: its callsign, who is sending, its bands, the noise it hears on an S-meter, and the on-air lamp.</summary>
    private static float FrontPanel(CompRadio station, RadioNet net, BandView band, float width)
    {
        var panel = new Rect(0f, 0f, width, 2f * StationPanel.Margin + StationPanel.LcdHeight);
        StationPanel.Plate(panel);
        string call = QslCalls.Home(station.parent.Map.Tile);
        bool onAir = band.Page.Works && net.StationKeyed(station.parent);
        StationChannels channels = band.Page.Channels;
        Rect lcd = StationPanel.Display(panel, call.Length > 0 ? call : station.parent.LabelShortCap, Sending(station, net, band, onAir),
            // Every band the station has (fault-read 25 Nov 2026, F7: it named the first only).
            string.Join(", ", station.Bands.Select(b => b.LabelCap.ToString())),
            band.Page.Works ? "PhobosRadioNet_ChannelsCount".Translate(channels.InUse.Named("INUSE"), channels.Channels.Named("CHANNELS")) : "");
        Rect line = StationPanel.DisplayLine(lcd);
        if (band.Page.Works) Noise(line, band);
        StationPanel.Lamp(line, "PhobosRadioNet_OnAir".Translate(), onAir, StationPanel.OnAir, "PhobosRadioNet_OnAirTip".Translate());
        return panel.yMax + 6f;
    }

    /// <summary>Who is sending, or how many are, or that the station listens.</summary>
    private static string Sending(CompRadio station, RadioNet net, BandView band, bool onAir)
    {
        if (!band.Page.Works) return "PhobosRadioNet_PanelOff".Translate();
        string? who = null;
        int count = 0;
        foreach (BandSignal signal in band.Signals)
        {
            if (!NetRoster.Speaking(station.parent, net, signal.Row)) continue;
            who ??= signal.Row.Name;
            count++;
        }
        if (count > 1) return "PhobosRadioFall_SendingMany".Translate(count.Named("COUNT"));
        if (who == null) return onAir ? "PhobosRadioFall_SendingHere".Translate() : "PhobosRadioFall_Listening".Translate();
        using (new TextBlock(GameFont.Medium)) return who.Truncate(200f);
    }

    /// <summary>The noise the station hears, as its own S-meter would show it: less is better.</summary>
    private static void Noise(Rect line, BandView band)
    {
        SReading reading = SMeter.Read(band.FloorDbm, band.MHz);
        var all = new Rect(line.x, line.y, line.width - StationPanel.LampWidth - 6f, line.height);
        string label = "PhobosRadioFall_Noise".Translate();
        float x = line.x;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, StationPanel.AmberDim))
        {
            float labelWidth = Text.CalcSize(label).x + 8f;
            Widgets.Label(new Rect(x, line.y, labelWidth, line.height), label);
            x += labelWidth;
        }
        PhobosRows.SegmentMeter(new Rect(x, line.y + 4f, StationPanel.MeterWidth, 14f), reading.Lit, SMeter.Segments, 9, StationPanel.AmberDim, PhobosWidgets.Bad, MeterOff);
        x += StationPanel.MeterWidth + 8f;
        string figure = RadioMod.Settings.displayMode switch
        {
            DisplayMode.Plain => "",
            DisplayMode.Operator => StationPanel.ReadingText(reading),
            _ => "PhobosRadioFall_NoiseDbm".Translate(StationPanel.ReadingText(reading).Named("READING"), band.FloorDbm.ToString("0").Named("DBM")).Resolve(),
        };
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, StationPanel.Amber)) Widgets.Label(new Rect(x, line.y, all.xMax - x, line.height), figure);
        if (Mouse.IsOver(all)) TooltipHandler.TipRegion(all, "PhobosRadioFall_NoiseTip".Translate());
    }

    // ---------- the band now, and the waterfall under it ----------

    /// <summary>The band as it is now, its scale ruled in S-units (Operator) or dBm (Engineer), and the dashed line a voice needs.</summary>
    private void DrawCurve(Rect rect, BandView band)
    {
        GUI.DrawTexture(rect, curve, ScaleMode.StretchToFill);
        float bottom = band.FloorDbm - UnderFloorDb;
        float span = Mathf.Max(SpanDb, topDbm - bottom);
        float Y(float dbm) => rect.yMax - Mathf.Clamp01((dbm - bottom) / span) * rect.height;

        DisplayMode depth = RadioMod.Settings.displayMode;
        if (depth != DisplayMode.Plain)
        {
            float last = float.MaxValue;
            foreach ((float dbm, string label) in Scale(depth, band.MHz, bottom, bottom + span))
            {
                float at = Y(dbm);
                // Rules closer together than their labels are tall would print over each other, and the lowest over the noise.
                if (at > last - 15f || at < rect.y + 15f || at > rect.yMax - 18f) continue;
                last = at;
                Widgets.DrawBoxSolid(new Rect(rect.x, at, rect.width, 1f), new Color(1f, 1f, 1f, 0.09f));
                using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, Ink)) Widgets.Label(new Rect(rect.x + 4f, at - 16f, 80f, 16f), label);
            }
        }

        float needed = Y(band.NeededDbm);
        for (float x = rect.x; x < rect.xMax; x += 12f) Widgets.DrawBoxSolid(new Rect(x, needed, Mathf.Min(6f, rect.xMax - x), 1f), NeededInk);
        using (new TextBlock(GameFont.Tiny, TextAnchor.LowerRight, NeededInk))
            Widgets.Label(new Rect(rect.x, needed - 17f, rect.width - 4f, 16f), depth == DisplayMode.Engineer
                ? "PhobosRadio_WaterfallNeeded".Translate(band.NeededDbm.ToString("0").Named("LEVEL"))
                : "PhobosRadioFall_NeededPlain".Translate());
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, "PhobosRadioFall_CurveTip".Translate());
    }

    /// <summary>The levels the scale is ruled at, weakest first: S5, S9 and every 20 dB over it, or every 20 dBm.</summary>
    private static IEnumerable<(float dbm, string label)> Scale(DisplayMode depth, double mhz, float from, float to)
    {
        if (depth == DisplayMode.Engineer)
        {
            for (int dbm = Mathf.CeilToInt(from / 20f) * 20; dbm < to; dbm += 20) yield return (dbm, "PhobosRadioFall_Dbm".Translate(dbm.Named("DBM")));
            yield break;
        }
        float s9 = (float)SMeter.S9Dbm(mhz);
        float s5 = s9 - 4f * (float)SMeter.DbPerUnit;
        if (s5 > from) yield return (s5, StationPanel.ReadingText(SMeter.Read(s5, mhz)));
        for (float dbm = s9; dbm < to; dbm += 20f)
            if (dbm > from) yield return (dbm, StationPanel.ReadingText(SMeter.Read(dbm, mhz)));
    }

    /// <summary>The waterfall, with how long ago each part of it was.</summary>
    private void DrawFall(Rect rect, BandView band, bool paused)
    {
        GUI.DrawTexture(rect, picture, ScaleMode.StretchToFill);
        const float Seconds = Rows * SecondsPerRow;
        for (int ago = 5; ago < Seconds; ago += 5)
        {
            float at = rect.y + rect.height * ago / Seconds;
            Widgets.DrawBoxSolid(new Rect(rect.x, at, 8f, 1f), Ink);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Ink))
                Widgets.Label(new Rect(rect.x + 11f, at - 8f, 90f, 16f), "PhobosRadioFall_Ago".Translate(ago.Named("SECONDS")));
        }
        if (band.Signals.Count == 0)
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, new Color(0.85f, 0.87f, 0.90f)))
            {
                string nobody = "PhobosRadio_WaterfallNobody".Translate();
                float tall = Text.CalcHeight(nobody, rect.width - 80f) + 12f;
                var box = new Rect(rect.x + 30f, rect.center.y - tall / 2f, rect.width - 60f, tall);
                Widgets.DrawBoxSolid(box, new Color(0f, 0f, 0f, 0.55f));
                Widgets.Label(box.ContractedBy(10f, 4f), nobody);
            }
        if (paused) PhobosRows.Pill(rect.xMax - 56f, rect.y + 6f, "PhobosRadioFall_Paused".Translate(), StationPanel.Amber);
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, "PhobosRadioFall_Tip".Translate());
    }

    // ---------- the channels ----------

    /// <summary>Each use of a channel as a plate under its part of the band, in its kind's colour, with whoever is sending on it; its edge is
    /// ruled up through both pictures, and its part of the curve is washed in its colour while it is sending.</summary>
    private static void Plates(Rect rect, CompRadio station, RadioNet net, BandView band, Rect top, Rect fall)
    {
        float channel = rect.width / band.Channels;
        foreach (NetUse use in band.Page.Uses)
        {
            float left = rect.x + use.Start * channel;
            var plate = new Rect(left + 1f, rect.y, Mathf.Min(use.Width * channel, rect.xMax - left) - 2f, rect.height);
            if (use.Start > 0) Widgets.DrawBoxSolid(new Rect(left, top.y, 1f, fall.yMax - top.y), new Color(1f, 1f, 1f, 0.12f));
            string number = "PhobosRadioNet_Channel".Translate((use.Start + 1).Named("CHANNEL"));
            if (use.Kind == null)
            {
                Widgets.DrawBoxSolid(plate, new Color(0f, 0f, 0f, 0.20f));
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, ColoredText.SubtleGrayColor)) Widgets.Label(plate, number.Truncate(plate.width - 4f));
                continue;
            }
            NetRow? sending = null;
            foreach (NetRow row in use.Radios) if (NetRoster.Speaking(station.parent, net, row)) sending = row;
            Color colour = ChannelKindLook.Of(use.Kind);
            Widgets.DrawBoxSolid(plate, new Color(colour.r, colour.g, colour.b, sending != null ? 0.34f : 0.12f));
            Widgets.DrawBoxSolid(new Rect(plate.x, plate.y, plate.width, 2f), colour);
            if (sending != null) Widgets.DrawBoxSolid(new Rect(plate.x, top.y, plate.width, top.height), new Color(colour.r, colour.g, colour.b, 0.07f));
            Widgets.DrawHighlightIfMouseover(plate);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, sending != null ? StationPanel.Amber : colour))
                Widgets.Label(plate, (sending?.Name ?? number + "  " + use.Kind.LabelCap.Resolve()).Truncate(plate.width - 6f));
            if (Mouse.IsOver(plate)) TooltipHandler.TipRegion(plate, PlateTip(use, number));
        }
    }

    private static string PlateTip(NetUse use, string number)
    {
        var tip = new StringBuilder();
        tip.Append((number + ": " + use.Kind!.label).Colorize(ColoredText.TipSectionTitleColor));
        foreach (NetRow row in use.Radios)
            tip.Append('\n').Append(StationPanel.MeterTip(NetRoster.Meter(row.Link), row.Name, row.Link.Budget.Forward.ReceivedDbm, row.Link.Band.centreMHz));
        return tip.ToString();
    }

    /// <summary>The key to the colours: the strength ramp both pictures and the map's coverage are painted with.</summary>
    private static void Key(Rect rect)
    {
        if (key == null)
        {
            key = new Texture2D(64, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 64; i++) key.SetPixel(i, 0, RadioPalette.At(i / 63f));
            key.Apply(false);
        }
        string noise = "PhobosRadioFall_KeyNoise".Translate(), strong = "PhobosRadioFall_KeyStrong".Translate();
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Ink))
        {
            float noiseWidth = Text.CalcSize(noise).x + 8f;
            Widgets.Label(new Rect(rect.x, rect.y, noiseWidth, rect.height), noise);
            var ramp = new Rect(rect.x + noiseWidth, rect.y + 5f, 110f, 8f);
            GUI.DrawTexture(ramp, key, ScaleMode.StretchToFill);
            Widgets.Label(new Rect(ramp.xMax + 8f, rect.y, 120f, rect.height), strong);
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, Ink))
            Widgets.Label(new Rect(rect.x + rect.width / 2f, rect.y, rect.width / 2f, rect.height), "PhobosRadioFall_KeyNewest".Translate());
    }
}
