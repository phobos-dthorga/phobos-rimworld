using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Dosing.Services;

/// <summary>What the self-care rule adds or leaves out for one kind of dose a person takes themself.</summary>
public enum SelfCareCase
{
    /// <summary>A painkiller: the drug policy is its gate, so the player's care setting is not asked (as before).</summary>
    Painkiller,
    /// <summary>Preventives, vaccines, protection from toxins and long-term needs: also under the care setting's level, and not raging.</summary>
    UnderCare,
    /// <summary>
    /// Caught in vacuum: only what they carry, and their life depends on it, so lying in bed or resting for medical reasons does not stop
    /// it; a player's order does, and the care setting is asked as for <see cref="UnderCare"/>.
    /// </summary>
    Vacuum,
}

/// <summary>
/// The one self-care rule (Medical 0.41.0; the owner's card of 1 Dec 2026, "self-care rule"): who may take a dose for themself, written once
/// where six checks wrote it by hand. One of the people who may fetch their own (<see cref="DoseService.MaySelfMedicate"/>), spawned, an
/// adult with a flesh body, up and about (not downed, drafted, in a mental state or asleep), and, but for vacuum, not lying in bed or resting
/// for medical reasons, which are the doctors' patients. What each dose adds (pain, an outbreak, the drug policy) stays at the dose.
/// Cheapest tests first: it is asked for every humanlike choosing a job. Nothing here changes game state.
/// </summary>
public static class SelfCare
{
    /// <summary>Why this person may not take a dose for themself now, or None.</summary>
    public static SelfBlock Block(Pawn pawn, DosingSettings settings, SelfCareCase care)
    {
        if (!DoseService.MaySelfMedicate(pawn, settings) || !pawn.Spawned || pawn.health?.hediffSet == null || !pawn.RaceProps.IsFlesh
            || pawn.DevelopmentalStage != DevelopmentalStage.Adult) return SelfBlock.NotEligible;
        if (pawn.Downed || pawn.Drafted || pawn.InMentalState || !pawn.Awake()) return SelfBlock.NotUpAndAbout;
        if (care == SelfCareCase.Vacuum)
        {
            if (PawnUtility.PlayerForcedJobNowOrSoon(pawn)) return SelfBlock.NotUpAndAbout;
        }
        else if (pawn.InBed() || HealthAIUtility.ShouldSeekMedicalRest(pawn))
        {
            return SelfBlock.UnderMedicalRest;
        }
        if (care != SelfCareCase.Painkiller && !DoseService.IsEligible(pawn, settings)) return SelfBlock.NotEligible;
        return SelfBlock.None;
    }

    /// <summary>Whether this person may take a dose for themself now.</summary>
    public static bool May(Pawn pawn, DosingSettings settings, SelfCareCase care) => Block(pawn, settings, care) == SelfBlock.None;
}
