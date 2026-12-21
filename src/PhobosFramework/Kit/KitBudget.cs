using System;
using System.Diagnostics;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// One budgeted worker for a screen (Framework 0.844.0; LC38 and LC39 in docs/development/launch-control.md): work too long for one frame, given
/// as steps and done a little each frame that is drawn, more while the game is paused, as nothing else needs the time then. The mail's map set the
/// figures. On trial until launch control uses it (docs/modding/stability.md).
/// <para><b>How to use it</b>: <see cref="Begin"/> with a function that does one step and says whether more is left, then <see cref="Run"/> from
/// your drawing, on repaint. Nothing else runs it: work nobody draws takes no time, and waits where it was.</para>
/// <para>For one long job that must go on with no window open, there is the Framework's queue (<c>FrameWorkQueue</c>) instead; the two share the
/// "may I go on" test (<see cref="SliceBudgetRule.MayContinue"/>).</para>
/// <para>Cost: at most the budget a frame, and one step over it at the longest; nothing while there is no work.</para>
/// </summary>
public sealed class KitBudget
{
    /// <summary>The longest it works in one frame, in milliseconds (authored, the mail map's): well inside a frame at 60 a second.</summary>
    public const float DefaultMs = 2f;

    /// <summary>The same while the game is paused (authored): five times as fast, or more, as frames come quicker then.</summary>
    public const float DefaultPausedMs = 10f;

    Func<bool>? step;
    Func<float>? share;
    float startedAt;

    /// <summary>This worker's milliseconds a frame, while the game runs and while it is paused.</summary>
    public float Ms { get; set; } = DefaultMs;
    public float PausedMs { get; set; } = DefaultPausedMs;

    /// <summary>Whether there is work left.</summary>
    public bool Working => step != null;

    /// <summary>How much is done, from 0 to 1, by the caller's own count; 1 with no work.</summary>
    public float Done => step == null ? 1f : Mathf.Clamp01(share?.Invoke() ?? 0f);

    /// <summary>Whether the work is slow: once it is, it stays so until it is done, so that a line saying so never comes and goes.</summary>
    public bool Slow { get; private set; }

    /// <summary>Seconds since the work was begun; of the last one, once it is done.</summary>
    public float Seconds { get; private set; }

    /// <summary>Takes on work, in place of any it had.</summary>
    /// <param name="oneStep">Does one step, a small part of a millisecond where it can be, and says whether more is left.</param>
    /// <param name="done">How much is done, from 0 to 1.</param>
    public void Begin(Func<bool> oneStep, Func<float> done)
    {
        (step, share, Slow, Seconds) = (oneStep, done, false, 0f);
        startedAt = Time.realtimeSinceStartup;
    }

    /// <summary>Drops the work it has.</summary>
    public void Stop() => (step, share, Slow) = (null, null, false);

    /// <summary>Works for this frame's share of time. True in the one call that finishes the work; <see cref="Slow"/> and <see cref="Seconds"/> then
    /// still say how it went.</summary>
    public bool Run()
    {
        if (step is not { } next) return false;
        float budget = Current.ProgramState != ProgramState.Playing || Find.TickManager.Paused ? PausedMs : Ms;
        long began = Stopwatch.GetTimestamp();
        bool more = true;
        for (int done = 0; more && SliceBudgetRule.MayContinue(Stopwatch.GetElapsedTime(began).TotalMilliseconds, budget, done, 1); done++) more = next();
        Seconds = Time.realtimeSinceStartup - startedAt;
        if (more)
        {
            Slow = Slow || SliceBudgetRule.IsSlow(Seconds, Done);
            return false;
        }
        (step, share) = (null, null);
        return true;
    }
}
