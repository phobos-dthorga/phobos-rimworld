using System.Collections.Generic;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>Why an engine gives nothing (Framework 0.979.0; AM9 in docs/development/airmanship.md). Saved with a glide: never put a new one before another.</summary>
public enum EngineStop
{
    /// <summary>It works.</summary>
    None,
    /// <summary>The engine itself is ruined.</summary>
    Wrecked,
    /// <summary>The tank on its side is dry, and the cross-feed shut.</summary>
    SideTank,
    /// <summary>The fuel has frozen.</summary>
    Frozen,
    /// <summary>The fuel filter lets nothing through.</summary>
    Filter,
    /// <summary>Its fuel pump is ruined.</summary>
    Pump,
    /// <summary>There is no fuel left (in flight, on the last drops: see <see cref="WorldGlide"/>).</summary>
    Dry,
    /// <summary>Every engine is out, not all for one reason.</summary>
    Several,
}

/// <summary>
/// Why each engine that gives nothing has stopped, and what it waits for, in words (AM9). The same tests as <see cref="Powertrain.Engines"/> makes, taken one
/// at a time, so the two never disagree about which engines are out. Reads only; nothing is kept.
/// </summary>
public static class EngineStops
{
    /// <summary>Why this engine is out, or <see cref="EngineStop.None"/>.</summary>
    public static EngineStop Why(CompPhobosVehicleSystems comp, Powertrain train, int engine)
    {
        if (comp.PartEfficiency(train.EngineRoles[engine], 1f) <= TurbineModel.EngineOutBelow) return EngineStop.Wrecked;
        if (comp.DryAloft) return EngineStop.Dry;
        EngineFeeds feeds = comp.EngineFeeds;
        if (feeds.Starved(engine)) return feeds.Frozen ? EngineStop.Frozen : feeds.FilterBlocked ? EngineStop.Filter : EngineStop.Pump;
        return comp.SideTanks.Starved(engine) ? EngineStop.SideTank : EngineStop.None;
    }

    /// <summary>Why every engine is out, or <see cref="EngineStop.None"/> while one still works (or there is none to stop).</summary>
    public static EngineStop All(CompPhobosVehicleSystems comp, Powertrain train)
    {
        EngineStop all = EngineStop.None;
        for (int i = 0; i < train.EngineRoles.Count; i++)
        {
            EngineStop one = Why(comp, train, i);
            if (one == EngineStop.None) return EngineStop.None;
            all = all == EngineStop.None || all == one ? one : EngineStop.Several;
        }
        return all;
    }

    /// <summary>What stopped it, as a row's word.</summary>
    public static string Word(EngineStop stop) => stop switch
    {
        EngineStop.Wrecked => "PhobosGlide_StopWrecked".Translate().Resolve(),
        EngineStop.SideTank => "PhobosGlide_StopSideTank".Translate().Resolve(),
        EngineStop.Frozen => "PhobosGlide_StopFrozen".Translate().Resolve(),
        EngineStop.Filter => "PhobosGlide_StopFilter".Translate().Resolve(),
        EngineStop.Pump => "PhobosGlide_StopPump".Translate().Resolve(),
        _ => "PhobosGlide_StopDry".Translate().Resolve(),
    };

    /// <summary>What it waits for before it runs again.</summary>
    public static string Waits(CompPhobosVehicleSystems comp, EngineStop stop) => stop switch
    {
        EngineStop.Wrecked => "PhobosGlide_WaitsWrecked".Translate().Resolve(),
        EngineStop.SideTank => "PhobosGlide_WaitsSideTank".Translate().Resolve(),
        EngineStop.Frozen => comp.TryGetQuantity(FuelTemperature, out float celsius)
            ? "PhobosGlide_WaitsFrozen".Translate(celsius.ToStringTemperature("F0").Named("TEMPERATURE")).Resolve()
            : "PhobosGlide_WaitsFrozenPlain".Translate().Resolve(),
        EngineStop.Filter => "PhobosGlide_WaitsFilter".Translate().Resolve(),
        EngineStop.Pump => "PhobosGlide_WaitsPump".Translate().Resolve(),
        _ => "PhobosGlide_WaitsDry".Translate().Resolve(),
    };

    /// <summary>The fuel system's quantity: how warm the fuel in the tanks is.</summary>
    const string FuelTemperature = "fuelTemperature";

    /// <summary>Each engine that is out, by its label, with why: for the Systems tab.</summary>
    public static IEnumerable<(string Engine, EngineStop Stop)> Out(CompPhobosVehicleSystems comp, Powertrain train)
    {
        for (int i = 0; i < train.EngineRoles.Count; i++)
        {
            EngineStop stop = Why(comp, train, i);
            if (stop != EngineStop.None) yield return (comp.EngineFeeds.EngineLabel(i), stop);
        }
    }
}
