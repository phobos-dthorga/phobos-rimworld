namespace Phobos.Framework.Space;

/// <summary>
/// When a satellite's battery is worn (slice 15 of the 6 Dec 2026 round; SPL10 in docs/development/satellite-planner.md): it wears at a steady
/// rate while the ageing setting is on, and below a share it is worn, silent in the planet's shadow and liable to die. Game-free, with tests.
/// <para>In D'thorga Framework's satellite kit since 0.593.0 (SK3 in docs/development/satellite-kit.md).</para>
/// </summary>
public static class SatelliteLifeRule
{
    /// <summary>Days until the battery wears below <paramref name="wornBelow"/>: 0 when it already is, infinite when it does not wear.</summary>
    public static double DaysUntilWorn(double battery, double wornBelow, double wearPerDay)
    {
        if (battery < wornBelow) return 0.0;
        if (wearPerDay <= 0.0) return double.PositiveInfinity;
        return (battery - wornBelow) / wearPerDay;
    }
}
