using System;

namespace Phobos.Framework.Rules;

// D'thorga's nuclear strike on a map, game-free (moved from D'thorga Patches' InterRim Ballistic Missile tie-in in Framework 0.757.0, so a
// warhead of our own can use it; docs/development/strategic-submarine-tubes.md, TB9d). The tie-in still serves that mod's warheads through it.

/// <summary>Where a cell or thing lies relative to ground zero.</summary>
public enum StrikeZone
{
    /// <summary>Everything vanishes, every roof goes, the ground is scoured.</summary>
    Fireball,
    /// <summary>Buildings, items and plants vanish; people take the blast and burns by distance.</summary>
    Blast,
    /// <summary>Things stand; people burn, plants wilt, fires start, buildings take what the blast still carries.</summary>
    Thermal,
}

/// <summary>Fires beyond the blast (a setting). Named FireMode in D'thorga Patches before Framework 0.757.0; saved by its value names, which
/// are unchanged.</summary>
public enum StrikeFireMode
{
    None,
    Sparse,
    Moderate,
    Firestorm,
}

/// <summary>What shelters a thing from a strategic blast (a setting; owner, 7 November 2026: Rimatomics-like by default).</summary>
public enum ShelterMode
{
    /// <summary>Any natural rock roof, thin or thick: Dubs Rimatomics' rule. Mountain interiors survive and are never swept.</summary>
    AnyRockRoof,
    /// <summary>Only thick rock roof: the missile mod's own rule.</summary>
    ThickRockOnly,
    /// <summary>Nothing shelters.</summary>
    Nothing,
}

/// <summary>Combat Extended's wall fragments during a strike (a setting; owner's request, 7 November 2026).</summary>
public enum FragmentMode
{
    None,
    /// <summary>A tenth of Combat Extended's own intensity.</summary>
    Reduced,
    AsCombatExtended,
}

/// <summary>What becomes of a pawn the blast kills.</summary>
public enum CorpseMode
{
    Vaporised,
    LeftAsTheyFall,
}

/// <summary>How one thing is hit.</summary>
public enum ThingHit
{
    /// <summary>The damage path: TakeDamage, with every mod's damage and death handling.</summary>
    Damage,
    /// <summary>Gone without trace: Destroy(Vanish). No leavings, filth, effects or Combat Extended fragments.</summary>
    Vanish,
    /// <summary>Destroyed with leavings and rubble: Destroy(KillFinalize), without the damage path.</summary>
    KillFinalize,
}

/// <summary>The geometry and falloff of D'thorga's strike. Game-free.</summary>
public static class StrikeRule
{
    public static StrikeZone Zone(float distance, float fireballRadius, float blastRadius) =>
        distance <= fireballRadius ? StrikeZone.Fireball : distance <= blastRadius ? StrikeZone.Blast : StrikeZone.Thermal;

    /// <summary>
    /// Damage by distance, Dubs Rimatomics' curve (NuclearStrike.DamageAt, read 7 Nov 2026): reach times minus the natural log of
    /// distance over reach. Zero at <paramref name="reach"/> and beyond; held at one cell's value inside one cell. A gameplay curve,
    /// not a physical model: at one metre per cell a real strategic warhead's fireball would cover the whole map.
    /// </summary>
    public static float Falloff(float distance, float reach)
    {
        if (reach <= 1f) return 0f;
        float d = distance < 1f ? 1f : distance;
        return d >= reach ? 0f : reach * -(float)Math.Log(d / reach);
    }

    /// <summary>The falloff as a fraction: 1 at the fireball's edge and inside it, 0 at reach.</summary>
    public static float Strength(float distance, float fireballRadius, float reach)
    {
        float edge = Falloff(fireballRadius, reach);
        if (edge <= 0f) return 0f;
        float strength = Falloff(distance, reach) / edge;
        return strength < 0f ? 0f : strength > 1f ? 1f : strength;
    }

    /// <summary>
    /// The chance a cell catches fire: the full base chance inside the blast zone, falling in a straight line to base times
    /// <paramref name="edgeFactor"/> at reach and beyond.
    /// </summary>
    public static float FireChance(float baseChance, float distance, float blastRadius, float reach, float edgeFactor)
    {
        if (baseChance <= 0f) return 0f;
        if (distance <= blastRadius || reach <= blastRadius) return baseChance;
        float t = (distance - blastRadius) / (reach - blastRadius);
        if (t > 1f) t = 1f;
        return baseChance * (1f - t * (1f - edgeFactor));
    }

