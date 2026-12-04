using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Incidents;

/// <summary>
/// The storyteller's say in a rare good turn (Framework 0.467.0; docs/development/radio-care-mail.md, CL26), as <see cref="StoryMercy"/> is in trouble: a letter that reaches somebody when nothing
/// else has. Whoever asks adds a share of this to a chance of their own, and calls <see cref="Note"/> only when that share made the difference, so the next waits its turn. No storyteller is named:
/// it goes by how they treat a colony that has had losses, and one who never eases off, or of whom nothing is known yet, is none the kinder here.
/// <para>Cost: nothing until it is asked, and then a few sums.</para>
/// </summary>
public static class StoryKindness
{
    /// <summary>How kind the storyteller is now: 0 for not at all, 1 for as kind as they get.</summary>
    public static float Share()
    {
        if (Find.Storyteller is not { difficulty: { } difficulty, def: { pointsFactorFromAdaptDays: { } curve } def } teller) return 0f;
        GameComponent_PhobosStoryMercy? kept = RememberedPart.Of<GameComponent_PhobosStoryMercy>(Current.Game);
        double since = kept is { LastKindness: >= 0 } ? (Find.TickManager.TicksGame - kept.LastKindness) / (double)GenDate.TicksPerDay : double.PositiveInfinity;
        return (float)StoryKindnessRule.Share(curve.Evaluate(0f), curve.Evaluate(def.adaptDaysMin), Find.StoryWatcher.watcherAdaptation.TotalThreatPointsFactor, difficulty.adaptationEffectFactor, since,
            StoryMercy.SpacingDays(teller));
    }

    /// <summary>A kindness has just made the difference.</summary>
    public static void Note()
    {
        if (RememberedPart.Of<GameComponent_PhobosStoryMercy>(Current.Game) is { } kept) kept.LastKindness = Find.TickManager.TicksGame;
    }
}
