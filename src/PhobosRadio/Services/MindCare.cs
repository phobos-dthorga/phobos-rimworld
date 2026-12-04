using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What a voice can do for a mind (Radio 0.221.0; docs/development/radio-care-mail.md, CL26 and CL27), asked by every kind of tape and letter: whether somebody has broken down, whether
/// they would hurt whoever came near, and the three things that can help. Only a breakdown of their own mood is ever ended: a state put on them by a power, a drug or a creature is not
/// one, and a social fight or a panic is left alone.
/// <para>Cost: nothing on its own. A look is one field read and, for somebody unconscious, their conditions gone through.</para>
/// </summary>
public static class MindCare
{
    /// <summary>The breakdown of the mind that has laid somebody flat, or null.</summary>
    static Hediff? Flat(Pawn pawn) => Condition(pawn, breakdown: true);

    static Hediff? Condition(Pawn pawn, bool breakdown)
    {
        CareRulesDef rules = CareRulesDef.Current;
        foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
            if (breakdown ? rules.IsBreakdown(hediff.def) : rules.IsComa(hediff.def)) return hediff;
        return null;
    }

    /// <summary>Whether somebody has broken down under their own mood.</summary>
    public static bool BrokenDown(Pawn pawn) => !pawn.Dead && (pawn.MentalState is { causedByMood: true } || Flat(pawn) != null);

    /// <summary>The harmless coma somebody lies in, or null.</summary>
    public static Hediff? Coma(Pawn pawn) => pawn.Dead ? null : Condition(pawn, breakdown: false);

    /// <summary>Whether they would hurt whoever came near.</summary>
    public static bool Violent(Pawn pawn) => pawn.InAggroMentalState;

    /// <summary>Whether they are low: so near a breakdown that a small thing would do it.</summary>
    public static bool Low(Pawn pawn) => !pawn.Dead && pawn.needs?.mood is { } mood && pawn.mindState?.mentalBreaker is { } breaker && mood.CurLevel < breaker.BreakThresholdMinor;

    /// <summary>The hours a breakdown or a harmless coma has left at most; null where there is none, or it keeps no time.</summary>
    public static double? HoursLeft(Pawn pawn)
    {
        if (pawn.Dead) return null;
        if (pawn.MentalState is { causedByMood: true } state)
        {
            int most = state.forceRecoverAfterTicks > 0 ? Mathf.Min(state.forceRecoverAfterTicks, state.def.maxTicksBeforeRecovery) : state.def.maxTicksBeforeRecovery;
            return Mathf.Max(0, most - state.Age) / (double)GenDate.TicksPerHour;
        }
        return (Flat(pawn) ?? Coma(pawn))?.TryGetComp<HediffComp_Disappears>() is { ticksToDisappear: > 0 } time ? time.ticksToDisappear / (double)GenDate.TicksPerHour : null;
    }

    /// <summary>What weighs most on somebody of what they remember, or null. What never fades is a part of them, and is left out.</summary>
    public static Thought_Memory? WorstMemory(Pawn pawn)
    {
        if (pawn.needs?.mood?.thoughts?.memories is not { } memories) return null;
        Thought_Memory? worst = null;
        float least = 0f;
        foreach (Thought_Memory memory in memories.Memories.ToList())
        {
            if (memory.permanent || memory.CurStage == null) continue;
            float mood = memory.MoodOffset();
            if (mood < least) (worst, least) = (memory, mood);
        }
        return worst;
    }

    /// <summary>Ends a breakdown at once, as the game ends one: what it gives somebody who has come through is the game's own. Whether there was one to end.</summary>
    public static bool End(Pawn pawn)
    {
        if (pawn.MentalState is { causedByMood: true } state)
        {
            state.RecoverFromState();
            return true;
        }
        if (Flat(pawn) is not { } flat) return false;
        pawn.health.RemoveHediff(flat);
        return true;
    }

    /// <summary>Takes a share off what is left of a harmless coma. The hours taken off; 0 where there is none, or it keeps no time.</summary>
    public static float Shorten(Pawn pawn, float share)
    {
        if (share <= 0f || Coma(pawn)?.TryGetComp<HediffComp_Disappears>() is not { ticksToDisappear: > 0 } time) return 0f;
        int off = Mathf.RoundToInt(time.ticksToDisappear * Mathf.Clamp01(share));
        time.ticksToDisappear -= off;
        return off / (float)GenDate.TicksPerHour;
    }

    /// <summary>
    /// Gives a mood of this size, for as long as its Def says. One of a kind at a time: a weaker one never takes the place of a stronger, and a stronger one does. A memory, so that it
    /// is worked out once and ends by itself.
    /// </summary>
    public static void Lift(Pawn pawn, ThoughtDef thought, Pawn? other, float mood)
    {
        if (mood <= 0f || pawn.needs?.mood?.thoughts?.memories is not { } memories) return;
        if (memories.GetFirstMemoryOfDef(thought) is { } before)
        {
            mood = Mathf.Max(mood, before.moodPowerFactor);
            memories.RemoveMemoriesOfDef(thought);
        }
        var memory = (Thought_Memory)ThoughtMaker.MakeThought(thought);
        memory.moodPowerFactor = mood;
        memories.TryGainMemory(memory, other is { Discarded: false } ? other : null);
    }
}
