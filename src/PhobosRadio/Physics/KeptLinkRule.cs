using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// When the radio net may keep a moving radio's link as it was worked out (fault-read 16 Dec 2026, F1), game-free. A colonist walking about the
/// colony moved their link's end every round, so every one of their links was worked out again every second. Now a link is kept while its radio
/// has moved less than a share of the link's length, and while its margin sits far enough from the next threshold (where the bars and "in touch"
/// change) that the walk cannot have crossed one by distance alone: by the inverse-square law a walk of a tenth of the way changes the path loss by
/// under 1 dB.
/// <para>What the walk does to walls on the line is not counted here [simplification]: the net works a moved link out again once the radio leaves
/// its slack or steps under a roof, and every kept link is worked out again within the rules' most kept rounds whatever happens.</para>
/// </summary>
public static class KeptLinkRule
{
    /// <summary>How far a radio may move from where its link was worked out, in cells: <paramref name="share"/> of the link's length, at least one cell.</summary>
    public static int SlackCells(double linkCells, double share) =>
        linkCells <= 0 || share <= 0 ? 0 : Math.Max(1, (int)Math.Floor(linkCells * share));

    /// <summary>
    /// The most the path loss can have changed after a move of <paramref name="movedCells"/> on a link <paramref name="linkCells"/> long, in dB: the
    /// move straight toward the other end, 20 log10 of the ratio. Infinite where the move could reach the other end.
    /// </summary>
    public static double MostChangeDb(double linkCells, double movedCells)
    {
        if (movedCells <= 0) return 0.0;
        if (movedCells >= linkCells) return double.PositiveInfinity;
        return 20.0 * Math.Log10(linkCells / (linkCells - movedCells));
    }

    /// <summary>Whether a margin sits within <paramref name="withinDb"/> of a threshold where what the link buys changes.</summary>
    public static bool NearEdge(double marginDb, MarginBands bands, double withinDb) =>
        Math.Abs(marginDb - bands.MarginalDb) < withinDb || Math.Abs(marginDb - bands.WorkableDb) < withinDb || Math.Abs(marginDb - bands.CleanDb) < withinDb;

    /// <summary>
    /// Whether a link whose radio has moved <paramref name="movedSquared"/> (cells, squared) since it was worked out is kept: within its slack, and
    /// with its margin further from every threshold than the move could have changed it, plus <paramref name="edgeDb"/> to spare.
    /// </summary>
    public static bool Keeps(int movedSquared, double linkCells, double marginDb, MarginBands bands, double share, double edgeDb)
    {
        if (movedSquared <= 0) return true;
        int slack = SlackCells(linkCells, share);
        if (movedSquared > slack * slack) return false;
        double change = MostChangeDb(linkCells, Math.Sqrt(movedSquared));
        return !double.IsInfinity(change) && !NearEdge(marginDb, bands, change + Math.Max(0.0, edgeDb));
    }
}
