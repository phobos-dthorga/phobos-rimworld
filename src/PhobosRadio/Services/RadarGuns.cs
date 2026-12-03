using HarmonyLib;
using Phobos.Framework;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Radar-aimed guns (Radio 0.96.0; docs/development/radar-and-air-defence.md, row RD13; the owner's card of 30 Nov 2026: "aircraft and
/// falling pods only"). A gun turret of the colony standing within a working fire-control radar's reach aims better at a hostile aircraft
/// in the air, and at a falling thing where a gun can aim at one at all; at anything on the ground it aims as ever. Any system's
/// fire-control radar serves, and it needs no free channel: a gun is laid by the radar's track, not guided shot by shot [simplification].
/// <para>Cost: asked once a shot (and when the game draws a shot's tooltip). With no fire-control radar on the map it is one list count;
/// otherwise a type test on the target and a pass over the map's fire-control radars (a few).</para>
/// </summary>
public static class RadarGuns
{
    /// <summary>The fire-control radar laying this gun on this target now, or null.</summary>
    public static CompFireControlRadar? Laying(Thing? gun, Thing? target)
    {
        if (gun is not Building_Turret || target == null || !gun.Spawned || !target.Spawned || gun.Faction != Faction.OfPlayer) return null;
        var defence = gun.Map.GetComponent<MapComponent_PhobosAirDefence>();
        if (defence == null || defence.Controls.Count == 0) return null;
        bool inAir = target is Skyfaller || (target is Pawn && AirTargets.IsHostileInAir?.Invoke(target) == true);
        if (!inAir) return null;
        float metresPerCell = RadioMod.Settings.metresPerCell;
        foreach (CompFireControlRadar control in defence.Controls)
        {
            if (!control.Working || !gun.Position.InHorDistOf(control.parent.Position, control.Props.linkCells)) continue;
            if ((control.parent.Position - target.Position).LengthHorizontal * metresPerCell > control.BurnThroughMetres) continue;
            return control;
        }
        return null;
    }

    /// <summary>How many of the colony's gun turrets stand within a fire-control radar's reach, for its inspect line.</summary>
    public static int GunsWithin(CompFireControlRadar control)
    {
        int count = 0;
        foreach (Building building in control.parent.Map.listerBuildings.allBuildingsColonist)
        {
            if (building is Building_Turret && building.def.building?.IsMortar != true && building.GetComp<CompSamLauncher>() == null
                && building.Position.InHorDistOf(control.parent.Position, control.Props.linkCells))
                count++;
        }
        return count;
    }
}

/// <summary>
/// The game's own shot report for a radar-laid gun (Radio 0.96.0, RD13): a postfix that multiplies the weapon's part of the hit chance by
/// the rules' factor when <see cref="RadarGuns.Laying"/> names a radar, and, since Radio 0.173.0, by what a coarse picture leaves of a base
/// turret's aim (<see cref="CompRemoteTurret.PictureAim"/>). It changes nothing for any other shot. Combat Extended's turrets
/// take their own report; the tie-in patches that.
/// </summary>
[HarmonyPatch(typeof(ShotReport), nameof(ShotReport.HitReportFor), new[] { typeof(Thing), typeof(Verb), typeof(LocalTargetInfo) })]
internal static class Patch_ShotReport_HitReportFor_RadarGuns
{
    static readonly AccessTools.StructFieldRef<ShotReport, float> FactorFromEquipment =
        AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromEquipment");

    public static void Postfix(Thing caster, LocalTargetInfo target, ref ShotReport __result)
    {
        float picture = CompRemoteTurret.PictureAimOf(caster);
        if (picture < 1f) FactorFromEquipment(ref __result) *= picture;
        if (RadarGuns.Laying(caster, target.Thing) is not { } control) return;
        FactorFromEquipment(ref __result) *= RadioRulesDef.Current.radarGunAccuracyFactor;
        if (Seen.Wants("radio.radar-gun", caster, "game")) Seen.Note("radio.radar-gun", caster, "laid by " + control.parent.LabelShort, "game");
    }
}
