using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a hostile faction asks and whether it agrees (from Radio 0.138.0; docs/development/radio-hf-planet.md, HP4; in the Framework since 0.415.0,
/// for ambushers paid on the road too). Game-free; every figure is authored, a gameplay rule and no model of anything real.
/// </summary>
public static class ParleyRule
{
    /// <summary>The chance attackers take the silver before the speaker's own negotiation ability, and what each point of it adds.</summary>
    public const float BaseChance = 0.25f, ChancePerNegotiation = 0.35f;
    /// <summary>The silver attackers want for each point of their strength, and at least.</summary>
    public const float PayoffPerPoint = 3f;
    public const int PayoffLeast = 200;

    /// <summary>The least and most chance any talk has: never hopeless, never sure.</summary>
    public const double LeastChance = 0.05, MostChance = 0.95;

    /// <summary>The chance they agree: the rules' base, more for a better negotiator (1 is an ordinary one).</summary>
    public static double Chance(double negotiation, double baseChance, double perNegotiation) =>
        Math.Clamp(baseChance + perNegotiation * Math.Max(0.0, negotiation), LeastChance, MostChance);

    /// <summary>Silver for a thing of this size, rounded up to the next 50, and never under the least.</summary>
    public static int Price(double size, double silverEach, int least) =>
        Math.Max(least, (int)(Math.Ceiling(Math.Max(0.0, size * silverEach) / 50.0) * 50.0));
}
