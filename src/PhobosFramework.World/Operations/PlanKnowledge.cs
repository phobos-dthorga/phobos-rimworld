using System;
using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Notices;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Operations;

/// <summary>
/// What the colony knows of the plans made against it (Framework 0.714.0; slice 3 of docs/development/faction-attacks.md, second step: FA32, FA33, FA26,
/// and FA84's telling). A plan is a subject of the knowledge kit (<see cref="SubjectKind.Plan"/>, by its number), and the colony its knower. A sensor of
/// the colony's (a recon picture of the sending town while it gathers, the town's net heard, a raid's net overheard: Signals and Society's) notes what it
/// could tell (<see cref="PlanTold"/>) and the stage it saw, by its own way of learning. Nothing else of a plan is ever shown.
/// <para><b>False alarms are honest</b> (FA33): the colony is told a gathering was seen, never that a raid will come. A gathering seen is a quiet notice,
/// never a raid letter. When a plan it knew of stands down, it is told once (FA84), through the notice layer.</para>
/// <para>A fact's detail holds two numbers: what it told (<see cref="PlanTold"/>) and the stage seen. Saved in the kit, so it needs no store of its own;
/// a plan dropped from the ledger is forgotten by the kit with it.</para>
/// <para>Cost: nothing per tick. A sensor's note, a few comparisons; the threats list walks the plans kept (a dozen at most afoot).</para>
/// </summary>
public static class PlanKnowledge
{
    /// <summary>A plan as the knowledge kit names it.</summary>
    public static Subject Of(PhobosAttackPlan plan) => new(SubjectKind.Plan, plan.id);

    /// <summary>
    /// Every day a plan is afoot, after it moved on (Framework 0.714.0): a sensor of another mod looks at it here, as a town's net heard by a
    /// listening station. Called from the day's pass, once a plan, so a listener costs a dozen looks a day at most.
    /// </summary>
    public static event Action<PhobosAttackPlan>? DayLooked;

    internal static void Looked(PhobosAttackPlan plan) => DayLooked?.Invoke(plan);

