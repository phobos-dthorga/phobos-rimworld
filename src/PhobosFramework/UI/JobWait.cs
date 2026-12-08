using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Interface;

/// <summary>
/// A wait inside a job, shown as the game shows work (Framework 0.447.1; the owner, 4 Dec 2026, of a colonist keying a call by Morse who looked stuck:
/// "perhaps providing a vanilla progress bar that can be observed as to what the status is"). The job's own tick says how long is left
/// (<see cref="At"/>); the game's bar over the colonist and the job's line both read that, so they agree and nothing is worked out by drawing.
/// <para>The game draws such a bar only over the player's own people. A building or a visitor uses <see cref="MapProgressBar"/>.</para>
/// </summary>
public sealed class JobWait
{
    float share;

    /// <summary>The share done, 0 to 1; it never falls.</summary>
    public float Share => share;

    /// <summary>The ticks left at the job's last look.</summary>
    public int Left { get; private set; }

    /// <summary>The job's tick: <paramref name="waited"/> ticks have gone and about <paramref name="left"/> are still to go.</summary>
    public void At(int waited, int left)
    {
        Left = left;
        share = (float)WaitRule.Share(share, waited, left);
    }

    /// <summary>What they are doing and how long is left, for a job's line: "calling Ashford by Morse, about 20 minutes left." Built on each call,
    /// for what is drawn only while somebody looks.</summary>
    public static string Line(string doing, int left) => "PhobosFramework_WaitLine".Translate(doing.Named("DOING"), left.ToStringTicksToPeriod().Named("TIME")).Resolve();

    /// <summary>Keeps its place in a saved game, under the job's own key.</summary>
    public void ExposeData(string key) => Scribe_Values.Look(ref share, key);
}

public static class JobWaitToils
{
    /// <summary>The game's bar over whoever does this step, of any faction (Framework 0.454.0): its own toil draws one over the player's people alone. It shows however far out the camera is.</summary>
    public static Toil WithBarForAnyone(this Toil toil, System.Func<float> progress)
    {
        Effecter? bar = null;
        toil.AddPreTickIntervalAction(_ =>
        {
            bar ??= EffecterDefOf.ProgressBar.Spawn();
            bar.EffectTick(toil.actor, TargetInfo.Invalid);
            if (((SubEffecter_ProgressBar)bar.children[0]).mote is not { } mote) return;
            mote.progress = UnityEngine.Mathf.Clamp01(progress());
            mote.offsetZ = -0.5f;
            mote.alwaysShow = true;
        });
        toil.AddFinishAction(() =>
        {
            bar?.Cleanup();
            bar = null;
        });
        return toil;
    }

    /// <summary>The game's bar over the colonist while this step waits. It shows however far out the camera is: a wait is what a player looks
    /// for from far away, where the game's bars for ordinary work show only up close.</summary>
    public static Toil WithWaitBar(this Toil toil, JobWait wait) => toil.WithProgressBar(TargetIndex.None, () => wait.Share, alwaysShow: true);

    /// <summary>The game's bar over the colonist for a step of set length (<see cref="ToilCompleteMode.Delay"/>), shown however far out the camera
    /// is (Framework 0.562.0): the game's own <c>WithProgressBarToilDelay</c> shows only up close.</summary>
    public static Toil WithDelayBar(this Toil toil) =>
        toil.WithProgressBar(TargetIndex.None, () => 1f - (float)toil.actor.jobs.curDriver.ticksLeftThisToil / System.Math.Max(1, toil.defaultDuration), alwaysShow: true);
}
