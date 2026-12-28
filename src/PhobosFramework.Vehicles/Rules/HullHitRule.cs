using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Being hit, inside (the strategic submarine's Part F, SF18 to SF20; docs/development/submarine-finding-and-depth.md and
/// strategic-submarine-hull.md). Game-free: where a hit on a hull part outside lands among the compartments of her plan, which cells inside it
/// reaches, how fast water comes in through a hole at a depth, and how much water a compartment, or a run of compartments with their doors open,
/// can hold. Every figure is authored [A] unless its comment names a source.
/// </summary>
public static class HullHitRule
{
    /// <summary>Gravity at the surface, m/s² [S: the standard value].</summary>
    public const double Gravity = 9.81;

    /// <summary>The share of a hole's area that water really flows through: a sharp-edged hole's discharge coefficient, about 0.6 [S: standard
    /// orifice flow; no source opened].</summary>
    public const double Discharge = 0.6;

    /// <summary>Sea water's density, tonnes a cubic metre [S: about 1.025 t/m³].</summary>
    public const double SeaWaterTonnesPerCubicMetre = 1.025;

    /// <summary>How high a compartment holds water, in metres, over each cell of her plan's free floor [A: deck to deckhead].</summary>
    public const double DeckHeightMetres = 2.5;

    /// <summary>Square centimetres of hole for each point of a hull part's health a hit takes [A]: a hit that takes 20 points of her pressure hull
    /// opens a hole the size of a hand (100 cm²).</summary>
    public const double HoleCm2PerDamage = 5;

    /// <summary>The largest hole a compartment keeps, in square centimetres [A]: about a metre square.</summary>
    public const double LargestHoleCm2 = 10_000;

    /// <summary>How far round the place a hit lands it reaches inside, in plan cells [A].</summary>
    public const float ReachCells = 1.5f;

    /// <summary>The share of the health a part loses that reaches the things inside behind it [A]: the rest is spent on the hull.</summary>
    public const double InsideShare = 0.5;

    /// <summary>
    /// Where a cell of the hull outside lies on her plan. Outside, across runs from her port side (0) to her starboard side (beam - 1), along from
    /// her stern (0) to her bow (hull length - 1); the plan's rows are written bow first, its columns from port. The plan is stretched onto the
    /// hull both ways, as <see cref="HullPlanRule.OutsideCell"/> stretches its rows.
    /// </summary>
    public static (int Column, int Row) PlanCell(int across, int along, int beam, int hullLength, int planWidth, int planLength)
    {
        double acrossShare = beam <= 1 ? 0.5 : Math.Clamp(across, 0, beam - 1) / (double)(beam - 1);
        double fromBow = hullLength <= 1 ? 0 : 1 - Math.Clamp(along, 0, hullLength - 1) / (double)(hullLength - 1);
        int column = (int)Math.Round(acrossShare * Math.Max(0, planWidth - 1));
        int row = (int)Math.Round(fromBow * Math.Max(0, planLength - 1));
        return (column, row);
    }

    /// <summary>
    /// The compartment a hit on this part lands in, at this plan cell: of the compartments answering to the part, the one the cell lies in, else the
    /// nearest to it (the first written, of two as near). Null when no compartment answers to the part: a hit on her propeller reaches nobody.
    /// </summary>
    public static HullCompartment? Landing(HullPlan plan, string part, int column, int row)
    {
        HullCompartment? nearest = null;
        int best = int.MaxValue;
        foreach (HullCompartment compartment in plan.Compartments)
        {
            if (!string.Equals(compartment.OutsidePart, part, StringComparison.Ordinal)) continue;
            int apart = Apart(compartment.Span, column, row);
            if (apart >= best) continue;
            nearest = compartment;
            best = apart;
        }
        return nearest;
    }

    /// <summary>How many cells a plan cell lies from a span, counted along the longer way: 0 inside it.</summary>
    public static int Apart(HullSpan span, int column, int row)
    {
        int dc = column < span.ColumnFrom ? span.ColumnFrom - column : column > span.ColumnTo ? column - span.ColumnTo : 0;
        int dr = row < span.RowFrom ? span.RowFrom - row : row > span.RowTo ? row - span.RowTo : 0;
        return Math.Max(dc, dr);
    }

    /// <summary>The cell inside a compartment nearest a plan cell: where a hit from outside comes in.</summary>
    public static (int Column, int Row) EntryCell(HullCompartment compartment, int column, int row) =>
        (Math.Clamp(column, compartment.Span.ColumnFrom, compartment.Span.ColumnTo), Math.Clamp(row, compartment.Span.RowFrom, compartment.Span.RowTo));

    /// <summary>The free floor cells of a compartment within <see cref="ReachCells"/> of where the hit comes in, nearest first.</summary>
    public static List<(int Column, int Row)> Reached(HullCompartment compartment, int column, int row)
    {
        (int c, int r) = EntryCell(compartment, column, row);
        var found = new List<((int, int) cell, double distance)>();
        foreach ((int Column, int Row) cell in compartment.Floor)
        {
            double distance = Math.Sqrt((cell.Column - c) * (cell.Column - c) + (cell.Row - r) * (cell.Row - r));
            if (distance <= ReachCells) found.Add((cell, distance));
        }
        found.Sort(static (a, b) => a.distance.CompareTo(b.distance));
        return found.ConvertAll(static f => f.cell);
    }

    /// <summary>The health the things inside take from a hit that took this much of the part outside.</summary>
    public static double InsideDamage(double partLost) => Math.Max(0, partLost) * InsideShare;

    /// <summary>A compartment's hole after a hit that took this much of the part outside, in cm²: it grows, up to <see cref="LargestHoleCm2"/>.</summary>
    public static double Holed(double holeCm2, double partLost) => Math.Min(LargestHoleCm2, Math.Max(0, holeCm2) + Math.Max(0, partLost) * HoleCm2PerDamage);

    /// <summary>
    /// Water coming in through a hole, in cubic metres a second: the hole's area, times the discharge share, times the speed water reaches from
    /// the sea's pressure at that depth, the square root of twice gravity times the depth [S: Torricelli's law]. Deeper is worse, by the square root
    /// (SF19). None at the surface: her holes are taken to be above the water there [A; she founders on the surface only by the loss slice, LS5].
    /// </summary>
    public static double InflowCubicMetresPerSecond(double holeCm2, double depthMetres)
    {
        if (holeCm2 <= 0 || depthMetres <= 0) return 0;
        double area = holeCm2 / 10_000.0;
        return Discharge * area * Math.Sqrt(2 * Gravity * depthMetres);
    }

    /// <summary>What a compartment holds, in cubic metres: its free floor cells times the deck height (a cell is taken as a square metre [A]).</summary>
    public static double Volume(int floorCells) => Math.Max(0, floorCells) * DeckHeightMetres;

    /// <summary>The mass of so much sea water, in kilograms.</summary>
    public static double WaterKg(double cubicMetres) => Math.Max(0, cubicMetres) * SeaWaterTonnesPerCubicMetre * 1000;

    /// <summary>
    /// Where the water goes (SF20). A shut compartment keeps what comes in, up to its own volume. Every compartment not shut is one pool through its
    /// open doors: the water coming into any of them spreads over all of them, up to their volumes together. Given each compartment's volume, its
    /// water now, whether it is shut and what comes in this step, returns each one's water after the step, the pool shared by volume.
    /// </summary>
    public static double[] Flood(IReadOnlyList<double> volumes, IReadOnlyList<double> water, IReadOnlyList<bool> shut, IReadOnlyList<double> inflow)
    {
        int n = volumes.Count;
        var after = new double[n];
        double poolWater = 0, poolVolume = 0;
        for (int i = 0; i < n; i++)
        {
            if (shut[i])
            {
                after[i] = Math.Min(volumes[i], Math.Max(0, water[i] + inflow[i]));
                continue;
            }
            poolWater += Math.Max(0, water[i] + inflow[i]);
            poolVolume += volumes[i];
        }
        double level = poolVolume <= 0 ? 0 : Math.Min(1, poolWater / poolVolume);
        for (int i = 0; i < n; i++)
            if (!shut[i]) after[i] = volumes[i] * level;
        return after;
    }

    /// <summary>How fast her pumps take water out, cubic metres a second [A: a main drain pump of about 250 m³ an hour], once the hole is mended or
    /// she is on the surface.</summary>
    public const double PumpCubicMetresPerSecond = 0.07;
}
