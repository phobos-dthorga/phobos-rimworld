namespace Phobos.Framework.Rules;

/// <summary>
/// How far a closed room's used-up air starves a fire, 0 (burns as usual) to 1 (no air at all), as the game's own vacuum does (Framework
/// 0.403.0; docs/development/fire-smoke-and-bad-air.md). There is no oxygen model: the carbon monoxide the fires have put into the room
/// stands for the air they have used. A labelled simplification: flaming stops near 15% oxygen, whatever the smoke. Game-free.
/// </summary>
public static class FireAirRule
{
    /// <param name="spent">The room's share of used-up air, 0 to 1.</param>
    /// <param name="starts">The share at which fires begin to starve.</param>
    /// <param name="none">The share at which there is nothing left to burn with.</param>
    public static float Starved(float spent, float starts, float none)
    {
        if (spent <= starts) return 0f;
        if (none <= starts || spent >= none) return 1f;
        return (spent - starts) / (none - starts);
    }
}
