using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The game's EMP on the colony's radio kit counts as a nuclear pulse's trip, once (Radio 0.300.0; docs/development/nuclear-pulse-and-radio.md,
/// PU7). IRBM's tactical warheads deal the game's EMP beside their blast, and an EMP grenade does too; until now neither touched a radio. A
/// thing already tripped by the same burst's pulse is left alone, so nothing is knocked twice. The game's stun damage worker is the one place
/// every EMP hit passes through, buildings and pawns alike, with no extension point; a postfix, after the hit is applied, that changes nothing
/// of it. Costs one Def comparison per stun hit.
/// </summary>
[HarmonyPatch(typeof(DamageWorker_Stun), nameof(DamageWorker_Stun.Apply))]
public static class Patch_DamageWorkerStun_Apply_RadioPulse
{
    public static void Postfix(DamageInfo dinfo, Thing victim)
    {
        if (dinfo.Def != DamageDefOf.EMP || victim is not { Spawned: true }) return;
        RadioPulse.Struck(victim);
    }
}
