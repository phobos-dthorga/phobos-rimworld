using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What builds up in a large plant as it works (Framework 0.1027.0; docs/development/machines-and-chemistry/running-a-works.md, HM345 to HM348): coke in a furnace's
/// tubes, scale in a boiler. Every figure is authored, for the owner to revise.
/// </summary>
public class FoulingSpec
{
    /// <summary>What it is, for the player: "coke".</summary>
    public string label = "";
    /// <summary>The device whose work brings it: it builds by what passes, never by the calendar.</summary>
    public string device = "";
    /// <summary>The run between turnarounds, days of that device's work at the rating the blueprint gives it.</summary>
    public double runDays = 120;
    /// <summary>For a heat main, which has no most of its own: the kilowatts it gives at full work.</summary>
    public double fullKilowatts;
    /// <summary>What a plant fouled full changes: each figure is multiplied by its times, and by as much of it as the plant is fouled.</summary>
    public List<FoulingEffect> does = new();
    /// <summary>The foulest part: the one that fails when the turnaround is put off to twice the run (HM352).</summary>
    public string fails = "";
    /// <summary>What a plant fouled full makes less and burns more for each kilogram, as shares, for its window to say. What it does comes of <see cref="does"/>; a test holds the two together.</summary>
    public double makesLess, burnsMore;
}

public class FoulingEffect
{
    public string at = "";
    public PlantFigure figure;
    public double times = 1;
}

/// <summary>
/// How a plant fouls, and what comes of putting its turnaround off (HM345 to HM352). Its dirt is counted in runs: one is what a run between turnarounds brings, and at
/// two it is fouled full. It then loses no more output, and its foulest part fails; mended, that part fails again each half run more. Nothing is drawn by lot, so the
/// day can be told long before. Game-free.
/// </summary>
public static class FoulingRule
{
    /// <summary>The runs at which it is due, and at which it is fouled full and its foulest part fails.</summary>
    public const double Due = 1, Full = 2;
    /// <summary>The runs from one failure to the next while nobody cleans it. Authored.</summary>
    const double Again = 0.5;
    /// <summary>The hours over which its pace is smoothed, so a day's stop does not move the date by a season.</summary>
    const double PaceHours = 120;

    /// <summary>How fouled it is, 0 to 1.</summary>
    public static double Dirt(double runs) => Math.Clamp(runs / Full, 0, 1);

    /// <summary>What a fouled plant multiplies a figure by.</summary>
    public static double Effect(double times, double runs) => 1 + (times - 1) * Dirt(runs);

    /// <summary>The runs at which its foulest part next fails, having failed so many times since it was last clean.</summary>
    public static double FailsAt(int failures) => Full + Math.Max(0, failures) * Again;

    /// <summary>The runs these hours bring, its device working at <paramref name="pace"/> times its blueprint's rating.</summary>
    public static double Brings(FoulingSpec spec, double pace, double hours) => Math.Max(0, pace) * hours / 24 / spec.runDays;

    /// <summary>Its pace, runs a day, once these hours at <paramref name="now"/> have been counted in; the first figure is taken as it is.</summary>
    public static double Smoothed(double before, double now, double hours) => before < 0 ? now : before + (now - before) * (1 - Math.Exp(-hours / PaceHours));

    /// <summary>The days until it has come to these runs at its pace: 0 when it has, infinity for one that stands still.</summary>
    public static double DaysTo(double runs, double at, double runsPerDay) => runs >= at ? 0 : runsPerDay <= 1e-9 ? double.PositiveInfinity : (at - runs) / runsPerDay;

    public static void Check(PlantSpec spec, List<string> problems, Action<string, PlantFigure, string> target)
    {
        if (spec.fouling is not { } fouling) return;
        const string who = "its fouling";
        if (fouling.label == "") problems.Add(who + " has no name");
        if (spec.Device(fouling.device) < 0) problems.Add(who + " builds with no device of the plant");
        else if (spec.devices[spec.Device(fouling.device)].rating <= 0) problems.Add(who + " builds with a device of no rating");
        else if (spec.devices[spec.Device(fouling.device)].kind == ProcessDeviceKind.Main && fouling.fullKilowatts <= 0) problems.Add(who + " builds with a heat main and does not say what full work is");
        if (fouling.runDays <= 0) problems.Add(who + " has no run between turnarounds");
        if (fouling.does.Count == 0) problems.Add(who + " changes nothing");
        foreach (FoulingEffect effect in fouling.does) target(effect.at, effect.figure, who);
        if (fouling.makesLess is < 0 or >= 1 || fouling.burnsMore < 0 || fouling.makesLess + fouling.burnsMore <= 0) problems.Add(who + " does not say what it costs");
        if (spec.Part(fouling.fails) < 0) problems.Add(who + " breaks no part of the plant");
    }
}

