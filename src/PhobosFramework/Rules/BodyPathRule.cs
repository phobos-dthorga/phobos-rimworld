using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Where along a machine a person's body is, for a job drawn as really using it (Framework 0.862.0; the owner's words on the gym corner, 23 Dec 2026: "we will
/// have to be careful about how we do the animations so it looks proper and realistic"). Game-free: shares from 0 to 1, and ticks.
/// </summary>
public static class BodyPathRule
{
    /// <summary>
    /// How far along its path the body is: 0 at the near end, 1 at the far one. A rower drives back quickly and comes forward slowly, about one part to two at a
    /// steady rate [I: common coaching advice, no source read], so <paramref name="driveShare"/> of each stroke goes out and the rest comes back. Both ends are eased,
    /// as a body has weight and never turns about at once. With no stroke the body stays at the near end.
    /// </summary>
    public static float Along(long ticks, int strokeTicks, float driveShare)
    {
        if (strokeTicks <= 0) return 0f;
        float drive = Math.Clamp(driveShare, 0.05f, 0.95f);
        long into = ticks % strokeTicks;
        if (into < 0) into += strokeTicks;
        float share = into / (float)strokeTicks;
        return share < drive ? Eased(share / drive) : 1f - Eased((share - drive) / (1f - drive));
    }

    /// <summary>How far the body has come from where the person stands onto the machine, eased, from 0 to 1 over <paramref name="easeTicks"/>.</summary>
    public static float GettingOn(int ticksSinceStart, int easeTicks) =>
        easeTicks <= 0 ? 1f : Eased(Math.Clamp(ticksSinceStart / (float)easeTicks, 0f, 1f));

    /// <summary>Slow, quick, slow: a cosine's half turn from 0 to 1.</summary>
    static float Eased(float share) => (1f - MathF.Cos(MathF.PI * share)) / 2f;
}
