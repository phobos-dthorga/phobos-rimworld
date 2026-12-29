using System;
using System.Collections.Generic;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>One jolt of a ship on one map (Framework 0.993.0; docs/development/secured-aboard.md, SA1): what caused it, which way loose things go, and how
/// hard it is felt at any cell. It lasts no longer than the call that tells it: nothing of it is kept or saved.</summary>
public sealed class ShipJolt
{
    readonly Func<IntVec3, double> gAt;
    readonly Func<double, int> cellsFor;

    /// <param name="map">The map the ship stands on, or is.</param>
    /// <param name="cause">What jolted her.</param>
    /// <param name="step">Which way what is loose is thrown, one cell of it; zero when the blow has no direction.</param>
    /// <param name="gAt">How hard it is felt at a cell, in g.</param>
    /// <param name="cellsFor">How many cells so many g throw what is loose.</param>
    public ShipJolt(Map map, JoltCause cause, IntVec3 step, Func<IntVec3, double> gAt, Func<double, int> cellsFor) =>
        (Map, Cause, Step, this.gAt, this.cellsFor) = (map, cause, step, gAt, cellsFor);

    public Map Map { get; }
    public JoltCause Cause { get; }
    public IntVec3 Step { get; }

    public double GAt(IntVec3 cell) => gAt(cell);

    public int CellsFor(double g) => Step == IntVec3.Zero ? 0 : cellsFor(g);
}

/// <summary>
/// "This map's ship was jolted", told once to whoever listens (Framework 0.993.0; docs/development/secured-aboard.md, SA1). A source calls
/// <see cref="Tell"/>: Hard Burn's burns and collisions (<see cref="HardBurnJolts"/>), the game's crash landing (<see cref="RoughLandingJolts"/>). Vehicles
/// aboard, chemical works and generators listen. It ticks nothing and saves nothing, so it costs nothing until a ship is jolted.
/// </summary>
public static class ShipJolts
{
    static readonly List<(string Who, Action<ShipJolt> Hear)> listeners = new();

    /// <summary>Asks to be told of every jolt. <paramref name="who"/> names the listener in the log if it fails.</summary>
    public static void Listen(string who, Action<ShipJolt> hear) => listeners.Add((who, hear));

    /// <summary>Tells every listener. One that fails is logged, and the rest still hear.</summary>
    public static void Tell(ShipJolt jolt)
    {
        foreach ((string who, Action<ShipJolt> hear) in listeners)
        {
            try
            {
                hear(jolt);
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.Error(who + " could not answer a jolt of the ship (" + jolt.Cause + "). Everything else goes on. " + e);
            }
        }
    }

    /// <summary>Whether this map's ship may be jolted at any moment: a fight in space is on. For the alert that names what is still loose.</summary>
    public static bool Expected(Map map) => HardBurnJolts.Expected(map);

    /// <summary>Whether this cell is a gravship's floor: the player's, or anybody's.</summary>
    public static bool Aboard(Map map, IntVec3 cell) =>
        ModsConfig.OdysseyActive && cell.InBounds(map) && map.terrainGrid.FoundationAt(cell) is { IsSubstructure: true };

    /// <summary>Whether every cell of this body stands on a gravship's floor.</summary>
    public static bool Aboard(Map map, CellRect body)
    {
        foreach (IntVec3 cell in body)
        {
            if (!Aboard(map, cell)) return false;
        }
        return true;
    }
}

/// <summary>For testing: a jolt of the ship on this map without a fight or a launch. It reaches what of ours listens; nobody is thrown, since that is Hard Burn's own.</summary>
static class ShipJoltDebugActions
{
    [DebugAction(DebugCategory.Name, "Ship: a hard burn of 3 g, thrown east", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Burn() => ShipJolts.Tell(new ShipJolt(Find.CurrentMap, JoltCause.Burn, IntVec3.East, _ => 3, _ => 2));

    [DebugAction(DebugCategory.Name, "Ship: a ramming of 4 g at the pointer, thrown east", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Ramming()
    {
        IntVec3 at = UI.MouseCell();
        ShipJolts.Tell(new ShipJolt(Find.CurrentMap, JoltCause.Ramming, IntVec3.East, cell => JoltRule.Ramming(4, cell.DistanceTo(at), 10, 3), g => JoltRule.CellsThrown(g)));
    }

    [DebugAction(DebugCategory.Name, "Ship: a rough landing at the pointer, thrown east", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void RoughLanding() => RoughLandingJolts.Tell(Find.CurrentMap, UI.MouseCell(), IntVec3.East);
}
