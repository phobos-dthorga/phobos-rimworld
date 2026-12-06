using System.Collections.Generic;
using Phobos.Framework.Gases;
using Phobos.Framework.Vehicles.Rules;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Where smoke dischargers screened, and whether a target stands in one (slice 30 of the 6 Dec 2026 round; FDP10 in
/// docs/development/vehicle-fittings-depth.md). The game's smoke, and Vehicle Framework's turrets, treat every smoke alike: it spoils a shot
/// through it, whatever the sight. A discharger's grenade carries a screening load that also blinds heat sights and radar, so a target in its
/// screen loses what an aircraft's night sight and radar give back of its aim in the dark and the weather (<see cref="TurretPace"/>).
/// <para>Without Combat Extended the screen needs the game's smoke still standing at the target's cell; with it, where the smoke is Combat
/// Extended's own, the screen's place and minute are enough. Any faction's dischargers. Nothing is saved: a loaded game has no screens.</para>
/// <para>Cost: nothing while no screen stands; while one does, a distance per screen when an aircraft's weapon works out its aim (once a
/// second per weapon).</para>
/// </summary>
public static class SmokeScreens
{
    readonly struct Screen
    {
        public readonly Map map;
        public readonly IntVec3 at;
        public readonly int tick;
        public Screen(Map map, IntVec3 at, int tick) { this.map = map; this.at = at; this.tick = tick; }
    }

    static readonly List<Screen> screens = new();

    /// <summary>A discharger's grenade sent to <paramref name="at"/>.</summary>
    public static void Fired(Map map, IntVec3 at)
    {
        int now = Find.TickManager.TicksGame;
        Prune(now);
        screens.Add(new Screen(map, at, now));
    }

    /// <summary>Whether a discharger's screen hides <paramref name="cell"/> on <paramref name="map"/> now.</summary>
    public static bool Hides(Map map, IntVec3 cell)
    {
        if (screens.Count == 0) return false;
        int now = Find.TickManager.TicksGame;
        Prune(now);
        for (int i = 0; i < screens.Count; i++)
        {
            Screen screen = screens[i];
            if (screen.map != map || !SmokeRule.Screens(screen.at.DistanceTo(cell), now - screen.tick)) continue;
            if (CombatExtendedSmoke.Active || (cell.InBounds(map) && GasUtility.AnyGas(cell, map, GasType.BlindSmoke))) return true;
        }
        return false;
    }

    /// <summary>Drops screens gone by, from another game, or on a map that is gone.</summary>
    static void Prune(int now) =>
        screens.RemoveAll(s => !SmokeRule.Screens(0, now - s.tick) || s.map.Index < 0);
}
