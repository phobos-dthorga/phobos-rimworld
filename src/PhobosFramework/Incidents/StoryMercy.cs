using System;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Incidents;

/// <summary>
/// The storyteller's say in trouble that comes of the world and not from its own list (Framework 0.458.0; docs/development/faction-dispatches.md, FD23; docs/development/living-region.md, LR17 and
/// LR18): helpers shot down on their way, and whatever else asks. A chance is multiplied by <see cref="Share"/>, and what came of it is told to <see cref="Note"/>, so that one sort of trouble
/// gives way to another. Whoever tells the player a chance uses the same share.
/// <para>Cost: nothing until it is asked.</para>
/// </summary>
public static class StoryMercy
{
    /// <summary>How much of a chance of trouble is allowed now: 0 for none, 1 for all of it, a little more on a hard difficulty.</summary>
    public static float Share()
    {
        if (Find.Storyteller is not { difficulty: { } difficulty } teller) return 0f;
        GameComponent_PhobosStoryMercy? kept = RememberedPart.Of<GameComponent_PhobosStoryMercy>(Current.Game);
        double since = kept is { Last: >= 0 } ? (Find.TickManager.TicksGame - kept.Last) / (double)GenDate.TicksPerDay : double.PositiveInfinity;
        return (float)StoryMercyRule.Share(difficulty.allowBigThreats, difficulty.threatScale, Find.StoryWatcher.watcherAdaptation.TotalThreatPointsFactor, difficulty.adaptationEffectFactor, since, SpacingDays(teller));
    }

    /// <summary>Trouble has just come to the player by way of one of these chances.</summary>
    public static void Note()
    {
        if (RememberedPart.Of<GameComponent_PhobosStoryMercy>(Current.Game) is { } kept) kept.Last = Find.TickManager.TicksGame;
    }

    /// <summary>
    /// The least days this storyteller leaves between two large threats, from its own Def, so another mod's storyteller is asked the same way. One that keeps no distance between its threats (Randy
    /// Random, and others' after him) gives 0, and so no peace here either (the owner, 5 Dec 2026: "some storytellers ARE NOT kinder afterwards").
    /// </summary>
    public static double SpacingDays(Storyteller teller)
    {
        double least = double.PositiveInfinity;
        foreach (StorytellerCompProperties props in teller.def.comps)
            if (props is StorytellerCompProperties_OnOffCycle cycle && cycle.IncidentCategory == IncidentCategoryDefOf.ThreatBig)
                least = Math.Min(least, StoryMercyRule.SpacingDays(cycle.minSpacingDays, cycle.offDays, cycle.numIncidentsRange.max));
        return double.IsInfinity(least) ? 0.0 : least;
    }
}

/// <summary>When such trouble last came.</summary>
public sealed class GameComponent_PhobosStoryMercy : GameComponent
{
    int last = -1;

    public GameComponent_PhobosStoryMercy(Game game) { }

    public int Last
    {
        get => last;
        set => last = value;
    }

    public override void ExposeData() => Scribe_Values.Look(ref last, "PhobosStory_LastTrouble", -1);
}
