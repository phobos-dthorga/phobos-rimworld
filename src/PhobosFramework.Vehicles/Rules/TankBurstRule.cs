using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What a round does to a fuel tank besides making a hole: whether it explodes in it, and whether it burns.</summary>
public readonly struct TankRound
{
    public readonly bool Explodes;
    public readonly bool Burns;

    public TankRound(bool explodes, bool burns)
    {
        Explodes = explodes;
        Burns = burns;
    }
}

/// <summary>What keeps a tank from bursting: nothing, foam in the tank, or a running machine that fills it with nitrogen.</summary>
public enum TankGuard
{
    None,
    Foam,
    Inerting,
}

/// <summary>
/// When a holed fuel tank bursts, and when a self-sealing liner closes the hole (Framework 0.977.0; docs/development/aircraft-protection.md,
/// GP12 to GP15). Nothing here is a roll: a tank bursts when a round that lights fuel takes enough of it at once, and how much is enough
/// follows how full the tank is and how warm it is outdoors (the owner's cards of 29 Dec 2026). Game-free; the figures come from the
/// caller's rules Def.
/// </summary>
public static class TankBurstRule
{
    /// <summary>
    /// Whether this round lights fuel: one that explodes or burns does, a plain bullet or a blow never. The one place that says so, so that
    /// a later fire in the air (GP26) can ask the same question.
    /// </summary>
    public static bool Lights(TankRound round) => round.Explodes || round.Burns;

    /// <summary>
    /// The health a tank must lose at once to burst: from <paramref name="whenEmpty"/> for one with no fuel, as it is then full of vapour, in
    /// a straight line to <paramref name="whenFull"/> for one with no room for any; times the temperature's factor.
    /// </summary>
    public static double LossToBurst(double fullness, double warmthFactor, double whenEmpty, double whenFull)
    {
        double full = Math.Min(1, Math.Max(0, fullness));
        return (whenEmpty + (whenFull - whenEmpty) * full) * Math.Max(0, warmthFactor);
    }

    /// <summary>Whether the round would burst a bare tank: it lights fuel, and took at least the health needed.</summary>
    public static bool WouldBurst(TankRound round, double healthLost, double lossToBurst) =>
        healthLost > 0 && Lights(round) && healthLost >= lossToBurst;

    /// <summary>Whether the tank bursts: foam and nitrogen each stop it whatever hit it.</summary>
    public static bool Bursts(TankRound round, double healthLost, double lossToBurst, TankGuard guard) =>
        guard == TankGuard.None && WouldBurst(round, healthLost, lossToBurst);

    /// <summary>Whether a self-sealing liner closes the hole: a small one, and never one torn by an explosion.</summary>
    public static bool Seals(TankRound round, double healthLost, double largestSealed) =>
        healthLost > 0 && !round.Explodes && healthLost <= largestSealed;

    /// <summary>
    /// The share of its health at which a tank leaks, once the liner has closed holes that cost it <paramref name="sealedHealth"/>: the tank is
    /// still that much weaker, but no fuel comes out of those holes, so it leaks that much later. Never below nothing.
    /// </summary>
    public static double LeaksAtOrBelow(double ordinaryShare, double sealedHealth, double maxHealth) =>
        maxHealth <= 0 ? ordinaryShare : Math.Max(0, ordinaryShare - Math.Max(0, sealedHealth) / maxHealth);

    /// <summary>What is still sealed after a repair: never more than the health still missing.</summary>
    public static double SealedAfterRepair(double sealedHealth, double health, double maxHealth) =>
        Math.Max(0, Math.Min(sealedHealth, maxHealth - health));
}
