using System;

namespace Phobos.Framework.Rules;

/// <summary>Where a countdown is.</summary>
public enum CountdownState
{
    /// <summary>Its time has not come.</summary>
    ToCome,
    /// <summary>Its time has come, and nothing holds it.</summary>
    Now,
    /// <summary>Something holds it.</summary>
    Holding,
    /// <summary>It has been held for as long as it may be.</summary>
    PastLimit,
}

/// <summary>
/// The sums of a countdown to a moment, in the game's own ticks (LC35, Framework 0.843.0). Counted from ticks alone, it stands still while the
/// game is paused with nothing more to do. A tick below 0 means none was given. Game-free, with tests.
/// </summary>
public static class CountdownRule
{
    public static CountdownState State(int now, int target, bool held, int holdUntil = -1)
    {
        if (held) return holdUntil >= 0 && now >= holdUntil ? CountdownState.PastLimit : CountdownState.Holding;
        return now >= target ? CountdownState.Now : CountdownState.ToCome;
    }

    /// <summary>Ticks until <paramref name="target"/>, never below 0.</summary>
    public static int Left(int now, int target) => (int)Math.Clamp((long)target - now, 0L, int.MaxValue);

    /// <summary>Ticks it has been held, or -1 when it is not known since when.</summary>
    public static int Held(int now, int holdSince) => holdSince < 0 ? -1 : Left(holdSince, now);

    /// <summary>Ticks of the hold's limit left, or -1 when it has none.</summary>
    public static int LimitLeft(int now, int holdUntil) => holdUntil < 0 ? -1 : Left(now, holdUntil);
}
