using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// How fitted things move a machine's parameters, for vehicles and buildings alike (Framework 0.795.0; docs/development/machine-systems.md, the
/// finishing plan's step 2; the owner's card of 12 Dec 2026, "one vocabulary, two thin Defs"). A vehicle's fittings and tunes and a building's
/// upgrades say the same two things about a parameter, by its system's defName and its own name: a <b>factor</b> on it, and a <b>floor</b> it is
/// held at or above. A key whose system is empty names that parameter in every system. Factors multiply, those for every system and those for
/// the one system both; of the floors, the highest counts. Game-free: the callers gather the figures into the two tables.
/// </summary>
public static class ParameterFitRule
{
    /// <summary>The factor on a system's parameter: what names that system, times what names no system at all; 1 where nothing names it.</summary>
    public static float Factor(IReadOnlyDictionary<(string system, string name), float>? factors, string system, string name)
    {
        if (factors == null || factors.Count == 0) return 1f;
        float everywhere = factors.TryGetValue(("", name), out float any) ? any : 1f;
        return factors.TryGetValue((system, name), out float own) ? everywhere * own : everywhere;
    }

    /// <summary>The least a system's parameter may be, the higher of what names that system and what names none; NaN where nothing does.</summary>
    public static float Floor(IReadOnlyDictionary<(string system, string name), float>? floors, string system, string name)
    {
        if (floors == null || floors.Count == 0) return float.NaN;
        float floor = float.NaN;
        if (floors.TryGetValue(("", name), out float any)) floor = any;
        if (floors.TryGetValue((system, name), out float own) && (float.IsNaN(floor) || own > floor)) floor = own;
        return floor;
    }

    /// <summary>A parameter's value with its factor, then held at its floor (NaN: none).</summary>
    public static float Fitted(float value, float factor, float floor)
    {
        float moved = value * factor;
        return !float.IsNaN(floor) && floor > moved ? floor : moved;
    }

    /// <summary>Adds a factor to a table: the same key twice multiplies (two fittings on one parameter both count).</summary>
    public static void AddFactor(Dictionary<(string system, string name), float> factors, string? system, string name, float factor) =>
        factors[(system ?? "", name)] = (factors.TryGetValue((system ?? "", name), out float before) ? before : 1f) * factor;

    /// <summary>Adds a floor to a table: the same key twice keeps the higher.</summary>
    public static void AddFloor(Dictionary<(string system, string name), float> floors, string? system, string name, float value)
    {
        var key = (system ?? "", name);
        if (!floors.TryGetValue(key, out float before) || value > before) floors[key] = value;
    }
}
