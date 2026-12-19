using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Effects;

/// <summary>
/// The player's "Building effects" setting, read the one way for every building of every mod (Framework 0.806.0, slice fx-s6 of
/// docs/development/more-effects.md, the owner's card fx-setting). Off draws nothing; Light keeps every warning and thins work and motion to
/// <see cref="LightShare"/>; Full draws all. Vehicles, boats and aircraft follow "Vehicle effects" instead. Since 0.810.0 (slice fx-s1) it
/// also gives the looks buildings share: fog, shimmer, vents and lamps. Looks only, never saved.
/// </summary>
public static class BuildingFx
{
    /// <summary>The share of a building's work and motion drawn at Light [A], as the vehicles' thinning is: less than half.</summary>
    public const double LightShare = 0.4;

    /// <summary>How long a look renewed at each rare tick is held: a little more than the 250 ticks between renewals.</summary>
    public const int HoldTicks = 300;

    public static FxLevel Level => FrameworkMod.Settings.buildingEffects;

    /// <summary>Whether a building shows anything at all.</summary>
    public static bool Shown => Level != FxLevel.Off;

    static PhobosBuildingFxRulesDef Rules => PhobosBuildingFxRulesDef.Rules;

    /// <summary>The share of an emission of this rank drawn at the player's level: a warning is never thinned.</summary>
    public static float Share(FxRank rank) => (float)FxRule.Density(Level, rank == FxRank.Warning, LightShare);

    /// <summary>Keeps an emission going on a building for <paramref name="ticks"/> more ticks, thinned by the setting; renewed by asking again.</summary>
    public static void Hold(Thing thing, object key, FxEmission emission, int ticks = HoldTicks)
    {
        float share = Share(emission.rank);
        if (share <= 0f || !thing.Spawned || emission.perHour <= 0f) return;
        emission.perHour *= share;
        MapComponent_PhobosFx.For(thing.Map)?.Hold(thing, key, emission, ticks);
    }

    /// <summary>A burst on a building now, its count thinned by the setting (never below one while it shows at all).</summary>
    public static void Burst(Thing thing, FxEmission emission, int count)
    {
        float share = Share(emission.rank);
        if (share <= 0f || count <= 0 || !thing.Spawned) return;
        MapComponent_PhobosFx.For(thing.Map)?.Burst(thing, emission, Mathf.Max(1, Mathf.RoundToInt(count * share)));
    }

    /// <summary>A burst at a point on a building's map (a chute, a vent), thinned as <see cref="Burst"/> is.</summary>
    public static void BurstAt(Thing thing, Vector3 at, FxEmission emission, int count)
    {
        float share = Share(emission.rank);
        if (share <= 0f || count <= 0 || !thing.Spawned) return;
        MapComponent_PhobosFx.For(thing.Map)?.BurstAt(at, emission, Mathf.Max(1, Mathf.RoundToInt(count * share)));
    }

    /// <summary>Keeps a lamp lit on a building (a lamp is a sign: never thinned, only switched off with the setting).</summary>
    public static void Lamp(Thing thing, object key, FxLamp lamp, int ticks = HoldTicks)
    {
        if (!Shown || !thing.Spawned) return;
        MapComponent_PhobosFx.For(thing.Map)?.HoldLamp(thing, key, lamp, ticks);
    }

    public static void DropLamp(Thing thing, object key)
    {
        if (thing.Spawned) MapComponent_PhobosFx.For(thing.Map)?.DropLamp(thing, key);
    }

    /// <summary>White fog of the air's own water, carried slowly downwind (cold gas, liquid oxygen boiling off).</summary>
    public static FxEmission Fog(float perHour, float scale, FxRank rank)
    {
        FxEmission e = FxEmission.Of(FleckDefOf.Smoke, perHour, scale * Rules.fogScale);
        e.colour = Rules.fog;
        e.drift = true;
        e.speed = 0.1f;
        e.spread = 0.4f;
        e.rank = rank;
        return e;
    }

