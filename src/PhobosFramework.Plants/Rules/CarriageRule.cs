using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Something that travels one line (Framework 0.1054.0; docs/development/machines-and-chemistry/heavy-lifts.md, HM230): its place is one number, worked out from where it set off and
/// where it is bound, and the two ticks at which it does. So it needs no tick of its own, is right after a load, and can be drawn at any moment. Never changed, only replaced.
/// </summary>
public readonly record struct CarriageMove(double From, double To, int SetOff, int Arrives)
{
    /// <summary>Standing still here.</summary>
    public static CarriageMove Resting(double at) => new(at, at, 0, 0);

    public bool Moving(int now) => now < Arrives && From != To;

    public double At(int now) => now >= Arrives || Arrives <= SetOff ? To : now <= SetOff ? From : From + (To - From) * (now - SetOff) / (Arrives - SetOff);

    /// <summary>Off to a new place from wherever it is now.</summary>
    /// <param name="ticksEach">The ticks it takes over a whole one of whatever its line is measured in.</param>
    public CarriageMove Go(double to, int now, double ticksEach)
    {
        double at = At(now);
        int takes = (int)Math.Ceiling(Math.Abs(to - at) * Math.Max(0, ticksEach));
        return takes <= 0 ? Resting(to) : new CarriageMove(at, to, now, now + takes);
    }

    /// <summary>Stopped where it is, its brakes on.</summary>
    public CarriageMove Stop(int now) => Resting(At(now));
}

/// <summary>What the wind lets a crane do.</summary>
public enum CraneWind
{
    Fine,
    /// <summary>It lifts nothing, and stays where it is.</summary>
    Stopped,
    /// <summary>It goes to its pins.</summary>
    Storm,
}

/// <summary>The gantry crane's own figures and arithmetic, game-free (HM235 to HM238). Every figure is authored [A].</summary>
public static class CraneRule
{
    /// <summary>Its pace with nobody at the post, what somebody there makes of it, and what each level of their Construction adds to that.</summary>
    public const double Alone = 1, Manned = 2, EachLevel = 0.05;

    /// <summary>How much of the limit the wind must fall to before it works again, so that it does not start and stop with every gust.</summary>
    public const double CalmShare = 0.85;

    /// <summary>How fast it goes against its written pace: a person at the levers, and what its hydraulics give.</summary>
    public static double Pace(bool manned, int skill, double powerToWork) => (manned ? Manned + EachLevel * Math.Clamp(skill, 0, 20) : Alone) * Math.Clamp(powerToWork, 0, 1);

    /// <param name="was">What the wind let it do a moment ago.</param>
    /// <param name="knots">The wind now.</param>
    /// <param name="works">The most it lifts in.</param>
    /// <param name="stands">The most it stands unpinned in.</param>
    public static CraneWind Wind(CraneWind was, double knots, double works, double stands)
    {
        if (knots >= stands || (was == CraneWind.Storm && knots >= stands * CalmShare)) return CraneWind.Storm;
        return knots >= works || (was != CraneWind.Fine && knots >= works * CalmShare) ? CraneWind.Stopped : CraneWind.Fine;
    }
}
