using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// Framework 0.782.0 (docs/development/strategic-submarine-hull.md, "Her plan, as data", SB13 and SB72): a hull plan read from its rows, game-free.
// The Def that carries it is PhobosHullPlanDef (src/PhobosFramework.Vehicles/Rooms/HullPlans.cs); her plan is D'thorga Submarines' PhobosSubmarines_HerPlan.
// Nothing here names a submarine: the large workboat, a bunker or an orbital station takes a plan the same way.

/// <summary>What kind of use a place on a plan is suited to: advice on the plan, never a rule (SB14).</summary>
public enum HullPlaceKind
{
    Living,
    Stores,
    Working,
}

/// <summary>A span of the plan's cells by its columns (from the left, 0 first) and its rows (from the top, 0 first, as the rows are written).</summary>
public readonly record struct HullSpan(int ColumnFrom, int ColumnTo, int RowFrom, int RowTo)
{
    public bool Contains(int column, int row) => column >= ColumnFrom && column <= ColumnTo && row >= RowFrom && row <= RowTo;
    public int Cells => (ColumnTo - ColumnFrom + 1) * (RowTo - RowFrom + 1);
}

/// <summary>One compartment as its Def gives it: its key, its span and the part of the hull outside it answers to (SB42).</summary>
public sealed record HullCompartmentInput(string Key, string Columns, string Rows, string OutsidePart);

/// <summary>One place of advice as its Def gives it.</summary>
public sealed record HullPlaceInput(string Label, HullPlaceKind Kind, string Columns, string Rows);

/// <summary>A compartment, read.</summary>
public sealed class HullCompartment
{
    public string Key = "";
    public string OutsidePart = "";
    public HullSpan Span;
    /// <summary>Its free floor cells, as (column, row).</summary>
    public readonly List<(int Column, int Row)> Floor = new();
    /// <summary>The doors and hatches on its edge, as (column, row): its ways in and out.</summary>
    public readonly List<(int Column, int Row)> Ways = new();
}

/// <summary>A hull plan read from its rows: every cell's mark, its compartments, its places and its hatches, with anything wrong in <see cref="Problems"/>.</summary>
public sealed class HullPlan
{
    public const char Floor = '.';

    public int Width;
    public int Length;
    /// <summary>Each cell's mark, [column, row], rows from the top as written.</summary>
    public char[,] Marks = new char[0, 0];
    public readonly List<HullCompartment> Compartments = new();
    public readonly List<(string Label, HullPlaceKind Kind, HullSpan Span)> Places = new();
    /// <summary>Each hatch's cell, by the hatch's key ("outside" for the way to the world outside her, else the room it leads to).</summary>
    public readonly Dictionary<string, (int Column, int Row)> Hatches = new();
    public readonly List<string> Problems = new();
    public int FloorCells;

    public bool Valid => Problems.Count == 0;

    public char At(int column, int row) => column >= 0 && column < Width && row >= 0 && row < Length ? Marks[column, row] : '\0';

    public bool IsFloor(int column, int row) => At(column, row) == Floor;

    /// <summary>The compartment a cell lies in, or null.</summary>
    public HullCompartment? CompartmentAt(int column, int row)
    {
        foreach (HullCompartment compartment in Compartments)
            if (compartment.Span.Contains(column, row)) return compartment;
        return null;
    }

    /// <summary>The plan's middle, in cells, as (column, row): where weight sits even (SH19, SH20, SH29).</summary>
    public (float Column, float Row) Middle => ((Width - 1) / 2f, (Length - 1) / 2f);
}

/// <summary>
/// Reads a hull plan (SB13): its rows written bow first, one character a cell. <c>.</c> is free floor, the player's; every other mark is named by
/// the plan's Def, either as a fixed piece (her wall, a bulkhead, a watertight door, a tube, a station) or as a hatch. A plan is checked for what
/// would make a boat nobody can live in: a mark nobody named, a hatch twice or never, a compartment off the plan or over another, free floor in
/// no compartment, a compartment with no way in, and floor nobody can walk to from the way outside. Game-free.
/// </summary>
public static class HullPlanRule
{
    /// <summary>The key of the hatch that leads out of her to the world (her hatch to her berth). A room with none is reached from another room.</summary>
    public const string Outside = "outside";

