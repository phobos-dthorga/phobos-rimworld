using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One plant or tank on the flow sheet: where it stands, how it stands, and the cell of the sheet it was given.</summary>
public sealed class SheetUnit
{
    /// <summary>Its middle in the yard: east, and north.</summary>
    public double East, North;
    public PlantCause Cause;
    /// <summary>The hours it has stood so.</summary>
    public double Hours;
    /// <summary>The stream it waits for, by its place in the list, or -1: the pipe or the hands that should fill its bare store.</summary>
    public int WaitsFor = -1;
    /// <summary>Its place on the sheet, from the left and from the top; <see cref="WorksSheetRule.Place"/> sets them.</summary>
    public int Column, Row;
}

/// <summary>One stream: a good, and the units it joins, by their places. A pipe's run is one; so is a good people carry from one unit to another.</summary>
public sealed class SheetStream
{
    public string Good = "";
    /// <summary>Carried by hand, not by pipe.</summary>
    public bool Carried;
    public readonly List<(int unit, PortRole role)> Ends = new();

    public bool Joins(int unit) => Ends.Exists(end => end.unit == unit);

    /// <summary>Joins a unit to it, once: one that both gives and takes the good is a holder of it.</summary>
    public void Join(int unit, PortRole role)
    {
        int at = Ends.FindIndex(end => end.unit == unit);
        if (at < 0) Ends.Add((unit, role));
        else if (Ends[at].role != role) Ends[at] = (unit, PortRole.Holds);
    }
}

/// <summary>What the sheet says at its top about what holds the works back.</summary>
public enum HoldupKind
{
    /// <summary>Every unit works, or is a store, or was switched off.</summary>
    None,
    /// <summary><see cref="Holdup.Root"/> stands for a reason of its own, and nothing else waits for it.</summary>
    Alone,
    /// <summary><see cref="Holdup.Waits"/> waits for a good because <see cref="Holdup.Root"/> stands.</summary>
    Waits,
    /// <summary>It waits for a good no unit on its stream makes or holds.</summary>
    NoMaker,
    /// <summary>It waits for a good whose makers all work: there is too little of it.</summary>
    TooLittle,
}

/// <summary>The unit that waits, the good's stream, and the unit the cause was found at; -1 where there is none.</summary>
public readonly record struct Holdup(HoldupKind Kind, int Waits = -1, int Stream = -1, int Root = -1);

/// <summary>A stream's line on the sheet: straight runs, each from a unit to the stream's middle, or one from unit to unit; and where its words may stand.</summary>
public sealed class SheetLine
{
    public int Stream;
    /// <summary>Each run's corners, from the unit that gives to the one that takes, with the unit each begins or ends at.</summary>
    public readonly List<(int unit, bool gives, List<(double x, double y)> points)> Runs = new();
    /// <summary>Where three or more meet, or null.</summary>
    public (double x, double y)? Middle;
}

/// <summary>The sizes a sheet is drawn at: a unit's box, and the gutters between the boxes the lines run in.</summary>
public readonly record struct SheetSizes(double BoxWidth, double BoxHeight, double GutterWidth, double GutterHeight, double Lane)
{
    public double Left(int column) => GutterWidth + column * (BoxWidth + GutterWidth);
    public double Top(int row) => GutterHeight + row * (BoxHeight + GutterHeight);
}

/// <summary>
/// The arithmetic of the flow sheet of a whole works (Framework 0.1026.0; docs/development/machines-and-chemistry/running-a-works.md, HM334 to HM339): which units
/// belong to it, where each stands on the sheet, how the lines run between them, and what holds the works back. Nobody lays a sheet out by hand. Game-free.
/// </summary>
public static class WorksSheetRule
{
    /// <summary>Units whose middles are this near each other across the yard, cells, stand in one column, and up the yard in one row.</summary>
    public const double Together = 5;

