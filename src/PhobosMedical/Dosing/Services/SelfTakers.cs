using System;
using System.Collections.Generic;
using Phobos.Dosing.Defs;
using Phobos.Framework.Health;
using Verse;

namespace Phobos.Dosing.Services;

/// <summary>
/// Who on a map would take a dose of one kind for themself (Medical 0.41.0, the code tidy's round two: prevention and vaccination wrote this
/// twice). A per-map list rebuilt at most once per the dosing rules' interval and only when asked, so the check a person makes each time they
/// choose a job is one lookup; the list may be an interval old, so the person is asked again before they go. Each user gives whether
/// anyone could want it on a map, what the person lacks (their count) and the decision. Nothing is saved; nothing here changes game state.
/// </summary>
internal sealed class SelfTakers
{
    readonly MapPatientCache<Pawn> takers;
    readonly Func<Map, bool> open;
    readonly Func<Pawn, List<HediffDef>, int> collect;
    readonly Func<Pawn, List<HediffDef>, DoseDecision> decide;
    readonly List<HediffDef> targets = new();

    /// <param name="open">Whether anyone on this map could want it now (the settings, the items, an outbreak).</param>
    /// <param name="collect">What this person lacks, into the list; how many.</param>
    /// <param name="decide">The person's own decision for those.</param>
    public SelfTakers(Func<Map, bool> open, Func<Pawn, List<HediffDef>, int> collect, Func<Pawn, List<HediffDef>, DoseDecision> decide)
    {
        this.open = open;
        this.collect = collect;
        this.decide = decide;
        takers = new MapPatientCache<Pawn>(Rebuild);
    }

    /// <summary>What this person would take for themself now, or null: listed, still allowed by the self-care rule, and still lacking it.</summary>
    public DoseVerdict? Chosen(Pawn pawn)
    {
        if (pawn.Map == null) return null;
        IReadOnlyList<Pawn> listed = takers.Get(pawn.Map, PhobosDosingRulesDef.Current.recomputeIntervalTicks);
        if (listed.Count == 0 || !Contains(listed, pawn)) return null;
        // The list can be up to an interval old: ask again before sending them off (they may have taken it, or been drafted, since).
        if (!SelfCare.May(pawn, DosingMod.Settings, SelfCareCase.UnderCare) || collect(pawn, targets) == 0) return null;
        return decide(pawn, targets).Chosen is DoseVerdict chosen && chosen.Item != null ? chosen : null;
    }

    void Rebuild(Map map, List<Pawn> found)
    {
        if (!open(map)) return;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (!pawn.RaceProps.Humanlike || !SelfCare.May(pawn, DosingMod.Settings, SelfCareCase.UnderCare)) continue;
            if (collect(pawn, targets) > 0 && decide(pawn, targets).Chosen != null) found.Add(pawn);
        }
    }

    static bool Contains(IReadOnlyList<Pawn> pawns, Pawn pawn)
    {
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] == pawn) return true;
        }
        return false;
    }
}