    /// <param name="rows">The plan, bow first.</param>
    /// <param name="pieces">Each fixed piece's mark, and whether people pass through it (a door).</param>
    /// <param name="hatches">Each hatch's mark and key.</param>
    public static HullPlan Parse(IReadOnlyList<string>? rows, IReadOnlyDictionary<char, bool> pieces, IReadOnlyDictionary<char, string> hatches,
        IReadOnlyList<HullCompartmentInput>? compartments = null, IReadOnlyList<HullPlaceInput>? places = null)
    {
        var plan = new HullPlan();
        if (rows == null || rows.Count == 0 || string.IsNullOrEmpty(rows[0]))
        {
            plan.Problems.Add("has no rows");
            return plan;
        }
        plan.Width = rows[0].Length;
        plan.Length = rows.Count;
        plan.Marks = new char[plan.Width, plan.Length];
        var hatchSeen = new Dictionary<char, int>();
        for (int row = 0; row < rows.Count; row++)
        {
            string text = rows[row] ?? "";
            if (text.Length != plan.Width)
            {
                plan.Problems.Add($"row {row + 1} is {text.Length} wide, the first {plan.Width}");
                continue;
            }
            for (int column = 0; column < text.Length; column++)
            {
                char mark = text[column];
                plan.Marks[column, row] = mark;
                if (mark == HullPlan.Floor)
                {
                    plan.FloorCells++;
                    continue;
                }
                if (hatches.TryGetValue(mark, out string? key))
                {
                    hatchSeen[mark] = hatchSeen.TryGetValue(mark, out int n) ? n + 1 : 1;
                    plan.Hatches[key] = (column, row);
                    continue;
                }
                if (!pieces.ContainsKey(mark)) plan.Problems.Add($"row {row + 1} has '{mark}', which the plan names as no piece or hatch");
            }
        }
        foreach (KeyValuePair<char, string> hatch in hatches)
        {
            int seen = hatchSeen.TryGetValue(hatch.Key, out int n) ? n : 0;
            if (seen != 1) plan.Problems.Add($"has its hatch '{hatch.Key}' ({hatch.Value}) {seen} times, not once");
        }
        if (hatches.Count == 0) plan.Problems.Add("has no hatch: nobody could come in");
        if (!plan.Valid) return plan;

        ReadCompartments(plan, pieces, compartments);
        ReadPlaces(plan, places);
        CheckWalkable(plan, pieces);
        return plan;
    }

    /// <summary>Reads a span written "1-7" (or "4" for one) into its first and last, or false.</summary>
    public static bool TryRange(string? text, out int from, out int to)
    {
        from = to = -1;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string[] parts = text!.Split('-');
        if (parts.Length == 1 && int.TryParse(parts[0].Trim(), out from))
        {
            to = from;
            return from >= 0;
        }
        return parts.Length == 2 && int.TryParse(parts[0].Trim(), out from) && int.TryParse(parts[1].Trim(), out to) && from >= 0 && to >= from;
    }

    static bool TrySpan(HullPlan plan, string what, string columns, string rows, out HullSpan span)
    {
        span = default;
        if (!TryRange(columns, out int c0, out int c1) || !TryRange(rows, out int r0, out int r1))
        {
            plan.Problems.Add($"{what} has columns '{columns}' and rows '{rows}', not two spans such as 1-7");
            return false;
        }
        if (c1 >= plan.Width || r1 >= plan.Length)
        {
            plan.Problems.Add($"{what} runs off the plan ({plan.Width} by {plan.Length})");
            return false;
        }
        span = new HullSpan(c0, c1, r0, r1);
        return true;
    }

