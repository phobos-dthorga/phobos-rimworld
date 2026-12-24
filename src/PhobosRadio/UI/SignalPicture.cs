using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The last fifteen days of a signal as one small picture (Radio 0.215.0; docs/development/history-views.md, HV4): a column an hour, as high as there was signal to spare and in the colours of the radio's
/// lines on the map; a red foot where nothing got through, and nothing at all where nobody listened. Now is at the right. Presentation only: <see cref="SignalBook"/> keeps it.
/// <para>Cost: each painted once a game hour while it is looked at, and drawn as one picture.</para>
/// </summary>
static class SignalPicture
{
    public const float Height = 18f;
    const int Wide = SignalLine.Keep, High = 18, Most = 64;
    /// <summary>The margin that fills the picture, and the one at its foot, in dB (authored).</summary>
    const float FullDb = 40f, FootDb = -8f;

    static readonly Color32 Ground = new(20, 23, 28, 255), Midnight = new(44, 49, 57, 255), Silent = new(112, 40, 38, 255);
    static readonly Dictionary<string, (int Hour, SignalLine Line, Texture2D Picture)> painted = new();

    /// <summary>Draws it, with what each hour was under the mouse. False with nothing to show yet: then it takes no room.</summary>
    public static bool Draw(Rect rect, string key)
    {
        if (SignalBook.Of(key) is not { } line || !Enough(line)) return false;
        int now = SignalBook.Hour;
        if (Event.current.type == EventType.Repaint) GUI.DrawTexture(rect, Painted(key, line, now), ScaleMode.StretchToFill);
        if (Mouse.IsOver(rect))
        {
            int hour = now - Wide + 1 + Mathf.Clamp((int)((Event.current.mousePosition.x - rect.x) / rect.width * Wide), 0, Wide - 1);
            Widgets.DrawBoxSolid(new Rect(rect.x + rect.width * (hour - now + Wide - 1) / Wide, rect.y, 1f, rect.height), new Color(1f, 1f, 1f, 0.5f));
            TooltipHandler.TipRegion(rect, Tip(line, hour, now) + (key[0] == 'T' ? " " + "PhobosRadioSignal_TipTown".Translate().Resolve() : ""));
        }
        if (Seen.Wants("radio.signal-past", null, Kind(key))) Seen.Note("radio.signal-past", null, key, Kind(key), new[] { new KeyValuePair<string, double>("hours", line.Count) });
        // Test row 1816: what the picture has for the hours the home's stations had no power.
        if (Seen.Wants("radio.signal-no-power", null, Kind(key)) && SignalBook.WithoutPower(key, line) is { Off: >= 3 } night && Seen.WantsResult("radio.signal-no-power", night.Empty == night.Off, null, Kind(key)))
            Seen.Result("radio.signal-no-power", night.Empty == night.Off, null, key, Kind(key), new[]
            {
                new KeyValuePair<string, double>("hoursOff", night.Off), new KeyValuePair<string, double>("empty", night.Empty), new KeyValuePair<string, double>("failed", night.Failed),
            });
        return true;
    }

    /// <summary>Whether there is enough of it to be a picture: a few hours.</summary>
    public static bool Has(string key) => SignalBook.Of(key) is { } line && Enough(line);

    static bool Enough(SignalLine line) => line.Count >= 3;

    static string Kind(string key) => key[0] switch { 'T' => "town", 'R' => "road", 'M' => "microwave", _ => "band" };

    static string Tip(SignalLine line, int hour, int now)
    {
        SignalHour at = line.At(hour);
        string when = hour == now ? "PhobosRadar_Now".Translate().Resolve()
            : "PhobosRadio_Ago".Translate(((now - hour) * GenDate.TicksPerHour).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();
        string what = !at.Looked ? "PhobosRadioSignal_NotLooked".Translate().Resolve()
            : !at.Heard ? "PhobosRadioSignal_Nothing".Translate().Resolve()
            : RadioMod.Settings.displayMode == DisplayMode.Plain ? LinkText.OutcomeLabel(RadioRulesDef.Current.MarginBands.Classify(at.MarginDb)).CapitalizeFirst()
            : "PhobosRadioSignal_Margin".Translate(LinkText.OutcomeLabel(RadioRulesDef.Current.MarginBands.Classify(at.MarginDb)).CapitalizeFirst().Named("HOW"), at.MarginDb.ToString("0").Named("DB")).Resolve();
        return when.CapitalizeFirst() + ": " + what + "\n\n" + "PhobosRadioSignal_Tip".Translate(
            ((float)line.ShareHeard(now - Wide + 1)).ToStringPercent().Named("SHARE"), (Mathf.Min(line.Count, Wide) * GenDate.TicksPerHour).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();
    }

    static Texture2D Painted(string key, SignalLine line, int now)
    {
        if (painted.TryGetValue(key, out var held) && held.Hour == now && ReferenceEquals(held.Line, line) && held.Picture != null) return held.Picture;
        if (held.Picture == null && painted.Count >= Most) Clear();
        Texture2D picture = held.Picture != null ? held.Picture : new Texture2D(Wide, High, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var points = new Color32[Wide * High];
        MarginBands bands = RadioRulesDef.Current.MarginBands;
        for (int x = 0; x < Wide; x++)
        {
            int hour = now - Wide + 1 + x;
            SignalHour at = line.At(hour);
            int up = !at.Looked ? 0 : !at.Heard ? 2 : 2 + Mathf.RoundToInt(Mathf.InverseLerp(FootDb, FullDb, (float)at.MarginDb) * (High - 2));
            Color32 ink = at.Heard ? Color.Lerp(Color.black, RadioPathView.OutcomeColor(bands.Classify(at.MarginDb)), 0.85f) : Silent;
            // A line for each day, counted back from now.
            Color32 ground = (now - hour) % GenDate.HoursPerDay == 0 && hour != now ? Midnight : Ground;
            for (int y = 0; y < High; y++) points[y * Wide + x] = y < up ? ink : ground;
        }
        picture.SetPixels32(points);
        picture.Apply(false);
        painted[key] = (now, line, picture);
        return picture;
    }

    static void Clear()
    {
        foreach (var held in painted.Values)
            if (held.Picture != null) Object.Destroy(held.Picture);
        painted.Clear();
    }
}
