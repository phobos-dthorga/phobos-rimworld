using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// Soot on an aerial that stands at the mouth of a stack, game-free (Radio 0.634.0, slice hm-s12.4; docs/development/machines-and-chemistry/tall-things.md, HM427).
/// Soot is carbon: a coat of it over an insulator leaks a little of the signal away, sending and hearing alike. Every figure here is authored.
/// </summary>
public static class StackSootRule
{
    /// <summary>What a coat as thick as it gets costs, in dB each way.</summary>
    public const double WorstDb = 3.0;
    /// <summary>Days of one whole unit's unwashed smoke to grow that coat; two units take half as long.</summary>
    public const double FullDays = 40.0;
    /// <summary>The coat from which builders wipe it down by themselves, once nothing smokes below.</summary>
    public const double CleanFrom = 0.25;
    /// <summary>The links are worked out again each time the coat grows by this much.</summary>
    public const double Step = 0.1;

    /// <summary>The coat after some days in so much smoke, 0 for clean to 1. <paramref name="smoke"/> is 1 for one whole unit's.</summary>
    public static double Grown(double coat, double smoke, double days) =>
        Math.Clamp(coat + Math.Max(0, smoke) * Math.Max(0, days) / FullDays, 0, 1);

    /// <summary>What the coat costs each way, in dB, by whole steps, so that the links change only when it has grown by one.</summary>
    public static double LossDb(double coat) => StepOf(coat) * Step * WorstDb;

    /// <summary>Which step the coat has reached.</summary>
    public static int StepOf(double coat) => (int)Math.Floor(Math.Clamp(coat, 0, 1) / Step + 1e-6);

    /// <summary>Whether it is to be wiped down now: thick enough, and the stack cold.</summary>
    public static bool ToClean(double coat, double smoke) => coat >= CleanFrom && smoke <= 0;
}
