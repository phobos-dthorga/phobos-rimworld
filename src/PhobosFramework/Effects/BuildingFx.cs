using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Effects;

/// <summary>
/// The player's "Building effects" setting, read the one way for every building of every mod (Framework 0.806.0, slice fx-s6 of
/// docs/development/more-effects.md, the owner's card fx-setting). Off draws nothing; Light keeps every warning and thins work and motion to
/// <see cref="LightShare"/>; Full draws all. Vehicles, boats and aircraft follow "Vehicle effects" instead. Looks only, never saved.
/// </summary>
public static class BuildingFx
{
    /// <summary>The share of a building's work and motion drawn at Light [A], as the vehicles' thinning is: less than half.</summary>
    public const double LightShare = 0.4;

    public static FxLevel Level => FrameworkMod.Settings.buildingEffects;

    /// <summary>Whether a building shows anything at all.</summary>
    public static bool Shown => Level != FxLevel.Off;

    /// <summary>The share of an emission of this rank drawn at the player's level: a warning is never thinned.</summary>
    public static float Share(FxRank rank) => (float)FxRule.Density(Level, rank == FxRank.Warning, LightShare);

    /// <summary>Keeps an emission going on a building for <paramref name="ticks"/> more ticks, thinned by the setting; renewed by asking again.</summary>
    public static void Hold(Thing thing, object key, FxEmission emission, int ticks)
    {
        float share = Share(emission.rank);
        if (share <= 0f || !thing.Spawned) return;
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
}
