using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What a projectile homes on, written on its Def (slice 12 of the 6 Dec 2026 round, ACM10): flares lure heat, chaff lures radar.</summary>
public class PhobosSeekerExtension : DefModExtension
{
    public SeekerKind seeker = SeekerKind.Heat;
}

/// <summary>
/// The seeker kind of any projectile (ACM10): its Def's <see cref="PhobosSeekerExtension"/> where it has one; otherwise a projectile whose
/// class or defName says "Guided" or "Homing" (as Potemkin Villager's do) counts as a heat seeker [A], and anything else seeks nothing. A
/// rocket is one whose defName says "Rocket" and seeks nothing (ACM12). Read once per Def.
/// </summary>
public static class Seekers
{
    static readonly Dictionary<ThingDef, SeekerKind> kinds = new();
    static readonly Dictionary<ThingDef, bool> rockets = new();

    public static SeekerKind Of(ThingDef shot)
    {
        if (kinds.TryGetValue(shot, out SeekerKind kind)) return kind;
        kind = shot.GetModExtension<PhobosSeekerExtension>()?.seeker
               ?? (Says(shot.defName, "Guided") || Says(shot.defName, "Homing") || Says(shot.thingClass?.Name, "Guided") || Says(shot.thingClass?.Name, "Homing")
                   ? SeekerKind.Heat : SeekerKind.None);
        kinds[shot] = kind;
        return kind;
    }

    public static bool IsRocket(ThingDef shot)
    {
        if (!rockets.TryGetValue(shot, out bool rocket)) rockets[shot] = rocket = Of(shot) == SeekerKind.None && Says(shot.defName, "Rocket");
        return rocket;
    }

    static bool Says(string? name, string word) => name != null && name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
}

/// <summary>
/// Flares that start fires where they land (slice 12 of the 6 Dec 2026 round, ACM18; the owner's card of 6 Dec 2026: a setting, off by
/// default): a flare that reaches dry ground as it burns may start a fire there, by the rules' chance; never in rain or snow, under a roof,
/// on water, or on ground where nothing grows (bare rock, floors). Cost: nothing with the setting off; with it on, a few reads per flare
/// that lands.
/// </summary>
public static class FlareFires
{
    public static void Landed(Map map, IntVec3 cell)
    {
        if (!VehicleSystemsMod.Settings.flaresStartFires) return;
        if (map.weatherManager.RainRate > 0.01f || map.weatherManager.SnowRate > 0.01f || cell.Roofed(map)) return;
        TerrainDef? terrain = cell.GetTerrain(map);
        if (terrain == null || terrain.IsWater || map.fertilityGrid.FertilityAt(cell) <= 0f) return;
        if (!Rand.Chance(PhobosRulesDef.Current<PhobosAirCombatRulesDef>().flareFireChance)) return;
        if (FireUtility.TryStartFireIn(cell, map, 0.1f, null) && Seen.Wants("aircraft.flare-fire")) Seen.Note("aircraft.flare-fire", null, map.Parent?.LabelCap ?? "");
    }
}