    /// <summary>Heat shimmer rising off a building (hot gas, a heater, fins shedding heat).</summary>
    public static FxEmission Shimmer(float perHour, float scale, FxRank rank)
    {
        FxEmission e = FxEmission.Of(Rules.shimmer ?? FleckDefOf.HeatGlow, perHour, scale * Rules.shimmerScale);
        e.drift = true;
        e.speed = 0.15f;
        e.spread = 0.3f;
        e.rank = rank;
        return e;
    }

    /// <summary>Gas let out at once (FX3): fog if colder than the air, shimmer if hotter, a short jet of shimmer at its heat, by the moles.</summary>
    public static void Vent(Thing thing, double gasKelvin, double airKelvin, double moles)
    {
        int puffs = VentLookRule.Puffs(moles);
        if (puffs == 0) return;
        switch (VentLookRule.Look(gasKelvin, airKelvin))
        {
            case VentLook.Fog:
                Burst(thing, Fog(0f, 1f, FxRank.Warning), puffs);
                break;
            case VentLook.Shimmer:
                Burst(thing, Shimmer(0f, 1.2f, FxRank.Warning), puffs);
                break;
            default:
                FxEmission jet = Shimmer(0f, 0.8f, FxRank.Warning);
                jet.drift = false;
                jet.speed = 1.2f;
                Burst(thing, jet, VentLookRule.FewestPuffs);
                break;
        }
    }

    /// <summary>How wet the air is at a building, 0 to 1, for a leak's white wisp: the weather's rain (a simplification: fog and damp ground
    /// are not read).</summary>
    public static float Wetness(Thing thing) => thing.Spawned ? Mathf.Clamp01(thing.Map.weatherManager.RainRate) : 0f;
}

/// <summary>
/// The looks buildings share (Framework 0.810.0, slice fx-s1 of docs/development/more-effects.md): every colour, flash, size and rate an
/// authored look to tune by eye [A]. The first loaded instance wins; another mod may patch it in XML.
/// </summary>
public class PhobosBuildingFxRulesDef : PhobosRulesDef
{
    public static PhobosBuildingFxRulesDef Rules => Current<PhobosBuildingFxRulesDef>();

    /// <summary>The heat shimmer drawn over buildings: the game's heat-wave distortion, gentler and slower.</summary>
    public FleckDef? shimmer;
    public float shimmerScale = 1f;
    public Color fog = new(1f, 1f, 1f, 0.45f);
    public float fogScale = 1.4f;

    // FX1: the gas alarm's strobe, twice a second: red for carbon monoxide, white for smoke.
    public Color alarmCarbonMonoxide = new(1f, 0.12f, 0.1f, 0.95f);
    public Color alarmSmoke = new(1f, 1f, 1f, 0.95f);
    public float alarmPeriodTicks = 30f;
    public float alarmLitShare = 0.3f;
    public float alarmSize = 0.5f;

    // FX2: a tripped works' amber lamp, flashing for its first ten seconds, then steady.
    public Color tripLamp = new(1f, 0.62f, 0.1f, 0.85f);
    public int tripFlashTicks = 600;
    public float tripPeriodTicks = 60f;
    public float tripLitShare = 0.5f;
    public float tripSize = 0.45f;

    // FX4: a leak's shimmer, and its white wisp where damp air shows it.
    public float leakShimmerPerHour = 500f;
    public float leakWispPerHour = 160f;
    public Color leakWisp = new(1f, 1f, 1f, 0.35f);

    // FX8: a generator hall's stack, by its load, as the vehicles' exhaust: nothing at idle, a haze cruising, dark puffs hard at work.
    public float stackIdleLoad = 0.1f;
    public float stackCruisePerHour = 25f;
    public float stackHardPerHour = 260f;
    public float stackDarkFrom = 0.75f;
    public Color stackHaze = new(0.55f, 0.55f, 0.55f, 0.45f);
    public Color stackDark = new(0.12f, 0.12f, 0.12f, 0.75f);
    public float stackScale = 1.3f;
    public int coldStartPuffs = 6;

    // FX7: the wood chipper's chips at each bite.
    public int chipsPerBite = 5;
    public Color chips = new(0.66f, 0.48f, 0.27f, 0.95f);
}