    /// <summary>The units joined to one by any stream, however many lie between, itself among them, in their own order (HM334).</summary>
    public static List<int> Whole(int from, int units, IReadOnlyList<SheetStream> streams)
    {
        var seen = new bool[units];
        var next = new Queue<int>();
        seen[from] = true;
        next.Enqueue(from);
        while (next.Count > 0)
        {
            int unit = next.Dequeue();
            foreach (SheetStream stream in streams)
            {
                if (!stream.Joins(unit)) continue;
                foreach ((int other, _) in stream.Ends)
                {
                    if (seen[other]) continue;
                    seen[other] = true;
                    next.Enqueue(other);
                }
            }
        }
        var whole = new List<int>();
        for (int i = 0; i < units; i++)
        {
            if (seen[i]) whole.Add(i);
        }
        return whole;
    }

    /// <summary>Whether goods people carry are a stream at all: something gives them, something takes them, and not every end is a tank.</summary>
    public static bool Joins(SheetStream carried)
    {
        int gives = 0, takes = 0, holds = 0;
        foreach ((_, PortRole role) in carried.Ends)
        {
            if (role == PortRole.Gives) gives++;
            else if (role == PortRole.Takes) takes++;
            else holds++;
        }
        return gives + takes > 0 && gives + holds > 0 && takes + holds > 0 && gives + takes + holds > 1;
    }

    /// <summary>
    /// What passed along a stream, from what its ends gave and took. All a pipe is given arrives, so the two are the same but for a plant built or loaded since, and
    /// the larger is the truer. What people carry may also have gone to the stockpile or come from it: no more than the smaller can have passed between them.
    /// </summary>
    public static double Passed(double given, double taken, bool carried) => carried ? Math.Min(given, taken) : Math.Max(given, taken);

    // ---- Where each stands (HM335) ----

    /// <summary>Gives each unit its place: as it stands in the yard, north up, with the empty ground between them taken out, and never two in one place.</summary>
    public static void Place(IReadOnlyList<SheetUnit> units)
    {
        int[] columns = Ranks(units, unit => unit.East), rows = Ranks(units, unit => -unit.North);
        var order = new List<int>();
        for (int i = 0; i < units.Count; i++) order.Add(i);
        order.Sort((a, b) => rows[a] != rows[b] ? rows[a].CompareTo(rows[b]) : columns[a] != columns[b] ? columns[a].CompareTo(columns[b])
            : units[a].East != units[b].East ? units[a].East.CompareTo(units[b].East) : a.CompareTo(b));
        var taken = new HashSet<(int, int)>();
        foreach (int i in order)
        {
            (units[i].Column, units[i].Row) = Free(taken, columns[i], rows[i]);
            taken.Add((units[i].Column, units[i].Row));
        }
        Close(units, unit => unit.Column, (unit, at) => unit.Column = at);
        Close(units, unit => unit.Row, (unit, at) => unit.Row = at);
    }

    /// <summary>A place, or, where two stand so near that they fall on one, the nearest free one to it: beside before below.</summary>
    static (int column, int row) Free(HashSet<(int, int)> taken, int column, int row)
    {
        if (!taken.Contains((column, row))) return (column, row);
        for (int away = 1; ; away++)
        {
            if (!taken.Contains((column + away, row))) return (column + away, row);
            if (!taken.Contains((column, row + away))) return (column, row + away);
        }
    }

    /// <summary>The rank of each unit along one way: those near the first of a rank share it.</summary>
    static int[] Ranks(IReadOnlyList<SheetUnit> units, Func<SheetUnit, double> along)
    {
        var order = new List<int>();
        for (int i = 0; i < units.Count; i++) order.Add(i);
        order.Sort((a, b) => along(units[a]) != along(units[b]) ? along(units[a]).CompareTo(along(units[b])) : a.CompareTo(b));
        var ranks = new int[units.Count];
        int rank = -1;
        double first = double.NegativeInfinity;
        foreach (int i in order)
        {
            if (along(units[i]) - first > Together)
            {
                rank++;
                first = along(units[i]);
            }
            ranks[i] = rank;
        }
        return ranks;
    }

    /// <summary>Takes out columns, or rows, nothing stands in.</summary>
    static void Close(IReadOnlyList<SheetUnit> units, Func<SheetUnit, int> get, Action<SheetUnit, int> set)
    {
        var used = new SortedSet<int>();
        foreach (SheetUnit unit in units) used.Add(get(unit));
        var to = new Dictionary<int, int>();
        foreach (int at in used) to[at] = to.Count;
        foreach (SheetUnit unit in units) set(unit, to[get(unit)]);
    }

