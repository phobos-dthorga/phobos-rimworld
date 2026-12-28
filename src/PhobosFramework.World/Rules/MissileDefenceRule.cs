using System;

namespace Phobos.Framework.Rules;

/// <summary>What a battery does about one warhead it holds (Framework 0.747.0, TB24).</summary>
public enum DefenceAnswer
{
    /// <summary>It sends interceptors, which meet the warhead before it arrives.</summary>
    Engage,
    /// <summary>It is too late: less is left of the warhead's flight than the interceptor's.</summary>
    TooLate,
    /// <summary>It has no interceptor ready.</summary>
    NoneReady,
    /// <summary>It is not coming down within the battery's reach.</summary>
    OutOfReach,
}

/// <summary>
/// A missile defence's choice, by sums and never by dice (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB21 to TB24; the
/// shared rule "Honest data, not dice"). A battery engages a warhead its radar holds when it comes down within the battery's reach and more of
/// its flight is left than the interceptor needs to fly out to it. Each warhead it engages is stopped. A real interceptor's chance of a kill is
/// uncertain, so where it has them a battery sends <see cref="PerWarhead"/> at one warhead, as real batteries fire a pair, rather than rolling.
/// Game-free.
/// </summary>
public static class MissileDefenceRule
{
    /// <summary>Interceptors sent at one warhead where the battery has them [authored, after the public practice of firing more than one].</summary>
    public const int PerWarhead = 2;

    /// <summary>What a battery does about a warhead coming down <paramref name="fromBatteryKm"/> away, with <paramref name="ticksLeft"/> of its flight
    /// left, an interceptor that reaches <paramref name="reachKm"/> and flies <paramref name="flyoutTicks"/> to it, and <paramref name="ready"/> loaded.</summary>
    public static DefenceAnswer Answer(double fromBatteryKm, double reachKm, int ticksLeft, int flyoutTicks, int ready)
    {
        if (fromBatteryKm > reachKm) return DefenceAnswer.OutOfReach;
        if (ready <= 0) return DefenceAnswer.NoneReady;
        if (ticksLeft < flyoutTicks) return DefenceAnswer.TooLate;
        return DefenceAnswer.Engage;
    }

    /// <summary>How many it sends at one warhead it engages: two where it has them, else the one.</summary>
    public static int Sent(int ready) => Math.Clamp(ready, 0, PerWarhead);

    /// <summary>When its interceptors meet the warhead: a fly-out after they leave, and never after the warhead would arrive.</summary>
    public static long Meets(long now, int flyoutTicks, long arrives) => Math.Min(now + Math.Max(1, flyoutTicks), arrives - 1);
}
