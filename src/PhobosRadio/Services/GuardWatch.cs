using System.Linq;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Whether a home of the player's keeps a watch on guard (Radio 0.478.0; docs/development/radar-and-air-defence.md, RD35): a working station that works a band with a guard
/// frequency (the aviation transceiver's), and somebody listening, or the station's subpersona operator, so a friend flying in is called and named before the batteries
/// could take it for an enemy.
/// <para>Cost: the radio watch's own kept look (a rare tick) and one walk over the map's stations, only when a friend's way is weighed.</para>
/// </summary>
public static class GuardWatch
{
    public static bool Keeps(Map map)
    {
        RadioWatchState watch = RadioWatch.Of(map);
        if (!watch.AnyListening && watch.Operator == null) return false;
        return HasGuardStation(map);
    }

    /// <summary>Whether the home has a working station that works a band with a guard frequency, whoever listens (Radio 0.484.0: an enemy's call needs one to be heard).</summary>
    public static bool HasGuardStation(Map map) =>
        RadioNet.For(map).Stations.Any(static station => station.parent.Spawned && RadioFlare.Works(station.parent) && station.Bands.Any(static band => band.guardMHz > 0f));
}
