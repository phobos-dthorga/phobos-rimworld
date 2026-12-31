using System;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// What a dry dock's water looks like as it comes and goes, game-free (Framework 0.1051.0; docs/development/boats-and-submarines/dock-looks.md, DL10 to DL17).
/// The basin's cells turn to water in lots of about eighteen, one lot at each of the gate's looks (250 ticks). Between two looks this carries the water's edge
/// smoothly from where it is to where the pumps will have it at the next, so the eye follows a front and not blocks. Looks only: which cells are water is
/// <see cref="DryDockRule"/>'s and the map's.
/// </summary>
public static class DockWaterRule
{
    /// <summary>How far the front runs ahead in the middle of the basin, over its sides, in rows [A].</summary>
    public const double Tongue = 0.9;

    /// <summary>The hours half a millimetre of water takes to dry off a floor in a mild room (20 °C) with no wind: Penman's 0.26 mm a day for each hPa the air
    /// is short of full, and the air 60 % full [A], so 9.4 hPa short, 2.4 mm a day.</summary>
    public const double HoursInMildRoom = 5.0;

    /// <summary>How much faster each metre a second of wind dries it, over still air (Penman's wind term, 0.54).</summary>
    public const double WindDries = 0.54;

    /// <summary>How many rows of water the basin holds on the whole, at a moment between two looks.</summary>
    /// <param name="flooded">The cells that are water now.</param>
    /// <param name="lot">The cells of the lot the front is passing over: the next one while flooding, the last one while draining.</param>
    /// <param name="over">How much of that lot is under water, 0 to 1: it rises to the next look while flooding, and falls to it while draining.</param>
    public static double Rows(int flooded, double lot, double over, int width, int length) =>
        width <= 0 ? 0 : Math.Clamp((flooded + lot * Math.Clamp(over, 0, 1)) / width, 0, length);

    /// <summary>How many rows of a column are water now, by its place in the order a row fills in (<see cref="DryDockRule.FromTheMiddle"/>).</summary>
    public static int Edge(int flooded, int width, int rankOfColumn) => width <= 0 ? 0 : flooded / width + (rankOfColumn < flooded % width ? 1 : 0);

    /// <summary>
    /// How far in from the gate the front lies at a place across the basin (0 one side, 1 the other). It bulges in the middle, by a curve whose mean is nothing, so
    /// the front as a whole holds as much water as <paramref name="rows"/> says.
    /// </summary>
    public static double Front(double rows, double across, int length)
    {
        double x = 2 * Math.Clamp(across, 0, 1) - 1;
        // The mean of 1 - x² from side to side is two thirds.
        return Math.Clamp(rows + Tongue * (1 - x * x - 2.0 / 3.0), 0, length);
    }

    /// <summary>How white the water is, 0 to 1: the pumps' pace now against the dock's own, never more than one half over it.</summary>
    public static double Strength(double cellsPerHour, double dockCellsPerHour) =>
        dockCellsPerHour <= 0 ? 0 : Math.Clamp(cellsPerHour / dockCellsPerHour, 0, 1.5);

    /// <summary>How wet a floor still is after some hours, from 1 as the water leaves it to 0 when dry: by the air's warmth (<see cref="DryingRule"/>) and the wind
    /// over it. While rain or snow falls on it, it stays as it is.</summary>
    public static float Dry(float wet, double hours, double celsius, double windMetresPerSecond, bool rainedOn)
    {
        double pace = DryingRule.Pace(celsius, rainedOn) * (1 + WindDries * Math.Max(0, windMetresPerSecond));
        return 1f - DryingRule.Advance(1f - Math.Clamp(wet, 0f, 1f), hours, HoursInMildRoom, pace);
    }

    /// <summary>
    /// How far up a boat on the floor has come, 0 to 1 (DL26, a look): nothing until the water has gone some way along her, all of it once it has passed her, and then back to
    /// nothing as she settles, so she is drawn at her own size at rest. Real boats come up all at once near the end; this is stretched, to be seen [A].
    /// </summary>
    /// <param name="rows">The rows of water in the basin.</param>
    /// <param name="first">Her first row, from the gate.</param>
    /// <param name="end">The row just past her last.</param>
    /// <param name="settled">How far she has settled since the dock was full, 0 to 1.</param>
    public static double Lift(double rows, double first, double end, double settled)
    {
        static double Ease(double x)
        {
            x = Math.Clamp(x, 0, 1);
            return x * x * (3 - 2 * x);
        }
        if (end <= first) return 0;
        const double beginsAt = 0.4;
        return Ease(((rows - first) / (end - first) - beginsAt) / (1 - beginsAt)) * (1 - Ease(settled));
    }

    /// <summary>One point of a whirl over a pump's intake: where it is from the middle, and the way the water goes there, in degrees clockwise from north.</summary>
    /// <param name="turn">How far round, in degrees.</param>
    /// <param name="radius">How far out, in cells.</param>
    /// <param name="inward">How much of its way is inward and not round, in degrees: 0 a plain circle, 90 straight in.</param>
    public static (double x, double z, double way) Whirl(double turn, double radius, double inward)
    {
        double at = turn * Math.PI / 180;
        return (radius * Math.Sin(at), radius * Math.Cos(at), turn + 90 + inward);
    }
}
