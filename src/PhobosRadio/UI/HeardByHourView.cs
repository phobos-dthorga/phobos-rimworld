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
/// HF by the hour of the day, as it really was (Radio 0.215.0; docs/development/history-views.md, HV4): for each band of the beacon chain, on how many of the last fifteen days the home's beacon monitors
/// heard a beacon in each hour. It stands under the forecast of the same hours, on the HF bands tab. Presentation only: <see cref="SignalBook"/> keeps it.
/// <para>Cost: nothing without a monitor. With one, worked out once a game hour while the tab is open: 360 letters a band.</para>
/// </summary>
static class HeardByHourView
{
    const float RowHigh = 16f;
    static readonly Color Shut = new(0.09f, 0.11f, 0.13f), Ink = new(0.62f, 0.66f, 0.72f);

    sealed record Row(HfBoardBand Band, SignalOfDay[] Hours);

    static (int Map, int Hour, HfBoardPage Page) keptFor;
    static List<Row> kept = new();

    static List<Row> Of(Map map, HfBoardPage page)
    {
        int now = SignalBook.Hour;
        if (keptFor.Map == map.uniqueID && keptFor.Hour == now && ReferenceEquals(keptFor.Page, page)) return kept;
        keptFor = (map.uniqueID, now, page);
        float longitude = Find.WorldGrid.LongLatOf(map.Tile).x;
        kept = new List<Row>();
        foreach (HfBoardBand band in page.Bands)
            if (SignalBook.Of(SignalBook.Band(map, band.Band)) is { } line)
                kept.Add(new Row(band, line.ByHourOfDay(hour => GenDate.HourOfDay((long)hour * GenDate.TicksPerHour, longitude))));
        return kept;
    }

    /// <summary>The panel, or nothing where no monitor has heard anything yet. Returns the y below it.</summary>
    public static float Panel(Map map, HfBoardPage page, float width, float y, float nameWidth, float rightWidth)
    {
        List<Row> rows = Of(map, page);
        if (rows.Count == 0) return y;
        y = KitRows.SectionBar(y + 2f, width, RadioLogIcons.Friends, "PhobosRadioSignal_ByHour".Translate());
        float wide = (width - nameWidth - rightWidth) / GenDate.HoursPerDay;
        int hourNow = (int)HfForecast.LocalHour(map);
        foreach (Row row in rows)
        {
            Color colour = HfRose.ColorOf(row.Band.Index);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, colour)) Widgets.Label(new Rect(8f, y, nameWidth - 8f, RowHigh), row.Band.Band.ShortLabel.Truncate(nameWidth - 8f));
            for (int hour = 0; hour < row.Hours.Length; hour++)
            {
                SignalOfDay of = row.Hours[hour];
                var cell = new Rect(nameWidth + hour * wide, y, wide - 1f, RowHigh - 1f);
                // An hour nobody listened in is an outline: it is not a silence.
                if (of.Looked == 0)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.10f);
                    Widgets.DrawBox(cell);
                    GUI.color = Color.white;
                }
                else Widgets.DrawBoxSolid(cell, Color.Lerp(Shut, colour, Mathf.Pow((float)of.Share, 0.85f) * 0.85f));
                if (!Mouse.IsOver(cell)) continue;
                Widgets.DrawHighlight(cell);
                TooltipHandler.TipRegion(cell, Tip(row.Band.Band, hour, of));
            }
            SignalOfDay best = row.Hours.OrderByDescending(static of => of.Share).First();
            string when = best.Heard == 0 ? "PhobosRadioHf_OpenNever".Translate().Resolve()
                : "PhobosRadioSignal_BestHour".Translate(System.Array.IndexOf(row.Hours, best).ToString("00").Named("HOUR")).Resolve();
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, best.Heard == 0 ? Ink : Color.white)) Widgets.Label(new Rect(width - rightWidth, y, rightWidth - 4f, RowHigh), when);
            y += RowHigh;
        }
        Widgets.DrawBoxSolid(new Rect(nameWidth + (hourNow + 0.5f) * wide - 1f, y - rows.Count * RowHigh - 2f, 2f, rows.Count * RowHigh + 4f), StationPanel.Amber);
        if (Seen.Wants("radio.heard-by-hour")) Seen.Note("radio.heard-by-hour", null, rows.Count + " bands", null, new[] { new KeyValuePair<string, double>("bands", rows.Count) });
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
        {
            string key = "PhobosRadioSignal_ByHourKey".Translate();
            float high = Text.CalcHeight(key, width - 8f);
            Widgets.Label(new Rect(4f, y + 2f, width - 8f, high), key);
            return y + high + 8f;
        }
    }

    static string Tip(BandDef band, int hour, SignalOfDay of)
    {
        NamedArgument name = band.LabelCap.Named("BAND"), at = "PhobosRadioHf_Hour".Translate(hour.ToString("00").Named("HOUR")).Named("HOUR");
        if (of.Looked == 0) return "PhobosRadioSignal_HourNone".Translate(name, at);
        string heard = "PhobosRadioSignal_HourHeard".Translate(name, at, of.Heard.Named("HEARD"), of.Looked.Named("LOOKED")).Resolve();
        return of.Heard == 0 || RadioMod.Settings.displayMode == DisplayMode.Plain ? heard : heard + " " + "PhobosRadioSignal_HourMargin".Translate(of.MarginDb.ToString("0").Named("DB")).Resolve();
    }
}