    /// <summary>
    /// The colony learned something of a plan, by a way of the colony's (FA32): <paramref name="told"/> is what that sensor could tell, and
    /// <paramref name="seen"/> the stage it saw. The first time the colony learns of the plan, <paramref name="line"/> is sent as a notice, if given.
    /// True when this is news by this way.
    /// </summary>
    public static bool Learn(PhobosAttackPlan plan, PhobosWayOfLearningDef way, PlanTold told, PlanStage seen, int learned, string? line = null, WorldObject? place = null)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit || plan.id < 0) return false;
        bool first = !KnowsOf(plan);
        PlanTold had = kit.Fact(Knower.Colony, Of(plan), way) is { } held ? ToldBy(held) : PlanTold.None;
        bool news = kit.Note(Knower.Colony, Of(plan), way, learned, KnowledgeRule.Never, new[] { (int)(told | had), (int)seen });
        if (first && line != null) PhobosNotices.Send(OperationsNotices.PhobosOperations_PlanLearned, line, place: place);
        if (Seen.Wants("world.attack-plan-learned", null, way.defName))
            Seen.Note("world.attack-plan-learned", null, plan.faction?.Name + " from " + plan.townName + ": " + seen + ", told " + (told | had), way.defName);
        return news;
    }

    /// <summary>What a fact told of its plan.</summary>
    public static PlanTold ToldBy(KnownFact fact) => fact.detail.Count > 0 ? (PlanTold)fact.detail[0] : PlanTold.None;

    /// <summary>The stage a fact saw its plan in.</summary>
    public static PlanStage SeenBy(KnownFact fact) => fact.detail.Count > 1 && Enum.IsDefined(typeof(PlanStage), fact.detail[1]) ? (PlanStage)fact.detail[1] : PlanStage.Look;

    /// <summary>Whether the colony has learned anything of a plan.</summary>
    public static bool KnowsOf(PhobosAttackPlan plan)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return false;
        foreach (PhobosKnownFact fact in kit.About(Of(plan)))
            if (fact.Knower == Knower.Colony) return true;
        return false;
    }

    /// <summary>What the colony knows of a plan, by every way, the newest first.</summary>
    public static List<PhobosKnownFact> FactsOf(PhobosAttackPlan plan)
    {
        var found = new List<PhobosKnownFact>();
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return found;
        foreach (PhobosKnownFact fact in kit.About(Of(plan)))
            if (fact.Knower == Knower.Colony) found.Add(fact);
        found.Sort(static (a, b) => b.learned.CompareTo(a.learned));
        return found;
    }

    /// <summary>All the colony was told of a plan, by every way.</summary>
    public static PlanTold Told(PhobosAttackPlan plan)
    {
        PlanTold told = PlanTold.None;
        foreach (PhobosKnownFact fact in FactsOf(plan)) told |= ToldBy(fact);
        return told;
    }

    /// <summary>When the colony first learned of a plan, as far as the kit still says; -1 for never.</summary>
    public static int FirstLearned(PhobosAttackPlan plan)
    {
        int first = -1;
        foreach (PhobosKnownFact fact in FactsOf(plan))
            if (first < 0 || fact.learned < first) first = fact.learned;
        return first;
    }

    /// <summary>The plans the colony has learned of (FA35), afoot and lately ended, the newest learned first.</summary>
    public static List<PhobosAttackPlan> Known()
    {
        var found = new List<PhobosAttackPlan>();
        if (GameComponent_PhobosOperations.Current is not { } store) return found;
        foreach (PhobosAttackPlan plan in store.Plans)
            if (KnowsOf(plan)) found.Add(plan);
        found.Sort((a, b) => LastLearned(b).CompareTo(LastLearned(a)));
        return found;
    }

    static int LastLearned(PhobosAttackPlan plan)
    {
        List<PhobosKnownFact> facts = FactsOf(plan);
        return facts.Count > 0 ? facts[0].learned : -1;
    }

    /// <summary>The plans afoot from a town that were in a stage at a tick (a picture taken then shows what stood then: FA23).</summary>
    public static List<PhobosAttackPlan> At(Settlement town, PlanStage stage, int tick)
    {
        var found = new List<PhobosAttackPlan>();
        if (GameComponent_PhobosOperations.Current is not { } store) return found;
        foreach (PhobosAttackPlan plan in store.Plans)
            if (plan.town == town.ID && AttackPlanRule.StageAt(plan.stages, plan.stageTicks, tick) == stage) found.Add(plan);
        return found;
    }

    /// <summary>A plan stood down (FA84): if the colony knew of it, it is told once, through the notice layer. <paramref name="spoiled"/>: by the
    /// colony's own attack on its town (Framework 0.714.0).</summary>
    internal static void Ended(PhobosAttackPlan plan, bool spoiled = false)
    {
        int first = FirstLearned(plan);
        if (!AttackPlanRule.ToldEnded(plan.stage, first, plan.since)) return;
        Settlement? town = null;
        foreach (Settlement each in Find.WorldObjects.Settlements)
            if (each.ID == plan.town && !each.Destroyed) town = each;
        string line = (spoiled
            ? "PhobosAttackPlan_Spoiled".Translate((plan.faction?.Name ?? "").Named("FACTION"), plan.townName.Named("TOWN"))
            : "PhobosAttackPlan_StoodDown".Translate((plan.faction?.Name ?? "").Named("FACTION"), plan.townName.Named("TOWN"))).Resolve();
        PhobosNotices.Send(OperationsNotices.PhobosOperations_PlanEnded, line, place: town);
        if (Seen.Wants("world.attack-plan-told-ended", null)) Seen.Note("world.attack-plan-told-ended", null, line);
    }

    /// <summary>
    /// A plan slipped (Framework 0.802.0; FA29): if the colony knew of it, it is told, through the notice layer. <paramref name="byAttack"/>: by the
    /// colony's own people coming to its town; else by what its town lost since.
    /// </summary>
    internal static void SetBack(PhobosAttackPlan plan, bool byAttack)
    {
        if (FirstLearned(plan) < 0) return;
        Settlement? town = null;
        foreach (Settlement each in Find.WorldObjects.Settlements)
            if (each.ID == plan.town && !each.Destroyed) town = each;
        string line = (byAttack
            ? "PhobosAttackPlan_SetBackByAttack".Translate((plan.faction?.Name ?? "").Named("FACTION"), plan.townName.Named("TOWN"))
            : "PhobosAttackPlan_SetBack".Translate((plan.faction?.Name ?? "").Named("FACTION"), plan.townName.Named("TOWN"))).Resolve();
        PhobosNotices.Send(OperationsNotices.PhobosOperations_PlanSetBack, line, place: town);
        if (Seen.Wants("world.attack-plan-told-set-back", null)) Seen.Note("world.attack-plan-told-set-back", null, line);
    }

    /// <summary>The plans dropped from the ledger are forgotten by the kit too.</summary>
    internal static void Dropped(PhobosAttackPlan plan) => GameComponent_PhobosKnowledge.Current?.ForgetAll(Of(plan));

    /// <summary>A plan's stage in words, as the colony last saw it.</summary>
    public static string StageWords(PlanStage stage) => (stage switch
    {
        PlanStage.Look => "PhobosAttackPlan_StageLook".Translate(),
        PlanStage.Gather => "PhobosAttackPlan_StageGather".Translate(),
        PlanStage.Ripe => "PhobosAttackPlan_StageRipe".Translate(),
        PlanStage.Struck => "PhobosAttackPlan_StageStruck".Translate(),
        _ => "PhobosAttackPlan_StageStoodDown".Translate(),
    }).Resolve();
}

/// <summary>The operations' notice kinds (Framework 0.714.0).</summary>
[DefOf]
public static class OperationsNotices
{
    /// <summary>The colony learned of an enemy's plan for the first time: a gathering seen, a net heard.</summary>
    public static PhobosNoticeKindDef PhobosOperations_PlanLearned = null!;
    /// <summary>A plan the colony knew of stood down (FA84).</summary>
    public static PhobosNoticeKindDef PhobosOperations_PlanEnded = null!;
    /// <summary>A plan the colony knew of slipped: set back by an attack on its town, or by what its town lost (Framework 0.802.0; FA29).</summary>
    public static PhobosNoticeKindDef PhobosOperations_PlanSetBack = null!;

    static OperationsNotices() => DefOfHelper.EnsureInitializedInCtor(typeof(OperationsNotices));
}
