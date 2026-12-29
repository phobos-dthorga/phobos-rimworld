using CombatExtended;
using HarmonyLib;
using Phobos.Shared;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.CombatExtended;

/// <summary>Applies this tie-in's patches at start-up, each switched off by itself if its target is gone, and offers Combat Extended's guns to whoever marks for them.</summary>
[StaticConstructorOnStartup]
internal static class RadarGunsCombatExtended
{
    static RadarGunsCombatExtended()
    {
        HarmonyPatchApplier.ApplyEach(new Harmony("PhobosDthorga.RadioFramework.CombatExtended"),
            typeof(RadarGunsCombatExtended).Assembly, "[D'thorga Radio Framework: Combat Extended]");
        ArtilleryMarks.Register(new ArtilleryMarksCombatExtended());
    }
}

/// <summary>
/// Radar-aimed guns under Combat Extended (Radio 0.96.0; docs/development/radar-and-air-defence.md, row RD13). Combat Extended works a
/// shot out from its own report, never the game's, so the radio's patch on the game's report does nothing for its turrets. This postfix
/// on <c>Verb_LaunchProjectileCE.ShiftVecReportFor(LocalTargetInfo, IntVec3)</c> does the same job there: for a colony turret a working
/// fire-control radar lays on an aircraft in the air or a falling thing (<see cref="RadarGuns.Laying"/>), the aiming accuracy is at least
/// the rules' figure, and darkness and weather no longer shift the shot (a radar does not need to see) [authored]. Since Radio 0.173.0 a base
/// turret aimed through a coarse picture aims that much worse (<see cref="CompRemoteTurret.PictureAim"/>). Nothing else changes.
/// </summary>
[HarmonyPatch(typeof(Verb_LaunchProjectileCE), nameof(Verb_LaunchProjectileCE.ShiftVecReportFor), new[] { typeof(LocalTargetInfo), typeof(IntVec3) })]
internal static class Patch_ShiftVecReportFor_RadarGuns
{
    public static void Postfix(Verb_LaunchProjectileCE __instance, LocalTargetInfo target, ShiftVecReport __result)
    {
        if (__result == null) return;
        __result.aimingAccuracy *= CompRemoteTurret.PictureAimOf(__instance.caster);
        if (RadarGuns.Laying(__instance.caster, target.Thing) is not { } control) return;
        __result.aimingAccuracy = Mathf.Max(__result.aimingAccuracy, RadioRulesDef.Current.radarGunAimingAccuracy);
        __result.lightingShift = 0f;
        __result.weatherShift = 0f;
        if (Seen.Wants("radio.radar-gun", __instance.caster, "Combat Extended"))
            Seen.Note("radio.radar-gun", __instance.caster, "laid by " + control.parent.LabelShort, "Combat Extended");
    }
}
