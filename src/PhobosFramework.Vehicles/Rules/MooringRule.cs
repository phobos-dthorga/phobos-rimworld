using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>Whether a berth holds a hull. Never saved.</summary>
public enum MooringFit
{
    /// <summary>She fits the berth: she is moored while she lies in it.</summary>
    Holds,
    /// <summary>Longer than the berth.</summary>
    TooLong,
    /// <summary>As long as it takes, but wider.</summary>
    TooWide,
}

/// <summary>
/// Mooring a boat at a post (working boats, WB16 and WB46; docs/development/working-boats.md). Game-free. A hull is moored while she lies, stopped, on some cell of a
/// berth that holds her: tied up anywhere along it, as a boat is on a real jetty, not parked on its exact cells. A berth holds a hull no longer and no wider than its
/// own figures, read whichever way round she lies.
/// </summary>
public static class MooringRule
{
    /// <summary>A hull's length and beam in cells from her two sides: the longer is her length.</summary>
    public static (int length, int beam) Hull(int sizeX, int sizeZ) => (Math.Max(sizeX, sizeZ), Math.Min(sizeX, sizeZ));

    /// <summary>Whether a berth of this length and beam holds the hull; a longer hull is named before a wider one.</summary>
    public static MooringFit Fit(int hullLength, int hullBeam, int berthLength, int berthBeam)
    {
        if (hullLength > berthLength) return MooringFit.TooLong;
        return hullBeam > berthBeam ? MooringFit.TooWide : MooringFit.Holds;
    }

    /// <summary>Whether she is moored: stopped, lying on the berth, and held by it.</summary>
    public static bool Moored(bool stopped, bool onBerth, MooringFit fit) => stopped && onBerth && fit == MooringFit.Holds;

    /// <summary>
    /// Posts joined into one long berth (the strategic submarine, SB10; the owner's card sh-berth, 16 Dec 2026: "Posts joined into one long berth, in
    /// D'thorga Vehicles"). Posts facing the same way from the same line along a jetty, whose berths touch or overlap, make one berth: as long as the
    /// stretch they cover together, and as wide as the narrowest of them, since a hull lies along the whole of it. Each group is a list of indices
    /// into <paramref name="spans"/>, in order along the line; a post on its own is a group of one.
    /// </summary>
    public static List<List<int>> Join(IReadOnlyList<BerthSpan> spans)
    {
        var order = new List<int>(spans.Count);
        for (int i = 0; i < spans.Count; i++) order.Add(i);
        order.Sort((a, b) =>
        {
            int byLine = spans[a].Line.CompareTo(spans[b].Line);
            if (byLine != 0) return byLine;
            int byStart = spans[a].Start.CompareTo(spans[b].Start);
            return byStart != 0 ? byStart : a.CompareTo(b);
        });
        var groups = new List<List<int>>();
        List<int>? current = null;
        int line = 0, end = 0;
        foreach (int i in order)
        {
            BerthSpan span = spans[i];
            // Touching counts: the next berth starts on the cell after this one ends.
            if (current != null && span.Line == line && span.Start <= end + 1)
            {
                current.Add(i);
                end = Math.Max(end, span.End);
                continue;
            }
            current = new List<int> { i };
            groups.Add(current);
            line = span.Line;
            end = span.End;
        }
        return groups;
    }

    /// <summary>A joined berth's length and beam: the stretch its posts cover together, and the narrowest beam among them.</summary>
    public static (int length, int beam) Joined(IReadOnlyList<BerthSpan> spans, IReadOnlyList<int> group)
    {
        if (group.Count == 0) return (0, 0);
        int start = int.MaxValue, end = int.MinValue, beam = int.MaxValue;
        foreach (int i in group)
        {
            start = Math.Min(start, spans[i].Start);
            end = Math.Max(end, spans[i].End);
            beam = Math.Min(beam, spans[i].Beam);
        }
        return (end - start + 1, beam);
    }
}

/// <summary>
/// One post's berth as the joining rule reads it: the line it lies on (posts facing the same way from the same row of a jetty share one), the first
/// and last cell along that line, both counted, and its beam.
/// </summary>
public readonly record struct BerthSpan(int Line, int Start, int End, int Beam);
