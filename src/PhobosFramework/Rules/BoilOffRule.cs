using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much of a cold liquid kept in vacuum flasks boils away (Framework 0.669.0; docs/development/fractional-distillation.md, FD2): a share of what is held each day,
/// as a flask's maker states it, the "normal evaporation rate". What is lost in a step is the held count times the share over the time, plus what was left over
/// last time, so a part of a flask is never rounded away. Game-free.
/// </summary>
public static class BoilOffRule
{
    /// <summary>Whole units lost now, and the part of one carried to next time, from <paramref name="held"/> units over <paramref name="days"/>.</summary>
    public static (int lost, double carry) Lose(int held, double sharePerDay, double days, double carry)
    {
        if (held <= 0 || sharePerDay <= 0 || days <= 0) return (0, held <= 0 ? 0 : carry);
        // The held amount falls as it goes, so over a long step the loss is 1 - e^(-k t) of it, not k t.
        double gone = held * (1 - Math.Exp(-sharePerDay * days)) + carry;
        int lost = Math.Min(held, (int)Math.Floor(gone));
        return (lost, lost >= held ? 0 : gone - lost);
    }

    /// <summary>The days until a flask's worth of <paramref name="held"/> units is gone at this share, for its inspect line.</summary>
    public static double DaysPerUnit(int held, double sharePerDay) => held <= 0 || sharePerDay <= 0 ? double.PositiveInfinity : 1 / (held * sharePerDay);
}
