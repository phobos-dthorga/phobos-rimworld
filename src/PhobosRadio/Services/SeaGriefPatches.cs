using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Marks the moments the game gives its thoughts for a death (Radio 0.534.0; the owner's card pe-bad-news-thought, "Make it wait"), so that
/// <see cref="Patch_MemoryThoughtHandler_TryGainMemory_SeaGrief"/> can keep those of someone at sea with their kept letter. A prefix that sets the
/// death in hand and a finalizer that clears it, so an error in the game's own code never leaves it set; the game's work is untouched.
/// <para>Cost: two assignments per death or downing.</para>
/// </summary>
[HarmonyPatch(typeof(PawnDiedOrDownedThoughtsUtility), nameof(PawnDiedOrDownedThoughtsUtility.TryGiveThoughts),
    new[] { typeof(Pawn), typeof(DamageInfo?), typeof(PawnDiedOrDownedThoughtsKind) })]
internal static class Patch_DeathThoughts_Wait
{
    /// <summary>The death whose thoughts are being given now, or null. Not saved: it lasts only for the call.</summary>
    internal static Pawn? Victim;

    static void Prefix(Pawn victim, PawnDiedOrDownedThoughtsKind thoughtsKind)
    {
        Victim = thoughtsKind == PawnDiedOrDownedThoughtsKind.Died && RadioMod.Settings.seaLetters ? victim : null;
    }

    static void Finalizer() => Victim = null;
}

/// <summary>
/// While the game gives the thoughts for a death, a thought for someone of the colony at sea, far from the death, is kept with their letters
/// instead (<see cref="SeaLetters.KeepGrief"/>) and given when the news is told. A prefix that skips the original only for that thought: it is
/// given later through this same method, so nothing the game does with it is lost.
/// <para>Cost: one null check per memory gained, outside a death's thoughts.</para>
/// </summary>
[HarmonyPatch(typeof(MemoryThoughtHandler), nameof(MemoryThoughtHandler.TryGainMemory), new[] { typeof(Thought_Memory), typeof(Pawn) })]
internal static class Patch_MemoryThoughtHandler_TryGainMemory_SeaGrief
{
    static bool Prefix(MemoryThoughtHandler __instance, Thought_Memory newThought, Pawn otherPawn)
    {
        if (Patch_DeathThoughts_Wait.Victim is not { } victim || newThought == null || __instance.pawn == victim) return true;
        return !SeaLetters.KeepGrief(__instance.pawn, newThought, otherPawn, victim);
    }
}