    /// <summary>How large the sheet is, gutters round it.</summary>
    public static (double width, double height) Size(IReadOnlyList<SheetUnit> units, SheetSizes sizes)
    {
        int columns = 0, rows = 0;
        foreach (SheetUnit unit in units) (columns, rows) = (Math.Max(columns, unit.Column + 1), Math.Max(rows, unit.Row + 1));
        return (sizes.Left(columns), sizes.Top(rows));
    }

    // ---- The lines ----

    /// <summary>Counts what already runs in each gutter and ends at each side, so no two lines lie on each other.</summary>
    sealed class Lanes
    {
        readonly Dictionary<(char, int, int), int> used = new();

        /// <summary>The next free lane of a gutter or side: nothing, then one to each side in turn.</summary>
        public double Next(char kind, int at, int second = 0)
        {
            int n = used.GetValueOrDefault((kind, at, second));
            used[(kind, at, second)] = n + 1;
            return n % 2 == 0 ? n / 2 : -(n + 1) / 2;
        }
    }

    /// <summary>
    /// The square lines of the streams. They run only in the gutters between the boxes, so none goes through a unit: out of a unit's side, along the gutter beside it,
    /// across the one above or below, and in at the other's side. Three or more units meet at the stream's middle, on one lane of a gutter.
    /// </summary>
    public static List<SheetLine> Lines(IReadOnlyList<SheetUnit> units, IReadOnlyList<SheetStream> streams, SheetSizes sizes)
    {
        var lanes = new Lanes();
        var lines = new List<SheetLine>();
        for (int s = 0; s < streams.Count; s++)
        {
            SheetStream stream = streams[s];
            var line = new SheetLine { Stream = s };
            lines.Add(line);
            if (stream.Ends.Count == 2) Direct(line, units, stream, sizes, lanes);
            else if (stream.Ends.Count > 2) Star(line, units, stream, sizes, lanes);
        }
        return lines;
    }

    /// <summary>The unit a two-ended stream runs from: the giver, else the holder.</summary>
    static bool Gives(PortRole role, PortRole other) => role == PortRole.Gives || (role == PortRole.Holds && other == PortRole.Takes);

    static void Direct(SheetLine line, IReadOnlyList<SheetUnit> units, SheetStream stream, SheetSizes sizes, Lanes lanes)
    {
        ((int unit, PortRole role) from, (int unit, PortRole role) to) = (stream.Ends[0], stream.Ends[1]);
        if (Gives(to.role, from.role) && !Gives(from.role, to.role)) (from, to) = (to, from);
        SheetUnit a = units[from.unit], b = units[to.unit];
        // Which side each leaves by: the one that faces the other; in one column, both the right.
        int gutterA = b.Column >= a.Column ? a.Column + 1 : a.Column, gutterB = b.Column > a.Column ? b.Column : b.Column + 1;
        (double x, double y) start = Side(units, from.unit, gutterA, sizes, lanes), end = Side(units, to.unit, gutterB, sizes, lanes);
        var points = new List<(double, double)> { start };
        if (gutterA == gutterB)
        {
            double x = GutterX(gutterA, sizes, lanes);
            if (a.Row == b.Row && a.Column != b.Column) end.y = start.y;
            else
            {
                points.Add((x, start.y));
                points.Add((x, end.y));
            }
        }
        else
        {
            double xa = GutterX(gutterA, sizes, lanes), xb = GutterX(gutterB, sizes, lanes), y = GutterY(b.Row > a.Row ? b.Row : b.Row < a.Row ? b.Row + 1 : a.Row + 1, sizes, lanes);
            points.AddRange(new[] { (xa, start.y), (xa, y), (xb, y), (xb, end.y) });
        }
        points.Add(end);
        line.Runs.Add((from.unit, true, points));
    }

