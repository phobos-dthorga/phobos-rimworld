using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Persistence;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>The power line's hum on the HF bands tab (Radio 0.210.0; docs/development/remote-power.md, RP8): which bands it spoils here, and what stops it. Presentation only: <see cref="LineHum"/> decides.</summary>
public static class LineHumView
{
    static readonly Color Ink = new(0.95f, 0.80f, 0.35f);

    /// <summary>What a band's tooltip says of it, or nothing.</summary>
    public static string Tip(double db) => db <= 0 ? "" : "\n\n" + "PhobosLineHum_Tip".Translate(db.ToString("0").Named("DB")).Resolve().Colorize(Ink);

    /// <summary>Under the board: the bands it spoils, how long nobody has seen to the line, and what to do about it.</summary>
    public static float Panel(Thing station, IReadOnlyList<HfBoardBand> bands, float width, float y)
    {
        List<HfBoardBand> spoilt = bands.Where(static band => band.HumDb > 0).ToList();
        if (Seen.OnThisFrame) NoteGone(station, bands, spoilt);
        if (spoilt.Count == 0) return y;
        float years = LineHum.YearsAt(station.MapHeld.Tile);
        string text = "PhobosLineHum_Panel".Translate(spoilt.Select(static band => "PhobosRadarNoise_PanelBand".Translate(band.Band.ShortLabel.Named("BAND"), band.HumDb.ToString("0").Named("DB")).Resolve())
            .ToCommaList(useAnd: true).Named("BANDS"), years.ToString("0.#").Named("YEARS")).Resolve();
        if (Seen.Wants("radio.line-hum", station))
            Seen.Note("radio.line-hum", station, text, null, new[] { new KeyValuePair<string, double>("db", spoilt.Max(static band => band.HumDb)), new KeyValuePair<string, double>("years", years) });
        return LinkSheetView.Note(text, Ink, width, y);
    }

    /// <summary>The hum last shown at each station, in dB, and the years of its line then, for test row 1694. Filled only while notes are taken.</summary>
    static readonly Dictionary<int, (double Db, float Years)> hummed = new();

    /// <summary>Test row 1694: it hummed here, a line still carries power here, somebody has seen to it since, and no band hums now.</summary>
    static void NoteGone(Thing station, IReadOnlyList<HfBoardBand> bands, List<HfBoardBand> spoilt)
    {
        float years = LineHum.YearsAt(station.MapHeld.Tile);
        if (spoilt.Count > 0) hummed[station.thingIDNumber] = (spoilt.Max(static band => band.HumDb), years);
        else if (bands.Count > 0 && years > 0f && hummed.TryGetValue(station.thingIDNumber, out (double Db, float Years) was) && years < was.Years && Seen.Wants("radio.line-hum-gone", station))
            Seen.Note("radio.line-hum-gone", station, null, null, new[]
            {
                new KeyValuePair<string, double>("dbBefore", was.Db), new KeyValuePair<string, double>("db", bands.Max(static band => band.HumDb)),
                new KeyValuePair<string, double>("yearsBefore", was.Years), new KeyValuePair<string, double>("years", years),
            });
    }
}
