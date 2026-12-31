using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// How the picture of a build in stages grows while a stage is worked (Framework 0.1051.0; docs/development/boats-and-submarines/dock-looks.md, DL1 to
/// DL6), game-free. Until then a stage's picture came all at once as the stage ended, after days of work that showed nothing.
/// <para>A whole picture is cut into rings along its long side, and each ring stands once its share of the stage's work is done. A picture laid out from parts
/// brings the stage's parts one by one instead. Both only ever say how many stand, so the map's mesh is made again when that number changes and at no other time.</para>
/// </summary>
public static class StageGrowthRule
{
    /// <summary>How long a ring is, in cells, authored: a hull of 45 cells grows in fifteen.</summary>
    public const double CellsARing = 3.0;

    /// <summary>So much short of a ring's share still counts, since a share is added up from thousands of small steps.</summary>
    const double Near = 1e-4;

    /// <summary>How many rings a picture this long grows in. A short one has one, so it comes whole as its stage ends.</summary>
    public static int Rings(double longSideCells) => Math.Max(1, (int)Math.Round(longSideCells / CellsARing, MidpointRounding.AwayFromZero));

    /// <summary>How many of so many rings or parts stand at this share of the stage. The last stands only as the stage ends.</summary>
    public static int Standing(double share, int pieces) =>
        pieces <= 0 || double.IsNaN(share) ? 0 : share >= 1.0 ? pieces : Math.Clamp((int)Math.Floor(share * pieces + Near), 0, pieces - 1);

    /// <summary>The stretch of a picture between two of its rings, as its middle and its length in shares of the whole: 0 is the middle of the picture, -0.5 the end
    /// it grows from.</summary>
    public static (double middle, double length) Stretch(int from, int to, int rings)
    {
        double low = from / (double)rings, high = to / (double)rings;
        return ((low + high) / 2 - 0.5, high - low);
    }

    /// <summary>The order a stage's parts come in: along the building's long side from its south or west end, and then across it.</summary>
    /// <param name="coming">Which of them belong to the stage under way.</param>
    /// <param name="alongX">Whether the long side runs east.</param>
    public static List<int> Order(IReadOnlyList<PlacedPiece> placed, Func<int, bool> coming, bool alongX) =>
        Enumerable.Range(0, placed.Count).Where(coming)
            .OrderBy(i => Math.Round(alongX ? placed[i].X : placed[i].Z, 3)).ThenBy(i => Math.Round(alongX ? placed[i].Z : placed[i].X, 3)).ThenBy(static i => i).ToList();
}
