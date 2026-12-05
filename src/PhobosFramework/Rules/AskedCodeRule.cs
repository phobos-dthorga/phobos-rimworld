using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Asking code somebody else may have written, game-free (Framework 0.471.0; docs/development/radio-care-mail.md, CL43): one that fails is named once and rests, and one that is slow again and
/// again is named once and goes on. Everything else goes on either way.
/// </summary>
/// <param name="clock">The time now, in milliseconds.</param>
public sealed class AskedCodeRule<TKey>(Action<TKey, Exception> failed, Action<TKey, double> slow, Func<double> clock) where TKey : notnull
{
    /// <summary>What counts as slow, in milliseconds, and how many times over before it is named: the first time anything runs is slow by itself. Authored.</summary>
    public const double SlowMs = 5.0;
    public const int SlowTimes = 3;

    readonly HashSet<TKey> resting = new();
    readonly Dictionary<TKey, int> slowTimes = new();

    public bool Rests(TKey key) => resting.Count > 0 && resting.Contains(key);

    /// <summary>What it answers; <paramref name="otherwise"/> where it fails, or has failed before.</summary>
    public T Ask<T>(TKey key, Func<T> what, T otherwise, bool timed)
    {
        if (Rests(key)) return otherwise;
        double from = timed ? clock() : 0.0;
        try
        {
            return what();
        }
        catch (Exception error)
        {
            resting.Add(key);
            failed(key, error);
            return otherwise;
        }
        finally
        {
            if (timed) Timed(key, clock() - from);
        }
    }

    void Timed(TKey key, double took)
    {
        if (took < SlowMs) return;
        slowTimes[key] = slowTimes.GetValueOrDefault(key) + 1;
        if (slowTimes[key] == SlowTimes) slow(key, took);
    }

    public void Clear()
    {
        resting.Clear();
        slowTimes.Clear();
    }
}
