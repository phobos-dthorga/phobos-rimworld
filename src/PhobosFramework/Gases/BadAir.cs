using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>How thick the smoke and the carbon monoxide are in one of the game's regions, each 0 to 1.</summary>
public readonly struct BadAirReading
{
    public readonly float Smoke;
    public readonly float CarbonMonoxide;

    public BadAirReading(float smoke, float carbonMonoxide)
    {
        Smoke = smoke;
        CarbonMonoxide = carbonMonoxide;
    }
}

/// <summary>
/// Where the air is bad enough that people keep out of it by themselves (Framework 0.403.0; the owner's report of 2 Dec 2026: colonists
/// "go DIRECTLY into smoke-filled rooms, suicidally, just to get to valuable items like insect jelly"; docs/development/fire-smoke-and-bad-air.md).
/// The game already asks "how dangerous is this region for this pawn" wherever it looks for work, and counts heat and vacuum. Ours adds
/// smoke and carbon monoxide to the answer (<see cref="RegionDangerPatch"/>), from a list worked out every two seconds and null while no
/// map has bad air, so the whole thing then costs one comparison. An order of the player's accepts any danger.
/// </summary>
public static class BadAir
{
    /// <summary>What a pawn breathes of each through what it wears; worked out again after <see cref="ProtectionTicks"/>.</summary>
    sealed class Protection
    {
        public int at = int.MinValue / 2;
        public bool breathes;
        public float smoke;
        public float carbonMonoxide;
        /// <summary>When a pawn may next search for a way out.</summary>
        public int lookAgainAt;
    }

    const int ProtectionTicks = 250;

    /// <summary>Every bad region of every map, or null when there is none. Replaced whole, never changed, so a reader never sees half of it.</summary>
    static volatile Dictionary<Region, BadAirReading>? regions;
    static readonly ConditionalWeakTable<Pawn, Protection> protections = new();

    /// <summary>Whether something in the mod list harms whoever breathes carbon monoxide (D'thorga Medical, by its setting). Nothing does in the core.</summary>
    public static Func<bool>? CarbonMonoxideHarms { get; set; }
    /// <summary>The same for smoke; Combat Extended's own smoke effects count by themselves.</summary>
    public static Func<bool>? SmokeHarms { get; set; }

    /// <summary>Whether any map has bad air now: the one question asked on every look.</summary>
    public static bool Any => regions != null;

    internal static void Replace(Dictionary<Region, BadAirReading>? now) => regions = now;

    /// <summary>The reading of a region with bad air; false where the air is fit to breathe.</summary>
    public static bool TryGet(Region? region, out BadAirReading reading)
    {
        reading = default;
        Dictionary<Region, BadAirReading>? now = regions;
        return now != null && region != null && now.TryGetValue(region, out reading);
    }

    /// <summary>Whether this pawn keeps out of this region by itself. Pawns that do not breathe never do, nor insects, which hold their ground.</summary>
    public static bool KeepsOut(Pawn pawn, Region? region) => Reaches(pawn, region, 1f);

    /// <summary>Whether the air where this pawn stands is bad enough to leave: thicker than what keeps it out, so nobody goes in and out at the edge.</summary>
    public static bool ShouldLeave(Pawn pawn) =>
        Any && pawn.Spawned && Reaches(pawn, pawn.GetRegion(), PhobosGasRulesDef.Current.leaveBadAirFactor);

    /// <summary>Whether this pawn may search for a way out now. Asking starts the wait, so someone walled in costs one search in <see cref="ProtectionTicks"/>.</summary>
    internal static bool MayLookForAWayOut(Pawn pawn)
    {
        Protection worn = ProtectionOf(pawn);
        int now = Find.TickManager.TicksGame;
        if (now < worn.lookAgainAt && worn.lookAgainAt - now <= ProtectionTicks) return false;
        worn.lookAgainAt = now + ProtectionTicks;
        return true;
    }

    static bool Reaches(Pawn pawn, Region? region, float limitFactor)
    {
        if (!TryGet(region, out BadAirReading reading)) return false;
        Protection worn = ProtectionOf(pawn);
        if (!worn.breathes) return false;
        PhobosGasRulesDef rules = PhobosGasRulesDef.Current;
        return BadAirRule.Reaches(reading.Smoke, worn.smoke, rules.keepOutSmoke * limitFactor,
            reading.CarbonMonoxide, worn.carbonMonoxide, rules.keepOutCarbonMonoxide * limitFactor);
    }

    static Protection ProtectionOf(Pawn pawn)
    {
        Protection worn = protections.GetOrCreateValue(pawn);
        int now = Find.TickManager.TicksGame;
        if (now >= worn.at && now - worn.at < ProtectionTicks) return worn;
        worn.breathes = HasLungs(pawn);
        worn.smoke = worn.breathes ? MaskFactor.Smoke(pawn) : 0f;
        worn.carbonMonoxide = worn.breathes ? MaskFactor.Unfiltered(pawn) : 0f;
        worn.at = now;
        return worn;
    }

    /// <summary>People and animals: flesh, and neither insects nor the void's creatures, which nothing says breathe.</summary>
    public static bool HasLungs(Pawn pawn) => pawn.RaceProps.IsFlesh && !IsInsect(pawn) && !pawn.RaceProps.IsAnomalyEntity;

    /// <summary>The game's insects, and any mod's that share their flesh: they breathe through their sides, not with lungs and blood. Never
    /// people, whatever a mod makes them of: those are cared for as people.</summary>
    public static bool IsInsect(Pawn pawn) => !pawn.RaceProps.Humanlike && pawn.RaceProps.FleshType == FleshTypeDefOf.Insectoid;

    /// <summary>Work people go into bad air for, as they go into heat and vacuum for it: fires, patients, prisoners, children, emergencies.</summary>
    public static bool WorthTheRisk(WorkGiverDef? work) => work != null && (work.emergency || work.workType == WorkTypeDefOf.Firefighter
        || work.workType == WorkTypeDefOf.Doctor || work.workType == WorkTypeDefOf.Warden || work.workType == WorkTypeDefOf.Childcare);
}