    static void Star(SheetLine line, IReadOnlyList<SheetUnit> units, SheetStream stream, SheetSizes sizes, Lanes lanes)
    {
        // The middle: the gutter to the right of the middle column, and the one under the middle row.
        var columns = new List<int>();
        var rows = new List<int>();
        foreach ((int unit, _) in stream.Ends)
        {
            columns.Add(units[unit].Column);
            rows.Add(units[unit].Row);
        }
        columns.Sort();
        rows.Sort();
        int gutter = columns[(columns.Count - 1) / 2] + 1, below = rows[(rows.Count - 1) / 2] + 1;
        double x = GutterX(gutter, sizes, lanes), y = GutterY(below, sizes, lanes);
        line.Middle = (x, y);
        foreach ((int unit, PortRole role) in stream.Ends)
        {
            int beside = units[unit].Column < gutter ? units[unit].Column + 1 : units[unit].Column;
            (double x, double y) side = Side(units, unit, beside, sizes, lanes);
            double along = beside == gutter ? x : GutterX(beside, sizes, lanes);
            var points = new List<(double, double)> { side, (along, side.y), (along, y) };
            if (along != x) points.Add((x, y));
            if (role != PortRole.Gives) points.Reverse();
            line.Runs.Add((unit, role == PortRole.Gives, points));
        }
    }

    static double GutterX(int gutter, SheetSizes sizes, Lanes lanes) => sizes.Left(gutter) - sizes.GutterWidth / 2 + Held(lanes.Next('x', gutter) * sizes.Lane, sizes.GutterWidth);

    static double GutterY(int gutter, SheetSizes sizes, Lanes lanes) => sizes.Top(gutter) - sizes.GutterHeight / 2 + Held(lanes.Next('y', gutter) * sizes.Lane, sizes.GutterHeight);

    /// <summary>A lane kept inside its gutter, however many there are.</summary>
    static double Held(double lane, double gutter) => Math.Clamp(lane, -gutter / 2 + 6, gutter / 2 - 6);

    /// <summary>The point on a unit's side at which a line leaves for the gutter beside it.</summary>
    static (double x, double y) Side(IReadOnlyList<SheetUnit> units, int unit, int gutter, SheetSizes sizes, Lanes lanes)
    {
        SheetUnit at = units[unit];
        bool right = gutter > at.Column;
        double y = sizes.Top(at.Row) + sizes.BoxHeight / 2 + Math.Clamp(lanes.Next(right ? 'r' : 'l', unit) * sizes.Lane, -sizes.BoxHeight / 2 + 6, sizes.BoxHeight / 2 - 6);
        return (sizes.Left(at.Column) + (right ? sizes.BoxWidth : 0), y);
    }

    /// <summary>
    /// Where each stream's words stand: on one of its own straight runs, clear of every unit and of the words placed before them; null where there is no room, and its
    /// number alone is then shown at its longest run.
    /// </summary>
    /// <param name="width">How wide a stream's words are, by its place.</param>
    public static List<(double x, double y)?> Words(IReadOnlyList<SheetUnit> units, IReadOnlyList<SheetLine> lines, SheetSizes sizes, Func<int, double> width, double height)
    {
        var taken = new List<(double x, double y, double w, double h)>();
        foreach (SheetUnit unit in units) taken.Add((sizes.Left(unit.Column), sizes.Top(unit.Row), sizes.BoxWidth, sizes.BoxHeight));
        (double most, double tall) = Size(units, sizes);
        var places = new List<(double x, double y)?>();
        foreach (SheetLine line in lines)
        {
            double w = width(line.Stream);
            (double x, double y)? found = null;
            foreach ((double x, double y) spot in Spots(line))
            {
                (double x, double y) at = (Math.Clamp(spot.x - w / 2, 0, Math.Max(0, most - w)), Math.Clamp(spot.y - height / 2, 0, Math.Max(0, tall - height)));
                if (taken.Exists(other => at.x < other.x + other.w && other.x < at.x + w && at.y < other.y + other.h && other.y < at.y + height)) continue;
                taken.Add((at.x, at.y, w, height));
                found = at;
                break;
            }
            places.Add(found);
        }
        return places;
    }

    /// <summary>The middle of a line's longest straight run: where its number stands when its words have no room.</summary>
    public static (double x, double y) Longest(SheetLine line)
    {
        List<(double x, double y)> spots = Spots(line);
        return spots.Count == 0 ? (0, 0) : spots[line.Middle == null || spots.Count == 1 ? 0 : 1];
    }