/// <summary>What stage a turnaround is at. The numbers are never saved: a save names them.</summary>
public enum TurnaroundStage
{
    None,
    /// <summary>Its day is set, and its goods are brought beforehand. The plant works on.</summary>
    Planned,
    /// <summary>Shut, and too hot to open.</summary>
    Cooling,
    Opening,
    Cleaning,
    Mending,
    Closing,
}

/// <summary>The sums of a turnaround (Framework 0.1027.0; HM349 to HM351). Game-free.</summary>
public static class TurnaroundRule
{
    /// <summary>What making every part good at once takes, of what mending each alone would (HM350). Authored.</summary>
    public const double Share = 0.6;
    /// <summary>It may be opened below this heat, °C.</summary>
    public const double OpensBelow = 60;
    /// <summary>A shut plant's heat goes with this time constant beside what its walls lose, hours: it is drained and blown through. Authored.</summary>
    public const double CoolHours = 4;

    public static int Goods(int mendedAlone) => mendedAlone <= 0 ? 0 : (int)Math.Ceiling(mendedAlone * Share - 1e-6);

    /// <summary>The days it stands, with these hands at the ordinary speed for half of each day, and half a day to cool.</summary>
    public static double Days(double work, int hands) => 0.5 + Math.Max(0, work) / StagedBuildRule.WorkPerPersonDay / Math.Max(1, hands);

    /// <summary>Days from today to the day after the usual first frost of autumn, both counted from midwinter: when the harvest is in.</summary>
    public static int DaysToHarvestIn(int today, int usualAutumn)
    {
        int days = (usualAutumn + 1 - today) % FrostCalendarRule.DaysAYear;
        return days < 0 ? days + FrostCalendarRule.DaysAYear : days;
    }
}

/// <summary>One thing that stands on or by a plant that is open: its picture's name, its middle in cells from the plant's own, its size and its turn.</summary>
public readonly record struct ScaffoldPiece(string Picture, double X, double Z, double W, double H, double Turn);

/// <summary>
/// The scaffold over a plant that is open for its turnaround (Framework 0.1027.0): one set of pictures laid out to fit a plant of any size, a walkway along its front
/// and, on a large one, its left side, an open hatch, a hoist, a sheet and the tools. It hides about a third of the plant. Game-free.
/// </summary>
public static class ScaffoldRule
{
    /// <summary>How deep a walkway is, cells, and how long its picture is for its depth.</summary>
    public const double Deep = 0.62, Long = 256.0 / 89;
    /// <summary>A plant narrower than this has a walkway along its front alone, so that most of it stays in sight.</summary>
    const int TwoSides = 4;

    public static List<ScaffoldPiece> Pieces(int width, int depth)
    {
        var pieces = new List<ScaffoldPiece>();
        double left = -width / 2.0 + Deep / 2 + 0.08, front = -depth / 2.0 + Deep / 2 + 0.08, right = width / 2.0 - 0.08, back = depth / 2.0 - 0.08;
        Walk(pieces, left + Deep / 2, right, front, across: true);
        if (Math.Min(width, depth) >= TwoSides) Walk(pieces, front + Deep / 2, back, left, across: false);
        pieces.Add(new ScaffoldPiece("Corner", left, front, Deep, Deep, 0));
        double middleX = (left + right) / 2, middleZ = (front + back) / 2, small = Math.Min(width, depth);
        pieces.Add(new ScaffoldPiece("Hatch", middleX - 0.1 * width, middleZ + 0.05 * depth, Math.Min(1, 0.3 * small), Math.Min(1, 0.3 * small), 0));
        double hoist = Math.Min(1.5, 0.42 * small), sheet = Math.Min(0.95, 0.27 * small);
        pieces.Add(new ScaffoldPiece("Hoist", right - hoist / 2, back - hoist / 2, hoist, hoist, 0));
        pieces.Add(new ScaffoldPiece("Tarpaulin", right - sheet / 2 - 0.05, front + Deep / 2 + sheet * 0.5, sheet, sheet * 166 / 192, 0));
        pieces.Add(new ScaffoldPiece("Gear", middleX, front, 0.5, 0.5, 0));
        return pieces;
    }

    /// <summary>A run of walkway made of as many lengths as fit, each stretched a little to fill it.</summary>
    static void Walk(List<ScaffoldPiece> pieces, double from, double to, double at, bool across)
    {
        double length = to - from;
        if (length <= 0.1) return;
        int lengths = Math.Max(1, (int)Math.Round(length / (Deep * Long)));
        double each = length / lengths;
        for (int i = 0; i < lengths; i++)
        {
            double middle = from + each * (i + 0.5);
            pieces.Add(across ? new ScaffoldPiece("Walkway", middle, at, each, Deep, 0) : new ScaffoldPiece("Walkway", at, middle, each, Deep, 90));
        }
    }
}
