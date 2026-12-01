using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Who can use a radio now (Radio 0.135.0, the owner's card of 1 Dec 2026, "one 'can talk' rule"): the one rule every radio feature asked by
/// itself before, in about a dozen places. Alive, up, awake and in their right mind; by voice, able to talk and usually to hear. What a feature
/// adds on top (not drafted, not in a ceremony, not in bed, hands for a prisoner) stays written at that feature, in plain view.
/// <para>Cost: a few capacity reads, as before.</para>
/// </summary>
public static class RadioUsers
{
    public static bool Talks(Pawn pawn) => pawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Talking) ?? false;

    public static bool Hears(Pawn pawn) => pawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Hearing) ?? false;

    /// <summary>
    /// Whether a person can use a radio now: alive, not downed, awake and not in a mental state; with <paramref name="talk"/>, able to talk, and
    /// with <paramref name="hear"/>, to hear. Weak-signal digital and pictures need neither (the operator types and watches).
    /// </summary>
    public static bool Able(Pawn pawn, bool talk = true, bool hear = true) =>
        !pawn.Dead && !pawn.Downed && pawn.Awake() && !pawn.InMentalState && (!talk || Talks(pawn)) && (!hear || Hears(pawn));
}