    /// <summary>How many separate burns a total of burn damage is split into, so it spreads over the skin rather than one part.</summary>
    public static int BurnHits(float total, float maxPerHit, int maxHits)
    {
        if (total <= 0f || maxPerHit <= 0f || maxHits <= 0) return 0;
        int hits = (int)Math.Ceiling(total / maxPerHit);
        return hits > maxHits ? maxHits : hits;
    }
}

/// <summary>Whether a cell's roof shelters what stands under it. Game-free.</summary>
public static class ShelterRule
{
    /// <summary>A warhead marked as penetrating thick roof ignores every shelter.</summary>
    public static ShelterMode Effective(ShelterMode setting, bool warheadPenetratesThickRoof) =>
        warheadPenetratesThickRoof ? ShelterMode.Nothing : setting;

    /// <summary>Constructed roofs never shelter: the blast takes them first.</summary>
    public static bool Sheltered(ShelterMode mode, bool roofed, bool naturalRoof, bool thickRoof) => mode switch
    {
        ShelterMode.AnyRockRoof => roofed && naturalRoof,
        ShelterMode.ThickRockOnly => roofed && thickRoof,
        _ => false,
    };
}

/// <summary>
/// How one thing is hit, so that the result is the damage path's (whatever the damage would destroy is destroyed) at a fraction of the
/// cost. Game-free.
/// </summary>
public static class HitRule
{
    /// <summary>
    /// Pawns always take the damage, to die properly. So does anything the damage could not destroy: harmless damage (EMP, stun),
    /// things without hit points or not destroyable, and hit points above the amount; the damage path then decides. A building takes
    /// the damage too while Combat Extended's fragments are live, since they come only from damage. Everything else vanishes, or with
    /// the rubble setting is destroyed with its leavings.
    /// </summary>
    public static ThingHit Choose(bool isPawn, bool isBuilding, bool harmsHealth, bool useHitPoints, bool destroyable, int hitPoints,
        float amount, bool rubble, bool fragmentsLive)
    {
        if (isPawn || !harmsHealth || !useHitPoints || !destroyable || amount < hitPoints) return ThingHit.Damage;
        if (isBuilding && fragmentsLive) return ThingHit.Damage;
        if (isBuilding && rubble) return ThingHit.KillFinalize;
        return ThingHit.Vanish;
    }
}

/// <summary>
/// The flash from a strike (D'thorga Patches 0.36.0; docs/development/nuclear-strike-effects.md, NK18): flash blindness is likelier and lasts
/// longer at night, when the pupils are open. Game-free.
/// </summary>
public static class StrikeShelterRule
{
    /// <summary>How much likelier flash blindness is by the light: half as likely again in full dark as at noon (authored; the
    /// sources say only that it is worse at night, the pupil being larger).</summary>
    public static float FlashChanceFactor(float sunGlow) => Lerp(1.5f, 1f, sunGlow);

    /// <summary>
    /// The starting severity of the game's flash blindness, which heals about one a game hour: by day it "does not persist for more than
    /// about 2 minutes" (0.04); at night full night vision takes 15 to 35 minutes to return (0.5) (US Army FM 8-9, paragraph 412).
    /// </summary>
    public static float FlashSeverity(float sunGlow) => Lerp(0.5f, 0.04f, sunGlow);

    static float Lerp(float a, float b, float t) => a + (b - a) * (t < 0 ? 0 : t > 1 ? 1 : t);
}

/// <summary>A strike's pace on screen (Framework 0.757.0, from D'thorga Patches' IrbmBudgetRule). Game-free.</summary>
public static class StrikePaceRule
{
    /// <summary>The frame budget a strike of ours takes when no setting says otherwise, in milliseconds (agent default).</summary>
    public const float DefaultFrameBudgetMs = 12f;
    /// <summary>The struck map's screen fades back from white over this many seconds.</summary>
    public const float WhiteScreenSeconds = 5f;
    /// <summary>A slice always hits at least this many things, so a blast can't creep when one thing is slow (agent default).</summary>
    public const int MinimumThingsPerSlice = 8;
    /// <summary>A blast still running after this many seconds says so in a message, and again when it ends.</summary>
    public const float LongBlastSeconds = 2f;
}