    /// <summary>The places along a line worth trying for its words: its middle, then along its straight runs, from their middles outward, the longest first.</summary>
    static List<(double x, double y)> Spots(SheetLine line)
    {
        var straight = new List<((double x, double y) a, (double x, double y) b)>();
        foreach ((_, _, List<(double x, double y)> points) in line.Runs)
        {
            for (int i = 1; i < points.Count; i++) straight.Add((points[i - 1], points[i]));
        }
        straight.Sort((a, b) => Long(b).CompareTo(Long(a)));
        var spots = new List<(double, double)>();
        if (line.Middle is { } middle) spots.Add(middle);
        foreach (double along in new[] { 0.5, 0.35, 0.65, 0.2, 0.8, 0.05, 0.95 })
        {
            foreach (((double x, double y) a, (double x, double y) b) in straight) spots.Add((a.x + (b.x - a.x) * along, a.y + (b.y - a.y) * along));
        }
        return spots;

        static double Long(((double x, double y) a, (double x, double y) b) run) => Math.Abs(run.a.x - run.b.x) + Math.Abs(run.a.y - run.b.y);
    }

    // ---- What holds it back (HM338) ----

    /// <summary>
    /// What to say first. A unit that waits for a good is followed up its stream to the unit that should give it, and on from there while that waits too, to the one
    /// that waits for nothing. The end of the longest such chain is told; with none, the unit that has stood longest for a reason of its own.
    /// One switched off by its player, or that nobody asks for heat, holds nothing back.
    /// </summary>
    public static Holdup HoldsBack(IReadOnlyList<SheetUnit> units, IReadOnlyList<SheetStream> streams)
    {
        var best = new Holdup(HoldupKind.None);
        int longest = -1;
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i].Cause != PlantCause.NoFeed) continue;
            (Holdup found, int steps) = Follow(i, units, streams);
            if (steps <= longest) continue;
            (best, longest) = (found, steps);
        }
        if (longest >= 0) return best;
        double hours = -1;
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i].Cause is PlantCause.None or PlantCause.Working or PlantCause.SwitchedOff or PlantCause.NoTakers or PlantCause.NoHeat or PlantCause.NotCalled || units[i].Hours <= hours) continue;
            (best, hours) = (new Holdup(HoldupKind.Alone, Root: i), units[i].Hours);
        }
        return best;
    }

    /// <summary>Follows one that waits up the lines. What is told is the last link: the unit whose good stopped coming, and the one that should give it.</summary>
    static (Holdup, int steps) Follow(int from, IReadOnlyList<SheetUnit> units, IReadOnlyList<SheetStream> streams)
    {
        var been = new HashSet<int> { from };
        int at = from, steps = 0;
        var link = new Holdup(HoldupKind.Alone, Root: from);
        while (units[at].WaitsFor is >= 0 and int waits)
        {
            int maker = -1, makers = 0;
            foreach ((int unit, PortRole role) in streams[waits].Ends)
            {
                if (unit == at || role == PortRole.Takes) continue;
                // A tank on the stream is bare too, or the unit would not wait: what fills it is what matters.
                if (role == PortRole.Holds && units[unit].Cause == PlantCause.None) continue;
                makers++;
                if (units[unit].Cause != PlantCause.Working && (maker < 0 || Worse(units[unit], units[maker]))) maker = unit;
            }
            if (maker < 0) return (new Holdup(makers == 0 ? HoldupKind.NoMaker : HoldupKind.TooLittle, at, waits, at), steps);
            link = new Holdup(HoldupKind.Waits, at, waits, maker);
            steps++;
            // Two that wait for each other: the round ends where it began.
            if (units[maker].Cause != PlantCause.NoFeed || !been.Add(maker)) break;
            at = maker;
        }
        return (link, steps);
    }

    /// <summary>Of two makers that stand, the one to follow: one that waits itself, for the cause lies further up; else the one that has stood longer.</summary>
    static bool Worse(SheetUnit a, SheetUnit b) =>
        (a.Cause == PlantCause.NoFeed) != (b.Cause == PlantCause.NoFeed) ? a.Cause == PlantCause.NoFeed : a.Hours > b.Hours;
}
