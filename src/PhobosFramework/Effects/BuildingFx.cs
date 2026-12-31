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

    /// <summary>
    /// A lamp set at a world offset from a building's centre, in cells east and north (where a turning part is drawn, unrotated), turned into the
    /// lamp's own place along the building's heading (Framework 0.811.0).
    /// </summary>
    public static FxLamp Placed(FxLamp lamp, Thing thing, float east, float north)
    {
        float h = MapComponent_PhobosFx.HeadingOf(thing) * Mathf.Deg2Rad;
        float sin = Mathf.Sin(h), cos = Mathf.Cos(h);
        lamp.forward = east * sin + north * cos;
        lamp.right = east * cos - north * sin;
        return lamp;
    }

    /// <summary>
    /// Red obstruction lights on a mast (Framework 0.811.0, FX12 of docs/development/more-effects.md): none below 30 m (the owner's card
    /// fx-mast-height), one level at the top and more part way up the tallest (<see cref="BuildingLampRule"/>), steady at night and in fog.
    /// <paramref name="top"/> is where the mast's top is drawn, a world offset from the building's centre; the levels below stand evenly
    /// between it and the centre. Asked again at each rare tick; out by themselves once no longer asked for (daybreak, the tower taken down).
    /// </summary>
    public static void ObstructionLights(Thing thing, double mastMetres, Vector3 top)
    {
        int levels = BuildingLampRule.ObstructionLevels(mastMetres);
        if (levels == 0 || !Shown || !thing.Spawned) return;
        PhobosBuildingFxRulesDef fx = Rules;
        Map map = thing.Map;
        float sight = map.weatherManager.curWeather?.accuracyMultiplier ?? 1f;
        if (!BuildingLampRule.ObstructionLit(map.skyManager.CurSkyGlow, sight, fx.obstructionDarkBelow, fx.obstructionFoggyBelow)) return;
        for (int level = 0; level < levels && level < ObstructionKeys.Length; level++)
        {
            float share = (float)BuildingLampRule.LevelShare(level, levels);
            Lamp(thing, ObstructionKeys[level], Placed(FxLamp.Steady(fx.obstructionLamp, fx.obstructionSize), thing, top.x * share, top.z * share));
        }
        if (Seen.Wants("framework.obstruction-lights", thing)) Seen.Note("framework.obstruction-lights", thing, levels + " levels", thing.def.defName);
    }

    /// <summary>The keys of a mast's levels of lights, top first; a mast with more levels than these (above 135 m) shows only these.</summary>
    static readonly object[] ObstructionKeys = { new(), new(), new() };

    /// <summary>
    /// The beacons of a building whose horn sounds (Framework 0.1052.0, DL18 of docs/development/boats-and-submarines/dock-looks.md): both flash at once, slowly, so a
    /// horn can be seen as well as heard. The same keys as <see cref="Beacons"/>, whose turning they take the place of until those are asked for again.
    /// </summary>
    public static void HornBeacons(Thing thing, object[] keys, int ticks) => Beacons(thing, keys, ticks, together: true);

    /// <summary>
    /// Amber warning beacons turning at two opposite corners of a building (Framework 0.811.0, FX13 and FX14): a silo's doors moving, a dry dock
    /// flooding or draining. Each flashes once a turn, as a turning beacon seen from afar does, the two in turn. Held for <paramref name="ticks"/>,
    /// renewed by asking again with the same <paramref name="key"/>.
    /// </summary>
    public static void Beacons(Thing thing, object[] keys, int ticks = HoldTicks) => Beacons(thing, keys, ticks, together: false);

    static void Beacons(Thing thing, object[] keys, int ticks, bool together)
    {
        if (!Shown || !thing.Spawned) return;
        PhobosBuildingFxRulesDef fx = Rules;
        IntVec2 size = thing.def.size;
        float right = size.x / 2f - fx.lampInset, forward = size.z / 2f - fx.lampInset;
        for (int i = 0; i < keys.Length; i++)
        {
            FxLamp lamp = together
                ? FxLamp.Flashing(fx.beaconLamp, fx.beaconSize * fx.hornBeaconGrow, fx.hornBeaconPeriodTicks, fx.hornBeaconLitShare)
                : FxLamp.Flashing(fx.beaconLamp, fx.beaconSize, fx.beaconPeriodTicks, fx.beaconLitShare);
            if (!together) lamp.phase = (float)BuildingLampRule.BeaconPhase(i, keys.Length);
            lamp.right = i % 2 == 0 ? right : -right;
            lamp.forward = i % 2 == 0 ? forward : -forward;
            Lamp(thing, keys[i], lamp, ticks);
        }
    }

    /// <summary>Puts a building's beacons out at once.</summary>
    public static void DropBeacons(Thing thing, object[] keys)
    {
        foreach (object key in keys) DropLamp(thing, key);
    }

    /// <summary>A pair of keys for <see cref="Beacons"/>, one a beacon: a static field of the comp that lights them.</summary>
    public static object[] BeaconKeys() => new object[] { new(), new() };

    /// <summary>
    /// The small amber lamp of a machine switched off to keep its net's charge (Framework 0.811.0, FX15; the shared rule on stored charge):
    /// steady, at its front right corner, while it stays off, beside the line its tab gives.
    /// </summary>
    public static void ShedLamp(Thing thing, object key)
    {
        PhobosBuildingFxRulesDef fx = Rules;
        IntVec2 size = thing.def.size;
        FxLamp lamp = FxLamp.Steady(fx.shedLamp, fx.shedSize);
        lamp.right = size.x / 2f - fx.lampInset;
        lamp.forward = -(size.z / 2f - fx.lampInset);
        Lamp(thing, key, lamp);
    }

    /// <summary>How long a weld burns on after the last work at it, in ticks: past the longest wait between two looks at a builder far off (15).</summary>
    const int WeldTicks = 40;

    /// <summary>
    /// A builder welding at a work built in stages (Framework 0.1051.0, DL7 of docs/development/boats-and-submarines/dock-looks.md): an arc where they meet it
    /// and its sparks, for as long as this is asked again with each bit of work. Light thins the sparks and keeps the arc, Off shows neither.
    /// </summary>
    public static void Weld(Thing work, Pawn welder)
    {
        WorkSounds.Weld(work);
        if (!Shown || !work.Spawned || !welder.Spawned || work.Map != Find.CurrentMap || MapComponent_PhobosFx.For(work.Map) is not { } fx) return;
        Vector3 at = WeldLook.Meets(work, welder);
        if (!fx.HoldWeld(welder, at, WeldTicks) || !fx.Visible(at)) return;
        if (Seen.Wants("framework.weld", work, work.def.defName))
            Seen.Note("framework.weld", work, welder.LabelShort, work.def.defName, new[] { new System.Collections.Generic.KeyValuePair<string, double>("full", Level == FxLevel.Full ? 1 : 0) });
    }

    /// <summary>The most arcs that run along a seam, how far apart they stand in cells, how long each burns and how long after the last, in ticks [A].</summary>
    const int MostSeamArcs = 8, SeamArcTicks = 50, SeamArcEvery = 10;
    const float SeamArcApart = 1.4f;

    /// <summary>A seam welded from one point to another (DL8): arcs run along it, one after another. For a new ring or part of a work built in stages.</summary>
    public static void Seam(Thing work, Vector3 from, Vector3 to)
    {
        WorkSounds.Set(work, (from + to) / 2f);
        if (!Shown || !work.Spawned || work.Map != Find.CurrentMap || MapComponent_PhobosFx.For(work.Map) is not { } fx) return;
        int arcs = Mathf.Clamp(Mathf.RoundToInt((to - from).magnitude / SeamArcApart) + 1, 2, MostSeamArcs);
        for (int i = 0; i < arcs; i++)
            fx.FlashWeld(Vector3.Lerp(from, to, i / (arcs - 1f)), i * 7.3f + work.thingIDNumber % 31, i * SeamArcEvery, SeamArcTicks);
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

    // FX12 (0.811.0): red obstruction lights on masts 30 m and taller, steady at night (the sky's light below dusk's) and in fog (the weather's
    // sight below the forecast's own fog limit, WeatherPlace).
    public Color obstructionLamp = new(1f, 0.08f, 0.05f, 0.9f);
    public float obstructionSize = 0.35f;
    public float obstructionDarkBelow = 0.5f;
    public float obstructionFoggyBelow = 0.75f;

    // FX13 and FX14 (0.811.0): amber beacons turning, one flash a turn, the two in turn.
    public Color beaconLamp = new(1f, 0.6f, 0.05f, 0.9f);
    public float beaconSize = 0.4f;
    public float beaconPeriodTicks = 45f;
    public float beaconLitShare = 0.3f;
    /// <summary>While a horn sounds both flash at once: how much larger, how slowly and how much of each flash they are lit (DL18, 0.1052.0).</summary>
    public float hornBeaconGrow = 1.5f;
    public float hornBeaconPeriodTicks = 60f;
    public float hornBeaconLitShare = 0.6f;
    /// <summary>How long a silo's beacons keep turning after its doors have shut.</summary>
    public int beaconAfterShutTicks = 300;

    // FX15 (0.811.0): a machine switched off to keep charge.
    public Color shedLamp = new(1f, 0.55f, 0.1f, 0.7f);
    public float shedSize = 0.28f;

    // DL7 (0.1051.0): the arc and sparks where builders weld at a work built in stages, as the vehicles' own are (FX31).
    public float weldSparksPerHour = 1500f;
    public Color weldArc = new(0.75f, 0.85f, 1f, 0.9f);
    public float weldArcSize = 0.9f;
    /// <summary>The loop while anybody welds at such a work, and what is heard as a ring or part is set (DL21 and DL22, 0.1052.0). None: silence.</summary>
    public SoundDef? weldSound, setSound;

    /// <summary>How far in from a building's edge its corner lamps stand, in cells.</summary>
    public float lampInset = 0.35f;
}
