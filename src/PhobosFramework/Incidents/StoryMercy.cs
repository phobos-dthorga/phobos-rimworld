using System.Collections.Generic;
using HarmonyLib;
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
        if (StoryMercyRule.Peaceful(Find.StoryWatcher.statsRecord.numThreatBigs, GenDate.DaysPassedSinceSettleFloat)) return 0f;
        GameComponent_PhobosStoryMercy? kept = RememberedPart.Of<GameComponent_PhobosStoryMercy>(Current.Game);
        double since = kept is { Last: >= 0 } ? (Find.TickManager.TicksGame - kept.Last) / (double)GenDate.TicksPerDay : double.PositiveInfinity;
        return (float)StoryMercyRule.Share(difficulty.allowBigThreats, difficulty.threatScale, Find.StoryWatcher.watcherAdaptation.TotalThreatPointsFactor, difficulty.adaptationEffectFactor, since, SpacingDays(teller));
    }

    /// <summary>How many gaps there are to know the storyteller by.</summary>
    public static int GapsSeen => RememberedPart.Of<GameComponent_PhobosStoryMercy>(Current.Game)?.GapsOf(Find.Storyteller).Count ?? 0;

    /// <summary>Trouble has just come to the player by way of one of these chances.</summary>
    public static void Note()
    {
        if (RememberedPart.Of<GameComponent_PhobosStoryMercy>(Current.Game) is { } kept) kept.Last = Find.TickManager.TicksGame;
    }

    /// <summary>
    /// The least days this storyteller leaves between two large threats. It goes by what they do, since a player may have any storyteller, with parts of its own that nothing here knows (the owner,
    /// 5 Dec 2026: "you can't design for a storyteller. You have to read for what a player might potentially have, which is anything"). What is written of them is read where they use the game's own
    /// cycle of threats, and is all there is until they have shown their ways.
    /// </summary>
    public static double SpacingDays(Storyteller teller)
    {
        double? written = null;
        foreach (StorytellerCompProperties props in teller.def.comps)
            if (props is StorytellerCompProperties_OnOffCycle cycle && cycle.IncidentCategory == IncidentCategoryDefOf.ThreatBig
                && StoryMercyRule.CycleDays(cycle.minSpacingDays, cycle.offDays, cycle.numIncidentsRange.max) is { } days && !(written <= days)) written = days;
        return StoryMercyRule.SpacingDays(written, RememberedPart.Of<GameComponent_PhobosStoryMercy>(Current.Game)?.GapsOf(teller) ?? []);
    }
}

/// <summary>When such trouble last came, and the gaps the storyteller has left between large threats.</summary>
public sealed class GameComponent_PhobosStoryMercy : GameComponent
{
    int last = -1, lastKindness = -1;
    string? shownBy;
    List<float> gaps = [];
    Dictionary<int, int> threatAt = [];

    public GameComponent_PhobosStoryMercy(Game game) { }

    public int Last
    {
        get => last;
        set => last = value;
    }

    /// <summary>When a kindness of theirs last made the difference (Framework 0.467.0), for <see cref="StoryKindness"/>.</summary>
    public int LastKindness
    {
        get => lastKindness;
        set => lastKindness = value;
    }

    /// <summary>The gaps this storyteller has left, in days; none for one who has only just taken over.</summary>
    public IReadOnlyCollection<float> GapsOf(Storyteller teller) => shownBy == teller.def.defName ? gaps : [];

    /// <summary>The storyteller has sent a large threat to a colony. Gaps are counted for each colony by itself, as the game does.</summary>
    public void Threat(Map colony)
    {
        string teller = Find.Storyteller.def.defName;
        if (shownBy != teller)
        {
            shownBy = teller;
            gaps.Clear();
            threatAt.Clear();
        }
        int now = Find.TickManager.TicksGame;
        if (threatAt.TryGetValue(colony.uniqueID, out int before))
        {
            gaps.Add((now - before) / (float)GenDate.TicksPerDay);
            if (gaps.Count > StoryMercyRule.GapsKept) gaps.RemoveAt(0);
        }
        threatAt[colony.uniqueID] = now;
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref last, "PhobosStory_LastTrouble", -1);
        Scribe_Values.Look(ref lastKindness, "PhobosStory_LastKindness", -1);
        Scribe_Values.Look(ref shownBy, "PhobosStory_ShownBy");
        Scribe_Collections.Look(ref gaps, "PhobosStory_Gaps", LookMode.Value);
        Scribe_Collections.Look(ref threatAt, "PhobosStory_ThreatAt", LookMode.Value, LookMode.Value);
        gaps ??= [];
        threatAt ??= [];
    }
}

/// <summary>
/// Every storyteller's large threats are written down here by the game, whatever part of theirs sent them. A quest's are not the storyteller's, and the game leaves out those forced.
/// <para>Cost: one comparison for each incident.</para>
/// </summary>
[HarmonyPatch(typeof(StoryState), nameof(StoryState.Notify_IncidentFired))]
public static class StoryMercyThreats
{
    public static void Postfix(StoryState __instance, FiringIncident fi)
    {
        if (fi.def.category == IncidentCategoryDefOf.ThreatBig && !fi.parms.forced && fi.sourceQuestPart == null && fi.parms.quest == null
            && __instance.Target is Map { IsPlayerHome: true } colony && fi.parms.target == colony)
            RememberedPart.Of<GameComponent_PhobosStoryMercy>(Current.Game)?.Threat(colony);
    }
}
