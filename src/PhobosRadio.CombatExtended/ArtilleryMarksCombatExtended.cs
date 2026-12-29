using System.Collections.Generic;
using CombatExtended;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.CombatExtended;

/// <summary>
/// Combat Extended's artillery, for somebody of ours who marks a target (Radio 0.601.0; docs/development/potemkinvillager-updates-2026-12-29.md, "PV5 as a
/// behaviour"). The mark is Combat Extended's own thing, so its guns, its tooltip and its thirty seconds are Combat Extended's; what we give it are the four
/// figures its guns read off it: how well the marker aims, how sharp the sight is, and what the dark and the weather take. Its own rule for a spotter on the
/// ground is left alone.
/// <para>Cost: nothing runs by itself. <see cref="Reaches"/> looks over a map's turrets once, when an aircraft's kept answer is stale.</para>
/// </summary>
internal sealed class ArtilleryMarksCombatExtended : IArtilleryMarks
{
    /// <summary>Combat Extended's own ceiling on aiming accuracy.</summary>
    const float MostAim = 1.5f;

    static ThingDef? def;
    static ThingDef Def => def ??= ThingDef.Named(ArtilleryMarker.MarkerDef);

    public Texture2D Icon => Def.uiIcon;

    public bool Reaches(Map guns, PlanetTile tile)
    {
        if (guns.GetComponent<TurretTracker>() is not { } tracker) return false;
        foreach (Building_Turret turret in tracker.Turrets)
        {
            if (turret is not Building_TurretGunCE { IsMortar: true, Spawned: true } gun || gun.Faction is not { IsPlayer: true }) continue;
            if (guns.Tile == tile) return true;
            // Past its own map, a gun fires only a shell made for it, as far as that shell goes.
            if (gun.Projectile?.projectile is not ProjectilePropertiesCE { shellingProps: { } shelling }) continue;
            if (ShellingUtility.GetDistancePlanetTiles(guns.Tile, tile, (int)(shelling.range * 1.5f)) <= shelling.range) return true;
        }
        return false;
    }

    // Kept a while by the game itself: the button asks this of everybody aboard on every frame she is selected.
    public float Aim(Pawn marker) => Mathf.Min(marker.GetStatValue(CE_StatDefOf.AimingAccuracy, true, GenTicks.TickRareInterval), MostAim);

    public Thing? Mark(Map map, LocalTargetInfo target, Pawn marker, float sharpness, bool seesHeat)
    {
        if (ThingMaker.MakeThing(Def) is not ArtilleryMarker mark) return null;
        mark.caster = marker;
        mark.aimingAccuracy = Aim(marker);
        mark.sightsEfficiency = sharpness;
        mark.lightingShift = seesHeat ? 0f : CE_Utility.GetLightingShift(marker, map.glowGrid.GroundGlowAt(target.Cell));
        mark.weatherShift = 1f - map.weatherManager.CurWeatherAccuracyMultiplier;
        GenSpawn.Spawn(mark, target.Cell, map);
        // On a person or a vehicle it goes along with them, and takes the place of one already there.
        if (target.Thing?.TryGetComp<CompAttachBase>() != null) mark.AttachTo(target.Thing);
        bool found = Found(map, target) == mark;
        if (Seen.WantsResult("radio.air-spot-found", found, marker))
            Seen.Result("radio.air-spot-found", found, marker, target.Thing?.def.defName ?? "a spot", null, new[]
            {
                new KeyValuePair<string, double>("aim", mark.aimingAccuracy), new KeyValuePair<string, double>("sharpness", mark.sightsEfficiency),
            });
        return mark;
    }

    /// <summary>The mark a gun aimed at this target would read, found as Combat Extended's guns find it: on the thing, else on its cell.</summary>
    static Thing? Found(Map map, LocalTargetInfo target) =>
        target.Thing is { } on && on.HasAttachment(Def) ? on.GetAttachment(Def) : target.Cell.GetFirstThing(map, Def);
}
