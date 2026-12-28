using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The bench work behind a set of figures (Radio 0.582.0, RW8): how skilled the hands were (Intellectual, 0 to 20), how good the bench (its research speed, 1 for a plain full-speed one),
/// and how many hours it took.
/// </summary>
public readonly record struct BenchCare(double Skill, double Bench, double Hours);

/// <summary>
/// Whose figures are right when two sets do not agree (Radio 0.582.0; docs/development/research-letters-and-payback.md, RW8). <b>Never a coin.</b> Game-free.
/// <para>The reasoning is the ordinary one for repeated measurement: the error of a mean falls with the square root of how many times the thing was measured, so with the hours; and one
/// measurement's own error is the smaller the surer the hand and the better the instrument. The square root is real statistics; that skill and bench each divide the error is a simplification,
/// and the town's figures are authored.</para>
/// </summary>
public static class FiguresRule
{
    /// <summary>How near the truth a set of figures lies: the larger, the smaller its error. Never nought, so that work nobody measured still counts for something.</summary>
    public static double Sureness(BenchCare work) => Math.Max(0.5, work.Skill) * Math.Max(0.1, work.Bench) * Math.Sqrt(Math.Max(0.1, work.Hours));

    /// <summary>Whether ours were the right ones. Equal work is ours: the colony ran it twice.</summary>
    public static bool OursRight(BenchCare ours, BenchCare theirs) => Sureness(ours) >= Sureness(theirs);

    /// <summary>An average kept as work comes in: <paramref name="was"/> over <paramref name="work"/> points, and <paramref name="now"/> over <paramref name="more"/> of them.</summary>
    public static double Mean(double was, double work, double now, double more) => more <= 0 ? was : work <= 0 || was <= 0 ? now : (was * work + now * more) / (work + more);

    /// <summary>How many hours stand behind so many points of work, at so many an hour.</summary>
    public static double Hours(double points, double pointsPerHour) => pointsPerHour <= 0 ? 0 : Math.Max(0, points) / pointsPerHour;

    /// <summary>How much surer a town's researcher is in one of its own fields, in levels [authored].</summary>
    public const int FieldLevels = 3;

    /// <summary>
    /// The skill of a town's researcher [authored]: 5 before the Middle Ages, 7 in them, and as good as the faction's other learned people after that (<paramref name="learned"/>, the level its doctors
    /// have); better in a city and less in a village (<paramref name="size"/> levels), and better in the town's own field.
    /// </summary>
    public static int TownSkill(int techLevel, int learned, int size, bool goodAt) => Math.Clamp((techLevel switch { < 3 => 5, 3 => 7, _ => learned }) + size + (goodAt ? FieldLevels : 0), 1, 20);

    /// <summary>A town's bench: the game's simple research bench before industry, its hi-tech one from then on.</summary>
    public static double TownBench(int techLevel) => techLevel < 4 ? 0.75 : 1.0;
}
