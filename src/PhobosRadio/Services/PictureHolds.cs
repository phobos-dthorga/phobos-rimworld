using System.Collections.Generic;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The pictures from afar that somebody watches at home, each with the station it comes in at (Radio 0.181.0; the owner's card of 4 Dec 2026, "The picture holds
/// its channels"). The net serves each from that station's channels as the kind <see cref="ChannelKindDef.RoadPicture"/>, after urgent calls and the guard net
/// and before colonists talking at home. Whoever watches says so again at each look; a hold nobody renews lapses.
/// <para>Cost: nothing while nobody watches; then one more radio in the net's count, about once a second. Nothing is saved.</para>
/// </summary>
public static class PictureHolds
{
    static readonly Dictionary<Thing, (Thing Station, int Until)> holds = new();

    /// <summary>This camera's picture comes in at this station until then.</summary>
    public static void Hold(Thing camera, Thing station, int until) => holds[camera] = (station, until);

    public static void Release(Thing camera) => holds.Remove(camera);

    /// <summary>A new game, or another: nobody watches.</summary>
    public static void Clear() => holds.Clear();

    /// <summary>The cameras watched now through a map's stations.</summary>
    public static IEnumerable<(Thing Camera, Thing Station)> At(Map map)
    {
        if (holds.Count == 0) yield break;
        int now = Find.TickManager.TicksGame;
        foreach ((Thing camera, (Thing station, int until)) in holds)
            if (now <= until && station.Spawned && station.Map == map) yield return (camera, station);
    }
}
