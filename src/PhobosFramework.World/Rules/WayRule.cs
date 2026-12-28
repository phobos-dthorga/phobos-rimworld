using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How much a traveller loses for not knowing its way (Framework 0.715.0; docs/development/way-finding.md, WF1 to WF3; the owner's cards of
/// 15 Dec 2026). Game-free; compiled into the tests.
/// <para>The loss of pace on one step is <c>maxLoss × dark × (1 − sure) × ground</c>: nothing by day, nothing for a traveller sure of its way
/// (a road or river, known ground, the pulsar clock, a beacon), and the whole of <c>maxLoss</c> only in full dark on open ground with nothing to
/// steer by. <c>maxLoss</c> is authored (15%, the aircraft's figure for a wandering track); no source read gives one for convoys.</para>
/// </summary>
public static class WayRule
{
    /// <summary>
    /// The share of pace lost on a step, from 0 to <paramref name="maxLoss"/>. <paramref name="sunGlow"/> is the game's sun glow at that tile and
    /// hour, 1 in full day and 0 in full dark; <paramref name="sure"/> how sure the traveller is of its way, 0 to 1; <paramref name="ground"/> how
    /// little the land shows the way, 1 on open ground and less where hills and trees give landmarks.
    /// </summary>
    public static double LossShare(double sunGlow, double sure, double ground, double maxLoss)
    {
        double dark = 1 - Clamp01(sunGlow);
        return Math.Max(0, maxLoss) * dark * (1 - Clamp01(sure)) * Clamp01(ground);
    }

    /// <summary>The ticks a step takes with that loss: a pace lower by the share takes 1 / (1 − share) as long. Never less than the step's own.</summary>
    public static int Ticks(int ticks, double lossShare)
    {
        if (ticks <= 0 || lossShare <= 0) return ticks;
        double share = Math.Min(0.9, lossShare);
        return (int)Math.Min(int.MaxValue, Math.Ceiling(Math.Round(ticks / (1 - share), 6)));
    }

    /// <summary>
    /// Whether ground last crossed on <paramref name="lastDay"/> is still known on <paramref name="today"/> (WF5; the owner's card "fading after a
    /// year unvisited"): crossed, and no more than <paramref name="keepDays"/> ago. A day of 0 or less was never crossed; a last day after today
    /// (the clock set back) counts as known.
    /// </summary>
    public static bool Known(int lastDay, int today, int keepDays) => lastDay > 0 && today - lastDay <= keepDays;

    static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;
}
