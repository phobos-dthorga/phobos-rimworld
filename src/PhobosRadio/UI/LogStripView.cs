using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The station's log as a strip of time, above its lines (Radio 0.217.0; docs/development/history-views.md, HV7): a row for each kind of entry there is, in the kinds' own colours, so a busy week is seen
/// as one. A click on a mark goes to its line. Presentation only: it reads <see cref="RadioLog"/>.
/// <para>Cost: laid out when an entry is written or an hour has gone by, while the tab is open; the log keeps two hundred at most.</para>
/// </summary>
static class LogStripView
{
    const float Labels = 132f;
    /// <summary>How many kinds are in view; with more the strip scrolls.</summary>
    const int MostRows = 8;
    static readonly int[] Steps = { 1, 2, 3, 5, 10, 15, 30, 60, 120, 300 };

    sealed record Strip(int Version, int Hour, int Map, int From, int To, int Every, List<StripRow> Rows, Dictionary<StripMark, RadioLogEntry> Entries);

    static Strip? kept;
    static Vector2 scroll;

    /// <summary>Draws it across the width; returns the y below it, and the entry whose mark was clicked.</summary>
    public static float Draw(Map map, float width, float y, out RadioLogEntry? clicked)
    {
        clicked = null;
        int now = Find.TickManager.TicksGame, hour = now / GenDate.TicksPerHour;
        if (kept is not { } strip || strip.Version != RadioLog.Version || strip.Hour != hour || strip.Map != map.uniqueID) kept = strip = LayOut(map, now, hour);
        // One line alone is no picture.
        if (strip.Entries.Count < 2) return y;
        var rect = new Rect(0f, y, width, TimeStrip.HeightFor(Mathf.Min(MostRows, strip.Rows.Count)));
        if (TimeStrip.Draw(rect, strip.Rows, strip.From, strip.To, Labels, strip.Every, tick => tick == strip.To ? "PhobosRadar_Now".Translate().Resolve()
                : "PhobosRadio_Ago".Translate((strip.To - tick).ToStringTicksToPeriod(allowSeconds: false, shortForm: false, canUseDecimals: false, allowYears: true).Named("TIME")).Resolve(), ref scroll) is { } mark)
            strip.Entries.TryGetValue(mark, out clicked);
        if (Seen.Wants("radio.log-strip")) Seen.Note("radio.log-strip", null, strip.Entries.Count + " entries of " + strip.Rows.Count + " kinds", null, new[] { new KeyValuePair<string, double>("kinds", strip.Rows.Count) });
        return rect.yMax + 8f;
    }

    static Strip LayOut(Map map, int now, int hour)
    {
        Vector2 longLat = Find.WorldGrid.LongLatOf(map.Tile);
        var entries = new Dictionary<StripMark, RadioLogEntry>();
        var rows = new List<StripRow>();
        int first = now;
        // The kind that was written last is at the top, as the newest line is.
        foreach (IGrouping<RadioLogKind, RadioLogEntry> kind in RadioLog.Entries.GroupBy(static entry => entry.Kind).OrderByDescending(static of => of.Max(static entry => entry.Tick)))
        {
            var marks = new List<StripMark>();
            foreach (RadioLogEntry entry in kind)
            {
                first = Mathf.Min(first, entry.Tick);
                long at = GenDate.TickGameToAbs(entry.Tick);
                var mark = new StripMark(entry.Tick, RadioLogIcons.ColourOf(entry), StripShape.Stroke,
                    "PhobosRadioLog_StripTip".Translate(GenDate.DateFullStringAt(at, longLat).Named("DATE"), GenDate.HourOfDay(at, longLat.x).Named("HOUR"), entry.Text.Named("WORDS")).Resolve());
                marks.Add(mark);
                entries[mark] = entry;
            }
            string label = RadioLogIcons.KindLabel(kind.Key);
            rows.Add(new StripRow(kind.Key.ToString(), label + " (" + marks.Count + ")", "", marks));
        }
        // A day at least, with a little room before the first.
        int span = Mathf.Max(GenDate.TicksPerDay, (int)((now - first) * 1.03f));
        int every = Steps.FirstOrDefault(days => span / (days * GenDate.TicksPerDay) <= 5);
        return new Strip(RadioLog.Version, hour, map.uniqueID, now - span, now, (every == 0 ? 300 : every) * GenDate.TicksPerDay, rows, entries);
    }
}
