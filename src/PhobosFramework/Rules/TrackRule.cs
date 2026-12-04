using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>Where something was on the globe, when and how high. <paramref name="Fresh"/> begins a new stretch: between it and the one before, nobody saw it.</summary>
public readonly record struct TrackPoint(int Tick, GlobePoint At, float Metres, bool Fresh);

/// <summary>
/// Where something moving over the world was seen (Framework 0.461.0; docs/development/history-views.md, HV1), game-free. It keeps only the corners: a place on the straight line between two others is
/// worked out again when asked for, so a flight straight across costs two points however often it was looked at. For a radar's trails and its last day wound back.
/// </summary>
public sealed class TrackLine
{
    /// <summary>How far off the straight line a place may be and still be left out, in radians: about a twentieth of a tile (authored).</summary>
    public const double Tolerance = 0.0003;

    readonly List<TrackPoint> points = new();

    public IReadOnlyList<TrackPoint> Points => points;
    public int First => points.Count == 0 ? 0 : points[0].Tick;
    public int Last => points.Count == 0 ? 0 : points[points.Count - 1].Tick;

    /// <summary>Seen here now. After more than <paramref name="gapTicks"/> unseen a new stretch begins, and no two points are further apart than <paramref name="longestTicks"/>, so a slow curve stays one.</summary>
    public void Add(int tick, GlobePoint at, float metres, int gapTicks, int longestTicks)
    {
        if (points.Count > 0 && tick <= Last) return;
        bool fresh = points.Count == 0 || tick - Last > gapTicks;
        var here = new TrackPoint(tick, at, metres, fresh);
        if (!fresh && !points[points.Count - 1].Fresh)
        {
            TrackPoint last = points[points.Count - 1], before = points[points.Count - 2];
            double share = (last.Tick - before.Tick) / (double)(tick - before.Tick);
            if (tick - before.Tick <= longestTicks && SkyRule.Angle(SkyRule.Along(before.At, at, share), last.At) <= Tolerance)
            {
                points[points.Count - 1] = here;
                return;
            }
        }
        points.Add(here);
    }

    /// <summary>Where it was then, or null when nobody saw it.</summary>
    public TrackPoint? At(int tick)
    {
        for (int i = points.Count - 1; i >= 0; i--)
        {
            if (points[i].Tick == tick) return points[i];
            if (points[i].Tick > tick) continue;
            if (i == points.Count - 1 || points[i + 1].Fresh) return null;
            TrackPoint from = points[i], to = points[i + 1];
            double share = (tick - from.Tick) / (double)(to.Tick - from.Tick);
            return new TrackPoint(tick, SkyRule.Along(from.At, to.At, share), (float)(from.Metres + (to.Metres - from.Metres) * share), false);
        }
        return null;
    }

    /// <summary>Forgets what is older, but for the one point a line still needs to begin at.</summary>
    public void Forget(int before)
    {
        int drop = 0;
        while (drop < points.Count && points[drop].Tick < before && (drop == points.Count - 1 || points[drop + 1].Tick <= before || points[drop + 1].Fresh)) drop++;
        if (drop == 0) return;
        points.RemoveRange(0, drop);
        if (points.Count > 0) points[0] = points[0] with { Fresh = true };
    }

    // ---- As text for a save: "812345 -1234 5678 10000*", hundredths of a degree north and east, metres, and a star where a stretch begins ----

    public string Write()
    {
        var text = new StringBuilder();
        foreach (TrackPoint point in points)
        {
            if (text.Length > 0) text.Append(',');
            text.Append(point.Tick.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(Hundredths(Math.Asin(Math.Clamp(point.At.Y, -1.0, 1.0)))).Append(' ')
                .Append(Hundredths(Math.Atan2(point.At.Z, point.At.X))).Append(' ').Append(((int)Math.Round(point.Metres)).ToString(CultureInfo.InvariantCulture));
            if (point.Fresh) text.Append('*');
        }
        return text.ToString();
    }

    /// <summary>A line from its text. What cannot be read is left out, never an error.</summary>
    public static TrackLine Read(string? text)
    {
        var line = new TrackLine();
        if (string.IsNullOrEmpty(text)) return line;
        foreach (string each in text.Split(','))
        {
            string[] parts = each.TrimEnd('*').Split(' ');
            if (parts.Length != 4 || !Number(parts[0], out int tick) || !Number(parts[1], out int north) || !Number(parts[2], out int east) || !Number(parts[3], out int metres)) continue;
            if (line.points.Count > 0 && tick <= line.Last) continue;
            double lat = north * Math.PI / 18000.0, lon = east * Math.PI / 18000.0;
            line.points.Add(new TrackPoint(tick, new GlobePoint(Math.Cos(lat) * Math.Cos(lon), Math.Sin(lat), Math.Cos(lat) * Math.Sin(lon)), metres, line.points.Count == 0 || each.EndsWith('*')));
        }
        return line;
    }

    static string Hundredths(double radians) => ((int)Math.Round(radians * 18000.0 / Math.PI)).ToString(CultureInfo.InvariantCulture);

    static bool Number(string text, out int number) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
}