    static void ReadCompartments(HullPlan plan, IReadOnlyDictionary<char, bool> pieces, IReadOnlyList<HullCompartmentInput>? compartments)
    {
        if (compartments == null || compartments.Count == 0)
        {
            plan.Problems.Add("has no compartment");
            return;
        }
        var keys = new HashSet<string>();
        foreach (HullCompartmentInput input in compartments)
        {
            string what = $"compartment '{input.Key}'";
            if (string.IsNullOrEmpty(input.Key) || !keys.Add(input.Key)) plan.Problems.Add($"has a compartment with no key, or a key twice ('{input.Key}')");
            if (!TrySpan(plan, what, input.Columns, input.Rows, out HullSpan span)) continue;
            foreach (HullCompartment other in plan.Compartments)
                if (Overlap(span, other.Span)) plan.Problems.Add($"{what} lies over compartment '{other.Key}'");
            var compartment = new HullCompartment { Key = input.Key, OutsidePart = input.OutsidePart ?? "", Span = span };
            for (int column = span.ColumnFrom; column <= span.ColumnTo; column++)
                for (int row = span.RowFrom; row <= span.RowTo; row++)
                    if (plan.IsFloor(column, row)) compartment.Floor.Add((column, row));
            if (compartment.Floor.Count == 0) plan.Problems.Add($"{what} holds no free floor");
            plan.Compartments.Add(compartment);
        }
        if (!plan.Valid) return;
        for (int column = 0; column < plan.Width; column++)
            for (int row = 0; row < plan.Length; row++)
                if (plan.IsFloor(column, row) && plan.CompartmentAt(column, row) == null)
                    plan.Problems.Add($"has free floor at column {column}, row {row} in no compartment");
        // Each compartment's ways: a door or hatch touching its floor. One compartment alone needs only its hatch.
        foreach (HullCompartment compartment in plan.Compartments)
        {
            var ways = new HashSet<(int, int)>();
            foreach ((int column, int row) in compartment.Floor)
            {
                foreach ((int dc, int dr) in Sides)
                {
                    int c = column + dc, r = row + dr;
                    char mark = plan.At(c, r);
                    bool door = pieces.TryGetValue(mark, out bool passes) && passes;
                    bool hatch = plan.Hatches.ContainsValue((c, r));
                    if ((door || hatch) && ways.Add((c, r))) compartment.Ways.Add((c, r));
                }
            }
            if (compartment.Ways.Count == 0) plan.Problems.Add($"compartment '{compartment.Key}' has no door or hatch");
        }
    }

    static void ReadPlaces(HullPlan plan, IReadOnlyList<HullPlaceInput>? places)
    {
        if (places == null) return;
        foreach (HullPlaceInput input in places)
        {
            if (TrySpan(plan, $"place '{input.Label}'", input.Columns, input.Rows, out HullSpan span)) plan.Places.Add((input.Label, input.Kind, span));
        }
    }

    static readonly (int, int)[] Sides = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    static bool Overlap(HullSpan a, HullSpan b) =>
        a.ColumnFrom <= b.ColumnTo && b.ColumnFrom <= a.ColumnTo && a.RowFrom <= b.RowTo && b.RowFrom <= a.RowTo;

    /// <summary>
    /// Every free floor cell can be walked to from a hatch: through floor, doors and hatches, never through a fixed piece that blocks. From the
    /// hatch outside where the plan has one, else from its first hatch (a room reached from another room).
    /// </summary>
    static void CheckWalkable(HullPlan plan, IReadOnlyDictionary<char, bool> pieces)
    {
        if (plan.Hatches.Count == 0) return;
        (int Column, int Row) start = plan.Hatches.TryGetValue(Outside, out var outside) ? outside : First(plan.Hatches);
        var seen = new bool[plan.Width, plan.Length];
        var next = new Queue<(int, int)>();
        seen[start.Column, start.Row] = true;
        next.Enqueue(start);
        int reached = 0;
        while (next.Count > 0)
        {
            (int column, int row) = next.Dequeue();
            if (plan.IsFloor(column, row)) reached++;
            foreach ((int dc, int dr) in Sides)
            {
                int c = column + dc, r = row + dr;
                if (c < 0 || r < 0 || c >= plan.Width || r >= plan.Length || seen[c, r]) continue;
                char mark = plan.Marks[c, r];
                bool passes = mark == HullPlan.Floor || plan.Hatches.ContainsValue((c, r)) || (pieces.TryGetValue(mark, out bool door) && door);
                if (!passes) continue;
                seen[c, r] = true;
                next.Enqueue((c, r));
            }
        }
        if (reached < plan.FloorCells) plan.Problems.Add($"has {plan.FloorCells - reached} cells of free floor nobody can walk to from its hatch");
    }

    static (int, int) First(Dictionary<string, (int, int)> hatches)
    {
        foreach ((int, int) cell in hatches.Values) return cell;
        return (0, 0);
    }

    /// <summary>
    /// The cell of her hull outside (along her length, 0 her stern) that a plan row answers to (SB42): her plan is longer inside than her hull
    /// outside (the scaled hull, the owner's choice of 15 Dec 2026), so a row is stretched onto the hull's length. Row 0 is her bow.
    /// </summary>
    public static int OutsideCell(int row, int planLength, int hullLength)
    {
        if (planLength <= 1 || hullLength <= 1) return 0;
        float fromBow = Math.Clamp(row, 0, planLength - 1) / (float)(planLength - 1);
        return (int)Math.Round((1f - fromBow) * (hullLength - 1));
    }
}
